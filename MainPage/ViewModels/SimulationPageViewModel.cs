using MainPage.Models;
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
                        exePath = Path.GetDirectoryName(savePath)+ "\\MachineAutoSim0401\\MachineAutoSim\\MachineAutoSim\\bin\\Debug\\MachineAutoSim.exe";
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
            string configPath = Path.Combine(PathConfig.DataDirectory, "chooseresult.json");
            if (!File.Exists(configPath))
            {
                return;
            }
            string jsonContent = File.ReadAllText(configPath);
            var wrapper = Newtonsoft.Json.JsonConvert.DeserializeObject< Dictionary<string, string>>(jsonContent);
            string model=wrapper["AssemblyType"] +"_"+ wrapper["Specification"];
            string dataPath = "";
            var lines = File.ReadAllLines(PathConfig.SaveSettingFile);
            foreach (var line in lines)
            {
                if (line.StartsWith("SavePath=", StringComparison.OrdinalIgnoreCase))
                {
                    dataPath = line.Substring("SavePath=".Length).Trim();
                    break;
                }
            }
            dataPath = dataPath+"/Simple/"+model+"/save/"+model+ "-modify/result.json";
            jsonContent=File.ReadAllText(dataPath);
            var rawDic = JObject.Parse(jsonContent);
            if (rawDic == null || rawDic.Count == 0)
            {
                return;
            }
            string result = "整机应力：" + rawDic["整机应力"]["MISES"][0].ToString();
            result += "\n整机变形：" + rawDic["整机变形"]["Displacement"][0].ToString();
            MessageBox.Show(
                        result,
                        "仿真结果",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
        }
    }
}
