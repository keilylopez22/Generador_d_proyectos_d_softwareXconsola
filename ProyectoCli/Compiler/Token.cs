namespace ProyectoCli.Compiler;

public enum TokenType
{
    Project, Dependencies, Structure, Folder, File, Service, Type, Version, Port, Docker,
    
    OpenBrace,    
    CloseBrace,   
    Colon,        
    
    Identifier,       
    StringLiteral,    
    Number,          
    Boolean,        
    DependencyFormat, 
    
   EOF               
}

public class Token
{
    public TokenType Type { get; set; }
    public string Value { get; set; } = string.Empty;
    public int Line { get; set; }
    public int Column { get; set; }

    public override string ToString() => $"[{Type}] '{Value}' (Línea: {Line}, Columna: {Column})";
}