using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace MainPage.ViewModels
{
    /// <summary>
    /// 结构建模页面 ViewModel
    /// </summary>
    public class ModelingPageViewModel : ViewModelBase
    {
        private ReplacementOnly.ViewModels.ReplacementWindowViewModel _replacementViewModel;
        
        public ICommand PartReplacementCommand { get; }
        
        public ReplacementOnly.ViewModels.ReplacementWindowViewModel ReplacementViewModel
        {
            get => _replacementViewModel;
            set => SetProperty(ref _replacementViewModel, value);
        }

        public ModelingPageViewModel()
        {
            PartReplacementCommand = new RelayCommand(_ => OnPartReplacement());
        }

        private void OnPartReplacement()
        {
            // 触发显示零件替换内容的事件
            OnShowReplacementRequested?.Invoke(this, EventArgs.Empty);
        }
        
        public event EventHandler OnShowReplacementRequested;
    }
}
