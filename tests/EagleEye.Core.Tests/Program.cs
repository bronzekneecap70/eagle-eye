using System.Reflection;

// Every public static void method without parameters in a class whose name ends with "Tests" is a test.
var tests = Assembly.GetExecutingAssembly().GetTypes()
    .Where(t => t.Name.EndsWith("Tests", StringComparison.Ordinal))
    .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static)
        .Where(m => m.ReturnType == typeof(void) && m.GetParameters().Length == 0))
    .OrderBy(m => m.DeclaringType!.Name).ThenBy(m => m.Name)
    .ToList();

var failed = 0;
foreach (var test in tests)
{
    var name = $"{test.DeclaringType!.Name}.{test.Name}";
    try
    {
        test.Invoke(null, null);
        Console.WriteLine($"  pass  {name}");
    }
    catch (TargetInvocationException ex)
    {
        failed++;
        Console.WriteLine($"  FAIL  {name}: {ex.InnerException?.Message}");
    }
}

Console.WriteLine($"{tests.Count - failed}/{tests.Count} passed");
return failed == 0 ? 0 : 1;
