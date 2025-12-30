using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.IO;

namespace MainPage.Models
{
    // 项目页面基类，包含文件路径和保存状态
    public class ProjectPageBase : INotifyPropertyChanged
    {
        private string _filePath;
        private bool _isDirty;
        private string _projectName;

        public string FilePath
        {
            get => _filePath;
            set
            {
                if (SetProperty(ref _filePath, value))
                {
                    OnPropertyChanged(nameof(HasFilePath));
                    OnPropertyChanged(nameof(DisplayName));
                }
            }
        }

        public string ProjectName
        {
            get => _projectName;
            set
            {
                if (SetProperty(ref _projectName, value))
                {
                    OnPropertyChanged(nameof(DisplayName));
                }
            }
        }

        public bool IsDirty
        {
            get => _isDirty;
            set
            {
                if (SetProperty(ref _isDirty, value))
                {
                    OnPropertyChanged(nameof(DisplayName));
                }
            }
        }

        public bool HasFilePath => !string.IsNullOrEmpty(FilePath);

        public string DisplayName
        {
            get
            {
                var name = HasFilePath
                    ? Path.GetFileNameWithoutExtension(FilePath)
                    : ProjectName ?? "未命名项目";
                return IsDirty ? $"{name}*" : name;
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected bool SetProperty<T>(ref T storage, T value, [CallerMemberName] string propertyName = null)
        {
            if (Equals(storage, value))
                return false;

            storage = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public void MarkDirty()
        {
            IsDirty = true;
        }

        public void MarkClean()
        {
            IsDirty = false;
        }
    }
}
