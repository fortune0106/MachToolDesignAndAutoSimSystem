using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
//using System.Windows.Media.Media3D;
using Newtonsoft.Json;
using SqlHelper.Models;
using SqlHelper.Services;
using MainPage.Services;
using MainPage.Models;


namespace MainPage.ViewModels.NewProject
{
    public class NewMTFDPageModelingViewModel : ViewModelBase
    {
        // 常量定义
        private const int MAX_LOG_ENTRIES = 100;
        private const string LOG_TIME_FORMAT = "HH:mm:ss";

        private readonly MTresultService _mtresultService;
        private string _selectedComponent;
        private ObservableCollection<string> _modificationLogs;
        private string _machineToolName = "机床A";
        private string _parameter2Info = "参数2: 待定";
        private ObservableCollection<PartSelectionInfo> _partSelections;
        private FileSystemWatcher _fileWatcher;
        private bool _isEditingSize = false;
        private string _sizeModifyButtonText = "尺寸修改";
        private Dictionary<string, string> _originalParameters; // 保存编辑前的原始参数

        // 优化建议对话框打开委托（由 View 层注入）
        public Action ShowOptimizationSuggestion { get; set; }
        
        // 请求重新加载结果模型的委托（由 View 层注入）
        public Action RequestResultModelReload { get; set; }

        // 尺寸修改相关属性
        public bool IsEditingSize
        {
            get => _isEditingSize;
            set => SetProperty(ref _isEditingSize, value);
        }

        public string SizeModifyButtonText
        {
            get => _sizeModifyButtonText;
            set => SetProperty(ref _sizeModifyButtonText, value);
        }

        public NewMTFDPageModelingViewModel() : this(null)
        {
        }

        public NewMTFDPageModelingViewModel(IDatabase database)
        {
            _mtresultService = new MTresultService(database, AddLog);

            // 初始化修改日志
            ModificationLogs = new ObservableCollection<string>
            {
                $"[{DateTime.Now.ToString(LOG_TIME_FORMAT)}] 等待加载3D模型..."
            };

            // 初始化空列表
            PartSelections = new ObservableCollection<PartSelectionInfo>();

            // 初始化命令
            OpenOptimizationSuggestionCommand = new RelayCommand(ExecuteOpenOptimizationSuggestion);
            SizeModifyCommand = new RelayCommand(ExecuteSizeModify);
            CancelEditCommand = new RelayCommand(ExecuteCancelEdit);
            SendToServerCommand = new RelayCommand(ExecuteSendToServer);

            // 初次加载：从数据库查询生成MTresult.json
            _mtresultService.InitializeFromDatabase();
            
            // 启动文件监控，文件变化自动刷新显示
            StartFileWatcher();
            
            // 初次加载显示数据
            LoadFromLocalJson();
        }

        /// <summary>
        /// 启动MTresult.json文件监控
        /// </summary>
        private void StartFileWatcher()
        {
            try
            {
                string mtResultPath = PathConfig.MTResultJson;
                string directory = Path.GetDirectoryName(mtResultPath);
                string fileName = Path.GetFileName(mtResultPath);

                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                _fileWatcher = new FileSystemWatcher(directory, fileName)
                {
                    NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size
                };

                _fileWatcher.Changed += OnMTResultJsonChanged;
                _fileWatcher.EnableRaisingEvents = true;

                AddLog("已启动MTresult.json文件监控");
            }
            catch (Exception ex)
            {
                AddLog($"启动文件监控失败: {ex.Message}");
            }
        }

        /// <summary>
        /// MTresult.json文件变化时自动刷新
        /// </summary>
        private void OnMTResultJsonChanged(object sender, FileSystemEventArgs e)
        {
            // 延迟一点，确保文件写入完成
            System.Threading.Thread.Sleep(100);
            
            // 切换到UI线程更新
            Application.Current?.Dispatcher.Invoke(() =>
            {
                AddLog("检测到MTresult.json更新，自动刷新界面...");
                LoadFromLocalJson();
                
                // 自动转换为MTresultSend.json
                Services.MTresultConversionService.ConvertToSendFormat();
                AddLog("已自动生成 MTresultSend.json");
            });
        }

        /// <summary>
        /// 从MTresult.json加载并显示数据
        /// </summary>
        private void LoadFromLocalJson()
        {
            try
            {
                var result = _mtresultService.LoadFromLocalJson();
                
                MachineToolName = result.machineToolName ?? "机床A";
                Parameter2Info = result.parameter2Info ?? "参数2: 待定";
                
                // 界面只显示有参数的数据
                if (result.partSelections != null)
                {
                    var filteredParts = new ObservableCollection<PartSelectionInfo>(
                        result.partSelections.Where(p => !string.IsNullOrWhiteSpace(p.Parameters)));
                    PartSelections = filteredParts;
                    AddLog($"已加载 {filteredParts.Count} 个零件");
                }
                else
                {
                    PartSelections = new ObservableCollection<PartSelectionInfo>();
                    AddLog("未找到零件数据");
                }
            }
            catch (Exception ex)
            {
                AddLog($"加载数据失败: {ex.Message}");
                PartSelections = new ObservableCollection<PartSelectionInfo>();
            }
        }

        // 初始化零件选型数据
        private void InitializePartSelections()
        {
            PartSelections = new ObservableCollection<PartSelectionInfo>
            {
                new PartSelectionInfo
                {
                    PartName = "双立柱",
                    VariablesJson = "[{\"DisplayName\":\"参数1\",\"Value\":\"100\"},{\"DisplayName\":\"参数2\",\"Value\":\"200\"}]"
                },
                new PartSelectionInfo
                {
                    PartName = "主轴箱",
                    VariablesJson = "[{\"DisplayName\":\"参数1\",\"Value\":\"150\"},{\"DisplayName\":\"参数2\",\"Value\":\"300\"}]"
                }
            };
        }

        // 选中的组件
        public string SelectedComponent
        {
            get => _selectedComponent;
            set
            {
                if (SetProperty(ref _selectedComponent, value) && !string.IsNullOrEmpty(value))
                {
                    AddLog($"选中组件: {value}");
                }
            }
        }

        // 修改日志
        public ObservableCollection<string> ModificationLogs
        {
            get => _modificationLogs;
            set => SetProperty(ref _modificationLogs, value);
        }

        // 机床名称
        public string MachineToolName
        {
            get => _machineToolName;
            set => SetProperty(ref _machineToolName, value);
        }

        // 参数2信息
        public string Parameter2Info
        {
            get => _parameter2Info;
            set => SetProperty(ref _parameter2Info, value);
        }

        // 零件选型信息列表
        public ObservableCollection<PartSelectionInfo> PartSelections
        {
            get => _partSelections;
            set => SetProperty(ref _partSelections, value);
        }

        // 打开优化建议命令
        public ICommand OpenOptimizationSuggestionCommand { get; }
        
        // 尺寸修改命令
        public ICommand SizeModifyCommand { get; }
        public ICommand CancelEditCommand { get; }
        public ICommand SendToServerCommand { get; }

        // 执行打开优化建议
        private void ExecuteOpenOptimizationSuggestion(object parameter)
        {
            ShowOptimizationSuggestion?.Invoke();
            AddLog("打开优化建议对话框");
        }

        // 执行尺寸修改
        private void ExecuteSizeModify(object parameter)
        {
            if (IsEditingSize)
            {
                // 当前是编辑模式，点击保存
                // 检查是否有实际修改
                bool hasChanges = HasParameterChanges();
                
                if (hasChanges)
                {
                    SizeModify();
                    
                    // 转换为发送格式
                    Services.MTresultConversionService.ConvertToSendFormat();
                    
                    SizeModifyButtonText = "尺寸修改";
                    IsEditingSize = false;
                    _originalParameters = null; // 清空原始参数
                    AddLog("尺寸修改已保存");
                    
                    // 2秒后自动触发发送服务器
                    DelayedSendToServer();
                }
                else
                {
                    // 没有修改，直接退出编辑模式
                    SizeModifyButtonText = "尺寸修改";
                    IsEditingSize = false;
                    _originalParameters = null;
                    AddLog("未检测到参数修改，已退出编辑模式");
                }
            }
            else
            {
                // 当前是只读模式，进入编辑
                SizeModifyButtonText = "保存";
                IsEditingSize = true;
                
                // 保存原始参数副本，用于取消时恢复
                _originalParameters = new Dictionary<string, string>();
                foreach (var part in PartSelections)
                {
                    _originalParameters[part.PartName] = part.Parameters;
                    part.EditableParameters = part.Parameters;
                }
                
                AddLog("进入尺寸修改模式");
            }
        }

        // 执行取消编辑
        private void ExecuteCancelEdit(object parameter)
        {
            if (!IsEditingSize) return;

            // 恢复原始参数
            if (_originalParameters != null)
            {
                foreach (var part in PartSelections)
                {
                    if (_originalParameters.TryGetValue(part.PartName, out var original))
                    {
                        part.EditableParameters = original;
                    }
                }
            }

            // 退出编辑模式
            SizeModifyButtonText = "尺寸修改";
            IsEditingSize = false;
            _originalParameters = null;
            AddLog("取消尺寸修改");
        }

        // 执行取消编辑
        private void ExecuteCancelEdit(object parameter)
        {
            if (!IsEditingSize) return;

            // 恢复原始参数
            if (_originalParameters != null)
            {
                foreach (var part in PartSelections)
                {
                    if (_originalParameters.TryGetValue(part.PartName, out var original))
                    {
                        part.EditableParameters = original;
                    }
                }
            }

            // 退出编辑模式
            SizeModifyButtonText = "尺寸修改";
            IsEditingSize = false;
            _originalParameters = null;
            AddLog("取消尺寸修改");
        }

        /// <summary>
        /// 检查参数是否有修改
        /// </summary>
        /// <returns>有修改返回 true，否则返回 false</returns>
        private bool HasParameterChanges()
        {
            if (_originalParameters == null) return false;
            
            foreach (var part in PartSelections)
            {
                if (_originalParameters.TryGetValue(part.PartName, out var original))
                {
                    // 比较编辑后的参数和原始参数
                    if (!string.Equals(part.EditableParameters?.Trim(), original?.Trim(), StringComparison.Ordinal))
                    {
                        return true; // 发现修改
                    }
                }
            }
            
            return false; // 没有修改
        }

        /// <summary>
        /// 执行发送服务器命令 - 显示加载弹窗
        /// </summary>
        private async void ExecuteSendToServer(object parameter)
        {
            var loadingWindow = new Views.LoadingWindow("正在修改尺寸中......");
            loadingWindow.Show();
            
            try
            {
                AddLog("开始发送到服务器...");
                var (success, message) = await Services.MTresultConversionService.SendToServerAsync();
                
                // 关闭加载窗口
                loadingWindow.Close();
                
                if (success)
                {
                    // 先显示成功弹窗
                    System.Windows.MessageBox.Show(message, "成功", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
                    
                    // 用户点击确定后，触发重新加载
                    AddLog("服务器请求成功");
                    RequestResultModelReload?.Invoke();
                }
                else
                {
                    AddLog("服务器请求失败");
                    System.Windows.MessageBox.Show(message, "错误", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                loadingWindow.Close();
                AddLog($"发送服务器失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 检查参数是否有修改
        /// </summary>
        /// <returns>有修改返回 true，否则返回 false</returns>
        private bool HasParameterChanges()
        {
            if (_originalParameters == null) return false;
            
            foreach (var part in PartSelections)
            {
                if (_originalParameters.TryGetValue(part.PartName, out var original))
                {
                    // 比较编辑后的参数和原始参数
                    if (!string.Equals(part.EditableParameters?.Trim(), original?.Trim(), StringComparison.Ordinal))
                    {
                        return true; // 发现修改
                    }
                }
            }
            
            return false; // 没有修改
        }

        /// <summary>
        /// 自动触发发送服务器（保存后调用）
        /// </summary>
        private async void DelayedSendToServer()
        {
            ExecuteSendToServer(null);
        }

        /// <summary>
        /// 执行发送服务器命令 - 显示加载弹窗
        /// </summary>
        private async void ExecuteSendToServer(object parameter)
        {
            var loadingWindow = new Views.LoadingWindow("正在修改尺寸中......");
            loadingWindow.Show();
            
            try
            {
                AddLog("开始发送到服务器...");
                var (success, message) = await Services.MTresultConversionService.SendToServerAsync();
                
                // 关闭加载窗口
                loadingWindow.Close();
                
                if (success)
                {
                    // 先显示成功弹窗
                    System.Windows.MessageBox.Show(message, "成功", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
                    
                    // 用户点击确定后，触发重新加载
                    AddLog("服务器请求成功");
                    RequestResultModelReload?.Invoke();
                }
                else
                {
                    AddLog("服务器请求失败");
                    System.Windows.MessageBox.Show(message, "错误", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                loadingWindow.Close();
                AddLog($"发送服务器失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 尺寸修改：更新MTresult.json的VariablesJson字段，并生成VariablesJson_modify字段
        /// </summary>
        private void SizeModify()
        {
            try
            {
                string mtResultPath = PathConfig.MTResultJson;
                if (!File.Exists(mtResultPath))
                {
                    AddLog("错误：MTresult.json文件不存在");
                    return;
                }

                // 读取MTresult.json
                string jsonContent = File.ReadAllText(mtResultPath);
                var mtResult = JsonConvert.DeserializeObject<dynamic>(jsonContent);

                if (mtResult?.Parts == null)
                {
                    AddLog("错误：MTresult.json格式错误");
                    return;
                }

                // 更新每个零件的VariablesJson_modify（VariablesJson保持不变）
                var parts = new List<PartSelectionInfo>();
                int updatedCount = 0;

                foreach (var part in mtResult.Parts)
                {
                    var partInfo = new PartSelectionInfo
                    {
                        Id = part.Id != null ? (int)part.Id : 0,
                        ParentId = part.ParentId != null ? (int?)part.ParentId : null,
                        PartName = part.PartName?.ToString() ?? "",
                        Path = part.Path?.ToString() ?? "",
                        VariablesJson = part.VariablesJson?.ToString() ?? "[]",
                        ParentName = part.ParentName?.ToString() ?? "",
                        Replace = part.Replace != null && (bool)part.Replace,
                        OldPartName = part.OldPartName?.ToString() ?? ""
                    };

                    // 查找对应的编辑后的零件（在界面上显示的）
                    var editedPart = PartSelections.FirstOrDefault(p => p.PartName == partInfo.PartName);
                    
                    if (editedPart != null && !string.IsNullOrEmpty(editedPart.EditableParameters))
                    {
                        // 无论用户是否修改，都保存当前编辑框的值到 VariablesJson_modify
                        partInfo.VariablesJson_modify = ParseEditableParametersToJson(
                            editedPart.EditableParameters, 
                            partInfo.VariablesJson);
                        updatedCount++;
                    }
                    else
                    {
                        // 界面上没有这个零件，保持现有的 VariablesJson_modify 或使用 VariablesJson
                        partInfo.VariablesJson_modify = part.VariablesJson_modify?.ToString() ?? partInfo.VariablesJson;
                    }

                    parts.Add(partInfo);
                }

                // 保存更新后的MTresult.json
                var updatedData = new
                {
                    MachineToolName = mtResult.MachineToolName?.ToString() ?? "",
                    Parameter2Info = mtResult.Parameter2Info?.ToString() ?? "",
                    SavePath = mtResult.SavePath?.ToString() ?? "",
                    Parts = parts,
                    SaveTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                };

                string updatedJson = JsonConvert.SerializeObject(updatedData, Formatting.Indented);
                File.WriteAllText(mtResultPath, updatedJson);

                AddLog($"尺寸修改完成，更新了 {updatedCount} 个零件，已生成 VariablesJson_modify 字段");
            }
            catch (Exception ex)
            {
                AddLog($"尺寸修改失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 将编辑后的参数字符串转换为VariablesJson格式
        /// </summary>
        private string ParseEditableParametersToJson(string editableParams, string originalJson)
        {
            try
            {
                // 解析原始JSON获取变量结构
                var originalVars = JsonConvert.DeserializeObject<List<dynamic>>(originalJson);
                if (originalVars == null || originalVars.Count == 0) return originalJson;

                // 解析编辑后的参数：格式为 "参数名:值、参数名2:值2"
                var paramPairs = editableParams.Split('、');
                var paramDict = new Dictionary<string, string>();

                foreach (var pair in paramPairs)
                {
                    var parts = pair.Split(':');
                    if (parts.Length == 2)
                    {
                        paramDict[parts[0].Trim()] = parts[1].Trim();
                    }
                }

                // 更新值
                foreach (var variable in originalVars)
                {
                    string displayName = variable.DisplayName?.ToString();
                    if (!string.IsNullOrEmpty(displayName) && paramDict.ContainsKey(displayName))
                    {
                        variable.Value = paramDict[displayName];
                    }
                }

                return JsonConvert.SerializeObject(originalVars);
            }
            catch
            {
                return originalJson;
            }
        }

        // 添加日志
        public void AddLog(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
                return;

            var logEntry = $"[{DateTime.Now.ToString(LOG_TIME_FORMAT)}] {message}";
            ModificationLogs.Insert(0, logEntry);
            
            // 保持日志数量在限制范围内
            while (ModificationLogs.Count > MAX_LOG_ENTRIES)
            {
                ModificationLogs.RemoveAt(ModificationLogs.Count - 1);
            }
        }


    }

    // 零件选型信息
    public class PartSelectionInfo : ViewModelBase
    {
        private string _editableParameters;
        
        public int Id { get; set; }
        public int? ParentId { get; set; }
        public string PartName { get; set; }
        public string Path { get; set; }
        public string VariablesJson { get; set; }
        public string VariablesJson_modify { get; set; } // 修改后的实际值
        public string ParentName { get; set; }
        public bool Replace { get; set; }
        public string OldPartName { get; set; } // 被替换前的旧零件名
        
        // 可编辑参数（用于尺寸修改）
        public string EditableParameters
        {
            get => _editableParameters;
            set => SetProperty(ref _editableParameters, value);
        }
        
        // 自动从MTresult.json解析，不存储
        // 优先使用 VariablesJson_modify，如果不存在则使用 VariablesJson
        [Newtonsoft.Json.JsonIgnore]
        public string Parameters => ParseParameters(VariablesJson_modify ?? VariablesJson);
        
        private static string ParseParameters(string json)
        {
            try
            {
                if (string.IsNullOrEmpty(json)) return "";
                var vars = JsonConvert.DeserializeObject<List<dynamic>>(json);
                return vars == null ? "" : string.Join("、", vars.Select(v => $"{v.DisplayName}:{v.Value}"));
            }
            catch { return ""; }
        }
    }
}
