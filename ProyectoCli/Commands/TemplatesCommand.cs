using System.CommandLine;

namespace ProyectoCli.Commands;

public static class TemplatesCommand
{
    private static readonly (string Stack, string Tecnologias, string Descripcion)[] Stacks =
    [
        ("fastapi", "Python, FastAPI, SQLAlchemy, Uvicorn", "API REST con Python y base de datos SQL"),
        ("react",   "React, Bootstrap 5",                   "Frontend SPA con componentes y estilos"),
        ("dotnet",  "ASP.NET Core",                         "API o web app con el ecosistema .NET"),
        ("docker",  "Dockerfile, docker-compose.yml",       "Contenedor listo para despliegue"),
    ];

    public static Command Build()
    {
        var listOpt = new Option<bool>("--list") { Description = "Lista todos los stacks disponibles" };

        var cmd = new Command("templates", "Gestión de plantillas de proyecto");
        cmd.Add(listOpt);
        cmd.SetAction(pr => Run(pr.GetValue(listOpt)));
        return cmd;
    }

    private static void Run(bool list)
    {
        if (!list)
        {
            Console.WriteLine("Usa: Shingeki_nK templates --list");
            return;
        }

        Console.WriteLine("📦 Stacks disponibles:\n");
        Console.WriteLine($"  {"Stack",-10} {"Tecnologías",-40} Descripción");
        Console.WriteLine($"  {new string('-', 80)}");
        foreach (var (stack, tech, desc) in Stacks)
            Console.WriteLine($"  {stack,-10} {tech,-40} {desc}");
    }
}
