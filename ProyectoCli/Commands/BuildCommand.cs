using System.CommandLine;
using ProyectoCli.Compiler;


namespace ProyectoCli.Commands;

public static class BuildCommand
{
    public static Command Build()
    {
        var fileArg = new Argument<FileInfo>("archivo") { Description = "Archivo .scf a compilar" };
        var outputOpt = new Option<string>("--output") { Description = "Directorio de salida del proyecto generado" };

        var cmd = new Command("build", "Compila un archivo .scf y genera el proyecto");
        cmd.Add(fileArg);
        cmd.Add(outputOpt);
        cmd.SetAction(pr => Run(
            pr.GetValue(fileArg)!,
            pr.GetValue(outputOpt)
        ));
        return cmd;
    }

    private static void Run(FileInfo archivo, string? output)
    {
        if (!archivo.Exists)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"[Error] No se encontró el archivo: {archivo.FullName}");
            Console.ResetColor();
            return;
        }

        string destino = string.IsNullOrEmpty(output) ? Directory.GetCurrentDirectory() : output;
        Console.WriteLine($"  Compilando '{archivo.Name}' → '{destino}'");

        string codigoFuente = File.ReadAllText(archivo.FullName);

        var lexer = new ProyectoCli.Compiler.Lexer(codigoFuente);
        var tokens = lexer.Tokenize();

        if (tokens == null)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("[Compilación Abortada] Se encontraron errores léxicos en el archivo.");
            Console.ResetColor();
            return; 
        }
            // TODO: invocar Lexer → Parser → Semántica → Generación
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("[build] Compilador pendiente de implementación.");
        Console.ResetColor();
    }
}
