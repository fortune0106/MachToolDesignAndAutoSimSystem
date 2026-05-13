using System;
using System.Collections.Generic;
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
using System.Windows.Navigation;
using System.Windows.Shapes;
using MainPage.ViewModels;

namespace MainPage.Views
{
    /// <summary>
    /// SimulationPage.xaml 的交互逻辑
    /// </summary>
    public partial class SimulationPage : Page
    {
        public SimulationPage(SimulationPageViewModel viewModel)
        {
            InitializeComponent();
            this.DataContext = viewModel;

            // 绑定命令执行事件
            if (viewModel != null)
            {
                viewModel.OpenAutoSimulationStorageRequested += ViewModel_OpenAutoSimulationStorageRequested;
            }
        }

        // 事件处理：窗口显示在按钮正下方
        private void ViewModel_OpenAutoSimulationStorageRequested(object sender, EventArgs e)
        {
            // 获取按钮屏幕坐标
            var btn = this.AutoSimButton;
            var point = btn.PointToScreen(new Point(0, btn.ActualHeight));

            // 创建并显示窗口（假设MachineAutoSim.MainWindow为Window类型）
            var win = new MachineAutoSim.MainWindow();
            win.WindowStartupLocation = WindowStartupLocation.Manual;
            win.Left = point.X;
            win.Top = point.Y;
            win.Show();
        }
    }
}
