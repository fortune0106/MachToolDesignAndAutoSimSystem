using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Xml.Linq;
using VariableEditordll.Models;
using VariableEditordll.Services;
using VariableEditordll.Views;

namespace VariableEditordll.ViewModels
{
    public delegate void DataReturnedHandler(string function);
    /// <summary>
    /// 函数向导
    /// </summary>
    class FunctionWizardViewModel : ObservableObject
    {
        /// <summary>
        /// 服务接口
        /// </summary>
        private IServiceProvider _serviceProvider;
        private IGetFunctions _getFunctions;

        
        private ObservableCollection<FunctionBase> functions = new ObservableCollection<FunctionBase>();
        private FunctionBase selectedFunction;
        private int typeSelectedIndex = -1;

        /// <summary>
        /// 脚本后缀
        /// </summary>
        private const string scriptFileFilter = "basic Files (*.BAS)|*.bas";
        /// <summary>
        /// 公式
        /// </summary>
        private string formulaStr;
        /// <summary>
        /// 回调方法
        /// </summary>
        public event DataReturnedHandler DataReturned;
        /// <summary>
        /// 函数类型
        /// </summary>
        public int TypeSelectedIndex { get => typeSelectedIndex; set => typeSelectedIndex = value; }
        /// <summary>
        /// 选择的函数
        /// </summary>
        public FunctionBase SelectedFunction { get => selectedFunction; set => selectedFunction = value; }
        /// <summary>
        /// 函数集合
        /// </summary>
        public ObservableCollection<FunctionBase> Functions { get => functions; set => functions = value; }
        /// <summary>
        /// 选择函数切换
        /// </summary>
        public RelayCommand FunctionTypeSelectionChangedCommand { get; }
        /// <summary>
        /// 第二步
        /// </summary>
        public RelayCommand<Window> SecondStepCommand { get; }
        /// <summary>
        /// 取消
        /// </summary>
        public RelayCommand<Window> CancelCommand { get; }


        public FunctionWizardViewModel(IServiceProvider serviceProvider,
            IGetFunctions getFunctions)
        {
            _getFunctions = getFunctions;
            _serviceProvider = serviceProvider;
            FunctionTypeSelectionChangedCommand = new RelayCommand(FunctionTypeSelectionChange);
            SecondStepCommand = new RelayCommand <Window>(SecondStep);
            CancelCommand = new RelayCommand<Window>(Cancel);
        }

        /// <summary>
        /// 取消
        /// </summary>
        /// <param name="currentWindow"></param>
        public void Cancel(Window currentWindow)
        {
            if (currentWindow != null)
                currentWindow.Close();
        }

        /// <summary>
        /// 函数类型选择切换
        /// </summary>
        public void FunctionTypeSelectionChange()
        {
            try
            {
                string exePath = Assembly.GetExecutingAssembly().Location;
                string folderPath = Path.GetDirectoryName(exePath);
                string configPath = "";
                switch (TypeSelectedIndex)
                {
                    case 0:
                        configPath = Path.Combine(folderPath, "MathFunctions.xml");
                        break;
                    case 1:
                        configPath = Path.Combine(folderPath, "IFFunction.xml");
                        break;
                    case 2:
                        configPath = SelectScriptPath();
                        break;
                }
                if (File.Exists(configPath))
                {

                    var functions = _getFunctions.GetFunctions(typeSelectedIndex, configPath);
                    Functions.Clear();
                    foreach (var function in functions)
                    {
                        Functions.Add(function);
                    }
                }
                else if(TypeSelectedIndex!=2)
                    MessageBox.Show($"函数解析错误，函数配置文件{configPath}不存在", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"函数解析错误，{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            
        }

        /// <summary>
        /// 选择vb脚本路径
        /// </summary>
        /// <returns></returns>
        private string SelectScriptPath()
        {
            string scriptFilePath = "";
            var openFileDialog = new OpenFileDialog
            {
                Filter = scriptFileFilter,
                Multiselect = false
            };
            if (openFileDialog.ShowDialog() == true)
            {
                scriptFilePath = openFileDialog.FileName;
            }
            return scriptFilePath;
        }
        /// <summary>
        /// 函数向导第二步
        /// </summary>
        /// <param name="currentWindow"></param>
        public void SecondStep(Window currentWindow)
        {
            try
            {
                if (selectedFunction != null)
                {
                    if (selectedFunction.Parameters.Where((p) => p.ParameterType != "Double").Count() > 0)
                    {
                        MessageBox.Show("函数参数类型存在不为Double类型，请重新选择", "提示", MessageBoxButton.OK, MessageBoxImage.Stop);
                        return;
                    }
                    var _functionWizardSecondStepViewModel = _serviceProvider.GetRequiredService<FunctionWizardSecondStepViewModel>();
                    _functionWizardSecondStepViewModel.SelectedFunction = selectedFunction;
                    _functionWizardSecondStepViewModel.DataReturned += (formula) =>
                    {
                        formulaStr = formula;
                        DataReturned?.Invoke(formulaStr);
                    };
                    _functionWizardSecondStepViewModel.Initialize();
                    var _functionWizardSecondStepWindow = _serviceProvider.GetRequiredService<FunctionWizardSecondStepWindow>();
                    _functionWizardSecondStepWindow.DataContext = _functionWizardSecondStepViewModel;
                    _functionWizardSecondStepWindow.Owner = currentWindow;
                    _functionWizardSecondStepWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                    _functionWizardSecondStepWindow.ShowDialog();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"下一步错误，{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
      
    }
}
