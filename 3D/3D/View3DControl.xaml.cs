using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using SEPreviewLib;

namespace MachToolDesign.Viewer3D
{
    /// <summary>
    /// View3DControl.xaml 的交互逻辑
    /// 可嵌入的3D查看器控件
    /// </summary>
    public partial class View3DControl : UserControl
    {
        private SEPreviewCtrl _sePreviewCtrl = null;
        private HelixModelLoader _helixLoader = null;
        private List<string> _tempConvertedFiles = new List<string>();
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

        /// <summary>
        /// 模型加载完成事件
        /// </summary>
        public event EventHandler<ModelLoadedEventArgs> ModelLoaded;

        /// <summary>
        /// 模型加载失败事件
        /// </summary>
        public event EventHandler<ModelLoadErrorEventArgs> ModelLoadError;

        public View3DControl()
        {
            InitializeComponent();
            this.Loaded += View3DControl_Loaded;
            this.Unloaded += View3DControl_Unloaded;
        }

        private void View3DControl_Loaded(object sender, RoutedEventArgs e)
        {
            InitializeSeControl();
            _helixLoader = new HelixModelLoader(viewport3D);
        }

        private void View3DControl_Unloaded(object sender, RoutedEventArgs e)
        {
            // 释放 Solid Edge 控件资源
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

            // 清理临时文件
            CleanupTempFiles();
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
                System.Diagnostics.Debug.WriteLine($"Solid Edge 控件初始化失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 加载3D模型文件
        /// </summary>
        /// <param name="filePath">文件完整路径</param>
        public void LoadModel(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !System.IO.File.Exists(filePath))
            {
                OnModelLoadError(new ModelLoadErrorEventArgs("文件不存在", filePath));
                return;
            }

            ShowLoading(true);
            emptyHint.Visibility = Visibility.Collapsed;

            string ext = System.IO.Path.GetExtension(filePath).ToLower();
            RenderEngine targetEngine = DetermineEngine(ext);

            try
            {
                if (targetEngine == RenderEngine.HelixToolkit)
                {
                    LoadWithHelixToolkit(filePath);
                }
                else if (targetEngine == RenderEngine.SolidEdge)
                {
                    LoadWithSolidEdge(filePath);
                }
                else
                {
                    OnModelLoadError(new ModelLoadErrorEventArgs("不支持的文件格式", filePath));
                }
            }
            catch (Exception ex)
            {
                OnModelLoadError(new ModelLoadErrorEventArgs(ex.Message, filePath));
            }
            finally
            {
                ShowLoading(false);
            }
        }

        /// <summary>
        /// 使用 HelixToolkit 加载模型
        /// </summary>
        private void LoadWithHelixToolkit(string filePath)
        {
            SwitchToEngine(RenderEngine.HelixToolkit);

            if (_helixLoader == null)
            {
                _helixLoader = new HelixModelLoader(viewport3D);
            }

            bool success = _helixLoader.LoadModel(filePath);
            if (success)
            {
                OnModelLoaded(new ModelLoadedEventArgs(System.IO.Path.GetFileName(filePath), filePath));
            }
            else
            {
                OnModelLoadError(new ModelLoadErrorEventArgs("HelixToolkit 加载失败", filePath));
            }
        }

        /// <summary>
        /// 使用 Solid Edge 加载模型
        /// </summary>
        private void LoadWithSolidEdge(string filePath)
        {
            if (_sePreviewCtrl == null)
            {
                OnModelLoadError(new ModelLoadErrorEventArgs("Solid Edge 控件未初始化", filePath));
                return;
            }

            SwitchToEngine(RenderEngine.SolidEdge);

            string ext = System.IO.Path.GetExtension(filePath).ToLower();
            string targetFile = filePath;

            // STEP 文件需要转换
            if (ext == ".stp" || ext == ".step")
            {
                string errorMessage;
                var tempFiles = StepConverter.ConvertToAsm(filePath, out errorMessage);

                if (tempFiles == null || tempFiles.Count == 0)
                {
                    OnModelLoadError(new ModelLoadErrorEventArgs($"STEP 转换失败: {errorMessage}", filePath));
                    return;
                }

                _tempConvertedFiles.AddRange(tempFiles);
                targetFile = tempFiles.FirstOrDefault(f => f.EndsWith(".asm", StringComparison.OrdinalIgnoreCase));

                if (string.IsNullOrEmpty(targetFile))
                {
                    OnModelLoadError(new ModelLoadErrorEventArgs("STEP 转换后未找到 ASM 文件", filePath));
                    return;
                }
            }

            try
            {
                // 使用dynamic调用以兼容不同版本的COM组件
                dynamic seCtrl = _sePreviewCtrl;
                seCtrl.Open(targetFile);
                OnModelLoaded(new ModelLoadedEventArgs(System.IO.Path.GetFileName(filePath), filePath));
            }
            catch (Exception ex)
            {
                OnModelLoadError(new ModelLoadErrorEventArgs($"Solid Edge 加载失败: {ex.Message}", filePath));
            }
        }

        /// <summary>
        /// 自动缩放以适应视口
        /// </summary>
        public void ZoomExtents()
        {
            if (_currentEngine == RenderEngine.HelixToolkit && viewport3D != null)
            {
                viewport3D.ZoomExtents();
            }
        }

        /// <summary>
        /// 清空场景
        /// </summary>
        public void ClearScene()
        {
            if (_helixLoader != null)
            {
                _helixLoader.ClearScene();
            }

            if (_sePreviewCtrl != null)
            {
                try
                {
                    // 使用dynamic调用以兼容不同版本的COM组件
                    dynamic seCtrl = _sePreviewCtrl;
                    seCtrl.Close();
                }
                catch { }
            }

            emptyHint.Visibility = Visibility.Visible;
            CleanupTempFiles();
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

        /// <summary>
        /// 显示/隐藏加载提示
        /// </summary>
        private void ShowLoading(bool isLoading)
        {
            loadingHint.Visibility = isLoading ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>
        /// 清理临时文件
        /// </summary>
        private void CleanupTempFiles()
        {
            foreach (string tempFile in _tempConvertedFiles)
            {
                try
                {
                    if (System.IO.File.Exists(tempFile))
                    {
                        System.IO.File.Delete(tempFile);
                    }
                }
                catch { }
            }
            _tempConvertedFiles.Clear();
        }

        /// <summary>
        /// 触发模型加载完成事件
        /// </summary>
        protected virtual void OnModelLoaded(ModelLoadedEventArgs e)
        {
            ModelLoaded?.Invoke(this, e);
            UpdateStatus($"已加载: {e.FileName}");
        }

        /// <summary>
        /// 触发模型加载失败事件
        /// </summary>
        protected virtual void OnModelLoadError(ModelLoadErrorEventArgs e)
        {
            ModelLoadError?.Invoke(this, e);
            UpdateStatus($"加载失败: {e.ErrorMessage}");
        }

        /// <summary>
        /// 打开模型按钮点击事件
        /// </summary>
        private void BtnOpen_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = "选择3D模型文件",
                Filter = "所有支持的格式|*.obj;*.stl;*.3ds;*.off;*.lwo;*.ply;*.stp;*.step;*.asm;*.par;*.psm|" +
                         "通用3D格式|*.obj;*.stl;*.3ds;*.off;*.lwo;*.ply|" +
                         "STEP文件|*.stp;*.step|" +
                         "Solid Edge文件|*.asm;*.par;*.psm|" +
                         "所有文件|*.*"
            };

            if (dialog.ShowDialog() == true)
            {
                UpdateStatus($"正在加载: {System.IO.Path.GetFileName(dialog.FileName)}");
                LoadModel(dialog.FileName);
            }
        }

        /// <summary>
        /// 更新状态栏文本
        /// </summary>
        private void UpdateStatus(string message)
        {
            if (statusTxt != null)
            {
                statusTxt.Text = message;
            }
        }
    }

    /// <summary>
    /// 模型加载完成事件参数
    /// </summary>
    public class ModelLoadedEventArgs : EventArgs
    {
        public string FileName { get; }
        public string FilePath { get; }

        public ModelLoadedEventArgs(string fileName, string filePath)
        {
            FileName = fileName;
            FilePath = filePath;
        }
    }

    /// <summary>
    /// 模型加载错误事件参数
    /// </summary>
    public class ModelLoadErrorEventArgs : EventArgs
    {
        public string ErrorMessage { get; }
        public string FilePath { get; }

        public ModelLoadErrorEventArgs(string errorMessage, string filePath)
        {
            ErrorMessage = errorMessage;
            FilePath = filePath;
        }
    }
}
