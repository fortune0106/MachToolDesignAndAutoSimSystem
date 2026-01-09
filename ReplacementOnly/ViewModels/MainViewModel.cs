using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Input;
using ReplacementOnly.Models;
using ReplacementOnly.Services;

namespace ReplacementOnly.ViewModels
{
    public class MainViewModel : ViewModelBase
    {
        private readonly ISolidEdgeService _solidEdgeService;
        private readonly IFileService _fileService;
        private readonly IDesignManagerService _designManagerService;

        // 替换完成事件，传递（新零件名, 旧零件名, ASM路径）
        public event Action<string, string, string> OnReplaceCompleted;
        private string _assemblyPath;
        private string _targetPath;
        private string _folderName; // 用于存储生成的子文件夹名称
        private string _statusMessage = "就绪";
        private string _treeStatistics = "等待载入...";
        private ObservableCollection<AssemblyTreeNode> _assemblyTree;
        private AssemblyTreeNode _selectedNode;
        
        // 标记是否跳过另存为步骤（当使用已保存的ASM时）
        public bool SkipSaveAs { get; set; }

        private const string PLACEHOLDER_TEXT = "请选择目标文件夹...";
        private const string ASSEMBLY_PLACEHOLDER_TEXT = "请选择总装模型...";

        public MainViewModel(ISolidEdgeService solidEdgeService, IFileService fileService, IDesignManagerService designManagerService)
        {
            _solidEdgeService = solidEdgeService ?? throw new ArgumentNullException(nameof(solidEdgeService));
            _fileService = fileService ?? throw new ArgumentNullException(nameof(fileService));
            _designManagerService = designManagerService ?? throw new ArgumentNullException(nameof(designManagerService));

            _assemblyTree = new ObservableCollection<AssemblyTreeNode>();
            _assemblyPath = ASSEMBLY_PLACEHOLDER_TEXT;
            _targetPath = PLACEHOLDER_TEXT;

            InitializeCommands();
        }

        #region Properties

        public string AssemblyPath
        {
            get => _assemblyPath;
            set => SetProperty(ref _assemblyPath, value);
        }

        public string TargetPath
        {
            get => _targetPath;
            set => SetProperty(ref _targetPath, value);
        }

        public string FolderName
        {
            get => _folderName;
            set => SetProperty(ref _folderName, value);
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        public string TreeStatistics
        {
            get => _treeStatistics;
            set => SetProperty(ref _treeStatistics, value);
        }

        public ObservableCollection<AssemblyTreeNode> AssemblyTree
        {
            get => _assemblyTree;
            set => SetProperty(ref _assemblyTree, value);
        }

        public AssemblyTreeNode SelectedNode
        {
            get => _selectedNode;
            set => SetProperty(ref _selectedNode, value);
        }

        #endregion

        #region Commands

        public ICommand SelectAssemblyCommand { get; private set; }
        public ICommand SelectTargetPathCommand { get; private set; }
        public ICommand LoadAssemblyCommand { get; private set; }
        public ICommand SaveCommand { get; private set; }
        public ICommand RefreshTreeCommand { get; private set; }
        public ICommand ReplaceOccurrenceCommand { get; private set; }

        private void InitializeCommands()
        {
            SelectAssemblyCommand = new RelayCommand(_ => SelectAssembly());
            SelectTargetPathCommand = new RelayCommand(_ => SelectTargetPath());
            LoadAssemblyCommand = new RelayCommand(_ => LoadAssembly());
            SaveCommand = new RelayCommand(_ => Save());
            RefreshTreeCommand = new RelayCommand(_ => RefreshTree());
            ReplaceOccurrenceCommand = new RelayCommand(_ => ReplaceOccurrence(), _ => SelectedNode != null);
        }

        #endregion

        #region Command Implementations

        private void SelectAssembly()
        {
            var path = _fileService.SelectFile("Solid Edge Assembly (*.asm)|*.asm");
            if (!string.IsNullOrEmpty(path))
            {
                AssemblyPath = path;
                UpdateStatus("源文件已选择");
            }
        }

        private void SelectTargetPath()
        {
            var folderPath = _fileService.SelectFolder("选择目标文件夹（打包后的文件将保存在此）");
            if (!string.IsNullOrEmpty(folderPath))
            {
                TargetPath = folderPath;
            }
        }

        private void LoadAssembly()
        {
            try
            {
                // 如果设置了SkipSaveAs，直接打开ASM不另存
                if (SkipSaveAs)
                {
                    if (!File.Exists(AssemblyPath))
                    {
                        MessageBox.Show($"文件不存在: {AssemblyPath}");
                        return;
                    }

                    UpdateStatus("正在打开已保存的装配体...");
                    _solidEdgeService.OpenDocument(AssemblyPath);
                    
                    UpdateStatus("打开完成");
                    RefreshTree();
                    
                    MessageBox.Show($"载入完成！\n文件: {AssemblyPath}");
                    return;
                }

                // 正常流程：执行另存为
                if (!_fileService.ValidatePaths(AssemblyPath, TargetPath, out string errorMessage))
                {
                    MessageBox.Show(errorMessage);
                    return;
                }

                UpdateStatus("正在启动设计管理器...");
                UpdateStatus("正在打包项目文件...");
                
                // 创建输出子文件夹
                string outputPath = TargetPath;
                if (!string.IsNullOrEmpty(FolderName))
                {
                    outputPath = System.IO.Path.Combine(TargetPath, FolderName);
                    
                    // 如果文件夹已存在，先删除
                    if (Directory.Exists(outputPath))
                    {
                        try
                        {
                            Directory.Delete(outputPath, true);
                        }
                        catch
                        {
                            // 删除失败，使用时间戳创建新文件夹
                            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                            outputPath = System.IO.Path.Combine(TargetPath, $"{FolderName}_{timestamp}");
                        }
                    }
                    
                    Directory.CreateDirectory(outputPath);
                }
                
                // 使用源文件名，拼接到输出文件夹
                string fileName = System.IO.Path.GetFileName(AssemblyPath);
                string targetFullPath = System.IO.Path.Combine(outputPath, fileName);
                
                _solidEdgeService.LoadAssembly(AssemblyPath, targetFullPath);
                
                UpdateStatus("打包完成");
                RefreshTree();
                
                MessageBox.Show($"载入完成！项目已独立化。\n保存位置: {outputPath}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"错误: {ex.Message}");
                UpdateStatus("载入失败");
            }
        }

        private void Save()
        {
            try
            {
                _solidEdgeService.SaveActiveDocument();
                MessageBox.Show("保存成功");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void RefreshTree()
        {
            try
            {
                AssemblyTree = _solidEdgeService.BuildAssemblyTree();
                
                int asmCount = 0, parCount = 0;
                CountNodes(AssemblyTree, ref asmCount, ref parCount);

                string rootName = "总装.asm";
                try
                {
                    if (_solidEdgeService.ActiveDocument != null)
                        rootName = Path.GetFileName(_solidEdgeService.ActiveDocument.FullName);
                }
                catch { }

                TreeStatistics = $"{rootName} (ASM: {asmCount} | PAR: {parCount})";
                UpdateStatus("结构树已刷新");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"刷新失败: {ex.Message}");
            }
        }

        private void ReplaceOccurrence()
        {
            if (SelectedNode?.Occurrence == null)
            {
                MessageBox.Show("请先在树中选择一项");
                return;
            }

            try
            {
                // 在替换前保存旧零件名称（重要：必须在RefreshTree之前获取）
                string oldPartName = Path.GetFileName(SelectedNode.FilePath);
                
                string assemblyDir = Path.GetDirectoryName(_solidEdgeService.ActiveDocument.FullName);
                string filter = "Solid Edge Files (*.asm;*.par;*.psm)|*.asm;*.par;*.psm|All Files|*.*";
                
                var sourceFilePath = _fileService.SelectFile(filter, $"替换 {SelectedNode.DisplayName}");
                if (string.IsNullOrEmpty(sourceFilePath)) return;

                string newFileName = Path.GetFileName(sourceFilePath);
                bool isFromAssembly = _fileService.IsFileInDirectory(sourceFilePath, assemblyDir);
                
                string newLocalPath;
                string replaceDir = Path.Combine(assemblyDir, "replace");

                if (isFromAssembly)
                {
                    newLocalPath = sourceFilePath;
                    UpdateStatus($"检测到内部文件，将直接使用: {newFileName}");
                }
                else
                {
                    string fileExt = Path.GetExtension(sourceFilePath).ToLower();
                    
                    if (fileExt == ".asm")
                    {
                        UpdateStatus($"正在导入新装配及其依赖: {newFileName} ...");
                        _designManagerService.PackageAssembly(sourceFilePath, replaceDir);
                        newLocalPath = Path.Combine(replaceDir, newFileName);
                    }
                    else
                    {
                        UpdateStatus($"正在导入新零件: {newFileName} ...");
                        _fileService.CopyFileToDirectory(sourceFilePath, replaceDir, out newLocalPath);
                    }
                }

                UpdateStatus("正在执行替换...");
                _solidEdgeService.ReplaceOccurrence(SelectedNode.Occurrence, newLocalPath);

                UpdateStatus("操作完成，刷新中...");
                RefreshTree();
                
                // 触发替换完成事件（使用之前保存的oldPartName）
                try
                {
                    string currentAsmPath = _solidEdgeService.ActiveDocument?.FullName ?? "";
                    OnReplaceCompleted?.Invoke(newFileName, oldPartName, currentAsmPath);
                }
                catch (Exception eventEx)
                {
                    System.Diagnostics.Debug.WriteLine($"触发替换事件失败: {eventEx.Message}");
                }
                
                MessageBox.Show($"替换成功！\n文件已归档至: {newFileName}", "完成");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"操作失败: {ex.Message}");
                try { RefreshTree(); }
                catch { }
            }
        }

        #endregion

        #region Helper Methods

        private void UpdateStatus(string message)
        {
            StatusMessage = message;
            Application.Current?.Dispatcher.Invoke(
                System.Windows.Threading.DispatcherPriority.Background,
                new Action(delegate { }));
        }

        private void CountNodes(ObservableCollection<AssemblyTreeNode> nodes, ref int asmCount, ref int parCount)
        {
            foreach (var node in nodes)
            {
                if (node.FileType == ".asm") asmCount++;
                else if (node.FileType == ".par") parCount++;

                CountNodes(node.Children, ref asmCount, ref parCount);
            }
        }

        #endregion
    }
}
