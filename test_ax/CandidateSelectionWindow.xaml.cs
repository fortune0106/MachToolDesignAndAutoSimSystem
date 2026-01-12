using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;

namespace test_ax
{
    public class CandidateViewModel
    {
        public System.IntPtr Hwnd { get; set; }
        public string Class { get; set; }
        public string Text { get; set; }
        public int W { get; set; }
        public int H { get; set; }
        public bool IsSelected { get; set; } = true;
        public string DisplayText => $"HWND=0x{Hwnd.ToString("X8")} Class={Class} Title={Text} Size={W}x{H}";
    }

    public partial class CandidateSelectionWindow : Window
    {
        public ObservableCollection<CandidateViewModel> Candidates { get; } = new ObservableCollection<CandidateViewModel>();

        public CandidateSelectionWindow(System.Collections.Generic.List<CandidateViewModel> candidates)
        {
            InitializeComponent();
            foreach (var c in candidates) Candidates.Add(c);
            lstCandidates.ItemsSource = Candidates;
        }

        public System.Collections.Generic.List<System.IntPtr> GetSelectedHandles()
        {
            return Candidates.Where(c => c.IsSelected).Select(c => c.Hwnd).ToList();
        }

        private void BtnSelectAll_Click(object sender, RoutedEventArgs e)
        {
            foreach (var c in Candidates) c.IsSelected = true;
            lstCandidates.Items.Refresh();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }

        private void BtnHide_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = true;
            this.Close();
        }
    }
}
