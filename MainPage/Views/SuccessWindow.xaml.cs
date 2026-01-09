using System.Windows;

namespace MainPage.Views
{
    /// <summary>
    /// 替换成功提示窗口
    /// </summary>
    public partial class SuccessWindow : Window
    {
        public SuccessWindow()
        {
            InitializeComponent();
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
