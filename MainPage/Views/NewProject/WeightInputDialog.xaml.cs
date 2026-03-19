using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace MainPage.Views.NewProject
{
    public partial class WeightInputDialog : Window
    {
        public double PositionWeight { get; private set; }
        public double AngleWeight { get; private set; }
        public double CostWeight { get; private set; }
        public bool IsConfirmed { get; private set; }
        public double[] LowerArr { get; private set; }
        public double[] UpperArr { get; private set; }

        // 定义公差参数的属性，用于绑定
        public ToleranceParameters AAxis { get; set; }

        public WeightInputDialog()
        {
            InitializeComponent();
            IsConfirmed = false;

            // 初始化公差参数
            InitializeToleranceParameters();

            // 设置数据上下文
            this.DataContext = this;

            // 设置默认权重值
            SetDefaultWeights();

            // 确保在窗口加载完成后更新总和显示
            this.Loaded += (s, e) => UpdateSum();
        }

        /// <summary>
        /// 设置默认权重值
        /// </summary>
        private void SetDefaultWeights()
        {
            // 设置默认权重值：位置权重0.4，角度权重0.35，成本权重0.25
            PositionWeightTextBox.Text = "0.4";
            AngleWeightTextBox.Text = "0.35";
            CostWeightTextBox.Text = "0.25";
        }

        private void InitializeToleranceParameters()
        {
            // 名义公差值数组
            double[] nominalTolerances = new double[]
            {
                0.05, 0.02, 0.016, 0.015, 0.008, 0.003, 0.016, 0.015, 0.008, 0.003, 0.008,
                0.016, 0.01, 0.016, 0.01, 0.016, 0.01, 0.016, 0.01, 0.044, 0.015, 0.01,
                0.08, 0.03, 0.02, 0.015, 0.02, 0.02, 0.02, 0.015, 0.02, 0.02, 0.02, 0.02,
                0.02, 0.01, 0.02, 0.01, 0.02, 0.01, 0.02, 0.01, 0.016, 0.008,
                0.07, 0.03, 0.02, 0.015, 0.02, 0.02, 0.02, 0.015, 0.02, 0.02, 0.02, 0.02,
                0.02, 0.01, 0.02, 0.01, 0.02, 0.01, 0.02, 0.01, 0.016, 0.008,
                0.06, 0.03, 0.02, 0.03, 0.03, 0.02, 0.02,
                0.05, 0.03, 0.01, 0.03, 0.02, 0.03, 0.03, 0.015, 0.02
            };

            double toleranceVariation = 0.15;
            double[] lowerBounds = nominalTolerances.Select(t => t * (1 - toleranceVariation)).ToArray();
            double[] upperBounds = nominalTolerances.Select(t => t * (1 + toleranceVariation)).ToArray();

            // 创建公差参数对象
            AAxis = new ToleranceParameters();

            // 为每个公差参数设置上下限
            for (int i = 0; i < nominalTolerances.Length; i++)
            {
                string paramName = $"t{i + 1}";
                AAxis.SetParameter($"{paramName}_L", lowerBounds[i]);
                AAxis.SetParameter($"{paramName}_U", upperBounds[i]);
            }
        }

        private void NumberValidationTextBox(object sender, TextCompositionEventArgs e)
        {
            Regex regex = new Regex(@"^[0-9.]*$");
            e.Handled = !regex.IsMatch(e.Text);

            // 防止输入多个小数点
            if (e.Text.Contains("."))
            {
                TextBox textBox = sender as TextBox;
                if (textBox != null && textBox.Text.Contains("."))
                {
                    e.Handled = true;
                }
            }
        }

        private void WeightTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            UpdateSum();
        }

        private void UpdateSum()
        {
            try
            {
                if (PositionWeightTextBox == null || AngleWeightTextBox == null || CostWeightTextBox == null)
                    return;

                double pos = TryParseDouble(PositionWeightTextBox.Text);
                double ang = TryParseDouble(AngleWeightTextBox.Text);
                double cost = TryParseDouble(CostWeightTextBox.Text);

                double sum = pos + ang + cost;
                // 可以在这里添加总和显示的代码
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"UpdateSum error: {ex.Message}");
            }
        }

        private double TryParseDouble(string text)
        {
            if (string.IsNullOrEmpty(text))
                return 0;

            if (double.TryParse(text, out double result))
            {
                return result;
            }
            return 0;
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!double.TryParse(PositionWeightTextBox.Text, out double posWeight) ||
                    !double.TryParse(AngleWeightTextBox.Text, out double angWeight) ||
                    !double.TryParse(CostWeightTextBox.Text, out double costWeight))
                {
                    MessageBox.Show("请输入有效的数字！", "输入错误",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (posWeight < 0 || posWeight > 1 || angWeight < 0 || angWeight > 1 || costWeight < 0 || costWeight > 1)
                {
                    MessageBox.Show("权重值必须在0到1之间！", "输入错误",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                double sum = posWeight + angWeight + costWeight;
                if (Math.Abs(sum - 1.0) > 0.01)
                {
                    MessageBox.Show("三个权重之和必须等于1！", "输入错误",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                // 获取所有公差参数
                int toleranceCount = 82; // 总共有82个公差参数
                double[] lowerArr = new double[toleranceCount];
                double[] upperArr = new double[toleranceCount];

                for (int i = 1; i <= toleranceCount; i++)
                {
                    string lowerKey = $"t{i}_L";
                    string upperKey = $"t{i}_U";

                    lowerArr[i - 1] = AAxis.GetParameter(lowerKey);
                    upperArr[i - 1] = AAxis.GetParameter(upperKey);
                }

                PositionWeight = posWeight;
                AngleWeight = angWeight;
                CostWeight = costWeight;
                IsConfirmed = true;
                DialogResult = true;
                UpperArr = upperArr;
                LowerArr = lowerArr;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"发生错误: {ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            IsConfirmed = false;
            DialogResult = false;
            Close();
        }
    }

    // 公差参数类
    public class ToleranceParameters : System.ComponentModel.INotifyPropertyChanged
    {
        private System.Collections.Generic.Dictionary<string, double> parameters = new System.Collections.Generic.Dictionary<string, double>();

        public event System.ComponentModel.PropertyChangedEventHandler PropertyChanged;

        public double this[string key]
        {
            get => GetParameter(key);
            set => SetParameter(key, value);
        }

        public System.Collections.Generic.Dictionary<string, double> DisplayParameters
        {
            get => parameters;
            set
            {
                parameters = value;
                OnPropertyChanged(nameof(DisplayParameters));
            }
        }

        public void SetParameter(string key, double value)
        {
            parameters[key] = Math.Round(value, 4); // 保留4位小数
            OnPropertyChanged($"DisplayParameters[{key}]");
        }

        public double GetParameter(string key)
        {
            return parameters.ContainsKey(key) ? parameters[key] : 0;
        }

        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(propertyName));
        }
    }
}