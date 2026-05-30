using System.CommandLine;
using System.Text.RegularExpressions;

namespace ProyectoCli.Commands;

public static class BuildCommand
{
    public static Command Build()
    {
        var fileArg   = new Argument<FileInfo>("archivo") { Description = "Archivo .scf a compilar" };
        var outputOpt = new Option<string>("--output")   { Description = "Directorio de salida del proyecto generado" };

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

        string destino = string.IsNullOrEmpty(output)
            ? Directory.GetCurrentDirectory()
            : output;

        Console.WriteLine($"\n  Compilando '{archivo.Name}' → '{destino}'");

        // ── Fases 1-3: Lexer → Parser → Semántica ──────────────────
        // (implementadas por el resto del equipo; aquí se obtiene el
        //  ProjectConfig ya validado. Mientras no estén integradas,
        //  ScfParser hace un parsing directo del .scf para pruebas.)
        ProjectConfig? config = new ProjectConfig();
        try
        {
            string source = File.ReadAllText(archivo.FullName);
            
            // 1. Ejecutar Lexer real
            var lexer = new ProyectoCli.Compiler.Lexer(source);
            var tokens = lexer.Tokenize();
            if (tokens == null) return; // Error léxico ya reportado

            // 2. Ejecutar Parser real
            var parser = new ProyectoCli.Compiler.Parser(tokens);
            var ast = parser.Parse();

            config.Name = ast.Name;
            config.Type = ast.Type;
            config.Version = ast.Version;
            if (ast.Service != null)
            {
                config.Port = ast.Service.Port;
                config.Docker = ast.Service.Docker;
            }
            if (ast.Dependencies != null)
            {
                foreach (var dep in ast.Dependencies.Items)
                {
                    config.Dependencies.Add((dep.Key, dep.Value));
                }
            }

            if (ast.Structure != null)
            {
                config.Folders = MapFolders(ast.Structure.Elements);
            }
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"[Error de compilación] {ex.Message}");
            Console.ResetColor();
            return;
        }

        // ── Fase 4: Generación de Código ────────────────────────────
        CodeGenerator.Generate(config, destino);
        // ── Convierte el AST de estructura al modelo que usa CodeGenerator ──
        private static List<FolderNode> MapFolders(List<ProyectoCli.Compiler.StructureElementNode> elements)
        {
            var result = new List<FolderNode>();
            foreach (var element in elements)
            {
                if (element is ProyectoCli.Compiler.FolderNode astFolder)
                {
                    var node = new FolderNode { Name = astFolder.Name };
                    foreach (var child in astFolder.Children)
                    {
                        if (child is ProyectoCli.Compiler.FileNode fileNode)
                            node.Files.Add(fileNode.Name);
                        else if (child is ProyectoCli.Compiler.FolderNode)
                            node.SubFolders.AddRange(MapFolders(new List<ProyectoCli.Compiler.StructureElementNode> { child }));
                    }
                    result.Add(node);
                }
            }
            return result;
        }
    }
}

// ─────────────────────────────────────────────────────────────────────
//  Parser SCF interno — cubre el subset del DSL documentado.
//  Cuando el Lexer/Parser del equipo estén listos, este bloque
//  se reemplaza por la llamada a sus clases.
// ─────────────────────────────────────────────────────────────────────

internal static class ScfParser
{
    private static readonly HashSet<string> ValidStacks =
        ["fastapi", "react", "dotnet", "docker"];

    public static ProjectConfig Parse(string source, string fileName)
    {
        var config = new ProjectConfig();

        // ── Nombre del proyecto ──────────────────────────────────────
        var projectMatch = Regex.Match(source, @"project\s+""([^""]+)""");
        if (!projectMatch.Success)
            throw new Exception($"[Error sintáctico] Se esperaba 'project \"Nombre\"' en '{fileName}'");
        config.Name = projectMatch.Groups[1].Value;

        // ── Bloque raíz ─────────────────────────────────────────────
        int braceOpen = source.IndexOf('{');
        if (braceOpen < 0)
            throw new Exception("[Error sintáctico] Se esperaba '{' después de 'project'");
        string body = ExtractBlock(source, braceOpen);

        // ── type ────────────────────────────────────────────────────
        var typeMatch = Regex.Match(body, @"\btype\s*:\s*(\w+)");
        if (typeMatch.Success)
        {
            string t = typeMatch.Groups[1].Value.ToLower();
            if (!ValidStacks.Contains(t))
                throw new Exception($"[Error semántico] Tipo '{t}' no es un stack válido. Usa: {string.Join(", ", ValidStacks)}");
            config.Type = t;
        }

        // ── version ─────────────────────────────────────────────────
        var verMatch = Regex.Match(body, @"\bversion\s*:\s*""([^""]+)""");
        if (verMatch.Success)
            config.Version = verMatch.Groups[1].Value;

        // ── service (port / docker) ─────────────────────────────────
        var serviceMatch = Regex.Match(body, @"\bservice\s*\{([^}]*)\}", RegexOptions.Singleline);
        if (serviceMatch.Success)
        {
            string svc = serviceMatch.Groups[1].Value;

            var portMatch = Regex.Match(svc, @"\bport\s*:\s*(\d+)");
            if (portMatch.Success && int.TryParse(portMatch.Groups[1].Value, out int p))
            {
                if (p < 1 || p > 65535)
                    throw new Exception($"[Error semántico] Puerto {p} fuera del rango válido (1-65535)");
                config.Port = p;
            }

            var dockerMatch = Regex.Match(svc, @"\bdocker\s*:\s*(true|false)");
            if (dockerMatch.Success)
                config.Docker = dockerMatch.Groups[1].Value == "true";
        }

        // ── dependencies ────────────────────────────────────────────
        var depsMatch = Regex.Match(body, @"\bdependencies\s*\{([^}]*)\}", RegexOptions.Singleline);
        if (depsMatch.Success)
        {
            string depsBlock = depsMatch.Groups[1].Value;
            foreach (Match dep in Regex.Matches(depsBlock, @"(\w[\w\-\.]*)\s*:\s*""([^""]+)"""))
                config.Dependencies.Add((dep.Groups[1].Value, dep.Groups[2].Value));
        }

        // ── structure ───────────────────────────────────────────────
        var structMatch = Regex.Match(body, @"\bstructure\s*\{", RegexOptions.Singleline);
        if (structMatch.Success)
        {
            int structStart = structMatch.Index + structMatch.Length - 1;
            string structBlock = ExtractBlock(body, structStart);
            config.Folders = ParseFolders(structBlock);
        }

        return config;
    }

    private static List<FolderNode> ParseFolders(string block)
    {
        var result = new List<FolderNode>();
        int i = 0;
        while (i < block.Length)
        {
            var folderMatch = Regex.Match(block[i..], @"\bfolder\s+""([^""]+)""\s*\{");
            if (!folderMatch.Success) break;

            int openBrace = i + folderMatch.Index + folderMatch.Length - 1;
            string inner  = ExtractBlock(block, openBrace);

            var node = new FolderNode { Name = folderMatch.Groups[1].Value };

            foreach (Match fm in Regex.Matches(inner, @"\bfile\s+""([^""]+)"""))
                node.Files.Add(fm.Groups[1].Value);

            node.SubFolders = ParseFolders(inner);

            result.Add(node);
            i = openBrace + inner.Length + 2;
        }
        return result;
    }

    private static string ExtractBlock(string src, int openIdx)
    {
        int depth = 0;
        int start = openIdx;
        for (int k = openIdx; k < src.Length; k++)
        {
            if (src[k] == '{') depth++;
            else if (src[k] == '}')
            {
                depth--;
                if (depth == 0)
                    return src[(start + 1)..k];
            }
        }
        throw new Exception("[Error sintáctico] Bloque '{' sin cierre '}'");
    }
}
