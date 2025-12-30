using Microsoft.Extensions.DependencyInjection;
using ParametricGenerator.Services;
using ParametricGenerator.ViewModels;
using ParametricGenerator.Views;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace ParametricGenerator
{
    /// <summary>
    /// App.xaml 的交互逻辑
    /// </summary>
    public partial class App : Application
    {
        private IServiceProvider _serviceProvider;

        protected override void OnStartup(StartupEventArgs e)
        {
            var services = new ServiceCollection();
            ConfigureServices(services);
            _serviceProvider = services.BuildServiceProvider();

            // 通过容器解析主窗口并显示
            var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
            mainWindow.DataContext = _serviceProvider.GetRequiredService<MainViewModel>();
            mainWindow.Show();
        }

        private void ConfigureServices(IServiceCollection services)
        {
            // 注册View（窗口/控件）
            services.AddTransient<MainWindow>();
            services.AddTransient<MainViewModel>();
            services.AddTransient<ParameterWindow>();
            services.AddTransient<ParameterViewModel>();
            services.AddTransient<LoadingWindow>();
            services.AddTransient<SqlHelper.Views.SqlSettingWindow>();
            services.AddTransient<SqlHelper.ViewModels.SqlSettingViewModel>();
            services.AddTransient<SqlHelper.Services.ISqlSettingService, SqlHelper.Services.SqlSettingService>();
            services.AddTransient<SqlHelper.Services.IDatabase, SqlHelper.Services.MySqlDatabase>();
            services.AddTransient<IShowVariableEditResultService, ShowVariableEditResultService>();
            services.AddTransient<IConfigSettingService, ConfigSettingService>();
        }
    }
}
