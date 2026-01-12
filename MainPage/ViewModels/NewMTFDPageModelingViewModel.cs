using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
//using System.Linq;
//using System.Windows;
using System.Windows.Input;
//using System.Windows.Media.Media3D;
using Newtonsoft.Json;
using SqlHelper.Models;
using SqlHelper.Services;
using MainPage.Models;

namespace MainPage.ViewModels
{
    public class NewMTFDPageModelingViewModel : ViewModelBase
    {
        // 常量定义
        private const int MAX_LOG_ENTRIES = 100;
        private const string LOG_TIME_FORMAT = "HH:mm:ss";

        private readonly IDatabase _database;
        private string _selectedComponent;
        private ObservableCollection<string> _modificationLogs;
        private string _machineToolName = "机床A";
        private string _parameter2Info = "参数2: 待定";
        private ObservableCollection<PartSelectionInfo> _partSelections;

        // 优化建议对话框打开委托（由 View 层注入）
        public Action ShowOptimizationSuggestion { get; set; }
        // 在app.xaml.cs中通过依赖注入传递,不需要无参构造函数
        //public NewMTFDPageModelingViewModel() : this(null)
        //{
        //}
        public NewMTFDPageModelingViewModel(IDatabase database)
        {
            _database = database;

            // 初始化修改日志
            ModificationLogs = new ObservableCollection<string>
            {
                $"[{DateTime.Now.ToString(LOG_TIME_FORMAT)}] 等待加载3D模型..."
            };

            // 初始化空列表
            PartSelections = new ObservableCollection<PartSelectionInfo>();

            // 初始化命令
            OpenOptimizationSuggestionCommand = new RelayCommand(ExecuteOpenOptimizationSuggestion);
            ReloadDataCommand = new RelayCommand(ExecuteReloadData);

            // 从JSON加载配置并查询数据库
            LoadMachineConfigurationFromJson();
        }

        // 初始化零件选型数据
        private void InitializePartSelections()
        {
            PartSelections = new ObservableCollection<PartSelectionInfo>
            {
                new PartSelectionInfo
                {
                    PartName = "双立柱",
                    Parameters = "参数1:100，参数2:200",
                    Model = "静压导轨",
                    ModelParameters = "参数1:100，参数2:200"
                },
                new PartSelectionInfo
                {
                    PartName = "主轴箱",
                    Parameters = "参数1:150，参数2:300",
                    Model = "电主轴",
                    ModelParameters = "参数1:150，参数2:300"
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

        // 重新加载数据命令
        public ICommand ReloadDataCommand { get; }

        // 执行打开优化建议
        private void ExecuteOpenOptimizationSuggestion(object parameter)
        {
            ShowOptimizationSuggestion?.Invoke();
            AddLog("打开优化建议对话框");
        }

        // 执行重新加载数据
        private void ExecuteReloadData(object parameter)
        {
            AddLog("手动触发重新加载数据...");
            LoadMachineConfigurationFromJson();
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

        /// <summary>
        /// 从JSON文件加载机床配置并查询数据库
        /// </summary>
        private void LoadMachineConfigurationFromJson()
        {
            try
            {
                AddLog($"开始加载配置文件: {PathConfig.ChooseResultJson}");

                // 检查文件是否存在
                if (!File.Exists(PathConfig.ChooseResultJson))
                {
                    AddLog($"配置文件不存在: {PathConfig.ChooseResultJson}");
                    AddLog("请确保选型结果已保存到该路径");
                    return;
                }

                // 检查数据库服务是否可用
                if (_database == null)
                {
                    AddLog("数据库服务未初始化");
                    return;
                }

                // 读取JSON配置
                string jsonContent = File.ReadAllText(PathConfig.ChooseResultJson);
                AddLog($"读取到JSON内容: {jsonContent}");

                var config = JsonConvert.DeserializeObject<MachineConfig>(jsonContent);

                if (config == null || string.IsNullOrEmpty(config.AssemblyType) || string.IsNullOrEmpty(config.Specification))
                {
                    AddLog("配置文件格式错误，解析结果为null或缺少字段");
                    return;
                }

                // 更新界面显示
                MachineToolName = config.AssemblyType;
                Parameter2Info = config.Specification;
                AddLog($"从JSON加载配置 - 机床类型: {config.AssemblyType}, 规格: {config.Specification}");

                // 查询数据库获取零件信息
                LoadPartsFromDatabase(config.AssemblyType, config.Specification);
            }
            catch (Exception ex)
            {
                AddLog($"加载配置失败: {ex.Message}");
                AddLog($"异常堆栈: {ex.StackTrace}");
            }
        }
        /// specification 这个参数有什么具体意义嘛？
        /// <summary>
        /// 从数据库加载零件信息
        /// </summary>
        private void LoadPartsFromDatabase(string assemblyType, string specification)
        {
            try
            {
                string tableName = $"{assemblyType}_{specification}";
                AddLog($"开始查询数据库表: {tableName}");

                int result = _database.LoadAssemblyTableAndSpecificationTable(
                    tableName, out List<OccurrenceSqlModel> occurrenceSqlModels, out string resultInfo);

                AddLog($"数据库查询返回代码: {result}");

                if (result != 0)
                {
                    AddLog($"数据库查询失败: {resultInfo}");
                    return;
                }

                PartSelections = new ObservableCollection<PartSelectionInfo>();
                
                if (occurrenceSqlModels == null || occurrenceSqlModels.Count == 0)
                {
                    AddLog("数据库返回空结果");
                    return;
                }

                AddLog($"查询到 {occurrenceSqlModels.Count} 条记录");

                foreach (var occ in occurrenceSqlModels)
                {
                    if (occ.Variables == null || occ.Variables.Count == 0)
                        continue;

                    var part = CreatePartFromOccurrence(occ);
                    if (part != null)
                    {
                        PartSelections.Add(part);
                        AddLog($"添加零件: {part.PartName}, 参数: {part.Parameters}");
                    }
                }

                AddLog($"成功加载 {PartSelections.Count} 个零件信息");
            }
            catch (Exception ex)
            {
                AddLog($"数据库查询异常: {ex.Message}");
            }
        }

        /// <summary>
        /// 从数据库记录创建零件信息
        /// </summary>
        private PartSelectionInfo CreatePartFromOccurrence(OccurrenceSqlModel occ)
        {
            try
            {
                var paramsList = new List<string>();

                foreach (var v in occ.Variables)
                {
                    var result = ExtractVariableProperties(v);
                    if (!string.IsNullOrEmpty(result.Item1))
                    {
                        paramsList.Add($"{result.Item1}:{result.Item2}");
                    }
                }

                if (paramsList.Count == 0)
                    return null;

                return new PartSelectionInfo
                {
                    PartName = occ.OccurrenceName ?? "未命名零件",
                    Parameters = string.Join("、", paramsList)
                };
            }
            catch (Exception ex)
            {
                AddLog($"处理零件 {occ.OccurrenceName} 失败: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// 提取变量属性（DisplayName和Value）
        /// </summary>
        private (string displayName, string value) ExtractVariableProperties(dynamic variable)
        {
            try
            {
                // 尝试直接访问动态属性
                string displayName = variable.DisplayName?.ToString() ?? "";
                string value = variable.Value?.ToString() ?? "";
                return (displayName, value);
            }
            catch
            {
                // 如果失败，尝试通过反射访问
                try
                {
                    var type = variable.GetType();
                    var displayName = type.GetProperty("DisplayName")?.GetValue(variable)?.ToString() ?? "";
                    var value = type.GetProperty("Value")?.GetValue(variable)?.ToString() ?? "";
                    return (displayName, value);
                }
                catch
                {
                    return ("", "");
                }
            }
        }
    }

    // 机床配置类（用于JSON反序列化）
    public class MachineConfig
    {
        public string AssemblyType { get; set; }
        public string Specification { get; set; }
    }

    // 零件选型信息
    public class PartSelectionInfo
    {
        public string PartName { get; set; }       // 零件名称
        public string Parameters { get; set; }      // 参数
        public string Model { get; set; }          // 名款
        public string ModelParameters { get; set; } // 名款参数
    }
}
