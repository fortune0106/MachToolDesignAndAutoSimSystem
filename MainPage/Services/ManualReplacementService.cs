using System;
using System.Windows;

namespace MainPage.Services
{
    /// <summary>
    /// 手动替换服务 - 打开ReplacementOnly弹窗进行手动替换
    /// </summary>
    public class ManualReplacementService
    {
        /// <summary>
        /// 打开手动替换窗口
        /// </summary>
        public void OpenReplacementWindow()
        {
            try
            {
                var window = new ReplacementOnly.Views.ReplacementWindow
                {
                    Owner = Application.Current.MainWindow,
                    WindowStartupLocation = WindowStartupLocation.CenterOwner
                };
                
                window.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"打开手动替换窗口失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
