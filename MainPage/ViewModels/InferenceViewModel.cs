using MainPage.Models;
using MainPage.Services;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace MainPage.ViewModels
{
    /// <summary>
    /// 齿轮机床参数推理窗口 ViewModel
    /// 对应原始 Python 文件: ui/knowledge_base/ui/inference_window.py
    /// </summary>
    public class InferenceViewModel : ViewModelBase
    {
        #region 私有字段

        private readonly AppConfigService _configService;
        private readonly DeepSeekApiService _deepSeekApi;

        private string _selectedPartType = string.Empty;
        private string _selectedPartMaterial = string.Empty;
        private string _selectedProcessMethod = string.Empty;
        private int _modulus;
        private int _teethCount;
        private double _pressureAngle;
        private double _cuttingDepth = 1.50;
        private double _feedRate = 0.20;
        private string _selectedPrecisionGrade = string.Empty;
        private string _inferenceResult = string.Empty;
        private bool _useDeepSeekApi = true;
        private bool _isInferenceEnabled = true;
        private string _inferButtonText = "开始推理（调用CLIPS）";

        #endregion

        #region 构造函数

        public InferenceViewModel()
        {
            _configService = new AppConfigService();
            _deepSeekApi = new DeepSeekApiService(_configService.ApiKey);

            // 初始化集合
            PartTypes = new ObservableCollection<string>();
            PartMaterials = new ObservableCollection<string>();
            ProcessMethods = new ObservableCollection<string>();
            PrecisionGrades = new ObservableCollection<string>();
            InterfaceOptions = new ObservableCollection<InterfaceOption>();

            // 初始化数据
            InitializeCollections();
            LoadInterfaceOptions();

            // 初始化命令
            StartInferenceCommand = new RelayCommand(async _ => await StartInferenceAsync(), _ => IsInferenceEnabled);
            SaveReportCommand = new RelayCommand(_ => SaveReport(), _ => !string.IsNullOrWhiteSpace(InferenceResult));
            ResetInputCommand = new RelayCommand(_ => ResetInput());
            ExitCommand = new RelayCommand(_ => OnCloseRequested());
        }

        #endregion

        #region 辅助方法

        /// <summary>
        /// 将值限制在指定范围内（替代 Math.Clamp）
        /// </summary>
        private static int Clamp(int value, int min, int max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        /// <summary>
        /// 将值限制在指定范围内（替代 Math.Clamp）
        /// </summary>
        private static double Clamp(double value, double min, double max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        #endregion

        #region 集合属性

        /// <summary>
        /// 零件类型列表
        /// </summary>
        public ObservableCollection<string> PartTypes { get; }

        /// <summary>
        /// 零件材质列表
        /// </summary>
        public ObservableCollection<string> PartMaterials { get; }

        /// <summary>
        /// 加工方式列表
        /// </summary>
        public ObservableCollection<string> ProcessMethods { get; }

        /// <summary>
        /// 精度等级列表
        /// </summary>
        public ObservableCollection<string> PrecisionGrades { get; }

        /// <summary>
        /// 接口选项列表（带选中状态）
        /// </summary>
        public ObservableCollection<InterfaceOption> InterfaceOptions { get; }

        #endregion

        #region 绑定属性

        /// <summary>
        /// 选中的零件类型
        /// </summary>
        public string SelectedPartType
        {
            get => _selectedPartType;
            set => SetProperty(ref _selectedPartType, value);
        }

        /// <summary>
        /// 选中的零件材质
        /// </summary>
        public string SelectedPartMaterial
        {
            get => _selectedPartMaterial;
            set => SetProperty(ref _selectedPartMaterial, value);
        }

        /// <summary>
        /// 选中的加工方式
        /// </summary>
        public string SelectedProcessMethod
        {
            get => _selectedProcessMethod;
            set => SetProperty(ref _selectedProcessMethod, value);
        }

        /// <summary>
        /// 模数
        /// </summary>
        public int Modulus
        {
            get => _modulus;
            set => SetProperty(ref _modulus, Clamp(value, 0, 100));
        }

        /// <summary>
        /// 齿数
        /// </summary>
        public int TeethCount
        {
            get => _teethCount;
            set => SetProperty(ref _teethCount, Clamp(value, 0, 100));
        }

        /// <summary>
        /// 压力角
        /// </summary>
        public double PressureAngle
        {
            get => _pressureAngle;
            set => SetProperty(ref _pressureAngle, Clamp(value, 0, 90));
        }

        /// <summary>
        /// 切削深度 (mm)
        /// </summary>
        public double CuttingDepth
        {
            get => _cuttingDepth;
            set => SetProperty(ref _cuttingDepth, Clamp(value, 0.01, 10.0));
        }

        /// <summary>
        /// 进给量 (mm/r)
        /// </summary>
        public double FeedRate
        {
            get => _feedRate;
            set => SetProperty(ref _feedRate, Clamp(value, 0.01, 1.0));
        }

        /// <summary>
        /// 选中的精度等级
        /// </summary>
        public string SelectedPrecisionGrade
        {
            get => _selectedPrecisionGrade;
            set => SetProperty(ref _selectedPrecisionGrade, value);
        }

        /// <summary>
        /// 推理结果文本
        /// </summary>
        public string InferenceResult
        {
            get => _inferenceResult;
            set => SetProperty(ref _inferenceResult, value);
        }

        /// <summary>
        /// 是否使用 DeepSeek API
        /// </summary>
        public bool UseDeepSeekApi
        {
            get => _useDeepSeekApi;
            set => SetProperty(ref _useDeepSeekApi, value);
        }

        /// <summary>
        /// 推理按钮是否可用
        /// </summary>
        public bool IsInferenceEnabled
        {
            get => _isInferenceEnabled;
            set => SetProperty(ref _isInferenceEnabled, value);
        }

        /// <summary>
        /// 推理按钮文本
        /// </summary>
        public string InferButtonText
        {
            get => _inferButtonText;
            set => SetProperty(ref _inferButtonText, value);
        }

        #endregion

        #region 命令

        public ICommand StartInferenceCommand { get; }
        public ICommand SaveReportCommand { get; }
        public ICommand ResetInputCommand { get; }
        public ICommand ExitCommand { get; }

        #endregion

        #region 事件

        /// <summary>
        /// 请求关闭窗口事件
        /// </summary>
        public event EventHandler CloseRequested;

        protected virtual void OnCloseRequested()
        {
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }

        #endregion

        #region 私有方法

        /// <summary>
        /// 初始化集合数据
        /// </summary>
        private void InitializeCollections()
        {
            // 零件类型
            PartTypes.Add("齿轮");
            SelectedPartType = PartTypes.FirstOrDefault() ?? string.Empty;

            // 零件材质
            PartMaterials.Add("45#钢");
            SelectedPartMaterial = PartMaterials.FirstOrDefault() ?? string.Empty;

            // 加工方式
            ProcessMethods.Add("车削");
            ProcessMethods.Add("铣削");
            ProcessMethods.Add("钻削");
            SelectedProcessMethod = ProcessMethods.FirstOrDefault() ?? string.Empty;

            // 精度等级
            PrecisionGrades.Add("IT6");
            PrecisionGrades.Add("IT7");
            PrecisionGrades.Add("IT8");
            SelectedPrecisionGrade = PrecisionGrades.FirstOrDefault() ?? string.Empty;
        }

        /// <summary>
        /// 从配置文件加载接口选项
        /// </summary>
        private void LoadInterfaceOptions()
        {
            var interfaces = _configService.GetInterfaceOptions();
            InterfaceOptions.Clear();

            foreach (var interfaceName in interfaces)
            {
                InterfaceOptions.Add(new InterfaceOption { Name = interfaceName, IsSelected = false });
            }
        }

        /// <summary>
        /// 开始推理
        /// </summary>
        private async Task StartInferenceAsync()
        {
            // 获取选中的接口
            var selectedInterfaces = InterfaceOptions
                .Where(i => i.IsSelected)
                .Select(i => i.Name)
                .ToList();

            // 构建基础结果
            var result = new StringBuilder();
            result.AppendLine("=== 工艺参数推荐结果 ===\n");
            result.AppendLine($"零件类型: {SelectedPartType}");
            result.AppendLine($"零件材质: {SelectedPartMaterial}");
            result.AppendLine($"加工方式: {SelectedProcessMethod}");
            result.AppendLine($"模数: {Modulus}");
            result.AppendLine($"齿数: {TeethCount}");
            result.AppendLine($"压力角: {PressureAngle}");
            result.AppendLine($"切削深度: {CuttingDepth:F2} mm");
            result.AppendLine($"进给量: {FeedRate:F2} mm/r");
            result.AppendLine($"精度等级: {SelectedPrecisionGrade}");
            result.AppendLine($"齿轮特征: {(selectedInterfaces.Any() ? string.Join(", ", selectedInterfaces) : "无")}\n");

            if (UseDeepSeekApi)
            {
                // 显示处理中提示
                InferenceResult = result.ToString() + "\n正在进行推理，请稍候...";
                IsInferenceEnabled = false;
                InferButtonText = "AI处理中...";

                try
                {
                    // 获取机床配置参数
                    var mechToolConfig = _configService.GetMechToolConfig();
                    var configParams = string.Join(", ", mechToolConfig.Select(kv => $"{kv.Key}: {kv.Value}"));

                    // 调用 DeepSeek API
                    var prompt = result.ToString() + $"生成对应的机床参数报告，需要推荐的参数包括{configParams}";
                    var aiResponse = await _deepSeekApi.ChatCompletionAsync(
                        "你是一个专业的机床设计师",
                        prompt,
                        temperature: 0.5
                    );

                    if (!string.IsNullOrEmpty(aiResponse))
                    {
                        result.AppendLine($"\n\n=== AI生成的专业建议 ===\n{aiResponse}");
                        result.AppendLine("\n注意：以上包含AI生成内容，仅供参考");
                    }
                }
                catch (Exception ex)
                {
                    result.AppendLine($"\n\nAI调用失败: {ex.Message}");
                    result.AppendLine("请检查网络连接和API配置");
                }
                finally
                {
                    IsInferenceEnabled = true;
                    InferButtonText = "开始推理（调用CLIPS）";
                }
            }

            InferenceResult = result.ToString();
        }

        /// <summary>
        /// 保存推理报告
        /// </summary>
        private void SaveReport()
        {
            if (string.IsNullOrWhiteSpace(InferenceResult))
            {
                MessageBox.Show("当前没有推理结果可保存！", "警告", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                // 确定保存路径
                var savePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data", "reports");
                if (!Directory.Exists(savePath))
                {
                    Directory.CreateDirectory(savePath);
                }

                var filePath = Path.Combine(savePath, "process_param_report.txt");

                // 保存文件
                File.WriteAllText(filePath, InferenceResult, Encoding.UTF8);

                MessageBox.Show($"推理报告已保存到:\n{filePath}", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"保存文件时出错: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 重置所有输入
        /// </summary>
        private void ResetInput()
        {
            SelectedPartType = PartTypes.FirstOrDefault() ?? string.Empty;
            SelectedPartMaterial = PartMaterials.FirstOrDefault() ?? string.Empty;
            SelectedProcessMethod = ProcessMethods.FirstOrDefault() ?? string.Empty;
            Modulus = 0;
            TeethCount = 0;
            PressureAngle = 0;
            CuttingDepth = 1.50;
            FeedRate = 0.20;
            SelectedPrecisionGrade = PrecisionGrades.FirstOrDefault() ?? string.Empty;

            // 重置所有接口选项
            foreach (var option in InterfaceOptions)
            {
                option.IsSelected = false;
            }

            InferenceResult = string.Empty;
        }

        #endregion
    }
}
