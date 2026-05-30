using System.CommandLine;

namespace ProyectoCli.Commands;

public static class TemplatesCommand
{
    // Catálogo de plantillas disponibles con su información detallada
    private static readonly List<PlantillaInfo> Plantillas =
    [
        new PlantillaInfo(
            "fastapi",
            "Python 3.12, FastAPI, SQLAlchemy, Uvicorn",
            "API REST moderna con Python, base de datos SQL y documentación automática",
            ["main.py", "models.py", "requirements.txt", "Dockerfile", "docker-compose.yml"],
            ["src/", "src/routes/", "tests/"],
            8000,
            "Shingeki_nK build mi_api.scf --output ./mi-api"
        ),
        new PlantillaInfo(
            "react",
            "React 18, Bootstrap 5, Node.js",
            "Frontend SPA con componentes reutilizables y estilos modernos",
            ["src/App.jsx", "src/main.jsx", "index.html", "package.json", "vite.config.js"],
            ["src/", "public/", "src/components/"],
            3000,
            "Shingeki_nK build mi_frontend.scf --output ./mi-frontend"
        ),
        new PlantillaInfo(
            "dotnet",
            "ASP.NET Core 8, C#, OpenAPI/Swagger",
            "API o aplicación web con el ecosistema .NET y documentación integrada",
            ["Program.cs", "*.csproj", "Dockerfile", "docker-compose.yml"],
            ["Controllers/", "Models/", "Services/"],
            5000,
            "Shingeki_nK build mi_app.scf --output ./mi-app"
        ),
        new PlantillaInfo(
            "docker",
            "Docker, docker-compose",
            "Contenedor listo para despliegue, ideal para cualquier servicio",
            ["Dockerfile", "docker-compose.yml", ".dockerignore"],
            ["config/", "scripts/"],
            80,
            "Shingeki_nK build mi_contenedor.scf --output ./mi-contenedor"
        ),
    ];

    public static Command Build()
    {
        var listOpt = new Option<bool>("--list")   { Description = "Lista todos los stacks disponibles" };
        var infoOpt = new Option<string>("--info") { Description = "Muestra detalles de un stack específico (ej: --info fastapi)" };

        var cmd = new Command("templates", "Catálogo de plantillas de proyecto disponibles");
        cmd.Add(listOpt);
        cmd.Add(infoOpt);

        cmd.SetAction(pr => Run(
            pr.GetValue(listOpt),
            pr.GetValue(infoOpt)
        ));

        return cmd;
    }

    private static void Run(bool list, string? info)
    {
        // Si no se pasó ninguna opción, mostrar ayuda rápida
        if (!list && string.IsNullOrEmpty(info))
        {
            Console.WriteLine("Uso:");
            Console.WriteLine("  Shingeki_nK templates --list            Lista todos los stacks");
            Console.WriteLine("  Shingeki_nK templates --info <stack>    Muestra detalles de un stack");
            Console.WriteLine();
            Console.WriteLine("Stacks disponibles: fastapi, react, dotnet, docker");
            return;
        }

        // Mostrar info detallada de un stack en particular
        if (!string.IsNullOrEmpty(info))
        {
            MostrarDetalle(info.ToLower().Trim());
            return;
        }

        // Listar todos los stacks
        if (list)
        {
            MostrarLista();
        }
    }

    // Muestra la tabla general con todos los stacks
    private static void MostrarLista()
    {
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("  Plantillas disponibles en Shingeki_nK");
        Console.ResetColor();
        Console.WriteLine($"  {new string('-', 85)}");
        Console.WriteLine();

        Console.WriteLine($"  {"Stack",-10} {"Tecnologias",-42} {"Puerto",-8} Descripcion");
        Console.WriteLine($"  {new string('-', 85)}");

        foreach (var p in Plantillas)
        {
            Console.Write("  ");
            Console.ForegroundColor = ConsoleColor.Green;
            Console.Write($"{p.Nombre,-10}");
            Console.ResetColor();
            Console.WriteLine($" {p.Tecnologias,-42} {p.Puerto,-8} {p.Descripcion}");
        }

        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine("  Tip: usa --info <stack> para ver la estructura de archivos de cada plantilla.");
        Console.WriteLine("  Ej:  Shingeki_nK templates --info fastapi");
        Console.ResetColor();
        Console.WriteLine();
    }

    // Muestra los detalles completos de un stack específico
    private static void MostrarDetalle(string nombre)
    {
        var plantilla = Plantillas.FirstOrDefault(p => p.Nombre == nombre);

        if (plantilla is null)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"  [Error] Stack '{nombre}' no encontrado.");
            Console.ResetColor();
            Console.WriteLine($"  Stacks disponibles: {string.Join(", ", Plantillas.Select(p => p.Nombre))}");
            return;
        }

        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"  Plantilla: {plantilla.Nombre.ToUpper()}");
        Console.ResetColor();
        Console.WriteLine($"  {new string('-', 60)}");

        Console.WriteLine($"  Tecnologias : {plantilla.Tecnologias}");
        Console.WriteLine($"  Descripcion : {plantilla.Descripcion}");
        Console.WriteLine($"  Puerto base : {plantilla.Puerto}");

        Console.WriteLine();
        Console.WriteLine("  Carpetas generadas:");
        foreach (var carpeta in plantilla.Carpetas)
        {
            Console.ForegroundColor = ConsoleColor.Blue;
            Console.Write("    [DIR] ");
            Console.ResetColor();
            Console.WriteLine(carpeta);
        }

        Console.WriteLine();
        Console.WriteLine("  Archivos generados:");
        foreach (var archivo in plantilla.Archivos)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.Write("    [FILE] ");
            Console.ResetColor();
            Console.WriteLine(archivo);
        }

        Console.WriteLine();
        Console.WriteLine("  Ejemplo de uso:");
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine($"    {plantilla.Ejemplo}");
        Console.ResetColor();
        Console.WriteLine();
    }
}

// Modelo que representa la información de cada plantilla
internal record PlantillaInfo(
    string Nombre,
    string Tecnologias,
    string Descripcion,
    string[] Archivos,
    string[] Carpetas,
    int Puerto,
    string Ejemplo
);
