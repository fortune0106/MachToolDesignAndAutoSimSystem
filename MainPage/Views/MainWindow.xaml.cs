using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using MainPage.ViewModels;
using MainPage.Models;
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
        // 构造函数
        public MainWindow()
        {
            // 自动加载和初始化 XAML 文件里的界面控件。
            InitializeComponent();

            // DataContext 由 App.xaml.cs 中的容器设置
            // 事件订阅也在 App.xaml.cs 中通过 InitializeWindow 方法完成
        }

        /// <summary>
        /// 初始化窗口（由 App.xaml.cs 调用，在 DataContext 设置后）
        /// </summary>
        public void InitializeWindow()
        {
            // 订阅 ViewModel 事件
            if (this.DataContext is MainWindowViewModel viewModel)
            {
                viewModel.OnNewProjectRequested += ViewModel_OnNewProjectRequested;
                viewModel.OnManualRequested += ViewModel_OnManualRequested;
                viewModel.OnAboutRequested += ViewModel_OnAboutRequested;
                viewModel.OnThermalSimulationRequested += ViewModel_OnThermalSimulationRequested;
                viewModel.OnMBSSimulationRequested += ViewModel_OnMBSSimulationRequested;
                viewModel.OnStiffnessSimulationRequested += ViewModel_OnStiffnessSimulationRequested;
                viewModel.OnPrecisionSimulationRequested += ViewModel_OnPrecisionSimulationRequested;
                viewModel.OnConnectDatabaseRequested += ViewModel_OnConnectDatabaseRequested;
                viewModel.OnConnectKnowledgebaseRequested += ViewModel_OnConnectKnowledgebaseRequested;
                viewModel.OnConnectModelbaseRequested += ViewModel_OnConnectModelbaseRequested;
                viewModel.OnStructuralModelingRequested += ViewModel_OnStructuralModelingRequested;
                viewModel.OnMultibodySimulationRequested += ViewModel_OnMultibodySimulationRequested;
                viewModel.OnAccuracyAllocationRequested += ViewModel_OnAccuracyAllocationRequested;
                viewModel.OnViewRequested += ViewModel_OnViewRequested;
            }
        }

        /// <summary>
        /// 退出按钮点击事件
        /// </summary>
        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }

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
            // 检查是否已经打开了静动热仿真页面
            foreach (TabItem tab in MainTabControl.Items)
            {
                if (tab.Header.ToString() == "静动热仿真")
                {
                    // 已存在，切换到该标签页
                    MainTabControl.SelectedItem = tab;
                    return;
                }
            }

            // 创建新标签页
            var tabItem = new TabItem
            {
                Header = "静动热仿真",
                Style = (Style)FindResource("CloseableTabItemStyle")
            };

            // 创建 SimulationPage 实例作为内容
            var simulationPage = App.GetService<SimulationPage>();
            
            // 用 Frame 承载 Page
            var frame = new Frame
            {
                Content = simulationPage,
                NavigationUIVisibility = System.Windows.Navigation.NavigationUIVisibility.Hidden
            };
            tabItem.Content = frame;

            // 添加到 TabControl
            MainTabControl.Items.Add(tabItem);

            // 切换到新标签页
            MainTabControl.SelectedItem = tabItem;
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

        /// <summary>
        /// 连接数据库时添加新标签页
        /// </summary>
        private void ViewModel_OnConnectDatabaseRequested(object sender, System.EventArgs e)
        {
            // 检查是否已存在数据库标签页
            foreach (TabItem existingTab in MainTabControl.Items)
            {
                if (existingTab.Header?.ToString() == "数据库")
                {
                    // 已存在，切换到该标签页
                    MainTabControl.SelectedItem = existingTab;
                    return;
                }
            }

            // 创建新标签页（使用可关闭样式）
            var tabItem = new TabItem
            {
                Header = "数据库",
                Style = (Style)FindResource("CloseableTabItemStyle")
            };

            // 创建 DataBasePage 实例作为内容
            var databasePage = App.GetService<DataBasePage>();
            
            // 用 Frame 承载 Page，或直接使用 Page 的内容
            var frame = new Frame
            {
                Content = databasePage,
                NavigationUIVisibility = System.Windows.Navigation.NavigationUIVisibility.Hidden
            };
            tabItem.Content = frame;

            // 添加到 TabControl
            MainTabControl.Items.Add(tabItem);

            // 切换到新标签页
            MainTabControl.SelectedItem = tabItem;
        }

        /// <summary>
        /// 打开结构建模时添加新标签页
        /// </summary>
        private void ViewModel_OnStructuralModelingRequested(object sender, System.EventArgs e)
        {
            // 检查是否已存在结构建模标签页
            foreach (TabItem existingTab in MainTabControl.Items)
            {
                if (existingTab.Header?.ToString() == "结构建模")
                {
                    // 已存在，切换到该标签页
                    MainTabControl.SelectedItem = existingTab;
                    return;
                }
            }

            // 创建新标签页（使用可关闭样式）
            var tabItem = new TabItem
            {
                Header = "结构建模",
                Style = (Style)FindResource("CloseableTabItemStyle")
            };

            // 创建 ModelingPage 实例作为内容
            var modelingPage = App.GetService<ModelingPage>();
            
            // 用 Frame 承载 Page
            var frame = new Frame
            {
                Content = modelingPage,
                NavigationUIVisibility = System.Windows.Navigation.NavigationUIVisibility.Hidden
            };
            tabItem.Content = frame;

            // 添加到 TabControl
            MainTabControl.Items.Add(tabItem);

            // 切换到新标签页
            MainTabControl.SelectedItem = tabItem;
        }

        /// <summary>
        /// 连接知识库时添加新标签页
        /// </summary>
        private void ViewModel_OnConnectKnowledgebaseRequested(object sender, System.EventArgs e)
        {
            // 检查是否已存在知识库标签页
            foreach (TabItem existingTab in MainTabControl.Items)
            {
                if (existingTab.Header?.ToString() == "知识库")
                {
                    // 已存在，切换到该标签页
                    MainTabControl.SelectedItem = existingTab;
                    return;
                }
            }

            // 创建新标签页（使用可关闭样式）
            var tabItem = new TabItem
            {
                Header = "知识库",
                Style = (Style)FindResource("CloseableTabItemStyle")
            };

            // 创建 KnowledgeBasePage 实例作为内容
            var knowledgeBasePage = App.GetService<KnowledgeBasePage>();
            
            // 用 Frame 承载 Page
            var frame = new Frame
            {
                Content = knowledgeBasePage,
                NavigationUIVisibility = System.Windows.Navigation.NavigationUIVisibility.Hidden
            };
            tabItem.Content = frame;

            // 添加到 TabControl
            MainTabControl.Items.Add(tabItem);

            // 切换到新标签页
            MainTabControl.SelectedItem = tabItem;
        }

        /// <summary>
        /// 连接模型库时添加新标签页
        /// </summary>
        private void ViewModel_OnConnectModelbaseRequested(object sender, System.EventArgs e)
        {
            // 检查是否已存在模型库标签页
            foreach (TabItem existingTab in MainTabControl.Items)
            {
                if (existingTab.Header?.ToString() == "模型库")
                {
                    // 已存在，切换到该标签页
                    MainTabControl.SelectedItem = existingTab;
                    return;
                }
            }

            // 创建新标签页（使用可关闭样式）
            var tabItem = new TabItem
            {
                Header = "模型库",
                Style = (Style)FindResource("CloseableTabItemStyle")
            };

            // 创建 ModelBasePage 实例作为内容
            var modelPage = App.GetService<ModelBasePage>();
            
            // 用 Frame 承载 Page
            var frame = new Frame
            {
                Content = modelPage,
                NavigationUIVisibility = System.Windows.Navigation.NavigationUIVisibility.Hidden
            };
            tabItem.Content = frame;

            // 添加到 TabControl
            MainTabControl.Items.Add(tabItem);

            // 切换到新标签页
            MainTabControl.SelectedItem = tabItem;
        }

        /// <summary>
        /// 双击打开最近项目
        /// </summary>
        private void RecentProjectsList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (RecentProjectsList.SelectedItem is RecentProjectItem selectedProject)
            {
                MessageBox.Show($"打开项目: {selectedProject.FileName}\n路径: {selectedProject.FilePath}", 
                    "打开项目", MessageBoxButton.OK, MessageBoxImage.Information);
                
                // TODO: 实际打开项目文件的逻辑
            }
        }

        private void ViewModel_OnMultibodySimulationRequested(object sender, EventArgs e)
        {
            // 检查是否已经打开了多体仿真页面
            foreach (TabItem tab in MainTabControl.Items)
            {
                if (tab.Header.ToString() == "多体仿真")
                {
                    // 已存在，切换到该标签页
                    MainTabControl.SelectedItem = tab;
                    return;
                }
            }

            // 创建新标签页
            var tabItem = new TabItem
            {
                Header = "多体仿真",
                Style = (Style)FindResource("CloseableTabItemStyle")
            };

            // 创建 MultibodySimulationPage 实例作为内容
            var simulationPage = App.GetService<MultibodySimulationPage>();
            
            // 用 Frame 承载 Page
            var frame = new Frame
            {
                Content = simulationPage,
                NavigationUIVisibility = System.Windows.Navigation.NavigationUIVisibility.Hidden
            };
            tabItem.Content = frame;

            // 添加到 TabControl
            MainTabControl.Items.Add(tabItem);

            // 切换到新标签页
            MainTabControl.SelectedItem = tabItem;
        }

        private void ViewModel_OnAccuracyAllocationRequested(object sender, EventArgs e)
        {
            // 检查是否已经打开了精度分配页面
            foreach (TabItem tab in MainTabControl.Items)
            {
                if (tab.Header.ToString() == "精度分配")
                {
                    // 已存在，切换到该标签页
                    MainTabControl.SelectedItem = tab;
                    return;
                }
            }

            // 创建新标签页
            var tabItem = new TabItem
            {
                Header = "精度分配",
                Style = (Style)FindResource("CloseableTabItemStyle")
            };

            // 创建 AccuracyAllocationPage 实例作为内容
            var accuracyPage = App.GetService<AccuracyAllocationPage>();
            
            // 用 Frame 承载 Page
            var frame = new Frame
            {
                Content = accuracyPage,
                NavigationUIVisibility = System.Windows.Navigation.NavigationUIVisibility.Hidden
            };
            tabItem.Content = frame;

            // 添加到 TabControl
            MainTabControl.Items.Add(tabItem);

            // 切换到新标签页
            MainTabControl.SelectedItem = tabItem;
        }
    }
}
