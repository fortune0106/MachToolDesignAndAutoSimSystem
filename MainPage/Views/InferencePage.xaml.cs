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
    /// Page1.xaml 的交互逻辑
    /// </summary>
    public partial class InferencePage : Page
    {
        public InferencePage()
        {
            InitializeComponent();
        }
        public InferencePage(InferenceViewModel viewModel) : this()
        {
            viewModel.CloseRequested += (s, e) =>
            {
                // Page 没有 Close 方法，需要通过 NavigationService 导航离开
                if (NavigationService != null && NavigationService.CanGoBack)
                {
                    NavigationService.GoBack();
                }
            };
            DataContext = viewModel;
        }
    }
}