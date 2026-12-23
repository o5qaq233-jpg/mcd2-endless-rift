using System.Reflection;
var asm = Assembly.LoadFrom(args[0]);
Type[] types;
try { types = asm.GetTypes(); } catch (ReflectionTypeLoadException e) { types = e.Types.Where(t => t != null).ToArray(); Console.WriteLine("partial load: " + e.Types.Count(t => t == null)); }
if (args.Length == 1) { foreach (var t in types.Where(t => t.Name.Contains("Enhanced")).Take(60)) Console.WriteLine("T " + t.FullName); return; }
string[] want = args.Skip(1).ToArray();
foreach (var t in types)
{
    if (!want.Any(w => t.FullName == w || t.Name == w)) continue;
    if (t.IsEnum) { Console.WriteLine("ENUM " + t.FullName + " : " + string.Join(", ", Enum.GetNames(t).Select(n => n + "=" + Convert.ToInt64(Enum.Parse(t, n))))); continue; }
    Console.WriteLine("TYPE " + t.FullName + " : " + t.BaseType);
    foreach (var m in t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
        Console.WriteLine("  M " + m.ReturnType.ToString() + " " + m.Name + "(" + string.Join(", ", m.GetParameters().Select(p => p.ParameterType.ToString() + " " + p.Name)) + ")");
    foreach (var p in t.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
        Console.WriteLine("  P " + p.PropertyType.ToString() + " " + p.Name);
    foreach (var f in t.GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
        Console.WriteLine("  F " + f.FieldType.ToString() + " " + f.Name);
}
