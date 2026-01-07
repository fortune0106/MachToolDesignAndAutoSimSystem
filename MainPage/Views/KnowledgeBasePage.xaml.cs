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