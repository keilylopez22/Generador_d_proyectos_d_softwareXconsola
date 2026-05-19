using System.Collections.Generic;

namespace ProyectoCli.Compiler
{
    public abstract class AstNode { }

    public class ProjectNode : AstNode
    {
        public string Name { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;     
        public string Version { get; set; } = string.Empty;  
        public DependenciesNode? Dependencies { get; set; }
        public StructureNode? Structure { get; set; }
        public ServiceNode? Service { get; set; }
    }

    public class DependenciesNode : AstNode
    {
        public Dictionary<string, string> Items { get; set; } = new();
    }

    public class StructureNode : AstNode
    {
        public List<StructureElementNode> Elements { get; set; } = new();
    }

    public abstract class StructureElementNode : AstNode
    {
        public string Name { get; set; } = string.Empty;
    }

    public class FolderNode : StructureElementNode
    {
        public List<StructureElementNode> Children { get; set; } = new();
    }

    public class FileNode : StructureElementNode { }

    public class ServiceNode : AstNode
    {
        public int Port { get; set; }
        public bool Docker { get; set; }
    }
}