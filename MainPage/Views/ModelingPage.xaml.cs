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
        }

        private void ViewModel_OnShowReplacementRequested(object sender, EventArgs e)
        {
            // 显示零件替换内容区域
            gridReplacementContent.Visibility = Visibility.Visible;
            
            // 创建 ReplacementWindowViewModel 并设置绑定
            var replacementVM = new ReplacementOnly.ViewModels.ReplacementWindowViewModel();
            replacementVM.SetTreeView(treeViewStructure);
            
            // 绑定数据
            txtAsmPath.SetBinding(TextBox.TextProperty, new Binding("AsmPath") { Source = replacementVM });
            lblCount.SetBinding(TextBlock.TextProperty, new Binding("CountText") { Source = replacementVM });
            lblStatus.SetBinding(TextBlock.TextProperty, new Binding("StatusText") { Source = replacementVM });
            
            // 绑定命令
            var pickButton = gridReplacementContent.FindName("btnPickAsm") as Button;
            if (pickButton == null)
            {
                // 查找按钮并绑定命令
                foreach (var groupBox in FindVisualChildren<GroupBox>(gridReplacementContent))
                {
                    var button = FindVisualChildren<Button>(groupBox).FirstOrDefault(b => b.Content.ToString().Contains("选择总装"));
                    if (button != null)
                    {
                        button.Command = replacementVM.PickAsmCommand;
                        break;
                    }
                }
            }
            
            // 绑定其他按钮命令
            BindReplacementCommands(replacementVM);
            
            _viewModel.ReplacementViewModel = replacementVM;
        }
        
        private void BindReplacementCommands(ReplacementOnly.ViewModels.ReplacementWindowViewModel vm)
        {
            foreach (var button in FindVisualChildren<Button>(gridReplacementContent))
            {
                var content = button.Content?.ToString();
                if (content != null)
                {
                    if (content.Contains("替换")) button.Command = vm.ReplaceCommand;
                    else if (content.Contains("刷新树")) button.Command = vm.RefreshTreeCommand;
                    else if (content.Contains("保存")) button.Command = vm.SaveCommand;
                }
            }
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
