using System.CommandLine;
using ProyectoCli.Compiler;
using System.IO;
using System.Linq;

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

        foreach (var token in tokens)
        {
            Console.WriteLine($"  {token}");
        }
        //Validación Sintáctica con Parser
        try
        {
            var parser = new Parser(tokens);
            var ast = parser.Parse(); // Genera tu árbol estructurado

            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("\n[Éxito] Análisis Sintáctico (Parser) completado sin errores.");
            Console.ResetColor();

            var semanticAnalyzer = new SemanticAnalyzer();
            var errorSemanticos = semanticAnalyzer.Analyze(ast);

            if(errorSemanticos.Any())
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"\n[Fallo] Se encontraron {errorSemanticos.Count} errores semánticos:");
                foreach (var error in errorSemanticos)
                {
                    Console.WriteLine($" {error}");
                }
                Console.ResetColor();
                return;
            }
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("[Éxito] Análisis Semántico completado sin errores.");
            Console.ResetColor();
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"\n{ex.Message}"); // Imprime el error sintáctico con línea y columna
            Console.ResetColor();
        }
    }
}
