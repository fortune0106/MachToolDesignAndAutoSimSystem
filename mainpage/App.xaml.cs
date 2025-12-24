using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using MainPage.Views;
using MainPage.ViewModels;
using MainPage.Services;
using Microsoft.Extensions.DependencyInjection;

namespace MainPage
{
    /// <summary>
    /// App.xaml 的交互逻辑
    /// </summary>
    public partial class App : Application
    {
        private IServiceProvider _serviceProvider;

        public static IServiceProvider ServiceProvider => ((App)Current)._serviceProvider;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var services = new ServiceCollection();
            ConfigureServices(services);
            _serviceProvider = services.BuildServiceProvider();

            // 通过容器解析主窗口并显示
            var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
            mainWindow.Show();
        }

        private void ConfigureServices(IServiceCollection services)
        {
            // 注册服务
            services.AddSingleton<AppConfigService>();
            services.AddTransient<DeepSeekApiService>(provider =>
            {
                var configService = provider.GetRequiredService<AppConfigService>();
                return new DeepSeekApiService(configService.ApiKey);
            });

            // 注册 ViewModels
            services.AddTransient<MainWindowViewModel>();
            services.AddTransient<DataBasePageViewModel>();
            services.AddTransient<InferenceViewModel>();
            services.AddTransient<KnowledgeBasePageViewModel>();
            services.AddTransient<ModelBasePageViewModel>();
            services.AddTransient<ModelingPageViewModel>();
            services.AddTransient<SimulationPageViewModel>();
            services.AddTransient<MultibodySimulationPageViewModel>();
            services.AddTransient<AccuracyAllocationPageViewModel>();
            services.AddTransient<NewMTFDPageViewModel>();
            services.AddTransient<NewAIPageViewModel>();
            services.AddTransient<NewMBDPageViewModel>();
            services.AddTransient<NewCAEPageViewModel>();
            services.AddTransient<NewAccuracyPageViewModel>();
            services.AddTransient<NewModelingPageViewModel>();

            // 注册 Views
            services.AddSingleton<MainWindow>(provider =>
            {
                var window = new MainWindow();
                window.DataContext = provider.GetRequiredService<MainWindowViewModel>();
                window.InitializeWindow(); // 在设置 DataContext 后初始化事件订阅
                return window;
            });
            services.AddTransient<DataBasePage>();
            services.AddTransient<InferencePage>();
            services.AddTransient<KnowledgeBasePage>();
            services.AddTransient<ModelBasePage>();
            services.AddTransient<ModelingPage>();
            services.AddTransient<SimulationPage>();
            services.AddTransient<MultibodySimulationPage>();
            services.AddTransient<AccuracyAllocationPage>();
            services.AddTransient<NewMTFDPage>();
            services.AddTransient<NewAIPage>();
            services.AddTransient<NewMBDPage>();
            services.AddTransient<NewCAEPage>();
            services.AddTransient<NewAccuracyPage>();
            services.AddTransient<NewModelingPage>();
        }

        public static T GetService<T>() where T : class
        {
            return ((App)Current)._serviceProvider?.GetService<T>();
        }

        /// <summary>
        /// 标签页关闭按钮点击事件（全局处理）
        /// </summary>
        public void TabCloseButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is TabItem tabItem)
            {
                // 查找父级 TabControl
                var tabControl = FindParentTabControl(tabItem);
                if (tabControl != null)
                {
                    // 如果关闭的是当前选中的标签页，切换到首页
                    if (tabControl.SelectedItem == tabItem)
                    {
                        tabControl.SelectedIndex = 0;
                    }
                    
                    // 从 TabControl 中移除该标签页
                    tabControl.Items.Remove(tabItem);

                    // 检查是否只剩首页，如果是则隐藏TabPanel
                    if (tabControl.Items.Count == 1 && Current.MainWindow is MainPage.Views.MainWindow mainWindow)
                    {
                        mainWindow.UpdateTabPanelVisibility();
                    }
                }
            }
        }

        /// <summary>
        /// 查找 TabItem 的父级 TabControl
        /// </summary>
        private TabControl FindParentTabControl(TabItem tabItem)
        {
            var parent = tabItem.Parent;
            while (parent != null)
            {
                if (parent is TabControl tabControl)
                    return tabControl;
                if (parent is FrameworkElement fe)
                    parent = fe.Parent;
                else
                    break;
            }
            return null;
        }
    }
}
