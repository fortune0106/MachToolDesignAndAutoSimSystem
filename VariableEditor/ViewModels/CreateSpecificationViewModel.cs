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
using VariableEditor.Models;
using VariableEditor.Services;
using Application = System.Windows.Application;
using MessageBox = System.Windows.MessageBox;

namespace VariableEditor.ViewModels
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

        private string selectedReplaceModelPath;
        private string toReplaceModelPath;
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
        /// 复制链接变量委托
        /// </summary>
        public CopyLinkedVariable CopyLinkedVariable { get; set; }
        /// <summary>
        /// 新增规格命令
        /// </summary>
        public RelayCommand AddNewSpecificationCommand { get; }
        /// <summary>
        /// 取消命令
        /// </summary>
        public RelayCommand CancelCommand { get; }
        /// <summary>
        /// 选择的替换模型路径
        /// </summary>
        public string SelectedReplaceModelPath { get => selectedReplaceModelPath; set { selectedReplaceModelPath = value; OnPropertyChanged(); } }
        /// <summary>
        /// 总装模型路径
        /// </summary>
        public string ToReplaceModelPath { get => toReplaceModelPath; set { toReplaceModelPath = value; OnPropertyChanged(); } }
        /// <summary>
        /// 新规格路径
        /// </summary>
        public string NewSpecificationPath { get => newSpecificationPath; set { newSpecificationPath = value; OnPropertyChanged(); } }
        /// <summary>
        /// 新规格名称
        /// </summary>
        public string NewSpecificationName { get => newSpecificationName; set { newSpecificationName = value; OnPropertyChanged(); } }
        /// <summary>
        /// 左规则
        /// </summary>
        public string LeftSpecificationRule { get => leftSpecificationRule; set { leftSpecificationRule = value; OnPropertyChanged(); } }
        /// <summary>
        /// 选择替换模型路径
        /// </summary>
        public RelayCommand SelectReplaceModelPathCommand { get; }
        /// <summary>
        /// 选择新规格总装保存路径
        /// </summary>
        public RelayCommand SelectNewSpacifiactionPathCommand { get; }
        /// <summary>
        /// 创建新规格
        /// </summary>
        public RelayCommand CreateNewSpecifiactionCommand { get; }

        /// <summary>
        /// 旧部件模型
        /// </summary>
        internal OccurrenceModel OldOccurrenceModel { get; set; }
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
            SelectReplaceModelPathCommand = new RelayCommand(SelectReplaceModelPath);
            SelectNewSpacifiactionPathCommand = new RelayCommand(SelectNewSpacifiactionPath);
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
            checkResult = _formulaAnalysisService.FormulaCheck(formula,formulaName, OldOccurrenceModel.TopOccurrenceModel.AllVariableNames,out result);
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
                if (!File.Exists(selectedReplaceModelPath))
                {
                    MessageBox.Show("替换模型不存在，请重新选择", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                if (string.IsNullOrEmpty(NewSpecificationPath) || string.IsNullOrEmpty(AssemblyNewName) || !Directory.Exists(NewSpecificationPath))
                {
                    MessageBox.Show("新规格保存路径不存在，请重新选择", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                if (File.Exists(Path.Combine(NewSpecificationPath, AssemblyNewName)))
                {
                    MessageBox.Show("新规格文件已存在，请重新选择", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                if (string.IsNullOrEmpty(NewSpecificationName))
                {
                    MessageBox.Show("规格名称不存在，请修改", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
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
                if (OldOccurrenceModel != null)
                {
                    Success = _createNewSpecificationService.CreateNewSpectification(SelectedReplaceModelPath, OldOccurrenceModel,
                          AssemblyNewName, NewSpecificationPath, SpecificationRule);
                    _messenger.Send(new CloseWindowMessage(WindowId));
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"新规格创建错误,{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }
           

        }
        /// <summary>
        /// 选择替换模型
        /// </summary>
        public void SelectReplaceModelPath()
        {
            try
            {
                var openFileDialog = new System.Windows.Forms.OpenFileDialog();
                openFileDialog.Filter = "PAR files (*.par)|*.par|ASM files (*.asm)|*.asm|PSM files (*.psm)|*.psm";
                if (openFileDialog.ShowDialog() == DialogResult.OK)
                {
                    SelectedReplaceModelPath = openFileDialog.FileName;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"选择替换模型错误,{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }


        /// <summary>
        /// 选择新建规格
        /// </summary>
        public void SelectNewSpacifiactionPath()
        {
            try
            {
                using (var dialog = new FolderBrowserDialog())
                {
                    if (dialog.ShowDialog() == DialogResult.OK)
                    {
                        NewSpecificationPath = dialog.SelectedPath;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"选择新建规格路径错误,{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }
           
        }
    }
}
