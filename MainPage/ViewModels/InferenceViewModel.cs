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
    /// 齿轮机床参数推理窗口 ViewModel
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

            // 精度等级
            DimensionToleranceGrades = new ObservableCollection<string>();
            ShapePositionToleranceGrades = new ObservableCollection<string>();
            SurfaceRoughnessGrades = new ObservableCollection<string>();
            ProcessAccuracyGrades = new ObservableCollection<string>();
            GearSpecialGrades = new ObservableCollection<string>();

            // 其他集合初始化
            InitializeCollections();
            // 初始化命令
            StartInferenceCommand = new RelayCommand(async _ => await StartInferenceAsync(), _ => IsInferenceEnabled);
            SaveReportCommand = new RelayCommand(_ => SaveReport(), _ => !string.IsNullOrWhiteSpace(InferenceResult));
            ResetInputCommand = new RelayCommand(_ => ResetInput());
            ExitCommand = new RelayCommand(_ => OnCloseRequested());
        }

        #endregion

        #region 辅助方法

        /// 将值限制在指定范围内（替代 Math.Clamp）
        private static int Clamp(int value, int min, int max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        // 将值限制在指定范围内（替代 Math.Clamp）
        private static double Clamp(double value, double min, double max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        #endregion
        #region 集合属性
        public ObservableCollection<string> PartTypes { get; }
        public ObservableCollection<string> PartMaterials { get; }
        public ObservableCollection<string> ProcessMethods { get; }
        // 精度等级集合
        public ObservableCollection<string> PrecisionGrades { get; }
        public ObservableCollection<string> DimensionToleranceGrades { get; }
        public ObservableCollection<string> ShapePositionToleranceGrades { get; }
        public ObservableCollection<string> SurfaceRoughnessGrades { get; }
        public ObservableCollection<string> ProcessAccuracyGrades { get; }
        public ObservableCollection<string> GearSpecialGrades { get; }

        #endregion

        #region 绑定属性
        /// 选中的零件类型
        public string SelectedPartType
        {
            get => _selectedPartType;
            set => SetProperty(ref _selectedPartType, value);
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

        /// 模数 0-100
        public int Modulus
        {
            get => _modulus;
            set => SetProperty(ref _modulus, Clamp(value, 0, 100));
        }

        /// 齿数 0-100
        public int TeethCount
        {
            get => _teethCount;
            set => SetProperty(ref _teethCount, Clamp(value, 0, 100));
        }

        /// 压力角 (度) 0-90
        public double PressureAngle
        {
            get => _pressureAngle;
            set => SetProperty(ref _pressureAngle, Clamp(value, 0, 90));
        }

        /// 切削深度 0.001-10.0 mm
        public double CuttingDepth
        {
            get => _cuttingDepth;
            set => SetProperty(ref _cuttingDepth, Clamp(value, 0.01, 10.0));
        }

        /// 进给量 0.001-1.0 mm/r
        public double FeedRate
        {
            get => _feedRate;
            set => SetProperty(ref _feedRate, Clamp(value, 0.01, 1.0));
        }

        /// 选中的精度等级
        public string SelectedPrecisionGrade
        {
            get => _selectedPrecisionGrade;
            set => SetProperty(ref _selectedPrecisionGrade, value);
        }

        /// 推理结果文本
        public string InferenceResult
        {
            get => _inferenceResult;
            set => SetProperty(ref _inferenceResult, value);
        }

        /// 是否使用 DeepSeek API
        public bool UseDeepSeekApi
        {
            get => _useDeepSeekApi;
            set => SetProperty(ref _useDeepSeekApi, value);
        }

        /// 推理按钮是否可用
        public bool IsInferenceEnabled
        {
            get => _isInferenceEnabled;
            set => SetProperty(ref _isInferenceEnabled, value);
        }

        #endregion

        #region 命令

        public ICommand StartInferenceCommand { get; }
        public ICommand SaveReportCommand { get; }
        public ICommand ResetInputCommand { get; }
        public ICommand ExitCommand { get; }

        #endregion

        #region 事件

        /// 请求关闭窗口事件
        public event EventHandler CloseRequested;

        protected virtual void OnCloseRequested()
        {
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }

        #endregion

        #region 私有方法

        /// 初始化集合数据
        private void InitializeCollections()
        {
            // 初始化零件类型集合
            _configService.GetSectionValues("PARTTYPE", PartTypes);
            SelectedPartType = PartTypes.FirstOrDefault() ?? string.Empty;
           
            _configService.GetSectionValues("PARTMATERIAL", PartMaterials);
            SelectedPartMaterial = PartMaterials.FirstOrDefault() ?? string.Empty;

            _configService.GetSectionValues("PROCESSING_METHOD", ProcessMethods);
            SelectedProcessMethod = ProcessMethods.FirstOrDefault() ?? string.Empty;

            _configService.GetSectionValues("PRECISION_GRADE", PrecisionGrades);
            SelectedPrecisionGrade = PrecisionGrades.FirstOrDefault() ?? string.Empty;

            // 初始化其他精度等级集合

        }
        /// 开始推理
        private async Task StartInferenceAsync()
        {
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
            if (UseDeepSeekApi)
            {
                // 显示处理中提示
                InferenceResult = result.ToString() + "\n正在进行推理，请稍候...";
                IsInferenceEnabled = false;
                try
                {
                    // 调用 DeepSeek API
                    //var prompt = result.ToString() + $"生成对应的机床参数报告，需要推荐的参数包括{ }";

                    var prompt = result.ToString() + $"生成对应的机床参数报告，需要推荐的参数包括各种你能想到的";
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
                }
            }

            InferenceResult = result.ToString();
        }

        /// 保存推理报告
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

        /// 重置所有输入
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
            InferenceResult = string.Empty;
        }

        #endregion
    }
}
