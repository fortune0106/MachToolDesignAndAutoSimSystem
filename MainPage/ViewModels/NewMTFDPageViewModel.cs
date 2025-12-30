using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections.ObjectModel;
using System.Windows.Input;
using MainPage.Models;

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
        private const int STEP_KNOWLEDGE_DRIVEN = 2;
        private const string TEMP_FOLDER_NAME = "temp";
        private const string AI_INFERENCE_FILE = "aiinf.ini";
        private const string AI_INFERENCE_MODIFIED_FILE = "aiinf_modify.ini";

        private readonly MTFDProjectData _projectData;
        private int _currentStep = 1;
        private string _statusMessage;
        private bool _isInferring;
        private string _inferenceResult;
        private RequirementParameter _selectedParameter;

        public NewMTFDPageViewModel()
        {
            _projectData = new MTFDProjectData();
            
            // 初始化需求参数（只显示参数名，值为空）
            RequirementParameters = new ObservableCollection<RequirementParameter>
            {
                new RequirementParameter { ParameterName = "加工对象", ParameterValue = "" },
                new RequirementParameter { ParameterName = "法向模数", ParameterValue = "" },
                new RequirementParameter { ParameterName = "精度等级", ParameterValue = "" },
                new RequirementParameter { ParameterName = "材料", ParameterValue = "" },
                new RequirementParameter { ParameterName = "", ParameterValue = "" },
                new RequirementParameter { ParameterName = "", ParameterValue = "" },
                new RequirementParameter { ParameterName = "", ParameterValue = "" },
                new RequirementParameter { ParameterName = "", ParameterValue = "" },
                new RequirementParameter { ParameterName = "", ParameterValue = "" },
                new RequirementParameter { ParameterName = "", ParameterValue = "" },
                new RequirementParameter { ParameterName = "", ParameterValue = "" },
                new RequirementParameter { ParameterName = "", ParameterValue = "" },
                new RequirementParameter { ParameterName = "", ParameterValue = "" },
                new RequirementParameter { ParameterName = "", ParameterValue = "" },
                new RequirementParameter { ParameterName = "", ParameterValue = "" },
                new RequirementParameter { ParameterName = "", ParameterValue = "" },
                new RequirementParameter { ParameterName = "", ParameterValue = "" },
                new RequirementParameter { ParameterName = "", ParameterValue = "" }
            };
            
            PreviousCommand = new RelayCommand(_ => GoPrevious(), _ => CanGoPrevious);
            NextCommand = new RelayCommand(async _ => await GoNextAsync(), _ => CanGoNext);
            AddParameterCommand = new RelayCommand(_ => AddParameter());
            DeleteParameterCommand = new RelayCommand(_ => DeleteParameter(), _ => CanDeleteParameter);
            UpdateStatusMessage();
        }

        // 需求参数集合
        public ObservableCollection<RequirementParameter> RequirementParameters { get; set; }

        // 选中的参数
        public RequirementParameter SelectedParameter
        {
            get => _selectedParameter;
            set
            {
                if (SetProperty(ref _selectedParameter, value))
                {
                    OnPropertyChanged(nameof(CanDeleteParameter));
                }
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
        public ICommand AddParameterCommand { get; }
        public ICommand DeleteParameterCommand { get; }

        // 是否可以后退
        public bool CanGoPrevious => CurrentStep > 1;

        // 是否可以前进
        public bool CanGoNext => ValidateCurrentStep();
        
        // 是否可以删除参数
        public bool CanDeleteParameter => SelectedParameter != null;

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
                    
                    // 确保目录存在
                    if (!Directory.Exists(folderPath))
                    {
                        Directory.CreateDirectory(folderPath);
                    }
                    
                    var filePath = Path.Combine(folderPath, AI_INFERENCE_MODIFIED_FILE);
                    
                    // 保存修改后的内容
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
        private void AddParameter()
        {
            var newParam = new RequirementParameter 
            { 
                ParameterName = "", 
                ParameterValue = "" 
            };
            RequirementParameters.Add(newParam);
            // 选中新添加的行
            SelectedParameter = newParam;
        }
        
        // 删除选中的参数行
        private void DeleteParameter()
        {
            if (SelectedParameter != null && RequirementParameters.Contains(SelectedParameter))
            {
                RequirementParameters.Remove(SelectedParameter);
            }
        }

        // 验证当前步骤
        private bool ValidateCurrentStep()
        {
            switch (CurrentStep)
            {
                case 1:
                    // 检查是否至少有一个参数有值
                    return RequirementParameters.Any(p => 
                        !string.IsNullOrWhiteSpace(p.ParameterName) || 
                        !string.IsNullOrWhiteSpace(p.ParameterValue));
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
                    // 步骤2：启动推理状态，读取AI推理结果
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

        // 获取temp文件夹路径
        private static string GetTempFolderPath()
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            
            // 从 bin\x64\Debug\ 或 bin\Debug\ 向上查找项目根目录
            // 通过查找包含 .csproj 文件的目录来确定项目根目录
            var current = new DirectoryInfo(baseDir);
            while (current != null)
            {
                // 检查是否存在 .csproj 文件
                if (current.GetFiles("*.csproj").Length > 0)
                {
                    return Path.Combine(current.FullName, TEMP_FOLDER_NAME);
                }
                current = current.Parent;
            }
            
            // 如果找不到项目根目录，回退到 baseDir
            return Path.Combine(baseDir, TEMP_FOLDER_NAME);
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

        public MTFDProjectData ProjectData => _projectData;
    }
}
