using MainPage.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
namespace MainPage.ViewModels
{
    /// <summary>
    /// 主窗口 ViewModel
    /// 处理窗口的业务逻辑、命令和状态管理
    /// </summary>
    public class MainWindowViewModel : ViewModelBase
    {
        private MainWindowModel _model;
        private SidebarItem _selectedSidebarItem;
        private string _statusBarMessage = "就绪";
        private int _sidebarWidth = 270;
        private bool _isSimulationPanelExpanded = false;
        private bool _isControlPanelVisible = false;
        private ObservableCollection<RecentProjectItem> _recentProjects;
        private ObservableCollection<Services.FolderItem> _recentFolders;

        public MainWindowModel Model
        {
            get => _model;
            set => SetProperty(ref _model, value);
        }
        public string StatusBarMessage
        {
            get => _statusBarMessage;
            set => SetProperty(ref _statusBarMessage, value);
        }

        public int SidebarWidth
        {
            get => _sidebarWidth;
            set => SetProperty(ref _sidebarWidth, value);
        }

        public bool IsSimulationPanelExpanded
        {
            get => _isSimulationPanelExpanded;
            set => SetProperty(ref _isSimulationPanelExpanded, value);
        }

        public bool IsControlPanelVisible
        {
            get => _isControlPanelVisible;
            set => SetProperty(ref _isControlPanelVisible, value);
        }

        /// <summary>
        /// 最近打开的项目列表
        /// </summary>
        public ObservableCollection<RecentProjectItem> RecentProjects
        {
            get => _recentProjects;
            set => SetProperty(ref _recentProjects, value);
        }

        /// <summary>
        /// 最近打开的文件夹列表
        /// </summary>
        public ObservableCollection<Services.FolderItem> RecentFolders
        {
            get => _recentFolders;
            set => SetProperty(ref _recentFolders, value);
        }

        // === Commands ===
        public ICommand NewCommand { get; }
        public ICommand OpenCommand { get; }
        public ICommand SaveCommand { get; }
        public ICommand SaveAsCommand { get; }
        public ICommand UndoCommand { get; }
        public ICommand RedoCommand { get; }
        public ICommand UndoAllCommand { get; }
        public ICommand ImportCommand { get; }
        public ICommand ExportCommand { get; }
        public ICommand ManualCommand { get; }
        public ICommand AboutCommand { get; }
        public ICommand ThermalSimulationCommand { get; }
        public ICommand MBSSimulationCommand { get; }
        public ICommand StiffnessSimulationCommand { get; }
        public ICommand PrecisionSimulationCommand { get; }
        public ICommand ConnectDatabaseCommand { get; }
        public ICommand ConnectKnowledgebaseCommand { get; }
        public ICommand ConnectModelbaseCommand { get; }
        public ICommand StructuralModelingCommand { get; }
        public ICommand MultibodySimulationCommand { get; }
        public ICommand AccuracyAllocationCommand { get; }
        public ICommand VirtualTuningCommand { get; }

        // === 侧边栏命令 ===
        public ICommand BrowseCommand { get; }
        public ICommand NewPartCommand { get; }
        public ICommand NewSheetMetalCommand { get; }
        public ICommand NewAssemblyCommand { get; }
        public ICommand NewWeldmentCommand { get; }
        public ICommand NewDrawingCommand { get; }
        public ICommand NewMultibodyDynamicsCommand { get; }
        public ICommand NewAccuracyAllocationCommand { get; }
        public ICommand OpenRecentProjectCommand { get; }



        private string _projectRoot;
        private string _resourcesDir;
        private string _iconsDir;
        private string _jsonOutputDir;

        public MainWindowViewModel()
        {
            _model = new MainWindowModel();
            InitializePaths();
            InitializeRecentProjects();

            // 初始化命令
            NewCommand = new RelayCommand(_ => OnNewAction());
            OpenCommand = new RelayCommand(_ => OnOpenAction());
            SaveCommand = new RelayCommand(_ => OnSaveAction());
            SaveAsCommand = new RelayCommand(_ => OnSaveAsAction());
            UndoCommand = new RelayCommand(_ => OnUndoAction());
            RedoCommand = new RelayCommand(_ => OnRedoAction());
            UndoAllCommand = new RelayCommand(_ => OnUndoAllAction());
            ImportCommand = new RelayCommand(_ => OnImportAction());
            ExportCommand = new RelayCommand(_ => OnExportAction());
            ManualCommand = new RelayCommand(_ => OnShowManual());
            AboutCommand = new RelayCommand(_ => OnShowAbout());

            ThermalSimulationCommand = new RelayCommand(_ => OnThermalSimulation());
            MBSSimulationCommand = new RelayCommand(_ => OnMBSSimulation());
            StiffnessSimulationCommand = new RelayCommand(_ => OnStiffnessSimulation());
            PrecisionSimulationCommand = new RelayCommand(_ => OnPrecisionSimulation());
            ConnectDatabaseCommand = new RelayCommand(_ => OnConnectDatabase());
            ConnectKnowledgebaseCommand = new RelayCommand(_ => OnConnectKnowledgebase());
            ConnectModelbaseCommand = new RelayCommand(_ => OnConnectModelbase());
            StructuralModelingCommand = new RelayCommand(_ => OnStructuralModeling());
            MultibodySimulationCommand = new RelayCommand(_ => OnMultibodySimulation());
            AccuracyAllocationCommand = new RelayCommand(_ => OnAccuracyAllocation());
            VirtualTuningCommand = new RelayCommand(_ => OnVirtualTuning());

            BrowseCommand = new RelayCommand(_ => OnBrowse());
            NewPartCommand = new RelayCommand(_ => OnNewPart());
            NewSheetMetalCommand = new RelayCommand(_ => OnNewSheetMetal());
            NewAssemblyCommand = new RelayCommand(_ => OnNewAssembly());
            NewWeldmentCommand = new RelayCommand(_ => OnNewWeldment());
            NewDrawingCommand = new RelayCommand(_ => OnNewDrawing());
            NewMultibodyDynamicsCommand = new RelayCommand(_ => OnNewMultibodyDynamics());
            NewAccuracyAllocationCommand = new RelayCommand(_ => OnNewAccuracyAllocation());
            OpenRecentProjectCommand = new RelayCommand(param => OnOpenRecentProject(param as RecentProjectItem));
        }

        private void InitializeRecentProjects()
        {
            // 从配置文件加载最近打开的项目
            var recentProjects = Services.RecentProjectsService.LoadRecentProjects();
            RecentProjects = new ObservableCollection<RecentProjectItem>(recentProjects);

            // 加载文件夹列表
            var recentFolders = Services.RecentProjectsService.GetRecentFolders();
            RecentFolders = new ObservableCollection<Services.FolderItem>(recentFolders);
        }

        /// <summary>
        /// 刷新最近项目列表
        /// </summary>
        public void RefreshRecentProjects()
        {
            var recentProjects = Services.RecentProjectsService.LoadRecentProjects();
            RecentProjects.Clear();
            foreach (var project in recentProjects)
            {
                RecentProjects.Add(project);
            }

            var recentFolders = Services.RecentProjectsService.GetRecentFolders();
            RecentFolders.Clear();
            foreach (var folder in recentFolders)
            {
                RecentFolders.Add(folder);
            }
        }

        private void InitializePaths()
        {
            _projectRoot = AppDomain.CurrentDomain.BaseDirectory;
            _resourcesDir = Path.Combine(_projectRoot, "Resources");
            _iconsDir = Path.Combine(_resourcesDir, "Icons");
            _jsonOutputDir = Path.Combine(_projectRoot, "Data", "Json");
        }
        // === File Menu Commands ===
        private void OnNewAction()
        {
            StatusBarMessage = "新建机床正向设计项目...";
            OnNewProjectRequested?.Invoke(this, EventArgs.Empty);
        }

        private void OnOpenAction()
        {
            StatusBarMessage = "打开项目...";
        }

        private void OnSaveAction()
        {
            StatusBarMessage = "保存项目...";
        }

        private void OnSaveAsAction()
        {
            StatusBarMessage = "另存为...";
        }

        private void OnUndoAction()
        {
            StatusBarMessage = "撤销上一步操作...";
        }

        private void OnRedoAction()
        {
            StatusBarMessage = "重做操作...";
        }

        private void OnUndoAllAction()
        {
            StatusBarMessage = "撤销所有操作...";
        }

        private void OnImportAction()
        {
            StatusBarMessage = "导入数据...";
        }

        private void OnExportAction()
        {
            StatusBarMessage = "导出数据...";
        }

        // === Help Menu Commands ===
        private void OnShowManual()
        {
            StatusBarMessage = "打开使用说明...";
            OnManualRequested?.Invoke(this, EventArgs.Empty);
        }

        private void OnShowAbout()
        {
            StatusBarMessage = "关于本软件...";
            OnAboutRequested?.Invoke(this, EventArgs.Empty);
        }

        // === Simulation Commands ===
        private void OnThermalSimulation()
        {
            StatusBarMessage = "启动热分析仿真...";
            OnThermalSimulationRequested?.Invoke(this, EventArgs.Empty);
        }

        private void OnMBSSimulation()
        {
            StatusBarMessage = "启动 MBS 仿真...";
            OnMBSSimulationRequested?.Invoke(this, EventArgs.Empty);
        }

        private void OnStiffnessSimulation()
        {
            StatusBarMessage = "启动刚度仿真...";
            OnStiffnessSimulationRequested?.Invoke(this, EventArgs.Empty);
        }

        private void OnPrecisionSimulation()
        {
            StatusBarMessage = "启动精度仿真...";
            OnPrecisionSimulationRequested?.Invoke(this, EventArgs.Empty);
        }

        private void OnConnectDatabase()
        {
            StatusBarMessage = "连接数据库...";
            OnConnectDatabaseRequested?.Invoke(this, EventArgs.Empty);
        }
        private void OnConnectKnowledgebase()
        {
            StatusBarMessage = "连接知识库...";
            OnConnectKnowledgebaseRequested?.Invoke(this, EventArgs.Empty);
        }
        private void OnConnectModelbase()
        {
            StatusBarMessage = "连接模型库...";
            OnConnectModelbaseRequested?.Invoke(this, EventArgs.Empty);
        }

        private void OnStructuralModeling()
        {
            StatusBarMessage = "打开结构建模...";
            OnStructuralModelingRequested?.Invoke(this, EventArgs.Empty);
        }

        private void OnMultibodySimulation()
        {
            StatusBarMessage = "打开多体仿真...";
            OnMultibodySimulationRequested?.Invoke(this, EventArgs.Empty);
        }
        private void OnVirtualTuning()
        {
            StatusBarMessage = "新建虚拟装调项目...";
            OnVirtualTuningRequested?.Invoke(this, EventArgs.Empty);
        }

        private void OnAccuracyAllocation()
        {
            StatusBarMessage = "打开精度分配...";
            OnAccuracyAllocationRequested?.Invoke(this, EventArgs.Empty);
        }

        // === 侧边栏命令实现 ===
        private void OnBrowse()
        {
            StatusBarMessage = "浏览文件...";
            OnOpenAction();
        }

        private void OnNewPart()
        {
            StatusBarMessage = "新建AI推理项目...";
            OnNewPartRequested?.Invoke(this, EventArgs.Empty);
        }

        private void OnNewSheetMetal()
        {
            StatusBarMessage = "新建结构建模项目...";
            OnNewSheetMetalRequested?.Invoke(this, EventArgs.Empty);
        }

        private void OnNewAssembly()
        {
            StatusBarMessage = "新建静动热仿真项目...";
            OnNewAssemblyRequested?.Invoke(this, EventArgs.Empty);
        }

        private void OnNewWeldment()
        {
            StatusBarMessage = "新建焊接...";
            OnNewWeldmentRequested?.Invoke(this, EventArgs.Empty);
        }

        private void OnNewDrawing()
        {
            StatusBarMessage = "新建工程图...";
            OnNewDrawingRequested?.Invoke(this, EventArgs.Empty);
        }

        private void OnNewMultibodyDynamics()
        {
            StatusBarMessage = "新建多体动力学仿真项目...";
            OnNewMultibodyDynamicsRequested?.Invoke(this, EventArgs.Empty);
        }

        private void OnNewAccuracyAllocation()
        {
            StatusBarMessage = "新建精度分配项目...";
            OnNewAccuracyAllocationRequested?.Invoke(this, EventArgs.Empty);
        }

        private void OnOpenRecentProject(RecentProjectItem project)
        {
            if (project == null) return;
            StatusBarMessage = $"打开项目: {project.FileName}";
            OnOpenRecentProjectRequested?.Invoke(this, project);
        }
        

        public event EventHandler OnMultibodySimulationRequested;
        public event EventHandler OnAccuracyAllocationRequested;
        // === Events ===
        public event EventHandler OnNewProjectRequested;
        public event EventHandler OnManualRequested;
        public event EventHandler OnAboutRequested;
        public event EventHandler OnThermalSimulationRequested;
        public event EventHandler OnMBSSimulationRequested;
        public event EventHandler OnStiffnessSimulationRequested;
        public event EventHandler OnPrecisionSimulationRequested;
        public event EventHandler OnConnectDatabaseRequested;
        public event EventHandler OnConnectKnowledgebaseRequested;
        public event EventHandler OnConnectModelbaseRequested;
        public event EventHandler OnStructuralModelingRequested;
        public event EventHandler OnVirtualTuningRequested;

        // 侧边栏相关事件
        public event EventHandler OnNewPartRequested;
        public event EventHandler OnNewSheetMetalRequested;
        public event EventHandler OnNewAssemblyRequested;
        public event EventHandler OnNewWeldmentRequested;
        public event EventHandler OnNewDrawingRequested;
        public event EventHandler OnNewMultibodyDynamicsRequested;
        public event EventHandler OnNewAccuracyAllocationRequested;
        public event EventHandler<RecentProjectItem> OnOpenRecentProjectRequested;

        public event EventHandler OnViewRequested;
    }
}
