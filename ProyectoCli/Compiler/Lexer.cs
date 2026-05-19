using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace ProyectoCli.Compiler;

public class Lexer
{
    private readonly string _source;
    private int _index = 0;
    private int _currentLine = 1;
    private int _currentColumn = 1;

    private static readonly Dictionary<string, TokenType> Keywords = new()
    {
        { "project", TokenType.Project },
        { "dependencies", TokenType.Dependencies },
        { "structure", TokenType.Structure },
        { "folder", TokenType.Folder },
        { "file", TokenType.File },
        { "service", TokenType.Service },
        { "type", TokenType.Type },
        { "version", TokenType.Version },
        { "port", TokenType.Port },
        { "docker", TokenType.Docker },
        { "true", TokenType.Boolean },
        { "false", TokenType.Boolean }
    };

    public Lexer(string source) => _source = source;

    public List<Token>? Tokenize()
    {
        var tokens = new List<Token>();

        while (_index < _source.Length)
        {
            char current = _source[_index];

            if (current == '\n') { _currentLine++; _currentColumn = 1; _index++; continue; }
            if (char.IsWhiteSpace(current)) { _currentColumn++; _index++; continue; }

            if (current == '{') { tokens.Add(CreateToken(TokenType.OpenBrace, "{")); Advance(); continue; }
            if (current == '}') { tokens.Add(CreateToken(TokenType.CloseBrace, "}")); Advance(); continue; }
            if (current == ':') { tokens.Add(CreateToken(TokenType.Colon, ":")); Advance(); continue; }

            if (current == '"')
            {
                var match = Regex.Match(_source[_index..], "^\"[^\"]*\"");
                if (match.Success)
                {
                    tokens.Add(CreateToken(TokenType.StringLiteral, match.Value.Trim('"')));
                    AdvanceMany(match.Value.Length);
                    continue;
                }
                ReportError("Cadena de texto (string) sin cerrar con comillas.");
                return null;
            }

            var depMatch = Regex.Match(_source[_index..], @"^[a-zA-Z0-9_-]+:[a-zA-Z0-9_\.-]+");
            if (depMatch.Success && !Keywords.ContainsKey(depMatch.Value.Split(':')[0]))
            {
                tokens.Add(CreateToken(TokenType.DependencyFormat, depMatch.Value));
                AdvanceMany(depMatch.Value.Length);
                continue;
            }

            if (char.IsLetter(current) || current == '_')
            {
                var match = Regex.Match(_source[_index..], @"^[a-zA-Z_][a-zA-Z0-9_-]*");
                if (match.Success)
                {
                    string val = match.Value;
                    TokenType type = Keywords.TryGetValue(val, out var t) ? t : TokenType.Identifier;
                    tokens.Add(CreateToken(type, val));
                    AdvanceMany(val.Length);
                    continue;
                }
            }

            if (char.IsDigit(current))
            {
                var match = Regex.Match(_source[_index..], @"^\d+");
                if (match.Success)
                {
                    tokens.Add(CreateToken(TokenType.Number, match.Value));
                    AdvanceMany(match.Value.Length);
                    continue;
                }
            }

            ReportError($"Carácter inválido o no permitido en el archivo fuente: '{current}'");
            return null;
        }

        tokens.Add(CreateToken(TokenType.EOF, ""));
        return tokens;
    }

    private Token CreateToken(TokenType type, string val) =>
        new() { Type = type, Value = val, Line = _currentLine, Column = _currentColumn };

    private void Advance() { _index++; _currentColumn++; }
    private void AdvanceMany(int count) { _index += count; _currentColumn += count; }

    private void ReportError(string msg)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"[Error Léxico] (Línea {_currentLine}, Columna {_currentColumn}): {msg}");
        Console.ResetColor();
    }
}