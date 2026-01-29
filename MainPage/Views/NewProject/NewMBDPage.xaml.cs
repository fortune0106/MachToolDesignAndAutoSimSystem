using System.Windows.Controls;
using MainPage.ViewModels;
using MainPage.ViewModels.NewProject;
using MainPage.Models;

namespace MainPage.Views
{
    public partial class NewMBDPage : Page
    {
        public string FilePath { get; set; }
        public MBDProjectData ProjectData { get; set; }

        public NewMBDPage(NewMBDPageViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
            ProjectData = new MBDProjectData();
        }
    }
}
