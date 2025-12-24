using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using MainPage.ViewModels;
using MainPage.Models;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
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
        /// <summary>
        /// 判断是否只有首页（无其他打开的标签）
        /// </summary>
        private bool IsOnlyHomePage => MainTabControl.Items.Count <= 1;

        // 构造函数
        public MainWindow()
        {
            // 自动加载和初始化 XAML 文件里的界面控件。
            InitializeComponent();

            // 订阅窗口加载完成事件
            this.Loaded += MainWindow_Loaded;

            // DataContext 由 App.xaml.cs 中的容器设置
            // 事件订阅也在 App.xaml.cs 中通过 InitializeWindow 方法完成
        }

        /// <summary>
        /// 窗口加载完成事件
        /// </summary>
        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            // 窗口加载完成后，初始隐藏TabPanel（只有首页时）
            UpdateTabPanelVisibility();
        }

        /// <summary>
        /// 初始化窗口（由 App.xaml.cs 调用，在 DataContext 设置后）
        /// </summary>
        public void InitializeWindow()
        {
            // 订阅 ViewModel 事件
            if (this.DataContext is MainWindowViewModel viewModel)
            {
                // 从 Model 读取并设置窗口尺寸
                this.Width = viewModel.Model.WindowWidth;
                this.Height = viewModel.Model.WindowHeight;

                viewModel.OnNewProjectRequested += ViewModel_OnNewProjectRequested;
                viewModel.OnNewPartRequested += ViewModel_OnNewPartRequested;
                viewModel.OnNewSheetMetalRequested += ViewModel_OnNewSheetMetalRequested;
                viewModel.OnNewAssemblyRequested += ViewModel_OnNewAssemblyRequested;
                viewModel.OnNewMultibodyDynamicsRequested += ViewModel_OnNewMultibodyDynamicsRequested;
                viewModel.OnNewAccuracyAllocationRequested += ViewModel_OnNewAccuracyAllocationRequested;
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
        /// 标题栏拖动事件
        /// </summary>
        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                // 双击最大化/还原
                WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
            }
            else
            {
                // 单击拖动
                DragMove();
            }
        }

        /// <summary>
        /// 最小化按钮
        /// </summary>
        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        /// <summary>
        /// 最大化/还原按钮
        /// </summary>
        private void MaximizeButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
            
            // 更新按钮图标
            if (WindowState == WindowState.Maximized)
            {
                MaxRestoreButtonIcon.Text = "❒";
                MaxRestoreButton.ToolTip = "还原";
            }
            else
            {
                MaxRestoreButtonIcon.Text = "□";
                MaxRestoreButton.ToolTip = "最大化";
            }
        }

        /// <summary>
        /// 关闭按钮
        /// </summary>
        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }

        /// <summary>
        /// 新建命令 - 显示新建项目下拉菜单
        /// </summary>
        private void NewCommand_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.ContextMenu != null)
            {
                // 设置ContextMenu的PlacementTarget和DataContext
                button.ContextMenu.PlacementTarget = button;
                button.ContextMenu.DataContext = this.DataContext;
                button.ContextMenu.IsOpen = true;
            }
        }

        /// <summary>
        /// 打开命令
        /// </summary>
        private void OpenCommand_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainWindowViewModel viewModel && viewModel.OpenCommand?.CanExecute(null) == true)
            {
                viewModel.OpenCommand.Execute(null);
            }
        }

        /// <summary>
        /// 保存命令
        /// </summary>
        private void SaveCommand_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainWindowViewModel viewModel && viewModel.SaveCommand?.CanExecute(null) != false)
            {
                viewModel.SaveCommand?.Execute(null);
            }
        }

        /// <summary>
        /// 另存为命令
        /// </summary>
        private void SaveAsCommand_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainWindowViewModel viewModel && viewModel.SaveAsCommand?.CanExecute(null) != false)
            {
                viewModel.SaveAsCommand?.Execute(null);
            }
        }

        /// <summary>
        /// 撤销命令
        /// </summary>
        private void UndoCommand_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainWindowViewModel viewModel && viewModel.UndoCommand?.CanExecute(null) != false)
            {
                viewModel.UndoCommand?.Execute(null);
            }
        }

        /// <summary>
        /// 重做命令
        /// </summary>
        private void RedoCommand_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainWindowViewModel viewModel && viewModel.RedoCommand?.CanExecute(null) != false)
            {
                viewModel.RedoCommand?.Execute(null);
            }
        }

        /// <summary>
        /// 撤销所有命令
        /// </summary>
        private void UndoAllCommand_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainWindowViewModel viewModel && viewModel.UndoAllCommand?.CanExecute(null) != false)
            {
                viewModel.UndoAllCommand?.Execute(null);
            }
        }

        /// <summary>
        /// 退出按钮点击事件
        /// </summary>
        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }

        // ========== 新建区域事件（支持多窗口） ==========
        private void ViewModel_OnNewProjectRequested(object sender, System.EventArgs e)
        {
            CreateNewProjectPage("机床正向设计", typeof(NewMTFDPage));
        }

        private void ViewModel_OnNewPartRequested(object sender, System.EventArgs e)
        {
            CreateNewProjectPage("AI推理", typeof(NewAIPage));
        }

        private void ViewModel_OnNewSheetMetalRequested(object sender, System.EventArgs e)
        {
            CreateNewProjectPage("结构建模", typeof(NewModelingPage));
        }

        private void ViewModel_OnNewAssemblyRequested(object sender, System.EventArgs e)
        {
            CreateNewProjectPage("静动热仿真", typeof(NewCAEPage));
        }

        private void ViewModel_OnNewMultibodyDynamicsRequested(object sender, System.EventArgs e)
        {
            CreateNewProjectPage("多体动力学仿真", typeof(NewMBDPage));
        }

        private void ViewModel_OnNewAccuracyAllocationRequested(object sender, System.EventArgs e)
        {
            CreateNewProjectPage("精度分配", typeof(NewAccuracyPage));
        }

        /// <summary>
        /// 创建新项目页面（支持多窗口，每次都创建新TabItem）
        /// 注：新建项目模块 - 支持多窗口，与工具栏模块独立
        /// </summary>
        private void CreateNewProjectPage(string baseTitle, Type pageType)
        {
            // 生成唯一标题（带编号）
            int count = 1;
            string title = baseTitle;
            foreach (TabItem tab in MainTabControl.Items)
            {
                if (tab.Header?.ToString()?.StartsWith(baseTitle) == true)
                {
                    count++;
                }
            }
            if (count > 1)
            {
                title = $"{baseTitle} ({count})";
            }

            // 创建新标签页
            var tabItem = new TabItem
            {
                Header = title,
                Style = (Style)FindResource("CloseableTabItemStyle")
            };

            // 使用依赖注入创建页面实例
            var page = App.ServiceProvider.GetService(pageType) as Page;
            
            // 用 Frame 承载 Page
            var frame = new Frame
            {
                Content = page,
                NavigationUIVisibility = System.Windows.Navigation.NavigationUIVisibility.Hidden
            };
            tabItem.Content = frame;

            // 添加到 TabControl
            MainTabControl.Items.Add(tabItem);
            MainTabControl.SelectedItem = tabItem;

            // 隐藏首页并显示TabPanel
            HideHomePage();
            ShowTabPanel();
        }

        /// <summary>
        /// 打开工具页面（单例模式，不支持多窗口）
        /// 注：工具栏模块 - 单例模式，与新建项目模块独立
        /// </summary>
        private void OpenToolPage(string title, Type pageType)
        {
            // 检查是否已存在该标签页
            foreach (TabItem existingTab in MainTabControl.Items)
            {
                if (existingTab.Header?.ToString() == title)
                {
                    // 已存在，切换到该标签页
                    MainTabControl.SelectedItem = existingTab;
                    HideHomePage();
                    ShowTabPanel();
                    return;
                }
            }

            // 创建新标签页
            var tabItem = new TabItem
            {
                Header = title,
                Style = (Style)FindResource("CloseableTabItemStyle")
            };

            // 使用依赖注入创建页面实例
            var page = App.ServiceProvider.GetService(pageType) as Page;
            
            // 用 Frame 承载 Page
            var frame = new Frame
            {
                Content = page,
                NavigationUIVisibility = System.Windows.Navigation.NavigationUIVisibility.Hidden
            };
            tabItem.Content = frame;

            // 添加到 TabControl
            MainTabControl.Items.Add(tabItem);
            MainTabControl.SelectedItem = tabItem;

            // 隐藏首页并显示TabPanel
            HideHomePage();
            ShowTabPanel();
        }

        private void ViewModel_OnManualRequested(object sender, System.EventArgs e)
        {
            MessageBox.Show("打开使用说明文档...", "帮助", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ViewModel_OnAboutRequested(object sender, System.EventArgs e)
        {
            MessageBox.Show("机床正向设计创新技术平台 v1.0\n\n基于 C# WPF + MVVM 框架", "关于", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        // ========== 工具栏事件（单例模式，不支持多窗口） ==========
        private void ViewModel_OnThermalSimulationRequested(object sender, System.EventArgs e)
        {
            OpenToolPage("静动热仿真", typeof(SimulationPage));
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

        private void ViewModel_OnConnectDatabaseRequested(object sender, System.EventArgs e)
        {
            OpenToolPage("数据库", typeof(DataBasePage));
        }

        private void ViewModel_OnStructuralModelingRequested(object sender, System.EventArgs e)
        {
            OpenToolPage("结构建模", typeof(ModelingPage));
        }

        private void ViewModel_OnConnectKnowledgebaseRequested(object sender, System.EventArgs e)
        {
            OpenToolPage("知识库", typeof(KnowledgeBasePage));
        }

        private void ViewModel_OnConnectModelbaseRequested(object sender, System.EventArgs e)
        {
            OpenToolPage("模型库", typeof(ModelBasePage));
        }

        private void ViewModel_OnMultibodySimulationRequested(object sender, EventArgs e)
        {
            OpenToolPage("多体仿真", typeof(MultibodySimulationPage));
        }

        private void ViewModel_OnAccuracyAllocationRequested(object sender, EventArgs e)
        {
            OpenToolPage("精度分配", typeof(AccuracyAllocationPage));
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

        /// <summary>
        /// Logo图标点击事件 - 切换到首页
        /// </summary>
        private void LogoImage_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            // 切换到首页并更新UI状态
            MainTabControl.SelectedItem = HomeTabItem;
            UpdateTabPanelVisibility();
        }

        /// <summary>
        /// 隐藏TabPanel
        /// </summary>
        private void HideTabPanel()
        {
            var tabPanel = FindVisualChild<TabPanel>(MainTabControl);
            if (tabPanel != null)
            {
                tabPanel.Visibility = Visibility.Collapsed;
            }
        }

        /// <summary>
        /// 显示TabPanel
        /// </summary>
        private void ShowTabPanel()
        {
            var tabPanel = FindVisualChild<TabPanel>(MainTabControl);
            if (tabPanel != null)
            {
                tabPanel.Visibility = Visibility.Visible;
            }
        }

        /// <summary>
        /// 更新TabPanel可见性（只有首页时隐藏，有其他标签时显示）
        /// </summary>
        public void UpdateTabPanelVisibility()
        {
            if (IsOnlyHomePage)
            {
                // 只剩首页，隐藏TabPanel并显示首页
                HideTabPanel();
                ShowHomePage();
            }
            else
            {
                // 有其他标签，显示TabPanel并隐藏首页
                ShowTabPanel();
                HideHomePage();
            }
        }

        /// <summary>
        /// 隐藏首页TabItem
        /// </summary>
        private void HideHomePage()
        {
            HomeTabItem.Visibility = Visibility.Collapsed;
        }

        /// <summary>
        /// 显示首页TabItem并选中
        /// </summary>
        private void ShowHomePage()
        {
            HomeTabItem.Visibility = Visibility.Visible;
            MainTabControl.SelectedItem = HomeTabItem;
        }

        /// <summary>
        /// 查找可视化树中的子元素
        /// </summary>
        private T FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T typedChild)
                {
                    return typedChild;
                }

                var result = FindVisualChild<T>(child);
                if (result != null)
                {
                    return result;
                }
            }
            return null;
        }
    }
}
