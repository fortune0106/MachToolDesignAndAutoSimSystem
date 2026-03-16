using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using SqlHelper.Models;
using SqlHelper.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using VariableEditordll.Models;
using VariableEditordll.Services;
using VariableEditordll.Views;
using AdvancedWpfTreeGrid;

namespace VariableEditordll.ViewModels
{
    class VariableEditorMainViewModel : ObservableObject
    {
        /// <summary>
        /// 安全获取父窗口（内嵌模式下 FindAncestor 可能找到主窗口或返回null）
        /// </summary>
        private Window GetSafeOwnerWindow(Window passedWindow)
        {
            if (passedWindow != null)
                return passedWindow;
            return Application.Current?.MainWindow;
        }

        /// <summary>
        /// 服务接口
        /// </summary>
        private IAllOccurrencesLoadService _allOccurrencesLoadService;
        private ILoadVariableListService _loadVariableListService;
        private IWriteToVariableService _writeToVariableService;
        private IFormulaAnalysisService _formulaAnalysisService;
        private ICreateDimensionHighLightService _createDimensionHighLightService;
        private IRangeLimitAnalysisService _rangeLimitAnalysisService;
        private IServiceProvider _serviceProvider;
        private ISqlSettingService _sqlSettingService;
        private IDatabase _database;
        private ISpecificationRuleAnalysisService _specificationRuleAnalysisService;
        private IPropertyHandlerService _propertyHandlerService;
        /// <summary>
        /// 当前总装文档
        /// </summary>
        private SolidEdgeAssembly.AssemblyDocument assemblyDocument;
        private ObservableCollection<OccurrenceSqlModel> treeViewModel = new ObservableCollection<OccurrenceSqlModel>();
        private bool isHighLightVariable;
        private string assemblyType;
        private string assemblySpecification;
        private string assemblySpecificationRule;
        private OccurrenceSqlModel selectedNode;
        private ObservableCollection<dynamic> keyVariables = new ObservableCollection<dynamic>();
        private string leftSpecificationRule;
        private string rightSpecificationRule;
        private string selectedOperation;
        /// <summary>
        /// 表格选中的变量对象
        /// </summary>
        private object selectedModel;
        TreeGridDataModel rootModel;
        private TreeGridFlatStore flatModel;

        public TreeGridDataModel RootModel { get => rootModel; set => rootModel = value; }
        public TreeGridFlatStore FlatModel { get => flatModel; set { flatModel = value; OnPropertyChanged(); } }
        /// <summary>
        /// 加载命令
        /// </summary>
        public RelayCommand LoadVariableTableCommand { get; }
        /// <summary>
        /// 保存到数据库命令
        /// </summary>
        public RelayCommand SaveToSqlCommand { get; }

        public RelayCommand<Window> ReplaceSelectedOccurrenceCommand { get; }

        /// <summary>
        /// datagrid中当前选中对象
        /// </summary>
        public object SelectedModel
        {
            get => selectedModel; set
            {
                selectedModel = value;
                if (selectedModel != null)
                {
                    if (selectedModel is OccurrenceModel)
                        KeyVariables = ((OccurrenceModel)selectedModel).SqlModel.Variables;
                    else if (selectedModel is VariableTypeModel)
                        KeyVariables = ((OccurrenceModel)((dynamic)selectedModel).ParentNode).SqlModel.Variables;
                    else
                        KeyVariables = ((OccurrenceModel)((dynamic)selectedModel).ParentNode.ParentNode).SqlModel.Variables;
                }
                if (isHighLightVariable)
                    HighLightDimensionVariable();
                OnPropertyChanged();
            }
        }
        /// <summary>
        /// 数据库设置命令
        /// </summary>
        public RelayCommand<Window> SqlSettingCommand { get; }


        /// <summary>
        /// 函数向导命令
        /// </summary>
        public RelayCommand<Window> FunctionWizardCommand { get; }
        /// <summary>
        /// 写入变量命令
        /// </summary>
        public AsyncRelayCommand<Window> WriteToVariableListCommand { get; }
        /// <summary>
        /// 变量范围设置命令
        /// </summary>
        public RelayCommand<Window> VariableRangeSettingCommand { get; }
        /// <summary>
        /// 新建规格命令
        /// </summary>
        public RelayCommand<Window> CreateSpecificationCommand { get; }
        /// <summary>
        /// 变量校验命令
        /// </summary>
        public RelayCommand VariableCheckCommand { get; }
        /// <summary>
        /// 公式更新命令
        /// </summary>
        public RelayCommand UpdateEquationsCommand { get; }
        /// <summary>
        /// 查找命令
        /// </summary>
        public RelayCommand SearchCommand { get; }
        /// <summary>
        /// 逐个替换命令
        /// </summary>
        public RelayCommand ReplaceOneCommand { get; }
        /// <summary>
        /// 批量替换命令
        /// </summary>
        public RelayCommand ReplaceAllCommand { get; }
        /// <summary>
        /// 打开查找替换窗口命令
        /// </summary>
        public RelayCommand<Window> OpenSearchReplaceCommand { get; }

        private string searchKeyword = "";
        /// <summary>
        /// 搜索关键字
        /// </summary>
        public string SearchKeyword { get => searchKeyword; set { searchKeyword = value; OnPropertyChanged(); } }

        private string replaceKeyword = "";
        /// <summary>
        /// 替换关键字
        /// </summary>
        public string ReplaceKeyword { get => replaceKeyword; set { replaceKeyword = value; OnPropertyChanged(); } }

        private readonly VariableSearchService _searchService = new VariableSearchService();
        private SearchReplaceWindow _searchReplaceWindow;

        /// <summary>
        /// 是否选中时高亮变量
        /// </summary>
        public bool IsHighLightVariable
        {
            get => isHighLightVariable; set
            {
                isHighLightVariable = value;
                if (!isHighLightVariable)
                    _createDimensionHighLightService.ClearDimensionHighLight(assemblyDocument, lastSelectedDim);
                OnPropertyChanged();
            }
        }
        /// <summary>
        /// 树结构模型
        /// </summary>
        public ObservableCollection<OccurrenceSqlModel> TreeViewModel { get => treeViewModel; set { treeViewModel = value; OnPropertyChanged(); } }
        /// <summary>
        /// 总装类型
        /// </summary>
        public string AssemblyType { get => assemblyType; set { assemblyType = value; OnPropertyChanged(); } }
        /// <summary>
        /// 总装规格
        /// </summary>
        public string AssemblySpecification { get => assemblySpecification; set { assemblySpecification = value; OnPropertyChanged(); } }
        /// <summary>
        /// 总装规格规则
        /// </summary>
        public string AssemblySpecificationRule { get => assemblySpecificationRule; set { assemblySpecificationRule = value; OnPropertyChanged(); } }
        /// <summary>
        /// 选中的数据库对象
        /// </summary>
        public OccurrenceSqlModel SelectedNode
        {
            get => selectedNode; set
            {
                selectedNode = value;
                if (selectedNode != null)
                    KeyVariables = (dynamic)selectedNode.Variables;
                OnPropertyChanged();
            }
        }
        /// <summary>
        /// 运算符
        /// </summary>
        public string[] Operations { get; } = { "", ">", ">=", "=", "<", "<=" };
        /// <summary>
        /// 关键变量集合
        /// </summary>
        public ObservableCollection<dynamic> KeyVariables { get => keyVariables; set { keyVariables = value; OnPropertyChanged(); } }
        /// <summary>
        /// 右侧规格规则
        /// </summary>
        public string RightSpecificationRule { get => rightSpecificationRule; set { rightSpecificationRule = value; OnPropertyChanged(); } }
        /// <summary>
        /// 左侧规格规则
        /// </summary>
        public string LeftSpecificationRule { get => leftSpecificationRule; set { leftSpecificationRule = value; OnPropertyChanged(); } }
        /// <summary>
        /// 选择的运算符
        /// </summary>
        public string SelectedOperation { get => selectedOperation; set { selectedOperation = value; OnPropertyChanged(); } }

        public VariableEditorMainViewModel(IAllOccurrencesLoadService allOccurrencesLoadService, ILoadVariableListService loadVariableListService,
            IWriteToVariableService writeToVariableService, IServiceProvider serviceProvider, IFormulaAnalysisService formulaAnalysisService,
            ICreateDimensionHighLightService createDimensionHighLightService, IRangeLimitAnalysisService rangeLimitAnalysisService,
            ISqlSettingService sqlSettingService, IDatabase mysqlDatabase, ISpecificationRuleAnalysisService specificationRuleAnalysisService,
            IPropertyHandlerService propertyHandlerService
            )
        {
            _propertyHandlerService = propertyHandlerService;
            _specificationRuleAnalysisService = specificationRuleAnalysisService;
            _database = mysqlDatabase;
            _sqlSettingService = sqlSettingService;
            _rangeLimitAnalysisService = rangeLimitAnalysisService;
            _createDimensionHighLightService = createDimensionHighLightService;
            _formulaAnalysisService = formulaAnalysisService;
            _allOccurrencesLoadService = allOccurrencesLoadService;
            _loadVariableListService = loadVariableListService;
            _writeToVariableService = writeToVariableService;
            _serviceProvider = serviceProvider;
            CreateSpecificationCommand = new RelayCommand<Window>(CreateSpecification);
            LoadVariableTableCommand = new RelayCommand(LoadVariableTable);
            FunctionWizardCommand = new RelayCommand<Window>(FunctionWizard);
            WriteToVariableListCommand = new AsyncRelayCommand<Window>(WriteToVariableList);
            VariableRangeSettingCommand = new RelayCommand<Window>(VariableRangeSetting);
            VariableCheckCommand = new RelayCommand(VariableCheck);
            UpdateEquationsCommand = new RelayCommand(UpdateEquations);
            SearchCommand = new RelayCommand(SearchNext);
            ReplaceOneCommand = new RelayCommand(ReplaceOne);
            ReplaceAllCommand = new RelayCommand(ReplaceAll);
            OpenSearchReplaceCommand = new RelayCommand<Window>(OpenSearchReplace);
            SaveToSqlCommand = new RelayCommand(SaveToSql);
            SqlSettingCommand = new RelayCommand<Window>(SqlSetting);
            ReplaceSelectedOccurrenceCommand = new RelayCommand<Window>(ReplaceSelectedOccurrence);
            string server, port, database, userName, password;
            _sqlSettingService.LoadSqlSetting(out server, out port, out database, out userName, out password);
            DbConfig.ConnectionString = $"Server={server};Port={port};Database={database};" +
             $"User={userName};Password={password};";
        }

        private SolidEdgeFrameworkSupport.Dimension lastSelectedDim = null;

        /// <summary>
        /// 查找下一个匹配项（名称或公式列）
        /// </summary>
        private void SearchNext()
        {
            var result = _searchService.FindNext(flatModel, searchKeyword);
            if (result != null)
                SelectedModel = result;
            else if (!string.IsNullOrWhiteSpace(searchKeyword))
                MessageBox.Show($"未找到匹配项：{searchKeyword.Trim()}", "查找", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        /// <summary>
        /// 批量替换所有匹配项（名称 / 公式列）
        /// </summary>
        private void ReplaceAll()
        {
            if (string.IsNullOrWhiteSpace(searchKeyword))
            {
                MessageBox.Show("请先输入查找关键字", "替换", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int count = _searchService.ReplaceAll(flatModel, searchKeyword, replaceKeyword);
            if (count > 0)
                MessageBox.Show($"已替换 {count} 个变量中的匹配文本", "替换", MessageBoxButton.OK, MessageBoxImage.Information);
            else
                MessageBox.Show($"未找到匹配项：{searchKeyword.Trim()}", "替换", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        /// <summary>
        /// 逐个替换当前选中项，然后查找下一个
        /// </summary>
        private void ReplaceOne()
        {
            if (string.IsNullOrWhiteSpace(searchKeyword))
            {
                MessageBox.Show("请先输入查找关键字", "替换", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (selectedModel is VariableModel vm)
            {
                _searchService.ReplaceInModel(vm, searchKeyword.Trim(), replaceKeyword ?? string.Empty);
            }

            // 无论是否替换成功，都继续查找下一个
            SearchNext();
        }

        /// <summary>
        /// 打开查找替换窗口（非模态）
        /// </summary>
        private void OpenSearchReplace(Window owner)
        {
            if (_searchReplaceWindow != null && _searchReplaceWindow.IsLoaded)
            {
                _searchReplaceWindow.Activate();
                return;
            }

            _searchReplaceWindow = new SearchReplaceWindow { DataContext = this };
            var safeOwner = GetSafeOwnerWindow(owner);
            if (safeOwner != null)
                _searchReplaceWindow.Owner = safeOwner;
            _searchReplaceWindow.Show();
        }

        /// <summary>
        /// 保存到数据库
        /// </summary>
        public void SaveToSql()
        {
            try
            {
                if (!string.IsNullOrEmpty(selectedOperation)) //运算符不为空
                {
                    if (!RuleFormulaCheck(LeftSpecificationRule, "左公式"))
                        return;
                    if (!RuleFormulaCheck(RightSpecificationRule, "右公式"))
                        return;
                    AssemblySpecificationRule = $"({LeftSpecificationRule}) {SelectedOperation} ({RightSpecificationRule})";
                }
                else if (string.IsNullOrEmpty(LeftSpecificationRule) && string.IsNullOrEmpty(RightSpecificationRule)) //公式全为空
                {
                    AssemblySpecificationRule = "";
                }
                else
                {
                    MessageBox.Show($"未指定规则比较条件", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                if (treeViewModel?.Count > 0)
                {
                    if (string.IsNullOrEmpty(assemblyType))
                    {
                        MessageBox.Show($"未指定机床类型", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                        return;
                    }
                    if (string.IsNullOrEmpty(assemblySpecification))
                    {
                        MessageBox.Show($"未指定机床规格", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                        return;
                    }
                    string connectResult;
                    if (_database.SqlConnectCheck(DbConfig.ConnectionString, out connectResult))
                    {
                        // 保存前同步公式到 OccurrenceSqlModel.Equation
                        PopulateEquations(RootModel[0] as OccurrenceModel);

                        string resultInfo;
                        int result = _database.CreateAssemblyTable(treeViewModel[0], AssemblyType, AssemblySpecification, AssemblySpecificationRule, out resultInfo);
                        switch (result)
                        {
                            case 0:
                                _propertyHandlerService.SetPropertyValue(assemblyDocument, "AssemblyType", AssemblyType);
                                _propertyHandlerService.SetPropertyValue(assemblyDocument, "AssemblySpec", AssemblySpecification);
                                MessageBox.Show($"保存成功", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                                break;
                            case -1:
                                MessageBox.Show($"{resultInfo}", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                                break;
                        }
                    }
                    else
                    {
                        MessageBox.Show($"数据库连接失败：{connectResult}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
                else
                {
                    MessageBox.Show($"请先加载总装模型", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                }

            }

            catch (Exception ex)
            {
                MessageBox.Show($"保存到数据库错误：{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }

        /// <summary>
        /// 从 SolidEdge 读取最新公式，更新界面，再写入数据库 equation 列
        /// </summary>
        private void UpdateEquations()
        {
            try
            {
                if (flatModel == null || flatModel.Count == 0)
                {
                    MessageBox.Show("请先加载总装模型", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                // 1. 从 SE 重新读取公式并更新 UI
                int refreshCount = RefreshFormulasFromSE(RootModel[0] as OccurrenceModel);

                // 2. 写入数据库
                if (string.IsNullOrEmpty(assemblyType) || string.IsNullOrEmpty(assemblySpecification))
                {
                    MessageBox.Show($"已从3D设计平台刷新 {refreshCount} 个变量的公式。\n未设置机床类型和规格，未写入数据库。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                string connectResult;
                if (!_database.SqlConnectCheck(DbConfig.ConnectionString, out connectResult))
                {
                    MessageBox.Show($"已刷新 {refreshCount} 个变量的公式，但数据库连接失败：{connectResult}", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                string tableName = $"{assemblyType}_{assemblySpecification}";
                var equations = new Dictionary<string, string>();
                CollectEquations(RootModel[0] as OccurrenceModel, tableName, equations);

                string resultInfo;
                int result = _database.UpdateEquations(tableName, equations, out resultInfo);
                if (result == 0)
                    MessageBox.Show($"已从3D设计平台刷新 {refreshCount} 个变量的公式，并更新 {equations.Count} 个部件到数据库", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                else
                    MessageBox.Show(resultInfo, "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"公式更新错误：{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 递归遍历装配体树，从 SE COM 对象重新读取每个变量的公式并更新 UI
        /// </summary>
        private int RefreshFormulasFromSE(OccurrenceModel occ)
        {
            if (occ == null) return 0;
            int count = 0;
            foreach (var child in occ.ChildNodes)
            {
                if (child is VariableTypeModel vtm)
                {
                    foreach (var node in vtm.ChildNodes)
                    {
                        if (node is VariableModel vm)
                        {
                            try
                            {
                                string seFormula = vm.Variable.Formula;
                                if (vm.Formula != seFormula)
                                {
                                    vm.IsLoading = true;
                                    vm.Formula = seFormula;
                                    vm.IsLoading = false;
                                    count++;
                                }
                            }
                            catch { /* 变量可能已失效，跳过 */ }
                        }
                    }
                }
                else if (child is OccurrenceModel subOcc)
                {
                    count += RefreshFormulasFromSE(subOcc);
                }
            }
            return count;
        }

        /// <summary>
        /// 递归收集每个部件中有公式的变量，存为 JSON 对象 {"DisplayName": "Formula", ...}
        /// </summary>
        private void CollectEquations(OccurrenceModel occ, string tableName, Dictionary<string, string> equations)
        {
            if (occ == null) return;

            string path = $"{tableName}\\{occ.SqlModel.OccurrenceName}";
            var formulaMap = new Dictionary<string, string>();

            foreach (var child in occ.ChildNodes)
            {
                if (child is VariableTypeModel vtm)
                {
                    foreach (var node in vtm.ChildNodes)
                    {
                        if (node is VariableModel vm && !string.IsNullOrEmpty(vm.Formula))
                        {
                            string key = !string.IsNullOrEmpty(vm.DisplayName) ? vm.DisplayName : vm.VariableName;
                            formulaMap[key] = vm.Formula;
                        }
                    }
                }
                else if (child is OccurrenceModel subOcc)
                {
                    CollectEquations(subOcc, tableName, equations);
                }
            }

            if (formulaMap.Count > 0)
                equations[path] = Newtonsoft.Json.JsonConvert.SerializeObject(formulaMap);
        }

        /// <summary>
        /// 递归将公式 JSON 写入 OccurrenceSqlModel.Equation（保存前调用）
        /// </summary>
        private void PopulateEquations(OccurrenceModel occ)
        {
            if (occ == null) return;

            var formulaMap = new Dictionary<string, string>();
            foreach (var child in occ.ChildNodes)
            {
                if (child is VariableTypeModel vtm)
                {
                    foreach (var node in vtm.ChildNodes)
                    {
                        if (node is VariableModel vm && !string.IsNullOrEmpty(vm.Formula))
                        {
                            string key = !string.IsNullOrEmpty(vm.DisplayName) ? vm.DisplayName : vm.VariableName;
                            formulaMap[key] = vm.Formula;
                        }
                    }
                }
                else if (child is OccurrenceModel subOcc)
                {
                    PopulateEquations(subOcc);
                }
            }

            occ.SqlModel.Equation = formulaMap.Count > 0
                ? Newtonsoft.Json.JsonConvert.SerializeObject(formulaMap)
                : null;
        }

        /// <summary>
        /// 高亮尺寸变量
        /// </summary>
        private void HighLightDimensionVariable()
        {
            try
            {
                if (selectedModel != null && selectedModel is VariableModel variableModel)
                {
                    _createDimensionHighLightService.CreateDimensionHighLight(variableModel, ref lastSelectedDim);
                }
                else
                {
                    _createDimensionHighLightService.ClearDimensionHighLight(assemblyDocument, lastSelectedDim);
                }
            }
            catch
            {

            }

        }


        /// <summary>
        /// 公式校验
        /// </summary>
        public void VariableCheck()
        {
            try
            {
                VariableModel variableModel = selectedModel as VariableModel;
                bool checkResult = false;
                if (variableModel != null)
                {
                    OccurrenceModel occurrenceModel = variableModel.ParentNode.ParentNode as OccurrenceModel;
                    string result;
                    checkResult = _formulaAnalysisService.FormulaCheck(variableModel.Formula, "", occurrenceModel.TopOccurrenceModel.AllVariableNames, out result);
                    if (!checkResult)
                    {
                        MessageBox.Show(result, "提示", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                    if (!_rangeLimitAnalysisService.AnalysisDiscreteLimit(variableModel.Range, variableModel.Unit) && !_rangeLimitAnalysisService.AnalysisRangeLimit(variableModel.Range, variableModel.Unit))
                    {
                        MessageBox.Show($"范围设置：语法错误", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                        return;
                    }
                    checkResult = true;
                }
                if (checkResult)
                    MessageBox.Show($"校验成功", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"校验错误:{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            }

        }
        /// <summary>
        /// 规则校验
        /// </summary>
        /// <param name="formula">公式</param>
        /// <param name="formulaName">公式名称</param>
        /// <returns>校验结果</returns>
        private bool RuleFormulaCheck(string formula, string formulaName)
        {
            bool checkResult = true;
            string result;
            if (string.IsNullOrEmpty(formula))
            {
                MessageBox.Show($"{formulaName}为空", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
            if (flatModel.Count > 0)
            {
                checkResult = _formulaAnalysisService.FormulaCheck(formula, formulaName, ((dynamic)flatModel[0]).AllVariableNames, out result);
                if (!string.IsNullOrEmpty(result))
                    MessageBox.Show(result, "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            else
            {
                checkResult = false;
                MessageBox.Show($"总装模型不存在", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            return checkResult;
        }
        /// <summary>
        /// 新建规格
        /// </summary>
        /// <param name="currentWindow">主窗口</param>
        public void CreateSpecification(Window currentWindow)
        {
            try
            {
                string currentAssemblyFullName = assemblyDocument.FullName;
                if (string.IsNullOrEmpty(AssemblyType)) //该型号不存在
                {
                    MessageBox.Show($"模型型号未设置，请先设置模型型号", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                if (assemblyDocument.Dirty)
                {
                    if (MessageBox.Show($"新增规格前需要先保存当前模型，是否进行保存？", "提示", MessageBoxButton.YesNo, MessageBoxImage.Information) == MessageBoxResult.Yes)
                        assemblyDocument.Save();
                    else
                        return;
                }
                List<string> allKeyVariables = new List<string>();
                GetAllKeyVariables(flatModel[0].ChildNodes, allKeyVariables);
                TreeViewModel.Clear();
                var _createSpecificationViewModel = _serviceProvider.GetRequiredService<CreateSpecificationViewModel>();
                _createSpecificationViewModel.AssemblyOldFullName = currentAssemblyFullName;
                _createSpecificationViewModel.AllVariableNames = (RootModel[0] as OccurrenceModel)?.AllVariableNames;
                _createSpecificationViewModel.AssemblyNewName = Path.GetFileName(currentAssemblyFullName);
                _createSpecificationViewModel.AssemblyType = AssemblyType;
                var _createSpecificationWindow = _serviceProvider.GetRequiredService<CreateSpecificationWindow>();
                _createSpecificationWindow.DataContext = _createSpecificationViewModel;
                var ownerWindow = GetSafeOwnerWindow(currentWindow);
                if (ownerWindow != null)
                    _createSpecificationWindow.Owner = ownerWindow;
                _createSpecificationWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                _createSpecificationWindow.ShowDialog();
                if (_createSpecificationViewModel.Success)  //新建规格成功
                {
                    string newSpecificationFileName = _createSpecificationViewModel.NewSpecificationPath;
                    assemblyDocument = assemblyDocument.Application.Documents.Open(newSpecificationFileName);
                    AssemblySpecification = _createSpecificationViewModel.NewSpecificationName;
                    AssemblyType = _createSpecificationViewModel.AssemblyType;
                    _propertyHandlerService.SetPropertyValue(assemblyDocument, "AssemblyType", AssemblyType);
                    _propertyHandlerService.SetPropertyValue(assemblyDocument, "AssemblySpec", AssemblySpecification);
                    LoadVariableTableFromDocument();
                    AssemblySpecification = _createSpecificationViewModel.NewSpecificationName;
                    AssemblyType = _createSpecificationViewModel.AssemblyType;
                    LeftSpecificationRule = _createSpecificationViewModel.LeftSpecificationRule;
                    RightSpecificationRule = _createSpecificationViewModel.RightSpecificationRule;
                    SelectedOperation = _createSpecificationViewModel.SelectedOperation;
                    AddKeyVariables((OccurrenceModel)flatModel[0], flatModel[0].ChildNodes, allKeyVariables);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"新建规格错误:{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 获取所有的关键变量
        /// </summary>
        /// <param name="childNodes">总装子部件集合</param>
        /// <param name="allKeyVariables">所有关键变量集合</param>
        private void GetAllKeyVariables(ObservableCollection<TreeGridNode> childNodes, List<string> allKeyVariables)
        {
            foreach (var childNode in childNodes)
            {
                if (childNode is VariableTypeModel variableType)
                {
                    if (variableType.ChildNodes?.Count > 0)
                    {
                        foreach (var variable in variableType.ChildNodes)
                        {
                            VariableModel variableModel = variable as VariableModel;
                            if (variableModel.IsKeyVariable && !allKeyVariables.Contains(variableModel.DisplayName))
                                allKeyVariables.Add(variableModel.DisplayName);
                        }
                    }
                }
                else
                {
                    OccurrenceModel occurrenceModel = childNode as OccurrenceModel;
                    if (occurrenceModel != null)
                    {
                        GetAllKeyVariables(occurrenceModel.ChildNodes, allKeyVariables);
                    }
                }
            }
        }
        /// <summary>
        /// 添加关键变量
        /// </summary>
        /// <param name="parentOccurrence">副部件对象</param>
        /// <param name="childNodes">子节点集合</param>
        /// <param name="allKeyVariables">所有关键变量集合</param>
        private void AddKeyVariables(OccurrenceModel parentOccurrence, ObservableCollection<TreeGridNode> childNodes, List<string> allKeyVariables)
        {

            foreach (var childNode in childNodes)
            {
                if (childNode is VariableTypeModel variableType)
                {
                    if (variableType.ChildNodes?.Count > 0)
                    {
                        foreach (var variable in variableType.ChildNodes)
                        {
                            VariableModel variableModel = variable as VariableModel;
                            if (allKeyVariables.Contains(variableModel.DisplayName))
                                variableModel.IsKeyVariable = true;

                        }
                    }
                }
                else
                {
                    OccurrenceModel occurrenceModel = childNode as OccurrenceModel;
                    if (occurrenceModel != null)
                    {
                        AddKeyVariables(occurrenceModel, occurrenceModel.ChildNodes, allKeyVariables);
                    }
                }
            }
        }

        public void ReplaceSelectedOccurrence(Window currentWindow)
        {
            try
            {
                OccurrenceModel occurrenceModel = selectedModel as OccurrenceModel;
                if (occurrenceModel != null && !occurrenceModel.IsTopAssembly)
                {
                    var ownerWindow = GetSafeOwnerWindow(currentWindow);
                    var _replaceOccurrenceViewModel = _serviceProvider.GetRequiredService<ReplaceOccurrenceViewModel>();
                    var _replaceOccurrenceWindow = _serviceProvider.GetRequiredService<ReplaceOccurrenceWindow>();
                    _replaceOccurrenceViewModel.ToReplaceModelName = occurrenceModel.Name;
                    _replaceOccurrenceViewModel.SelectedOccurrenceModel = occurrenceModel;

                    if (ownerWindow != null)
                        _replaceOccurrenceWindow.Owner = ownerWindow;
                    _replaceOccurrenceWindow.DataContext = _replaceOccurrenceViewModel;
                    _replaceOccurrenceWindow.ShowDialog();
                }
                else
                {
                    MessageBox.Show($"请选择正确的替换部件", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"替换模型错误:{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }
           
        }

        /// <summary>
        /// 变量范围限制
        /// </summary>
        public void VariableRangeSetting(Window currentWindow)
        {
            try
            {
                if (SelectedModel != null && SelectedModel is VariableModel)
                {
                    VariableModel selectedVariable = SelectedModel as VariableModel;
                    if (selectedVariable.FormalAndRangeReadOnly)
                    {
                        MessageBox.Show($"该变量为只读变量，无法设置变量范围", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                        return;
                    }
                    var ownerWindow = GetSafeOwnerWindow(currentWindow);
                    var rangeRuleViewModel = _serviceProvider.GetRequiredService<RangeRuleViewModel>();
                    rangeRuleViewModel.VariableModel = selectedVariable;
                    var rangeRuleWindow = _serviceProvider.GetRequiredService<RangeRuleWindow>();
                    rangeRuleWindow.DataContext = rangeRuleViewModel;
                    if (ownerWindow != null)
                        rangeRuleWindow.Owner = ownerWindow;
                    rangeRuleWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                    rangeRuleWindow.ShowDialog();
                }
                else
                    MessageBox.Show($"请选择变量对象", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"变量范围限制错误:{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }

        /// <summary>
        /// 加载变量表（先选择.asm文件打开，再读取变量）
        /// </summary>
        public void LoadVariableTable()
        {
            try
            {
                // 1. 弹出文件选择对话框，让用户选择.asm文件
                var openFileDialog = new Microsoft.Win32.OpenFileDialog
                {
                    Title = "选择装配文件",
                    Filter = "Solid Edge 装配文件 (*.asm)|*.asm|所有文件 (*.*)|*.*",
                    FilterIndex = 1
                };

                if (openFileDialog.ShowDialog() != true)
                    return;

                string selectedFilePath = openFileDialog.FileName;

                // 2. 获取或启动 Solid Edge，打开选中的文件
                AssemblyType = "";
                AssemblySpecification = "";
                LeftSpecificationRule = "";
                RightSpecificationRule = "";
                SelectedOperation = "";
                SolidEdgeFramework.Application application = null;
                try
                {
                    application = Marshal.GetActiveObject("SolidEdge.Application") as SolidEdgeFramework.Application;
                }
                catch
                {
                    // Solid Edge 未运行，尝试自动启动
                    try
                    {
                        Type seType = Type.GetTypeFromProgID("SolidEdge.Application");
                        if (seType != null)
                        {
                            application = Activator.CreateInstance(seType) as SolidEdgeFramework.Application;
                            if (application != null)
                                application.Visible = true;
                        }
                    }
                    catch
                    {
                        MessageBox.Show("无法启动 Solid Edge，请确认已安装 Solid Edge", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                }

                if (application == null)
                {
                    MessageBox.Show("无法连接到 Solid Edge", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // 3. 在 Solid Edge 中打开选中的装配文件
                assemblyDocument = application.Documents.Open(selectedFilePath) as SolidEdgeAssembly.AssemblyDocument;
                if (assemblyDocument == null)
                {
                    MessageBox.Show("选择的文件不是有效的装配文件", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                // 4. 后续与原来一致：从打开的装配文档加载变量表
                LoadVariableTableFromDocument();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"加载错误:{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 从当前已打开的 assemblyDocument 加载变量表（核心逻辑，供 LoadVariableTable 和 CreateSpecification 调用）
        /// </summary>
        private void LoadVariableTableFromDocument()
        {
            RootModel = new TreeGridDataModel();
            TreeViewModel.Clear();

            string tempType = _propertyHandlerService.GetPropertyValue(assemblyDocument, "AssemblyType");
            string tempSpec = _propertyHandlerService.GetPropertyValue(assemblyDocument, "AssemblySpec");
            List<string> addedOccurrences = new List<string>();
            addedOccurrences.Add(assemblyDocument.FullName);
            int id = 1;
            OccurrenceSqlModel rootOccurrenceSqlModel = new OccurrenceSqlModel()
            {
                OccurrenceName = Path.GetFileName(assemblyDocument.FullName),
                ID = id,
                ImageExtension = Path.GetExtension(assemblyDocument.FullName),
            };
            OccurrenceModel rootOccurrenceModel = new OccurrenceModel()
            {
                Name = assemblyDocument.Name,
                Document = assemblyDocument,
                CopyLinkedVariableFromClipboard = CopyLinkedVariableToClipboard,
                HasChildNodes = true,
                ImageExtension = Path.GetExtension(assemblyDocument.FullName),
                AllVariableNames = new List<string>(),
                IsTopAssembly = true,
                SqlModel = rootOccurrenceSqlModel
            };
            rootOccurrenceModel.TopOccurrenceModel = rootOccurrenceModel;
            _loadVariableListService.LoadVariables(rootOccurrenceModel);
            RootModel.Add(rootOccurrenceModel);
            _allOccurrencesLoadService.LoadOccurrences(assemblyDocument.Occurrences, rootOccurrenceModel, rootOccurrenceModel, addedOccurrences, rootOccurrenceSqlModel, CopyLinkedVariableToClipboard, 1, ref id);
            FlatModel = rootModel.FlatNodeStore;
            TreeViewModel.Add(rootOccurrenceSqlModel);
            string assemblyType, assemblySpecification, rule;
            string connectResult;
            if (_database.SqlConnectCheck(DbConfig.ConnectionString, out connectResult))
            {
                if (!string.IsNullOrEmpty(tempType) && !string.IsNullOrEmpty(tempSpec))
                {
                    string checkPath = $"{tempType}_{tempSpec}\\{rootOccurrenceSqlModel.OccurrenceName}";
                    bool chekcResult = _database.GetStandardAssemblyInfo(checkPath, out assemblyType, out assemblySpecification, out rule);
                    if (chekcResult)
                    {
                        AssemblyType = assemblyType;
                        AssemblySpecification = assemblySpecification;
                        var (leftRule, op, rightRule) = _specificationRuleAnalysisService.Parse(rule);
                        LeftSpecificationRule = leftRule;
                        SelectedOperation = op;
                        RightSpecificationRule = rightRule;
                        rootOccurrenceModel.ExistTable = chekcResult;
                        rootOccurrenceModel.TableName = $"{assemblyType}_{assemblySpecification}";
                    }
                }
            }
            var variableModles = Tools.GetAllVariables(flatModel);
            _loadVariableListService.LoadKeyVariables(variableModles);
        }
        /// <summary>
        /// 复制链接的变量表链接
        /// </summary>
        /// <param name="variableName"></param>
        private bool CopyLinkedVariableToClipboard(string variableName, out string sourcePath)
        {
            bool hasCopyToClipboard = false;
            var variableModles = Tools.GetAllVariables(flatModel);
            var linkedModels = variableModles.Where((v) => ((VariableModel)v).VariableName == variableName);
            sourcePath = "";
            foreach (VariableModel variable in linkedModels)
            {
                SolidEdgeFramework.SolidEdgeDocument document = variable.Document;
                SolidEdgeFramework.Variables vars = document.Variables;
                vars.CopyToClipboard(variableName);
                hasCopyToClipboard = true;
                sourcePath = document.FullName;
                break;
            }
            return hasCopyToClipboard;
        }
        /// <summary>
        /// 写入变量表
        /// </summary>
        public async Task WriteToVariableList(Window currentWindow)
        {
            if (assemblyDocument == null)
                return;
            using (CancellationTokenSource cts = new CancellationTokenSource())
            {
                var _progressViewModel = _serviceProvider.GetRequiredService<ProgressViewModel>();
                _progressViewModel.Cts = cts;
                var _progressWindow = _serviceProvider.GetRequiredService<ProgressWindow>();
                try
                {
                    var ownerWindow = GetSafeOwnerWindow(currentWindow);
                    _progressWindow.DataContext = _progressViewModel;
                    if (ownerWindow != null)
                        _progressWindow.Owner = ownerWindow;
                    _progressWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                    // 内嵌模式下不禁用父窗口，避免禁用整个应用
                    _progressWindow.Show();
                    var variableModles = Tools.GetAllVariables(flatModel);
                    _progressViewModel.MaxValue = variableModles.Count();
                    // COM对象必须在STA线程（UI线程）上调用，不能用Task.Run
                    // 使用Dispatcher异步处理，保持UI响应的同时在STA线程执行COM操作
                    try
                    {
                        assemblyDocument.Application.DisplayAlerts = false;
                        foreach (VariableModel variableModel in variableModles)
                        {
                            _progressViewModel.OccurrenceName = ((dynamic)variableModel.ParentNode.ParentNode).Name;
                            if (!variableModel.IsEdited)
                            {
                                if (_progressViewModel.Value < _progressViewModel.MaxValue) { }
                                _progressViewModel.Value++;
                                _progressViewModel.Progress = Math.Round(((double)_progressViewModel.Value) / ((double)_progressViewModel.MaxValue) * 100, 1);
                                // 让UI有机会刷新
                                await Application.Current.Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.Background);
                                continue;
                            }
                            if (cts.Token.IsCancellationRequested) //取消写入
                                break;
                            _writeToVariableService.EditVariable(variableModel);
                            variableModel.IsEdited = false;
                            if (_progressViewModel.Value < _progressViewModel.MaxValue) { }
                            _progressViewModel.Value++;
                            _progressViewModel.Progress = Math.Round(((double)_progressViewModel.Value) / ((double)_progressViewModel.MaxValue) * 100, 1);
                            // 让UI有机会刷新
                            await Application.Current.Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.Background);
                        }
                        assemblyDocument.UpdateAll(); //更新总装模型
                        foreach (VariableModel variableModel in variableModles) //重新加载所有的变量值
                        {
                            if (double.TryParse(variableModel.Value, out double oldValue))
                            {
                                double trueValue = variableModel.UnitsOfMeasure.ParseUnit((int)variableModel.Variable.UnitsType, oldValue.ToString());
                                if (trueValue != variableModel.Variable.Value)
                                    GetUnitValue(variableModel);
                            }
                        }
                    }
                    catch (Exception comEx)
                    {
                        MessageBox.Show($"COM操作错误: {comEx.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                    finally
                    {
                        assemblyDocument.Application.DisplayAlerts = true;
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"变量表写入错误:{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    if (_progressWindow.IsLoaded)
                        _progressWindow.Close();
                }

            }
        }
        /// <summary>
        /// 获取单位转换后的值
        /// </summary>
        private void GetUnitValue(VariableModel variableModel)
        {
            string unitValue = variableModel.UnitsOfMeasure.FormatUnit((int)variableModel.Variable.UnitsType, variableModel.Variable.Value);
            string[] valueInfos = unitValue.Split(' ');
            if (valueInfos.Length > 0)
            {
                variableModel.CanEditValue = true;
                variableModel.Value = valueInfos[0];
                variableModel.CanEditValue = false;
            }
            if (valueInfos.Length > 1)
                variableModel.Unit = unitValue.Split(' ')[1];
        }

        /// <summary>
        /// 函数功能向导
        /// </summary>
        public void FunctionWizard(Window currentWindow)
        {
            try
            {
                if (SelectedModel != null && SelectedModel is VariableModel selectedVariable)
                {
                    if (selectedVariable.FormalAndRangeReadOnly)
                    {
                        MessageBox.Show($"该变量为只读变量，无法设置函数向导", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                        return;
                    }
                    var _functionWizardViewModel = _serviceProvider.GetRequiredService<FunctionWizardViewModel>();
                    _functionWizardViewModel.DataReturned += (formula) =>
                    {
                        selectedVariable.Formula = formula;
                    };
                    var _functionWizardWindow = _serviceProvider.GetRequiredService<FunctionWizardWindow>();
                    _functionWizardWindow.DataContext = _functionWizardViewModel;
                    var ownerWindow = GetSafeOwnerWindow(currentWindow);
                    if (ownerWindow != null)
                        _functionWizardWindow.Owner = ownerWindow;
                    _functionWizardWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                    _functionWizardWindow.ShowDialog();
                }
                else
                {
                    MessageBox.Show($"请选择变量对象!", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                }

            }
            catch (Exception ex)
            {
                MessageBox.Show($"函数向导:{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }
        /// <summary>
        /// 数据库设置窗口
        /// </summary>
        /// <param name="currentWindow"></param>
        public void SqlSetting(Window currentWindow)
        {
            try
            {
                var _sqlSettingViewModel = _serviceProvider.GetRequiredService<SqlHelper.ViewModels.SqlSettingViewModel>();
                var _sqlSettingWindow = _serviceProvider.GetRequiredService<SqlHelper.Views.SqlSettingWindow>();
                _sqlSettingWindow.DataContext = _sqlSettingViewModel;
                
                // 如果 currentWindow 为 null（内嵌模式下可能发生），尝试获取应用主窗口
                if (currentWindow != null)
                {
                    _sqlSettingWindow.Owner = currentWindow;
                }
                else
                {
                    _sqlSettingWindow.Owner = Application.Current.MainWindow;
                }
                
                _sqlSettingWindow.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"数据库设置错误:{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }
    }
}
