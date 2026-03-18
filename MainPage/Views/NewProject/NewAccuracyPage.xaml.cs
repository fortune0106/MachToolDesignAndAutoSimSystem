using System.Windows.Controls;
using MainPage.ViewModels;
using SqlHelper.Services;

namespace MainPage.Views
{
    public partial class NewAccuracyPage : Page
    {
        public NewAccuracyPage()
        {
            InitializeComponent();
            DataContext = new AccuracyProjectViewModel();
        }
    }
}