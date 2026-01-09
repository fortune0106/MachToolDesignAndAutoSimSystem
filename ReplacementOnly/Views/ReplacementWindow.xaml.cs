using System.Windows;
using System.Windows.Controls;
using ReplacementOnly.ViewModels;
using ReplacementOnly.Models;
using ReplacementOnly.Services;

namespace ReplacementOnly.Views
{
    public partial class ReplacementWindow : UserControl
    {
        private MainViewModel ViewModel => DataContext as MainViewModel;

        /// <summary>
        /// 默认构造函数，自动创建ViewModel及所需服务
        /// </summary>
        public ReplacementWindow()
        {
            InitializeComponent();
            
            // 自动初始化ViewModel和服务（确保服务实例共享）
            var fileService = new FileService();
            var designManagerService = new DesignManagerService();
            var solidEdgeService = new SolidEdgeService(designManagerService, fileService);
            var viewModel = new MainViewModel(solidEdgeService, fileService, designManagerService);
            
            DataContext = viewModel;
        }

        /// <summary>
        /// 支持依赖注入的构造函数，允许传入自定义ViewModel
        /// </summary>
        /// <param name="viewModel">自定义的MainViewModel实例</param>
        public ReplacementWindow(MainViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
        }

        private void TreeView_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (ViewModel != null && e.NewValue is AssemblyTreeNode node)
            {
                ViewModel.SelectedNode = node;
            }
        }
    }
}
