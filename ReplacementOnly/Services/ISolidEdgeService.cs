using SolidEdgeFramework;
using SolidEdgeAssembly;
using ReplacementOnly.Models;
using System.Collections.ObjectModel;

namespace ReplacementOnly.Services
{
    public interface ISolidEdgeService
    {
        Application Application { get; }
        AssemblyDocument ActiveDocument { get; }
        
        void ConnectToSolidEdge();
        void LoadAssembly(string sourceFilePath, string targetFilePath);
        void OpenDocument(string filePath);
        void SaveActiveDocument();
        ObservableCollection<AssemblyTreeNode> BuildAssemblyTree();
        void ReplaceOccurrence(Occurrence occurrence, string newFilePath);
    }
}
