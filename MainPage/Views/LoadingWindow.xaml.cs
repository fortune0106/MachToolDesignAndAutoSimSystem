using System;
using System.Windows;
using System.Windows.Media.Animation;

namespace MainPage.Views
{
    /// <summary>
    /// 加载窗口 - 显示旋转动画和提示文字
    /// </summary>
    public partial class LoadingWindow : Window
    {
        private Storyboard _loadingAnimation;

        public LoadingWindow()
        {
            InitializeComponent();
            Loaded += LoadingWindow_Loaded;
        }

        /// <summary>
        /// 创建加载窗口
        /// </summary>
        /// <param name="message">主提示信息（如：正在导出模型中......）</param>
        /// <param name="detail">详细信息（可选）</param>
        public LoadingWindow(string message, string detail = null) : this()
        {
            SetMessage(message, detail);
        }

        /// <summary>
        /// 设置显示消息
        /// </summary>
        /// <param name="message">主提示信息</param>
        /// <param name="detail">详细信息（可选，此简化版本不显示详细信息）</param>
        public void SetMessage(string message, string detail = null)
        {
            MessageText.Text = message;
        }

        private void LoadingWindow_Loaded(object sender, RoutedEventArgs e)
        {
            // 启动旋转动画
            _loadingAnimation = (Storyboard)FindResource("LoadingAnimation");
            _loadingAnimation?.Begin(this, true);
        }

        /// <summary>
        /// 关闭窗口前停止动画
        /// </summary>
        public new void Close()
        {
            _loadingAnimation?.Stop();
            base.Close();
        }
    }
}
