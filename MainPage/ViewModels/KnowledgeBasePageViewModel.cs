using MainPage.ViewModels;
using MainPage.Views;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Navigation;

namespace MainPage.ViewModels
{
    public class KnowledgeBasePageViewModel: ViewModelBase
    {
        public ICommand OpenInferencePage { get; }
        public KnowledgeBasePageViewModel()
        {
            OpenInferencePage = new RelayCommand(_ => OnOpenInferencePage());
        }
        private void OnOpenInferencePage()
        {
            OnOpenInferencePageRequested?.Invoke(this, EventArgs.Empty);
        }
        public event EventHandler OnOpenInferencePageRequested;

    }
}