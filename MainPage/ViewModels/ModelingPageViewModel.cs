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
        private ReplacementOnly.ViewModels.MainViewModel _replacementViewModel;
        private ParametricGeneratorDll.ViewModels.MainViewModel _parametricMainViewModel;
        
        public ICommand PartReplacementCommand { get; }
        public ICommand ParametricGeneratorCommand { get; }
        public ICommand VariableEditorCommand { get; }
        
        public ReplacementOnly.ViewModels.MainViewModel ReplacementViewModel
        {
            get => _replacementViewModel;
            set => SetProperty(ref _replacementViewModel, value);
        }

        public ParametricGeneratorDll.ViewModels.MainViewModel ParametricMainViewModel
        {
            get => _parametricMainViewModel;
            set => SetProperty(ref _parametricMainViewModel, value);
        }

        public ModelingPageViewModel()
        {
            PartReplacementCommand = new RelayCommand(_ => OnPartReplacement());
            ParametricGeneratorCommand = new RelayCommand(_ => OnParametricGenerator());
            VariableEditorCommand = new RelayCommand(_ => OnVariableEditor());
        }

        private void OnPartReplacement()
        {
            // 触发显示零件替换内容的事件
            OnShowReplacementRequested?.Invoke(this, EventArgs.Empty);
        }

        private void OnParametricGenerator()
        {
            // 触发显示参数化生成内容的事件
            OnShowParametricGeneratorRequested?.Invoke(this, EventArgs.Empty);
        }
        
        private void OnVariableEditor()
        {
            // 触发显示变量编辑器内容的事件
            OnShowVariableEditorRequested?.Invoke(this, EventArgs.Empty);
        }
        
        public event EventHandler OnShowReplacementRequested;
        public event EventHandler OnShowParametricGeneratorRequested;
        public event EventHandler OnShowVariableEditorRequested;
    }
}
