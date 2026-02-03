using System.Windows.Controls;
using MainPage.ViewModels;
using MainPage.ViewModels.NewProject;
using MainPage.Models;

namespace MainPage.Views
{
    public partial class NewModelingPage : Page
    {
        public string FilePath { get; set; }
        public ModelingProjectData ProjectData { get; set; }

        public NewModelingPage(NewModelingPageViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
            ProjectData = new ModelingProjectData();
        }
    }
}
