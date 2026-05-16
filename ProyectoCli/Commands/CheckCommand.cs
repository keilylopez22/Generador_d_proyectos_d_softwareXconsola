using System.CommandLine;
using ProyectoCli.Compiler;

namespace ProyectoCli.Commands;

public static class CheckCommand
{
    public static Command Build()
    {
        var fileArg = new Argument<FileInfo>("archivo") { Description = "Archivo .scf a validar" };

        var cmd = new Command("check", "Valida la sintaxis y semántica de un archivo .scf sin generar archivos");
        cmd.Add(fileArg);
        cmd.SetAction(pr => Run(pr.GetValue(fileArg)!));
        return cmd;
    }

    private static void Run(FileInfo archivo)
    {
        if (!archivo.Exists)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"[Error] No se encontró el archivo: {archivo.FullName}");
            Console.ResetColor();
            return;
        }

        
        Console.WriteLine($" Validando '{archivo.Name}'...");

        string codigoFuente = File.ReadAllText(archivo.FullName);
        //texto a lexer
        var lexer = new ProyectoCli.Compiler.Lexer(codigoFuente);

        var tokens = lexer.Tokenize();

        if (tokens == null)
            {
                return; 
            }

        // TODO: invocar Lexer → Parser → Semántica (sin generación)
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.ResetColor();
       
        foreach (var token in tokens)
        {
            Console.WriteLine($"  {token}");
        }
    }
}
