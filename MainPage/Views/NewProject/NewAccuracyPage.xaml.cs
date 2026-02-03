using System.Windows.Controls;
using MainPage.ViewModels;
using MainPage.ViewModels.NewProject;
using MainPage.Models;

namespace MainPage.Views
{
    public partial class NewAccuracyPage : Page
    {
        public string FilePath { get; set; }
        public AccuracyProjectData ProjectData { get; set; }

        public NewAccuracyPage(NewAccuracyPageViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
            ProjectData = new AccuracyProjectData();
        }
    }
}
