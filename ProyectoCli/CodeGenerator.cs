using System.Text;
using System.Text.RegularExpressions;

namespace ProyectoCli;

/// <summary>
/// Fase 4 del compilador: Generación de Código.
/// Recibe el AST validado (ProjectConfig) y emite en disco:
///   - La estructura de carpetas y archivos base declarados en <structure>
///   - Archivos de dependencias según el stack (requirements.txt / package.json / .csproj)
///   - Dockerfile y docker-compose.yml si docker: true
///   - Un archivo de arranque principal según el stack
/// </summary>
public static class CodeGenerator
{
    // ─────────────────────────────────────────────────────────────────
    //  Punto de entrada
    // ─────────────────────────────────────────────────────────────────

    public static void Generate(ProjectConfig config, string outputDir)
    {
        string root = Path.Combine(outputDir, SanitizeName(config.Name));

        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"  Generando proyecto '{config.Name}' en: {root}");
        Console.ResetColor();
        Console.WriteLine();

        // 1. Crear raíz del proyecto
        CreateDir(root);

        // 2. Estructura declarada en <structure>
        foreach (var folder in config.Folders)
            GenerateFolder(root, folder);

        // 3. Archivos de dependencias según stack
        GenerateDependencyFile(config, root);

        // 4. Archivo principal de arranque
        GenerateEntryPoint(config, root);

        // 5. Docker
        if (config.Docker)
        {
            GenerateDockerfile(config, root);
            GenerateDockerCompose(config, root);
        }

        // ─── Resumen ───
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("  Proyecto generado exitosamente.");
        Console.ResetColor();
        Console.WriteLine();
        Console.WriteLine("  Archivos creados:");
        PrintTree(root, "  ");

        if (config.Docker)
        {
            Console.WriteLine();
            Console.WriteLine("  Para ejecutar con Docker:");
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine($"    cd {root}");
            Console.WriteLine("    docker-compose up --build");
            Console.ResetColor();
        }
    }

    // ─────────────────────────────────────────────────────────────────
    //  Estructura de carpetas / archivos declarados en .scf
    // ─────────────────────────────────────────────────────────────────

    private static void GenerateFolder(string parent, FolderNode folder)
    {
        string path = Path.Combine(parent, folder.Name);
        CreateDir(path);

        foreach (var file in folder.Files)
            GenerateSourceFile(path, file, folder.Name);

        foreach (var sub in folder.SubFolders)
            GenerateFolder(path, sub);
    }

    private static void GenerateSourceFile(string dir, string fileName, string folderHint)
    {
        string path = Path.Combine(dir, fileName);
        string content = BuildFileContent(fileName, folderHint);
        WriteFile(path, content);
    }

    /// <summary>
    /// Genera contenido base mínimo para un archivo según su extensión.
    /// </summary>
    private static string BuildFileContent(string fileName, string folderHint)
    {
        string ext = Path.GetExtension(fileName).ToLowerInvariant();
        string name = Path.GetFileNameWithoutExtension(fileName);

        return ext switch
        {
            ".py"   => $"# {fileName}\n",
            ".js"   => $"// {fileName}\n",
            ".ts"   => $"// {fileName}\n",
            ".jsx"  => $"// {fileName}\nexport default function {ToPascalCase(name)}() {{\n  return <div>{name}</div>;\n}}\n",
            ".tsx"  => $"// {fileName}\nexport default function {ToPascalCase(name)}(): JSX.Element {{\n  return <div>{name}</div>;\n}}\n",
            ".cs"   => $"namespace App;\n\npublic class {ToPascalCase(name)}\n{{\n}}\n",
            ".html" => $"<!DOCTYPE html>\n<html lang=\"es\">\n<head><meta charset=\"UTF-8\"><title>{name}</title></head>\n<body>\n</body>\n</html>\n",
            ".css"  => $"/* {fileName} */\n",
            ".json" => "{}\n",
            ".md"   => $"# {name}\n",
            ".env"  => "# Variables de entorno\n",
            _       => $"# {fileName}\n"
        };
    }

    // ─────────────────────────────────────────────────────────────────
    //  Archivos de dependencias según stack
    // ─────────────────────────────────────────────────────────────────

    private static void GenerateDependencyFile(ProjectConfig config, string root)
    {
        switch (config.Type)
        {
            case "fastapi":
                GeneratePythonRequirements(config, root);
                break;
            case "react":
                GeneratePackageJson(config, root);
                break;
            case "dotnet":
                GenerateCsproj(config, root);
                break;
            case "docker":
                // Solo Docker; no hay gestor de paquetes de aplicación
                break;
        }
    }

    private static void GeneratePythonRequirements(ProjectConfig config, string root)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# requirements.txt — generado por Shingeki_nK");
        sb.AppendLine("fastapi>=0.110.0");
        sb.AppendLine("uvicorn[standard]>=0.29.0");
        sb.AppendLine("sqlalchemy>=2.0.0");

        foreach (var (pkg, ver) in config.Dependencies)
        {
            // Evitar duplicados con los predeterminados
            if (pkg is "fastapi" or "uvicorn" or "sqlalchemy") continue;
            string line = string.IsNullOrEmpty(ver) || ver == "latest" ? pkg : $"{pkg}>={ver.TrimStart('^', '~')}";
            sb.AppendLine(line);
        }

        WriteFile(Path.Combine(root, "requirements.txt"), sb.ToString());
    }

    private static void GeneratePackageJson(ProjectConfig config, string root)
    {
        var deps = new Dictionary<string, string>
        {
            ["react"]     = "^18.2.0",
            ["react-dom"] = "^18.2.0",
            ["bootstrap"] = "^5.3.0"
        };

        foreach (var (pkg, ver) in config.Dependencies)
        {
            if (deps.ContainsKey(pkg)) continue;
            deps[pkg] = string.IsNullOrEmpty(ver) || ver == "latest" ? "*" : ver;
        }

        var devDeps = new Dictionary<string, string>
        {
            ["vite"]                  = "^5.2.0",
            ["@vitejs/plugin-react"]  = "^4.2.0"
        };

        string depsJson    = string.Join(",\n", deps.Select(kv    => $"    \"{kv.Key}\": \"{kv.Value}\""));
        string devDepsJson = string.Join(",\n", devDeps.Select(kv => $"    \"{kv.Key}\": \"{kv.Value}\""));

        string json =
            "{\n" +
            $"  \"name\": \"{SanitizeName(config.Name)}\",\n" +
            $"  \"version\": \"{config.Version}\",\n" +
            "  \"private\": true,\n" +
            "  \"dependencies\": {\n" +
            depsJson + "\n" +
            "  },\n" +
            "  \"devDependencies\": {\n" +
            devDepsJson + "\n" +
            "  },\n" +
            "  \"scripts\": {\n" +
            "    \"dev\": \"vite\",\n" +
            "    \"build\": \"vite build\",\n" +
            "    \"preview\": \"vite preview\"\n" +
            "  }\n" +
            "}\n";

        WriteFile(Path.Combine(root, "package.json"), json);
        WriteFile(Path.Combine(root, "vite.config.js"), BuildViteConfig());
    }

    private static string BuildViteConfig() =>
        "import { defineConfig } from 'vite';\n" +
        "import react from '@vitejs/plugin-react';\n" +
        "\n" +
        "export default defineConfig({\n" +
        "  plugins: [react()],\n" +
        "});\n";

    private static void GenerateCsproj(ProjectConfig config, string root)
    {
        var pkgRefs = new StringBuilder();
        pkgRefs.AppendLine("    <PackageReference Include=\"Microsoft.AspNetCore.OpenApi\" Version=\"8.0.0\" />");

        foreach (var (pkg, ver) in config.Dependencies)
        {
            if (pkg == "Microsoft.AspNetCore.OpenApi") continue;
            string v = string.IsNullOrEmpty(ver) || ver == "latest" ? "*" : ver.TrimStart('^', '~');
            pkgRefs.AppendLine($"    <PackageReference Include=\"{pkg}\" Version=\"{v}\" />");
        }

        string csproj =
            $@"<Project Sdk=""Microsoft.NET.Sdk.Web"">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <AssemblyName>{ToPascalCase(config.Name)}</AssemblyName>
    <Version>{config.Version}</Version>
  </PropertyGroup>
  <ItemGroup>
{pkgRefs}  </ItemGroup>
</Project>
";
        WriteFile(Path.Combine(root, $"{ToPascalCase(config.Name)}.csproj"), csproj);
    }

    // ─────────────────────────────────────────────────────────────────
    //  Archivo de arranque principal (entry point)
    // ─────────────────────────────────────────────────────────────────

    private static void GenerateEntryPoint(ProjectConfig config, string root)
    {
        switch (config.Type)
        {
            case "fastapi":
                // Buscar si el usuario declaró src/main.py; si no, crear en raíz
                string pyPath = FindOrDefault(root, "main.py", root);
                if (!File.Exists(pyPath))
                    WriteFile(pyPath, BuildFastapiMain(config));
                else
                    // Enriquecer el archivo vacío que generamos antes
                    WriteFile(pyPath, BuildFastapiMain(config));
                break;

            case "react":
                string srcDir = Path.Combine(root, "src");
                CreateDir(srcDir);
                WriteFile(Path.Combine(srcDir, "App.jsx"), BuildReactApp(config));
                WriteFile(Path.Combine(srcDir, "index.jsx"), BuildReactIndex());
                WriteFile(Path.Combine(root, "public", "index.html"), BuildReactHtml(config));
                CreateDir(Path.Combine(root, "public"));
                WriteFile(Path.Combine(root, "public", "index.html"), BuildReactHtml(config));
                break;

            case "dotnet":
                string progPath = Path.Combine(root, "Program.cs");
                if (!File.Exists(progPath))
                    WriteFile(progPath, BuildDotnetMain(config));
                break;

            case "docker":
                // Solo Dockerfile; no hay entry point de app
                break;
        }
    }

    private static string BuildFastapiMain(ProjectConfig config)
    {
        return
"# main.py — generado por Shingeki_nK\n" +
"from fastapi import FastAPI\n" +
"\n" +
$"app = FastAPI(title=\"{config.Name}\", version=\"{config.Version}\")\n" +
"\n" +
"\n" +
"@app.get(\"/\")\n" +
"def root():\n" +
$"    return {{\"message\": \"Hola desde {config.Name}\"}}\n" +
"\n" +
"\n" +
"if __name__ == \"__main__\":\n" +
"    import uvicorn\n" +
$"    uvicorn.run(\"main:app\", host=\"0.0.0.0\", port={config.Port}, reload=True)\n";
    }

    private static string BuildReactApp(ProjectConfig config) =>
        $@"// App.jsx — generado por Shingeki_nK
import React from 'react';
import 'bootstrap/dist/css/bootstrap.min.css';

export default function App() {{
  return (
    <div className=""container mt-5"">
      <h1>{config.Name}</h1>
      <p className=""text-muted"">v{config.Version}</p>
    </div>
  );
}}
";

    private static string BuildReactIndex() =>
        @"// index.jsx — generado por Shingeki_nK
import React from 'react';
import ReactDOM from 'react-dom/client';
import App from './App';

ReactDOM.createRoot(document.getElementById('root')).render(
  <React.StrictMode>
    <App />
  </React.StrictMode>
);
";

    private static string BuildReactHtml(ProjectConfig config) =>
        $@"<!DOCTYPE html>
<html lang=""es"">
<head>
  <meta charset=""UTF-8"" />
  <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"" />
  <title>{config.Name}</title>
</head>
<body>
  <div id=""root""></div>
</body>
</html>
";

    private static string BuildDotnetMain(ProjectConfig config) =>
        $@"// Program.cs — generado por Shingeki_nK
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();

var app = builder.Build();
app.MapOpenApi();

app.MapGet(""/"", () => new {{ message = ""Hola desde {config.Name}"", version = ""{config.Version}"" }});

app.Run(""http://0.0.0.0:{config.Port}"");
";

    // ─────────────────────────────────────────────────────────────────
    //  Docker
    // ─────────────────────────────────────────────────────────────────

    private static void GenerateDockerfile(ProjectConfig config, string root)
    {
        string content = config.Type switch
        {
            "fastapi" => BuildDockerfilePython(config),
            "react"   => BuildDockerfileReact(config),
            "dotnet"  => BuildDockerfileDotnet(config),
            _         => BuildDockerfileGeneric(config)
        };
        WriteFile(Path.Combine(root, "Dockerfile"), content);
    }

    private static string BuildDockerfilePython(ProjectConfig c) =>
        $@"# Dockerfile — generado por Shingeki_nK
FROM python:3.12-slim

WORKDIR /app

COPY requirements.txt .
RUN pip install --no-cache-dir -r requirements.txt

COPY . .

EXPOSE {c.Port}

CMD [""uvicorn"", ""main:app"", ""--host"", ""0.0.0.0"", ""--port"", ""{c.Port}""]
";

    private static string BuildDockerfileReact(ProjectConfig c) =>
"# Dockerfile — generado por Shingeki_nK\n" +
"FROM node:20-alpine AS build\n" +
"WORKDIR /app\n" +
"COPY package*.json ./\n" +
"RUN npm ci\n" +
"COPY . .\n" +
"RUN npm run build\n" +
"\n" +
"FROM nginx:alpine\n" +
"COPY --from=build /app/dist /usr/share/nginx/html\n" +
$"EXPOSE {c.Port}\n" +
"CMD [\"nginx\", \"-g\", \"daemon off;\"]\n";

    private static string BuildDockerfileDotnet(ProjectConfig c) =>
        $@"# Dockerfile — generado por Shingeki_nK
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE {c.Port}
ENTRYPOINT [""dotnet"", ""{ToPascalCase(c.Name)}.dll""]
";

    private static string BuildDockerfileGeneric(ProjectConfig c) =>
        $@"# Dockerfile — generado por Shingeki_nK
FROM ubuntu:22.04
WORKDIR /app
COPY . .
EXPOSE {c.Port}
CMD [""bash""]
";

    private static void GenerateDockerCompose(ProjectConfig config, string root)
    {
        string content =
            $@"# docker-compose.yml — generado por Shingeki_nK
version: ""3.9""

services:
  {SanitizeName(config.Name)}:
    build: .
    ports:
      - ""{config.Port}:{config.Port}""
    environment:
      - ENV=development
    restart: unless-stopped
";
        WriteFile(Path.Combine(root, "docker-compose.yml"), content);
    }

    // ─────────────────────────────────────────────────────────────────
    //  Helpers de I/O
    // ─────────────────────────────────────────────────────────────────

    private static void CreateDir(string path)
    {
        if (!Directory.Exists(path))
        {
            Directory.CreateDirectory(path);
            Log("DIR ", path, ConsoleColor.Blue);
        }
    }

    private static void WriteFile(string path, string content)
    {
        string? dir = Path.GetDirectoryName(path);
        if (dir is not null && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        File.WriteAllText(path, content, Encoding.UTF8);
        Log("FILE", path, ConsoleColor.Green);
    }

    private static void Log(string tag, string path, ConsoleColor color)
    {
        Console.ForegroundColor = color;
        Console.Write($"  [{tag}] ");
        Console.ResetColor();
        Console.WriteLine(path);
    }

    private static string FindOrDefault(string root, string fileName, string fallbackDir)
    {
        var found = Directory.GetFiles(root, fileName, SearchOption.AllDirectories).FirstOrDefault();
        return found ?? Path.Combine(fallbackDir, fileName);
    }

    private static void PrintTree(string dir, string indent)
    {
        foreach (var d in Directory.GetDirectories(dir))
        {
            Console.WriteLine($"{indent}{Path.GetFileName(d)}/");
            PrintTree(d, indent + "  ");
        }
        foreach (var f in Directory.GetFiles(dir))
            Console.WriteLine($"{indent}{Path.GetFileName(f)}");
    }

    // ─────────────────────────────────────────────────────────────────
    //  Utilidades de strings
    // ─────────────────────────────────────────────────────────────────

    private static string SanitizeName(string name) =>
        Regex.Replace(name.ToLower(), @"[^a-z0-9_\-]", "_");

    private static string ToPascalCase(string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        return string.Concat(s.Split(['_', '-', ' '], StringSplitOptions.RemoveEmptyEntries)
                              .Select(w => char.ToUpper(w[0]) + w[1..]));
    }
}

// ─────────────────────────────────────────────────────────────────────
//  Modelo de datos (AST simplificado) que el generador recibe
// ─────────────────────────────────────────────────────────────────────

public class ProjectConfig
{
    public string Name        { get; set; } = "MiProyecto";
    public string Type        { get; set; } = "fastapi";
    public string Version     { get; set; } = "1.0";
    public int    Port        { get; set; } = 8000;
    public bool   Docker      { get; set; } = true;
    public List<(string Package, string Version)> Dependencies { get; set; } = [];
    public List<FolderNode>                        Folders      { get; set; } = [];
}

public class FolderNode
{
    public string            Name       { get; set; } = "";
    public List<string>      Files      { get; set; } = [];
    public List<FolderNode>  SubFolders { get; set; } = [];
}
