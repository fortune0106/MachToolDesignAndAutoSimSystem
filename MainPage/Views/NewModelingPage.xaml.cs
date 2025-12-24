using System.Windows.Controls;
using MainPage.ViewModels;

namespace MainPage.Views
{
    public partial class NewModelingPage : Page
    {
        public NewModelingPage(NewModelingPageViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
        }
    }
}
