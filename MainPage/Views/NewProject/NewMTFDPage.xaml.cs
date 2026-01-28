using System.Windows.Controls;
using MainPage.ViewModels;
using MainPage.ViewModels.NewProject;
using MainPage.Models;
using System.ComponentModel;
using System;
using System.Collections.Generic;
using System.Windows;

namespace MainPage.Views
{
    public partial class NewMTFDPage : Page
    {
        public string FilePath { get; set; }
        public MTFDProjectData ProjectData { get; set; }
        private NewMTFDPageViewModel _viewModel;
        
        // 已加载的步骤
        private readonly HashSet<int> _loadedSteps = new HashSet<int> { 1 }; // 步骤1在XAML中已加载

        public NewMTFDPage(NewMTFDPageViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            DataContext = viewModel;
            ProjectData = new MTFDProjectData();
            
            // 监听步骤变化
            _viewModel.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(NewMTFDPageViewModel.CurrentStep))
                    TryLoadStep(_viewModel.CurrentStep);
            };
        }

        /// <summary>
        /// 按需加载步骤控件
        /// </summary>
        private void TryLoadStep(int step)
        {
            if (_loadedSteps.Contains(step)) return;
            
            switch (step)
            {
                case 2:
                    // 不要覆盖DataContext，NewMTFDPageModelingControl自己创建了NewMTFDPageModelingViewModel
                    Step2Content.Content = new NewMTFDPageModelingControl();
                    break;
                // 后续步骤按此模式添加：
                // case 3: Step3Content.Content = new Step3Control { DataContext = _viewModel }; break;
                // case 4: Step4Content.Content = new Step4Control { DataContext = _viewModel }; break;
                default:
                    return;
            }
            
            _loadedSteps.Add(step);
            System.Diagnostics.Debug.WriteLine($"[延迟加载] 步骤 {step} 已加载");
        }
    }
}
