using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace MainPage.ViewModels
{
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
                        _values.Add(1.0);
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