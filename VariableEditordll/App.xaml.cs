using Microsoft.Extensions.DependencyInjection;
using System;
using System.Windows;
using VariableEditordll.Services;
using VariableEditordll.ViewModels;
using VariableEditordll.Views;
using SqlHelper.Services;
using CommunityToolkit.Mvvm.Messaging;

namespace VariableEditordll
{
    /// <summary>
    /// VariableEditordll 入口类 - 供外部调用
    /// </summary>
    public static class VariableEditorStarter
    {
        private static IServiceProvider _serviceProvider;
        private static bool _initialized = false;

        /// <summary>
        /// 初始化依赖注入容器
        /// </summary>
        public static void EnsureInitialized()
        {
            if (_initialized) return;

            var services = new ServiceCollection();
            ConfigureServices(services);
            _serviceProvider = services.BuildServiceProvider();
            _initialized = true;
        }

        /// <summary>
        /// 显示变量编辑器窗口（弹窗模式）
        /// </summary>
        public static void ShowWindow()
        {
            EnsureInitialized();
            var mainWindow = _serviceProvider.GetRequiredService<VariableEditordllWindow>();
            mainWindow.DataContext = _serviceProvider.GetRequiredService<VariableEditordllViewModel>();
            mainWindow.Show();
        }

        /// <summary>
        /// 获取服务提供者
        /// </summary>
        public static IServiceProvider ServiceProvider
        {
            get
            {
                EnsureInitialized();
                return _serviceProvider;
            }
        }

        private static void ConfigureServices(IServiceCollection services)
        {
            // 注册View（窗口/控件）
            services.AddTransient<VariableEditordllWindow>();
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

            services.AddTransient<VariableEditordllViewModel>();
            services.AddTransient<VariableEditorMainViewModel>();
            services.AddTransient<CreateSpecificationWindow>();
            services.AddTransient<CreateSpecificationViewModel>();
            services.AddTransient<ICreateNewSpecificationService, CreateNewSpecificationService>();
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
