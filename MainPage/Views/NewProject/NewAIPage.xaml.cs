using System.Windows.Controls;
using MainPage.ViewModels;
using MainPage.ViewModels.NewProject;
using MainPage.Models;

namespace MainPage.Views
{
    public partial class NewAIPage : Page
    {
        public string FilePath { get; set; }
        public AIInferenceProjectData ProjectData { get; set; }

        public NewAIPage(NewAIPageViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
            ProjectData = new AIInferenceProjectData();
        }
    }
}
