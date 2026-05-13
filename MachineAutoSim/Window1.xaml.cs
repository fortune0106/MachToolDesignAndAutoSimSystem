using Google.Protobuf.WellKnownTypes;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Org.BouncyCastle.Asn1.Crmf;
using Org.BouncyCastle.Asn1.Ocsp;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;


namespace MachineAutoSim
{
    /// <summary>
    /// Window1.xaml 的交互逻辑
    /// </summary>
    public partial class Window1 : Window
    {
        private static string absPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\.."));
        private static SqlHelp sqlHelp = new SqlHelp();
        private static DataMat dataMat = new DataMat();
        private static List<string> matNameList = new List<string>();
        public Window1()
        {
            InitializeComponent();
            matNameList = getMatNames();
            LoadKnowledge();
        }
        // DataGrid 行模型（两列）
        public class GridItem
        {
            public string Name { get; set; }
            public string Value { get; set; }
        }
        private void staticRadio_Checked(object sender, RoutedEventArgs e)
        {
            staticControl.Visibility = Visibility.Visible;
            implicitControl.Visibility = Visibility.Collapsed;
            thermalControl.Visibility = Visibility.Collapsed;
        }

        private void implicitRadio_Checked(object sender, RoutedEventArgs e)
        {
            implicitControl.Visibility = Visibility.Visible;
            staticControl.Visibility = Visibility.Collapsed;
            thermalControl.Visibility = Visibility.Collapsed;
        }

        private void thermalRadio_Checked(object sender, RoutedEventArgs e)
        {
            thermalControl.Visibility = Visibility.Visible;
            implicitControl.Visibility = Visibility.Collapsed;
            staticControl.Visibility = Visibility.Collapsed;
        }

        private List<string> getMatNames()
        {
            List<DataMat> mats = sqlHelp.Query<DataMat>(string.Format("select Name from material;"), null);
            // 定义空列表
            List<string> list = new List<string>();

            foreach (DataMat mat in mats)
            {
                list.Add(mat.Name);
            }
            // 如需转换为数组
            //string[] array = list.ToArray();
            return list;
        }

        private JObject _jsonObj;
        private readonly Dictionary<string, string> _keyValueInputs = new Dictionary<string, string>();

        // ==================== 新增：控件包装类 ====================
        public class KeyValueControlSet
        {
            public Grid MainGrid { get; set; }
            public TextBlock KeyTextBlock { get; set; }
            public TextBox TextBox { get; set; }
            public ComboBox ComboBox { get; set; }
            public DataGrid DataGrid { get; set; }
            public List<TextBlock> TextBlocks { get; set; } = new List<TextBlock>();
            public List<TextBox> TextBoxes { get; set; } = new List<TextBox>();
            public List<ComboBox> ComboBoxes { get; set; } = new List<ComboBox>();
        }

        // 动态添加一行：Key 文本 + 下拉框 ComboBox
        private KeyValueControlSet AddKeyValueMaterial(string key, string value, StackPanel stackPanel)
        {
            var controlSet = new KeyValueControlSet();
            
            var grid = new Grid();
            grid.Margin = new Thickness(0, 5, 0, 5);
            controlSet.MainGrid = grid;

            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto, MinWidth = 100 });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var tbKey = new TextBlock
            {
                Text = key,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(5)
            };
            controlSet.KeyTextBlock = tbKey;
            controlSet.TextBlocks.Add(tbKey);
            grid.Children.Add(tbKey);
            Grid.SetColumn(tbKey, 0);

            var cboValue = new ComboBox
            {
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(5),
                Padding = new Thickness(3),
                IsEditable = false
            };
            controlSet.ComboBox = cboValue;
            controlSet.ComboBoxes.Add(cboValue);

            foreach (var option in matNameList)
            {
                cboValue.Items.Add(option);
            }

            cboValue.SelectedItem = value;

            grid.Children.Add(cboValue);
            Grid.SetColumn(cboValue, 1);

            _keyValueInputs.Clear();
            _keyValueInputs.Add(key, value);

            stackPanel.Children.Add(grid);
            
            return controlSet;  // 返回对象
        }

        // 动态添加一行：Key 文本 + TextBox
        private KeyValueControlSet AddKeyValueMesh(string key, string value, StackPanel stackPanel)
        {
            var controlSet = new KeyValueControlSet();
            
            var grid = new Grid();
            grid.Margin = new Thickness(0, 5, 0, 5);
            controlSet.MainGrid = grid;

            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto, MinWidth = 100 });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var tbKey = new TextBlock
            {
                Text = key,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(5)
            };
            controlSet.KeyTextBlock = tbKey;
            controlSet.TextBlocks.Add(tbKey);
            grid.Children.Add(tbKey);
            Grid.SetColumn(tbKey, 0);

            var tbValue = new TextBox
            {
                Text = value,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(5),
                Padding = new Thickness(5)
            };
            controlSet.TextBox = tbValue;
            controlSet.TextBoxes.Add(tbValue);
            grid.Children.Add(tbValue);
            Grid.SetColumn(tbValue, 1);

            _keyValueInputs.Clear();
            _keyValueInputs.Add(key, value);

            stackPanel.Children.Add(grid);
            
            return controlSet;  // 返回对象
        }

        // 动态添加一行：Key 文本 + ComboBox
        private KeyValueControlSet AddKeyValueLoad(string key, string type,string loadType, string[] loadTypes,string textValue, string comboValue, string[] amplitudes, StackPanel stackPanel)
        {
            var controlSet = new KeyValueControlSet();
            
            var grid = new Grid();
            grid.Margin = new Thickness(0, 5, 0, 5);
            controlSet.MainGrid = grid;

            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto, MinWidth = 100 });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto, MinWidth = 100 });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto, MinWidth = 100 });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var tbKey = new TextBlock
            {
                Text = key,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(5)
            };
            controlSet.KeyTextBlock = tbKey;
            controlSet.TextBlocks.Add(tbKey);
            grid.Children.Add(tbKey);
            Grid.SetColumn(tbKey, 0);

            var tbType = new TextBlock
            {
                Text = type,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(5)
            };
            controlSet.TextBlocks.Add(tbType);
            grid.Children.Add(tbType);
            Grid.SetColumn(tbType, 1);

            var loadTypeComboBox = new ComboBox
            {
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(5),
                Padding = new Thickness(3),
                IsEditable = false
            };
            controlSet.ComboBoxes.Add(loadTypeComboBox);
            foreach (var option in loadTypes)
            {
                loadTypeComboBox.Items.Add(option);
            }

            int selectedIndex1 = System.Array.IndexOf(loadTypes, loadType);
            if (selectedIndex1 >= 0)
            {
                loadTypeComboBox.SelectedIndex = selectedIndex1;
            }
            grid.Children.Add(loadTypeComboBox);
            Grid.SetColumn(loadTypeComboBox, 2);

            var tbValue = new TextBox
            {
                Text = textValue,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(5),
                Padding = new Thickness(5)
            };
            controlSet.TextBox = tbValue;
            controlSet.TextBoxes.Add(tbValue);
            grid.Children.Add(tbValue);
            Grid.SetColumn(tbValue, 3);

            var cboValue = new ComboBox
            {
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(5),
                Padding = new Thickness(3),
                IsEditable = false
            };
            controlSet.ComboBox = cboValue;
            controlSet.ComboBoxes.Add(cboValue);

            foreach (var option in amplitudes)
            {
                cboValue.Items.Add(option);
            }

            cboValue.SelectedItem = comboValue;

            grid.Children.Add(cboValue);
            Grid.SetColumn(cboValue, 4);

            stackPanel.Children.Add(grid);
            
            return controlSet;  // 返回对象
        }

        // 动态添加一行：Key 文本 + DataGrid
        private KeyValueControlSet AddKeyValueAmp(string key, string type, List<GridItem> defaultData, StackPanel stackPanel)
        {
            var controlSet = new KeyValueControlSet();
            
            var grid = new Grid();
            grid.Margin = new Thickness(0, 5, 0, 5);
            controlSet.MainGrid = grid;

            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto, MinWidth = 60 });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto, MinWidth = 100 });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var tbKey = new TextBlock
            {
                Text = key,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(5)
            };
            controlSet.KeyTextBlock = tbKey;
            controlSet.TextBlocks.Add(tbKey);
            grid.Children.Add(tbKey);
            Grid.SetColumn(tbKey, 0);

            var tbType = new TextBlock
            {
                Text = type,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(5)
            };
            controlSet.TextBlocks.Add(tbType);
            grid.Children.Add(tbType);
            Grid.SetColumn(tbType, 1);

            var dataGrid = new DataGrid
            {
                Height = 100,
                AutoGenerateColumns = false,
                Margin = new Thickness(5),
                CanUserAddRows = true,
                CanUserDeleteRows = true,
                IsReadOnly = false
            };
            controlSet.DataGrid = dataGrid;

            var col1 = new DataGridTextColumn
            {
                Header = "变量",
                Binding = new System.Windows.Data.Binding("Name"),
                Width = new DataGridLength(1, DataGridLengthUnitType.Star)
            };

            var col2 = new DataGridTextColumn
            {
                Header = "函数值",
                Binding = new System.Windows.Data.Binding("Value"),
                Width = new DataGridLength(1, DataGridLengthUnitType.Star)
            };

            dataGrid.Columns.Add(col1);
            dataGrid.Columns.Add(col2);

            dataGrid.ItemsSource = defaultData;

            grid.Children.Add(dataGrid);
            Grid.SetColumn(dataGrid, 2);

            stackPanel.Children.Add(grid);
            
            return controlSet;  // 返回对象
        }

        // 动态添加一行：Thermal Load（对流/热流）
        private KeyValueControlSet AddKeyValueLoadThermal(string key, string type, string textValue, string comboValue, string[] amplitudes, string textValue1, string comboValue1, string[] amplitudes1, StackPanel stackPanel)
        {
            var controlSet = new KeyValueControlSet();
            
            var grid = new Grid();
            grid.Margin = new Thickness(0, 5, 0, 5);
            controlSet.MainGrid = grid;

            // 6列：Key + Type + TextBox + ComboBox + TextBox + ComboBox
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto, MinWidth = 100 });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto, MinWidth = 150 });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(130) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // 第0列：Key
            var tbKey = new TextBlock
            {
                Text = key,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(5)
            };
            controlSet.KeyTextBlock = tbKey;
            controlSet.TextBlocks.Add(tbKey);
            grid.Children.Add(tbKey);
            Grid.SetColumn(tbKey, 0);

            // 第1列：Type
            var tbType = new TextBlock
            {
                Text = type,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(5)
            };
            controlSet.TextBlocks.Add(tbType);
            grid.Children.Add(tbType);
            Grid.SetColumn(tbType, 1);

            // 第2列：TextBox1
            var tbValue = new TextBox
            {
                Text = textValue,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(5),
                Padding = new Thickness(5)
            };
            controlSet.TextBox = tbValue;
            controlSet.TextBoxes.Add(tbValue);
            grid.Children.Add(tbValue);
            Grid.SetColumn(tbValue, 2);

            // 第3列：ComboBox1
            var cboValue = new ComboBox
            {
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(5),
                Padding = new Thickness(3),
                IsEditable = false
            };
            controlSet.ComboBox = cboValue;
            controlSet.ComboBoxes.Add(cboValue);

            foreach (var option in amplitudes)
            {
                cboValue.Items.Add(option);
            }
            cboValue.SelectedItem = comboValue;

            grid.Children.Add(cboValue);
            Grid.SetColumn(cboValue, 3);

            // 第4列：TextBox2
            var tbValue1 = new TextBox
            {
                Text = textValue1,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(5),
                Padding = new Thickness(5)
            };
            controlSet.TextBoxes.Add(tbValue1);
            grid.Children.Add(tbValue1);
            Grid.SetColumn(tbValue1, 4);

            // 第5列：ComboBox2
            var cboValue1 = new ComboBox
            {
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(5),
                Padding = new Thickness(3),
                IsEditable = false
            };
            controlSet.ComboBoxes.Add(cboValue1);

            foreach (var option in amplitudes1)
            {
                cboValue1.Items.Add(option);
            }
            cboValue1.SelectedItem = comboValue1;

            grid.Children.Add(cboValue1);
            Grid.SetColumn(cboValue1, 5);

            stackPanel.Children.Add(grid);
            
            return controlSet;  // 返回对象
        }

        //加载json文件并自动生成界面上的控件及信息
        private void LoadKnowledge()
        {
            try
            {
                string jsonContent = File.ReadAllText(absPath + "\\script\\Script\\knowledgeLibrary.json");
                _jsonObj = JObject.Parse(jsonContent);

                List<string> ampNameList = new List<string>();

                // 清空旧界面
                stackPanelAmp.Children.Clear();
                stackPanelMat.Children.Clear();
                stackPanelMesh.Children.Clear();
                stackPanelLoadStatic.Children.Clear();
                stackPanelLoadImplicit.Children.Clear();
                stackPanelLoadThermal.Children.Clear();
                _keyValueInputs.Clear();

                // 动态生成 Key + 输入框
                // 遍历 JSON 一级节点
                foreach (var prop in _jsonObj.Properties())
                {
                    // 判断：如果是 material 这个 key，循环它的子节点
                    if (prop.Value is JObject childObj)
                    {
                        // 把子节点转成 JObject 遍历
                        if (prop.Name.Equals("amplitude", StringComparison.OrdinalIgnoreCase))
                        {
                            foreach (var childProp in childObj.Properties())
                            {
                                ampNameList.Add(childProp.Name);

                                // 生成 material 的子节点输入框
                                AddKeyValueAmp(childProp.Name, childProp.Value["type"].ToString(), ConvertJTokenToGridItems(childProp.Value["value"]), stackPanelAmp);
                            }
                        }
                        else if (prop.Name.Equals("material", StringComparison.OrdinalIgnoreCase))
                        {
                            foreach (var childProp in childObj.Properties())
                            {
                                // 生成 material 的子节点输入框
                                AddKeyValueMaterial(childProp.Name, childProp.Value.ToString(), stackPanelMat);
                            }
                        }
                        else if (prop.Name.Equals("mesh", StringComparison.OrdinalIgnoreCase))
                        {
                            foreach (var childProp in childObj.Properties())
                            {
                                // 生成 material 的子节点输入框
                                AddKeyValueMesh(childProp.Name, childProp.Value.ToString(), stackPanelMesh);
                            }
                        }
                        else if (prop.Name.Equals("Load_Static", StringComparison.OrdinalIgnoreCase))
                        {
                            // 遍历 Load_Static 下的子节点：columnbody、slidey...
                            foreach (var loadItem in childObj.Properties())
                            {
                                if (loadItem.Value is JObject loadParams)
                                {
                                    // 先获取当前的 type
                                    string type = loadParams["type"]?.ToString() ?? "";
                                    // ==========================================
                                    // 根据 TYPE 显示不同内容
                                    // ==========================================
                                    if (type == "SurfaceTraction")
                                    {
                                        // 显示 X Y Z
                                        string value = loadParams["x"].ToString() + ',' + loadParams["y"].ToString() + ',' + loadParams["z"].ToString();

                                        AddKeyValueLoad(
                                        loadItem.Name,
                                        type,
                                        loadParams["loadType"].ToString(),
                                        new string[] { "分布力[Pa]", "合力[N]" },
                                        value,
                                        loadParams["amplitude"].ToString(),
                                        ampNameList.ToArray(),
                                        stackPanelLoadStatic
                                        );
                                    }
                                    else if (type == "Pressure")
                                    {
                                        // 显示单个 Value
                                        var control = AddKeyValueLoad(
                                        loadItem.Name,
                                        type,
                                        "",
                                        new string[] { "" },
                                        loadParams["value"]?.ToString() ?? "",
                                        loadParams["amplitude"].ToString(),
                                        ampNameList.ToArray(),
                                        stackPanelLoadStatic
                                        );
                                        control.ComboBoxes[0].IsEnabled = false;
                                    }
                                }
                            }
                        }
                        else if (prop.Name.Equals("Load_Implicit", StringComparison.OrdinalIgnoreCase))
                        {
                            // 遍历 Load_Implicit 下的子节点
                            foreach (var loadItem in childObj.Properties())
                            {
                                if (loadItem.Value is JObject loadParams)
                                {
                                    // 先获取当前的 type
                                    string type = loadParams["type"]?.ToString() ?? "";
                                    // ==========================================
                                    // 根据 TYPE 显示不同内容
                                    // ==========================================
                                    if (type == "SurfaceTraction")
                                    {
                                        // 显示 X Y Z
                                        string value = loadParams["x"].ToString() + ',' + loadParams["y"].ToString() + ',' + loadParams["z"].ToString();

                                        AddKeyValueLoad(
                                        loadItem.Name,
                                        type,
                                        loadParams["loadType"].ToString(),
                                        new string[] { "分布力[Pa]", "合力[N]" },
                                        value,
                                        loadParams["amplitude"].ToString(),
                                        ampNameList.ToArray(),
                                        stackPanelLoadImplicit
                                        );
                                    }
                                    else if (type == "Pressure")
                                    {
                                        // 显示单个 Value
                                        var control = AddKeyValueLoad(
                                        loadItem.Name,
                                        type,
                                        "",
                                        new string[] { "" },
                                        loadParams["value"]?.ToString() ?? "",
                                        loadParams["amplitude"].ToString(),
                                        ampNameList.ToArray(),
                                        stackPanelLoadImplicit
                                        );
                                        control.ComboBoxes[0].IsEnabled = false;
                                    }                                  
                                }
                            }
                        }
                        else if (prop.Name.Equals("Load_Thermal", StringComparison.OrdinalIgnoreCase))
                        {
                            // 遍历 Load_Thermal 下的子节点
                            foreach (var loadItem in childObj.Properties())
                            {
                                if (loadItem.Value is JObject loadParams)
                                {
                                    // 先获取当前的 type
                                    string type = loadParams["type"]?.ToString() ?? "";
                                    // ==========================================
                                    // 根据 TYPE 显示不同内容
                                    // ==========================================
                                    if (type == "Convection")
                                    {
                                        AddKeyValueLoadThermal(
                                        loadItem.Name,
                                        type+"[W/(m²·K)]",
                                        loadParams["convectionValue"]?.ToString() ?? "",
                                        loadParams["amplitude1"].ToString(),
                                        ampNameList.ToArray(),
                                        loadParams["sinkTemperature"]?.ToString() ?? "",
                                        loadParams["amplitude2"].ToString(),
                                        ampNameList.ToArray(),
                                        stackPanelLoadThermal
                                        );
                                    }
                                    else if (type == "HeatFlux")
                                    {
                                        string[] loadTypes = new string[] { "热流密度[W/m^2]", "热通量[W]" };
                                        var control = AddKeyValueLoadThermal(
                                        loadItem.Name,
                                        type,
                                        "",
                                        loadParams["loadType"].ToString(),
                                        loadTypes.ToArray(),
                                        loadParams["value"]?.ToString() ?? "",
                                        loadParams["amplitude"].ToString(),
                                        ampNameList.ToArray(),
                                        stackPanelLoadThermal
                                        );
                                        control.TextBoxes[0].IsEnabled = false;
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"加载失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 保存界面数据到JSON文件
        /// </summary>
        private void SaveKnowledge()
        {
            try
            {
                // 1. 初始化JSON根对象
                JObject saveJsonObj = new JObject();

                // 2. 处理 Amplitude 数据（DataGrid表格）
                // 2. 处理 Amplitude 数据（DataGrid表格）→ 适配 3列界面(Key + type + DataGrid)
                JObject amplitudeObj = new JObject();
                foreach (var child in stackPanelAmp.Children)
                {
                    if (child is Grid grid)
                    {
                        // 获取 Key（第0列 TextBlock）
                        string ampKey = (grid.Children[0] as TextBlock)?.Text;
                        if (string.IsNullOrEmpty(ampKey)) continue;

                        // 获取 type（第1列 TextBlock）→ 从界面读取
                        string ampType = (grid.Children[1] as TextBlock)?.Text;
                        if (string.IsNullOrEmpty(ampType))
                            ampType = "PiecewiseLinearFunction"; // 默认值

                        // 获取 DataGrid（第2列）
                        if (grid.Children[2] is DataGrid dataGrid && dataGrid.ItemsSource is List<GridItem> gridItems)
                        {
                            JArray ampArray = new JArray();
                            foreach (var item in gridItems)
                            {
                                // 跳过空行
                                if (string.IsNullOrEmpty(item.Name) && string.IsNullOrEmpty(item.Value))
                                    continue;

                                // 转换为 [x, y] 数组
                                JArray rowArray = new JArray();
                                if (double.TryParse(item.Name, out double x))
                                    rowArray.Add(x);
                                else
                                    rowArray.Add(item.Name);

                                if (double.TryParse(item.Value, out double y))
                                    rowArray.Add(y);
                                else
                                    rowArray.Add(item.Value);

                                ampArray.Add(rowArray);
                            }

                            // 构建格式：type + value
                            JObject ampItemObj = new JObject();
                            ampItemObj["type"] = ampType;
                            ampItemObj["value"] = ampArray;

                            amplitudeObj[ampKey] = ampItemObj;
                        }
                    }
                }
                saveJsonObj["Amplitude"] = amplitudeObj;

                // 3. 处理 Material 数据（ComboBox）
                JObject materialObj = new JObject();
                foreach (var child in stackPanelMat.Children)
                {
                    if (child is Grid grid)
                    {
                        string matKey = (grid.Children[0] as TextBlock)?.Text;
                        if (string.IsNullOrEmpty(matKey)) continue;

                        if (grid.Children[1] is ComboBox cbo)
                        {
                            materialObj[matKey] = cbo.SelectedItem?.ToString() ?? "";
                        }
                    }
                }
                saveJsonObj["Material"] = materialObj;

                // 4. 处理 Mesh 数据（TextBox）
                JObject meshObj = new JObject();
                foreach (var child in stackPanelMesh.Children)
                {
                    if (child is Grid grid)
                    {
                        string meshKey = (grid.Children[0] as TextBlock)?.Text;
                        if (string.IsNullOrEmpty(meshKey)) continue;

                        if (grid.Children[1] is TextBox tb)
                        {
                            // 尝试转换为数值类型（保持JSON原有格式）
                            if (int.TryParse(tb.Text, out int meshInt))
                                meshObj[meshKey] = meshInt;
                            else if (double.TryParse(tb.Text, out double meshDouble))
                                meshObj[meshKey] = meshDouble;
                            else
                                meshObj[meshKey] = tb.Text;
                        }
                    }
                }
                saveJsonObj["Mesh"] = meshObj;

                // 5. 处理 Load_Static 数据
                JObject loadStaticObj = ProcessLoadGrid(stackPanelLoadStatic, "Load_Static");
                saveJsonObj["Load_Static"] = loadStaticObj;

                // 6. 处理 Load_Implicit 数据
                JObject loadImplicitObj = ProcessLoadGrid(stackPanelLoadImplicit, "Load_Implicit");
                saveJsonObj["Load_Implicit"] = loadImplicitObj;

                // 7. 处理 Load_Thermal 数据
                JObject loadThermalObj = ProcessThermalLoadGrid(stackPanelLoadThermal);
                saveJsonObj["Load_Thermal"] = loadThermalObj;

                // 8. 保存到JSON文件（格式化输出，保持可读性）
                string jsonStr = JsonConvert.SerializeObject(saveJsonObj, Formatting.Indented);
                File.WriteAllText(absPath + "\\script\\Script\\knowledgeLibrary.json", jsonStr, System.Text.Encoding.UTF8);

                MessageBox.Show("数据保存成功！", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"保存失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void update_Click(object sender, RoutedEventArgs e)
        {
            LoadKnowledge();
        }
        //转成 List<DataGridRowModel>
        // 安全转换：从 JToken → 自动转成 List<GridItem>
        private List<GridItem> ConvertJTokenToGridItems(JToken token)
        {
            var list = new List<GridItem>();

            // 先判断是不是数组
            if (token is JArray array)
            {
                foreach (var item in array)
                {
                    if (item is JArray row && row.Count >= 2)
                    {
                        list.Add(new GridItem
                        {
                            Name = row[0].ToString(),
                            Value = row[1].ToString()
                        });
                    }
                }
            }

            return list;
        }    

        /// <summary>
        /// 处理 Load_Static / Load_Implicit 类型的Grid数据
        /// </summary>
        /// <param name="stackPanel">目标StackPanel</param>
        /// <param name="loadType">负载类型（仅日志用）</param>
        /// <returns>构建后的JObject</returns>
        private JObject ProcessLoadGrid(StackPanel stackPanel, string loadType)
        {
            JObject loadObj = new JObject();
            foreach (var child in stackPanel.Children)
            {
                if (child is Grid grid)
                {
                    // 获取Key（第0列）
                    string loadKey = (grid.Children[0] as TextBlock)?.Text;
                    if (string.IsNullOrEmpty(loadKey)) continue;

                    // 获取Type（第1列）
                    string type = (grid.Children[1] as TextBlock)?.Text ?? "";

                    // 获取TextBox值（第2列）
                    string textValue = (grid.Children[2] as TextBox)?.Text ?? "";

                    // 获取ComboBox值（第3列）
                    string comboValue = (grid.Children[3] as ComboBox)?.SelectedItem?.ToString() ?? "";

                    // 构建子对象
                    JObject loadItemObj = new JObject();
                    loadItemObj["type"] = type;

                    // 根据Type解析值
                    if (type == "SurfaceTraction")
                    {
                        // 拆分 X,Y,Z
                        string[] values = textValue.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                        double x = values.Length > 0 ? double.TryParse(values[0], out double xVal) ? xVal : 0 : 0;
                        double y = values.Length > 1 ? double.TryParse(values[1], out double yVal) ? yVal : 0 : 0;
                        double z = values.Length > 2 ? double.TryParse(values[2], out double zVal) ? zVal : 0 : 0;

                        loadItemObj["x"] = x;
                        loadItemObj["y"] = y;
                        loadItemObj["z"] = z;
                    }
                    else if (type == "Pressure")
                    {
                        // 单个Value值
                        if (double.TryParse(textValue, out double pressureVal))
                            loadItemObj["value"] = pressureVal;
                        else
                            loadItemObj["value"] = textValue;
                    }

                    // 添加amplitude
                    loadItemObj["amplitude"] = comboValue;

                    loadObj[loadKey] = loadItemObj;
                }
            }
            return loadObj;
        }

        /// <summary>
        /// 处理 Load_Thermal 类型的Grid数据
        /// </summary>
        /// <param name="stackPanel">目标StackPanel</param>
        /// <returns>构建后的JObject</returns>
        private JObject ProcessThermalLoadGrid(StackPanel stackPanel)
        {
            JObject thermalObj = new JObject();
            foreach (var child in stackPanel.Children)
            {
                if (child is Grid grid)
                {
                    // 获取Key（第0列）
                    string thermalKey = (grid.Children[0] as TextBlock)?.Text;
                    if (string.IsNullOrEmpty(thermalKey)) continue;

                    // 获取Type（第1列）
                    string type = (grid.Children[1] as TextBlock)?.Text ?? "";

                    // 各列控件值
                    string tbVal1 = (grid.Children[2] as TextBox)?.Text ?? "";
                    string cboVal1 = (grid.Children[3] as ComboBox)?.SelectedItem?.ToString() ?? "";
                    string tbVal2 = (grid.Children[4] as TextBox)?.Text ?? "";
                    string cboVal2 = (grid.Children[5] as ComboBox)?.SelectedItem?.ToString() ?? "";

                    // 构建子对象
                    JObject thermalItemObj = new JObject();
                    thermalItemObj["type"] = type;

                    if (type == "Convection")
                    {
                        // 对流参数：convectionValue + amplitude1 + sinkTemperature + amplitude2
                        if (double.TryParse(tbVal1, out double convVal))
                            thermalItemObj["convectionValue"] = convVal;
                        else
                            thermalItemObj["convectionValue"] = tbVal1;

                        thermalItemObj["amplitude1"] = cboVal1;

                        if (double.TryParse(tbVal2, out double sinkTemp))
                            thermalItemObj["sinkTemperature"] = sinkTemp;
                        else
                            thermalItemObj["sinkTemperature"] = tbVal2;

                        thermalItemObj["amplitude2"] = cboVal2;
                    }
                    else if (type == "HeatFlux")
                    {
                        // 热流密度参数：loadType + value + amplitude
                        thermalItemObj["loadType"] = cboVal1; // 第4列ComboBox是loadType

                        if (double.TryParse(tbVal2, out double heatVal))
                            thermalItemObj["value"] = heatVal;
                        else
                            thermalItemObj["value"] = tbVal2;

                        thermalItemObj["amplitude"] = cboVal2;
                    }

                    thermalObj[thermalKey] = thermalItemObj;
                }
            }
            return thermalObj;
        }

        private void saveData_Click(object sender, RoutedEventArgs e)
        {
            SaveKnowledge();
        }
    }
}
