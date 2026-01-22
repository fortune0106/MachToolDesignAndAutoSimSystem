using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using VariableEditor.Services;
using VariableEditor.ViewModels;
using VariableEditor.Views;
using SqlHelper.Services;
using CommunityToolkit.Mvvm.Messaging;

namespace VariableEditor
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
            services.AddTransient<FunctionWizardWindow>();
            services.AddTransient<FunctionWizardSecondStepWindow>();
            services.AddTransient<FunctionWizardSecondStepViewModel>();
            services.AddTransient<RangeRuleWindow>();
            services.AddTransient<RangeRuleViewModel>();
            services.AddTransient<FunctionWizardViewModel>();
            services.AddTransient<ProgressWindow>();
            services.AddTransient<ProgressViewModel>();
            services.AddTransient<SqlHelper.Views.SqlSettingWindow>();
            services.AddTransient<SqlHelper.ViewModels.SqlSettingViewModel>();
            services.AddTransient<ReplaceOccurrenceViewModel>();
            services.AddTransient<ReplaceOccurrenceWindow>();

            services.AddTransient<MainViewModel>();
            services.AddTransient<CreateSpecificationWindow>();
            services.AddTransient<CreateSpecificationViewModel>();
            services.AddTransient<ICreateNewSpecificationService,CreateNewSpecificationService>();
            services.AddTransient<IWriteToVariableService, WriteToVariableService>();
            services.AddTransient<ILoadVariableListService, LoadVariableListService>();
            services.AddTransient<IGetFunctions, FunctionAnalysisService>();
            services.AddTransient<IAllOccurrencesLoadService, AllOccurrenceLoadService>();
            services.AddTransient<IFormulaAnalysisService, FormulaAnalysisService>();
            services.AddTransient<ICreateDimensionHighLightService, CreateDimensionHighLightService>();
            services.AddTransient<IRangeLimitAnalysisService, RangeLimitAnalysisService>();
            services.AddTransient<SqlHelper.Services.ISqlSettingService, SqlHelper.Services.SqlSettingService>();
            services.AddTransient<IDatabase, SqlHelper.Services.MySqlDatabase>();
            services.AddTransient<ISpecificationRuleAnalysisService, SpecificationRuleAnalysisService>();
            services.AddTransient<IPropertyHandlerService, PropertyHandlerService>();
            services.AddTransient<IReplaceOccurrenceService, ReplaceOccurrenceService>();

            services.AddSingleton<IMessenger>(WeakReferenceMessenger.Default);
            services.AddSingleton<IRegisterMessageService, RegisterMessageService>();
           
        }
    }
}
