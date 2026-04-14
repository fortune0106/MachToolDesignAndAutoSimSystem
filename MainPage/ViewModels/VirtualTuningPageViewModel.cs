using MainPage.Models;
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
    public class VirtualTuningPageViewModel : ViewModelBase
    {
        public ICommand OpenVirtualTuningStorageCommand { get; }
        public VirtualTuningPageViewModel()
        {
            OpenVirtualTuningStorageCommand = new RelayCommand(a=> OpenVirtualTuningStorage());
        }
        private void OpenVirtualTuningStorage()
        {
            try
            {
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
                string exePath = Path.GetDirectoryName(dataPath)+"\\GearMachineDT\\voxel.exe";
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
                        "启动虚拟装调失败。",
                        "启动失败",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"启动 GearMachineDT 失败：{ex.Message}",
                    "错误",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }
        }
    }
}
