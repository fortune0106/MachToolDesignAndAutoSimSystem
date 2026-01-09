using System.Collections.ObjectModel;
using SolidEdgeAssembly;

namespace ReplacementOnly.Models
{
    public class AssemblyTreeNode
    {
        public string DisplayName { get; set; }
        public string FilePath { get; set; }
        public string FileType { get; set; }
        public Occurrence Occurrence { get; set; }
        public ObservableCollection<AssemblyTreeNode> Children { get; set; }

        public AssemblyTreeNode()
        {
            Children = new ObservableCollection<AssemblyTreeNode>();
        }

        public string Icon => FileType == ".asm" ? "📂" : "🔩";
    }
}
