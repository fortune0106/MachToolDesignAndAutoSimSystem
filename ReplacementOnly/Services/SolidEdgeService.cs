using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Controls;
using SolidEdgeFramework;
using SolidEdgeAssembly;

// 别名解决命名空间冲突
using IOPath = System.IO.Path;

namespace ReplacementOnly.Services
{
    /// <summary>
    /// Solid Edge 服务实现类
    /// </summary>
    public class SolidEdgeService : ISolidEdgeService
    {
        private SolidEdgeFramework.Application _seApp;
        private AssemblyDocument _activeDoc;

        public AssemblyDocument ActiveDocument => _activeDoc;

        public event Action<string> StatusChanged;

        private void LogStatus(string msg)
        {
            StatusChanged?.Invoke(msg);
            DoEvents();
        }

        private static void DoEvents()
        {
            // 检查是否在UI线程且Application已初始化
            if (System.Windows.Application.Current?.Dispatcher != null)
            {
                try
                {
                    System.Windows.Application.Current.Dispatcher.Invoke(
                        System.Windows.Threading.DispatcherPriority.Background,
                        new Action(delegate { }));
                }
                catch
                {
                    // 忽略异常，避免阻塞
                }
            }
        }

        public void Connect()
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

        public void OpenAssembly(string filePath)
        {
            if (_seApp == null) Connect();
            
            LogStatus("正在打开装配...");
            _activeDoc = (AssemblyDocument)_seApp.Documents.Open(filePath);
            _seApp.DoIdle();
            LogStatus("就绪");
        }

        public void BuildAssemblyTree(Occurrences occurrences, ItemCollection uiNodes, ref int asmCount, ref int parCount)
        {
            if (occurrences == null) return;
            for (int i = 1; i <= occurrences.Count; i++)
            {
                try
                {
                    var occ = occurrences.Item(i);
                    string path = "";
                    try { path = occ.OccurrenceFileName; }
                    catch { try { path = occ.OccurrenceDocument.FullName; } catch { } }
                    
                    if (string.IsNullOrEmpty(path)) continue;
                    path = NormalizePath(path);
                    string ext = System.IO.Path.GetExtension(path).ToLower();
                    if (ext != ".asm" && ext != ".par") continue;
                    if (ext == ".asm") asmCount++; else parCount++;

                    var item = new TreeViewItem
                    {
                        Header = $"{(ext == ".asm" ? "📂" : "🔩")} {System.IO.Path.GetFileName(path)}",
                        Tag = occ,
                        ToolTip = path
                    };
                    uiNodes.Add(item);

                    if (ext == ".asm")
                    {
                        try
                        {
                            var subDoc = (AssemblyDocument)occ.OccurrenceDocument;
                            if (subDoc != null) BuildAssemblyTree(subDoc.Occurrences, item.Items, ref asmCount, ref parCount);
                        }
                        catch { }
                    }
                }
                catch { }
            }
        }

        public void Replace(Occurrence targetOcc, string newFilePath)
        {
            LogStatus("正在准备替换文件...");
            
            // 获取装配体所在目录
            string asmDirectory = IOPath.GetDirectoryName(_activeDoc.FullName);
            string replaceFolderPath = IOPath.Combine(asmDirectory, "replace");
            
            // 创建replace文件夹（如果已存在则沿用）
            if (!Directory.Exists(replaceFolderPath))
            {
                Directory.CreateDirectory(replaceFolderPath);
            }
            
            // 目标文件路径
            string fileName = IOPath.GetFileName(newFilePath);
            string targetFilePath = IOPath.Combine(replaceFolderPath, fileName);
            
            // 如果replace文件夹中已有同名文件，沿用现有的
            if (!File.Exists(targetFilePath))
            {
                File.Copy(newFilePath, targetFilePath, false);
            }
            
            LogStatus("正在替换...");
            targetOcc.Replace(targetFilePath, true, Type.Missing);
            _seApp.DoIdle();
            LogStatus("替换完成");
        }

        public void Save()
        {
            _activeDoc?.Save();
            LogStatus("已保存");
        }

        public string GetRootName()
        {
            try { return System.IO.Path.GetFileName(_activeDoc.FullName); }
            catch { return "总装.asm"; }
        }

        public Occurrences GetOccurrences()
        {
            return _activeDoc?.Occurrences;
        }

        private string NormalizePath(string path)
        {
            try { return System.IO.Path.GetFullPath(path); } catch { return path; }
        }
    }
}
