using MainPage.Models;
using MainPage.Services;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SqlHelper.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using static MainPage.Models.Utils;

namespace MainPage.ViewModels.NewProject
{
    // 需求参数模型
    public class RequirementParameter
    {
        public string ParameterName { get; set; }
        public string ParameterValue { get; set; }
    }
    // 下拉框数据类型，可以控制单项的启用禁用状态
    public class ComboBoxItem
    {
        public string Name { get; set; }// 数据名称
        public bool IsEnabled { get; set; } // 是否可选
    }

    // 用户参数输入项模型
    public class UserParameterItem : ViewModelBase
    {
        private string _value = string.Empty;
        public string Name { get; set; }
        public string Value
        {
            get => _value;
            set => SetProperty(ref _value, value);
        }
    }

    public class NewMTFDPageViewModel : ViewModelBase
    {
        // 流程步骤
        private const int TOTAL_STEPS = 2;  
        private const int STEP_KNOWLEDGE_CONFIG = 1;
        private const int STEP_STRUCTURE_MODELING = 2;

        // ai推理参数存放文件
        private const string AI_INFERENCE_FILE = "aiinf.ini";
        private const string AI_INFERENCE_MODIFIED_FILE = "aiinf_modify.ini";

        private readonly MTFDProjectData _projectData;
        private int _currentStep = 1; // 当前步骤，默认从步骤1开始
        private string _statusMessage; // 状态消息
        private bool _isInferring;// 正在推理中标志
        private string _inferenceResult;// AI推理结果
        private RequirementParameter _selectedParameter;// 选中的参数
        private string _userParam; // 用户参数显示

        // 推理服务
        private AppConfigService _configService;// 配置文件
        private DeepSeekApiService _deepSeekApi;// ai接口
        private IDatabase _database; // 数据库接口
        private readonly List<ChatMessage> _chatHistory = new List<ChatMessage>();
        private const int MaxChatHistoryMessages = 80;
        // 用户参数级联选择
        private JObject _userParamConfig; // 用户参数JSON
        private ComboBoxItem _selectedGearType; // 选中的齿轮类型
        private ComboBoxItem _selectedModificationMethod; // 选中的修型方式
        private ComboBoxItem _selectedProcessingMethodItem; // 选中的加工方式
        private ComboBoxItem _selectedAccuracyGrades;// 选中的精度等级

        public NewMTFDPageViewModel()
        {
            _projectData = new MTFDProjectData();
            // 用户参数级联选择集合
            GearTypes = new ObservableCollection<ComboBoxItem>();
            ModificationMethods = new ObservableCollection<ComboBoxItem>();
            ProcessingMethodItems = new ObservableCollection<ComboBoxItem>();
            BasicParameters = new ObservableCollection<UserParameterItem>();
            AccuracyGrades = new ObservableCollection<ComboBoxItem>();

            // 初始化命令
            PreviousCommand = new RelayCommand(_ => GoPrevious(), _ => CanGoPrevious);// 上一步
            NextCommand = new RelayCommand(async _ => await GoNextAsync(), _ => CanGoNext);//下一步

            // 延迟初始化服务（避免构造函数阻塞）
            System.Windows.Application.Current?.Dispatcher.BeginInvoke(new Action(() =>
            {
                try
                {
                    _configService = new AppConfigService();
                    _deepSeekApi = new DeepSeekApiService(_configService.ApiKey);
                    _database = new MySqlDatabase();
                    InitializeCollections();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"NewMTFDPageViewModel Init Error: {ex.Message}");
                }
            }), System.Windows.Threading.DispatcherPriority.Background);

            UpdateStatusMessage();
        }
        #region

        // 用户参数级联选择集合
        public ObservableCollection<ComboBoxItem> GearTypes { get; } // 齿轮类型
        public ObservableCollection<ComboBoxItem> ModificationMethods { get; } // 修型方式
        public ObservableCollection<ComboBoxItem> ProcessingMethodItems { get; } // 加工方式
        public ObservableCollection<UserParameterItem> BasicParameters { get; } // 基本参数
        public ObservableCollection<ComboBoxItem> AccuracyGrades { get; } // 基本参数

        public string UserParam
        {
            get => _userParam;
            set => SetProperty(ref _userParam, value);
        }
        public ComboBoxItem SelectedGearType
        {
            get => _selectedGearType;
            set
            {
                if (SetProperty(ref _selectedGearType, value))
                    OnGearTypeChanged();
            }
        }

        /// 选中的修型方式（级联：更新加工方式列表）
        public ComboBoxItem SelectedModificationMethod
        {
            get => _selectedModificationMethod;
            set
            {
                if (SetProperty(ref _selectedModificationMethod, value))
                    OnModificationMethodChanged();
            }
        }

        /// 选中的加工方式（级联：更新基本参数列表）
        public ComboBoxItem SelectedProcessingMethodItem
        {
            get => _selectedProcessingMethodItem;
            set
            {
                if (SetProperty(ref _selectedProcessingMethodItem, value))
                    OnProcessingMethodChanged();
            }
        }
        public ComboBoxItem SelectedAccuracyGrade
        {
            get => _selectedAccuracyGrades;
            set => SetProperty(ref _selectedAccuracyGrades, value);
        }
        public RequirementParameter SelectedParameter
        {
            get => _selectedParameter;
            set => SetProperty(ref _selectedParameter, value);
        }
        // 是否正在推理
        public bool IsInferring
        {
            get => _isInferring;
            set => SetProperty(ref _isInferring, value);
        }

        // AI推理结果
        public string InferenceResult
        {
            get => _inferenceResult;
            set => SetProperty(ref _inferenceResult, value);
        }
        // 用户需求输入
        public string UserRequirement
        {
            get => _projectData.UserRequirement;
            set
            {
                if (_projectData.UserRequirement != value)
                {
                    _projectData.UserRequirement = value;
                    OnPropertyChanged(nameof(UserRequirement));
                    OnPropertyChanged(nameof(CanGoNext));
                }
            }
        }
        public int CurrentStep
        {
            get => _currentStep;
            set
            {
                if (_currentStep != value)
                {
                    _currentStep = value;
                    OnPropertyChanged(nameof(CurrentStep));
                    OnPropertyChanged(nameof(IsStep1));
                    OnPropertyChanged(nameof(IsStep2));
                    OnPropertyChanged(nameof(CanGoPrevious));
                    OnPropertyChanged(nameof(CanGoNext));
                    UpdateStatusMessage();
                }
            }
        }
        // 步骤可见性绑定
        public bool IsStep1 => CurrentStep == STEP_KNOWLEDGE_CONFIG;  // 步骤1：参数配置
        public bool IsStep2 => CurrentStep == STEP_STRUCTURE_MODELING;  // 步骤2：结构建模
        // 状态消息
        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        #endregion
        private void InitializeCollections()
        {
            try
            {
                _configService.GetSectionValues("ACCURACY_GRADES", AccuracyGrades);
                SelectedAccuracyGrade = AccuracyGrades.FirstOrDefault();
                LoadUserParameters();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"InitializeCollections Error: {ex.Message}");
            }
        }
        /// <summary>
        /// 从app_config.json加载"用户参数"节点，填充齿轮类型列表
        /// </summary>
        private void LoadUserParameters()
        {
            try
            {
                var json = File.ReadAllText(_configService.ConfigFilePath);
                var root = JObject.Parse(json);
                _userParamConfig = root["用户参数"] as JObject;

                if (_userParamConfig == null) return;

                GearTypes.Clear();
                foreach (var prop in _userParamConfig.Properties())
                {
                    var gearObj = prop.Value as JObject;
                    if (gearObj == null) continue;

                    bool isEnabled = gearObj["是否可用"]?.Value<bool>() ?? false;
                    GearTypes.Add(new ComboBoxItem { Name = prop.Name, IsEnabled = isEnabled });
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"LoadUserParameters Error: {ex.Message}");
            }
        }

        /// <summary>
        /// 齿轮类型变更时，更新修型方式列表
        /// </summary>
        private void OnGearTypeChanged()
        {
            ModificationMethods.Clear();
            ProcessingMethodItems.Clear();
            BasicParameters.Clear();
            SelectedModificationMethod = null;
            SelectedProcessingMethodItem = null;

            if (_selectedGearType == null || _userParamConfig == null) return;

            var gearObj = _userParamConfig[_selectedGearType.Name] as JObject;
            if (gearObj == null) return;

            var modMethods = gearObj["修型方式"] as JObject;
            if (modMethods == null) return;

            foreach (var prop in modMethods.Properties())
            {
                ModificationMethods.Add(new ComboBoxItem { Name = prop.Name, IsEnabled = true });
            }
        }

        /// <summary>
        /// 修型方式变更时，更新加工方式列表
        /// </summary>
        private void OnModificationMethodChanged()
        {
            ProcessingMethodItems.Clear();
            BasicParameters.Clear();
            SelectedProcessingMethodItem = null;

            if (_selectedModificationMethod == null || _selectedGearType == null || _userParamConfig == null) return;

            var gearObj = _userParamConfig[_selectedGearType.Name] as JObject;
            var modMethods = gearObj?["修型方式"] as JObject;
            var modObj = modMethods?[_selectedModificationMethod.Name] as JObject;
            if (modObj == null) return;

            var processingMethods = modObj["加工方式"] as JObject;
            if (processingMethods != null)
            {
                foreach (var prop in processingMethods.Properties())
                {
                    bool isEnabled = prop.Value.Value<bool>();
                    ProcessingMethodItems.Add(new ComboBoxItem { Name = prop.Name, IsEnabled = isEnabled });
                }
            }
        }

        /// <summary>
        /// 加工方式变更时，显示基本参数输入字段
        /// </summary>
        private void OnProcessingMethodChanged()
        {
            BasicParameters.Clear();

            if (_selectedProcessingMethodItem == null || _selectedModificationMethod == null
                || _selectedGearType == null || _userParamConfig == null) return;

            var gearObj = _userParamConfig[_selectedGearType.Name] as JObject;
            var modMethods = gearObj?["修型方式"] as JObject;
            var modObj = modMethods?[_selectedModificationMethod.Name] as JObject;
            if (modObj == null) return;

            var parameters = modObj["基本参数"] as JArray;
            if (parameters != null)
            {
                foreach (var param in parameters)
                {
                    BasicParameters.Add(new UserParameterItem { Name = param.Value<string>() });
                }
            }
        }

        // 导航命令
        public ICommand PreviousCommand { get; }
        public ICommand NextCommand { get; }
        // 参数管理命令
        //public ICommand AddParameterCommand { get; }
        //public ICommand DeleteParameterCommand { get; }
        //public bool CanDeleteParameter => SelectedParameter != null;
        //public ICommand AddParameterCommand { get; }
        //public ICommand DeleteParameterCommand { get; }
        //public bool CanDeleteParameter => SelectedParameter != null;
        // 是否可以后退（步骤1也允许点击，会弹出确认框）
        public bool CanGoPrevious => true;
        public bool CanGoNext => ValidateCurrentStep();// 是否可以前进
        private void GoPrevious()
        {
            // 步骤1（参数配置）点击上一步，弹出确认对话框
            if (CurrentStep == STEP_KNOWLEDGE_CONFIG)
            {
                var result = MessageBox.Show(
                    "是否确定重新输入参数需求？\n\n当前配置的参数将会被清空。",
                    "确认返回",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);
                
                if (result == MessageBoxResult.Yes)
                {
                    // 用户确认，清空参数并关闭页面或返回上级
                    //ClearParameters();
                    // 可以触发关闭页面的事件
                    OnRequestClose?.Invoke();
                }
                return;
            }
            
            // 步骤2（结构建模）返回步骤1
            if (CurrentStep == STEP_STRUCTURE_MODELING)
            {
                var result = MessageBox.Show(
                    "是否确定返回上一步？\n\n当前的推理结果将会被清空。",
                    "确认返回",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);
                
                if (result != MessageBoxResult.Yes)
                {
                    return; // 用户取消
                }
                
                // 用户确认，清空推理结果
                InferenceResult = string.Empty;
            }
            
            if (CurrentStep > 1)
            {
                CurrentStep--;
            }
        }
        // 请求关闭页面的事件
        public event Action OnRequestClose;

        private async Task GoNextAsync()
        {
            if (!CanGoNext) return;
            // 在步骤1点击下一步时，执行AI推理（推理完成后才切换步骤）
            if (CurrentStep == STEP_KNOWLEDGE_CONFIG)
            {
                if (string.IsNullOrWhiteSpace(InferenceResult))
                {
                    // 更新用户参数显示
                    var paramStr = string.Join(", ", BasicParameters
                        .Where(p => !string.IsNullOrWhiteSpace(p.Value))
                        .Select(p => $"{p.Name}={p.Value}"));
                    UserParam = $"用户参数：" +
                       $"\r 零件类型:{_selectedGearType?.Name} \r 修形方式：{_selectedModificationMethod?.Name}" +
                       $"\r 加工方式：{_selectedProcessingMethodItem?.Name}" +
                       $"\r 基本参数：{paramStr}";
                    Logger.Log($"用户参数: {UserParam}");
                    // 执行AI推理
                    await StartInferenceAsync();
                    return; 
                }
                else
                {
                    // 有推理结果了，保存并切换到下一步
                    await SaveInferenceResultAsync();
                }
            }
            // 切换到下一步
            if (CurrentStep < TOTAL_STEPS)
            {
                CurrentStep++;
            }
            
            // 执行新步骤的初始化逻辑
            await ProcessCurrentStepAsync();
        }
        
        // 保存修改后的AI推理结果
        private async Task SaveInferenceResultAsync()
        {
            await Task.Run(() =>
            {
                try
                {
                    var folderPath = GetTempFolderPath();
                    if (!Directory.Exists(folderPath))
                    {
                        Directory.CreateDirectory(folderPath);
                    }
                    var filePath = Path.Combine(folderPath, AI_INFERENCE_MODIFIED_FILE);
                    File.WriteAllText(filePath, InferenceResult ?? string.Empty, Encoding.UTF8);
                }
                catch (Exception ex)
                {
                    // 记录错误日志，但不影响用户继续操作
                    System.Diagnostics.Debug.WriteLine($"保存AI推理结果失败: {ex}");
                    StatusMessage = "保存失败，但不影响继续操作";
                }
            });
        }
        

        // 验证当前步骤
        private bool ValidateCurrentStep()
        {
            switch (CurrentStep)
            {
                case STEP_KNOWLEDGE_CONFIG:
                case STEP_STRUCTURE_MODELING:
                    return true;
                default:
                    return false;
            }
        }

        // 处理当前步骤的业务逻辑（进入步骤时执行）
        private async Task ProcessCurrentStepAsync()
        {
            _projectData.CurrentStep = CurrentStep;

            switch (CurrentStep)
            {
                case STEP_KNOWLEDGE_CONFIG:
                    // 步骤1：参数配置页面，无需特殊初始化
                    break;
                    
                case STEP_STRUCTURE_MODELING:
                    // 步骤2：结构建模
                    await Task.Delay(100);
                    break;
                    
                default:
                    await Task.Delay(10);
                    break;
            }
        }
        // 更新状态消息
        private void UpdateStatusMessage()
        {
            StatusMessage = CurrentStep switch
            {
                1 => "请输入机床需求描述，包括加工类型、精度要求等",
                2 => "根据设计参数，进行机床构型设计",
                _ => ""
            };
        }
        /// <summary>
        /// 推理算法开始
        /// 使用大模型加Tool接口，完成复杂推理工作。
        /// </summary>
        /// <returns></returns>0
        private async Task StartInferenceAsync()
        {

            //测试代码强制选择固定的机床型号
            var chooseResultPath = Path.Combine(GetTempFolderPath(), "chooseresult.json");
            var mechToolOut = "{\"AssemblyType\": \"YKV20100\", \"Specification\": \"01\"}";
            File.WriteAllText(chooseResultPath, mechToolOut, Encoding.UTF8);
            InferenceResult = "【测试模式】已选择固定机床型号：YKV20100 / 01";
            Logger.Log($"[测试模式] 强制选择: {mechToolOut}");

            //IsInferring = true;
            //StatusMessage = "正在进行AI推理，请稍候...";
            //var filePath = Path.Combine(GetTempFolderPath(), AI_INFERENCE_FILE);
            //var toolList = LoadToolList();
            //Logger.Log($"[工具列表] {toolList}");
            //try
            ////步骤四：返回报告，要包括推理过程，选择的机床（必须选择一个），替换的零件（至少替换一个），零件参数修改(至少修改一个参数)。
            //{
            //    var systemPrompt =
            //        "你是一个机床设计专家，你现在要解决一个机床设计的问题。为此，你需要将问题分解为多个步骤，" +
            //        "步骤一：根据加工零件的加工要求选择合适机床，必须选择一个现有的，选择后使用工具将结果写入到本地，因为后续你需要在此机床的基础上进行更改。" +
            //        "步骤二：分析当前机床的零部件，这一步你可以使用工具查询你上一步选择的机床的零部件和零部件的参数。" +
            //        "步骤三：分析当前机床：如果需要进行零件替换，使用零件库查询工具，查询当前零件库有无可替换零件，如果需要进行零件的大小则输出零件大小修改参数。" +
            //        "步骤四：返回报告，要包括推理过程，选择的机床（必须选择一个），替换的零件（至少替换一个），零件参数修改(优先根据description修改,至少修改一个参数)。" +
            //        "请严格使用以下 XML 标签格式输出：\r\n" +
            //        "- <question> 用户问题\r\n" +
            //        "- <thought> 思考\r\n" +
            //        "- <action> 采取的工具操作\r\n" +
            //        "- <arguments>调用工具的参数" +
            //        "- <observation> 工具或环境返回的结果\r\n" +
            //        "- <final_answer> 最终答案\r\n\r\n" +
            //        "规则：\r\n" +
            //        "1) 每次回复必须包含 <thought>，且后面只能跟 <action> 或 <final_answer>。\r\n" +
            //        "2) 输出 <action> 后必须停止，等待真实 <observation>。\r\n" +
            //        "3) 若参数包含多行，请使用 \\n 表示。\r\n\r\n" +
            //        "4) 使用<arguments>时参数格式一定要正确：例子：{\"参数名 \":\"内容\"},注意：引号一定要用双引号" +
            //        $"可用工具：\r\n{toolList}";

            //    var userMessage =
            //        $"以下是用户提供的零件参数：{UserParam}，生成对应的机床参数报告";
            //    InferenceResult += userMessage;
            //    var aiResponse = await RunInferenceWithToolsAsync(systemPrompt, userMessage, 0.5);
            //    Logger.Log($"[AI最终回复] {aiResponse}");
            //    if (!string.IsNullOrEmpty(aiResponse))
            //    {
            //        InferenceResult += $"\n\n=== 注意：以下内容包含AI生成===\n{aiResponse}";
            //    }
            //}
            //catch (Exception ex)
            //{
            //    Logger.LogError($"[StartInferenceAsync] {ex}");
            //    InferenceResult += $"\n\nAI调用失败: {ex.Message}";
            //}
            //finally
            //{
            //    IsInferring = false;
            //}
            //File.WriteAllText(filePath, InferenceResult ?? string.Empty, Encoding.UTF8);
            //Logger.Log($"[推理结束] 结果已写入 {filePath}");
        }

        private string LoadToolList()
        {
            try
            {
                var toolsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "configs", "tools.json");
                if (!File.Exists(toolsPath))
                {
                    return "[]";
        }

                var json = File.ReadAllText(toolsPath, Encoding.UTF8);
                var root = JObject.Parse(json);
                var toolsToken = root["TOOLS"];
                return toolsToken?.ToString() ?? "[]";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"LoadToolList Error: {ex.Message}");
                return "[]";
            }
        }
        /// <summary>
        /// 加载好工具列表和系统提示词和用户需求后，进行带工具调用的推理流程
        /// </summary>
        /// <param name="systemPrompt">系统提示词</param>
        /// <param name="userMessage">用户需求</param>
        /// <param name="temperature">温度</param>
        /// <returns></returns>
        private async Task<string> RunInferenceWithToolsAsync(string systemPrompt, string userMessage, double temperature)
        {
            // 记录聊天历史
            AddToChatHistory("user", userMessage);
            string latestAssistantReply = string.Empty;
            const int maxTurns = 12;

            for (int i = 0; i < maxTurns; i++)
            {
                Logger.Log($"[会话轮次] turn={i + 1}/{maxTurns}, historyCount={_chatHistory.Count}");
                var messageChain = new List<ChatMessage>
                {
                    new ChatMessage { Role = "system", Content = systemPrompt }
                };
                messageChain.AddRange(_chatHistory);

                latestAssistantReply = await _deepSeekApi.ChatCompletionAsync(
                    messageChain.ToArray(),
                    temperature: temperature
                );

                AddToChatHistory("assistant", latestAssistantReply);
                Logger.Log($"[AI回复-原文] {latestAssistantReply}");
                InferenceResult += latestAssistantReply;
                // 检查是否包含 final_answer，如果有则结束循环
                if (TryExtractXmlTag(latestAssistantReply, "final_answer", out _))
                {
                    Logger.Log("[会话] 检测到 final_answer，结束工具循环");
                    return latestAssistantReply;
                }
                // 检查是否包含 action，如果没有则结束循环
                if (!TryExtractActionText(latestAssistantReply, out var actionText))
                {
                    Logger.Log("[会话] 未检测到 action 标签，结束工具循环");
                    return latestAssistantReply;
                }
                Logger.Log($"[会话] 检测到 action={actionText}");
                // 执行action对应的工具，并将结果作为observation追加到历史中，继续下一轮对话
                if (!TryParseToolCall(actionText, out var functionName, out var args))
                {
                    Logger.Log($"[工具解析失败] 原始action={actionText}");
                    return $"工具调用格式错误：{actionText}";
                }
                Logger.Log($"[工具解析成功] function={functionName}, args={JObject.FromObject(args)}");
                var toolResult = await ExecuteToolAsync(functionName, args);
                Logger.Log($"[工具结果] {toolResult}");

                var observationMessage = $"<observation>{toolResult}</observation>";
                AddToChatHistory("user", observationMessage);
                Logger.Log("[会话] observation 已追加到历史");
            }

            Logger.Log("[会话] 达到最大轮次，返回最新回复");
            return latestAssistantReply;
        }
        /// <summary>
        /// 执行工具方法，包含用户确认逻辑
        /// </summary>
        /// <param name="functionName">执行工具的方法名</param>
        /// <param name="args">执行工具的方法名方法参数列表</param>
        /// <returns></returns>
        private async Task<string> ExecuteToolAsync(string functionName, Dictionary<string, string> args)
        {
            Logger.Log($"[工具执行] function={functionName}, args={JObject.FromObject(args)}");
            switch (functionName)
            {
                case "query_machine_types":
                    {
                       if (!ToolWithConfirmation("机床查询工具"))
                        {
                            return "用户拒绝执行查询机床类型工具。";
                        }
                        return await Task.Run(() =>
                        {
                            string resultInfo;
                            List<(string Type, string Spec,string description)> results;
                            int resultCode = _database.GetAssemblyTypesAndSpecifications(out results, out resultInfo);

                            if (resultCode != 0 || results == null || results.Count == 0)
                            {
                                var fail = $"查询机床类型失败：{resultInfo}";
                                Logger.Log($"[工具执行完成] query_machine_types => {fail}");
                                if (!string.IsNullOrWhiteSpace(resultInfo) && resultInfo.IndexOf("Access denied", StringComparison.OrdinalIgnoreCase) >= 0)
                                {
                                    Logger.LogError("[数据库权限错误] 请检查数据库连接配置中的用户名、密码和授权。当前工具逻辑正常，失败原因是数据库拒绝连接。");
                                }
                                return fail;
                            }

                            var ok = string.Join("; ", results.Select(r => $"Type={r.Type}, Spec={r.Spec}，description={r.description}"));
                            Logger.Log($"[工具执行完成] query_machine_types => {ok}");
                            InferenceResult += $"\n\n=== 调用\"查询机床类型\"工具结果为===\n{ok}";
                            return ok;
                        });
                    }
                case "write_machine_types_to_file":
                    {
                        if (!ToolWithConfirmation("保存机床挑选结果"))
                        {
                            return "用户拒绝执行保存机床挑选结果。";
                        }
                        return await Task.Run(() =>
                        {
                            try
                            {
                                if (!args.TryGetValue("content", out string content) || string.IsNullOrWhiteSpace(content))
                                {
                                    return $"写机床类型文件失败：content 为空";
                                }

                                var chooseResultPath = Path.Combine(GetTempFolderPath(), "chooseresult.json");
                                File.WriteAllText(chooseResultPath, content, Encoding.UTF8);

                                Logger.Log($"[工具执行完成] write_machine_types_to_file => 成功写入 {chooseResultPath}");
                                InferenceResult += $"\n\n=== 调用\"保存机床选型结果\"工具结果为===\n[工具执行完成] write_machine_types_to_file => 成功写入 {chooseResultPath}";
                                return $"写机床类型文件成功：{chooseResultPath}";
                            }
                            catch (Exception ex)
                            {
                                Logger.LogError($"[工具执行] write_machine_types_to_file 失败: {ex.Message}");
                                return $"写机床类型文件失败：{ex.Message}";
                            }
                        });
                    }
                case "write_parameters_to_file":
                    {
                        if (!ToolWithConfirmation("保存参数修改结果"))
                        {
                            return "用户拒绝执行保存参数修改结果。";
                        }
                        return await Task.Run(() =>
                        {
                            try
                            {
                                if (!args.TryGetValue("content", out string content) || string.IsNullOrWhiteSpace(content))
                                {
                                    return $"写参数修改结果文件失败：content 为空";
                                }

                                var ModifySuggestionsPath = Path.Combine(GetTempFolderPath(), "ModifySuggestions.json");
                                JArray rootArray = new JArray();

                                if (File.Exists(ModifySuggestionsPath))
                                {
                                    var existingText = File.ReadAllText(ModifySuggestionsPath, Encoding.UTF8);
                                    if (!string.IsNullOrWhiteSpace(existingText))
                                    {
                                        try
                                        {
                                            var existingJson = JToken.Parse(existingText);
                                            if (existingJson is JArray existingArray)
                                            {
                                                rootArray = new JArray(existingArray);
                                            }
                                            else if (existingJson is JObject existingObject)
                                            {
                                                rootArray.Add(existingObject);
                                            }
                                            else
                                            {
                                                rootArray.Add(existingJson);
                                            }
                                        }
                                        catch { }
                                    }
                                }

                                try
                                {
                                    var newToken = JToken.Parse(content);
                                    if (newToken is JArray newArray)
                                    {
                                        foreach (var item in newArray)
                                            rootArray.Add(item);
                                    }
                                    else
                                    {
                                        rootArray.Add(newToken);
                                    }
                                }
                                catch (Exception)
                                {
                                    // 非JSON内容，以字符串项追加
                                    rootArray.Add(content);
                                }

                                File.WriteAllText(ModifySuggestionsPath, rootArray.ToString(Formatting.Indented), Encoding.UTF8);
                                Logger.Log($"[工具执行完成] write_parameters_to_file => 成功写入 {ModifySuggestionsPath}");
                                InferenceResult += $"\n\n=== 调用\"保存机床选型结果\"工具结果为===\n 成功写入 {ModifySuggestionsPath}";
                                return $"写参数修改结果文件成功：{ModifySuggestionsPath}";
                            }
                            catch (Exception ex)
                            {
                                Logger.LogError($"[工具执行] write_parameters_to_file 失败: {ex.Message}");
                                return $"写参数修改结果文件失败：{ex.Message}";
                            }
                        });
                    }
                case "replace_machine_part":
                    {
                        if (!ToolWithConfirmation("保存零件替换结果"))
                        {
                            return "用户拒绝执行保存零件替换结果。";
                        }
                        return await Task.Run(() =>
                        {
                            try
                            {
                                if (!args.TryGetValue("content", out string content) || string.IsNullOrWhiteSpace(content))
                                {
                                    return $"replace_machine_part 失败：content 为空";
                                }

                                var ModifySuggestionsPath = Path.Combine(GetTempFolderPath(), "ModifySuggestions.json");
                                JArray rootArray = new JArray();

                                if (File.Exists(ModifySuggestionsPath))
                                {
                                    var existingText = File.ReadAllText(ModifySuggestionsPath, Encoding.UTF8);
                                    if (!string.IsNullOrWhiteSpace(existingText))
                                    {
                                        try
                                        {
                                            var existingJson = JToken.Parse(existingText);
                                            if (existingJson is JArray existingArray)
                                            {
                                                rootArray = new JArray(existingArray);
                                            }
                                            else if (existingJson is JObject existingObject)
                                            {
                                                rootArray.Add(existingObject);
                                            }
                                            else
                                            {
                                                rootArray.Add(existingJson);
                                            }
                                        }
                                        catch { }
                                    }
                                }

                                try
                                {
                                    var newToken = JToken.Parse(content);
                                    if (newToken is JArray newArray)
                                    {
                                        foreach (var item in newArray)
                                            rootArray.Add(item);
                                    }
                                    else
                                    {
                                        rootArray.Add(newToken);
                                    }
                                }
                                catch (Exception)
                                {
                                    rootArray.Add(content);
                                }

                                File.WriteAllText(ModifySuggestionsPath, rootArray.ToString(Formatting.Indented), Encoding.UTF8);
                                Logger.Log($"[工具执行完成] replace_machine_part => 成功写入 {ModifySuggestionsPath}");
                                InferenceResult += $"\n\n=== 调用\"保存机床选型结果\"工具结果为===\n 成功写入 {ModifySuggestionsPath}";
                                return $"replace_machine_part 成功：{ModifySuggestionsPath}";
                            }
                            catch (Exception ex)
                            {
                                Logger.LogError($"[工具执行] replace_machine_part 失败: {ex.Message}");
                                return $"replace_machine_part 失败：{ex.Message}";
                            }
                        });
                    }
                case "get_machtool_part_data":
                    {
                        return await Task.Run(() =>
                        {
                            try
                            {
                                if (!args.TryGetValue("tableName", out string tableName) || string.IsNullOrWhiteSpace(tableName))
                                {
                                    return "get_machtool_part_data 失败：tableName 参数不能为空";
                                }

                                if (!_database.SqlConnectCheck(out var connMessage))
                                {
                                    Logger.LogError($"[工具执行] get_machtool_part_data 数据库未连接: {connMessage}");
                                    return $"get_machtool_part_data 失败：数据库未连接，原因：{connMessage}";
                                }

                                var rows = new List<Dictionary<string, string>>();
                                string resultInfo;
                                int resultCode = _database.GetTableAllData(tableName, out rows, out resultInfo);

                                if (resultCode != 0)
                                {
                                    var fail = $"获取表全部数据失败：{resultInfo}";
                                    Logger.Log($"[工具执行完成] get_machtool_part_data => {fail}");
                                    return fail;
                                }

                                var jsonResult = JsonConvert.SerializeObject(rows, Formatting.None);
                                Logger.Log($"[工具执行完成] get_machtool_part_data => 成功返回 {rows.Count} 条");
                                return jsonResult;
                            }
                            catch (Exception ex)
                            {
                                Logger.LogError($"[工具执行] get_machtool_part_data 失败: {ex.Message}");
                                return $"get_machtool_part_data 失败：{ex.Message}";
                            }
                        });
                    }
                default:
                    {
                        Logger.Log($"[工具执行] 未知工具 {functionName}");
                        return $"未知工具名称：{functionName}";
                    }
                    
            }
        }
        /// <summary>
        /// 解析工具调用文本，支持多种格式（XML标签、JSON对象、函数调用等），提取工具名称和参数
        /// </summary>
        /// <param name="actionText"></param>
        /// <param name="functionName"></param>
        /// <param name="args"></param>
        /// <returns></returns>
        private bool TryParseToolCall(string actionText, out string functionName, out Dictionary<string, string> args)
        {
            functionName = string.Empty;
            args = new Dictionary<string, string>();

            if (string.IsNullOrWhiteSpace(actionText))
            {
                return false;
            }

            var raw = actionText.Trim();

            // 去掉常见的 markdown 代码块包装
            raw = Regex.Replace(raw, "^```(?:json)?\\s*|\\s*```$", string.Empty, RegexOptions.IgnoreCase | RegexOptions.Singleline).Trim();

            // 格式0：XML函数标签，如 <function>query_machine_types</function>
            var functionTagMatch = Regex.Match(raw, "<function>\\s*(?<name>[a-zA-Z_][a-zA-Z0-9_]*)\\s*</function>", RegexOptions.IgnoreCase | RegexOptions.Singleline);
            if (functionTagMatch.Success)
            {
                functionName = functionTagMatch.Groups["name"].Value;

                // 支持 XML 参数：<arg name="query">xxx</arg>
                var xmlArgMatches = Regex.Matches(
                    raw,
                    "<arg\\s+name=\\\"(?<key>[^\\\"]+)\\\">(?<value>.*?)</arg>",
                    RegexOptions.IgnoreCase | RegexOptions.Singleline);
                foreach (Match m in xmlArgMatches)
                {
                    var key = m.Groups["key"].Value.Trim();
                    var value = m.Groups["value"].Value.Trim();
                    if (!string.IsNullOrWhiteSpace(key))
                    {
                        args[key] = value;
                    }
                }

                // 兼容 <arguments>JSON</arguments> 格式
                if (args.Count == 0)
                {
                    var jsonArgMatch = Regex.Match(raw, "<arguments>\\s*(?<json>\\{.*?\\})\\s*</arguments>", RegexOptions.IgnoreCase | RegexOptions.Singleline);
                    if (jsonArgMatch.Success)
                    {
                        var jsonText = jsonArgMatch.Groups["json"].Value;
                        try
                        {
                            var jsonObj = JObject.Parse(jsonText);
                            foreach (var prop in jsonObj.Properties())
                            {
                                args[prop.Name] = prop.Value?.ToString() ?? string.Empty;
                            }
                        }
                        catch { }
                    }
                }

                // 容错：处理未闭合的 arg 标签，例如 <arg name="query">xxx
                if (args.Count == 0)
                {
                    var openArgMatch = Regex.Match(
                        raw,
                        "<arg\\s+name=\\\"(?<key>[^\\\"]+)\\\">(?<value>.*)$",
                        RegexOptions.IgnoreCase | RegexOptions.Singleline);
                    if (openArgMatch.Success)
                    {
                        var key = openArgMatch.Groups["key"].Value.Trim();
                        var value = openArgMatch.Groups["value"].Value.Trim();
                        if (!string.IsNullOrWhiteSpace(key))
                        {
                            args[key] = value;
                        }
                    }
                }

                Logger.Log($"[工具解析路径] XML function 标签 => {functionName}");
                return true;
            }

            // 格式1：JSON对象，如 {"name":"query_machine_types","parameters":{}}
            if ((raw.StartsWith("{") && raw.EndsWith("}")) || (raw.StartsWith("[") && raw.EndsWith("]")))
            {
                try
                {
                    var obj = JObject.Parse(raw);
                    var jsonName = obj["name"]?.ToString() ?? obj["function"]?.ToString();
                    if (!string.IsNullOrWhiteSpace(jsonName))
                    {
                        functionName = jsonName;
                        var paramToken = obj["arguments"] ?? obj["parameters"];
                        if (paramToken is JObject paramObj)
                        {
                            foreach (var p in paramObj.Properties())
                            {
                                args[p.Name] = p.Value?.ToString() ?? string.Empty;
                            }
                        }
                        Logger.Log($"[工具解析路径] JSON对象 => {functionName}");
                        return true;
                    }
                }
                catch
                {
                    // JSON解析失败，继续尝试其他格式
                }
            }

            // 格式2：函数调用，如 search(query="xxx") 或 query_machine_types()
            var callMatch = Regex.Match(raw, "^(?<name>[a-zA-Z_][a-zA-Z0-9_]*)\\((?<args>.*)\\)$", RegexOptions.Singleline);
            if (!callMatch.Success)
            {
                // 格式2.5：中文前缀，如 调用工具：query_machine_types
                var cnPrefixMatch = Regex.Match(raw, "^调用工具[:：]\\s*(?<name>[a-zA-Z_][a-zA-Z0-9_]*)$", RegexOptions.Singleline);
                if (cnPrefixMatch.Success)
                {
                    functionName = cnPrefixMatch.Groups["name"].Value;
                    Logger.Log($"[工具解析路径] 中文前缀 => {functionName}");
                    return true;
                }

                // 格式3：仅函数名，如 query_machine_types
                var nameOnlyMatch = Regex.Match(raw, "^(?<name>[a-zA-Z_][a-zA-Z0-9_]*)$");
                if (nameOnlyMatch.Success)
                {
                    functionName = nameOnlyMatch.Groups["name"].Value;
                    Logger.Log($"[工具解析路径] 纯函数名 => {functionName}");
                    return true;
                }

                // 格式4：函数名 + 空格 + 文本，如 search 关键词...
                var nameAndTextMatch = Regex.Match(raw, "^(?<name>[a-zA-Z_][a-zA-Z0-9_]*)\\s+(?<text>.+)$", RegexOptions.Singleline);
                if (nameAndTextMatch.Success)
                {
                    functionName = nameAndTextMatch.Groups["name"].Value;
                    args["input"] = nameAndTextMatch.Groups["text"].Value.Trim().Trim('"', '\'');
                    Logger.Log($"[工具解析路径] 函数名+文本 => {functionName}");
                    return true;
                }

                return false;
            }

            functionName = callMatch.Groups["name"].Value;
            var argsText = callMatch.Groups["args"].Value.Trim();

            if (string.IsNullOrWhiteSpace(argsText))
            {
                return true;
            }

            var kvMatches = Regex.Matches(argsText, "(?<key>[a-zA-Z_][a-zA-Z0-9_]*)\\s*=\\s*(?<value>\"(?:\\\\.|[^\"])*\"|'(?:\\\\.|[^'])*'|[^,]+)");
            foreach (Match match in kvMatches)
            {
                var key = match.Groups["key"].Value;
                var value = match.Groups["value"].Value.Trim().Trim('"', '\'');
                args[key] = value;
            }

            if (args.Count == 0)
            {
                args["input"] = argsText.Trim('"', '\'');
            }

            Logger.Log($"[工具解析路径] 函数调用 => {functionName}");

            return true;
        }
        /// <summary>
        /// 解析 action 标签内容，优先标准 XML 格式，如果不符合则尝试容错提取工具调用文本
        /// </summary>
        /// <param name="content"></param>
        /// <param name="actionText"></param>
        /// <returns></returns>
        private bool TryExtractActionText(string content, out string actionText)
        {
            actionText = string.Empty;

            // 优先标准 XML：<action>...</action>
            if (TryExtractXmlTag(content, "action", out var strictAction))
            {
                if (TryExtractXmlTag(content, "arguments", out var strictArguments) && !string.IsNullOrWhiteSpace(strictArguments))
                {
                    // 保留原有 XML 格式，以便 TryParseToolCall 解析参数
                    actionText = $"<function>{strictAction}</function><arguments>{strictArguments}</arguments>";
                }
                else
                {
                    actionText = strictAction;
                }
                return true;
            }

            if (string.IsNullOrWhiteSpace(content))
            {
                return false;
            }

            // 容错：只有 <action> 起始标签，没有闭合标签
            var openTagMatch = Regex.Match(content, "<action>(?<body>.*)$", RegexOptions.Singleline | RegexOptions.IgnoreCase);
            if (!openTagMatch.Success)
            {
                return false;
            }

            actionText = openTagMatch.Groups["body"].Value.Trim();
            Logger.Log("[Action提取] 使用了未闭合 action 容错提取");
            return !string.IsNullOrWhiteSpace(actionText);
        }
        /// <summary>
        /// 解析 XML 标签内容，提取标签内文本，支持单行和多行内容，标签名不区分大小写
        /// </summary>
        /// <param name="content"></param>
        /// <param name="tagName"></param>
        /// <param name="inner"></param>
        /// <returns></returns>
        private bool TryExtractXmlTag(string content, string tagName, out string inner)
        {
            inner = string.Empty;
            if (string.IsNullOrWhiteSpace(content) || string.IsNullOrWhiteSpace(tagName))
            {
                return false;
            }

            var pattern = $"<{tagName}>(.*?)</{tagName}>";
            var match = Regex.Match(content, pattern, RegexOptions.Singleline | RegexOptions.IgnoreCase);
            if (!match.Success)
            {
                return false;
            }

            inner = match.Groups[1].Value.Trim();
            return true;
        }
        private void AddToChatHistory(string role, string content)
        {
            if (string.IsNullOrWhiteSpace(content))
            {
                return;
            }

            _chatHistory.Add(new ChatMessage
            {
                Role = role,
                Content = content
            });

            // 控制上下文窗口大小，避免提示词无限增长。
            while (_chatHistory.Count > MaxChatHistoryMessages)
            {
                _chatHistory.RemoveAt(0);
            }
        }
        bool ToolWithConfirmation(string toolName)
        {
            Logger.Log($"[工具确认] toolName={toolName}");
            var confirm = MessageBox.Show(
                $"AI 请求调用工具：\n{toolName}\n\n是否确认执行？",
                "工具调用确认",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes)
            {
                Logger.Log("[工具确认] 用户拒绝执行");
                return false;
            }
            return true;
        }
        public MTFDProjectData ProjectData => _projectData;
    }
}
