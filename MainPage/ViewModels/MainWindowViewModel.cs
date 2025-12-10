using MainPage.Core;
using MainPage.Models;
using System;
using System.Collections.Generic;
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

        public MainWindowModel Model
        {
            get => _model;
            set => SetProperty(ref _model, value);
        }

        public SidebarItem SelectedSidebarItem
        {
            get => _selectedSidebarItem;
            set
            {
                if (SetProperty(ref _selectedSidebarItem, value))
                {
                    OnSidebarItemSelected(value);
                }
            }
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

        // === Commands ===
        public ICommand NewCommand { get; }
        public ICommand OpenCommand { get; }
        public ICommand ImportCommand { get; }
        public ICommand ExportCommand { get; }
        public ICommand ManualCommand { get; }
        public ICommand AboutCommand { get; }
        public ICommand ThermalSimulationCommand { get; }
        public ICommand MBSSimulationCommand { get; }
        public ICommand StiffnessSimulationCommand { get; }
        public ICommand PrecisionSimulationCommand { get; }
        public ICommand ConnectDatabaseCommand { get; }

        private string _projectRoot;
        private string _resourcesDir;
        private string _iconsDir;
        private string _jsonOutputDir;

        public MainWindowViewModel()
        {
            _model = new MainWindowModel();
            InitializePaths();

            // 初始化命令
            NewCommand = new RelayCommand(_ => OnNewAction());
            OpenCommand = new RelayCommand(_ => OnOpenAction());
            ImportCommand = new RelayCommand(_ => OnImportAction());
            ExportCommand = new RelayCommand(_ => OnExportAction());
            ManualCommand = new RelayCommand(_ => OnShowManual());
            AboutCommand = new RelayCommand(_ => OnShowAbout());

            ThermalSimulationCommand = new RelayCommand(_ => OnThermalSimulation());
            MBSSimulationCommand = new RelayCommand(_ => OnMBSSimulation());
            StiffnessSimulationCommand = new RelayCommand(_ => OnStiffnessSimulation());
            PrecisionSimulationCommand = new RelayCommand(_ => OnPrecisionSimulation());
            ConnectDatabaseCommand = new RelayCommand(_ => OnConnectDatabase());
        }

        private void InitializePaths()
        {
            _projectRoot = AppDomain.CurrentDomain.BaseDirectory;
            _resourcesDir = Path.Combine(_projectRoot, "Resources");
            _iconsDir = Path.Combine(_resourcesDir, "Icons");
            _jsonOutputDir = Path.Combine(_projectRoot, "Data", "Json");
        }

        private void OnSidebarItemSelected(SidebarItem item)
        {
            if (item == null)
                return;

            // 隐藏控制面板（除非选择了"结构建模"）
            if (item.Name != "结构建模")
            {
                IsControlPanelVisible = false;
            }

            switch (item.Name)
            {
                case "结构仿真":
                    ToggleSimulationPanel();
                    StatusBarMessage = "切换到: 结构仿真";
                    break;

                case "结构建模":
                    IsControlPanelVisible = true;
                    StatusBarMessage = "切换到: 结构建模";
                    break;

                case "数据库":
                    StatusBarMessage = "切换到: 数据库";
                    // 触发视图切换事件
                    OnViewRequested?.Invoke("Database", EventArgs.Empty);
                    break;

                case "知识库":
                    StatusBarMessage = "切换到: 知识库";
                    OnViewRequested?.Invoke("KnowledgeBase", EventArgs.Empty);
                    break;

                case "模型库":
                    StatusBarMessage = "切换到: 模型库";
                    OnViewRequested?.Invoke("ModelViewer", EventArgs.Empty);
                    break;

                default:
                    StatusBarMessage = $"切换到: {item.Name}";
                    break;
            }
        }

        private void ToggleSimulationPanel()
        {
            IsSimulationPanelExpanded = !IsSimulationPanelExpanded;
            StatusBarMessage = IsSimulationPanelExpanded ? "结构仿真面板: 已展开" : "结构仿真面板: 已收起";
        }

        // === File Menu Commands ===
        private void OnNewAction()
        {
            StatusBarMessage = "新建项目...";
            // 触发建模模式激活
            OnNewProjectRequested?.Invoke(this, EventArgs.Empty);
        }

        private void OnOpenAction()
        {
            StatusBarMessage = "打开项目...";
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

        // === Events ===
        public event EventHandler OnNewProjectRequested;
        public event EventHandler OnManualRequested;
        public event EventHandler OnAboutRequested;
        public event EventHandler OnThermalSimulationRequested;
        public event EventHandler OnMBSSimulationRequested;
        public event EventHandler OnStiffnessSimulationRequested;
        public event EventHandler OnPrecisionSimulationRequested;
        public event EventHandler OnConnectDatabaseRequested;
        public event EventHandler OnViewRequested;
    }
}
