using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using MainPage.ViewModels;
using MainPage.ViewModels.NewProject;
using System.IO;
using MainPage.Models;

namespace MainPage.Views
{
    /// <summary>
    /// NewMTFDPageModelingControl.xaml 的交互逻辑
    /// 模型加载 - 使用View3DControl
    /// </summary>
    public partial class NewMTFDPageModelingControl : UserControl
    {
        private readonly NewMTFDPageModelingViewModel viewModel;
        private FileSystemWatcher _mtResultSendWatcher;

        public NewMTFDPageModelingControl()
        {
            InitializeComponent();
            
            // 先加载数据库配置
            LoadDatabaseConfig();
            
            // 创建数据库服务并注入到ViewModel
            var database = new SqlHelper.Services.MySqlDatabase();
            viewModel = new NewMTFDPageModelingViewModel(database);
            DataContext = viewModel;
            
            // 注入优化建议对话框打开方法
            viewModel.ShowOptimizationSuggestion = ShowConfigurationSuggestionDialog;
            
            // 注入结果模型重新加载方法
            viewModel.RequestResultModelReload = ReloadResultModel;
            
            // 注入零件列表刷新方法（替换完成后调用）
            viewModel.RequestPartSelectionsRefresh = () => viewModel.RefreshFromJson();
            
            // 订阅3D面板状态变化事件，将状态信息发送到修改日志
            view3DPanelLeft.StatusChanged += OnView3DPanelStatusChanged;
            view3DPanelRight.StatusChanged += OnView3DPanelStatusChanged;
            
            // 控件加载完成后自动加载初始模型
            this.Loaded += OnControlLoaded;
            
            // 控件卸载时释放资源
            this.Unloaded += OnControlUnloaded;
            
            // 初始化MTresultSend.json文件监听
            InitializeMTResultSendWatcher();
        }

        /// <summary>
        /// 初始化MTresultSend.json文件监听器
        /// </summary>
        private void InitializeMTResultSendWatcher()
        {
            try
            {
                string dataDir = Path.GetDirectoryName(PathConfig.MTResultJson);
                if (!Directory.Exists(dataDir)) return;

                _mtResultSendWatcher = new FileSystemWatcher(dataDir, "MTresultSend.json")
                {
                    NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.CreationTime,
                    EnableRaisingEvents = true
                };

                _mtResultSendWatcher.Changed += OnMTResultSendChanged;
                _mtResultSendWatcher.Created += OnMTResultSendChanged;
            }
            catch (Exception ex)
            {
                viewModel.AddLog($"文件监听初始化失败: {ex.Message}");
            }
        }

        /// <summary>
        /// MTresultSend.json文件变化事件处理
        /// </summary>
        private void OnMTResultSendChanged(object sender, FileSystemEventArgs e)
        {
            // 在UI线程上执行
            Dispatcher.Invoke(() =>
            {
                try
                {
                    // 延迟100ms确保文件写入完成
                    System.Threading.Thread.Sleep(100);
                    
                    var resultModelPath = GetResultModelPath();
                    if (!string.IsNullOrEmpty(resultModelPath) && File.Exists(resultModelPath))
                    {
                        view3DPanelRight.LoadModel(resultModelPath);
                        viewModel.AddLog($"检测到更新，自动加载结果模型: {Path.GetFileName(resultModelPath)}");
                    }
                }
                catch (Exception ex)
                {
                    viewModel.AddLog($"自动加载结果模型失败: {ex.Message}");
                }
            });
        }

        /// <summary>
        /// 控件卸载时释放资源
        /// </summary>
        private void OnControlUnloaded(object sender, RoutedEventArgs e)
        {
            if (_mtResultSendWatcher != null)
            {
                _mtResultSendWatcher.EnableRaisingEvents = false;
                _mtResultSendWatcher.Dispose();
                _mtResultSendWatcher = null;
            }
        }

        /// <summary>
        /// 控件加载完成后自动加载初始模型
        /// </summary>
        private void OnControlLoaded(object sender, RoutedEventArgs e)
        {
            // 左侧面板：加载初始模型
            try
            {
                var modelPath = GetInitialModelPath();
                if (!string.IsNullOrEmpty(modelPath) && File.Exists(modelPath))
                {
                    view3DPanelLeft.LoadModel(modelPath);
                    //view3DPanelLeft.Visibility = Visibility.Collapsed;
                    viewModel.AddLog($"自动加载初始模型: {Path.GetFileName(modelPath)}");
                }
            }
            catch (Exception ex)
            {
                viewModel.AddLog($"自动加载初始模型失败: {ex.Message}");
            }
            
            // 右侧面板：从MTresultSend.json加载结果模型
            try
            {
                var resultModelPath = GetResultModelPath();
                if (!string.IsNullOrEmpty(resultModelPath) && File.Exists(resultModelPath))
                {
                    view3DPanelRight.LoadModel(resultModelPath);
                    viewModel.AddLog($"自动加载结果模型: {Path.GetFileName(resultModelPath)}");
                }
            }
            catch (Exception ex)
            {
                viewModel.AddLog($"自动加载结果模型失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 重新加载右侧结果模型（由ViewModel调用）
        /// </summary>
        private void ReloadResultModel()
        {
            // 确保在UI线程执行
            Dispatcher.Invoke(() =>
            {
                try
                {
                    // 延迟100ms确保文件写入完成
                    System.Threading.Thread.Sleep(100);
                    
                    var resultModelPath = GetResultModelPath();
                    if (!string.IsNullOrEmpty(resultModelPath) && File.Exists(resultModelPath))
                    {
                        view3DPanelRight.LoadModel(resultModelPath);
                        viewModel.AddLog($"加载结果模型: {Path.GetFileName(resultModelPath)}");
                    }
                    else
                    {
                        viewModel.AddLog("结果模型路径无效或文件不存在");
                    }
                }
                catch (Exception ex)
                {
                    viewModel.AddLog($"加载结果模型失败: {ex.Message}");
                }
            });
        }

        /// <summary>
        /// 获取结果模型路径（从MTresultSend.json的StandardAssemblyPath读取）
        /// </summary>
        private string GetResultModelPath()
        {
            try
            {
                string mtResultSendPath = Path.Combine(Path.GetDirectoryName(PathConfig.MTResultJson), "MTresultSend.json");
                if (!File.Exists(mtResultSendPath))
                {
                    return null;
                }

                string jsonContent = File.ReadAllText(mtResultSendPath);
                var data = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, object>>(jsonContent);
                
                if (data != null && data.ContainsKey("StandardAssemblyPath"))
                {
                    string assemblyPath = data["StandardAssemblyPath"]?.ToString();
                    if (!string.IsNullOrEmpty(assemblyPath))
                    {
                        return assemblyPath;
                    }
                }
                return null;
            }
            catch
            {
                return null;
            }
        }
        /// <summary>
        /// 获取初始模型路径
        /// 读取SaveSetting.ini的StandardAssemblyPath，拼接chooseresult.json的AssemblyType_Specification
        /// 在该目录下查找第一个不以new.asm结尾的.asm文件
        /// </summary>
        private string GetInitialModelPath()
        {
            // 1. 读取StandardAssemblyPath
            string standardAssemblyPath = ReadStandardAssemblyPath();
            if (string.IsNullOrEmpty(standardAssemblyPath))
            {
                viewModel.AddLog("未找到StandardAssemblyPath配置");
                return null;
            }

            // 2. 读取chooseresult.json
            var chooseResult = ReadChooseResult();
            if (chooseResult == null || 
                !chooseResult.ContainsKey("AssemblyType") || 
                !chooseResult.ContainsKey("Specification"))
            {
                viewModel.AddLog("chooseresult.json数据不完整");
                return null;
            }

            string assemblyType = chooseResult["AssemblyType"];
            string specification = chooseResult["Specification"];

            // 3. 拼接目标目录: StandardAssemblyPath\{AssemblyType}_{Specification}
            string targetDir = Path.Combine(standardAssemblyPath, $"{assemblyType}_{specification}");
            if (Directory.Exists(targetDir)) 
            {
                // 4. 查找所有不以new.asm结尾的.asm文件
                var asmFiles = Directory.GetFiles(targetDir, "*.asm", SearchOption.TopDirectoryOnly)
                    .Where(f => !f.EndsWith("new.asm", StringComparison.OrdinalIgnoreCase))
                    .ToList();
                for (int i = 0; i < asmFiles.Count; i++)
                {
                    var asmFile = asmFiles[i];
                    // 处理每个asm文件
                    var fileName = Path.GetFileNameWithoutExtension(asmFile);
                    if (fileName.Contains(assemblyType) && fileName.Contains(specification))
                    {
                        return asmFile;
                    }
                }
            }
            return null;
           
           // if (!Directory.Exists(targetDir))
           // {
           //     viewModel.AddLog($"目录不存在: {targetDir}");
           //     return null;
           // }

           // // 4. 查找所有不以new.asm结尾的.asm文件
           // var asmFiles = Directory.GetFiles(targetDir, "*.asm", SearchOption.TopDirectoryOnly)
           //     .Where(f => !f.EndsWith("new.asm", StringComparison.OrdinalIgnoreCase))
           //     .ToList();

           // if (asmFiles.Count == 0)
           // {
           //     viewModel.AddLog($"目录下未找到符合条件的.asm文件: {targetDir}");
           //     return null;
           // }

           // if (asmFiles.Count == 1)
           // {
           //     return asmFiles[0];
           // }

           // //目标文件夹内存在多个符合条件的ASM文件，让用户选择
           //var dialog = new OpenFileDialog
           //{
           //    Title = "请选择要加载的ASM模型",
           //    Filter = "ASM 文件 (*.asm)|*.asm",
           //    InitialDirectory = targetDir,
           //    FileName = Path.GetFileName(asmFiles[0]),
           //    Multiselect = false
           //};

           // if (dialog.ShowDialog() == true)
           // {
           //     var selected = dialog.FileName;
           //     viewModel.AddLog($"用户选择打开ASM文件: {Path.GetFileName(selected)}");
           //     return selected;
           // }

           // viewModel.AddLog("用户取消选择ASM文件，未加载初始模型");
           // return null;
        }

        /// <summary>
        /// 从SaveSetting.ini读取StandardAssemblyPath
        /// </summary>
        private string ReadStandardAssemblyPath()
        {
            try
            {
                if (!File.Exists(PathConfig.SaveSettingFile))
                    return null;

                var lines = File.ReadAllLines(PathConfig.SaveSettingFile);
                foreach (var line in lines)
                {
                    if (line.StartsWith("StandardAssemblyPath=", StringComparison.OrdinalIgnoreCase))
                    {
                        return line.Substring("StandardAssemblyPath=".Length).Trim();
                    }
                }
                return null;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 读取chooseresult.json
        /// </summary>
        private Dictionary<string, string> ReadChooseResult()
        {
            try
            {
                if (!File.Exists(PathConfig.ChooseResultJson))
                    return null;

                string jsonContent = File.ReadAllText(PathConfig.ChooseResultJson);
                return Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, string>>(jsonContent);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 处理3D面板状态变化，将状态信息添加到修改日志
        /// </summary>
        private void OnView3DPanelStatusChanged(object sender, MachToolDesign.Viewer3D.View3DPanel.StatusChangedEventArgs e)
        {
            var panel = sender as MachToolDesign.Viewer3D.View3DPanel;
            var panelName = panel == view3DPanelLeft ? "初始模型" : "3D预览";
            viewModel.AddLog($"[{panelName}] {e.StatusMessage}");
        }

        // 显示构型设计建议对话框
        private void ShowConfigurationSuggestionDialog()
        {
            // 读取建议JSON
            LoadSuggestionsFromJson(out var sizeModifications,out List<SuggestionItem> suggestions);
            if ((suggestions == null || suggestions.Count == 0)&&(sizeModifications==null||sizeModifications.Count==0))
            {
                viewModel.AddLog("未找到优化建议");
                MessageBox.Show("暂无优化建议", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dialog = new ConfigurationSuggestionDialog
            {
                Owner = Window.GetWindow(this)
            };
            
            // 设置建议数据
            if (dialog.DataContext is ConfigurationSuggestionDialogViewModel vm)
            {
                vm.Suggestions.Clear();
                foreach (var item in suggestions)
                {
                    vm.Suggestions.Add(item);
                }
                vm.SizeModifications = sizeModifications;
                
                // 监听自动替换完成事件
                vm.AutoReplaceRequested += (s, args) =>
                {
                    viewModel.AddLog($"自动替换完成：共替换 {args.ReplaceCount} 个零件");
                    
                    if (args.SkippedItems != null && args.SkippedItems.Count > 0)
                    {
                        viewModel.AddLog($"跳过 {args.SkippedItems.Count} 条替换：");
                        foreach (var item in args.SkippedItems)
                        {
                            viewModel.AddLog($"  - {item}");
                        }
                    }
                    
                    viewModel.AddLog($"模型已保存到：{args.AsmFilePath}");
                    
                    // 替换完成后立即刷新零件列表
                    viewModel.RefreshFromJson();
                };

                // 监听尺寸修改完成事件
                vm.SizeModifyCompleted += (s, args) =>
                {
                    if (args.Success)
                    {
                        viewModel.AddLog("尺寸修改已应用并发送到服务器");
                        viewModel.RequestResultModelReload?.Invoke();
                    }
                    else
                    {
                        viewModel.AddLog($"尺寸修改失败: {args.Message}");
                    }
                };
            }

            // 监听对话框关闭事件
            dialog.Closed += (s, e) =>
            {
                var closedDialog = s as ConfigurationSuggestionDialog;
                if (closedDialog != null && closedDialog.IsConfirmed)
                {
                    if (closedDialog.IsAutoReplace)
                    {
                        viewModel.AddLog("用户选择：自动替换");
                        // FileWatcher会自动检测MTresult.json变化并刷新界面
                    }
                    else
                    {
                        // 手动替换逻辑
                        viewModel.AddLog("用户选择：手动替换 - 双立柱➡️单立柱");
                        
                        // 打开手动替换窗口
                        var manualReplaceService = new Services.ManualReplacementService();
                        manualReplaceService.OpenReplacementWindow();
                    }
                }
            };

            // 使用非模态方式显示对话框
            dialog.Show();
        }


        // 打开模型文件
        private void OpenModelButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "选择3D模型文件",
                Filter = "3D模型文件|*.obj;*.stl;*.3ds;*.off;*.lwo;*.ply;*.stp;*.step;*.asm;*.par;*.psm|" +
                         "OBJ文件|*.obj|" +
                         "STL文件|*.stl|" +
                         "STEP文件|*.stp;*.step|" +
                         "Solid Edge文件|*.asm;*.par;*.psm|" +
                         "所有文件|*.*"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    // 使用View3DPanel加载模型（默认加载到左侧面板）
                    view3DPanelLeft.LoadModel(dialog.FileName);
                    viewModel.AddLog($"成功加载模型: {Path.GetFileName(dialog.FileName)}");
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"加载模型失败: {ex.Message}", "错误", 
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    viewModel.AddLog($"加载失败: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// 从JSON文件加载优化建议
        /// </summary>
        private void LoadSuggestionsFromJson(out Dictionary<string, string> sizeModifications, out List<SuggestionItem> suggestions)
        {
            //sizeModifications = null;
            sizeModifications = new Dictionary<string, string>();
            suggestions= new List<SuggestionItem>();
            string jsonPath = PathConfig.ModifySuggestionsJson;

            try
            {
                if (!File.Exists(jsonPath))
                {
                    viewModel.AddLog($"建议文件不存在: {jsonPath}");
                    return;
                }

                string jsonContent = File.ReadAllText(jsonPath);
                //var wrapper = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, Dictionary<string, string>>>(jsonContent);
                var rawList = Newtonsoft.Json.JsonConvert.DeserializeObject<List<Dictionary<string, Dictionary<string, string>>>>(jsonContent);
                if (rawList == null || rawList.Count == 0)
                {
                    return;
                }
                // 用于存储合并后的结果
                var allReplacements = new Dictionary<string, string>();
                var allSizeMods = new Dictionary<string, string>();
                foreach (var item in rawList)
                {
                    // 处理 替换零件
                    if (item.TryGetValue("替换零件", out var replacements))
                    {
                        foreach (var kvp in replacements)
                        {
                            // 如果 key 重复，以最后的为准（或者你可以根据需求决定是否覆盖）
                            allReplacements[kvp.Key] = kvp.Value;
                        }
                    }

                    // 处理 尺寸修改
                    if (item.TryGetValue("尺寸修改", out var sizeMods))
                    {
                        foreach (var kvp in sizeMods)
                        {
                            allSizeMods[kvp.Key] = kvp.Value;
                        }
                    }
                }
                // 3. 转换为 SuggestionItem 列表
                suggestions = allReplacements.Select(kvp => new SuggestionItem
                {
                    FromPart = kvp.Key,
                    ToPart = kvp.Value
                }).ToList();

                // 4. 日志记录
                if (suggestions.Count > 0)
                    viewModel.AddLog($"成功加载 {suggestions.Count} 条唯一优化建议");

                if (allSizeMods.Count > 0)
                    viewModel.AddLog($"成功加载 {allSizeMods.Count} 条唯一尺寸修改项");

                sizeModifications = allSizeMods;
                return;
            }
            catch (Exception ex)
            {
                viewModel.AddLog($"解析建议失败: {ex.Message}");
                return;
            }
        }
        //Dictionary<string, string> dict = null;
        //        if (wrapper != null && wrapper.ContainsKey("替换零件"))
        //            dict = wrapper["替换零件"];
        //        Dictionary<string, string> sizeModDict = null;
        //        if (wrapper != null && wrapper.ContainsKey("尺寸修改"))
        //            sizeModDict = wrapper["尺寸修改"];

        //        if (dict == null || dict.Count == 0)
        //            return new List<SuggestionItem>();

        //        var suggestions = dict.Select(kvp => new SuggestionItem
        //        {
        //            FromPart = kvp.Key,
        //            ToPart = kvp.Value
        //        }).ToList();

        //        viewModel.AddLog($"成功加载 {suggestions.Count} 条优化建议");
        //        if (sizeModDict != null && sizeModDict.Count > 0)
        //            viewModel.AddLog($"加载 {sizeModDict.Count} 条尺寸修改");
        //        sizeModifications = sizeModDict;
        //        return suggestions;
        //    }
        //    catch (Exception ex)
        //    {
        //        viewModel.AddLog($"加载建议失败: {ex.Message}");
        //        return new List<SuggestionItem>();
        //    }
        //}

        /// <summary>
        /// 加载数据库配置
        /// </summary>
        private void LoadDatabaseConfig()
        {
            try
            {
                var sqlSettingService = new SqlHelper.Services.SqlSettingService();
                sqlSettingService.LoadSqlSetting(out string serverPath, out string port, out string database, 
                    out string userName, out string password);

                if (string.IsNullOrEmpty(serverPath))
                {
                    System.Diagnostics.Debug.WriteLine("未找到SqlSetting.ini配置文件，使用默认配置");
                    return;
                }

                SqlHelper.Services.DbConfig.ConnectionString = 
                    $"Server={serverPath};Port={port};Database={database};User={userName};Password={password};";
                
                System.Diagnostics.Debug.WriteLine($"已加载数据库配置: {serverPath}:{port}/{database}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"加载数据库配置失败: {ex.Message}");
            }
        }
    }
}
