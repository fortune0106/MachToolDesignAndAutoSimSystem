using System.Windows.Controls;
using MainPage.ViewModels;

namespace MainPage.Views
{
    public partial class NewMBDPage : Page
    {
        public NewMBDPage(NewMBDPageViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
        }
    }
}
