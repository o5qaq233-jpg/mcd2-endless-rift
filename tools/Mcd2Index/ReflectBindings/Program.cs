using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Text.Json;

namespace ReflectBindings;

sealed class SimpleTypeProvider : ISignatureTypeProvider<string, object>
{
    public string GetPrimitiveType(PrimitiveTypeCode typeCode) => typeCode switch
    {
        PrimitiveTypeCode.Void => "void",
        PrimitiveTypeCode.Boolean => "bool",
        PrimitiveTypeCode.Char => "char",
        PrimitiveTypeCode.SByte => "sbyte",
        PrimitiveTypeCode.Byte => "byte",
        PrimitiveTypeCode.Int16 => "short",
        PrimitiveTypeCode.UInt16 => "ushort",
        PrimitiveTypeCode.Int32 => "int",
        PrimitiveTypeCode.UInt32 => "uint",
        PrimitiveTypeCode.Int64 => "long",
        PrimitiveTypeCode.UInt64 => "ulong",
        PrimitiveTypeCode.Single => "float",
        PrimitiveTypeCode.Double => "double",
        PrimitiveTypeCode.String => "string",
        PrimitiveTypeCode.IntPtr => "nint",
        PrimitiveTypeCode.UIntPtr => "nuint",
        PrimitiveTypeCode.Object => "object",
        PrimitiveTypeCode.TypedReference => "TypedReference",
        _ => typeCode.ToString()
    };

    public string GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind)
    {
        var td = reader.GetTypeDefinition(handle);
        string name = reader.GetString(td.Name);
        string ns = reader.GetString(td.Namespace);
        return string.IsNullOrEmpty(ns) ? name : ns + "." + name;
    }

    public string GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind)
    {
        var tr = reader.GetTypeReference(handle);
        string name = reader.GetString(tr.Name);
        string ns = reader.GetString(tr.Namespace);
        return string.IsNullOrEmpty(ns) ? name : ns + "." + name;
    }

    public string GetTypeFromSpecification(MetadataReader reader, object genericContext, TypeSpecificationHandle handle, byte rawTypeKind)
    {
        var ts = reader.GetTypeSpecification(handle);
        return ts.DecodeSignature(this, genericContext);
    }

    public string GetSZArrayType(string elementType) => elementType + "[]";
    public string GetArrayType(string elementType, ArrayShape shape) => elementType + "[" + new string(',', Math.Max(0, shape.Rank - 1)) + "]";
    public string GetByReferenceType(string elementType) => "ref " + elementType;
    public string GetPointerType(string elementType) => elementType + "*";
    public string GetPinnedType(string elementType) => elementType;
    public string GetGenericInstantiation(string genericType, ImmutableArray<string> typeArguments)
    {
        int tick = genericType.IndexOf('`');
        string baseName = tick >= 0 ? genericType.Substring(0, tick) : genericType;
        return baseName + "<" + string.Join(", ", typeArguments) + ">";
    }
    public string GetGenericMethodParameter(object genericContext, int index) => "TM" + index;
    public string GetGenericTypeParameter(object genericContext, int index) => "T" + index;
    public string GetFunctionPointerType(MethodSignature<string> signature) => "fn(" + string.Join(", ", signature.ParameterTypes) + ")->" + signature.ReturnType;
    public string GetModifiedType(string modifier, string unmodifiedType, bool isRequired) => unmodifiedType;
}

sealed class BoundMethodInfo
{
    public string name { get; set; }
    public bool isStatic { get; set; }
    public string returnType { get; set; }
    public List<string> paramTypes { get; set; }
    public List<string> paramNames { get; set; }
    public string signature { get; set; }
}

sealed class BoundPropInfo
{
    public string name { get; set; }
    public string type { get; set; }
    public bool canRead { get; set; }
    public bool canWrite { get; set; }
}

sealed class BoundFieldInfo
{
    public string name { get; set; }
    public string type { get; set; }
    public bool isStatic { get; set; }
    public bool isConst { get; set; }
}

sealed class BoundTypeInfo
{
    public string fullName { get; set; }
    public string @namespace { get; set; }
    public string name { get; set; }
    public string kind { get; set; }
    public string unrealPath { get; set; }
    public string unrealAttr { get; set; }
    public bool isPublic { get; set; }
    public bool isAbstract { get; set; }
    public bool isStatic { get; set; }
    public List<BoundMethodInfo> methods { get; set; }
    public List<BoundPropInfo> properties { get; set; }
    public List<BoundFieldInfo> fields { get; set; }
}

sealed class AssemblyDump
{
    public string assemblyName { get; set; }
    public string assemblyVersion { get; set; }
    public int totalTypeDefs { get; set; }
    public int exportedTypes { get; set; }
    public int skippedNonPublicOrInternal { get; set; }
    public int malformedCustomAttributes { get; set; }
    public List<BoundTypeInfo> types { get; set; }
}

class Program
{
    static readonly SimpleTypeProvider TypeProv = new SimpleTypeProvider();

    static string ResolveCustomAttrTypeName(MetadataReader mr, CustomAttribute ca)
    {
        try
        {
            if (ca.Constructor.Kind == HandleKind.MemberReference)
            {
                var mref = mr.GetMemberReference((MemberReferenceHandle)ca.Constructor);
                if (mref.Parent.Kind == HandleKind.TypeReference)
                {
                    var tref = mr.GetTypeReference((TypeReferenceHandle)mref.Parent);
                    return mr.GetString(tref.Namespace) + "." + mr.GetString(tref.Name);
                }
                if (mref.Parent.Kind == HandleKind.TypeDefinition)
                {
                    var tdef = mr.GetTypeDefinition((TypeDefinitionHandle)mref.Parent);
                    return mr.GetString(tdef.Namespace) + "." + mr.GetString(tdef.Name);
                }
            }
            else if (ca.Constructor.Kind == HandleKind.MethodDefinition)
            {
                var md = mr.GetMethodDefinition((MethodDefinitionHandle)ca.Constructor);
                var tdef = mr.GetTypeDefinition(md.GetDeclaringType());
                return mr.GetString(tdef.Namespace) + "." + mr.GetString(tdef.Name);
            }
        }
        catch { }
        return "";
    }

    static bool TryReadFirstSerString(MetadataReader mr, BlobHandle blobHandle, out string value)
    {
        value = null;
        try
        {
            var br = mr.GetBlobReader(blobHandle);
            if (br.Length < 4) return false;
            ushort prolog = br.ReadUInt16();
            if (prolog != 0x0001) return false;
            string s = br.ReadSerializedString();
            if (!string.IsNullOrEmpty(s))
            {
                value = s;
                return true;
            }
        }
        catch { }
        return false;
    }

    static string DetectTypeKind(MetadataReader mr, TypeDefinition td, string unrealAttr)
    {
        if (unrealAttr == "NeoRune.UClassAttribute") return "class";
        if (unrealAttr == "NeoRune.UStructAttribute") return "struct";
        if (unrealAttr == "NeoRune.UEnumAttribute") return "enum";
        if (unrealAttr == "NeoRune.UDelegateAttribute") return "delegate";

        if ((td.Attributes & TypeAttributes.Interface) != 0) return "interface";
        if (!td.BaseType.IsNil)
        {
            string baseName = "";
            if (td.BaseType.Kind == HandleKind.TypeReference)
            {
                var tr = mr.GetTypeReference((TypeReferenceHandle)td.BaseType);
                baseName = mr.GetString(tr.Namespace) + "." + mr.GetString(tr.Name);
            }
            else if (td.BaseType.Kind == HandleKind.TypeDefinition)
            {
                var bt = mr.GetTypeDefinition((TypeDefinitionHandle)td.BaseType);
                baseName = mr.GetString(bt.Namespace) + "." + mr.GetString(bt.Name);
            }
            if (baseName == "System.Enum") return "enum";
            if (baseName == "System.ValueType") return "struct";
            if (baseName == "System.MulticastDelegate" || baseName == "System.Delegate") return "delegate";
        }
        return "class";
    }

    static AssemblyDump InspectAssembly(string dllPath, bool includeAllPublic)
    {
        using var fs = File.OpenRead(dllPath);
        using var pe = new PEReader(fs);
        var mr = pe.GetMetadataReader();
        var asmDef = mr.GetAssemblyDefinition();

        var dump = new AssemblyDump
        {
            assemblyName = mr.GetString(asmDef.Name),
            assemblyVersion = asmDef.Version.ToString(),
            totalTypeDefs = mr.TypeDefinitions.Count,
            types = new List<BoundTypeInfo>()
        };

        var ueAttrNames = new HashSet<string>
        {
            "NeoRune.UClassAttribute",
            "NeoRune.UStructAttribute",
            "NeoRune.UEnumAttribute",
            "NeoRune.UDelegateAttribute"
        };

        foreach (var h in mr.TypeDefinitions)
        {
            var td = mr.GetTypeDefinition(h);
            string name = mr.GetString(td.Name);
            string ns = mr.GetString(td.Namespace);
            if (name == "<Module>" || name.StartsWith("<"))
            {
                dump.skippedNonPublicOrInternal++;
                continue;
            }

            var vis = td.Attributes & TypeAttributes.VisibilityMask;
            bool isPublic = vis == TypeAttributes.Public || vis == TypeAttributes.NestedPublic;

            string unrealAttr = null;
            string unrealPath = null;
            foreach (var cah in td.GetCustomAttributes())
            {
                var ca = mr.GetCustomAttribute(cah);
                string attrName = ResolveCustomAttrTypeName(mr, ca);
                if (ueAttrNames.Contains(attrName))
                {
                    unrealAttr = attrName;
                    if (TryReadFirstSerString(mr, ca.Value, out string path))
                    {
                        unrealPath = path;
                    }
                    else
                    {
                        dump.malformedCustomAttributes++;
                    }
                    break;
                }
            }

            if (!isPublic && unrealPath == null)
            {
                dump.skippedNonPublicOrInternal++;
                continue;
            }
            if (!includeAllPublic && unrealPath == null && !ns.StartsWith("NeoRune") && !ns.StartsWith("UE"))
            {
                dump.skippedNonPublicOrInternal++;
                continue;
            }

            string fullName = string.IsNullOrEmpty(ns) ? name : ns + "." + name;
            bool isAbstract = (td.Attributes & TypeAttributes.Abstract) != 0;
            bool isSealed = (td.Attributes & TypeAttributes.Sealed) != 0;
            bool isStatic = isAbstract && isSealed;
            string kind = DetectTypeKind(mr, td, unrealAttr);

            var methods = new List<BoundMethodInfo>();
            foreach (var mh in td.GetMethods())
            {
                var md = mr.GetMethodDefinition(mh);
                var mvis = md.Attributes & MethodAttributes.MemberAccessMask;
                if (mvis != MethodAttributes.Public) continue;
                string mname = mr.GetString(md.Name);
                if ((md.Attributes & MethodAttributes.SpecialName) != 0) continue;
                if (mname.StartsWith("<")) continue;

                string retType = "?";
                var pTypes = new List<string>();
                var pNames = new List<string>();
                try
                {
                    var sig = md.DecodeSignature(TypeProv, null);
                    retType = sig.ReturnType;
                    pTypes.AddRange(sig.ParameterTypes);
                }
                catch { }

                var paramMap = new Dictionary<int, string>();
                foreach (var ph in md.GetParameters())
                {
                    var pr = mr.GetParameter(ph);
                    if (pr.SequenceNumber > 0)
                    {
                        paramMap[pr.SequenceNumber] = mr.GetString(pr.Name);
                    }
                }
                for (int i = 0; i < pTypes.Count; i++)
                {
                    pNames.Add(paramMap.TryGetValue(i + 1, out string pn) && !string.IsNullOrEmpty(pn) ? pn : ("arg" + i));
                }

                string sigStr = retType + " " + mname + "(" +
                    string.Join(", ", pTypes.Select((pt, idx) => pt + " " + pNames[idx])) + ")";

                methods.Add(new BoundMethodInfo
                {
                    name = mname,
                    isStatic = (md.Attributes & MethodAttributes.Static) != 0,
                    returnType = retType,
                    paramTypes = pTypes,
                    paramNames = pNames,
                    signature = sigStr
                });
            }
            methods.Sort((a, b) => string.CompareOrdinal(a.signature, b.signature));

            var props = new List<BoundPropInfo>();
            foreach (var prh in td.GetProperties())
            {
                var pr = mr.GetPropertyDefinition(prh);
                var acc = pr.GetAccessors();
                bool canRead = false;
                bool canWrite = false;
                if (!acc.Getter.IsNil)
                {
                    var g = mr.GetMethodDefinition(acc.Getter);
                    canRead = (g.Attributes & MethodAttributes.MemberAccessMask) == MethodAttributes.Public;
                }
                if (!acc.Setter.IsNil)
                {
                    var s = mr.GetMethodDefinition(acc.Setter);
                    canWrite = (s.Attributes & MethodAttributes.MemberAccessMask) == MethodAttributes.Public;
                }
                if (!canRead && !canWrite) continue;

                string ptype = "?";
                try { ptype = pr.DecodeSignature(TypeProv, null).ReturnType; } catch { }

                props.Add(new BoundPropInfo
                {
                    name = mr.GetString(pr.Name),
                    type = ptype,
                    canRead = canRead,
                    canWrite = canWrite
                });
            }
            props.Sort((a, b) => string.CompareOrdinal(a.name, b.name));

            var fields = new List<BoundFieldInfo>();
            foreach (var fh in td.GetFields())
            {
                var fd = mr.GetFieldDefinition(fh);
                var fvis = fd.Attributes & FieldAttributes.FieldAccessMask;
                if (fvis != FieldAttributes.Public) continue;
                string fname = mr.GetString(fd.Name);
                if (fname == "value__") continue;

                string ftype = "?";
                try { ftype = fd.DecodeSignature(TypeProv, null); } catch { }

                fields.Add(new BoundFieldInfo
                {
                    name = fname,
                    type = ftype,
                    isStatic = (fd.Attributes & FieldAttributes.Static) != 0,
                    isConst = (fd.Attributes & FieldAttributes.Literal) != 0
                });
            }
            fields.Sort((a, b) => string.CompareOrdinal(a.name, b.name));

            dump.types.Add(new BoundTypeInfo
            {
                fullName = fullName,
                @namespace = ns,
                name = name,
                kind = kind,
                unrealPath = unrealPath,
                unrealAttr = unrealAttr,
                isPublic = isPublic,
                isAbstract = isAbstract,
                isStatic = isStatic,
                methods = methods,
                properties = props,
                fields = fields
            });
        }

        dump.types.Sort((a, b) =>
        {
            int c = string.CompareOrdinal(a.unrealPath ?? "", b.unrealPath ?? "");
            return c != 0 ? c : string.CompareOrdinal(a.fullName, b.fullName);
        });
        dump.exportedTypes = dump.types.Count;
        return dump;
    }

    static int Main(string[] args)
    {
        if (args.Length < 1)
        {
            Console.Error.WriteLine("Usage: ReflectBindings <assembly.dll> [--all-public] [--out <output.json>]");
            return 2;
        }
        string dllPath = Path.GetFullPath(args[0]);
        bool includeAll = false;
        string outPath = null;
        for (int i = 1; i < args.Length; i++)
        {
            if (args[i] == "--all-public") includeAll = true;
            else if (args[i] == "--out" && i + 1 < args.Length) outPath = args[++i];
        }
        if (!File.Exists(dllPath))
        {
            Console.Error.WriteLine("ERROR: Assembly not found: " + dllPath);
            return 1;
        }

        var dump = InspectAssembly(dllPath, includeAll);
        var opts = new JsonSerializerOptions { WriteIndented = false };
        string json = JsonSerializer.Serialize(dump, opts);
        if (!string.IsNullOrEmpty(outPath))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath))!);
            File.WriteAllText(outPath, json, new UTF8Encoding(false));
        }
        else
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.WriteLine(json);
        }
        return 0;
    }
}
