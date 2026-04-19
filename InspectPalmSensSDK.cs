using System.Reflection;

var dllPath = @"C:\Users\saiet\Downloads\maui-1.2.3\PSLibraries\PalmSens.Core.Simplified.WinUi\bin\Debug\net9.0-windows10.0.19041.0\PalmSens.Core.Simplified.dll";

try
{
    var assembly = Assembly.LoadFrom(dllPath);
    Console.WriteLine($"Assembly: {assembly.FullName}");
    Console.WriteLine($"\nTypes found: {assembly.GetTypes().Length}\n");
    
    foreach (var type in assembly.GetTypes().OrderBy(t => t.FullName))
    {
        Console.WriteLine($"{type.FullName}");
        
        // Show public static methods
        var staticMethods = type.GetMethods(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);
        if (staticMethods.Any())
        {
            Console.WriteLine($"  Static Methods:");
            foreach (var method in staticMethods)
            {
                Console.WriteLine($"    - {method.Name}()");
            }
        }
    }
}
catch (Exception ex)
{
    Console.WriteLine($"Error: {ex.Message}");
}
