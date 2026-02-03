using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace VariableEditordll.ViewModels
{
    /// <summary>
    /// 进度条
    /// </summary>
    class ProgressViewModel : ObservableObject
    {
       
        private string occurrenceName;
        private int value;
        private int maxValue=1;
        private double progress;

        /// <summary>
        /// 取消信号
        /// </summary>
        public CancellationTokenSource Cts;

        /// <summary>
        /// 当前进度部件
        /// </summary>
        public string OccurrenceName { get => occurrenceName; set { occurrenceName = value; OnPropertyChanged(); } }
        /// <summary>
        /// 当前进度值
        /// </summary>
        public int Value { get => value; set { this.value = value; OnPropertyChanged(); } }
        /// <summary>
        /// 进度条最大值
        /// </summary>
        public int MaxValue { get => maxValue; set { maxValue = value; OnPropertyChanged(); } }
        /// <summary>
        /// 进度比例
        /// </summary>
        public double Progress { get => progress; set { progress = value; OnPropertyChanged(); } }

        /// <summary>
        /// 窗口关闭命令
        /// </summary>
        public RelayCommand WindowClosingCommand { get; }

        public ProgressViewModel()
        {
            WindowClosingCommand = new RelayCommand(WindowClosing);
        }

        /// <summary>
        /// 窗口关闭时传递取消请求
        /// </summary>
        public void WindowClosing()
        {
            if (!Cts.IsCancellationRequested)
                Cts.Cancel();
        }
    }
}
