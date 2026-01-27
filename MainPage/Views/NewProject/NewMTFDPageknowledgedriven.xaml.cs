using System.Windows.Controls;
using System.Windows;
using System.Windows.Media;
using System.Collections.Generic;

namespace MainPage.Views
{
    public partial class NewMTFDPageknowledgedriven : UserControl
    {
        private int _parameterCount = 0;
        private bool _isDeleteMode = false;
        
        public NewMTFDPageknowledgedriven()
        {
            InitializeComponent();
        }
        
        private void AddParameter_Click(object sender, RoutedEventArgs e)
        {
            // 如果在删除模式，先退出删除模式
            if (_isDeleteMode)
            {
                ToggleDeleteMode(false);
            }
            
            // 第一次添加时显示Section标题和容器
            if (_parameterCount == 0)
            {
                OtherParameterSection.Visibility = Visibility.Visible;
                DynamicParameterContainer.Visibility = Visibility.Visible;
            }
            
            _parameterCount++;
            
            // 创建新的参数行
            var paramGrid = new Grid { Margin = new Thickness(0, 8, 0, 0), Tag = $"其他参数{_parameterCount}" };
            paramGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
            paramGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            paramGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            
            var label = new TextBlock
            {
                Text = $"参数 {_parameterCount}",
                FontSize = 14,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#6B7280")),
                VerticalAlignment = VerticalAlignment.Center,
                TextWrapping = TextWrapping.Wrap
            };
            Grid.SetColumn(label, 0);
            
            var textBox = new TextBox();
            textBox.SetResourceReference(StyleProperty, "ModernTextBox");
            Grid.SetColumn(textBox, 1);
            
            // 添加删除按钮（初始隐藏）
            var deleteBtn = new Button
            {
                Content = "×",
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EF4444")),
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Width = 30,
                Cursor = System.Windows.Input.Cursors.Hand,
                Visibility = Visibility.Collapsed
            };
            deleteBtn.Click += DeleteRow_Click;
            Grid.SetColumn(deleteBtn, 2);
            
            paramGrid.Children.Add(label);
            paramGrid.Children.Add(textBox);
            paramGrid.Children.Add(deleteBtn);
            
            DynamicParameterContainer.Children.Add(paramGrid);
        }
        
        private void DeleteParameter_Click(object sender, RoutedEventArgs e)
        {
            // 切换删除模式
            _isDeleteMode = !_isDeleteMode;
            ToggleDeleteMode(_isDeleteMode);
        }
        
        private void ToggleDeleteMode(bool showDeleteButtons)
        {
            _isDeleteMode = showDeleteButtons;
            
            // 遍历所有参数容器，切换删除按钮的可见性
            var containers = new List<StackPanel> 
            { 
                BasicDefinitionContainer, 
                GeometryConstraintContainer, 
                PrecisionContainer,
                DynamicParameterContainer
            };
            
            foreach (var container in containers)
            {
                if (container == null) continue;
                
                foreach (var child in container.Children)
                {
                    if (child is Grid grid)
                    {
                        foreach (var gridChild in grid.Children)
                        {
                            if (gridChild is Button btn && btn.Content?.ToString() == "×")
                            {
                                btn.Visibility = showDeleteButtons ? Visibility.Visible : Visibility.Collapsed;
                            }
                        }
                    }
                }
            }
        }
        
        private void DeleteRow_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Parent is Grid grid && grid.Parent is StackPanel parent)
            {
                parent.Children.Remove(grid);
                
                // 如果是动态参数，更新计数
                if (parent == DynamicParameterContainer)
                {
                    _parameterCount = DynamicParameterContainer.Children.Count;
                    
                    // 重新编号
                    int index = 1;
                    foreach (var child in DynamicParameterContainer.Children)
                    {
                        if (child is Grid g)
                        {
                            var textBlock = g.Children[0] as TextBlock;
                            if (textBlock != null)
                            {
                                textBlock.Text = $"参数 {index}";
                            }
                            index++;
                        }
                    }
                    
                    // 如果没有动态参数了，隐藏Section
                    if (_parameterCount == 0)
                    {
                        OtherParameterSection.Visibility = Visibility.Collapsed;
                        DynamicParameterContainer.Visibility = Visibility.Collapsed;
                    }
                }
            }
        }
        
        /// <summary>
        /// 切换到加载状态（供外部调用）
        /// </summary>
        public void StartLoading()
        {
            ReadyStatePanel.Visibility = Visibility.Collapsed;
            LoadingStatePanel.Visibility = Visibility.Visible;
        }
        
        /// <summary>
        /// 切换回待机状态（供外部调用）
        /// </summary>
        public void StopLoading()
        {
            LoadingStatePanel.Visibility = Visibility.Collapsed;
            ReadyStatePanel.Visibility = Visibility.Visible;
        }
    }
}
