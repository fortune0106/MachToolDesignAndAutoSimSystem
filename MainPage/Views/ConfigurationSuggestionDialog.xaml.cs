using System.Windows;
using MainPage.ViewModels;

namespace MainPage.Views
{
    /// <summary>
    /// ConfigurationSuggestionDialog.xaml 的交互逻辑
    /// </summary>
    public partial class ConfigurationSuggestionDialog : Window
    {
        private readonly ConfigurationSuggestionDialogViewModel viewModel;

        public bool IsAutoReplace { get; private set; }
        public bool IsConfirmed { get; private set; } // 是否确认操作（点击了自动/手动替换按钮）

        public ConfigurationSuggestionDialog()
        {
            InitializeComponent();

            // 初始化 ViewModel
            viewModel = new ConfigurationSuggestionDialogViewModel();
            DataContext = viewModel;

            // 订阅 ViewModel 事件
            viewModel.AutoReplaceRequested += OnAutoReplaceRequested;
            viewModel.ManualReplaceRequested += OnManualReplaceRequested;
            viewModel.CloseRequested += OnCloseRequested;
        }

        private void OnAutoReplaceRequested(object sender, System.EventArgs e)
        {
            IsAutoReplace = true;
            IsConfirmed = true;
            Close();
        }

        private void OnManualReplaceRequested(object sender, System.EventArgs e)
        {
            IsAutoReplace = false;
            IsConfirmed = true;
            Close();
        }

        private void OnCloseRequested(object sender, System.EventArgs e)
        {
            IsConfirmed = false;
            Close();
        }

        // 标题栏拖动功能
        private void TitleBar_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e.ButtonState == System.Windows.Input.MouseButtonState.Pressed)
            {
                DragMove();
            }
        }
    }
}
