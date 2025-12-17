using System;
using System.Windows;
using System.Windows.Controls;
using MainPage.ViewModels;

namespace MainPage.Views
{
    public partial class KnowledgeBasePage : Page
    {
        public KnowledgeBasePage()
        {
            InitializeComponent();

            // 创建 ViewModel 并设置 DataContext
            var viewModel = new KnowledgeBasePageViewModel();
            DataContext = viewModel;

            // 订阅事件，当请求打开推理页面时执行
            viewModel.OnOpenInferencePageRequested += ViewModel_OnOpenInferencePageRequested;
        }

        private void ViewModel_OnOpenInferencePageRequested(object sender, EventArgs e)
        {

            // 创建一个新窗口来承载 InferencePage
            var inferenceWindow = new Window
            {
                Title = "齿轮机床专家系统 - AI推理",
                Width = 1050,
                Height = 950,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                Content = new InferencePage(new InferenceViewModel())
            };

            // 以模态对话框形式显示（阻塞父窗口）
             inferenceWindow.ShowDialog();

            // 或以非模态形式显示（不阻塞父窗口）
            //inferenceWindow.Show();
        }
    }
}