using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace MainPage.ViewModels
{
    public class BatchSettingDialog : Window
    {
        private List<TextBox> _textBoxes = new List<TextBox>();
        private List<double> _values = new List<double>();

        public BatchSettingDialog(string title, int count, string prefix)
        {
            Title = title;
            Width = 450;
            Height = 600;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            ResizeMode = ResizeMode.NoResize; // 固定窗口大小

            var mainGrid = new Grid();
            mainGrid.Margin = new Thickness(10);

            // 定义行
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // 内容区域
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 按钮区域

            // 创建内容区域的ScrollViewer
            var scrollViewer = new ScrollViewer();
            scrollViewer.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            scrollViewer.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            scrollViewer.Padding = new Thickness(5);
            Grid.SetRow(scrollViewer, 0);

            // 使用WrapPanel替代UniformGrid，使布局更灵活
            var wrapPanel = new WrapPanel();
            wrapPanel.Orientation = Orientation.Horizontal;
            wrapPanel.ItemWidth = 100; // 每个项目的固定宽度
            wrapPanel.Margin = new Thickness(0, 0, 0, 10);

            for (int i = 0; i < count; i++)
            {
                // 创建一个边框来包裹每个输入项，使其看起来更规整
                var itemBorder = new Border();
                itemBorder.BorderBrush = new SolidColorBrush(Colors.LightGray);
                itemBorder.BorderThickness = new Thickness(1);
                itemBorder.CornerRadius = new CornerRadius(4);
                itemBorder.Margin = new Thickness(3);
                itemBorder.Padding = new Thickness(5);

                var itemGrid = new Grid();
                itemGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 标签
                itemGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 输入框

                // 标签
                var label = new Label();
                label.Content = $"{prefix}{i + 1}:";
                label.HorizontalAlignment = HorizontalAlignment.Center;
                label.FontWeight = FontWeights.SemiBold;
                label.Padding = new Thickness(0, 0, 0, 3);
                Grid.SetRow(label, 0);

                // 输入框
                var textBox = new TextBox();
                textBox.Text = "1.0";
                textBox.Margin = new Thickness(2);
                textBox.Tag = i;
                textBox.HorizontalAlignment = HorizontalAlignment.Stretch;
                textBox.VerticalAlignment = VerticalAlignment.Center;
                textBox.TextAlignment = TextAlignment.Center;
                textBox.Padding = new Thickness(5, 3, 5, 3);
                Grid.SetRow(textBox, 1);

                // 添加验证样式
                textBox.LostFocus += (s, e) =>
                {
                    if (s is TextBox tb)
                    {
                        if (!double.TryParse(tb.Text, out _))
                        {
                            tb.Background = new SolidColorBrush(Colors.LightPink);
                            tb.ToolTip = "请输入有效的数字";
                        }
                        else
                        {
                            tb.Background = new SolidColorBrush(Colors.White);
                            tb.ToolTip = null;
                        }
                    }
                };

                itemGrid.Children.Add(label);
                itemGrid.Children.Add(textBox);

                itemBorder.Child = itemGrid;
                wrapPanel.Children.Add(itemBorder);
                _textBoxes.Add(textBox);
            }

            scrollViewer.Content = wrapPanel;
            mainGrid.Children.Add(scrollViewer);

            // 按钮区域
            var buttonPanel = new StackPanel();
            buttonPanel.Orientation = Orientation.Horizontal;
            buttonPanel.HorizontalAlignment = HorizontalAlignment.Center;
            buttonPanel.Margin = new Thickness(0, 10, 0, 0);
            Grid.SetRow(buttonPanel, 1);

            // 确定按钮
            var okButton = new Button();
            okButton.Content = "确定";
            okButton.Width = 90;
            okButton.Height = 32;
            okButton.Margin = new Thickness(5);
            okButton.Padding = new Thickness(10, 5, 10, 5);
            okButton.IsDefault = true; // 支持Enter键
            okButton.Click += (s, e) =>
            {
                _values.Clear();
                bool allValid = true;

                foreach (var textBox in _textBoxes)
                {
                    if (double.TryParse(textBox.Text, out double value))
                    {
                        _values.Add(value);
                    }
                    else
                    {
                        _values.Add(1.0);
                        allValid = false;
                        textBox.Background = new SolidColorBrush(Colors.LightPink);
                    }
                }

                if (!allValid)
                {
                    MessageBox.Show("存在无效的输入，已使用默认值1.0替代。", "输入提示",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }

                DialogResult = true;
                Close();
            };

            // 取消按钮
            var cancelButton = new Button();
            cancelButton.Content = "取消";
            cancelButton.Width = 90;
            cancelButton.Height = 32;
            cancelButton.Margin = new Thickness(5);
            cancelButton.Padding = new Thickness(10, 5, 10, 5);
            cancelButton.IsCancel = true; // 支持ESC键
            cancelButton.Click += (s, e) =>
            {
                DialogResult = false;
                Close();
            };

            // 添加按钮样式效果
            var buttonStyle = new Style(typeof(Button));
            buttonStyle.Setters.Add(new Setter(Button.BackgroundProperty, new SolidColorBrush(Colors.White)));

            var trigger = new Trigger();
            trigger.Property = Button.IsMouseOverProperty;
            trigger.Value = true;
            trigger.Setters.Add(new Setter(Button.BackgroundProperty, new SolidColorBrush(Colors.LightBlue)));
            buttonStyle.Triggers.Add(trigger);

            okButton.Style = buttonStyle;
            cancelButton.Style = buttonStyle;

            buttonPanel.Children.Add(okButton);
            buttonPanel.Children.Add(cancelButton);
            mainGrid.Children.Add(buttonPanel);

            Content = mainGrid;

            // 添加窗口加载完成事件，设置第一个输入框焦点
            Loaded += (s, e) =>
            {
                if (_textBoxes.Count > 0)
                {
                    _textBoxes[0].Focus();
                    _textBoxes[0].SelectAll();
                }
            };
        }

        public double GetValue(int index)
        {
            return index >= 0 && index < _values.Count ? _values[index] : 1.0;
        }
    }
}