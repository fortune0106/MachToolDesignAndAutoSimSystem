using MainPage.Models;
using MainPage.Services;
using Newtonsoft.Json.Linq;
using SqlHelper.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using static MainPage.Models.Utils;
using static MainPage.Services.Logger;

namespace MainPage.ViewModels
{
    // 需求参数模型
    public class RequirementParameter
    {
        public string ParameterName { get; set; }
        public string ParameterValue { get; set; }
    }

    public class NewMTFDPageViewModel : ViewModelBase
    {
        // 常量定义
        private const int AI_INFERENCE_DELAY_MS = 3000;
        private const int TOTAL_STEPS = 8;
        private const int STEP_USER_INPUT = 1;
        private const int STEP_USER_INPUT = 1;
        private const int STEP_KNOWLEDGE_DRIVEN = 2;
        private const string TEMP_FOLDER_NAME = "data";
        private const string AI_INFERENCE_FILE = "aiinf.ini";
        private const string AI_INFERENCE_MODIFIED_FILE = "aiinf_modify.ini";

        private readonly MTFDProjectData _projectData;
        private int _currentStep = 1;
        private string _statusMessage;
        private bool _isInferring;
        private string _inferenceResult;
        private RequirementParameter _selectedParameter;
        private string _userParam;

        // 推理服务
        private readonly AppConfigService _configService;// 配置文件
        private readonly DeepSeekApiService _deepSeekApi;// ai接口
        private readonly IDatabase _database;


        // 推理参数
        private string _selectedPartType = string.Empty; // 选中的零件类型
        private string _selectedPartMaterial = string.Empty; // 选中的零件材质
        private string _selectedProcessMethod = string.Empty;// 选中的加工方式
        private string _selectedDimensionToleranceGrades = string.Empty; // 选中的尺寸公差等级
        private string _selectedShapePositionToleranceGrades = string.Empty; // 选中的形位公差等级

        // 模数1-50
        private int _modulus_max = 50;
        private int _modulus_min = 1;

        // 齿数
        private int _teethCount_max = 17;
        private int _teethCount_min = 10;

        // 压力角
        private double _pressureAngle_max = 20;
        private double _pressureAngle_min = 15;

        // 切削深度
        private double _cuttingDepth_max = 3;
        private double _cuttingDepth_min = 1.5;

        // 进给量
        private double _feedRate_max = 0.20;
        private double _feedRate_min = 0.10;

        public NewMTFDPageViewModel()
        {
            _projectData = new MTFDProjectData();


            // 初始化需求参数（只显示参数名，值为空）
            _configService = new AppConfigService();
            _deepSeekApi = new DeepSeekApiService(_configService.ApiKey);
            _database = new MySqlDatabase();

            // 初始化集合
            PartTypes = new ObservableCollection<string>(); // 零件类型
            PartMaterials = new ObservableCollection<string>(); // 零件材质
            ProcessMethods = new ObservableCollection<string>(); // 加工方式
            //PrecisionGrades = new ObservableCollection<string>(); // 精度等级

            // 精度等级
            DimensionToleranceGrades = new ObservableCollection<string>(); // 尺寸公差等级
            ShapePositionToleranceGrades = new ObservableCollection<string>(); // 形位公差等级

            // 初始化需求参数集合
            //RequirementParameters = new ObservableCollection<RequirementParameter>();

            // 其他集合初始化
            InitializeCollections();
            // 初始化命令
            //StartInferenceCommand = new RelayCommand(async _ => await StartInferenceAsync(), _ => IsInferenceEnabled);
            PreviousCommand = new RelayCommand(_ => GoPrevious(), _ => CanGoPrevious);
            NextCommand = new RelayCommand(async _ => await GoNextAsync(), _ => CanGoNext);
            //AddParameterCommand = new RelayCommand(_ => AddParameter());
            //DeleteParameterCommand = new RelayCommand(_ => DeleteParameter(), _ => CanDeleteParameter);
            //AddParameterCommand = new RelayCommand(_ => AddParameter());
            //DeleteParameterCommand = new RelayCommand(_ => DeleteParameter(), _ => CanDeleteParameter);
            UpdateStatusMessage();
        }
        #region
        public ObservableCollection<string> PartTypes { get; }
        public ObservableCollection<string> PartMaterials { get; }
        public ObservableCollection<string> ProcessMethods { get; }

        // 精度等级集合
        public ObservableCollection<string> DimensionToleranceGrades { get; }// 尺寸公差等级
        public ObservableCollection<string> ShapePositionToleranceGrades { get; }// 形位公差等级

        /// 选中的零件类型
        public string SelectedPartType
        {
            get => _selectedPartType;
            set => SetProperty(ref _selectedPartType, value);
        }
        public string UserParam
        {
            get => _userParam;
            set => SetProperty(ref _userParam, value);
        }
        /// 选中的零件材质
        public string SelectedPartMaterial
        {
            get => _selectedPartMaterial;
            set => SetProperty(ref _selectedPartMaterial, value);
        }

        /// 选中的加工方式
        public string SelectedProcessMethod
        {
            get => _selectedProcessMethod;
            set => SetProperty(ref _selectedProcessMethod, value);
        }

        public int ModulusMax
        {
            get => _modulus_max;
            set => SetProperty(ref _modulus_max, Clamp(value, 1, 50));
        }
        public int ModulusMin
        {
            get => _modulus_min;
            set => SetProperty(ref _modulus_min, Clamp(value, 1, 50));
        }
        public int TeethCountMax
        {
            get => _teethCount_max;
            set => SetProperty(ref _teethCount_max, Clamp(value, 10, 100));
        }

        public int TeethCountMin
        {
            get => _teethCount_min;
            set => SetProperty(ref _teethCount_min, Clamp(value, 10, 100));
        }

        public double PressureAngleMax
        {
            get => _pressureAngle_max;
            set => SetProperty(ref _pressureAngle_max, Clamp(value, 0, 90));
        }

        public double PressureAngleMin
        {
            get => _pressureAngle_min;
            set => SetProperty(ref _pressureAngle_min, Clamp(value, 0, 90));
        }
        public double CuttingDepthMax
        {
            get => _cuttingDepth_max;
            set => SetProperty(ref _cuttingDepth_max, Clamp(value, 0.01, 10.0));
        }

        public double CuttingDepthMin
        {
            get => _cuttingDepth_min;
            set => SetProperty(ref _cuttingDepth_min, Clamp(value, 0.01, 10.0));
        }
        public double FeedRateMax
        {
            get => _feedRate_max;
            set => SetProperty(ref _feedRate_max, Clamp(value, 0.01, 1.0));
        }

        public double FeedRateMin
        {
            get => _feedRate_min;
            set => SetProperty(ref _feedRate_min, Clamp(value, 0.01, 1.0));
        }
        /// 选中的精度等级
        /// 
        public string SelectedDimensionToleranceGrade
        {
            get => _selectedDimensionToleranceGrades;
            set => SetProperty(ref _selectedDimensionToleranceGrades, value);
        }
        public string SelectedShapePositionToleranceGrade
        {
            get => _selectedShapePositionToleranceGrades;
            set => SetProperty(ref _selectedShapePositionToleranceGrades, value);
        }
        #endregion
        private void InitializeCollections()
        {
            // 初始化零件类型集合
            _configService.GetSectionValues("PARTTYPE", PartTypes);
            SelectedPartType = PartTypes.FirstOrDefault() ?? string.Empty;

            _configService.GetSectionValues("PARTMATERIAL", PartMaterials);
            SelectedPartMaterial = PartMaterials.FirstOrDefault() ?? string.Empty;

            _configService.GetSectionValues("PROCESSING_METHOD", ProcessMethods);
            SelectedProcessMethod = ProcessMethods.FirstOrDefault() ?? string.Empty;

            // 初始化其他精度等级集合
            _configService.GetSubSectionValues("PRECISION_GRADE", "尺寸公差精度等级", DimensionToleranceGrades);
            SelectedDimensionToleranceGrade = DimensionToleranceGrades.FirstOrDefault() ?? string.Empty;

            _configService.GetSubSectionValues("PRECISION_GRADE", "形状和位置公差精度等级", ShapePositionToleranceGrades);
            SelectedShapePositionToleranceGrade = ShapePositionToleranceGrades.FirstOrDefault() ?? string.Empty;

        }
        // 需求参数集合
        //public ObservableCollection<RequirementParameter> RequirementParameters { get; set; }

        // 选中的参数
        public RequirementParameter SelectedParameter
        {
            get => _selectedParameter;
            set
            {
                SetProperty(ref _selectedParameter, value);
                //if (SetProperty(ref _selectedParameter, value))
                //{
                //    OnPropertyChanged(nameof(CanDeleteParameter));
                //}
                SetProperty(ref _selectedParameter, value);
                //if (SetProperty(ref _selectedParameter, value))
                //{
                //    OnPropertyChanged(nameof(CanDeleteParameter));
                //}
            }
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

        // 当前步骤 (1-8)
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
                    OnPropertyChanged(nameof(IsStep3));
                    OnPropertyChanged(nameof(IsStep4));
                    OnPropertyChanged(nameof(IsStep5));
                    OnPropertyChanged(nameof(IsStep6));
                    OnPropertyChanged(nameof(IsStep7));
                    OnPropertyChanged(nameof(IsStep8));
                    OnPropertyChanged(nameof(CanGoPrevious));
                    OnPropertyChanged(nameof(CanGoNext));
                    UpdateStatusMessage();
                }
            }
        }

        // 步骤可见性绑定
        public bool IsStep1 => CurrentStep == 1;
        public bool IsStep2 => CurrentStep == 2;
        public bool IsStep3 => CurrentStep == 3;
        public bool IsStep4 => CurrentStep == 4;
        public bool IsStep5 => CurrentStep == 5;
        public bool IsStep6 => CurrentStep == 6;
        public bool IsStep7 => CurrentStep == 7;
        public bool IsStep8 => CurrentStep == 8;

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

        // 状态消息
        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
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

        // 是否可以后退
        public bool CanGoPrevious => CurrentStep > 1;

        // 是否可以前进
        public bool CanGoNext => ValidateCurrentStep();
        private void GoPrevious()
        {
            if (CanGoPrevious)
            {
                CurrentStep--;
            }
        }

        private async Task GoNextAsync()
        {
            if (!CanGoNext) return;
            // 在离开步骤2时，保存修改后的AI推理结果
            if (CurrentStep == STEP_KNOWLEDGE_DRIVEN)
            {
                await SaveInferenceResultAsync();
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
        
        // 新增参数行
        //private void AddParameter()
        //{
        //    var newParam = new RequirementParameter 
        //    { 
        //        ParameterName = "", 
        //        ParameterValue = "" 
        //    };
        //    RequirementParameters.Add(newParam);
        //    // 选中新添加的行
        //    SelectedParameter = newParam;
        //}
        //private void AddParameter()
        //{
        //    var newParam = new RequirementParameter 
        //    { 
        //        ParameterName = "", 
        //        ParameterValue = "" 
        //    };
        //    RequirementParameters.Add(newParam);
        //    // 选中新添加的行
        //    SelectedParameter = newParam;
        //}
        
        //// 删除选中的参数行
        //private void DeleteParameter()
        //{
        //    if (SelectedParameter != null && RequirementParameters.Contains(SelectedParameter))
        //    {
        //        RequirementParameters.Remove(SelectedParameter);
        //    }
        //}
        //// 删除选中的参数行
        //private void DeleteParameter()
        //{
        //    if (SelectedParameter != null && RequirementParameters.Contains(SelectedParameter))
        //    {
        //        RequirementParameters.Remove(SelectedParameter);
        //    }
        //}

        // 验证当前步骤
        private bool ValidateCurrentStep()
        {
            switch (CurrentStep)
            {
                case 1:
                    return true;
                    //// 检查是否至少有一个参数有值
                    //return RequirementParameters.Any(p => 
                    //    !string.IsNullOrWhiteSpace(p.ParameterName) || 
                    //    !string.IsNullOrWhiteSpace(p.ParameterValue));
                    return true;
                    //// 检查是否至少有一个参数有值
                    //return RequirementParameters.Any(p => 
                    //    !string.IsNullOrWhiteSpace(p.ParameterName) || 
                    //    !string.IsNullOrWhiteSpace(p.ParameterValue));
                case 2:
                case 3:
                case 4:
                case 5:
                case 6:
                case 7:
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
                case 1:
                    // 步骤1：无需初始化
                    break;
                    
                case STEP_KNOWLEDGE_DRIVEN:
                    // update user param for inference
                    UserParam = $"用户参数：" +
                   $"\r 零件类型:{_selectedPartType} \r 零件材质：{_selectedPartMaterial} \r 加工方式：{_selectedProcessMethod} \r " +
                   $"\r 模数：{_modulus_min}~{_modulus_max} \r 齿数：{_teethCount_min}~{_teethCount_max} " +
                   $" \r 压力角{_pressureAngle_min}~{_pressureAngle_max} \r 切削深度：{_cuttingDepth_min}~{_cuttingDepth_max}" +
                   $"\r 进给量 {_feedRate_max}~{_feedRate_min}" +
                   $"\r 尺寸公差等级：{_selectedDimensionToleranceGrades} " +
                   $"\r形位公差等级:{_selectedShapePositionToleranceGrades}";

                    // update user param for inference
                    UserParam = $"用户参数：" +
                   $"\r 零件类型:{_selectedPartType} \r 零件材质：{_selectedPartMaterial} \r 加工方式：{_selectedProcessMethod} \r " +
                   $"\r 模数：{_modulus_min}~{_modulus_max} \r 齿数：{_teethCount_min}~{_teethCount_max} " +
                   $" \r 压力角{_pressureAngle_min}~{_pressureAngle_max} \r 切削深度：{_cuttingDepth_min}~{_cuttingDepth_max}" +
                   $"\r 进给量 {_feedRate_max}~{_feedRate_min}" +
                   $"\r 尺寸公差等级：{_selectedDimensionToleranceGrades} " +
                   $"\r形位公差等级:{_selectedShapePositionToleranceGrades}";

                    await LoadInferenceResultAsync();
                    break;
                    
                case 3:
                    // 步骤3：调用结构建模模块（预留接口）
                    await Task.Delay(100);
                    break;
                    
                default:
                    await Task.Delay(10);
                    break;
            }
        }

        // 加载AI推理结果
        private async Task LoadInferenceResultAsync()
        {
            IsInferring = true;
            await Task.Delay(AI_INFERENCE_DELAY_MS);
            try
            {
                var folderPath = GetTempFolderPath();
                var filePath = Path.Combine(folderPath, AI_INFERENCE_FILE);
                await StartInferenceAsync();
                await StartInferenceAsync();
                if (File.Exists(filePath))
                {
                    // .NET Framework 4.8 不支持 ReadAllTextAsync，使用 Task.Run 包装
                    InferenceResult = await Task.Run(() => File.ReadAllText(filePath, Encoding.UTF8));
                }
                else
                {
                    InferenceResult = $"未找到AI推理结果文件：{filePath}";
                }
            }
            catch (Exception ex)
            {
                InferenceResult = $"读取文件失败：{ex.Message}";
            }
            finally
            {
                IsInferring = false;
            }
        }        
        }        
        // 更新状态消息
        private void UpdateStatusMessage()
        {
            StatusMessage = CurrentStep switch
            {
                1 => "请输入机床需求描述，包括加工类型、精度要求等",
                2 => "AI将根据您的需求生成设计参数，点击下一步自动进行机床构型设计",
                3 => "系统将生成机床3D结构模型",
                4 => "配置精度分配参数",
                5 => "设置静态、动态、热力学仿真参数",
                6 => "配置刚度分析参数",
                7 => "设置多体动力学仿真参数",
                8 => "项目创建完成，可以开始使用",
                _ => ""
            };
        }
        private async Task StartInferenceAsync()
        {
            var filePath = Path.Combine(GetTempFolderPath(), AI_INFERENCE_FILE);
            var chooseResultPath = Path.Combine(GetTempFolderPath(), "chooseresult.json");

            try
            {

                var prompt = UserParam + $"生成对应的机床参数报告";
                // 先遍历总表数据库告诉ai有哪些类型的机床可以选择。
                string tableName = "StandardAssembliesTable";
                IEnumerable<string> fieldNames = new List<string> { "Type", "Spec"}; 
                bool distinct = true; // 是否去重
                List<Dictionary<string, string>> rows;
                string resultInfo;
                int resultCode = _database.GetFieldValues(tableName, fieldNames, distinct, out rows, out resultInfo);
                string machToolInfo = string.Join(",",rows.Select(row => $"{{Type:{row["Type"]},Spec:{row["Spec"]}}}"));
                var aiResponse = await _deepSeekApi.ChatCompletionAsync(
                    $"你是一个专业的机床设计师，现在根据以下参数：{prompt}找到合适的机床模型",
                    $"然后在这个机床库中选择机床,以下是数据库中的机床模型列表{machToolInfo}。若找到合适机床" +
                    $"则在报告中输出：{{\"AssemblyType\": \"\", \"Specification\": \"\"}}。输出的值必须和数据库中的数据对应不然无法用于后续搜索",
                    temperature: 0.5
                );
                var mechToolOut = await _deepSeekApi.ChatCompletionAsync
                    (
                        $"分析以下AI分析报告：{aiResponse}",
                        $"如果未找到合适机床请返回\"未找到合适机床\"，如果返回了推荐的机床型号则按照以下格式返回：" +
                        "{\"AssemblyType\": \"Type\", \"Specification\": \"Spec\"},不要有多余的文字",
                        temperature: 0.7
                    );
                if (mechToolOut == "未找到合适机床" || mechToolOut == "\"未找到合适机床\"")
                {
                    MessageBox.Show("未找到合适机床模型");
                }
                else
                {
                    File.WriteAllText(chooseResultPath, mechToolOut ?? string.Empty, Encoding.UTF8);
                }
                    Logger.Log(mechToolOut);
                if (!string.IsNullOrEmpty(aiResponse))
                {
                    InferenceResult += $"\n\n=== AI生成的专业建议 ===\n{aiResponse}";
                    InferenceResult += "\n注意：以上包含AI生成内容，仅供参考";
                }
            }
            catch (Exception ex)
            {
                InferenceResult += $"\n\nAI调用失败: {ex.Message}";
                InferenceResult += "请检查网络连接和API配置";
            }
            File.WriteAllText(filePath, InferenceResult ?? string.Empty, Encoding.UTF8);
        }
        public MTFDProjectData ProjectData => _projectData;
    }
}
