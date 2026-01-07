using System.Windows;

namespace test_ax
{
    public partial class DiagnosticWindow : Window
    {
        public DiagnosticWindow(string text)
        {
            InitializeComponent();
            txtDiag.Text = text;
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
