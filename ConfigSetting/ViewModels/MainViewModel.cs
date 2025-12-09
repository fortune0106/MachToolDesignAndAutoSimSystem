using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ConfigSetting.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Forms;
using MessageBox = System.Windows.MessageBox;

namespace ConfigSetting.ViewModels
{
    class MainViewModel : ObservableObject
    {

        private string standardAssemblyModelPath;
        private string savePath;


        public RelayCommand SelectSavePathCommand { get; }
        public  RelayCommand SelectStandardAssemblyModelPathCommand { get; }

        public RelayCommand SaveCommand { get; }
        public string StandardAssemblyModelPath { get => standardAssemblyModelPath; set { standardAssemblyModelPath = value; OnPropertyChanged(); } }
        public string SavePath { get => savePath; set { savePath = value; OnPropertyChanged(); } }

        public MainViewModel()
        {
            SelectSavePathCommand = new RelayCommand(SelectSavePath);
            SelectStandardAssemblyModelPathCommand = new RelayCommand(SelectStandardAssemblyModelPath);
            SaveCommand = new RelayCommand(SaveConfig);
            IConfigSettingService configSettingService = new ConfigSettingService();
            SavePath= configSettingService.LoadSettingPath("SavePath");
            StandardAssemblyModelPath = configSettingService.LoadSettingPath("StandardAssemblyPath");
        }

        public void SaveConfig()
        {
            try
            {
                IConfigSettingService configSettingService = new ConfigSettingService();
                configSettingService.SaveSettingPath("SavePath", SavePath);
                configSettingService.SaveSettingPath("StandardAssemblyPath", StandardAssemblyModelPath);
                MessageBox.Show($"成功保存配置文件", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"保存配置文件错误,{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            
        }
        public void SelectSavePath()
        {
            string browserPath = SelectNewSpacifiactionPath();
            if (!string.IsNullOrEmpty(browserPath))
                SavePath = browserPath;
        }
        public void SelectStandardAssemblyModelPath()
        {
            string browserPath = SelectNewSpacifiactionPath();
            if (!string.IsNullOrEmpty(browserPath))
                StandardAssemblyModelPath = browserPath;
        }

        private string SelectNewSpacifiactionPath()
        {
            string browserPath = "";
            try
            {
                using (var dialog = new FolderBrowserDialog())
                {
                    if (dialog.ShowDialog() == DialogResult.OK)
                    {
                        browserPath = dialog.SelectedPath;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"选择路径错误,{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            return browserPath;
        }
    }
}
