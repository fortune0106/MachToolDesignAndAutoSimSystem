using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Microsoft.Win32;

namespace test_ax
{
    public class AsmModelLoaderViewModel : INotifyPropertyChanged
    {
        private string _selectedFilePath;
        private string _loadStatus;

        public string SelectedFilePath
        {
            get => _selectedFilePath;
            set { _selectedFilePath = value; OnPropertyChanged(); }
        }

        public string LoadStatus
        {
            get => _loadStatus;
            set { _loadStatus = value; OnPropertyChanged(); }
        }

        private string _asmContent;
        public string AsmContent
        {
            get => _asmContent;
            set { _asmContent = value; OnPropertyChanged(); }
        }

        private System.Windows.Media.ImageSource _asmPreview;
        public System.Windows.Media.ImageSource AsmPreview
        {
            get => _asmPreview;
            set { _asmPreview = value; OnPropertyChanged(); }
        }

        public ICommand SelectAsmFileCommand { get; }
        public ICommand LoadModelCommand { get; }
        public ICommand RefreshPreviewCommand { get; }

        public AsmModelLoaderViewModel()
        {
            SelectAsmFileCommand = new RelayCommand(SelectAsmFile);
            LoadModelCommand = new RelayCommand(LoadModel, CanLoadModel);
            RefreshPreviewCommand = new RelayCommand(RefreshPreview, () => !string.IsNullOrEmpty(SelectedFilePath));
        }

        //public AsmModelLoaderViewModel()
        //{
        //    SelectAsmFileCommand = new RelayCommand(SelectAsmFile);
        //    LoadModelCommand = new RelayCommand(LoadModel, CanLoadModel);
        //}

        private void SelectAsmFile()
        {
            var dialog = new OpenFileDialog
            {
                Filter = "ASM文件 (*.asm)|*.asm",
                Title = "选择ASM文件"
            };
            if (dialog.ShowDialog() == true)
            {
                SelectedFilePath = dialog.FileName;
                LoadStatus = "文件已选择，准备加载模型。";
            }
        }

        private bool CanLoadModel()
        {
            return !string.IsNullOrEmpty(SelectedFilePath);
        }

        private async void LoadModel()
        {
            LoadStatus = "正在连接 Solid Edge...";

            bool connected = await System.Threading.Tasks.Task.Run(() => SolidEdgeHelper.Connect());
            if (!connected)
            {
                LoadStatus = "连接 Solid Edge 失败，请确认 Solid Edge 已安装并可用。";
                return;
            }

            LoadStatus = "已连接 Solid Edge，准备打开文件...";

            bool opened = await System.Threading.Tasks.Task.Run(() => SolidEdgeHelper.OpenAsmFile(SelectedFilePath));
            if (!opened)
            {
                LoadStatus = "打开 .asm 文件失败。";
                return;
            }

            LoadStatus = "文件打开成功，正在读取装配体内容...";

            string content = await System.Threading.Tasks.Task.Run(() => SolidEdgeHelper.ReadAsmContent());
            AsmContent = content;

            // 读取并显示预览截图（异步）
            var bmp = await System.Threading.Tasks.Task.Run(() => SolidEdgeHelper.CaptureAssemblyWindowPreview());
            AsmPreview = bmp;

            LoadStatus = "模型加载并已显示。";
        }

        private async void RefreshPreview()
        {
            var bmp = await System.Threading.Tasks.Task.Run(() => SolidEdgeHelper.CaptureAssemblyWindowPreview());
            AsmPreview = bmp;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }

    public class RelayCommand : ICommand
    {
        private readonly Action _execute;
        private readonly Func<bool> _canExecute;
        public RelayCommand(Action execute, Func<bool> canExecute = null)
        {
            _execute = execute;
            _canExecute = canExecute;
        }
        public bool CanExecute(object parameter) => _canExecute == null || _canExecute();
        public void Execute(object parameter) => _execute();
        public event EventHandler CanExecuteChanged
        {
            add { CommandManager.RequerySuggested += value; }
            remove { CommandManager.RequerySuggested -= value; }
        }
    }
}
