using System;
using System.Windows;
using System.Windows.Controls;
using MainPage.ViewModels;

namespace MainPage.Views
{
    public partial class KnowledgeBasePage : Page
    {
        public KnowledgeBasePage(KnowledgeBasePageViewModel viewModel)
        {
            InitializeComponent();

            // 设置 DataContext
            DataContext = viewModel;

            // 订阅事件，当请求打开推理页面时执行
            viewModel.OnOpenInferencePageRequested += ViewModel_OnOpenInferencePageRequested;
        }

        private void ViewModel_OnOpenInferencePageRequested(object sender, EventArgs e)
        {
            // 从 DI 容器获取 InferenceViewModel
            var inferenceViewModel = App.GetService<InferenceViewModel>();
            
            // 创建一个新窗口来承载 InferencePage
            var inferenceWindow = new Window
            {
                Title = "齿轮机床专家系统 - AI推理",
                Width = 1050,
                Height = 950,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                Content = new InferencePage(inferenceViewModel)
            };

            // 以模态对话框形式显示（阻塞父窗口）
             inferenceWindow.ShowDialog();

            // 或以非模态形式显示（不阻塞父窗口）
            //inferenceWindow.Show();
        }
    }
}