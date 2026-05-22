using System;
using System.Collections.Generic;
using System.Linq;

namespace ProyectoCli.Compiler
{
    public class OptimizationReport
    {
        public int CarpetasEliminadas { get; set; }
        public int ArchivosBasuraEliminados { get; set; }
        public int DependenciasDuplicadasFusionadas { get; set; }
        public int NodosTotalesAntes { get; set; }
        public int NodosTotalesDespues { get; set; }
    }

    public class AstOptimizer
    {
        public OptimizationReport Optimize(ProjectNode root)
        {
            var report = new OptimizationReport();
            if (root == null) return report;

            report.NodosTotalesAntes = ContarNodos(root);
            ConsolidateDependencies(root, report);

            if (root.Structure != null && root.Structure.Elements != null)
            {
                root.Structure.Elements = PruneInvalidFiles(root.Structure.Elements, report);
                root.Structure.Elements = OptimizeStructure(root.Structure.Elements, report);
            }

            report.NodosTotalesDespues = ContarNodos(root);

            return report;
        }

        private List<StructureElementNode> OptimizeStructure(List<StructureElementNode> elements, OptimizationReport report)
        {
            var optimizedList = new List<StructureElementNode>();

            foreach (var element in elements)
            {
                if (element is FolderNode folder)
                {
                    if (folder.Children != null && folder.Children.Count > 0)
                    {
                        folder.Children = OptimizeStructure(folder.Children, report);
                    }

                    if (folder.Children == null || folder.Children.Count == 0)
                    {
                        report.CarpetasEliminadas++;
                    }
                    else
                    {
                        optimizedList.Add(folder);
                    }
                }
                else
                {
                    optimizedList.Add(element);
                }
            }

            return optimizedList;
        }

        private List<StructureElementNode> PruneInvalidFiles(List<StructureElementNode> elements, OptimizationReport report)
        {
            var optimizedList = new List<StructureElementNode>();

            foreach (var element in elements)
            {
                if (element is FolderNode folder)
                {
                    if (folder.Children != null)
                    {
                        folder.Children = PruneInvalidFiles(folder.Children, report);
                    }
                    optimizedList.Add(folder);
                }
                else if (element is FileNode file)
                {
                    if (!file.Name.Contains(".") || file.Name.EndsWith(".txt") || file.Name.EndsWith(".log"))
                    {
                        report.ArchivosBasuraEliminados++;
                    }
                    else
                    {
                        optimizedList.Add(element);
                    }
                }
            }

            return optimizedList;
        }

        private void ConsolidateDependencies(ProjectNode root, OptimizationReport report)
        {
            if (root.Dependencies == null || root.Dependencies.Items == null) return;

            int conteoOriginal = root.Dependencies.Items.Count;

            var unicas = root.Dependencies.Items
                .GroupBy(d => d.Key.ToLower().Trim())
                .Select(g => g.First())
                .ToDictionary(d => d.Key, d => d.Value);

            if (unicas.Count < conteoOriginal)
            {
                report.DependenciasDuplicadasFusionadas = conteoOriginal - unicas.Count;
                root.Dependencies.Items = unicas; 
            }
        }

        private int ContarNodos(ProjectNode root)
        {
            int count = 1; 
            if (root.Dependencies?.Items != null) count += root.Dependencies.Items.Count;
            if (root.Service != null) count++;
            if (root.Structure?.Elements != null) count += ContarNodosEstructura(root.Structure.Elements);
            return count;
        }

        private int ContarNodosEstructura(List<StructureElementNode> elements)
        {
            int count = 0;
            foreach (var el in elements)
            {
                count++;
                if (el is FolderNode folder && folder.Children != null)
                {
                    count += ContarNodosEstructura(folder.Children);
                }
            }
            return count;
        }
    }
}