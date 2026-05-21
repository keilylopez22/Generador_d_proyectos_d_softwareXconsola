using System;
using System.Collections.Generic;
using System.Linq;

namespace ProyectoCli.Compiler
{
    public class SemanticError
    {
        public string Message { get; set; } = string.Empty;
        public int Line { get; set; }
        public int Column { get; set; }

        public override string ToString() => $"[Error semántico] — {Message}";
    }

    public class SemanticAnalyzer
    {
        private readonly List<SemanticError> _errors = new List<SemanticError>();
        private string _projectType = string.Empty;

        private readonly HashSet<string> _definedFolders = new HashSet<string>();
        private readonly HashSet<string> _definedFiles = new HashSet<string>();
        private readonly Dictionary<string, string> _definedDependencies = new Dictionary<string, string>();
        private readonly HashSet<string> _validStacks = new HashSet<string> { "fastapi", "react", "dotnet", "docker" };
        private readonly HashSet<string> _reservedWindowsNames = new HashSet<string> { "con", "prn", "aux", "nul", "com1", "lpt1" };

        public List<SemanticError> Analyze(ProjectNode rootNode)
        {
            _errors.Clear();
            _definedFolders.Clear();
            _definedFiles.Clear();
            _definedDependencies.Clear();

            if (rootNode == null) return _errors;

            CollectMetadata(rootNode);

            //VALIDACIONES LÓGICAS EN CASCADA
            ValidateProjectHeader(rootNode);
            ValidateDependencies();
            ValidateStructureRules(); 
            ValidateServiceBlock(rootNode);

            return _errors;
        }

        private void CollectMetadata(ProjectNode root)
        {
            _projectType = root.Type?.ToLower() ?? string.Empty;

            if (root.Dependencies != null && root.Dependencies.Items != null)
            {
                foreach (var dep in root.Dependencies.Items)
                {
                    if (!_definedDependencies.ContainsKey(dep.Key))
                        _definedDependencies.Add(dep.Key, dep.Value);
                }
            }

            if (root.Structure != null && root.Structure.Elements != null)
            {
                ExtractStructureElements(root.Structure.Elements);
            }
        }

        private void ExtractStructureElements(List<StructureElementNode> elements)
        {
            foreach (var element in elements)
            {
                if (element is FolderNode folder)
                {
                    _definedFolders.Add(folder.Name);
                    if (folder.Children != null)
                        ExtractStructureElements(folder.Children);
                }
                else if (element is FileNode file)
                {
                    _definedFiles.Add(file.Name);

                    // Validación de nombres reservados de Windows
                    if (_reservedWindowsNames.Contains(file.Name.ToLower()))
                    {
                        _errors.Add(new SemanticError
                        {
                            Message = $"El nombre de archivo '{file.Name}' es una palabra reservada del sistema operativo y causará fallos en el despliegue."
                        });
                    }
                    if (string.IsNullOrWhiteSpace(file.Name))
                    {
                        _errors.Add(new SemanticError { Message = "Error de Estructura: Se detectó una declaración de archivo con un nombre vacío o compuesto solo por espacios." });
                    }
                }
            }
        }

        private void ValidateProjectHeader(ProjectNode root)
        {
            if (!_validStacks.Contains(_projectType))
            {
                _errors.Add(new SemanticError
                {
                    Message = $"El tipo de stack '{root.Type}' no es un stack válido. Soportados: {string.Join(", ", _validStacks)}."
                });
            }

            if (string.IsNullOrWhiteSpace(root.Version))
            {
                _errors.Add(new SemanticError { Message = "La versión del proyecto no puede estar vacía." });
            }
        }

        private void ValidateDependencies()
        {
            if (_projectType == "fastapi" && !_definedDependencies.ContainsKey("fastapi"))
            {
                _errors.Add(new SemanticError
                {
                    Message = "Conflicto de bloques: El stack del proyecto está definido como 'fastapi', pero no se especificó la dependencia 'fastapi' dentro del bloque 'dependencies'."
                });
            }

            foreach (var dep in _definedDependencies)
            {
                if (int.TryParse(dep.Value, out _))
                {
                    _errors.Add(new SemanticError
                    {
                        Message = $"Tipo de parámetro inválido en la dependencia '{dep.Key}': La versión debe ser una cadena de texto (ej. \"^2.0\" o \"latest\"), no un número pálido."
                    });
                }
            }
        }

        private void ValidateStructureRules()
        {
            // Validación de Extensiones cruzadas entre Stacks
            if (_projectType == "dotnet" && _definedFiles.Any(f => f.EndsWith(".py")))
            {
                _errors.Add(new SemanticError { Message = "Incoherencia de extensiones: Se detectaron archivos de Python (.py) en un proyecto configurado con el stack 'dotnet'." });
            }

            if (_projectType == "fastapi" && _definedFiles.Any(f => f.EndsWith(".cs")))
            {
                _errors.Add(new SemanticError { Message = "Incoherencia de extensiones: Se detectaron archivos de C# (.cs) en un proyecto configurado con el stack 'fastapi'." });
            }

            // Conflicto de Arquitectura Frontend vs Backend
            if (_projectType == "react" && _definedDependencies.Keys.Any(k => k.ToLower().Contains("microsoft") || k.ToLower().Contains("entityframework")))
            {
                _errors.Add(new SemanticError { Message = "Conflicto de arquitectura: No se pueden incluir dependencias de .NET Core en un proyecto con stack de frontend 'react'." });
            }
        }

        private void ValidateServiceBlock(ProjectNode root)
        {
            if (root.Service == null) return;

            var service = root.Service;

            if (service.Port == 0)
            {
                _errors.Add(new SemanticError
                {
                    Message = "El bloque 'service' requiere obligatoriamente definir la propiedad 'port' cuando el despliegue está activo."
                });
            }
            else if (service.Port < 1 || service.Port > 65535)
            {
                _errors.Add(new SemanticError
                {
                    Message = $"El puerto del servicio ({service.Port}) está fuera del rango permitido de red (1 - 65535)."
                });
            }
            else if (service.Port > 0 && service.Port < 1024)
            {
                _errors.Add(new SemanticError
                {
                    Message = $"Advertencia de Infraestructura: El puerto ({service.Port}) es un puerto reservado del sistema. Se recomienda usar puertos de usuario (ej. 3000, 5000, 8000) para evitar conflictos de privilegios."
                });
            }

            if (_projectType == "fastapi" && !_definedFiles.Contains("main.py"))
            {
                _errors.Add(new SemanticError
                {
                    Message = "Inconsistencia de arranque: El bloque 'service' no se puede configurar. El stack 'fastapi' depende de que exista un archivo llamado 'main.py' dentro del bloque 'structure'."
                });
            }

            // puertos de SQL Server, Postgres, MySQL, MongoDB por defecto
            int[] puertosBaseDatos = { 1433, 5432, 3306, 27017 };
            if (puertosBaseDatos.Contains(service.Port))
            {
                _errors.Add(new SemanticError
                {
                    Message = $"Conflicto potencial de Red: El puerto ({service.Port}) está reservado comúnmente para motores de bases de datos. Se recomienda cambiarlo para evitar colisiones en Docker."
                });
            }
        }
    }
}