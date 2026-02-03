using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using System.Reflection;
using System.Windows.Forms;
using SEPreviewLib;
using SolidEdgeFramework;
using SolidEdgeAssembly;
using MessageBox = System.Windows.Forms.MessageBox;

namespace MachToolDesign.Viewer3D
{
    /// <summary>
    /// View3DPanel.xaml 的交互逻辑
    /// 可嵌入的3D查看器面板（与ViewWindow3D界面一致）
    /// 支持可配置属性：Title、ShowOpenButton、ShowStatusBar、TitleBackground
    /// </summary>
    public partial class View3DPanel : System.Windows.Controls.UserControl
    {
        #region 依赖属性 - 可配置样式

        /// <summary>
        /// 标题文字
        /// </summary>
        public static readonly DependencyProperty TitleProperty =
            DependencyProperty.Register("Title", typeof(string), typeof(View3DPanel), 
                new PropertyMetadata("3D 模型预览"));

        public string Title
        {
            get => (string)GetValue(TitleProperty);
            set => SetValue(TitleProperty, value);
        }

        /// <summary>
        /// 是否显示打开按钮
        /// </summary>
        public static readonly DependencyProperty ShowOpenButtonProperty =
            DependencyProperty.Register("ShowOpenButton", typeof(bool), typeof(View3DPanel), 
                new PropertyMetadata(true));

        public bool ShowOpenButton
        {
            get => (bool)GetValue(ShowOpenButtonProperty);
            set => SetValue(ShowOpenButtonProperty, value);
        }

        /// <summary>
        /// 是否显示状态栏
        /// </summary>
        public static readonly DependencyProperty ShowStatusBarProperty =
            DependencyProperty.Register("ShowStatusBar", typeof(bool), typeof(View3DPanel), 
                new PropertyMetadata(true));

        public bool ShowStatusBar
        {
            get => (bool)GetValue(ShowStatusBarProperty);
            set => SetValue(ShowStatusBarProperty, value);
        }

        /// <summary>
        /// 标题栏背景色
        /// </summary>
        public static readonly DependencyProperty TitleBackgroundProperty =
            DependencyProperty.Register("TitleBackground", typeof(Brush), typeof(View3DPanel), 
                new PropertyMetadata(new SolidColorBrush(Color.FromRgb(0x1E, 0x1E, 0x1E))));

        public Brush TitleBackground
        {
            get => (Brush)GetValue(TitleBackgroundProperty);
            set => SetValue(TitleBackgroundProperty, value);
        }

        /// <summary>
        /// 标题文字颜色
        /// </summary>
        public static readonly DependencyProperty TitleForegroundProperty =
            DependencyProperty.Register("TitleForeground", typeof(Brush), typeof(View3DPanel), 
                new PropertyMetadata(Brushes.White));

        public Brush TitleForeground
        {
            get => (Brush)GetValue(TitleForegroundProperty);
            set => SetValue(TitleForegroundProperty, value);
        }

        #endregion

        #region 事件

        /// <summary>
        /// 状态变化事件参数
        /// </summary>
        public class StatusChangedEventArgs : EventArgs
        {
            public string StatusMessage { get; }
            public StatusChangedEventArgs(string message) => StatusMessage = message;
        }

        /// <summary>
        /// 当状态信息变化时触发
        /// </summary>
        public event EventHandler<StatusChangedEventArgs> StatusChanged;

        #endregion

        private SEPreviewCtrl _sePreviewCtrl = null;
        private HelixModelLoader _helixLoader = null;
        private List<string> _tempConvertedFiles = new List<string>();
        private string _lastOpenedFolder = "";
        private RenderEngine _currentEngine = RenderEngine.None;

        /// <summary>
        /// 渲染引擎类型
        /// </summary>
        private enum RenderEngine
        {
            None,
            SolidEdge,
            HelixToolkit
        }

        public View3DPanel()
        {
            InitializeComponent();
            this.Loaded += Panel_Loaded;
            this.Unloaded += Panel_Unloaded;
        }

        private void Panel_Unloaded(object sender, RoutedEventArgs e)
        {
            // 释放控件资源
            if (_sePreviewCtrl != null)
            {
                try
                {
                    hostArea.Child = null;
                    _sePreviewCtrl.Dispose();
                    _sePreviewCtrl = null;
                }
                catch { }
            }

            // 使用外部进程在程序退出后删除临时文件
            if (_tempConvertedFiles.Count > 0)
            {
                try
                {
                    // 使用批处理文件删除（更可靠）
                    string batchFile = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "CleanupSEPreview_" + Guid.NewGuid().ToString("N") + ".bat");
                    
                    // 构建批处理脚本内容
                    var batchContent = new System.Text.StringBuilder();
                    batchContent.AppendLine("@echo off");
                    batchContent.AppendLine("chcp 65001 >nul"); // 设置UTF-8编码支持中文路径
                    batchContent.AppendLine("timeout /t 3 /nobreak >nul"); // 等待3秒确保程序完全退出
                    
                    // 添加删除每个临时文件的命令（使用短路径名避免中文问题）
                    foreach (string tempFile in _tempConvertedFiles)
                    {
                        batchContent.AppendLine($"if exist \"{tempFile}\" del /f /q \"{tempFile}\" 2>nul");
                    }
                    
                    // 删除批处理文件自身
                    batchContent.AppendLine($"del /f /q \"{batchFile}\" 2>nul");
                    
                    // 写入批处理文件（使用UTF-8编码）
                    System.IO.File.WriteAllText(batchFile, batchContent.ToString(), System.Text.Encoding.UTF8);
                    
                    // 启动批处理（使用cmd /c执行）
                    var processStartInfo = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "cmd.exe",
                        Arguments = $"/c \"{batchFile}\"",
                        CreateNoWindow = true,
                        WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden,
                        UseShellExecute = false
                    };
                    System.Diagnostics.Process.Start(processStartInfo);
                }
                catch
                {
                    // 如果创建脚本失败，忽略错误
                }
            }
        }

        private void Panel_Loaded(object sender, RoutedEventArgs e)
        {
            InitializeSeControl();
            _helixLoader = new HelixModelLoader(viewport3D);
            SetStatus("就绪 - 支持 ASM/PAR/STP/OBJ/STL 等格式");
        }

        /// <summary>
        /// 按需初始化 Solid Edge 控件
        /// </summary>
        private void InitializeSeControl()
        {
            if (_sePreviewCtrl != null) return;

            try
            {
                _sePreviewCtrl = new SEPreviewCtrl();
                _sePreviewCtrl.Dock = System.Windows.Forms.DockStyle.Fill;
                _sePreviewCtrl.Visible = true;
                hostArea.Child = _sePreviewCtrl;
            }
            catch (Exception ex)
            {
                SetStatus("Solid Edge 控件初始化失败: " + ex.Message);
            }
        }

        /// <summary>
        /// 根据文件扩展名判断使用哪个引擎
        /// </summary>
        private RenderEngine DetermineEngine(string extension)
        {
            extension = extension.ToLower();

            // HelixToolkit 支持的格式
            if (HelixModelLoader.IsSupportedFormat(extension))
                return RenderEngine.HelixToolkit;

            // Solid Edge 支持的格式
            if (extension == ".asm" || extension == ".par" || 
                extension == ".psm" || extension == ".pwd" || extension == ".dft" ||
                extension == ".stp" || extension == ".step")
                return RenderEngine.SolidEdge;

            // 默认尝试 HelixToolkit
            return RenderEngine.HelixToolkit;
        }

        /// <summary>
        /// 切换渲染引擎视图
        /// </summary>
        private void SwitchToEngine(RenderEngine engine)
        {
            if (_currentEngine == engine) return;

            solidEdgePanel.Visibility = engine == RenderEngine.SolidEdge ? Visibility.Visible : Visibility.Collapsed;
            helixPanel.Visibility = engine == RenderEngine.HelixToolkit ? Visibility.Visible : Visibility.Collapsed;

            _currentEngine = engine;
        }

        private void SetStatus(string message)
        {
            statusTxt.Text = message;
            // 触发状态变化事件
            StatusChanged?.Invoke(this, new StatusChangedEventArgs(message));
        }

        private void BtnOpen_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "所有支持的文件|*.asm;*.par;*.stp;*.step;*.obj;*.stl;*.3ds;*.off;*.psm;*.pwd;*.dft|" +
                         "Solid Edge 文件|*.asm;*.par;*.stp;*.step|" +
                         "网格文件|*.obj;*.stl;*.3ds;*.off|" +
                         "所有文件 (*.*)|*.*",
                InitialDirectory = string.IsNullOrEmpty(_lastOpenedFolder) 
                    ? System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyDocuments) 
                    : _lastOpenedFolder,
                Title = "选择 3D 模型文件",
                CheckFileExists = true,
                CheckPathExists = true,
                Multiselect = false
            };

            if (openFileDialog.ShowDialog() != true) return;

            string selectedFile = openFileDialog.FileName;
            string ext = System.IO.Path.GetExtension(selectedFile).ToLower();
            
            try
            {
                RenderEngine targetEngine = DetermineEngine(ext);
                
                if (targetEngine == RenderEngine.HelixToolkit)
                {
                    LoadWithHelixToolkit(selectedFile);
                }
                else if (targetEngine == RenderEngine.SolidEdge)
                {
                    LoadWithSolidEdge(selectedFile);
                }
            }
            catch (Exception ex)
            {
                SetStatus("加载失败: " + ex.Message);
                MessageBox.Show($"加载文件失败:\n{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// 公开的加载模型方法，供外部调用
        /// </summary>
        /// <param name="filePath">文件完整路径</param>
        public void LoadModel(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !System.IO.File.Exists(filePath))
            {
                SetStatus("文件不存在: " + filePath);
                return;
            }

            string ext = System.IO.Path.GetExtension(filePath).ToLower();
            
            try
            {
                RenderEngine targetEngine = DetermineEngine(ext);
                
                if (targetEngine == RenderEngine.HelixToolkit)
                {
                    LoadWithHelixToolkit(filePath);
                }
                else if (targetEngine == RenderEngine.SolidEdge)
                {
                    LoadWithSolidEdge(filePath);
                }
            }
            catch (Exception ex)
            {
                SetStatus("加载失败: " + ex.Message);
            }
        }

        /// <summary>
        /// 使用 HelixToolkit 加载模型
        /// </summary>
        private void LoadWithHelixToolkit(string filePath)
        {
            SetStatus("正在使用 HelixToolkit 加载...");
            SwitchToEngine(RenderEngine.HelixToolkit);

            // 强制更新布局，确保视图完全显示
            helixPanel.UpdateLayout();
            System.Windows.Forms.Application.DoEvents();

            if (_helixLoader.LoadModel(filePath))
            {
                SetStatus($"✓ 加载成功 [HelixToolkit]: {System.IO.Path.GetFileName(filePath)}");
                _lastOpenedFolder = System.IO.Path.GetDirectoryName(filePath);
            }
            else
            {
                throw new Exception("HelixToolkit 加载失败");
            }
        }

        /// <summary>
        /// 使用 Solid Edge 加载模型
        /// </summary>
        private void LoadWithSolidEdge(string filePath)
        {
            if (_sePreviewCtrl == null)
            {
                InitializeSeControl();
                if (_sePreviewCtrl == null)
                {
                    throw new Exception("Solid Edge 控件未初始化");
                }
            }

            SwitchToEngine(RenderEngine.SolidEdge);

            string ext = System.IO.Path.GetExtension(filePath).ToLower();
            string fileToLoad = filePath;
            bool wasConverted = false;

            // STEP 格式转换
            if (ext == ".stp" || ext == ".step")
            {
                SetStatus("检测到 STEP 格式，正在转换...");
                System.Windows.Forms.Application.DoEvents();

                string errorMsg;
                var convertedFiles = StepConverter.ConvertToAsm(filePath, out errorMsg);
                if (convertedFiles != null && convertedFiles.Count > 0)
                {
                    fileToLoad = convertedFiles.Last();
                    _tempConvertedFiles.AddRange(convertedFiles);
                    wasConverted = true;
                    SetStatus("✓ STEP 转换成功，正在加载...");
                }
                else
                {
                    throw new Exception($"STEP 转换失败: {errorMsg}");
                }
            }

            // 加载到 Solid Edge 控件
            statusTxt.Text = "正在加载: " + System.IO.Path.GetFileName(fileToLoad);
            object ocx = _sePreviewCtrl.GetOcx();

            // 尝试多种加载方法
            string[] methods = { "File", "FileName", "Document" };
            string[] functions = { "ShowFile", "Open", "LoadFile" };
            bool success = false;

            foreach (var method in methods)
            {
                try
                {
                    ocx.GetType().InvokeMember(method, BindingFlags.SetProperty, null, ocx, new object[] { fileToLoad });
                    success = true;
                    break;
                }
                catch { }
            }

            if (!success)
            {
                foreach (var function in functions)
                {
                    try
                    {
                        ocx.GetType().InvokeMember(function, BindingFlags.InvokeMethod, null, ocx, new object[] { fileToLoad });
                        success = true;
                        break;
                    }
                    catch { }
                }
            }

            if (success)
            {
                _sePreviewCtrl.Refresh();
                string displayMsg = System.IO.Path.GetFileName(filePath);
                if (wasConverted) displayMsg += " (已从 STEP 转换)";
                SetStatus($"✓ 加载成功 [Solid Edge]: {displayMsg}");
                _lastOpenedFolder = System.IO.Path.GetDirectoryName(filePath);
            }
            else
            {
                throw new Exception("Solid Edge 控件无法加载该文件");
            }
        }
    }
}
