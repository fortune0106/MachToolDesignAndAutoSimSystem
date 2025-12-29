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
            var viewModel = App.GetService<KnowledgeBasePageViewModel>();
            if (viewModel != null)
            {
                viewModel.OnOpenInferencePageRequested += ViewModel_OnOpenInferencePageRequested;
                DataContext = viewModel;
            }
        }

        private void ViewModel_OnOpenInferencePageRequested(object sender, EventArgs e)
        {
            // 直接从 DI 容器获取 InferencePage（现在是 Window）
            var inferenceWindow = App.GetService<InferencePage>();
            if (inferenceWindow != null)
            {
                // 设置父窗口，确保模态阻塞
                //inferenceWindow.Owner = Window.GetWindow(this); 
                //inferenceWindow.ShowDialog();

                inferenceWindow.Show();
            }
        }
    }
}