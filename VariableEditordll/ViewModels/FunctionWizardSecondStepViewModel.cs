using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using VariableEditordll.Models;
using VariableEditordll.Services;

namespace VariableEditordll.ViewModels
{
    /// <summary>
    /// 函数向导
    /// </summary>
    class FunctionWizardSecondStepViewModel : WindowViewModelBase
    {
        private readonly IMessenger _messenger;

        public event DataReturnedHandler DataReturned;
        private string functionName;
        private string returnString;
        private string inputString;
        private bool inputLimit;
        private string inputDescription;
        private List<Parameter> parameters;
        private string formula;

        /// <summary>
        /// 函数名称
        /// </summary>
        public string FunctionName { get => functionName; set { functionName = value; OnPropertyChanged(); } }
        /// <summary>
        /// 返回值
        /// </summary>
        public string ReturnString { get => returnString; set { returnString = value; OnPropertyChanged(); } }
        /// <summary>
        /// 输入值
        /// </summary>
        public string InputString { get => inputString; set { inputString = value; OnPropertyChanged(); } }
        /// <summary>
        /// 输入限制
        /// </summary>
        public bool InputLimit { get => inputLimit; set { inputLimit = value; OnPropertyChanged(); } }
        /// <summary>
        /// 参数集合
        /// </summary>
        public List<Parameter> Parameters { get => parameters; set { parameters = value; OnPropertyChanged(); } }
        /// <summary>
        /// 输入值描述
        /// </summary>
        public string InputDescription { get => inputDescription; set => inputDescription = value; }
        /// <summary>
        /// 公式
        /// </summary>
        public string Formula { get => formula; set => formula = value; }
        /// <summary>
        /// 完成命令
        /// </summary>
        public RelayCommand FinishCommand { get; }
        /// <summary>
        /// 上一步
        /// </summary>
        public RelayCommand LastStepCommand { get; }
        /// <summary>
        /// 取消
        /// </summary>
        public RelayCommand CancelCommand { get; }
        /// <summary>
        /// 选中的函数
        /// </summary>
        public FunctionBase SelectedFunction { get; set; }

        public FunctionWizardSecondStepViewModel(IMessenger messenger)
        {
            _messenger = messenger;
            FinishCommand = new RelayCommand(Finish);
            LastStepCommand = new RelayCommand(LastStep);
            CancelCommand = new RelayCommand(Cancel);
        }
        /// <summary>
        /// 界面初始化
        /// </summary>
        public void Initialize()
        {
            if (SelectedFunction != null)
            {
                FunctionName = SelectedFunction.FunctionName;
                ReturnString = SelectedFunction.ReturnString;
                InputString = SelectedFunction.InputString;
                InputDescription = SelectedFunction.InputDescription;
                Parameters = SelectedFunction.Parameters;
            }
        }
        /// <summary>
        /// 取消
        /// </summary>
        public void Cancel()
        {
            _messenger.Send(new CloseWindowMessage(WindowId));
        }
        /// <summary>
        /// 函数向导上一步
        /// </summary>
        public void LastStep()
        {
            _messenger.Send(new CloseWindowMessage(WindowId));
        }

        /// <summary>
        /// 完成函数向导
        /// </summary>
        /// <param name="currentWindow">当前窗口</param>
        public void Finish()
        {
            try
            {
                GetFormula();
                DataReturned?.Invoke(Formula);
                _messenger.Send(new CloseWindowMessage(WindowId));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"函数错误,{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }
        /// <summary>
        /// 获取函数公式
        /// </summary>
        private void GetFormula()
        {
            var values = parameters?.Select(p => p.Value)?.Where(val => !string.IsNullOrEmpty(val));
            if (values != null)
                Formula = $"{FunctionName}({string.Join(",", values)})";
        }

    }
}
