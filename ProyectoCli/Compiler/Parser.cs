using System;
using System.Collections.Generic;

namespace ProyectoCli.Compiler
{
    public class Parser
    {
        private readonly List<Token> _tokens;
        private int _position;

        public Parser(List<Token> tokens)
        {
            _tokens = tokens;
            _position = 0;
        }

        // ====== MÉTODOS AUXILIARES DEL PARSER ======

        // Devuelve el token actual
        private Token Current => _position < _tokens.Count ? _tokens[_position] : _tokens[^1];

        // Avanza al siguiente token y devuelve el anterior
        private Token NextToken()
        {
            var current = Current;
            _position++;
            return current;
        }

        // Valida que el token actual coincida con el tipo esperado, si no lanza error sintáctico
        private Token Match(TokenType expectedType, string context)
        {
            if (Current.Type == expectedType)
            {
                return NextToken();
            }

            throw new Exception($"[Error sintáctico] Línea {Current.Line}, col {Current.Column} — Se esperaba '{expectedType}' en {context} pero se encontró '{Current.Value}'");
        }

        // ====== MÉTODOS DE PARSEO (Análisis Sintáctico) ======

        public ProjectNode Parse()
        {
            var projectNode = new ProjectNode();

            // 1. Encabezado obligatorios: project "NombreDelProyecto" {
            Match(TokenType.Project, "el inicio del proyecto");
            projectNode.Name = Match(TokenType.StringLiteral, "el nombre del proyecto").Value;
            Match(TokenType.OpenBrace, "la apertura del bloque proyecto");

            // 2. Procesar las propiedades y bloques internos del proyecto
            while (Current.Type != TokenType.CloseBrace && Current.Type != TokenType.EOF)
            {
                switch (Current.Type)
                {
                    case TokenType.Type:
                        NextToken(); // consumir 'type'
                        Match(TokenType.Colon, "la asignación de type");
                        // El stack puede venir como Identifier (ej: fastapi) o StringLiteral
                        if (Current.Type == TokenType.Identifier || Current.Type == TokenType.StringLiteral)
                        {
                            projectNode.Type = NextToken().Value;
                        }
                        else
                        {
                            throw new Exception($"[Error sintáctico] Línea {Current.Line}, col {Current.Column} — Se esperaba un identificador o texto para el tipo de stack.");
                        }
                        break;

                    case TokenType.Version:
                        NextToken(); // consumir 'version'
                        Match(TokenType.Colon, "la asignación de version");
                        projectNode.Version = Match(TokenType.StringLiteral, "el valor de la versión").Value;
                        break;

                    case TokenType.Dependencies:
                        projectNode.Dependencies = ParseDependencies();
                        break;

                    case TokenType.Structure:
                        projectNode.Structure = ParseStructure();
                        break;

                    case TokenType.Service:
                        projectNode.Service = ParseService();
                        break;

                    default:
                        throw new Exception($"[Error sintáctico] Línea {Current.Line}, col {Current.Column} — Elemento inesperado '{Current.Value}' dentro del cuerpo del proyecto.");
                }
            }

            Match(TokenType.CloseBrace, "el cierre del bloque proyecto");
            return projectNode;
        }

        private DependenciesNode ParseDependencies()
        {
            var node = new DependenciesNode();
    Match(TokenType.Dependencies, "el bloque de dependencias");
    Match(TokenType.OpenBrace, "la apertura de dependencias");

    // Mientras no encontremos la llave de cierre '}' ni lleguemos al final del archivo
    while (Current.Type != TokenType.CloseBrace && Current.Type != TokenType.EOF)
    {
        // 1. Leer el nombre de la dependencia (ej: "sqlalchemy")
        string depName = Match(TokenType.Identifier, "el nombre de la dependencia").Value;
        
        // 2. Leer los dos puntos ":"
        Match(TokenType.Colon, "la asignación de la dependencia");
        
        // 3. Leer el texto de la versión (ej: "^2.0")
        string depVersion = Match(TokenType.StringLiteral, "la versión de la dependencia").Value;
        
        // Guardar en el diccionario del nodo del AST
        node.Items[depName] = depVersion;
    }

    Match(TokenType.CloseBrace, "el cierre de dependencias");
    return node;
        }

        private StructureNode ParseStructure()
        {
            var node = new StructureNode();
            Match(TokenType.Structure, "el bloque de estructura");
            Match(TokenType.OpenBrace, "la apertura de estructura");

            while (Current.Type != TokenType.CloseBrace && Current.Type != TokenType.EOF)
            {
                node.Elements.Add(ParseStructureElement());
            }

            Match(TokenType.CloseBrace, "el cierre de estructura");
            return node;
        }

        private StructureElementNode ParseStructureElement()
        {
            if (Current.Type == TokenType.Folder)
            {
                Match(TokenType.Folder, "la declaración de una carpeta");
                var folder = new FolderNode
                {
                    Name = Match(TokenType.StringLiteral, "el nombre de la carpeta").Value
                };
                
                Match(TokenType.OpenBrace, "la apertura de la carpeta");
                while (Current.Type != TokenType.CloseBrace && Current.Type != TokenType.EOF)
                {
                    folder.Children.Add(ParseStructureElement());
                }
                Match(TokenType.CloseBrace, "el cierre de la carpeta");
                
                return folder;
            }
            else if (Current.Type == TokenType.File)
            {
                Match(TokenType.File, "la declaración de un archivo");
                var file = new FileNode
                {
                    Name = Match(TokenType.StringLiteral, "el nombre del archivo").Value
                };
                return file;
            }

            throw new Exception($"[Error sintáctico] Línea {Current.Line}, col {Current.Column} — Se esperaba 'folder' o 'file' dentro de la estructura, pero se encontró '{Current.Value}'");
        }

        private ServiceNode ParseService()
        {
            var node = new ServiceNode();
            Match(TokenType.Service, "el bloque de servicio");
            Match(TokenType.OpenBrace, "la apertura de servicio");

            while (Current.Type != TokenType.CloseBrace && Current.Type != TokenType.EOF)
            {
                if (Current.Type == TokenType.Port)
                {
                    NextToken(); // consumir 'port'
                    Match(TokenType.Colon, "la asignación del puerto");
                    node.Port = int.Parse(Match(TokenType.Number, "el número de puerto").Value);
                }
                else if (Current.Type == TokenType.Docker)
                {
                    NextToken(); // consumir 'docker'
                    Match(TokenType.Colon, "la asignación de docker");
                    node.Docker = bool.Parse(Match(TokenType.Boolean, "el valor booleano de docker").Value);
                }
                else
                {
                    throw new Exception($"[Error sintáctico] Línea {Current.Line}, col {Current.Column} — Propiedad inesperada '{Current.Value}' dentro de service.");
                }
            }

            Match(TokenType.CloseBrace, "el cierre de servicio");
            return node;
        }
    }
}