using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Runtime.InteropServices;
using SolidEdgeFramework;
using SolidEdgeAssembly;
using ReplacementOnly.Models;

namespace ReplacementOnly.Services
{
    public class SolidEdgeService : ISolidEdgeService
    {
        private SolidEdgeFramework.Application _seApp;
        private AssemblyDocument _activeDoc;
        private readonly IDesignManagerService _designManagerService;
        private readonly IFileService _fileService;

        public Application Application => _seApp;
        public AssemblyDocument ActiveDocument => _activeDoc;

        public SolidEdgeService(IDesignManagerService designManagerService, IFileService fileService)
        {
            _designManagerService = designManagerService ?? throw new ArgumentNullException(nameof(designManagerService));
            _fileService = fileService ?? throw new ArgumentNullException(nameof(fileService));
        }

        public void ConnectToSolidEdge()
        {
            try
            {
                _seApp = (SolidEdgeFramework.Application)Marshal.GetActiveObject("SolidEdge.Application");
            }
            catch
            {
                Type type = Type.GetTypeFromProgID("SolidEdge.Application");
                _seApp = (SolidEdgeFramework.Application)Activator.CreateInstance(type);
            }
            _seApp.Visible = true;
        }

        public void LoadAssembly(string sourceFilePath, string targetFilePath)
        {
            string sourceFileName = System.IO.Path.GetFileName(sourceFilePath);
            string targetFileName = System.IO.Path.GetFileName(targetFilePath);
            string targetDir = System.IO.Path.GetDirectoryName(targetFilePath);

            _designManagerService.PackageAssembly(sourceFilePath, targetDir);

            string copiedAsmPath = System.IO.Path.Combine(targetDir, sourceFileName);
            if (!File.Exists(copiedAsmPath))
                throw new Exception("打包失败，目标目录未找到总装文件。");

            ConnectToSolidEdge();

            var doc = (AssemblyDocument)_seApp.Documents.Open(copiedAsmPath);
            _seApp.DoIdle();

            if (!sourceFileName.Equals(targetFileName, StringComparison.OrdinalIgnoreCase))
            {
                doc.SaveAs(targetFilePath);
            }

            _activeDoc = (AssemblyDocument)_seApp.ActiveDocument;
        }

        public void OpenDocument(string filePath)
        {
            if (!File.Exists(filePath))
                throw new Exception($"文件不存在: {filePath}");

            ConnectToSolidEdge();
            _activeDoc = (AssemblyDocument)_seApp.Documents.Open(filePath);
            _seApp.DoIdle();
        }

        public void SaveActiveDocument()
        {
            _activeDoc?.Save();
        }

        public ObservableCollection<AssemblyTreeNode> BuildAssemblyTree()
        {
            var rootNodes = new ObservableCollection<AssemblyTreeNode>();
            if (_activeDoc == null) return rootNodes;

            int asmCount = 0, parCount = 0;
            TraverseOccurrences(_activeDoc.Occurrences, rootNodes, ref asmCount, ref parCount);

            return rootNodes;
        }

        public void ReplaceOccurrence(Occurrence occurrence, string newFilePath)
        {
            occurrence.Replace(newFilePath, true, Type.Missing);
            _seApp.DoIdle();
        }

        private void TraverseOccurrences(Occurrences occurrences, ObservableCollection<AssemblyTreeNode> nodes, ref int asmCount, ref int parCount)
        {
            if (occurrences == null) return;

            for (int i = 1; i <= occurrences.Count; i++)
            {
                try
                {
                    var occ = occurrences.Item(i);
                    string path = GetOccurrencePath(occ);
                    if (string.IsNullOrEmpty(path)) continue;

                    path = _fileService.NormalizePath(path);
                    string ext = System.IO.Path.GetExtension(path).ToLower();
                    if (ext != ".asm" && ext != ".par") continue;

                    if (ext == ".asm") asmCount++;
                    else parCount++;

                    var node = new AssemblyTreeNode
                    {
                        DisplayName = System.IO.Path.GetFileName(path),
                        FilePath = path,
                        FileType = ext,
                        Occurrence = occ
                    };

                    nodes.Add(node);

                    if (ext == ".asm")
                    {
                        try
                        {
                            var subDoc = (AssemblyDocument)occ.OccurrenceDocument;
                            if (subDoc != null)
                                TraverseOccurrences(subDoc.Occurrences, node.Children, ref asmCount, ref parCount);
                        }
                        catch { }
                    }
                }
                catch { }
            }
        }

        private string GetOccurrencePath(Occurrence occ)
        {
            try { return occ.OccurrenceFileName; }
            catch
            {
                try { return occ.OccurrenceDocument.FullName; }
                catch { return null; }
            }
        }
    }
}
