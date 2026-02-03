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
using Microsoft.Extensions.DependencyInjection;

namespace MainPage.Views
{
    /// <summary>
    /// ModelingPage.xaml 的交互逻辑
    /// </summary>
    public partial class ModelingPage : Page
    {
        private ModelingPageViewModel _viewModel;
        
        public ModelingPage(ModelingPageViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            this.DataContext = _viewModel;
            
            // 订阅事件
            _viewModel.OnShowReplacementRequested += ViewModel_OnShowReplacementRequested;
            _viewModel.OnShowParametricGeneratorRequested += ViewModel_OnShowParametricGeneratorRequested;
            _viewModel.OnShowVariableEditorRequested += ViewModel_OnShowVariableEditorRequested;
        }

        private void ViewModel_OnShowParametricGeneratorRequested(object sender, EventArgs e)
        {
            // 隐藏其他内容区域
            replacementControl.Visibility = Visibility.Collapsed;
            variableEditorControl.Visibility = Visibility.Collapsed;
            
            // 显示参数化生成内容区域
            gridParametricContent.Visibility = Visibility.Visible;
            
            // 如果还没创建ViewModel，创建它
            if (_viewModel.ParametricMainViewModel == null)
            {
                // 创建服务实例
                var sqlSettingService = new SqlHelper.Services.SqlSettingService();
                var database = new SqlHelper.Services.MySqlDatabase();
                
                // 配置依赖注入
                var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection();
                services.AddSingleton<SqlHelper.Services.IDatabase>(database);
                services.AddSingleton<SqlHelper.Services.ISqlSettingService>(sqlSettingService);
                services.AddTransient<ParametricGeneratorDll.ViewModels.ParameterViewModel>();
                services.AddTransient<SqlHelper.ViewModels.SqlSettingViewModel>();
                services.AddTransient<SqlHelper.Views.SqlSettingWindow>();
                services.AddTransient<ParametricGeneratorDll.Views.LoadingWindow>();
                services.AddSingleton<ParametricGeneratorDll.Services.IConfigSettingService, ParametricGeneratorDll.Services.ConfigSettingService>();
                services.AddSingleton<ParametricGeneratorDll.Services.IShowVariableEditResultService, ParametricGeneratorDll.Services.ShowVariableEditResultService>();
                var serviceProvider = services.BuildServiceProvider();
                
                // 创建MainViewModel并绑定
                var mainVM = new ParametricGeneratorDll.ViewModels.MainViewModel(
                    serviceProvider,
                    database,
                    sqlSettingService
                );
                _viewModel.ParametricMainViewModel = mainVM;
            }
        }

        private void ViewModel_OnShowReplacementRequested(object sender, EventArgs e)
        {
            // 隐藏其他内容区域
            gridParametricContent.Visibility = Visibility.Collapsed;
            variableEditorControl.Visibility = Visibility.Collapsed;
            
            // 显示零件替换控件
            replacementControl.Visibility = Visibility.Visible;
            
            // 如果还没有设置 DataContext，创建 ViewModel
            if (replacementControl.DataContext == null)
            {
                var replacementVM = new ReplacementOnly.ViewModels.MainViewModel(
                    new ReplacementOnly.Services.SolidEdgeService(
                        new ReplacementOnly.Services.DesignManagerService(),
                        new ReplacementOnly.Services.FileService()),
                    new ReplacementOnly.Services.FileService(),
                    new ReplacementOnly.Services.DesignManagerService());
                
                replacementControl.DataContext = replacementVM;
                _viewModel.ReplacementViewModel = replacementVM;
            }
        }

        private void ViewModel_OnShowVariableEditorRequested(object sender, EventArgs e)
        {
            // 隐藏其他内容区域
            gridParametricContent.Visibility = Visibility.Collapsed;
            replacementControl.Visibility = Visibility.Collapsed;
            
            // 显示变量编辑器控件
            variableEditorControl.Visibility = Visibility.Visible;
        }
        
        private static IEnumerable<T> FindVisualChildren<T>(DependencyObject parent) where T : DependencyObject
        {
            if (parent != null)
            {
                for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
                {
                    var child = VisualTreeHelper.GetChild(parent, i);
                    if (child is T t)
                        yield return t;
                    
                    foreach (var childOfChild in FindVisualChildren<T>(child))
                        yield return childOfChild;
                }
            }
        }
    }
}
