using System.Windows.Controls;
using MainPage.ViewModels;

namespace MainPage.Views
{
    public partial class NewAIPage : Page
    {
        public NewAIPage(NewAIPageViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
        }
    }
}
