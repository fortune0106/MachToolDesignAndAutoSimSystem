using Microsoft.Extensions.DependencyInjection;
using System.Windows;
using System.Windows.Controls;
using VariableEditordll.ViewModels;

namespace VariableEditordll.Views
{
    public partial class VariableEditorControl : UserControl
    {
        public VariableEditorControl()
        {
            InitializeComponent();
            LoadContent();
        }

        private void LoadContent()
        {
            VariableEditorStarter.EnsureInitialized();
            var window = new VariableEditorMainWindow();
            var viewModel = VariableEditorStarter.ServiceProvider.GetRequiredService<VariableEditorMainViewModel>();
            window.DataContext = viewModel;
            
            // 取出 Window 的内容放入 UserControl
            var content = window.Content as FrameworkElement;
            window.Content = null;
            
            // 确保 Content 继承 DataContext
            content.DataContext = viewModel;
            ContentHost.Content = content;
            
            // 同时设置 UserControl 的 DataContext，确保绑定正常工作
            this.DataContext = viewModel;
        }
    }
}
