using System.CommandLine;

namespace ProyectoCli.Commands;

public static class InitCommand
{
    public static Command Build()
    {
        var cmd = new Command("init", "Asistente interactivo para crear un archivo .scf");
        cmd.SetAction(_ => Run());
        return cmd;
    }

    private static void Run()
    {
        Console.WriteLine("=== Asistente de configuración de proyecto ===\n");

        string name = Prompt("Nombre del proyecto", "MiProyecto");
        string type = PromptOption("Stack del proyecto", ["fastapi", "react", "dotnet", "docker"], "fastapi");
        string version = Prompt("Versión", "1.0");
        int port = int.TryParse(Prompt("Puerto del servicio", "8000"), out var p) ? p : 8000;

        Console.WriteLine("\nDependencias (escribe nombre:versión, deja vacío para terminar):");
        var deps = new List<string>();
        while (true)
        {
            Console.Write("  > ");
            var dep = Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(dep)) break;
            deps.Add(dep);
        }

        Console.WriteLine("\nEstructura de carpetas (escribe nombre de carpeta, deja vacío para terminar):");
        var folders = new List<string>();
        while (true)
        {
            Console.Write("  > ");
            var folder = Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(folder)) break;
            folders.Add(folder);
        }

        var scf = GenerateScf(name, type, version, port, deps, folders);
        string fileName = $"{name.ToLower().Replace(" ", "_")}.scf";
        File.WriteAllText(fileName, scf);

        Console.WriteLine($"\n✅ Archivo '{fileName}' generado exitosamente.");
        Console.WriteLine($"   Siguiente paso: Shingeki_nK build {fileName}");
    }

    private static string Prompt(string label, string defaultValue)
    {
        Console.Write($"{label} [{defaultValue}]: ");
        var input = Console.ReadLine()?.Trim();
        return string.IsNullOrEmpty(input) ? defaultValue : input;
    }

    private static string PromptOption(string label, string[] options, string defaultValue)
    {
        Console.WriteLine($"{label}:");
        for (int i = 0; i < options.Length; i++)
            Console.WriteLine($"  {i + 1}. {options[i]}");
        Console.Write($"Elige [1-{options.Length}] (default: {defaultValue}): ");
        var input = Console.ReadLine()?.Trim();
        if (int.TryParse(input, out var idx) && idx >= 1 && idx <= options.Length)
            return options[idx - 1];
        return defaultValue;
    }

    private static string GenerateScf(string name, string type, string version, int port, List<string> deps, List<string> folders)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"project \"{name}\" {{");
        sb.AppendLine($"    type: {type}");
        sb.AppendLine($"    version: \"{version}\"");

        if (deps.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("    dependencies {");
            foreach (var dep in deps)
                sb.AppendLine($"        {dep}");
            sb.AppendLine("    }");
        }

        if (folders.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("    structure {");
            foreach (var folder in folders)
                sb.AppendLine($"        folder \"{folder}\" {{ }}");
            sb.AppendLine("    }");
        }

        sb.AppendLine();
        sb.AppendLine("    service {");
        sb.AppendLine($"        port: {port}");
        sb.AppendLine("        docker: true");
        sb.AppendLine("    }");
        sb.AppendLine("}");

        return sb.ToString();
    }
}
