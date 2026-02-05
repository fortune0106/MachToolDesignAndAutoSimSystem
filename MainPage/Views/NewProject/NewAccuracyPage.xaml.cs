using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using MainPage.Models;
using MathNet.Numerics.LinearAlgebra;

namespace MainPage.Views
{
    public partial class NewAccuracyPage : Page
    {
        public string FilePath { get; set; }
        public AccuracyProjectData ProjectData { get; set; }

        public NewAccuracyPage()
        {
            InitializeComponent();
            ProjectData = new AccuracyProjectData();
            DataContext = ProjectData;
        }

        private void CalculateAllErrors_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 计算A轴误差
                CalculateAAxisError();

                // 计算C轴误差
                CalculateCAxisError();

                // 计算X轴误差
                CalculateXAxisError();

                // 计算Y轴误差
                CalculateYAxisError();

                // 计算Z轴误差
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
                var axisData = (DataContext as AccuracyProjectData_new)?.AAxis;
                if (axisData == null) return;

                // 创建A轴参数
                var aParams = new A_AxisErrorModel.AParameters
                {
                    t1_A = axisData.GetInputParameter("t1_A"),
                    t2_A = axisData.GetInputParameter("t2_A"),
                    t3_A = axisData.GetInputParameter("t3_A"),
                    t4_A = axisData.GetInputParameter("t4_A"),
                    t5_A = axisData.GetInputParameter("t5_A"),
                    t6_A = axisData.GetInputParameter("t6_A"),
                    t7_A = axisData.GetInputParameter("t7_A"),
                    k1_A = axisData.GetInputParameter("k1_A"),
                    k2_A = axisData.GetInputParameter("k2_A"),
                    k3_A = axisData.GetInputParameter("k3_A"),
                    k4_A = axisData.GetInputParameter("k4_A"),
                    k5_A = axisData.GetInputParameter("k5_A"),
                    k6_A = axisData.GetInputParameter("k6_A"),
                    k7_A = axisData.GetInputParameter("k7_A"),
                    k8_A = axisData.GetInputParameter("k8_A"),
                    k9_A = axisData.GetInputParameter("k9_A"),
                    k10_A = axisData.GetInputParameter("k10_A"),
                    k11_A = axisData.GetInputParameter("k11_A"),
                    k12_A = axisData.GetInputParameter("k12_A"),
                    A_angle = axisData.GetInputParameter("A_angle"),
                    longth_motor_y = axisData.GetInputParameter("longth_motor_y"),
                    width_motor_z = axisData.GetInputParameter("width_motor_z"),
                    L_Adriveaix = axisData.GetInputParameter("L_Adriveaix"),
                    R_Aaix = axisData.GetInputParameter("R_Aaix"),
                    height_horizontal_plate = axisData.GetInputParameter("height_horizontal_plate"),
                    diameter_horizontal_plate = axisData.GetInputParameter("diameter_horizontal_plate")
                };

                // 创建模型并计算
                var model = new A_AxisErrorModel(aParams);
                var errors = model.CalculateAErrors();

                // 更新输出
                axisData.OutputErrors.Dx = errors.DxA;
                axisData.OutputErrors.Dy = errors.DyA;
                axisData.OutputErrors.Dz = errors.DzA;
                axisData.OutputErrors.Ex = errors.ExA;
                axisData.OutputErrors.Ey = errors.EyA;
                axisData.OutputErrors.Ez = errors.EzA;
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
                var axisData = (DataContext as AccuracyProjectData_new)?.CAxis;
                if (axisData == null) return;

                // 创建C轴参数
                var cParams = new C_AxisErrorModel.CParameters
                {
                    t1_C = axisData.GetInputParameter("t1_C"),
                    t2_C = axisData.GetInputParameter("t2_C"),
                    t3_C = axisData.GetInputParameter("t3_C"),
                    t4_C = axisData.GetInputParameter("t4_C"),
                    t5_C = axisData.GetInputParameter("t5_C"),
                    t6_C = axisData.GetInputParameter("t6_C"),
                    t7_C = axisData.GetInputParameter("t7_C"),
                    t8_C = axisData.GetInputParameter("t8_C"),
                    t9_C = axisData.GetInputParameter("t9_C"),
                    k1_C = axisData.GetInputParameter("k1_C"),
                    k2_C = axisData.GetInputParameter("k2_C"),
                    k3_C = axisData.GetInputParameter("k3_C"),
                    k4_C = axisData.GetInputParameter("k4_C"),
                    k5_C = axisData.GetInputParameter("k5_C"),
                    k6_C = axisData.GetInputParameter("k6_C"),
                    k7_C = axisData.GetInputParameter("k7_C"),
                    k8_C = axisData.GetInputParameter("k8_C"),
                    k9_C = axisData.GetInputParameter("k9_C"),
                    k10_C = axisData.GetInputParameter("k10_C"),
                    k11_C = axisData.GetInputParameter("k11_C"),
                    k12_C = axisData.GetInputParameter("k12_C"),
                    k13_C = axisData.GetInputParameter("k13_C"),
                    k14_C = axisData.GetInputParameter("k14_C"),
                    k15_C = axisData.GetInputParameter("k15_C"),
                    k16_C = axisData.GetInputParameter("k16_C"),
                    C_angle = axisData.GetInputParameter("C_angle"),
                    longth_bed_x = axisData.GetInputParameter("longth_bed_x"),
                    width_bed_y = axisData.GetInputParameter("width_bed_y"),
                    longth_WM_x = axisData.GetInputParameter("longth_WM_x"),
                    width_WM_y = axisData.GetInputParameter("width_WM_y"),
                    height_axisplatform = axisData.GetInputParameter("height_axisplatform"),
                    R_Caix = axisData.GetInputParameter("R_Caix"),
                    L_Caix = axisData.GetInputParameter("L_Caix"),
                    height_workplatform = axisData.GetInputParameter("height_workplatform"),
                    diameter_workplatform = axisData.GetInputParameter("diameter_workplatform")
                };

                // 创建模型并计算
                var model = new C_AxisErrorModel(cParams);
                var errors = model.CalculateCErrors();

                // 更新输出
                axisData.OutputErrors.Dx = errors.DxC;
                axisData.OutputErrors.Dy = errors.DyC;
                axisData.OutputErrors.Dz = errors.DzC;
                axisData.OutputErrors.Ex = errors.ExC;
                axisData.OutputErrors.Ey = errors.EyC;
                axisData.OutputErrors.Ez = errors.EzC;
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
                var axisData = (DataContext as AccuracyProjectData_new)?.XAxis;
                if (axisData == null) return;

                // 创建X轴参数
                var xParams = new X_AxisErrorModel.XParameters
                {
                    t = new double[23],
                    k = new double[34],
                    longth_guiderail_x = axisData.GetInputParameter("longth_guiderail_x"),
                    width_guiderail_y = axisData.GetInputParameter("width_guiderail_y"),
                    h_guide = axisData.GetInputParameter("h_guide"),
                    d_guide = axisData.GetInputParameter("d_guide"),
                    slider_height = axisData.GetInputParameter("slider_height"),
                    slider_longth_x = axisData.GetInputParameter("slider_longth_x"),
                    slider_longth_y = axisData.GetInputParameter("slider_longth_y"),
                    d_sliders = axisData.GetInputParameter("d_sliders"),
                    P_X = axisData.GetInputParameter("P_X"),
                    screw_length = axisData.GetInputParameter("screw_length"),
                    X_position = axisData.GetInputParameter("X_position")
                };

                // 填充公差参数数组
                for (int i = 0; i < 23; i++)
                {
                    xParams.t[i] = axisData.GetInputParameter($"t{i + 1}_X");
                }
                for (int i = 0; i < 34; i++)
                {
                    xParams.k[i] = axisData.GetInputParameter($"k{i + 1}_X");
                }

                // 创建模型并计算
                var model = new X_AxisErrorModel(xParams);
                var errors = model.CalculateXErrors();

                // 更新输出
                axisData.OutputErrors.Dx = errors.DxX;
                axisData.OutputErrors.Dy = errors.DyX;
                axisData.OutputErrors.Dz = errors.DzX;
                axisData.OutputErrors.Ex = errors.ExX;
                axisData.OutputErrors.Ey = errors.EyX;
                axisData.OutputErrors.Ez = errors.EzX;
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
                var axisData = (DataContext as AccuracyProjectData_new)?.YAxis;
                if (axisData == null) return;

                // 创建Y轴参数
                var yParams = new Y_AxisErrorModel.YParameters
                {
                    t = new double[22],
                    k = new double[33],
                    longth_guiderail_y_Carriage = axisData.GetInputParameter("longth_guiderail_y_Carriage"),
                    width_guiderail_z_Carriage = axisData.GetInputParameter("width_guiderail_z_Carriage"),
                    h_guide_VP = axisData.GetInputParameter("h_guide_VP"),
                    d_guide_VP = axisData.GetInputParameter("d_guide_VP"),
                    d_sliders_VP = axisData.GetInputParameter("d_sliders_VP"),
                    slider_height_VP = axisData.GetInputParameter("slider_height_VP"),
                    slider_longth_y_VP = axisData.GetInputParameter("slider_longth_y_VP"),
                    slider_longth_z_VP = axisData.GetInputParameter("slider_longth_z_VP"),
                    P_Y = axisData.GetInputParameter("P_Y"),
                    screw_length_VP = axisData.GetInputParameter("screw_length_VP"),
                    Y_position = axisData.GetInputParameter("Y_position")
                };

                // 填充公差参数数组
                for (int i = 0; i < 22; i++)
                {
                    yParams.t[i] = axisData.GetInputParameter($"t{i + 1}_Y");
                }
                for (int i = 0; i < 33; i++)
                {
                    yParams.k[i] = axisData.GetInputParameter($"k{i + 1}_Y");
                }

                // 创建模型并计算
                var model = new Y_AxisErrorModel(yParams);
                var errors = model.CalculateYErrors();

                // 更新输出
                axisData.OutputErrors.Dx = errors.DxY;
                axisData.OutputErrors.Dy = errors.DyY;
                axisData.OutputErrors.Dz = errors.DzY;
                axisData.OutputErrors.Ex = errors.ExY;
                axisData.OutputErrors.Ey = errors.EyY;
                axisData.OutputErrors.Ez = errors.EzY;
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
                var axisData = (DataContext as AccuracyProjectData_new)?.ZAxis;
                if (axisData == null) return;

                // 创建Z轴参数
                var zParams = new Z_AxisErrorModel.ZParameters
                {
                    t = new double[22],
                    k = new double[33],
                    longth_guiderail_z_pillar = axisData.GetInputParameter("longth_guiderail_z_pillar"),
                    width_guiderail_y_pillar = axisData.GetInputParameter("width_guiderail_y_pillar"),
                    h_guide_pillar = axisData.GetInputParameter("h_guide_pillar"),
                    d_guide_pillar = axisData.GetInputParameter("d_guide_pillar"),
                    d_sliders_pillar = axisData.GetInputParameter("d_sliders_pillar"),
                    slider_height_pillar = axisData.GetInputParameter("slider_height_pillar"),
                    slider_longth_z_pillar = axisData.GetInputParameter("slider_longth_z_pillar"),
                    slider_longth_y_pillar = axisData.GetInputParameter("slider_longth_y_pillar"),
                    P_Z = axisData.GetInputParameter("P_Z"),
                    screw_length_pillar = axisData.GetInputParameter("screw_length_pillar"),
                    Z_position = axisData.GetInputParameter("Z_position")
                };

                // 填充公差参数数组
                for (int i = 0; i < 22; i++)
                {
                    zParams.t[i] = axisData.GetInputParameter($"t{i + 1}_Z");
                }
                for (int i = 0; i < 33; i++)
                {
                    zParams.k[i] = axisData.GetInputParameter($"k{i + 1}_Z");
                }

                // 创建模型并计算
                var model = new Z_AxisErrorModel(zParams);
                var errors = model.CalculateZErrors();

                // 更新输出
                axisData.OutputErrors.Dx = errors.DxZ;
                axisData.OutputErrors.Dy = errors.DyZ;
                axisData.OutputErrors.Dz = errors.DzZ;
                axisData.OutputErrors.Ex = errors.ExZ;
                axisData.OutputErrors.Ey = errors.EyZ;
                axisData.OutputErrors.Ez = errors.EzZ;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"计算Z轴误差时出错: {ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // 批量设置参数的方法
        private void BatchSetTX_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dialog = new BatchSettingDialog("批量设置X轴t参数", 23, "t");
                if (dialog.ShowDialog() == true)
                {
                    var axisData = (DataContext as AccuracyProjectData_new)?.XAxis;
                    if (axisData != null)
                    {
                        for (int i = 1; i <= 23; i++)
                        {
                            axisData.SetInputParameter($"t{i}_X", dialog.GetValue(i - 1));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"批量设置参数时出错: {ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BatchSetKX_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dialog = new BatchSettingDialog("批量设置X轴k参数", 34, "k");
                if (dialog.ShowDialog() == true)
                {
                    var axisData = (DataContext as AccuracyProjectData_new)?.XAxis;
                    if (axisData != null)
                    {
                        for (int i = 1; i <= 34; i++)
                        {
                            axisData.SetInputParameter($"k{i}_X", dialog.GetValue(i - 1));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"批量设置参数时出错: {ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BatchSetTY_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dialog = new BatchSettingDialog("批量设置Y轴t参数", 22, "t");
                if (dialog.ShowDialog() == true)
                {
                    var axisData = (DataContext as AccuracyProjectData_new)?.YAxis;
                    if (axisData != null)
                    {
                        for (int i = 1; i <= 22; i++)
                        {
                            axisData.SetInputParameter($"t{i}_Y", dialog.GetValue(i - 1));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"批量设置参数时出错: {ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BatchSetKY_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dialog = new BatchSettingDialog("批量设置Y轴k参数", 33, "k");
                if (dialog.ShowDialog() == true)
                {
                    var axisData = (DataContext as AccuracyProjectData_new)?.YAxis;
                    if (axisData != null)
                    {
                        for (int i = 1; i <= 33; i++)
                        {
                            axisData.SetInputParameter($"k{i}_Y", dialog.GetValue(i - 1));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"批量设置参数时出错: {ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BatchSetTZ_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dialog = new BatchSettingDialog("批量设置Z轴t参数", 22, "t");
                if (dialog.ShowDialog() == true)
                {
                    var axisData = (DataContext as AccuracyProjectData_new)?.ZAxis;
                    if (axisData != null)
                    {
                        for (int i = 1; i <= 22; i++)
                        {
                            axisData.SetInputParameter($"t{i}_Z", dialog.GetValue(i - 1));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"批量设置参数时出错: {ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BatchSetKZ_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dialog = new BatchSettingDialog("批量设置Z轴k参数", 33, "k");
                if (dialog.ShowDialog() == true)
                {
                    var axisData = (DataContext as AccuracyProjectData_new)?.ZAxis;
                    if (axisData != null)
                    {
                        for (int i = 1; i <= 33; i++)
                        {
                            axisData.SetInputParameter($"k{i}_Z", dialog.GetValue(i - 1));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"批量设置参数时出错: {ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // 底部按钮事件处理
        private void IsForward_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                //var saveDialog = new Microsoft.Win32.SaveFileDialog
                //{
                //    Filter = "精度配置文件 (*.acc)|*.acc|所有文件 (*.*)|*.*",
                //    DefaultExt = ".acc",
                //    FileName = "精度配置"
                //};

                //if (saveDialog.ShowDialog() == true)
                //{
                //    // 这里实现保存配置的逻辑
                //    MessageBox.Show($"配置已保存到: {saveDialog.FileName}", "保存成功",
                //        MessageBoxButton.OK, MessageBoxImage.Information);
                //}
            }
            catch (Exception ex)
            {
                MessageBox.Show($"保存配置时出错: {ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void IsReverse_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                //var openDialog = new Microsoft.Win32.OpenFileDialog
                //{
                //    Filter = "精度配置文件 (*.acc)|*.acc|所有文件 (*.*)|*.*",
                //    DefaultExt = ".acc"
                //};

                //if (openDialog.ShowDialog() == true)
                //{
                //    // 这里实现加载配置的逻辑
                //    MessageBox.Show($"配置已从: {openDialog.FileName} 加载", "加载成功",
                //        MessageBoxButton.OK, MessageBoxImage.Information);
                //}
            }
            catch (Exception ex)
            {
                MessageBox.Show($"加载配置时出错: {ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        
    }

    // 精度项目数据类（用作视图模型）
    public class AccuracyProjectData_new : INotifyPropertyChanged
    {
        private AxisData _aAxis = new AxisData("A轴");
        private AxisData _cAxis = new AxisData("C轴");
        private AxisData _xAxis = new AxisData("X轴");
        private AxisData _yAxis = new AxisData("Y轴");
        private AxisData _zAxis = new AxisData("Z轴");

        public event PropertyChangedEventHandler PropertyChanged;

        public AxisData AAxis
        {
            get => _aAxis;
            set { _aAxis = value; OnPropertyChanged(); }
        }

        public AxisData CAxis
        {
            get => _cAxis;
            set { _cAxis = value; OnPropertyChanged(); }
        }

        public AxisData XAxis
        {
            get => _xAxis;
            set { _xAxis = value; OnPropertyChanged(); }
        }

        public AxisData YAxis
        {
            get => _yAxis;
            set { _yAxis = value; OnPropertyChanged(); }
        }

        public AxisData ZAxis
        {
            get => _zAxis;
            set { _zAxis = value; OnPropertyChanged(); }
        }

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    // 单轴数据类
    public class AxisData : INotifyPropertyChanged
    {
        public string AxisName { get; set; }

        // 输入参数
        private Dictionary<string, double> _inputParameters = new Dictionary<string, double>();

        // 输出误差
        private AxisErrors _outputErrors = new AxisErrors();

        public event PropertyChangedEventHandler PropertyChanged;

        public AxisData(string name)
        {
            AxisName = name;
            InitializeDefaultParameters();
        }

        private void InitializeDefaultParameters()
        {
            // A轴默认参数
            if (AxisName == "A轴")
            {
                SetInputParameter("t1_A", 0.01);
                SetInputParameter("t2_A", 0.02);
                SetInputParameter("t3_A", 0.01);
                SetInputParameter("t4_A", 0.005);
                SetInputParameter("t5_A", 0.003);
                SetInputParameter("t6_A", 0.01);
                SetInputParameter("t7_A", 0.02);
                SetInputParameter("k1_A", 1.0);
                SetInputParameter("k2_A", 1.0);
                SetInputParameter("k3_A", 1.0);
                SetInputParameter("k4_A", 1.0);
                SetInputParameter("k5_A", 1.0);
                SetInputParameter("k6_A", 1.0);
                SetInputParameter("k7_A", 1.0);
                SetInputParameter("k8_A", 1.0);
                SetInputParameter("k9_A", 1.0);
                SetInputParameter("k10_A", 1.0);
                SetInputParameter("k11_A", 1.0);
                SetInputParameter("k12_A", 1.0);
                SetInputParameter("A_angle", 0.0);
                SetInputParameter("longth_motor_y", 500);
                SetInputParameter("width_motor_z", 500);
                SetInputParameter("L_Adriveaix", 500);
                SetInputParameter("R_Aaix", 400);
                SetInputParameter("height_horizontal_plate", 500);
                SetInputParameter("diameter_horizontal_plate", 500);
            }
            // C轴默认参数
            else if (AxisName == "C轴")
            {
                // 公差参数
                for (int i = 1; i <= 9; i++)
                {
                    SetInputParameter($"t{i}_C", 0.01);
                }
                for (int i = 1; i <= 16; i++)
                {
                    SetInputParameter($"k{i}_C", 1.0);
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
            // X轴默认参数
            else if (AxisName == "X轴")
            {
                // 公差参数
                for (int i = 1; i <= 23; i++)
                {
                    SetInputParameter($"t{i}_X", 0.01);
                }
                for (int i = 1; i <= 34; i++)
                {
                    SetInputParameter($"k{i}_X", 1.0);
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
            // Y轴默认参数
            else if (AxisName == "Y轴")
            {
                // 公差参数
                for (int i = 1; i <= 22; i++)
                {
                    SetInputParameter($"t{i}_Y", 0.01);
                }
                for (int i = 1; i <= 33; i++)
                {
                    SetInputParameter($"k{i}_Y", 1.0);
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
            // Z轴默认参数
            else if (AxisName == "Z轴")
            {
                // 公差参数
                for (int i = 1; i <= 22; i++)
                {
                    SetInputParameter($"t{i}_Z", 0.01);
                }
                for (int i = 1; i <= 33; i++)
                {
                    SetInputParameter($"k{i}_Z", 1.0);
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

        public Dictionary<string, double> InputParameters
        {
            get => _inputParameters;
            set
            {
                _inputParameters = value;
                OnPropertyChanged();
            }
        }

        public AxisErrors OutputErrors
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
            OnPropertyChanged(nameof(InputParameters));
        }

        public double GetInputParameter(string key)
        {
            return _inputParameters.ContainsKey(key) ? _inputParameters[key] : 0.0;
        }

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    // 轴误差数据类
    public class AxisErrors : INotifyPropertyChanged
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

    // 批量设置参数对话框（简化版）
    public class BatchSettingDialog : Window
    {
        private List<TextBox> _textBoxes = new List<TextBox>();
        private List<double> _values = new List<double>();

        public BatchSettingDialog(string title, int count, string prefix)
        {
            Title = title;
            Width = 400;
            Height = 600;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;

            var stackPanel = new StackPanel();
            stackPanel.Margin = new Thickness(10);

            var scrollViewer = new ScrollViewer();
            scrollViewer.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;

            var uniformGrid = new System.Windows.Controls.Primitives.UniformGrid();
            uniformGrid.Columns = 3;

            for (int i = 0; i < count; i++)
            {
                var textBox = new TextBox();
                textBox.Text = "1.0"; // 默认值
                textBox.Margin = new Thickness(2);
                textBox.Tag = i;

                var label = new Label();
                label.Content = $"{prefix}{i + 1}:";
                label.Margin = new Thickness(2);

                uniformGrid.Children.Add(label);
                uniformGrid.Children.Add(textBox);
                _textBoxes.Add(textBox);
            }

            scrollViewer.Content = uniformGrid;
            stackPanel.Children.Add(scrollViewer);

            var buttonPanel = new StackPanel();
            buttonPanel.Orientation = Orientation.Horizontal;
            buttonPanel.HorizontalAlignment = HorizontalAlignment.Center;
            buttonPanel.Margin = new Thickness(0, 10, 0, 0);

            var okButton = new Button();
            okButton.Content = "确定";
            okButton.Width = 80;
            okButton.Margin = new Thickness(5);
            okButton.Click += (s, e) =>
            {
                _values.Clear();
                foreach (var textBox in _textBoxes)
                {
                    if (double.TryParse(textBox.Text, out double value))
                    {
                        _values.Add(value);
                    }
                    else
                    {
                        _values.Add(1.0); // 解析失败时使用默认值
                    }
                }
                DialogResult = true;
                Close();
            };

            var cancelButton = new Button();
            cancelButton.Content = "取消";
            cancelButton.Width = 80;
            cancelButton.Margin = new Thickness(5);
            cancelButton.Click += (s, e) =>
            {
                DialogResult = false;
                Close();
            };

            buttonPanel.Children.Add(okButton);
            buttonPanel.Children.Add(cancelButton);
            stackPanel.Children.Add(buttonPanel);

            Content = stackPanel;
        }

        public double GetValue(int index)
        {
            return index >= 0 && index < _values.Count ? _values[index] : 1.0;
        }
    }
}