using SolidEdgeAssembly;

namespace ReplacementOnly.Models
{
    /// <summary>
    /// 表示装配树中的节点信息
    /// </summary>
    public class AssemblyNode
    {
        public string Name { get; set; }
        public string Path { get; set; }
        public string Type { get; set; }  // "ASM" 或 "PAR"
        public Occurrence Occurrence { get; set; }
    }

    /// <summary>
    /// 装配统计信息
    /// </summary>
    public class AssemblyStatistics
    {
        public string RootName { get; set; }
        public int AssemblyCount { get; set; }
        public int PartCount { get; set; }
    }
}
