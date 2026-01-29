using System.Windows.Controls;
using MainPage.ViewModels;
using MainPage.ViewModels.NewProject;
using MainPage.Models;

namespace MainPage.Views
{
    public partial class NewCAEPage : Page
    {
        public string FilePath { get; set; }
        public CAEProjectData ProjectData { get; set; }

        public NewCAEPage(NewCAEPageViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
            ProjectData = new CAEProjectData();
        }
    }
}
