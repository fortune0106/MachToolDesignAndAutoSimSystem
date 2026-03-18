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

        public SimulationPageViewModel()
        {
            OpenSimulationConditionStorageCommand = new RelayCommand(_ => OpenMachineSim());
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
    }
}
