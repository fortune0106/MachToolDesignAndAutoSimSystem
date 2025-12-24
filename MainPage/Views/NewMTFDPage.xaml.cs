using System.Windows.Controls;
using MainPage.ViewModels;

namespace MainPage.Views
{
    public partial class NewMTFDPage : Page
    {
        public NewMTFDPage(NewMTFDPageViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
        }
    }
}
