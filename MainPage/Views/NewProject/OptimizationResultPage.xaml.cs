using MainPage.Controls;
using MainPage.Models;
using Microsoft.Win32;
using System;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace MainPage.Views.NewProject
{
    public partial class OptimizationResultPage : Page
    {
        private OptimizationResultData _resultData;

        public OptimizationResultPage()
        {
            InitializeComponent();
        }

        public OptimizationResultPage(OptimizationResultData resultData) : this()
        {
            _resultData = resultData;
            BuildResultDisplay();
        }

        private void BuildResultDisplay()
        {
            AddBasicInfoCard();
            AddWeightTable();
            //AddObjectiveValuesTable();
            AddToleranceTables();
            AddParetoFrontTable();
        }

        private void AddBasicInfoCard()
        {
            var border = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(242, 242, 242)),
                CornerRadius = new CornerRadius(5),
                Padding = new Thickness(15),
                Margin = new Thickness(0, 0, 0, 20)
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            AddInfoRow(grid, 0, 0, "最优方案索引:", (_resultData.SolutionIndex + 1).ToString());
            AddInfoRow(grid, 0, 2, "综合评价值:", _resultData.ComprehensiveEvaluation.ToString("F4"));
            AddInfoRow(grid, 1, 0, "优化完成时间:", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            AddInfoRow(grid, 1, 2, "Pareto方案数:", _resultData.ParetoCount.ToString());

            border.Child = grid;
            MainContentPanel.Children.Add(border);
        }

        private void AddInfoRow(Grid grid, int row, int col, string label, string value)
        {
            var labelBlock = new TextBlock
            {
                Text = label,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(5),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetRow(labelBlock, row);
            Grid.SetColumn(labelBlock, col);
            grid.Children.Add(labelBlock);

            var valueBlock = new TextBlock
            {
                Text = value,
                Margin = new Thickness(5),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetRow(valueBlock, row);
            Grid.SetColumn(valueBlock, col + 1);
            grid.Children.Add(valueBlock);
        }

        private void AddWeightTable()
        {
            MainContentPanel.Children.Add(new TextBlock
            {
                Text = "目标函数值、权重组合",
                Style = (Style)FindResource("SectionHeaderStyle")
            });

            var grid = CreateSimpleTable(3, new[] { "目标", "目标值","权重" });

            AddSimpleRow(grid, 0, "位置精度(mm)", _resultData.PrecisionCost[0].ToString("F6"), _resultData.Weights[0].ToString("F4"));
            AddSimpleRow(grid, 1, "角度精度(rad)", _resultData.PrecisionCost[1].ToString("F6"),_resultData.Weights[1].ToString("F4"));
            AddSimpleRow(grid, 2, "成本(万元)", _resultData.PrecisionCost[2].ToString("F6"),_resultData.Weights[2].ToString("F4"));

            MainContentPanel.Children.Add(grid);
        }

        private void AddObjectiveValuesTable()
        {
            MainContentPanel.Children.Add(new TextBlock
            {
                Text = "目标函数值",
                Style = (Style)FindResource("SectionHeaderStyle")
            });

            var grid = CreateSimpleTable(3, new[] { "指标", "数值" });

            //AddSimpleRow(grid, 0, "位置精度", _resultData.PrecisionCost[0].ToString("F6"));
            //AddSimpleRow(grid, 1, "角度精度", _resultData.PrecisionCost[1].ToString("F6"));
            //AddSimpleRow(grid, 2, "成本", _resultData.PrecisionCost[2].ToString("F6"));

            MainContentPanel.Children.Add(grid);
        }

        // 创建简单的两列表格
        private Grid CreateSimpleTable(int rows, string[] headers)
        {
            var grid = new Grid
            {
                Margin = new Thickness(0, 5, 0, 15),
                ShowGridLines = false
            };
            for (int i=0;i<headers.Length;i++) {
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            }
            // 添加两列
            //grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            //grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // 添加行（标题行 + 数据行）
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            for (int i = 0; i < rows; i++)
            {
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            }

            // 添加标题行
            for (int i = 0; i < headers.Length; i++)
            {
                var headerBorder = new Border
                {
                    Background = new SolidColorBrush(Color.FromRgb(46, 117, 181)),
                    Style = (Style)FindResource("TableCellStyle"),
                    Child = new TextBlock
                    {
                        Text = headers[i],
                        FontWeight = FontWeights.Bold,
                        Foreground = Brushes.White,
                        TextAlignment = TextAlignment.Center,
                        Padding = new Thickness(5)
                    }
                };
                Grid.SetRow(headerBorder, 0);
                Grid.SetColumn(headerBorder, i);
                grid.Children.Add(headerBorder);
            }

            return grid;
        }

        // 添加简单表格的行
        private void AddSimpleRow(Grid grid, int row, string col1, string col2,string col3)
        {
            // 第一列
            var border1 = new Border
            {
                Style = (Style)FindResource("TableCellStyle"),
                Child = new TextBlock
                {
                    Text = col1,
                    TextAlignment = TextAlignment.Left,
                    Padding = new Thickness(5)
                }
            };
            Grid.SetRow(border1, row + 1);
            Grid.SetColumn(border1, 0);
            grid.Children.Add(border1);

            // 第二列
            var border2 = new Border
            {
                Style = (Style)FindResource("TableCellStyle"),
                Child = new TextBlock
                {
                    Text = col2,
                    TextAlignment = TextAlignment.Center,
                    Padding = new Thickness(5)
                }
            };
            Grid.SetRow(border2, row + 1);
            Grid.SetColumn(border2, 1);
            grid.Children.Add(border2);
            // 第三列
            var border3 = new Border
            {
                Style = (Style)FindResource("TableCellStyle"),
                Child = new TextBlock
                {
                    Text = col3,
                    TextAlignment = TextAlignment.Center,
                    Padding = new Thickness(5)
                }
            };
            Grid.SetRow(border3, row + 1);
            Grid.SetColumn(border3, 2);
            grid.Children.Add(border3);
        }

        private void AddToleranceTables()
        {
            MainContentPanel.Children.Add(new TextBlock
            {
                Text = "机床零部件公差参数",
                Style = (Style)FindResource("SectionHeaderStyle")
            });

            // 添加说明文本
            //MainContentPanel.Children.Add(new TextBlock
            //{
            //    Text = "说明：每个参数代表对应位置的名义公差值（单位：mm）",
            //    FontSize = 12,
            //    Foreground = Brushes.Gray,
            //    Margin = new Thickness(0, 0, 0, 10)
            //});

            AddAxisToleranceTable("X轴公差", _resultData.Tolerances, 0, 22, 6);
            AddAxisToleranceTable("Y轴公差", _resultData.Tolerances, 22, 22, 6);
            AddAxisToleranceTable("Z轴公差", _resultData.Tolerances, 44, 22, 6);
            AddAxisToleranceTable("A轴公差", _resultData.Tolerances, 66, 7, 6);
            AddAxisToleranceTable("C轴公差", _resultData.Tolerances, 73, 9, 6);
        }

        private void AddAxisToleranceTable(string title, double[] tolerances, int startIndex, int count, int columns)
        {
            // 添加子标题
            MainContentPanel.Children.Add(new TextBlock
            {
                Text = title,
                Style = (Style)FindResource("SubHeaderStyle")
            });

            // 计算需要的行数
            int rows = (int)Math.Ceiling((double)count / columns);

            // 创建表格
            var grid = new Grid
            {
                Margin = new Thickness(0, 5, 0, 15),
                ShowGridLines = false
            };

            // 添加列定义
            for (int i = 0; i < columns; i++)
            {
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            }

            // 添加行定义（标题行 + 数据行）
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            for (int i = 0; i < rows; i++)
            {
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            }

            // 添加列标题（参数1, 参数2, ...）
            //for (int col = 0; col < columns; col++)
            //{
            //    var headerBorder = new Border
            //    {
            //        Background = new SolidColorBrush(Color.FromRgb(70, 130, 180)), // SteelBlue
            //        Style = (Style)FindResource("TableCellStyle"),
            //        Child = new TextBlock
            //        {
            //            Text = $"参数 {col + 1}",
            //            FontWeight = FontWeights.Bold,
            //            Foreground = Brushes.White,
            //            TextAlignment = TextAlignment.Center,
            //            Padding = new Thickness(5)
            //        }
            //    };
            //    Grid.SetRow(headerBorder, 0);
            //    Grid.SetColumn(headerBorder, col);
            //    grid.Children.Add(headerBorder);
            //}

            // 填充数据
            for (int i = 0; i < count; i++)
            {
                int row = i / columns;
                int col = i % columns;
                int dataRow = row + 1; // +1 因为第0行是标题行

                var valueBorder = new Border
                {
                    Style = (Style)FindResource("TableCellStyle"),
                    Child = new TextBlock
                    {
                        Text = "t"+(i+1)+"_"+title.Substring(0,1)+":"+tolerances[startIndex + i].ToString("F4"),
                        TextAlignment = TextAlignment.Center,
                        Padding = new Thickness(5)
                        //Foreground = GetColorForValue(tolerances[startIndex + i])
                    }
                };

                Grid.SetRow(valueBorder, dataRow);
                Grid.SetColumn(valueBorder, col);
                grid.Children.Add(valueBorder);
            }

            // 如果最后一行的单元格不足，用空单元格填充
            int lastRowCells = count % columns;
            if (lastRowCells > 0)
            {
                for (int col = lastRowCells; col < columns; col++)
                {
                    var emptyBorder = new Border
                    {
                        Style = (Style)FindResource("TableCellStyle"),
                        Child = new TextBlock
                        {
                            Text = "-",
                            TextAlignment = TextAlignment.Center,
                            Padding = new Thickness(5),
                            Foreground = Brushes.Gray
                        }
                    };
                    Grid.SetRow(emptyBorder, rows); // rows 是最后一行
                    Grid.SetColumn(emptyBorder, col);
                    grid.Children.Add(emptyBorder);
                }
            }

            MainContentPanel.Children.Add(grid);

            // 添加该轴公差的统计信息
            //AddToleranceStatistics(title, tolerances, startIndex, count);
        }

        private void AddToleranceStatistics(string title, double[] tolerances, int startIndex, int count)
        {
            // 计算统计信息
            double min = double.MaxValue;
            double max = double.MinValue;
            double sum = 0;

            for (int i = 0; i < count; i++)
            {
                double value = tolerances[startIndex + i];
                if (value < min) min = value;
                if (value > max) max = value;
                sum += value;
            }
            double avg = sum / count;

            // 创建统计信息面板
            var statsPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 5, 0, 15)
            };

            statsPanel.Children.Add(new TextBlock
            {
                Text = $"最小值: {min.ToString("F4")}  ",
                Foreground = Brushes.Green,
                FontSize = 11
            });

            statsPanel.Children.Add(new TextBlock
            {
                Text = $"最大值: {max.ToString("F4")}  ",
                Foreground = Brushes.Red,
                FontSize = 11
            });

            statsPanel.Children.Add(new TextBlock
            {
                Text = $"平均值: {avg.ToString("F4")}",
                Foreground = Brushes.Blue,
                FontSize = 11
            });

            MainContentPanel.Children.Add(statsPanel);
        }


        private Brush GetColorForValue(double value)
        {
            // 根据公差值大小返回不同颜色
            //if (value < 0.01) return new SolidColorBrush(Colors.Green);
            //if (value < 0.02) return new SolidColorBrush(Colors.Blue);
            //if (value < 0.04) return new SolidColorBrush(Colors.Orange);
            //if (value < 0.06) return new SolidColorBrush(Colors.Red);
            return new SolidColorBrush(Colors.Purple);
        }

        //private void BackButton_Click(object sender, RoutedEventArgs e)
        //{
        //    if (NavigationService != null && NavigationService.CanGoBack)
        //        NavigationService.GoBack();
        //}

        private void ExportButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SaveFileDialog
            {
                Filter = "文本文件 (*.txt)|*.txt|CSV文件 (*.csv)|*.csv",
                DefaultExt = ".txt",
                FileName = $"优化结果_{DateTime.Now.ToString("yyyyMMdd_HHmmss")}"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    System.IO.File.WriteAllText(dialog.FileName, _resultData.ToExportString());
                    MessageBox.Show($"结果已导出到：{dialog.FileName}", "导出成功",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"导出失败：{ex.Message}", "错误",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void ShowAllPareto_Click(object sender, RoutedEventArgs e)
        {
            // 创建新窗口显示所有Pareto方案
            var allParetoWindow = new Window
            {
                Title = "所有Pareto方案",
                Width = 900,
                Height = 600,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = Window.GetWindow(this)
            };

            var scrollViewer = new ScrollViewer();
            var panel = new StackPanel { Margin = new Thickness(20) };

            // 创建表格显示所有数据
            var grid = new Grid { Margin = new Thickness(0, 10, 0, 0) };

            // 添加7列
            for (int i = 0; i < 7; i++)
            {
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            }

            // 添加行
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            for (int i = 0; i < _resultData.ParetoFront.Length; i++)
            {
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            }

            // 标题行
            string[] headers = { "方案", "位置精度", "角度精度", "成本", "位置权重", "角度权重", "成本权重" };
            for (int i = 0; i < headers.Length; i++)
            {
                var headerBorder = new Border
                {
                    Background = new SolidColorBrush(Color.FromRgb(46, 117, 181)),
                    Style = (Style)FindResource("TableCellStyle"),
                    Child = new TextBlock
                    {
                        Text = headers[i],
                        FontWeight = FontWeights.Bold,
                        Foreground = Brushes.White,
                        TextAlignment = TextAlignment.Center,
                        Padding = new Thickness(5)
                    }
                };
                Grid.SetRow(headerBorder, 0);
                Grid.SetColumn(headerBorder, i);
                grid.Children.Add(headerBorder);
            }

            // 数据行
            for (int i = 0; i < _resultData.ParetoFront.Length; i++)
            {
                var solution = _resultData.ParetoFront[i];
                string[] values = {
                    (i + 1).ToString(),
                    solution[0].ToString("F6"),
                    solution[1].ToString("F6"),
                    solution[2].ToString("F6"),
                    _resultData.Weights[0].ToString("F4"),
                    _resultData.Weights[1].ToString("F4"),
                    _resultData.Weights[2].ToString("F4")
                };

                for (int j = 0; j < values.Length; j++)
                {
                    var border = new Border
                    {
                        Style = (Style)FindResource("TableCellStyle"),
                        Child = new TextBlock
                        {
                            Text = values[j],
                            TextAlignment = TextAlignment.Right,
                            Padding = new Thickness(5)
                        }
                    };
                    Grid.SetRow(border, i + 1);
                    Grid.SetColumn(border, j);
                    grid.Children.Add(border);
                }
            }

            panel.Children.Add(grid);
            scrollViewer.Content = panel;
            allParetoWindow.Content = scrollViewer;
            allParetoWindow.ShowDialog();
        }


        private void AddParetoFrontTable()
        {
            MainContentPanel.Children.Add(new TextBlock
            {
                Text = "机床零部件公差设计方案",
                Style = (Style)FindResource("SectionHeaderStyle")
            });

            int displayCount = Math.Min(10, _resultData.ParetoFront.Length);

            // 创建表格
            var grid = new Grid
            {
                Margin = new Thickness(0, 5, 0, 15),
                ShowGridLines = false
            };

            // 添加7列（方案、位置精度、角度精度、成本、位置权重、角度权重、成本权重）
            for (int i = 0; i < 7; i++)
            {
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            }

            // 添加行（标题行 + 数据行）
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            for (int i = 0; i < displayCount; i++)
            {
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            }

            // 添加列标题
            string[] headers = { "方案", "位置精度", "角度精度", "成本", "位置权重", "角度权重", "成本权重" };
            for (int i = 0; i < headers.Length; i++)
            {
                var headerBorder = new Border
                {
                    Background = new SolidColorBrush(Color.FromRgb(46, 117, 181)),
                    Style = (Style)FindResource("TableCellStyle"),
                    Child = new TextBlock
                    {
                        Text = headers[i],
                        FontWeight = FontWeights.Bold,
                        Foreground = Brushes.White,
                        TextAlignment = TextAlignment.Center,
                        Padding = new Thickness(5)
                    }
                };
                Grid.SetRow(headerBorder, 0);
                Grid.SetColumn(headerBorder, i);
                grid.Children.Add(headerBorder);
            }

            // 填充数据
            for (int i = 0; i < displayCount; i++)
            {
                var solution = _resultData.ParetoFront[i];
                string[] values = {
            (i + 1).ToString(),
            solution[0].ToString("F6"),
            solution[1].ToString("F6"),
            solution[2].ToString("F6"),
            _resultData.Weights[0].ToString("F4"),
            _resultData.Weights[1].ToString("F4"),
            _resultData.Weights[2].ToString("F4")
        };

                // 创建行的容器（使用Border包裹整行以便悬停效果）
                var rowPanel = new StackPanel { Orientation = Orientation.Horizontal };

                for (int j = 0; j < values.Length; j++)
                {
                    var border = new Border
                    {
                        Style = (Style)FindResource("TableCellStyle"),
                        Child = new TextBlock
                        {
                            Text = values[j],
                            TextAlignment = j == 0 ? TextAlignment.Center : TextAlignment.Right,
                            Padding = new Thickness(5)
                        }
                    };

                    // 设置Grid位置
                    Grid.SetRow(border, i + 1);
                    Grid.SetColumn(border, j);
                    grid.Children.Add(border);
                }

                // 为整行添加悬停事件（使用第一个单元格作为触发器）
                var firstCell = grid.Children
                    .OfType<Border>()
                    .FirstOrDefault(b => Grid.GetRow(b) == i + 1 && Grid.GetColumn(b) == 0);

                if (firstCell != null && i != _resultData.SolutionIndex) // 不为最优方案添加悬停效果
                {
                    var currentSolution = solution;
                    foreach (var child in grid.Children.OfType<Border>().Where(b => Grid.GetRow(b) == i + 1))
                    {
                        child.MouseEnter += (s, e) => ShowSpiderChart(child, currentSolution);
                        child.MouseLeave += (s, e) => StartHideTimer();
                    }
                }
            }

            MainContentPanel.Children.Add(grid);

            // 添加查看全部按钮
            if (_resultData.ParetoFront.Length > 10)
            {
                var button = new Button
                {
                    Content = $"查看全部 {_resultData.ParetoFront.Length} 个方案",
                    Width = 150,
                    Height = 30,
                    Margin = new Thickness(0, 10, 0, 20),
                    HorizontalAlignment = HorizontalAlignment.Left
                };
                button.Click += ShowAllPareto_Click;
                MainContentPanel.Children.Add(button);
            }
        }

        // 添加悬停显示的弹出窗口
        private Popup _spiderPopup;
        private SpiderChartControl _spiderChart;
        private System.Windows.Threading.DispatcherTimer _hideTimer;

        private void ShowSpiderChart(UIElement target, double[] currentSolution)
        {
            _hideTimer?.Stop(); // ❗关键：阻止关闭

            if (_spiderPopup == null)
            {
                _spiderPopup = new Popup
                {
                    AllowsTransparency = true,
                    Placement = PlacementMode.Right, // ❗不要用 Mouse
                    PlacementTarget = target,
                    StaysOpen = true
                };

                var border = new Border
                {
                    Background = Brushes.White,
                    BorderBrush = Brushes.Gray,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(10)
                };

                _spiderChart = new SpiderChartControl
                {
                    Width = 320,
                    Height = 320
                };

                border.Child = _spiderChart;
                _spiderPopup.Child = border;
            }

            _spiderPopup.PlacementTarget = target;

            double[] optimal = _resultData.ParetoFront[_resultData.SolutionIndex];

            _spiderChart.OptimalValues = optimal;
            _spiderChart.CurrentValues = currentSolution;

            _spiderPopup.IsOpen = true;
        }

        private void StartHideTimer()
        {
            if (_hideTimer == null)
            {
                _hideTimer = new System.Windows.Threading.DispatcherTimer
                {
                    Interval = TimeSpan.FromMilliseconds(200)
                };
                _hideTimer.Tick += (s, e) =>
                {
                    _spiderPopup.IsOpen = false;
                    _hideTimer.Stop();
                };
            }

            _hideTimer.Start();
        }
    }
}