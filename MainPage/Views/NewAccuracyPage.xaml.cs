using System.Windows.Controls;
using MainPage.ViewModels;

namespace MainPage.Views
{
    public partial class NewAccuracyPage : Page
    {
        public NewAccuracyPage(NewAccuracyPageViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
        }
    }
}
