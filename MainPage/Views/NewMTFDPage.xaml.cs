using System.Windows.Controls;
using MainPage.ViewModels;
using MainPage.Models;

namespace MainPage.Views
{
    public partial class NewMTFDPage : Page
    {
        public string FilePath { get; set; }
        public MTFDProjectData ProjectData { get; set; }

        public NewMTFDPage(NewMTFDPageViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
            ProjectData = new MTFDProjectData();
        }
    }
}
