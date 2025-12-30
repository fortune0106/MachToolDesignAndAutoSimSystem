using MainPage.Models;
using MainPage.Services;
using Microsoft.Win32;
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

        private readonly AppConfigService _configService;// 配置文件
        private readonly DeepSeekApiService _deepSeekApi;// ai接口

        private string _selectedPartType = string.Empty; // 选中的零件类型
        private string _selectedPartMaterial = string.Empty; // 选中的零件材质
        private string _selectedProcessMethod = string.Empty;// 选中的加工方式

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

        private string _selectedPrecisionGrade = string.Empty; // 精度等级
        private string _inferenceResult = string.Empty; // 推理结果文本
        private bool _useDeepSeekApi = true; // 是否使用 DeepSeek API
        private bool _isInferenceEnabled = true;// 推理按钮是否可用
        #endregion

        #region 构造函数

        public InferenceViewModel()
        {
            _configService = new AppConfigService();
            _deepSeekApi = new DeepSeekApiService(_configService.ApiKey);

            // 初始化集合
            PartTypes = new ObservableCollection<string>(); // 零件类型
            PartMaterials = new ObservableCollection<string>(); // 零件材质
            ProcessMethods = new ObservableCollection<string>(); // 加工方式
            PrecisionGrades = new ObservableCollection<string>(); // 精度等级

            // 精度等级
            DimensionToleranceGrades = new ObservableCollection<string>(); // 尺寸公差等级
            ShapePositionToleranceGrades = new ObservableCollection<string>(); // 形位公差等级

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
        public ObservableCollection<string> DimensionToleranceGrades { get; }// 尺寸公差等级
        public ObservableCollection<string> ShapePositionToleranceGrades { get; }// 形位公差等级
        public ObservableCollection<string> PrecisionGrades { get; }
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
            _configService.GetSubSectionValues("PRECISION_GRADE", "尺寸公差精度等级", DimensionToleranceGrades);
            SelectedPartType = DimensionToleranceGrades.FirstOrDefault() ?? string.Empty;

            _configService.GetSubSectionValues("PRECISION_GRADE", "形状和位置公差精度等级", ShapePositionToleranceGrades);
            SelectedPartType = ShapePositionToleranceGrades.FirstOrDefault() ?? string.Empty;
        }
        /// 开始推理 
        /// 异步编程方法 async await
        private async Task StartInferenceAsync()
        {
            var result = new StringBuilder();
            result.AppendLine("=== 零件要求输入 ===\n");
            result.AppendLine($"零件类型: {SelectedPartType}");
            result.AppendLine($"零件材质: {SelectedPartMaterial}");
            result.AppendLine($"加工方式: {SelectedProcessMethod}");

            result.AppendLine($"最大模数: {ModulusMax}");
            result.AppendLine($"最小模数: {ModulusMin}");

            result.AppendLine($"最大齿数: {TeethCountMax}");
            result.AppendLine($"最小齿数: {TeethCountMin}");

            result.AppendLine($"最大压力角: {PressureAngleMax}");
            result.AppendLine(string.Format("最小压力角: {0}", PressureAngleMin));

            result.AppendLine(string.Format("最大切削深度: {0:F2} mm", CuttingDepthMax));
            result.AppendLine(string.Format("最小切削深度: {0:F2} mm", CuttingDepthMin));

            result.AppendLine(string.Format("最大进给量: {0:F2} mm/r", FeedRateMax));
            result.AppendLine(string.Format("最小进给量: {0:F2} mm/r", FeedRateMin));

            result.AppendLine(string.Format("精度等级: {0}", SelectedPrecisionGrade));

            if (UseDeepSeekApi)
            {
                InferenceResult = result.ToString() + "\n正在进行推理，请稍候...";
                IsInferenceEnabled = false;

                try
                {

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
                    //Logger.Log("推理过程结束");  // 添加日志：结束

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
                // 创建保存文件对话框
                var saveFileDialog = new SaveFileDialog
                {
                    Title = "保存推理报告",
                    Filter = "文本文件 (*.txt)|*.txt|所有文件 (*.*)|*.*", // 文件类型过滤器
                    FileName = "process_param_report.txt", // 默认文件名
                    DefaultExt = ".txt", // 默认扩展名
                    InitialDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data", "reports") // 默认目录（如果存在）
                };

                // 显示对话框
                if (saveFileDialog.ShowDialog() == true) // 用户点击保存
                {
                    var filePath = saveFileDialog.FileName;

                    // 确保目录存在
                    var directory = Path.GetDirectoryName(filePath);
                    if (!Directory.Exists(directory))
                    {
                        Directory.CreateDirectory(directory);
                    }

                    // 保存文件
                    File.WriteAllText(filePath, InferenceResult, Encoding.UTF8);

                    MessageBox.Show($"推理报告已保存到:\n{filePath}", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                // 如果用户取消，不做任何操作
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
            ModulusMax = 1;
            ModulusMin = 50;

            TeethCountMax = 10;
            TeethCountMin = 100;

            PressureAngleMax = 0;
            PressureAngleMin = 90;

            CuttingDepthMax = 0.01;
            CuttingDepthMin = 10;

            FeedRateMax = 0.10;
            FeedRateMin = 1;

            SelectedPrecisionGrade = PrecisionGrades.FirstOrDefault() ?? string.Empty;
            InferenceResult = string.Empty;
        }

        #endregion
    }
}
