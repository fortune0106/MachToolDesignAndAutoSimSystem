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
// using System.Windows.Navigation; // 不再需要
using System.Windows.Shapes;
using System.Xml.Schema;
using MainPage.ViewModels;
namespace MainPage.Views
{
    public partial class InferencePage : Window
    {
        // xaml 中的构造函数
        public InferencePage()
        {
            InitializeComponent();
            var viewModel = App.GetService<InferenceViewModel>();
            if (viewModel != null)
            {
                viewModel.CloseRequested += (s, e) =>
                {
                    this.Close();
                };
                DataContext = viewModel;
            }
        }
    }
}