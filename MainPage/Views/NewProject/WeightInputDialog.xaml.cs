using System;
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

        public WeightInputDialog()
        {
            InitializeComponent();
            IsConfirmed = false;

            // 确保在窗口加载完成后更新总和显示
            this.Loaded += (s, e) => UpdateSum();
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
                // 添加空值检查
                // || SumTextBlock == null
                if (PositionWeightTextBox == null || AngleWeightTextBox == null || CostWeightTextBox == null )
                    return;

                double pos = TryParseDouble(PositionWeightTextBox.Text);
                double ang = TryParseDouble(AngleWeightTextBox.Text);
                double cost = TryParseDouble(CostWeightTextBox.Text);

                double sum = pos + ang + cost;
                //SumTextBlock.Text = $"总和: {sum.ToString("F2")}";

                //if (Math.Abs(sum - 1.0) > 0.01)
                //{
                //    SumTextBlock.Foreground = System.Windows.Media.Brushes.Red;
                //}
                //else
                //{
                //    SumTextBlock.Foreground = System.Windows.Media.Brushes.Green;
                //}
            }
            catch (Exception ex)
            {
                // 发生异常时不更新显示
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

                // 验证数字范围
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

                PositionWeight = posWeight;
                AngleWeight = angWeight;
                CostWeight = costWeight;
                IsConfirmed = true;
                DialogResult = true;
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
}