using MainPage.Models;
using MainPage.Services;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace MainPage.ViewModels
{
    /// <summary>
    /// 静动热仿真页面的 ViewModel
    /// 用来管理仿真条件、自动化仿真等功能
    /// </summary>
    public class SimulationPageViewModel : ViewModelBase
    {
        public ICommand OpenSimulationConditionStorageCommand { get; }
        public ICommand OpenAutoSimulationStorageCommand { get; }
        public ICommand SimulationResultCommand { get; }

        public SimulationPageViewModel()
        {
            OpenSimulationConditionStorageCommand = new RelayCommand(_ => OpenMachineSim());
            OpenAutoSimulationStorageCommand = new RelayCommand(a => OpenAutoSimulationStorage());
            SimulationResultCommand = new RelayCommand(b => ShowSimulationResult());

        }

        private void OpenMachineSim()
        {
            try
            {
                var exePath = ResolveSimulatorExePath();
                if (!File.Exists(exePath))
                {
                    MessageBox.Show(
                        "未找到 WinFormsApp.exe。请先编译 WinFormsApp12 项目，或确认 MainPage 输出目录下 WinFormsApp12 文件夹已完整复制。",
                        "启动失败",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                var startInfo = new ProcessStartInfo
                {
                    FileName = exePath,
                    WorkingDirectory = Path.GetDirectoryName(exePath),
                    UseShellExecute = true
                };

                Process.Start(startInfo);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"启动 MachineSim 失败：{ex.Message}",
                    "错误",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        public string ResolveSimulatorExePath()
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;

            var candidateRelativePaths = new[]
            {
                @"WinFormsApp12\bin\Debug\net8.0-windows\WinFormsApp.exe",
                @"WinFormsApp12\bin\Release\net8.0-windows\WinFormsApp.exe"
            };

            foreach (var relative in candidateRelativePaths)
            {
                var path = Path.GetFullPath(Path.Combine(baseDir, relative));
                if (File.Exists(path))
                {
                    return path;
                }
            }

            // Fallback: search relative to repository-style layouts from current output folder.
            var fallbackRelativePaths = new[]
            {
                @"..\..\..\WinFormsApp12\bin\Debug\net8.0-windows\WinFormsApp.exe",
                @"..\..\..\WinFormsApp12\bin\Release\net8.0-windows\WinFormsApp.exe",
                @"..\..\..\..\WinFormsApp12\bin\Debug\net8.0-windows\WinFormsApp.exe",
                @"..\..\..\..\WinFormsApp12\bin\Release\net8.0-windows\WinFormsApp.exe"
            };

            foreach (var relative in fallbackRelativePaths)
            {
                var path = Path.GetFullPath(Path.Combine(baseDir, relative));
                if (File.Exists(path))
                {
                    return path;
                }
            }

            return string.Empty;
        }

        private void OpenAutoSimulationStorage()
        {
            try
            {
                string exePath = "";
                var lines = File.ReadAllLines(PathConfig.SaveSettingFile);
                foreach (var line in lines)
                {
                    if (line.StartsWith("SavePath=", StringComparison.OrdinalIgnoreCase))
                    {
                        string savePath = line.Substring("SavePath=".Length).Trim();
                        exePath = Path.GetDirectoryName(savePath)+ "\\MachineAutoSim\\MachineAutoSim\\bin\\Debug\\MachineAutoSim.exe";
                        break;
                    }
                }
                if (File.Exists(exePath)) 
                {
                    var startInfo = new ProcessStartInfo
                    {
                        FileName = exePath,
                        WorkingDirectory = Path.GetDirectoryName(exePath),
                        UseShellExecute = true
                    };

                    Process.Start(startInfo);
                }
                else
                {
                    MessageBox.Show(
                        "启动自动仿真失败。",
                        "启动失败",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"启动 MachineAutoSim 失败：{ex.Message}",
                    "错误",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }
        }

        private void ShowSimulationResult()
        {
            try
            {
                // 创建自定义对话框内容
                var comboBox = new ComboBox
                {
                    Width = 200,
                    Margin = new Thickness(5),
                    SelectedIndex = 0
                };
                comboBox.Items.Add(new ComboBoxItem { Content = "静力学仿真", Tag = "Static" });
                comboBox.Items.Add(new ComboBoxItem { Content = "动力学仿真", Tag = "Dynamic" });
                comboBox.Items.Add(new ComboBoxItem { Content = "热力学仿真", Tag = "Thermal" });

                // 创建确定按钮
                var okButton = new Button
                {
                    Content = "确定",
                    Width = 80,
                    Margin = new Thickness(0, 0, 10, 0),
                    IsDefault = true
                };

                // 创建取消按钮
                var cancelButton = new Button
                {
                    Content = "取消",
                    Width = 80,
                    IsCancel = true
                };

                // 创建按钮面板
                var buttonPanel = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 20, 0, 0)
                };
                buttonPanel.Children.Add(okButton);
                buttonPanel.Children.Add(cancelButton);

                // 创建主面板
                var mainPanel = new StackPanel
                {
                    Margin = new Thickness(20)
                };
                mainPanel.Children.Add(new TextBlock
                {
                    Text = "请选择要查看的仿真结果：",
                    Margin = new Thickness(0, 0, 0, 15),
                    FontSize = 14
                });
                mainPanel.Children.Add(comboBox);
                mainPanel.Children.Add(buttonPanel);

                // 创建对话框
                var dialog = new Window
                {
                    Title = "选择仿真类型",
                    Width = 320,
                    Height = 200,
                    WindowStartupLocation = WindowStartupLocation.CenterOwner,
                    ResizeMode = ResizeMode.NoResize,
                    Owner = Application.Current.MainWindow,
                    Content = mainPanel
                };

                string selectedType = null;

                okButton.Click += (s, e) =>
                {
                    var selectedItem = comboBox.SelectedItem as ComboBoxItem;
                    if (selectedItem != null)
                    {
                        selectedType = selectedItem.Tag.ToString();
                        dialog.DialogResult = true;
                        dialog.Close();
                    }
                    else
                    {
                        MessageBox.Show(dialog, "请选择仿真类型！", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                };

                cancelButton.Click += (s, e) =>
                {
                    dialog.DialogResult = false;
                    dialog.Close();
                };

                // 显示对话框并检查结果
                var result = dialog.ShowDialog();
                if (result != true || selectedType == null)
                {
                    return; // 用户取消了选择
                }

                // 根据选择的类型显示对应的结果
                switch (selectedType)
                {
                    case "Static":
                        ShowStaticSimulationResult();
                        break;
                    case "Dynamic":
                        ShowDynamicSimulationResult();
                        break;
                    case "Thermal":
                        ShowThermalSimulationResult();
                        break;
                    default:
                        MessageBox.Show("未知的仿真类型！", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                        break;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"查看仿真结果失败：{ex.Message}",
                    "错误",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 显示静力学仿真结果
        /// </summary>
        private void ShowStaticSimulationResult()
        {
            string configPath = Path.Combine(PathConfig.DataDirectory, "chooseresult.json");
            if (!File.Exists(configPath))
            {
                MessageBox.Show("未找到仿真配置文件！", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string jsonContent = File.ReadAllText(configPath);
            var wrapper = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, string>>(jsonContent);
            string model = wrapper["AssemblyType"] + "_" + wrapper["Specification"];

            string dataPath = GetDataSavePath();
            if (string.IsNullOrEmpty(dataPath))
            {
                MessageBox.Show("未找到数据保存路径配置！", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            //D:\07project\SaveModels\Simple\YKV20100_01\save\YKV20100_01-modify
            dataPath = dataPath + "\\Simple\\" + model + "\\save\\" + model + "-modify\\result.json";

            if (!File.Exists(dataPath))
            {
                MessageBox.Show($"未找到静力学仿真结果文件！\n{dataPath}", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            jsonContent = File.ReadAllText(dataPath);
            var rawDic = JObject.Parse(jsonContent);

            if (rawDic == null || rawDic.Count == 0)
            {
                MessageBox.Show("仿真结果数据为空！", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string result = "\n";
            result += "整机应力：" + (rawDic["整机应力"]?["MISES"]?[0]?.ToString() ?? "N/A") + "\n";
            result += "整机变形：" + (rawDic["整机变形"]?["Displacement"]?[0]?.ToString() ?? "N/A" ) + "\n";
            result += "床身应力：" + (rawDic["床身应力"]?["MISES"]?[0]?.ToString() ?? "N/A") + "\n";
            result += "床身变形：" + (rawDic["床身变形"]?["Displacement"]?[0]?.ToString() ?? "N/A") + "\n";
            result += "床鞍应力：" + (rawDic["床鞍应力"]?["MISES"]?[0]?.ToString() ?? "N/A") + "\n";
            result += "床鞍变形：" + (rawDic["床鞍变形"]?["Displacement"]?[0]?.ToString() ?? "N/A") + "\n";
            result += "立柱应力：" + (rawDic["立柱应力"]?["MISES"]?[0]?.ToString() ?? "N/A") + "\n";
            result += "立柱变形：" + (rawDic["立柱变形"]?["Displacement"]?[0]?.ToString() ?? "N/A" ) + "\n";
            result += "滑板应力：" + (rawDic["滑板应力"]?["MISES"]?[0]?.ToString() ?? "N/A") + "\n";
            result += "滑板变形：" + (rawDic["滑板变形"]?["Displacement"]?[0]?.ToString() ?? "N/A");

            MessageBox.Show(result, "静力学仿真结果", MessageBoxButton.OK, MessageBoxImage.None);
        }

        /// <summary>
        /// 显示动力学仿真结果
        /// </summary>
        private void ShowDynamicSimulationResult()
        {
            string configPath = Path.Combine(PathConfig.DataDirectory, "chooseresult.json");
            if (!File.Exists(configPath))
            {
                MessageBox.Show("未找到仿真配置文件！", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string jsonContent = File.ReadAllText(configPath);
            var wrapper = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, string>>(jsonContent);
            string model = wrapper["AssemblyType"] + "_" + wrapper["Specification"];

            string dataPath = GetDataSavePath();
            if (string.IsNullOrEmpty(dataPath))
            {
                MessageBox.Show("未找到数据保存路径配置！", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            string jsonPath = dataPath + "\\Implicit\\" + model + "\\save\\" + model + "-modify\\result.json";
            // 动力学仿真结果路径 
            //D:\07project\SaveModels\Implicit\YKV20100_01\save\YKV20100_01-modify\Solving\SolvingDomain\result
            dataPath = dataPath + "\\Implicit\\" + model + "\\save\\" + model + "-modify\\Solving\\SolvingDomain\\result";
            if (!Directory.Exists(dataPath))
            {
                MessageBox.Show($"未找到动力学仿真结果txt文件！\n{dataPath}\n请确认动力学仿真已完成。",
                    "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (!File.Exists(jsonPath))
            {
                MessageBox.Show($"未找到静力学仿真结果json文件！\n{jsonPath}", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            EigenDataProcessor eigen = new EigenDataProcessor();
            jsonContent = eigen.ProcessFirstTxtFile(dataPath);
            string jsonDataContent = File.ReadAllText(jsonPath);
            var rawDic = JObject.Parse(jsonContent);
            var rawJsonDic = JObject.Parse(jsonDataContent);

            if ((rawDic == null || rawDic.Count == 0)||(rawJsonDic==null||rawJsonDic.Count==0))
            {
                MessageBox.Show("仿真结果数据为空！", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            List<Dictionary<string, string>> rawList = rawDic["modal_data"]
                .Select(item => ((JObject)item).ToObject<Dictionary<string, string>>())
                .ToList();
            string result = "\n";
            for (int i=0;i<rawList.Count;i++) 
            {
                result += "第"+(i+1)+"阶模态频率：" +rawList[i]["col_2"] + "\n";
            }
            result += "整机变形：" + (rawJsonDic["整机变形"]?["Displacement"]?[0]?.ToString() ?? "N/A") + "\n";
            

            MessageBox.Show(result, "动力学仿真结果", MessageBoxButton.OK, MessageBoxImage.None);
        }

        /// <summary>
        /// 显示热力学仿真结果
        /// </summary>
        private void ShowThermalSimulationResult()
        {
            string configPath = Path.Combine(PathConfig.DataDirectory, "chooseresult.json");
            if (!File.Exists(configPath))
            {
                MessageBox.Show("未找到仿真配置文件！", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string jsonContent = File.ReadAllText(configPath);
            var wrapper = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, string>>(jsonContent);
            string model = wrapper["AssemblyType"] + "_" + wrapper["Specification"];

            string dataPath = GetDataSavePath();
            if (string.IsNullOrEmpty(dataPath))
            {
                MessageBox.Show("未找到数据保存路径配置！", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // 热力学仿真结果路径
            //D:\07project\SaveModels\Thermal\YKV20100_01\save\YKV20100_01-modify\Solving\ThermalWorkbench\result
            //dataPath = dataPath + "\\Thermal\\" + model + "\\save\\" + model + "-modify\\Solving\\ThermalWorkbench\\result";
            dataPath = dataPath + "\\Thermal\\" + model + "\\save\\" + model + "-modify\\result.json";

            //if (!Directory.Exists(dataPath))
            //{
            //    MessageBox.Show($"未找到热力学仿真结果文件！\n{dataPath}\n请确认热力学仿真已完成。",
            //        "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
            //    return;
            //}
            if (!File.Exists(dataPath))
            {
                MessageBox.Show($"未找到热力学仿真结果文件！\n{dataPath}\n请确认热力学仿真已完成。",
                    "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            EigenDataProcessor eigen = new EigenDataProcessor();
            jsonContent=eigen.ProcessFirstTxtFile(dataPath);
            var rawDic = JObject.Parse(jsonContent);

            if (rawDic == null || rawDic.Count == 0)
            {
                MessageBox.Show("仿真结果数据为空！", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string result = "\n";
            result += "整机温度最大值：" + (rawDic["整机应力"]?["MISES"]?[0]?.ToString() ?? "N/A") + " °C\n";
            result += "整机变形最大值：" + (rawDic["整机变形"]?["Displacement"]?[0]?.ToString() ?? "N/A") + " °C\n";

            MessageBox.Show(result, "热力学仿真结果", MessageBoxButton.OK, MessageBoxImage.None);
        }

        /// <summary>
        /// 获取数据保存路径
        /// </summary>
        private string GetDataSavePath()
        {
            if (!File.Exists(PathConfig.SaveSettingFile))
            {
                return string.Empty;
            }

            var lines = File.ReadAllLines(PathConfig.SaveSettingFile);
            foreach (var line in lines)
            {
                if (line.StartsWith("SavePath=", StringComparison.OrdinalIgnoreCase))
                {
                    return line.Substring("SavePath=".Length).Trim();
                }
            }

            return string.Empty;
        }
    }
}
