using MainPage.Models;
using MainPage.Services;
using MainPage.Views.NewProject;
using MathNet.Numerics;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.Optimization;
using MonteCarloSimulation;
using SqlHelper.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Net.NetworkInformation;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace MainPage.ViewModels
{
    public class AccuracyProjectViewModel : INotifyPropertyChanged
    {
        private AxisDataViewModel _aAxis = new AxisDataViewModel("AЦб");
        private AxisDataViewModel _cAxis = new AxisDataViewModel("CЦб");
        private AxisDataViewModel _xAxis = new AxisDataViewModel("XЦб");
        private AxisDataViewModel _yAxis = new AxisDataViewModel("YЦб");
        private AxisDataViewModel _zAxis = new AxisDataViewModel("ZЦб");

        // 用于显示优化进度
        private string _optimizationProgress = "就绪";
        private double _optimizationProgressPercentage = 0;
        private bool _isOptimizationRunning = false;
        private ObservableCollection<ParetoSolutionViewModel> _paretoSolutions = new ObservableCollection<ParetoSolutionViewModel>();

        // 新增：进度条可见性
        private Visibility _reverseProgressVisibility = Visibility.Collapsed;
        private string _reverseProgressText = "";
        private double _reverseProgressValue = 0;

        public event PropertyChangedEventHandler PropertyChanged;

        public AxisDataViewModel AAxis
        {
            get => _aAxis;
            set { _aAxis = value; OnPropertyChanged(); }
        }

        public AxisDataViewModel CAxis
        {
            get => _cAxis;
            set { _cAxis = value; OnPropertyChanged(); }
        }

        public AxisDataViewModel XAxis
        {
            get => _xAxis;
            set { _xAxis = value; OnPropertyChanged(); }
        }

        public AxisDataViewModel YAxis
        {
            get => _yAxis;
            set { _yAxis = value; OnPropertyChanged(); }
        }

        public AxisDataViewModel ZAxis
        {
            get => _zAxis;
            set { _zAxis = value; OnPropertyChanged(); }
        }

        public string OptimizationProgress
        {
            get => _optimizationProgress;
            set { _optimizationProgress = value; OnPropertyChanged(); }
        }

        public double OptimizationProgressPercentage
        {
            get => _optimizationProgressPercentage;
            set { _optimizationProgressPercentage = value; OnPropertyChanged(); }
        }

        public bool IsOptimizationRunning
        {
            get => _isOptimizationRunning;
            set { _isOptimizationRunning = value; OnPropertyChanged(); }
        }

        public ObservableCollection<ParetoSolutionViewModel> ParetoSolutions
        {
            get => _paretoSolutions;
            set { _paretoSolutions = value; OnPropertyChanged(); }
        }

        // 新增：进度条属性
        public Visibility ReverseProgressVisibility
        {
            get => _reverseProgressVisibility;
            set { _reverseProgressVisibility = value; OnPropertyChanged(); }
        }

        public string ReverseProgressText
        {
            get => _reverseProgressText;
            set { _reverseProgressText = value; OnPropertyChanged(); }
        }

        public double ReverseProgressValue
        {
            get => _reverseProgressValue;
            set { _reverseProgressValue = value; OnPropertyChanged(); }
        }

        // 计算所有轴误差的命令
        private RelayCommand _calculateAllErrorsCommand;
        public RelayCommand CalculateAllErrorsCommand =>
            _calculateAllErrorsCommand ?? (_calculateAllErrorsCommand =
                new RelayCommand(CalculateAllErrors, CanCalculateAllErrors));

        // 正向预测命令
        private RelayCommand _forwardCommand;
        public RelayCommand ForwardCommand =>
            _forwardCommand ?? (_forwardCommand =
                new RelayCommand(ForwardPrediction, CanForwardPrediction));

        // 逆向分配命令
        private RelayCommand _reverseCommand;
        public RelayCommand ReverseCommand =>
            _reverseCommand ?? (_reverseCommand =
                new RelayCommand(ReverseAllocation, CanReverseAllocation));

        // 批量设置命令
        private RelayCommand<string> _batchSetCommand;
        public RelayCommand<string> BatchSetCommand =>
            _batchSetCommand ?? (_batchSetCommand =
                new RelayCommand<string>(ExecuteBatchSet, CanExecuteBatchSet));

        public AccuracyProjectViewModel()
        {
            Initialize();
        }

        private void Initialize()
        {
            // 初始化各轴数据
            AAxis.InitializeDefaultParameters();
            CAxis.InitializeDefaultParameters();
            XAxis.InitializeDefaultParameters();
            YAxis.InitializeDefaultParameters();
            ZAxis.InitializeDefaultParameters();
        }

        private bool CanCalculateAllErrors(object parameter)
        {
            return AAxis != null && CAxis != null && XAxis != null && YAxis != null && ZAxis != null;
        }

        private void CalculateAllErrors(object parameter)
        {
            try
            {
                CalculateAAxisError();
                CalculateCAxisError();
                CalculateXAxisError();
                CalculateYAxisError();
                CalculateZAxisError();

                MessageBox.Show("所有轴误差计算完成！", "计算完成",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"计算过程中出错: {ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CalculateAAxisError()
        {
            try
            {
                // 创建A轴参数
                var aParams = new A_AxisErrorModel.AParameters
                {
                    t1_A = AAxis.GetInputParameter("t1_A"),
                    t2_A = AAxis.GetInputParameter("t2_A"),
                    t3_A = AAxis.GetInputParameter("t3_A"),
                    t4_A = AAxis.GetInputParameter("t4_A"),
                    t5_A = AAxis.GetInputParameter("t5_A"),
                    t6_A = AAxis.GetInputParameter("t6_A"),
                    t7_A = AAxis.GetInputParameter("t7_A"),
                    k1_A = AAxis.GetInputParameter("k1_A"),
                    k2_A = AAxis.GetInputParameter("k2_A"),
                    k3_A = AAxis.GetInputParameter("k3_A"),
                    k4_A = AAxis.GetInputParameter("k4_A"),
                    k5_A = AAxis.GetInputParameter("k5_A"),
                    k6_A = AAxis.GetInputParameter("k6_A"),
                    k7_A = AAxis.GetInputParameter("k7_A"),
                    k8_A = AAxis.GetInputParameter("k8_A"),
                    k9_A = AAxis.GetInputParameter("k9_A"),
                    k10_A = AAxis.GetInputParameter("k10_A"),
                    k11_A = AAxis.GetInputParameter("k11_A"),
                    k12_A = AAxis.GetInputParameter("k12_A"),
                    A_angle = AAxis.GetInputParameter("A_angle"),
                    longth_motor_y = AAxis.GetInputParameter("longth_motor_y"),
                    width_motor_z = AAxis.GetInputParameter("width_motor_z"),
                    L_Adriveaix = AAxis.GetInputParameter("L_Adriveaix"),
                    R_Aaix = AAxis.GetInputParameter("R_Aaix"),
                    height_horizontal_plate = AAxis.GetInputParameter("height_horizontal_plate"),
                    diameter_horizontal_plate = AAxis.GetInputParameter("diameter_horizontal_plate")
                };

                var model = new A_AxisErrorModel(aParams);
                var errors = model.CalculateAErrors();

                AAxis.OutputErrors = new AxisErrorsViewModel
                {
                    Dx = errors.DxA,
                    Dy = errors.DyA,
                    Dz = errors.DzA,
                    Ex = errors.ExA,
                    Ey = errors.EyA,
                    Ez = errors.EzA
                };
            }
            catch (Exception ex)
            {
                MessageBox.Show($"计算A轴误差时出错: {ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CalculateCAxisError()
        {
            try
            {
                var cParams = new C_AxisErrorModel.CParameters
                {
                    t1_C = CAxis.GetInputParameter("t1_C"),
                    t2_C = CAxis.GetInputParameter("t2_C"),
                    t3_C = CAxis.GetInputParameter("t3_C"),
                    t4_C = CAxis.GetInputParameter("t4_C"),
                    t5_C = CAxis.GetInputParameter("t5_C"),
                    t6_C = CAxis.GetInputParameter("t6_C"),
                    t7_C = CAxis.GetInputParameter("t7_C"),
                    t8_C = CAxis.GetInputParameter("t8_C"),
                    t9_C = CAxis.GetInputParameter("t9_C"),
                    k1_C = CAxis.GetInputParameter("k1_C"),
                    k2_C = CAxis.GetInputParameter("k2_C"),
                    k3_C = CAxis.GetInputParameter("k3_C"),
                    k4_C = CAxis.GetInputParameter("k4_C"),
                    k5_C = CAxis.GetInputParameter("k5_C"),
                    k6_C = CAxis.GetInputParameter("k6_C"),
                    k7_C = CAxis.GetInputParameter("k7_C"),
                    k8_C = CAxis.GetInputParameter("k8_C"),
                    k9_C = CAxis.GetInputParameter("k9_C"),
                    k10_C = CAxis.GetInputParameter("k10_C"),
                    k11_C = CAxis.GetInputParameter("k11_C"),
                    k12_C = CAxis.GetInputParameter("k12_C"),
                    k13_C = CAxis.GetInputParameter("k13_C"),
                    k14_C = CAxis.GetInputParameter("k14_C"),
                    k15_C = CAxis.GetInputParameter("k15_C"),
                    k16_C = CAxis.GetInputParameter("k16_C"),
                    C_angle = CAxis.GetInputParameter("C_angle"),
                    longth_bed_x = CAxis.GetInputParameter("longth_bed_x"),
                    width_bed_y = CAxis.GetInputParameter("width_bed_y"),
                    longth_WM_x = CAxis.GetInputParameter("longth_WM_x"),
                    width_WM_y = CAxis.GetInputParameter("width_WM_y"),
                    height_axisplatform = CAxis.GetInputParameter("height_axisplatform"),
                    R_Caix = CAxis.GetInputParameter("R_Caix"),
                    L_Caix = CAxis.GetInputParameter("L_Caix"),
                    height_workplatform = CAxis.GetInputParameter("height_workplatform"),
                    diameter_workplatform = CAxis.GetInputParameter("diameter_workplatform")
                };

                var model = new C_AxisErrorModel(cParams);
                var errors = model.CalculateCErrors();

                CAxis.OutputErrors = new AxisErrorsViewModel
                {
                    Dx = errors.DxC,
                    Dy = errors.DyC,
                    Dz = errors.DzC,
                    Ex = errors.ExC,
                    Ey = errors.EyC,
                    Ez = errors.EzC
                };
            }
            catch (Exception ex)
            {
                MessageBox.Show($"计算C轴误差时出错: {ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CalculateXAxisError()
        {
            try
            {
                // 创建X轴参数
                var xParams = new X_AxisErrorModel.XParameters
                {
                    t = new double[23],
                    k = new double[34],
                    longth_guiderail_x = XAxis.GetInputParameter("longth_guiderail_x"),
                    width_guiderail_y = XAxis.GetInputParameter("width_guiderail_y"),
                    h_guide = XAxis.GetInputParameter("h_guide"),
                    d_guide = XAxis.GetInputParameter("d_guide"),
                    slider_height = XAxis.GetInputParameter("slider_height"),
                    slider_longth_x = XAxis.GetInputParameter("slider_longth_x"),
                    slider_longth_y = XAxis.GetInputParameter("slider_longth_y"),
                    d_sliders = XAxis.GetInputParameter("d_sliders"),
                    P_X = XAxis.GetInputParameter("P_X"),
                    screw_length = XAxis.GetInputParameter("screw_length"),
                    X_position = XAxis.GetInputParameter("X_position")
                };

                // 填充公差参数数组
                for (int i = 0; i < 23; i++)
                {
                    xParams.t[i] = XAxis.GetInputParameter($"t{i + 1}_X");
                }
                for (int i = 0; i < 34; i++)
                {
                    xParams.k[i] = XAxis.GetInputParameter($"k{i + 1}_X");
                }

                var model = new X_AxisErrorModel(xParams);
                var errors = model.CalculateXErrors();

                XAxis.OutputErrors = new AxisErrorsViewModel
                {
                    Dx = errors.DxX,
                    Dy = errors.DyX,
                    Dz = errors.DzX,
                    Ex = errors.ExX,
                    Ey = errors.EyX,
                    Ez = errors.EzX
                };
            }
            catch (Exception ex)
            {
                MessageBox.Show($"计算X轴误差时出错: {ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CalculateYAxisError()
        {
            try
            {
                var yParams = new Y_AxisErrorModel.YParameters
                {
                    t = new double[22],
                    k = new double[33],
                    longth_guiderail_y_Carriage = YAxis.GetInputParameter("longth_guiderail_y_Carriage"),
                    width_guiderail_z_Carriage = YAxis.GetInputParameter("width_guiderail_z_Carriage"),
                    h_guide_VP = YAxis.GetInputParameter("h_guide_VP"),
                    d_guide_VP = YAxis.GetInputParameter("d_guide_VP"),
                    d_sliders_VP = YAxis.GetInputParameter("d_sliders_VP"),
                    slider_height_VP = YAxis.GetInputParameter("slider_height_VP"),
                    slider_longth_y_VP = YAxis.GetInputParameter("slider_longth_y_VP"),
                    slider_longth_z_VP = YAxis.GetInputParameter("slider_longth_z_VP"),
                    P_Y = YAxis.GetInputParameter("P_Y"),
                    screw_length_VP = YAxis.GetInputParameter("screw_length_VP"),
                    Y_position = YAxis.GetInputParameter("Y_position")
                };

                // 填充公差参数数组
                for (int i = 0; i < 22; i++)
                {
                    yParams.t[i] = YAxis.GetInputParameter($"t{i + 1}_Y");
                }
                for (int i = 0; i < 33; i++)
                {
                    yParams.k[i] = YAxis.GetInputParameter($"k{i + 1}_Y");
                }

                var model = new Y_AxisErrorModel(yParams);
                var errors = model.CalculateYErrors();

                YAxis.OutputErrors = new AxisErrorsViewModel
                {
                    Dx = errors.DxY,
                    Dy = errors.DyY,
                    Dz = errors.DzY,
                    Ex = errors.ExY,
                    Ey = errors.EyY,
                    Ez = errors.EzY
                };
            }
            catch (Exception ex)
            {
                MessageBox.Show($"计算Y轴误差时出错: {ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CalculateZAxisError()
        {
            try
            {
                var zParams = new Z_AxisErrorModel.ZParameters
                {
                    t = new double[22],
                    k = new double[33],
                    longth_guiderail_z_pillar = ZAxis.GetInputParameter("longth_guiderail_z_pillar"),
                    width_guiderail_y_pillar = ZAxis.GetInputParameter("width_guiderail_y_pillar"),
                    h_guide_pillar = ZAxis.GetInputParameter("h_guide_pillar"),
                    d_guide_pillar = ZAxis.GetInputParameter("d_guide_pillar"),
                    d_sliders_pillar = ZAxis.GetInputParameter("d_sliders_pillar"),
                    slider_height_pillar = ZAxis.GetInputParameter("slider_height_pillar"),
                    slider_longth_z_pillar = ZAxis.GetInputParameter("slider_longth_z_pillar"),
                    slider_longth_y_pillar = ZAxis.GetInputParameter("slider_longth_y_pillar"),
                    P_Z = ZAxis.GetInputParameter("P_Z"),
                    screw_length_pillar = ZAxis.GetInputParameter("screw_length_pillar"),
                    Z_position = ZAxis.GetInputParameter("Z_position")
                };

                // 填充公差参数数组
                for (int i = 0; i < 22; i++)
                {
                    zParams.t[i] = ZAxis.GetInputParameter($"t{i + 1}_Z");
                }
                for (int i = 0; i < 33; i++)
                {
                    zParams.k[i] = ZAxis.GetInputParameter($"k{i + 1}_Z");
                }

                var model = new Z_AxisErrorModel(zParams);
                var errors = model.CalculateZErrors();

                ZAxis.OutputErrors = new AxisErrorsViewModel
                {
                    Dx = errors.DxZ,
                    Dy = errors.DyZ,
                    Dz = errors.DzZ,
                    Ex = errors.ExZ,
                    Ey = errors.EyZ,
                    Ez = errors.EzZ
                };
            }
            catch (Exception ex)
            {
                MessageBox.Show($"计算Z轴误差时出错: {ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool CanExecuteBatchSet(string parameter)
        {
            return !string.IsNullOrEmpty(parameter);
        }

        private void ExecuteBatchSet(string parameter)
        {
            try
            {
                var parts = parameter.Split('_');
                if (parts.Length != 2) return;

                var axis = parts[0];
                var type = parts[1];

                AxisDataViewModel axisData = axis switch
                {
                    "X" => XAxis,
                    "Y" => YAxis,
                    "Z" => ZAxis,
                    _ => null
                };

                if (axisData == null) return;

                int count = type switch
                {
                    "tX" => 23,
                    "kX" => 34,
                    "tY" => 22,
                    "kY" => 33,
                    "tZ" => 22,
                    "kZ" => 33,
                    _ => 0
                };

                // 这里需要实现 BatchSettingDialog
                var dialog = new BatchSettingDialog($"批量设置{axis}轴{type[0]}参数", count, type[0].ToString());
                if (dialog.ShowDialog() == true)
                {
                    string prefix = type[0].ToString();
                    for (int i = 1; i <= count; i++)
                    {
                        axisData.SetInputParameter($"{prefix}{i}_{axis}", dialog.GetValue(i - 1));
                    }
                }

                //MessageBox.Show($"批量设置{axis}轴{type}参数功能需要实现BatchSettingDialog", "提示",
                //    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"批量设置参数时出错: {ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool CanForwardPrediction(object parameter)
        {
            return true;
        }

        // 正向预测主方法
        private void ForwardPrediction(object parameter)
        {
            try
            {
                //var saveDialog = new Microsoft.Win32.SaveFileDialog
                //{
                //    Filter = "精度分配文件 (*.acc)|*.acc|所有文件 (*.*)|*.*",
                //    DefaultExt = ".acc",
                //    FileName = "精度配置"
                //};

                //if (saveDialog.ShowDialog() == true)
                //{
                //    // 这里实现保存配置的逻辑
                //    SaveConfiguration(saveDialog.FileName);
                //    MessageBox.Show($"配置已保存到: {saveDialog.FileName}", "保存成功",
                //        MessageBoxButton.OK, MessageBoxImage.Information);
                //}

                //a轴
                var a_simulation = new A_AxisSimulation(
                numSamples: 1000,  // 样本数
                errorModel: null   // 使用默认误差模型
                );
                var a_result = a_simulation.RunSimulation();
                a_simulation.AnalyzeResults(a_result);
                //c轴
                var c_simulation = new C_AxisSimulation(
                numSamples: 1000,
                errorModel: null
                );
                var c_result = c_simulation.RunSimulation();
                var c_stats = c_simulation.AnalyzeStatistics(c_result);
                //x轴
                var x_simulation = new X_AxisSimulation(
                 numSamples: 1000,
                 errorModel: null
                );
                var x_result = x_simulation.RunSimulation();
                var x_errorBands = x_simulation.CalculateErrorBands(x_result);
                //y轴
                var y_simulation = new Y_AxisSimulation(
                numSamples: 1000,
                errorModel: null
                );
                var y_result = y_simulation.RunSimulation();
                var y_stats = y_simulation.AnalyzeStatistics(y_result);
                var y_errorBands = y_simulation.CalculateErrorBands(y_result);
                //z轴
                var z_simulation = new Z_AxisSimulation(
                numSamples: 1000,
                errorModel: null
                );
                var z_result = z_simulation.RunSimulation();
                var z_stats = z_simulation.AnalyzeStatistics(z_result);
                var z_errorBands = z_simulation.CalculateErrorBands(z_result);
                var z_gravityAnalysis = z_simulation.AnalyzeGravityCompensation(z_result);
                CalculateAAxisError();
                CalculateCAxisError();
                CalculateXAxisError();
                CalculateYAxisError();
                CalculateZAxisError();
                //综合
                GearParameters gearParameters = new GearParameters()
                {
                    //GearAccuracyGrade = 5,
                    Module = AAxis.GetInputParameter("model"),
                    TeethNumber = (int)AAxis.GetInputParameter("teethNumber"),
                    ProfileShiftCoefficient = AAxis.GetInputParameter("profileShiftCoefficient"),
                    GearType = (int)AAxis.GetInputParameter("gearType"),
                    FaceWidth = AAxis.GetInputParameter("faceWidth"),
                    HelixAngle = AAxis.GetInputParameter("helixAngle"),
                    NormalPressureAngle = AAxis.GetInputParameter("normalPressureAngle"),
                    AddendumCoefficient = AAxis.GetInputParameter("addendumCoefficient"),
                    ClearanceCoefficient = AAxis.GetInputParameter("clearanceCoefficient"),
                    TargetPitchError = 8.0,
                    XAxisRepeat = 3.0,
                    CAxisAccuracy = 8.0
                };
                MachineErrors machineErrors = new MachineErrors()
                {
                    ExA = AAxis.OutputErrors.Ex,
                    EyA = AAxis.OutputErrors.Ey,
                    EzA = AAxis.OutputErrors.Ez,
                    DxA = AAxis.OutputErrors.Dx,
                    DyA = AAxis.OutputErrors.Dy,
                    DzA = AAxis.OutputErrors.Dz,

                    ExC = CAxis.OutputErrors.Ex,
                    EyC = CAxis.OutputErrors.Ey,
                    EzC = CAxis.OutputErrors.Ez,
                    DxC = CAxis.OutputErrors.Dx,
                    DyC = CAxis.OutputErrors.Dy,
                    DzC = CAxis.OutputErrors.Dz,

                    ExX = XAxis.OutputErrors.Ex,
                    EyX = XAxis.OutputErrors.Ey,
                    EzX = XAxis.OutputErrors.Ez,
                    DxX = XAxis.OutputErrors.Dx,
                    DyX = XAxis.OutputErrors.Dy,
                    DzX = XAxis.OutputErrors.Dz,

                    ExY = YAxis.OutputErrors.Ex,
                    EyY = YAxis.OutputErrors.Ey,
                    EzY = YAxis.OutputErrors.Ez,
                    DxY = YAxis.OutputErrors.Dx,
                    DyY = YAxis.OutputErrors.Dy,
                    DzY = YAxis.OutputErrors.Dz,

                    ExZ = ZAxis.OutputErrors.Ex,
                    EyZ = ZAxis.OutputErrors.Ey,
                    EzZ = ZAxis.OutputErrors.Ez,
                    DxZ = ZAxis.OutputErrors.Dx,
                    DyZ = ZAxis.OutputErrors.Dy,
                    DzZ = ZAxis.OutputErrors.Dz
                };
                var viewModel = new AccuracyAllocationPageViewModel();
                string Result = viewModel.ForwardAnalysis(gearParameters, machineErrors);
                MessageBox.Show(Result, "正向预测", MessageBoxButton.OK, MessageBoxImage.Information);

            }
            catch (Exception ex)
            {
                MessageBox.Show($"正向预测时出错: {ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool CanReverseAllocation(object parameter)
        {
            return !IsOptimizationRunning;
        }

        // 逆向分配主方法
        private async void ReverseAllocation(object parameter)
        {
            try
            {
                // 1. 弹出权重输入对话框
                var weightDialog = new WeightInputDialog();
                weightDialog.Owner = Application.Current.MainWindow;

                if (weightDialog.ShowDialog() != true || !weightDialog.IsConfirmed)
                {
                    // 用户取消，不执行逆向分配
                    return;
                }
                // 2. 获取用户输入的权重
                double positionWeight = weightDialog.PositionWeight;
                double angleWeight = weightDialog.AngleWeight;
                double costWeight = weightDialog.CostWeight;
                double[] lowerArr = new double[82];
                double[]upperArr = new double[82];
                for (int i = 0; i < lowerArr.Length; i++)
                {
                    lowerArr[i] = positionWeight;
                    upperArr[i] = angleWeight;
                }
                // 显示进度条
                //ReverseProgressVisibility = Visibility.Visible;
                //ReverseProgressValue = 0;
                //ReverseProgressText = "开始逆向分配优化...";
                //IsOptimizationRunning = true;
                var loadingWindow = new Views.LoadingWindow("开始逆向分配优化......");
                loadingWindow.Show();
                OptimizationResultData resultData = null;

                await Task.Run(() =>
                {
                    // 1. 设置参数
                    //Application.Current.Dispatcher.Invoke(() =>
                    //{
                    //    ReverseProgressValue = 5;
                    //    ReverseProgressText = "初始化参数...";
                    //});

                //    double[] nominalTolerances = new double[]
                //    {
                //0.05, 0.02, 0.016, 0.015, 0.008, 0.003, 0.016, 0.015, 0.008, 0.003, 0.008,
                //0.016, 0.01, 0.016, 0.01, 0.016, 0.01, 0.016, 0.01, 0.044, 0.015, 0.01,
                //0.08, 0.03, 0.02, 0.015, 0.02, 0.02, 0.02, 0.015, 0.02, 0.02, 0.02, 0.02,
                //0.02, 0.01, 0.02, 0.01, 0.02, 0.01, 0.02, 0.01, 0.016, 0.008,
                //0.07, 0.03, 0.02, 0.015, 0.02, 0.02, 0.02, 0.015, 0.02, 0.02, 0.02, 0.02,
                //0.02, 0.01, 0.02, 0.01, 0.02, 0.01, 0.02, 0.01, 0.016, 0.008,
                //0.06, 0.03, 0.02, 0.03, 0.03, 0.02, 0.02,
                //0.05, 0.03, 0.01, 0.03, 0.02, 0.03, 0.03, 0.015, 0.02
                //    };

                //    double toleranceVariation = 0.15;
                    //double[] lowerBounds = nominalTolerances.Select(t => t * (1 - toleranceVariation)).ToArray();
                    //double[] upperBounds = nominalTolerances.Select(t => t * (1 + toleranceVariation)).ToArray();
                    double[] lowerBounds = weightDialog.LowerArr;
                    double[] upperBounds = weightDialog.UpperArr;

                    double kValue = 0.5;
                    double uVal = 0.5;
                    double thetaVal = 0.3;

                    double[,] positionBounds = new double[,]
                    {
                { 0, 1100 * 0.8 },
                { 0, 400 * 0.8 },
                { 0, 1300 * 0.8 },
                { -Math.PI / 4, Math.PI / 4 },
                { 0, 2 * Math.PI }
                    };

                    //Application.Current.Dispatcher.Invoke(() =>
                    //{
                    //    ReverseProgressValue = 10;
                    //    ReverseProgressText = "创建误差计算器...";
                    //});

                    // 创建几何误差生成函数
                    GearfaceErrorCalculator.GeoErrorsFunc geoFunc =
                        (t, k, pos) => GeoErrorsGenerator.Generate(t, k, pos);

                    // 创建齿面点函数
                    Func<double, double, double[]> rWormFunc = (u, theta) =>
                        new double[] { u * Math.Cos(theta), u * Math.Sin(theta), theta, 1 };

                    Func<double, double, double[]> nWormFunc = (u, theta) =>
                        new double[] { Math.Cos(theta), Math.Sin(theta), 0, 0 };

                    // T_gwi 常数矩阵
                    Matrix4x4 T_gwi = Matrix4x4.Identity;

                    // 创建误差计算器
                    var errorCalculator = new GearfaceErrorCalculator(
                        geoFunc, rWormFunc, nWormFunc, T_gwi);

                    //Application.Current.Dispatcher.Invoke(() =>
                    //{
                    //    ReverseProgressValue = 15;
                    //    ReverseProgressText = "创建优化器...";
                    //});
                    var optimizer = new MultiObjectiveGreyWolfOptimizer(
                        nWolves: 100,
                        nIterations: 800,
                        archiveMaxSize: 100);

                    optimizer.Initialize(
                        lowerBounds,
                        upperBounds,
                        kValue,
                        uVal,
                        thetaVal,
                        positionBounds,
                        errorCalculator);

                    //Application.Current.Dispatcher.Invoke(() =>
                    //{
                    //    ReverseProgressValue = 20;
                    //    ReverseProgressText = "开始优化迭代...";
                    //});
                    //int totalIterations = 1000;
                    //var progressTask = Task.Run(() =>
                    //{
                    //    for (int i = 0; i < totalIterations; i += 10)
                    //    {
                    //        Thread.Sleep(100);
                    //        int currentIter = i + 10;
                    //        Application.Current.Dispatcher.Invoke(() =>
                    //        {
                    //            double progress = 20 + (currentIter * 60.0 / totalIterations);
                    //            ReverseProgressValue = progress;
                    //            ReverseProgressText = $"优化迭代 {currentIter}/{totalIterations}";
                    //        });
                    //    }
                    //});

                    optimizer.Optimize();
                    //progressTask.Wait();

                    //Application.Current.Dispatcher.Invoke(() =>
                    //{
                    //    ReverseProgressValue = 80;
                    //    ReverseProgressText = "计算初始误差...";
                    //});

                    //var (posErrors, angErrors) = optimizer.CalculateErrorsWithInitialTolerances();

                    //Application.Current.Dispatcher.Invoke(() =>
                    //{
                    //    ReverseProgressValue = 85;
                    //    ReverseProgressText = "执行综合评价...";
                    //});

                    var evaluator = new ComprehensiveEvaluator(
                        optimizer.ParetoFront,
                        optimizer.ParetoSet);
                    double[,] weightMatrix = evaluator.GetWeightMatrix();
                    int selectedWeightIndex = 25;
                    //double[] selectedWeights = GetRow(weightMatrix, selectedWeightIndex);
                    double[] selectedWeights = new double[] { positionWeight, angleWeight, costWeight };
                    evaluator.Evaluate(selectedWeights);
                    evaluator.PrintResults();

                    //Application.Current.Dispatcher.Invoke(() =>
                    //{
                    //    ReverseProgressValue = 90;
                    //    ReverseProgressText = "生成结果...";
                    //});
                    var (solutionIdx, eval, precisionCost, allocation) =
                        evaluator.GetBestSolutionForWeight(selectedWeightIndex);

                    // 创建结果数据
                    resultData = new OptimizationResultData
                    {
                        SolutionIndex = solutionIdx,
                        ComprehensiveEvaluation = eval,
                        Weights = selectedWeights,
                        PrecisionCost = precisionCost,
                        Tolerances = allocation,
                        ParetoFront = Enumerable.Range(0, optimizer.ParetoFront.GetLength(0))
                            .Select(i => new double[]
                            {
                        optimizer.ParetoFront[i, 0],
                        optimizer.ParetoFront[i, 1],
                        optimizer.ParetoFront[i, 2]
                            }).ToArray()
                    };

                    //Application.Current.Dispatcher.Invoke(() =>
                    //{
                    //    ReverseProgressValue = 100;
                    //    ReverseProgressText = "优化完成！";
                    //});
                    
                });
                loadingWindow.Close();
                //将结果存入数据库
                List<string> sqlList = new List<string>();
                string dateNow = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                AppConfigService appConfigService = new AppConfigService();
                // 从 app_config.json 的 DataBase_Confige 节读取配置
                var server = appConfigService.GetValue("DataBase_Confige", "mysql", "");
                var port = appConfigService.GetValue("DataBase_Confige", "port", "3306");
                var database = appConfigService.GetValue("DataBase_Confige", "data_base", "");
                var userName = appConfigService.GetValue("DataBase_Confige", "id", "");
                var password = appConfigService.GetValue("DataBase_Confige", "password", "");

                if (string.IsNullOrWhiteSpace(server))
                {
                    MessageBox.Show($"未配置数据库，请在 configs/app_config.json 中设置 DataBase_Confige", "错误",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var connString = $"server={server};port={port};database={database};user={userName};password={password};";
                for (int i = 0;i< resultData.Tolerances.Count(); i++)
                {
                    string item = resultData.Tolerances[i].ToString("F4");
                    string sql = "insert into precisiondistribution(controldata,datatype,createtime,modelnum) values(";
                    if (i < 22)
                    {
                        sql = sql + "'" + item + "','X轴'," + "'" + dateNow + "'" + ",'test1')";
                    }
                    else if (i >= 22 && i < 44)
                    {
                        sql = sql + "'" + item + "','Y轴'," + "'" + dateNow + "'" + ",'test1')";
                    }
                    else if (i >= 44 &&i < 66)
                    {
                        sql = sql + "'" + item + "','Z轴'," + "'" + dateNow + "'" + ",'test1')";
                    }
                    else if (i >= 66 && i < 73)
                    {
                        sql = sql + "'" + item + "','A轴'," + "'" + dateNow + "'" + ",'test1')";
                    }
                    else
                    {
                        sql = sql + "'" + item + "','C轴'," + "'" + dateNow + "'" + ",'test1')";
                    }
                    sqlList.Add(sql);
                }
                string resultCount = "";
                MySqlDatabase sqlDatabase=new MySqlDatabase();
                //sqlDatabase.ExecuteSql(connString, sqlList,out resultCount);

                // 显示结果页面 - 修正后的代码
                Application.Current.Dispatcher.Invoke(() =>
                {
                    var mainWindow = Application.Current.MainWindow;

                    // 创建新窗口显示结果
                    var resultWindow = new System.Windows.Window  // 使用完全限定名避免歧义
                    {
                        Title = "逆向分配优化结果",
                        Content = new OptimizationResultPage(resultData),
                        Width = 1200,
                        Height = 800,
                        WindowStartupLocation = WindowStartupLocation.CenterOwner,
                        Owner = mainWindow
                    };
                    resultWindow.ShowDialog();
                });
                
            }
            catch (Exception ex)
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    MessageBox.Show($"错误: {ex.Message}\n\n详细信息: {ex.StackTrace}", "错误",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                });
            }
            finally
            {
                await Task.Delay(1000);
                ReverseProgressVisibility = Visibility.Collapsed;
                IsOptimizationRunning = false;
            }
        }

        // 辅助方法：获取矩阵行
        private double[] GetRow(double[,] matrix, int row)
        {
            int cols = matrix.GetLength(1);
            double[] result = new double[cols];
            for (int j = 0; j < cols; j++)
                result[j] = matrix[row, j];
            return result;
        }

        // 辅助方法：生成紧凑的公差表格
        private void AppendToleranceTable(StringBuilder sb, double[] allocation, int startIndex, int count, string axis, int colsPerLine)
        {
            int index = 0;
            while (index < count)
            {
                int remaining = count - index;
                int currentCols = Math.Min(colsPerLine, remaining);

                for (int i = 0; i < currentCols; i++)
                {
                    int allocIndex = startIndex + index + i;
                    int displayIndex = index + i + 1;
                    sb.Append($"t{displayIndex}_{axis}={allocation[allocIndex].ToString("F6")}\t");
                }
                //sb.AppendLine();
                index += currentCols;
            }
        }

        // 异步执行逆向分配
        private async Task PerformReverseAllocationAsync(TargetAccuracyParameters targetParams)
        {
            IsOptimizationRunning = true;
            OptimizationProgress = "开始逆向分配优化...";
            OptimizationProgressPercentage = 0;

            try
            {
                // 1. 获取当前机床误差
                var currentErrors = GetCurrentMachineErrors();
                OptimizationProgressPercentage = 10;

                // 2. 执行多目标优化
                OptimizationProgress = "执行多目标灰狼优化...";
                var optimizationResult = await Task.Run(() =>
                    PerformMultiObjectiveOptimization(currentErrors, targetParams));
                OptimizationProgressPercentage = 60;

                // 3. 综合评价Pareto解
                OptimizationProgress = "综合评价Pareto解...";
                var evaluatedSolutions = EvaluateParetoSolutions(optimizationResult.ParetoFront, targetParams);
                OptimizationProgressPercentage = 80;

                // 4. 选择最优解并显示
                OptimizationProgress = "选择最优解...";
                var bestSolutions = SelectBestSolutions(evaluatedSolutions);

                // 更新UI（需要在UI线程中执行）
                Application.Current.Dispatcher.Invoke(() =>
                {
                    UpdateParetoSolutionsUI(optimizationResult.ParetoFront, bestSolutions);

                    // 显示结果对话框
                    var resultDialog = new OptimizationResultDialog(bestSolutions);
                    if (resultDialog.ShowDialog() == true)
                    {
                        // 应用选定的精度分配方案
                        ApplyPrecisionAllocation(resultDialog.SelectedSolution);
                    }
                });

                OptimizationProgress = "逆向分配完成！";
                OptimizationProgressPercentage = 100;
            }
            catch (Exception ex)
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    MessageBox.Show($"逆向分配过程中出错: {ex.Message}", "错误",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                });
            }
            finally
            {
                IsOptimizationRunning = false;
            }
        }

        // 获取当前机床误差
        private MachineErrors GetCurrentMachineErrors()
        {
            return new MachineErrors
            {
                ExA = AAxis.OutputErrors.Ex,
                EyA = AAxis.OutputErrors.Ey,
                EzA = AAxis.OutputErrors.Ez,
                DxA = AAxis.OutputErrors.Dx,
                DyA = AAxis.OutputErrors.Dy,
                DzA = AAxis.OutputErrors.Dz,

                ExC = CAxis.OutputErrors.Ex,
                EyC = CAxis.OutputErrors.Ey,
                EzC = CAxis.OutputErrors.Ez,
                DxC = CAxis.OutputErrors.Dx,
                DyC = CAxis.OutputErrors.Dy,
                DzC = CAxis.OutputErrors.Dz,

                ExX = XAxis.OutputErrors.Ex,
                EyX = XAxis.OutputErrors.Ey,
                EzX = XAxis.OutputErrors.Ez,
                DxX = XAxis.OutputErrors.Dx,
                DyX = XAxis.OutputErrors.Dy,
                DzX = XAxis.OutputErrors.Dz,

                ExY = YAxis.OutputErrors.Ex,
                EyY = YAxis.OutputErrors.Ey,
                EzY = YAxis.OutputErrors.Ez,
                DxY = YAxis.OutputErrors.Dx,
                DyY = YAxis.OutputErrors.Dy,
                DzY = YAxis.OutputErrors.Dz,

                ExZ = ZAxis.OutputErrors.Ex,
                EyZ = ZAxis.OutputErrors.Ey,
                EzZ = ZAxis.OutputErrors.Ez,
                DxZ = ZAxis.OutputErrors.Dx,
                DyZ = ZAxis.OutputErrors.Dy,
                DzZ = ZAxis.OutputErrors.Dz
            };
        }

        // 多目标优化主方法
        private MultiObjectiveOptimizationResult PerformMultiObjectiveOptimization(
            MachineErrors currentErrors,
            TargetAccuracyParameters target)
        {
            var random = new Random();
            int numWolves = 50;
            int maxIterations = 100;
            int numDecisionVars = 41;

            // 获取变量边界
            var bounds = GetVariableBounds();

            // 计算模糊成本系数
            var costCoefficients = CalculateFuzzyCostCoefficients();

            // 初始化狼群
            var wolves = new List<Wolf>();
            for (int i = 0; i < numWolves; i++)
            {
                var position = new double[numDecisionVars];
                for (int j = 0; j < numDecisionVars; j++)
                {
                    position[j] = bounds.LowerBounds[j] +
                                 (bounds.UpperBounds[j] - bounds.LowerBounds[j]) * random.NextDouble();
                }

                var objectives = EvaluateObjectives(position, costCoefficients);
                wolves.Add(new Wolf
                {
                    Position = position,
                    Objectives = objectives
                });
            }

            var paretoFront = new List<ParetoSolution>();

            // 主优化循环
            for (int iter = 0; iter < maxIterations; iter++)
            {
                double a = 2.0 - (iter * (2.0 / maxIterations));

                // 更新Pareto前沿
                UpdateParetoFront(wolves, paretoFront);

                // 选择领导者
                var leaders = SelectLeaders(paretoFront);
                if (leaders.Count < 3) continue;

                // 更新每只狼的位置
                for (int i = 0; i < wolves.Count; i++)
                {
                    var newPosition = UpdateWolfPosition(wolves[i], leaders, a, bounds, random);
                    var newObjectives = EvaluateObjectives(newPosition, costCoefficients);

                    // 如果新位置更好，则更新
                    if (Dominates(newObjectives, wolves[i].Objectives))
                    {
                        wolves[i].Position = newPosition;
                        wolves[i].Objectives = newObjectives;
                    }
                }

                // 更新进度
                Application.Current.Dispatcher.Invoke(() =>
                {
                    OptimizationProgress = $"优化迭代 {iter + 1}/{maxIterations} (Pareto解: {paretoFront.Count})";
                    OptimizationProgressPercentage = 10 + (iter * 50 / maxIterations);
                });
            }

            // 最终更新Pareto前沿
            UpdateParetoFront(wolves, paretoFront);

            return new MultiObjectiveOptimizationResult
            {
                ParetoFront = paretoFront,
                BestSolutions = new List<ParetoSolution>(paretoFront.Take(10))
            };
        }

        // 计算模糊成本系数
        private FuzzyCostCoefficients CalculateFuzzyCostCoefficients()
        {
            // 评价因素权重
            double[] A1 = { 0.40, 0.20, 0.10, 0.30 };      // a, c, mij 的权重
            double[] A2 = { 0.40, 0.20, 0.10, 0.10, 0.20 }; // b, d 的权重

            // 模糊评判矩阵
            double[,] R_a = {
                {0, 0, 0.2, 0.2, 0.6},
                {0, 0, 0.2, 0.4, 0.4},
                {0, 0, 0.6, 0.4, 0},
                {0, 0.2, 0.2, 0.4, 0.2}
            };

            double[] gradeScores = { 1, 2, 3, 4, 5 };

            // 计算综合评价值
            double a_value = CalculateFuzzyScore(A1, R_a, gradeScores);
            double b_value = a_value * 0.8;
            double c_value = a_value;
            double d_value = b_value;

            return new FuzzyCostCoefficients
            {
                A = a_value,
                B = b_value,
                C = c_value,
                D = d_value,
                MXY = a_value * 0.9,
                MZX = a_value * 0.9,
                MZY = a_value * 0.9,
                MYA = a_value * 0.9,
                MZA = a_value * 0.9,
                MXC = a_value * 0.9,
                MYC = a_value * 0.9
            };
        }

        // 计算模糊综合评分
        private double CalculateFuzzyScore(double[] weights, double[,] matrix, double[] scores)
        {
            int rows = matrix.GetLength(0);
            int cols = matrix.GetLength(1);
            double[] result = new double[cols];

            for (int j = 0; j < cols; j++)
            {
                double sum = 0;
                for (int i = 0; i < rows; i++)
                {
                    sum += weights[i] * matrix[i, j];
                }
                result[j] = sum;
            }

            double totalScore = 0;
            for (int i = 0; i < result.Length; i++)
            {
                totalScore += result[i] * scores[i];
            }

            return totalScore;
        }

        // 评估目标函数
        private double[] EvaluateObjectives(double[] errors, FuzzyCostCoefficients coeffs)
        {
            double positionAccuracy = CalculatePositionAccuracy(errors);
            double angleAccuracy = CalculateAngleAccuracy(errors);
            double cost = CalculateTotalCost(errors, coeffs);

            return new double[] { positionAccuracy, angleAccuracy, cost };
        }

        // 计算位置精度
        private double CalculatePositionAccuracy(double[] errors)
        {
            // 简化实现，实际应根据完整的误差模型
            double dx = errors[0] + errors[6] + errors[12] + errors[18] + errors[24];
            double dy = errors[1] + errors[7] + errors[13] + errors[19] + errors[25];
            double dz = errors[2] + errors[8] + errors[14] + errors[20] + errors[26];

            return Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        // 计算角度精度
        private double CalculateAngleAccuracy(double[] errors)
        {
            // 简化实现
            double ex = errors[3] + errors[9] + errors[15] + errors[21] + errors[27];
            double ey = errors[4] + errors[10] + errors[16] + errors[22] + errors[28];
            double ez = errors[5] + errors[11] + errors[17] + errors[23] + errors[29];

            return Math.Sqrt(ex * ex + ey * ey + ez * ez);
        }

        // 计算总成本
        private double CalculateTotalCost(double[] errors, FuzzyCostCoefficients coeffs)
        {
            // X轴成本
            double cost_X = coeffs.A / Math.Pow(errors[0], 2) +
                           coeffs.B * (1 / Math.Pow(errors[1], 2) + 1 / Math.Pow(errors[2], 2) +
                                       1 / Math.Pow(errors[3], 2) + 1 / Math.Pow(errors[4], 2) + 1 / Math.Pow(errors[5], 2));

            // Y轴成本
            double cost_Y = coeffs.A / Math.Pow(errors[7], 2) +
                           coeffs.B * (1 / Math.Pow(errors[6], 2) + 1 / Math.Pow(errors[8], 2) +
                                       1 / Math.Pow(errors[9], 2) + 1 / Math.Pow(errors[10], 2) + 1 / Math.Pow(errors[11], 2));

            // Z轴成本
            double cost_Z = coeffs.A / Math.Pow(errors[14], 2) +
                           coeffs.B * (1 / Math.Pow(errors[12], 2) + 1 / Math.Pow(errors[13], 2) +
                                       1 / Math.Pow(errors[15], 2) + 1 / Math.Pow(errors[16], 2) + 1 / Math.Pow(errors[17], 2));

            // A轴成本
            double cost_A = coeffs.C / Math.Pow(errors[21], 2) +
                           coeffs.D * (1 / Math.Pow(errors[18], 2) + 1 / Math.Pow(errors[19], 2) + 1 / Math.Pow(errors[20], 2) +
                                       1 / Math.Pow(errors[22], 2) + 1 / Math.Pow(errors[23], 2));

            // C轴成本
            double cost_C = coeffs.C / Math.Pow(errors[29], 2) +
                           coeffs.D * (1 / Math.Pow(errors[24], 2) + 1 / Math.Pow(errors[25], 2) + 1 / Math.Pow(errors[26], 2) +
                                       1 / Math.Pow(errors[27], 2) + 1 / Math.Pow(errors[28], 2));

            // 装配成本（简化）
            double cost_ij = coeffs.MXY / Math.Pow(errors[30], 2) +
                            coeffs.MZX / Math.Pow(errors[31], 2) +
                            coeffs.MZY / Math.Pow(errors[32], 2);

            return cost_X + cost_Y + cost_Z + cost_A + cost_C + cost_ij;
        }

        // 获取变量边界
        private VariableBounds GetVariableBounds()
        {
            var bounds = new VariableBounds
            {
                LowerBounds = new double[41],
                UpperBounds = new double[41]
            };

            // 设置边界值
            double linear_lower = -0.05;
            double linear_upper = 0.05;
            double angular_lower = -0.001;
            double angular_upper = 0.001;
            double squareness_lower = -0.0005;
            double squareness_upper = 0.0005;

            // 位移误差
            int[] displacementIndices = { 0, 1, 2, 6, 7, 8, 12, 13, 14, 18, 19, 20, 24, 25, 26, 33, 35, 37, 39 };
            foreach (int idx in displacementIndices)
            {
                bounds.LowerBounds[idx] = linear_lower;
                bounds.UpperBounds[idx] = linear_upper;
            }

            // 旋转误差
            int[] rotationIndices = { 3, 4, 5, 9, 10, 11, 15, 16, 17, 21, 22, 23, 27, 28, 29, 34, 36, 38, 40 };
            foreach (int idx in rotationIndices)
            {
                bounds.LowerBounds[idx] = angular_lower;
                bounds.UpperBounds[idx] = angular_upper;
            }

            // 垂直度误差
            bounds.LowerBounds[30] = squareness_lower;
            bounds.UpperBounds[30] = squareness_upper;
            bounds.LowerBounds[31] = squareness_lower;
            bounds.UpperBounds[31] = squareness_upper;
            bounds.LowerBounds[32] = squareness_lower;
            bounds.UpperBounds[32] = squareness_upper;

            return bounds;
        }

        // 更新Pareto前沿
        private void UpdateParetoFront(List<Wolf> wolves, List<ParetoSolution> paretoFront)
        {
            var newSolutions = new List<ParetoSolution>();

            foreach (var wolf in wolves)
            {
                bool dominated = false;

                // 检查是否被其他解支配
                foreach (var solution in paretoFront)
                {
                    if (Dominates(solution.Objectives, wolf.Objectives))
                    {
                        dominated = true;
                        break;
                    }
                }

                if (!dominated)
                {
                    newSolutions.Add(new ParetoSolution
                    {
                        Position = wolf.Position,
                        Objectives = wolf.Objectives
                    });
                }
            }

            // 移除被新解支配的旧解
            paretoFront.RemoveAll(oldSolution =>
                newSolutions.Any(newSolution => Dominates(newSolution.Objectives, oldSolution.Objectives)));

            // 添加新解
            paretoFront.AddRange(newSolutions);
        }

        // 选择领导者
        private List<ParetoSolution> SelectLeaders(List<ParetoSolution> paretoFront)
        {
            if (paretoFront.Count < 3)
                return new List<ParetoSolution>(paretoFront);

            // 选择前三个作为领导者
            return paretoFront.Take(3).ToList();
        }

        // 更新狼的位置
        private double[] UpdateWolfPosition(Wolf wolf, List<ParetoSolution> leaders, double a,
                                           VariableBounds bounds, Random random)
        {
            var newPosition = new double[wolf.Position.Length];

            for (int i = 0; i < wolf.Position.Length; i++)
            {
                double sum = 0;

                foreach (var leader in leaders)
                {
                    double r1 = random.NextDouble();
                    double r2 = random.NextDouble();
                    double A = 2 * a * r1 - a;
                    double C = 2 * r2;
                    double D = Math.Abs(C * leader.Position[i] - wolf.Position[i]);
                    sum += leader.Position[i] - A * D;
                }

                newPosition[i] = sum / leaders.Count;

                // 边界处理
                newPosition[i] = Math.Max(newPosition[i], bounds.LowerBounds[i]);
                newPosition[i] = Math.Min(newPosition[i], bounds.UpperBounds[i]);
            }

            return newPosition;
        }

        // 检查支配关系
        private bool Dominates(double[] obj1, double[] obj2)
        {
            bool betterInAtLeastOne = false;

            for (int i = 0; i < obj1.Length; i++)
            {
                if (obj1[i] > obj2[i]) // 假设是最小化问题
                    return false;

                if (obj1[i] < obj2[i])
                    betterInAtLeastOne = true;
            }

            return betterInAtLeastOne;
        }

        // 综合评价Pareto解
        private List<EvaluatedSolution> EvaluateParetoSolutions(
            List<ParetoSolution> paretoFront,
            TargetAccuracyParameters target)
        {
            var evaluatedSolutions = new List<EvaluatedSolution>();

            if (paretoFront.Count == 0)
                return evaluatedSolutions;

            // 生成权重组合
            var weightCombinations = GenerateWeightCombinations();

            // 对每个权重组合计算综合评价值
            for (int w = 0; w < weightCombinations.Count; w++)
            {
                var weights = weightCombinations[w];
                var scores = CalculateTopsisScores(paretoFront, weights);

                for (int i = 0; i < paretoFront.Count; i++)
                {
                    evaluatedSolutions.Add(new EvaluatedSolution
                    {
                        Solution = paretoFront[i],
                        WeightCombination = weights,
                        TopsisScore = scores[i],
                        WeightIndex = w
                    });
                }
            }

            return evaluatedSolutions;
        }

        // 生成权重组合
        private List<double[]> GenerateWeightCombinations()
        {
            var combinations = new List<double[]>();

            for (double costWeight = 0; costWeight <= 1; costWeight += 0.1)
            {
                double remaining = 1 - costWeight;

                foreach (double posWeight in new[] { 0, 0.25, 0.5, 0.75, 1 })
                {
                    double actualPosWeight = posWeight * remaining;
                    double angleWeight = remaining - actualPosWeight;

                    if (angleWeight >= 0)
                    {
                        combinations.Add(new double[] { actualPosWeight, angleWeight, costWeight });
                    }
                }
            }

            return combinations;
        }

        // 计算TOPSIS评分
        private double[] CalculateTopsisScores(List<ParetoSolution> solutions, double[] weights)
        {
            int n = solutions.Count;
            int m = weights.Length;

            // 构建决策矩阵
            var decisionMatrix = new double[n, m];
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < m; j++)
                {
                    decisionMatrix[i, j] = solutions[i].Objectives[j];
                }
            }

            // 规范化
            var normalized = new double[n, m];
            for (int j = 0; j < m; j++)
            {
                double sumSquares = 0;
                for (int i = 0; i < n; i++)
                {
                    sumSquares += decisionMatrix[i, j] * decisionMatrix[i, j];
                }

                double norm = Math.Sqrt(sumSquares);
                if (norm > 0)
                {
                    for (int i = 0; i < n; i++)
                    {
                        normalized[i, j] = decisionMatrix[i, j] / norm;
                    }
                }
            }

            // 加权
            var weighted = new double[n, m];
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < m; j++)
                {
                    weighted[i, j] = normalized[i, j] * weights[j];
                }
            }

            // 计算理想解和负理想解
            var idealSolution = new double[m];
            var negativeIdealSolution = new double[m];

            for (int j = 0; j < m; j++)
            {
                idealSolution[j] = weighted[0, j];
                negativeIdealSolution[j] = weighted[0, j];

                for (int i = 1; i < n; i++)
                {
                    idealSolution[j] = Math.Min(idealSolution[j], weighted[i, j]);
                    negativeIdealSolution[j] = Math.Max(negativeIdealSolution[j], weighted[i, j]);
                }
            }

            // 计算距离
            var distancesToIdeal = new double[n];
            var distancesToNegative = new double[n];

            for (int i = 0; i < n; i++)
            {
                double sumIdeal = 0;
                double sumNegative = 0;

                for (int j = 0; j < m; j++)
                {
                    sumIdeal += Math.Pow(weighted[i, j] - idealSolution[j], 2);
                    sumNegative += Math.Pow(weighted[i, j] - negativeIdealSolution[j], 2);
                }

                distancesToIdeal[i] = Math.Sqrt(sumIdeal);
                distancesToNegative[i] = Math.Sqrt(sumNegative);
            }

            // 计算综合评价值
            var scores = new double[n];
            for (int i = 0; i < n; i++)
            {
                double denominator = distancesToIdeal[i] + distancesToNegative[i];
                if (denominator > 0)
                {
                    scores[i] = distancesToNegative[i] / denominator;
                }
                else
                {
                    scores[i] = 0;
                }
            }

            return scores;
        }

        // 选择最优解
        private List<BestSolution> SelectBestSolutions(List<EvaluatedSolution> evaluated)
        {
            var bestSolutions = new List<BestSolution>();

            // 按权重组合分组
            var groups = evaluated.GroupBy(e => e.WeightIndex);

            foreach (var group in groups)
            {
                var bestInGroup = group.OrderByDescending(e => e.TopsisScore).FirstOrDefault();
                if (bestInGroup != null)
                {
                    bestSolutions.Add(new BestSolution
                    {
                        Solution = bestInGroup.Solution,
                        WeightCombination = bestInGroup.WeightCombination,
                        TopsisScore = bestInGroup.TopsisScore,
                        WeightIndex = bestInGroup.WeightIndex
                    });
                }
            }

            return bestSolutions.OrderByDescending(b => b.TopsisScore).ToList();
        }

        // 更新Pareto解UI显示
        private void UpdateParetoSolutionsUI(List<ParetoSolution> paretoFront, List<BestSolution> bestSolutions)
        {
            ParetoSolutions.Clear();

            // 显示最佳的几个解
            foreach (var best in bestSolutions.Take(10))
            {
                ParetoSolutions.Add(new ParetoSolutionViewModel
                {
                    Index = ParetoSolutions.Count + 1,
                    PositionAccuracy = best.Solution.Objectives[0],
                    AngleAccuracy = best.Solution.Objectives[1],
                    Cost = best.Solution.Objectives[2],
                    TopsisScore = best.TopsisScore,
                    WeightDescription = $"(位置:{best.WeightCombination[0].ToString("F2")}, 角度:{best.WeightCombination[1].ToString("F2")}, 成本:{best.WeightCombination[2].ToString("F2")})"
                });
            }
        }

        // 应用精度分配方案
        private void ApplyPrecisionAllocation(ParetoSolution solution)
        {
            try
            {
                // X轴
                XAxis.SetInputParameter("DxX", solution.Position[0]);
                XAxis.SetInputParameter("DyX", solution.Position[1]);
                XAxis.SetInputParameter("DzX", solution.Position[2]);
                XAxis.SetInputParameter("ExX", solution.Position[3]);
                XAxis.SetInputParameter("EyX", solution.Position[4]);
                XAxis.SetInputParameter("EzX", solution.Position[5]);

                // Y轴
                YAxis.SetInputParameter("DxY", solution.Position[6]);
                YAxis.SetInputParameter("DyY", solution.Position[7]);
                YAxis.SetInputParameter("DzY", solution.Position[8]);
                YAxis.SetInputParameter("ExY", solution.Position[9]);
                YAxis.SetInputParameter("EyY", solution.Position[10]);
                YAxis.SetInputParameter("EzY", solution.Position[11]);

                // Z轴
                ZAxis.SetInputParameter("DxZ", solution.Position[12]);
                ZAxis.SetInputParameter("DyZ", solution.Position[13]);
                ZAxis.SetInputParameter("DzZ", solution.Position[14]);
                ZAxis.SetInputParameter("ExZ", solution.Position[15]);
                ZAxis.SetInputParameter("EyZ", solution.Position[16]);
                ZAxis.SetInputParameter("EzZ", solution.Position[17]);

                // A轴
                AAxis.SetInputParameter("DxA", solution.Position[18]);
                AAxis.SetInputParameter("DyA", solution.Position[19]);
                AAxis.SetInputParameter("DzA", solution.Position[20]);
                AAxis.SetInputParameter("ExA", solution.Position[21]);
                AAxis.SetInputParameter("EyA", solution.Position[22]);
                AAxis.SetInputParameter("EzA", solution.Position[23]);

                // C轴
                CAxis.SetInputParameter("DxC", solution.Position[24]);
                CAxis.SetInputParameter("DyC", solution.Position[25]);
                CAxis.SetInputParameter("DzC", solution.Position[26]);
                CAxis.SetInputParameter("ExC", solution.Position[27]);
                CAxis.SetInputParameter("EyC", solution.Position[28]);
                CAxis.SetInputParameter("EzC", solution.Position[29]);

                // 重新计算误差
                //CalculateAllErrors(null);

                MessageBox.Show("精度分配方案已应用！", "成功",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"应用精度分配方案时出错: {ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // 辅助类和结构定义
        public class TargetAccuracyParameters
        {
            public double MaxPositionAccuracy { get; set; } = 0.01;
            public double MaxAngleAccuracy { get; set; } = 0.0001;
            public double MaxCost { get; set; } = 10000;
            public int GearAccuracyGrade { get; set; } = 5;
            public double TargetPitchError { get; set; } = 8.0;
        }

        public class FuzzyCostCoefficients
        {
            public double A { get; set; }
            public double B { get; set; }
            public double C { get; set; }
            public double D { get; set; }
            public double MXY { get; set; }
            public double MZX { get; set; }
            public double MZY { get; set; }
            public double MYA { get; set; }
            public double MZA { get; set; }
            public double MXC { get; set; }
            public double MYC { get; set; }
        }

        public class VariableBounds
        {
            public double[] LowerBounds { get; set; }
            public double[] UpperBounds { get; set; }
        }

        public class Wolf
        {
            public double[] Position { get; set; }
            public double[] Objectives { get; set; }
        }

        public class ParetoSolution
        {
            public double[] Position { get; set; }
            public double[] Objectives { get; set; }
        }

        public class EvaluatedSolution
        {
            public ParetoSolution Solution { get; set; }
            public double[] WeightCombination { get; set; }
            public double TopsisScore { get; set; }
            public int WeightIndex { get; set; }
        }

        public class BestSolution
        {
            public ParetoSolution Solution { get; set; }
            public double[] WeightCombination { get; set; }
            public double TopsisScore { get; set; }
            public int WeightIndex { get; set; }
        }

        public class MultiObjectiveOptimizationResult
        {
            public List<ParetoSolution> ParetoFront { get; set; }
            public List<ParetoSolution> BestSolutions { get; set; }
        }

        public class ParetoSolutionViewModel
        {
            public int Index { get; set; }
            public double PositionAccuracy { get; set; }
            public double AngleAccuracy { get; set; }
            public double Cost { get; set; }
            public double TopsisScore { get; set; }
            public string WeightDescription { get; set; }
        }

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    // AxisDataViewModel 类保持不变
    public class AxisDataViewModel : INotifyPropertyChanged
    {
        public string AxisName { get; set; }

        private Dictionary<string, double> _inputParameters = new Dictionary<string, double>();
        private AxisErrorsViewModel _outputErrors = new AxisErrorsViewModel();

        public event PropertyChangedEventHandler PropertyChanged;

        public AxisDataViewModel(string name)
        {
            AxisName = name;
        }

        public void InitializeDefaultParameters()
        {
            _inputParameters.Clear();
            var random = new Random();

            if (AxisName == "AЦб")
            {
                // t参数 - 显示在界面上
                SetInputParameter("t1_A", 0.01);
                SetInputParameter("t2_A", 0.02);
                SetInputParameter("t3_A", 0.01);
                SetInputParameter("t4_A", 0.005);
                SetInputParameter("t5_A", 0.003);
                SetInputParameter("t6_A", 0.01);
                SetInputParameter("t7_A", 0.02);

                // k参数 - -1到1的随机数，不显示
                for (int i = 1; i <= 12; i++)
                {
                    SetInputParameter($"k{i}_A", random.NextDouble() * 2 - 1);
                }

                // 目标齿轮参数
                SetInputParameter("model", 5);
                SetInputParameter("teethNumber", 20);
                SetInputParameter("profileShiftCoefficient", 0);
                SetInputParameter("gearType", 1);
                SetInputParameter("faceWidth", 50);
                SetInputParameter("helixAngle", 18);
                SetInputParameter("normalPressureAngle", 20);
                SetInputParameter("addendumCoefficient", 1);
                SetInputParameter("clearanceCoefficient", 0.25);
                // 几何参数
                SetInputParameter("A_angle", 0.0);
                SetInputParameter("longth_motor_y", 500);
                SetInputParameter("width_motor_z", 500);
                SetInputParameter("L_Adriveaix", 500);
                SetInputParameter("R_Aaix", 400);
                SetInputParameter("height_horizontal_plate", 500);
                SetInputParameter("diameter_horizontal_plate", 500);
            }
            else if (AxisName == "CЦб")
            {
                // t参数
                for (int i = 1; i <= 9; i++)
                {
                    SetInputParameter($"t{i}_C", 0.01);
                }

                // k参数 - -1到1的随机数
                for (int i = 1; i <= 16; i++)
                {
                    SetInputParameter($"k{i}_C", random.NextDouble() * 2 - 1);
                }

                // 几何参数
                SetInputParameter("C_angle", 0.0);
                SetInputParameter("longth_bed_x", 2860);
                SetInputParameter("width_bed_y", 1500);
                SetInputParameter("longth_WM_x", 1000);
                SetInputParameter("width_WM_y", 500);
                SetInputParameter("height_axisplatform", 40);
                SetInputParameter("R_Caix", 200);
                SetInputParameter("L_Caix", 500);
                SetInputParameter("height_workplatform", 40);
                SetInputParameter("diameter_workplatform", 300);
            }
            else if (AxisName == "XЦб")
            {
                // t参数
                for (int i = 1; i <= 23; i++)
                {
                    SetInputParameter($"t{i}_X", 0.01);
                }

                // k参数 - -1到1的随机数
                for (int i = 1; i <= 34; i++)
                {
                    SetInputParameter($"k{i}_X", random.NextDouble() * 2 - 1);
                }

                // 几何参数
                SetInputParameter("longth_guiderail_x", 1425);
                SetInputParameter("width_guiderail_y", 115);
                SetInputParameter("h_guide", 101.5);
                SetInputParameter("d_guide", 624);
                SetInputParameter("slider_height", 24.5);
                SetInputParameter("slider_longth_x", 210);
                SetInputParameter("slider_longth_y", 138);
                SetInputParameter("d_sliders", 433);
                SetInputParameter("P_X", 10);
                SetInputParameter("screw_length", 1000);
                SetInputParameter("X_position", 0);
            }
            else if (AxisName == "YЦб")
            {
                // t参数
                for (int i = 1; i <= 22; i++)
                {
                    SetInputParameter($"t{i}_Y", 0.01);
                }

                // k参数 - -1到1的随机数
                for (int i = 1; i <= 33; i++)
                {
                    SetInputParameter($"k{i}_Y", random.NextDouble() * 2 - 1);
                }

                // 几何参数
                SetInputParameter("longth_guiderail_y_Carriage", 1116);
                SetInputParameter("width_guiderail_z_Carriage", 72);
                SetInputParameter("h_guide_VP", 63.1);
                SetInputParameter("d_guide_VP", 256);
                SetInputParameter("d_sliders_VP", 433);
                SetInputParameter("slider_height_VP", 39.1);
                SetInputParameter("slider_longth_y_VP", 210);
                SetInputParameter("slider_longth_z_VP", 72);
                SetInputParameter("P_Y", 10);
                SetInputParameter("screw_length_VP", 1000);
                SetInputParameter("Y_position", 0);
            }
            else if (AxisName == "ZЦб")
            {
                // t参数
                for (int i = 1; i <= 22; i++)
                {
                    SetInputParameter($"t{i}_Z", 0.01);
                }

                // k参数 - -1到1的随机数
                for (int i = 1; i <= 33; i++)
                {
                    SetInputParameter($"k{i}_Z", random.NextDouble() * 2 - 1);
                }

                // 几何参数
                SetInputParameter("longth_guiderail_z_pillar", 1316);
                SetInputParameter("width_guiderail_y_pillar", 53);
                SetInputParameter("h_guide_pillar", 38.85);
                SetInputParameter("d_guide_pillar", 688.5);
                SetInputParameter("d_sliders_pillar", 433);
                SetInputParameter("slider_height_pillar", 24.5);
                SetInputParameter("slider_longth_z_pillar", 210);
                SetInputParameter("slider_longth_y_pillar", 138);
                SetInputParameter("P_Z", 10);
                SetInputParameter("screw_length_pillar", 1000);
                SetInputParameter("Z_position", 0);
            }
        }

        // 只显示t参数的属性（不显示k参数）
        public Dictionary<string, double> DisplayParameters
        {
            get
            {
                return _inputParameters
                    .Where(kvp => !kvp.Key.StartsWith("k")) // 过滤掉k参数
                    .ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
            }
        }

        // 获取所有参数（包括k参数）
        public Dictionary<string, double> AllParameters => _inputParameters;

        public AxisErrorsViewModel OutputErrors
        {
            get => _outputErrors;
            set
            {
                _outputErrors = value;
                OnPropertyChanged();
            }
        }

        public void SetInputParameter(string key, double value)
        {
            _inputParameters[key] = value;

            // 如果是t参数，更新显示
            if (!key.StartsWith("k"))
            {
                OnPropertyChanged(nameof(DisplayParameters));
            }
        }

        public double GetInputParameter(string key)
        {
            return _inputParameters.ContainsKey(key) ? _inputParameters[key] : 0.0;
        }

        // 批量设置参数
        public void SetParameters(Dictionary<string, double> parameters)
        {
            foreach (var param in parameters)
            {
                SetInputParameter(param.Key, param.Value);
            }
        }

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class AxisErrorsViewModel : INotifyPropertyChanged
    {
        private double _ex;
        private double _ey;
        private double _ez;
        private double _dx;
        private double _dy;
        private double _dz;

        public event PropertyChangedEventHandler PropertyChanged;

        public double Ex
        {
            get => _ex;
            set { _ex = value; OnPropertyChanged(); }
        }

        public double Ey
        {
            get => _ey;
            set { _ey = value; OnPropertyChanged(); }
        }

        public double Ez
        {
            get => _ez;
            set { _ez = value; OnPropertyChanged(); }
        }

        public double Dx
        {
            get => _dx;
            set { _dx = value; OnPropertyChanged(); }
        }

        public double Dy
        {
            get => _dy;
            set { _dy = value; OnPropertyChanged(); }
        }

        public double Dz
        {
            get => _dz;
            set { _dz = value; OnPropertyChanged(); }
        }

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    // 对话框类
    public class TargetAccuracyDialog
    {
        public bool ShowDialog()
        {
            // 这里需要实现实际对话框逻辑
            // 简单起见，返回true表示用户确认
            return true;
        }

        public AccuracyProjectViewModel.TargetAccuracyParameters TargetParameters
        {
            get
            {
                // 返回默认参数或从对话框获取的参数
                return new AccuracyProjectViewModel.TargetAccuracyParameters();
            }
        }
    }

    public class OptimizationResultDialog
    {
        private List<AccuracyProjectViewModel.BestSolution> _bestSolutions;

        public OptimizationResultDialog(List<AccuracyProjectViewModel.BestSolution> bestSolutions)
        {
            _bestSolutions = bestSolutions;
        }

        public bool ShowDialog()
        {
            // 这里需要实现显示优化结果的对话框
            // 简单起见，选择第一个解
            SelectedSolution = _bestSolutions.FirstOrDefault()?.Solution;
            return SelectedSolution != null;
        }

        public AccuracyProjectViewModel.ParetoSolution SelectedSolution { get; set; }
    }
}