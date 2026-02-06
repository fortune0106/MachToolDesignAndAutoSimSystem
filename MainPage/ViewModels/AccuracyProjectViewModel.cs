using MainPage.Models;
using MathNet.Numerics.LinearAlgebra;
using MonteCarloSimulation;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;

namespace MainPage.ViewModels
{
    public class AccuracyProjectViewModel : INotifyPropertyChanged
    {
        private AxisDataViewModel _aAxis = new AxisDataViewModel("AЦб");
        private AxisDataViewModel _cAxis = new AxisDataViewModel("CЦб");
        private AxisDataViewModel _xAxis = new AxisDataViewModel("XЦб");
        private AxisDataViewModel _yAxis = new AxisDataViewModel("YЦб");
        private AxisDataViewModel _zAxis = new AxisDataViewModel("ZЦб");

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
            // 检查是否有必要的输入参数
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

                var dialog = new BatchSettingDialog($"批量设置{axis}轴{type[0]}参数", count, type[0].ToString());
                if (dialog.ShowDialog() == true)
                {
                    string prefix = type[0].ToString();
                    for (int i = 1; i <= count; i++)
                    {
                        axisData.SetInputParameter($"{prefix}{i}_{axis}", dialog.GetValue(i - 1));
                    }
                }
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
                //综合
                GearParameters gearParameters = new GearParameters() {
                    GearAccuracyGrade = 5,
                    Module = 2.5,
                    TeethNumber = 25,
                    TargetPitchError = 8.0,
                    XAxisRepeat = 3.0,
                    CAxisAccuracy = 8.0
                };
                MachineErrors machineErrors = new MachineErrors() { 
                    ExA = AAxis.OutputErrors.Ex,
                    EyA= AAxis.OutputErrors.Ey,
                    EzA= AAxis.OutputErrors.Ez,
                    DxA= AAxis.OutputErrors.Dx,
                    DyA= AAxis.OutputErrors.Dy,
                    DzA= AAxis.OutputErrors.Dz,

                    ExC= CAxis.OutputErrors.Ex,
                    EyC= CAxis.OutputErrors.Ey,
                    EzC= CAxis.OutputErrors.Ez,
                    DxC= CAxis.OutputErrors.Dx,
                    DyC= CAxis.OutputErrors.Dy,
                    DzC= CAxis.OutputErrors.Dz,

                    ExX=XAxis.OutputErrors.Ex,
                    EyX=XAxis.OutputErrors.Ey,
                    EzX=XAxis.OutputErrors.Ez,
                    DxX=XAxis.OutputErrors.Dx,
                    DyX=XAxis.OutputErrors.Dy,
                    DzX=XAxis.OutputErrors.Dz,

                    ExY=YAxis.OutputErrors.Ex,
                    EyY=YAxis.OutputErrors.Ey,
                    EzY=YAxis.OutputErrors.Ez,
                    DxY=YAxis.OutputErrors.Dx,
                    DyY=YAxis.OutputErrors.Dy,
                    DzY=YAxis.OutputErrors.Dz,

                    ExZ=ZAxis.OutputErrors.Ex,
                    EyZ=ZAxis.OutputErrors.Ey,
                    EzZ=ZAxis.OutputErrors.Ez,
                    DxZ=ZAxis.OutputErrors.Dx,
                    DyZ=ZAxis.OutputErrors.Dy,
                    DzZ=ZAxis.OutputErrors.Dz
                };
                var viewModel = new AccuracyAllocationPageViewModel();
                string Result=viewModel.ForwardAnalysis(gearParameters, machineErrors);
                //MessageBox.Show(Result, "正向预测",
                //    MessageBoxButton.OK, MessageBoxImage.Information);

            }
            catch (Exception ex)
            {
                MessageBox.Show($"正向预测时出错: {ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool CanReverseAllocation(object parameter)
        {
            return true;
        }

        private void ReverseAllocation(object parameter)
        {
            try
            {
                var openDialog = new Microsoft.Win32.OpenFileDialog
                {
                    Filter = "精度分配文件 (*.acc)|*.acc|所有文件 (*.*)|*.*",
                    DefaultExt = ".acc"
                };

                if (openDialog.ShowDialog() == true)
                {
                    // 这里实现加载配置的逻辑
                    LoadConfiguration(openDialog.FileName);
                    MessageBox.Show($"配置已从: {openDialog.FileName} 加载", "加载成功",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"加载配置时出错: {ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SaveConfiguration(string filePath)
        {
            try
            {
                // 这里实现保存逻辑，保存所有轴的数据
                // 可以使用JSON序列化或自定义格式
                var config = new ProjectConfiguration
                {
                    AAxisParameters = AAxis.AllParameters,
                    CAxisParameters = CAxis.AllParameters,
                    XAxisParameters = XAxis.AllParameters,
                    YAxisParameters = YAxis.AllParameters,
                    ZAxisParameters = ZAxis.AllParameters,
                    AAxisErrors = AAxis.OutputErrors,
                    CAxisErrors = CAxis.OutputErrors,
                    XAxisErrors = XAxis.OutputErrors,
                    YAxisErrors = YAxis.OutputErrors,
                    ZAxisErrors = ZAxis.OutputErrors
                };

                // 序列化到文件
                // System.IO.File.WriteAllText(filePath, JsonConvert.SerializeObject(config, Formatting.Indented));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"保存配置文件时出错: {ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadConfiguration(string filePath)
        {
            try
            {
                // 这里实现加载逻辑，从文件反序列化
                // var json = System.IO.File.ReadAllText(filePath);
                // var config = JsonConvert.DeserializeObject<ProjectConfiguration>(json);

                // 更新ViewModel
                // AAxis.SetParameters(config.AAxisParameters);
                // CAxis.SetParameters(config.CAxisParameters);
                // XAxis.SetParameters(config.XAxisParameters);
                // YAxis.SetParameters(config.YAxisParameters);
                // ZAxis.SetParameters(config.ZAxisParameters);

                // AAxis.OutputErrors = config.AAxisErrors;
                // CAxis.OutputErrors = config.CAxisErrors;
                // XAxis.OutputErrors = config.XAxisErrors;
                // YAxis.OutputErrors = config.YAxisErrors;
                // ZAxis.OutputErrors = config.ZAxisErrors;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"加载配置文件时出错: {ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // 配置类用于序列化
        private class ProjectConfiguration
        {
            public Dictionary<string, double> AAxisParameters { get; set; }
            public Dictionary<string, double> CAxisParameters { get; set; }
            public Dictionary<string, double> XAxisParameters { get; set; }
            public Dictionary<string, double> YAxisParameters { get; set; }
            public Dictionary<string, double> ZAxisParameters { get; set; }
            public AxisErrorsViewModel AAxisErrors { get; set; }
            public AxisErrorsViewModel CAxisErrors { get; set; }
            public AxisErrorsViewModel XAxisErrors { get; set; }
            public AxisErrorsViewModel YAxisErrors { get; set; }
            public AxisErrorsViewModel ZAxisErrors { get; set; }
        }

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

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
}