using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Forms;
using VariableEditordll.Models;
using VariableEditordll.Services;
using Application = System.Windows.Application;
using MessageBox = System.Windows.MessageBox;

namespace VariableEditordll.ViewModels
{
    /// <summary>
    /// 创建新规格窗口
    /// </summary>
    class CreateSpecificationViewModel : WindowViewModelBase
    {
        /// <summary>
        /// 服务
        /// </summary>
        private ICreateNewSpecificationService _createNewSpecificationService;
        private IFormulaAnalysisService _formulaAnalysisService;
        private IServiceProvider _serviceProvider;
        private readonly IMessenger _messenger;
        /// <summary>
        /// 运算符
        /// </summary>
        public  string[] Operations { get; } = { ">", ">=", "=", "<", "<=" };

        private string newSpecificationPath;
        private string newSpecificationName;
        private string leftSpecificationRule;
        private string rightSpecificationRule;
        private string assemblyNewName;
        private string selectedOperation= ">";
        private string assemblyType;

        /// <summary>
        /// 规格规则
        /// </summary>
        public string SpecificationRule { get; private set; }
        /// <summary>
        /// 是否新建成功
        /// </summary>
        public bool Success { get;private set; }
  
     
        /// <summary>
        /// 取消命令
        /// </summary>
        public RelayCommand CancelCommand { get; }
        /// <summary>
        /// 新规格路径
        /// </summary>
        public string NewSpecificationPath { get => newSpecificationPath; }
        /// <summary>
        /// 新规格名称
        /// </summary>
        public string NewSpecificationName { get => newSpecificationName; set { newSpecificationName = value; OnPropertyChanged(); } }
        /// <summary>
        /// 左规则
        /// </summary>
        public string LeftSpecificationRule { get => leftSpecificationRule; set { leftSpecificationRule = value; OnPropertyChanged(); } }

        /// <summary>
        /// 创建新规格
        /// </summary>
        public RelayCommand CreateNewSpecifiactionCommand { get; }

        /// <summary>
        /// 总装所有变量名称集合
        /// </summary>
        public List<string> AllVariableNames { get; set; }

        /// <summary>
        /// 旧规格总装文件路径
        /// </summary>
        public string AssemblyOldFullName { get; set; }


        /// <summary>
        /// 总装新名称
        /// </summary>
        public string AssemblyNewName { get => assemblyNewName; set { assemblyNewName = value; OnPropertyChanged(); } }
        /// <summary>
        /// 右规格规则
        /// </summary>
        public string RightSpecificationRule { get => rightSpecificationRule; set { rightSpecificationRule = value; OnPropertyChanged(); } }
        /// <summary>
        /// 选择的比较符号
        /// </summary>
        public string SelectedOperation { get => selectedOperation; set { 
                selectedOperation = value; 
                
                OnPropertyChanged(); } }
        /// <summary>
        /// 总装类型
        /// </summary>
        public string AssemblyType { get => assemblyType; set { assemblyType = value; OnPropertyChanged(); } }

        public CreateSpecificationViewModel(ICreateNewSpecificationService createNewSpecificationService, 
            IFormulaAnalysisService formulaAnalysisService,IServiceProvider serviceProvider , IMessenger messenger)
        {
            _messenger = messenger;
            _serviceProvider = serviceProvider;
            _createNewSpecificationService = createNewSpecificationService;
            _formulaAnalysisService = formulaAnalysisService;
            CreateNewSpecifiactionCommand = new RelayCommand(CreateNewSpecification);
            CancelCommand = new RelayCommand(CancelWindow);
        }
        /// <summary>
        /// 关闭窗口
        /// </summary>
        public void CancelWindow()
        {
            _messenger.Send(new CloseWindowMessage(WindowId));
        }
        /// <summary>
        /// 公式校验
        /// </summary>
        /// <param name="formula">公式</param>
        /// <param name="formulaName">公式名称</param>
        /// <returns>校验结果</returns>
        private bool FormulaCheck(string formula, string formulaName)
        {
            bool checkResult = true;
            string result;
            checkResult = _formulaAnalysisService.FormulaCheck(formula,formulaName, AllVariableNames, out result);
            if(!checkResult)
            MessageBox.Show(result, "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            return checkResult;
        }

        /// <summary>
        /// 新建规格
        /// </summary>
        public void CreateNewSpecification()
        {
            try
            {
                if (string.IsNullOrEmpty(NewSpecificationName))
                {
                    MessageBox.Show("规格名称不存在，请修改", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                else if (Path.GetExtension(assemblyNewName).ToLower()!=".asm"||
                    Path.GetFileNameWithoutExtension(AssemblyOldFullName).Equals (Path.GetFileNameWithoutExtension(assemblyNewName), StringComparison.OrdinalIgnoreCase))
                {
                    MessageBox.Show("规格名称错误或重复，请修改", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                if (string.IsNullOrEmpty(LeftSpecificationRule) || string.IsNullOrEmpty(LeftSpecificationRule))
                {
                    MessageBox.Show("规则不存在，请修改", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                if (!FormulaCheck(LeftSpecificationRule, "左公式"))
                    return;
                if (!FormulaCheck(RightSpecificationRule, "右公式"))
                    return;
                SpecificationRule = $"({LeftSpecificationRule}) {SelectedOperation} ({RightSpecificationRule})";
                newSpecificationPath = _createNewSpecificationService.CreateNewSpecification(AssemblyOldFullName,assemblyNewName);
                if (File.Exists(NewSpecificationPath))
                {
                    Success = true;
                    _messenger.Send(new CloseWindowMessage(WindowId));
                }
                else
                {
                    MessageBox.Show($"新规格创建错误", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                   
            }
            catch (Exception ex)
            {
                MessageBox.Show($"新规格创建错误,{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }
           

        }
       
    }
}
