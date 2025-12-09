using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using MainPage.ViewModels;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
namespace MainPage.Views
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            // 设置 ViewModel
            this.DataContext = new MainWindowViewModel();

            // 订阅 ViewModel 事件（可选）
            if (this.DataContext is MainWindowViewModel viewModel)
            {
                viewModel.OnNewProjectRequested += ViewModel_OnNewProjectRequested;
                viewModel.OnManualRequested += ViewModel_OnManualRequested;
                viewModel.OnAboutRequested += ViewModel_OnAboutRequested;
                viewModel.OnThermalSimulationRequested += ViewModel_OnThermalSimulationRequested;
                viewModel.OnMBSSimulationRequested += ViewModel_OnMBSSimulationRequested;
                viewModel.OnStiffnessSimulationRequested += ViewModel_OnStiffnessSimulationRequested;
                viewModel.OnPrecisionSimulationRequested += ViewModel_OnPrecisionSimulationRequested;
                viewModel.OnViewRequested += ViewModel_OnViewRequested;
            }
        }

        // 确保 MainWindow.xaml 文件存在，并且 MainWindow.xaml 的 x:Class 属性为 "MainPage.Views.MainWindow"
        // 如果你是手动创建的 .cs 文件，请在 MainWindow.xaml 文件中添加如下内容：
        // <Window x:Class="MainPage.Views.MainWindow" ... >

        private void ViewModel_OnNewProjectRequested(object sender, System.EventArgs e)
        {
            MessageBox.Show("新建项目 - 待实现建模模式激活", "建模", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ViewModel_OnManualRequested(object sender, System.EventArgs e)
        {
            MessageBox.Show("打开使用说明文档...", "帮助", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ViewModel_OnAboutRequested(object sender, System.EventArgs e)
        {
            MessageBox.Show("机床正向设计创新技术平台 v1.0\n\n基于 C# WPF + MVVM 框架", "关于", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ViewModel_OnThermalSimulationRequested(object sender, System.EventArgs e)
        {
            MessageBox.Show("启动热分析仿真模块...", "仿真", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ViewModel_OnMBSSimulationRequested(object sender, System.EventArgs e)
        {
            MessageBox.Show("启动 MBS（多体系统）仿真...", "仿真", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ViewModel_OnStiffnessSimulationRequested(object sender, System.EventArgs e)
        {
            MessageBox.Show("启动刚度仿真...", "仿真", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ViewModel_OnPrecisionSimulationRequested(object sender, System.EventArgs e)
        {
            MessageBox.Show("启动精度分析仿真...", "仿真", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ViewModel_OnViewRequested(object sender, System.EventArgs e)
        {
            MessageBox.Show("切换主内容视图...", "视图", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
