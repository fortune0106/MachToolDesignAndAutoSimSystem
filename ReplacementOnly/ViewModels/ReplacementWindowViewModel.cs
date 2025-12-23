using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
using SolidEdgeAssembly;
using ReplacementOnly.Services;

namespace ReplacementOnly.ViewModels
{
    public class RelayCommand : ICommand
    {
        private Action<object> _execute;
        private Predicate<object> _canExecute;

        public event EventHandler CanExecuteChanged
        {
            add { CommandManager.RequerySuggested += value; }
            remove { CommandManager.RequerySuggested -= value; }
        }

        public RelayCommand(Action<object> execute, Predicate<object> canExecute = null)
        {
            _execute = execute;
            _canExecute = canExecute;
        }

        public bool CanExecute(object parameter) => _canExecute?.Invoke(parameter) ?? true;
        public void Execute(object parameter) => _execute?.Invoke(parameter);
    }

    public class ReplacementWindowViewModel : INotifyPropertyChanged
    {
        private ISolidEdgeService _seService;
        private string _asmPath;
        private string _statusText;
        private string _countText;
        private TreeView _treeView;

        public string AsmPath
        {
            get => _asmPath;
            set { _asmPath = value; OnPropertyChanged(); }
        }

        public string StatusText
        {
            get => _statusText;
            set { _statusText = value; OnPropertyChanged(); }
        }

        public string CountText
        {
            get => _countText;
            set { _countText = value; OnPropertyChanged(); }
        }

        public ICommand PickAsmCommand { get; }
        public ICommand RefreshTreeCommand { get; }
        public ICommand ReplaceCommand { get; }
        public ICommand SaveCommand { get; }

        public ReplacementWindowViewModel()
        {
            _seService = new SolidEdgeService();
            _seService.StatusChanged += (msg) => StatusText = msg;

            StatusText = "就绪";
            CountText = "等待载入...";
            AsmPath = "请选择总装配 .asm";

            PickAsmCommand = new RelayCommand(_ => ExecutePickAsm());
            RefreshTreeCommand = new RelayCommand(_ => ExecuteRefreshTree());
            ReplaceCommand = new RelayCommand(_ => ExecuteReplace());
            SaveCommand = new RelayCommand(_ => ExecuteSave());
        }

        public void SetTreeView(TreeView treeView)
        {
            _treeView = treeView;
        }

        private void ExecutePickAsm()
        {
            var dlg = new OpenFileDialog { Filter = "Solid Edge Assembly (*.asm)|*.asm" };
            if (dlg.ShowDialog() != true) return;

            try
            {
                _seService.Connect();
                _seService.OpenAssembly(dlg.FileName);
                AsmPath = dlg.FileName;
                RefreshTree();
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show("错误: " + ex.Message);
            }
        }

        private void ExecuteRefreshTree()
        {
            try
            {
                RefreshTree();
                StatusText = "结构树已刷新";
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"刷新失败: {ex.Message}");
            }
        }

        private void RefreshTree()
        {
            if (_treeView == null || _seService.ActiveDocument == null) return;
            
            _treeView.Items.Clear();
            int asmCount = 0;
            int parCount = 0;
            
            var occurrences = _seService.GetOccurrences();
            _seService.BuildAssemblyTree(occurrences, _treeView.Items, ref asmCount, ref parCount);

            string rootName = _seService.GetRootName();
            CountText = $"{rootName} (ASM: {asmCount} | PAR: {parCount})";
        }

        private void ExecuteReplace()
        {
            if (_treeView == null)
            {
                System.Windows.MessageBox.Show("请先加载装配");
                return;
            }

            var selectedItem = _treeView.SelectedItem as TreeViewItem;
            if (selectedItem == null) { System.Windows.MessageBox.Show("请先在树中选择一项"); return; }
            var targetOcc = selectedItem.Tag as Occurrence;
            if (targetOcc == null) return;

            string filter = "Solid Edge Files (*.asm;*.par)|*.asm;*.par";
            var dlg = new OpenFileDialog { Filter = filter, Title = $"替换 {targetOcc.Name}" };
            if (dlg.ShowDialog() != true) return;

            try
            {
                _seService.Replace(targetOcc, dlg.FileName);
                RefreshTree();
                System.Windows.MessageBox.Show("替换成功！");
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"替换失败: {ex.Message}");
            }
        }

        private void ExecuteSave()
        {
            try
            {
                _seService.Save();
                System.Windows.MessageBox.Show("保存成功");
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"保存失败: {ex.Message}");
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}
