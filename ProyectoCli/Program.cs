using System.CommandLine;
using ProyectoCli.Commands;

var root = new RootCommand("Shingeki_nK — Generador de proyectos de software");

root.Add(InitCommand.Build());
root.Add(BuildCommand.Build());
root.Add(CheckCommand.Build());
root.Add(TemplatesCommand.Build());

return await root.Parse(args).InvokeAsync();
