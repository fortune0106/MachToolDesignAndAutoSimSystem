using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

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
                if (_filePath != value)
                {
                    _filePath = value;
                    OnPropertyChanged();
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
                if (_projectName != value)
                {
                    _projectName = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(DisplayName));
                }
            }
        }

        public bool IsDirty
        {
            get => _isDirty;
            set
            {
                if (_isDirty != value)
                {
                    _isDirty = value;
                    OnPropertyChanged();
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
                    ? System.IO.Path.GetFileNameWithoutExtension(FilePath)
                    : ProjectName ?? "未命名项目";
                return IsDirty ? $"{name}*" : name;
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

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
