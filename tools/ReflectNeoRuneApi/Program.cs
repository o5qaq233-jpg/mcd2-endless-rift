using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;

class Program
{
    static int Main(string[] args)
    {
        if (args.Length < 1)
        {
            Console.Error.WriteLine("usage: ReflectNeoRuneApi <NeoRune.Game.dll> [filter]");
            return 2;
        }
        string path = Path.GetFullPath(args[0]);
        string filter = args.Length > 1 ? args[1] : "";
        string dir = Path.GetDirectoryName(path);
        AssemblyLoadContext.Default.Resolving += (ctx, name) =>
        {
            string candidate = Path.Combine(dir, name.Name + ".dll");
            return File.Exists(candidate) ? ctx.LoadFromAssemblyPath(candidate) : null;
        };
        Assembly asm = Assembly.LoadFrom(path);
        Console.WriteLine("ASM " + asm.FullName);
        Type[] types;
        try { types = asm.GetTypes(); }
        catch (ReflectionTypeLoadException ex) { types = ex.Types.Where(t => t != null).ToArray(); }
        Console.WriteLine("TYPES " + types.Length);
        foreach (Type t in types)
        {
            string tn = t.FullName ?? "";
            if (filter.Length > 0 && tn.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0) continue;
            MethodInfo[] methods;
            try { methods = t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly); }
            catch { continue; }
            foreach (MethodInfo m in methods)
            {
                string mn = m.Name ?? "";
                string blob = tn + "." + mn;
                if (blob.IndexOf("Activate", StringComparison.OrdinalIgnoreCase) < 0 &&
                    blob.IndexOf("GiveAbility", StringComparison.OrdinalIgnoreCase) < 0 &&
                    blob.IndexOf("GameplayEvent", StringComparison.OrdinalIgnoreCase) < 0 &&
                    blob.IndexOf("SendSimple", StringComparison.OrdinalIgnoreCase) < 0) continue;
                string ps = string.Join(", ", m.GetParameters().Select(p => p.ParameterType.Name + " " + p.Name));
                Console.WriteLine(tn + "." + mn + "(" + ps + ") -> " + m.ReturnType.Name);
            }
            foreach (PropertyInfo p in t.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                Console.WriteLine(tn + "." + p.Name + " : " + p.PropertyType.Name);
            foreach (FieldInfo f in t.GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                Console.WriteLine(tn + "." + f.Name + " : " + f.FieldType.Name);
        }
        return 0;
    }
}
