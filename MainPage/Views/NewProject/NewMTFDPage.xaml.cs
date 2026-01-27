using System.Windows.Controls;
using MainPage.ViewModels;
using MainPage.ViewModels.NewProject;
using MainPage.Models;
using System.ComponentModel;
using System;
using System.Windows;

namespace MainPage.Views
{
    public partial class NewMTFDPage : Page
    {
        public string FilePath { get; set; }
        public MTFDProjectData ProjectData { get; set; }
        private bool _step4Loaded = false;
        private NewMTFDPageViewModel _viewModel;

        public NewMTFDPage(NewMTFDPageViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            DataContext = viewModel;
            ProjectData = new MTFDProjectData();

            // 监听步骤变化，延迟加载步骤4
            viewModel.PropertyChanged += ViewModel_PropertyChanged;
        }

        private void ViewModel_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(NewMTFDPageViewModel.IsStep4) && _viewModel.IsStep4 && !_step4Loaded)
            {
                try
                {
                    _step4Loaded = true;
                    System.Diagnostics.Debug.WriteLine("[Step4] 开始加载页面");
                    
                    var step4Page = new NewMTFDPageknowledgedriven();
                    Step4ContentPlaceholder.Content = step4Page;
                    
                    System.Diagnostics.Debug.WriteLine("[Step4] 页面加载成功");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[Step4] 加载失败: {ex.Message}");
                }
            }
        }
    }
}
