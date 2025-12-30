using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Media3D;
using Microsoft.Win32;
using HelixToolkit.Wpf;
using MainPage.ViewModels;
using System.IO;

namespace MainPage.Views
{
    /// <summary>
    /// NewMTFDPageModelingControl.xaml 的交互逻辑
    /// </summary>
    public partial class NewMTFDPageModelingControl : UserControl
    {
        private readonly NewMTFDPageModelingViewModel viewModel;
        private readonly List<ModelVisual3D> loadedModels = new List<ModelVisual3D>();
        private readonly Dictionary<GeometryModel3D, Material> originalMaterials = new Dictionary<GeometryModel3D, Material>();
        private bool isWireframeMode;
        private bool hasLoadedModel; // 标记是否已加载过模型
        private const string DEFAULT_MODEL_PATH = @"E:\Desktop\ys7232替换01\test.obj";

        public NewMTFDPageModelingControl()
        {
            InitializeComponent();
            
            // 先加载数据库配置
            LoadDatabaseConfig();
            
            // 创建数据库服务并注入到ViewModel
            var database = new SqlHelper.Services.MySqlDatabase();
            viewModel = new NewMTFDPageModelingViewModel(database);
            DataContext = viewModel;
            
            // 注入优化建议对话框打开方法
            viewModel.ShowOptimizationSuggestion = ShowConfigurationSuggestionDialog;
            
            // 监听可见性变化，而不是 Loaded 事件
            IsVisibleChanged += OnVisibilityChanged;
        }

        // 控件可见性变化时触发
        private void OnVisibilityChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            // 只有在第一次变为可见时才加载模型
            if ((bool)e.NewValue && !hasLoadedModel)
            {
                hasLoadedModel = true;
                LoadDefaultModel();
            }
        }

        // 加载默认模型
        private void LoadDefaultModel()
        {
            if (File.Exists(DEFAULT_MODEL_PATH))
            {
                try
                {
                    LoadModel(DEFAULT_MODEL_PATH);
                    viewModel.AddLog($"自动加载模型: {Path.GetFileName(DEFAULT_MODEL_PATH)}");
                    
                    // 加载完成后弹出构型设计建议对话框
                    ShowConfigurationSuggestionDialog();
                }
                catch (Exception ex)
                {
                    viewModel.AddLog($"自动加载模型失败: {ex.Message}");
                }
            }
            else
            {
                viewModel.AddLog($"默认模型文件不存在: {DEFAULT_MODEL_PATH}");
            }
        }

        // 显示构型设计建议对话框
        private void ShowConfigurationSuggestionDialog()
        {
            // 读取建议JSON
            var suggestions = LoadSuggestionsFromJson();
            if (suggestions == null || suggestions.Count == 0)
            {
                viewModel.AddLog("未找到优化建议");
                MessageBox.Show("暂无优化建议", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dialog = new ConfigurationSuggestionDialog
            {
                Owner = Window.GetWindow(this)
            };
            
            // 设置建议数据
            if (dialog.DataContext is ViewModels.ConfigurationSuggestionDialogViewModel vm)
            {
                vm.Suggestions.Clear();
                foreach (var item in suggestions)
                {
                    vm.Suggestions.Add(item);
                }
            }

            // 监听对话框关闭事件
            dialog.Closed += (s, e) =>
            {
                var closedDialog = s as ConfigurationSuggestionDialog;
                if (closedDialog != null && closedDialog.IsConfirmed)
                {
                    if (closedDialog.IsAutoReplace)
                    {
                        // 自动替换逻辑
                        viewModel.AddLog("用户选择：自动替换 - 双立柱➡️单立柱");
                        MessageBox.Show("自动替换功能正在开发中...", "提示", 
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        // 手动替换逻辑
                        viewModel.AddLog("用户选择：手动替换 - 双立柱➡️单立柱");
                        MessageBox.Show("手动替换功能正在开发中...", "提示", 
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
            };

            // 使用非模态方式显示对话框
            dialog.Show();
        }


        // 打开模型文件
        private void OpenModelButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "选择3D模型文件",
                Filter = "3D模型文件|*.obj;*.stl;*.3ds;*.off;*.lwo;*.ply|" +
                         "OBJ文件|*.obj|" +
                         "STL文件|*.stl|" +
                         "所有文件|*.*"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    LoadModel(dialog.FileName);
                    viewModel.AddLog($"成功加载模型: {Path.GetFileName(dialog.FileName)}");
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"加载模型失败: {ex.Message}", "错误", 
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    viewModel.AddLog($"加载失败: {ex.Message}");
                }
            }
        }

        // 加载3D模型
        private void LoadModel(string filePath)
        {
            // 清除现有模型（保留灯光）
            for (int i = viewport3D.Children.Count - 1; i >= 0; i--)
            {
                if (viewport3D.Children[i] is ModelVisual3D visual && 
                    !(visual.Content is Model3DGroup))
                {
                    viewport3D.Children.RemoveAt(i);
                }
            }

            // 清空缓存
            loadedModels.Clear();
            originalMaterials.Clear();
            isWireframeMode = false;

            // 使用 HelixToolkit 导入模型
            var importer = new ModelImporter();
            var model3D = importer.Load(filePath);

            var modelVisual = new ModelVisual3D
            {
                Content = model3D
            };

            viewport3D.Children.Add(modelVisual);
            loadedModels.Add(modelVisual);

            // 保存原始材质
            SaveOriginalMaterials(model3D);
            
            // 自动适配视角
            viewport3D.ZoomExtents();

            // 隐藏"未加载模型"提示
            emptyModelHint.Visibility = Visibility.Collapsed;

            // 更新模型信息
            var fileInfo = new FileInfo(filePath);
            var fileSizeMB = (fileInfo.Length / 1024.0 / 1024.0).ToString("F2");
            modelInfoText.Text = $"{fileInfo.Name} ({fileSizeMB} MB)";
        }

        // 保存原始材质
        private void SaveOriginalMaterials(Model3D model)
        {
            if (model is Model3DGroup group)
            {
                foreach (var child in group.Children)
                {
                    SaveOriginalMaterials(child);
                }
            }
            else if (model is GeometryModel3D geoModel && geoModel.Material != null)
            {
                originalMaterials[geoModel] = geoModel.Material;
            }
        }

        // 重置视角
        private void ResetCameraButton_Click(object sender, RoutedEventArgs e)
        {
            viewport3D.Camera.Position = new Point3D(10, 10, 10);
            viewport3D.Camera.LookDirection = new Vector3D(-10, -10, -10);
            viewport3D.Camera.UpDirection = new Vector3D(0, 1, 0);
            viewModel.AddLog("重置视角");
        }

        // 适配窗口
        private void ZoomExtentsButton_Click(object sender, RoutedEventArgs e)
        {
            viewport3D.ZoomExtents();
            viewModel.AddLog("适配窗口");
        }

        // 缩放滑块变化
        private void ZoomSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (viewport3D != null && viewport3D.Camera is PerspectiveCamera camera)
            {
                camera.FieldOfView = 45 / e.NewValue;
            }
        }

        // 灯光角度滑块变化
        private void LightAngleSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (mainLight == null) return;

            // 将角度转换为弧度
            double angleRad = e.NewValue * Math.PI / 180.0;
            
            // 计算新的光源方向（绕Y轴旋转，保持从上方照射）
            double x = Math.Sin(angleRad);
            double y = -1; // 保持从上方45度角照射
            double z = Math.Cos(angleRad);
            
            mainLight.Direction = new Vector3D(x, y, z);
            
            // 同时调整补光方向（相反方向）
            if (fillLight != null)
            {
                fillLight.Direction = new Vector3D(-x * 0.5, 0.5, -z * 0.5);
            }
        }

        // 线框模式开启
        private void WireframeToggle_Checked(object sender, RoutedEventArgs e)
        {
            if (loadedModels.Count == 0) return;

            isWireframeMode = true;

            foreach (var modelVisual in loadedModels)
            {
                ApplyWireframeMode(modelVisual.Content);
            }

            viewModel.AddLog("切换到线框模式");
        }

        // 线框模式关闭
        private void WireframeToggle_Unchecked(object sender, RoutedEventArgs e)
        {
            if (loadedModels.Count == 0) return;

            isWireframeMode = false;

            foreach (var modelVisual in loadedModels)
            {
                RestoreSolidMode(modelVisual.Content);
            }

            viewModel.AddLog("切换到实体模式");
        }

        // 应用线框模式
        private void ApplyWireframeMode(Model3D model)
        {
            if (model is Model3DGroup group)
            {
                foreach (var child in group.Children)
                {
                    ApplyWireframeMode(child);
                }
            }
            else if (model is GeometryModel3D geoModel && geoModel.Geometry is MeshGeometry3D mesh)
            {
                // 创建线框材质：半透明 + 边框
                var wireframeMaterial = new MaterialGroup();
                
                // 半透明主体
                wireframeMaterial.Children.Add(new DiffuseMaterial(
                    new System.Windows.Media.SolidColorBrush(
                        System.Windows.Media.Color.FromArgb(30, 100, 150, 200))));
                
                // 边框效果（使用发光材质模拟）
                wireframeMaterial.Children.Add(new EmissiveMaterial(
                    new System.Windows.Media.SolidColorBrush(
                        System.Windows.Media.Color.FromRgb(100, 150, 255))));

                geoModel.Material = wireframeMaterial;
                geoModel.BackMaterial = wireframeMaterial;
            }
        }

        // 恢复实体模式
        private void RestoreSolidMode(Model3D model)
        {
            if (model is Model3DGroup group)
            {
                foreach (var child in group.Children)
                {
                    RestoreSolidMode(child);
                }
            }
            else if (model is GeometryModel3D geoModel)
            {
                // 恢复原始材质
                if (originalMaterials.ContainsKey(geoModel))
                {
                    geoModel.Material = originalMaterials[geoModel];
                    geoModel.BackMaterial = null;
                }
            }
        }

        /// <summary>
        /// 从JSON文件加载优化建议
        /// </summary>
        private List<Models.SuggestionItem> LoadSuggestionsFromJson()
        {
            const string jsonPath = @"E:\Desktop\CAD_modles\ModifySuggestions.json";

            try
            {
                if (!File.Exists(jsonPath))
                {
                    viewModel.AddLog($"建议文件不存在: {jsonPath}");
                    return new List<Models.SuggestionItem>();
                }

                string jsonContent = File.ReadAllText(jsonPath);
                var dict = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, string>>(jsonContent);

                if (dict == null || dict.Count == 0)
                    return new List<Models.SuggestionItem>();

                var suggestions = dict.Select(kvp => new Models.SuggestionItem
                {
                    FromPart = kvp.Key,
                    ToPart = kvp.Value
                }).ToList();

                viewModel.AddLog($"成功加载 {suggestions.Count} 条优化建议");
                return suggestions;
            }
            catch (Exception ex)
            {
                viewModel.AddLog($"加载建议失败: {ex.Message}");
                return new List<Models.SuggestionItem>();
            }
        }

        /// <summary>
        /// 加载数据库配置
        /// </summary>
        private void LoadDatabaseConfig()
        {
            try
            {
                var sqlSettingService = new SqlHelper.Services.SqlSettingService();
                sqlSettingService.LoadSqlSetting(out string serverPath, out string port, out string database, 
                    out string userName, out string password);

                if (string.IsNullOrEmpty(serverPath))
                {
                    System.Diagnostics.Debug.WriteLine("未找到SqlSetting.ini配置文件，使用默认配置");
                    return;
                }

                SqlHelper.Services.DbConfig.ConnectionString = 
                    $"Server={serverPath};Port={port};Database={database};User={userName};Password={password};";
                
                System.Diagnostics.Debug.WriteLine($"已加载数据库配置: {serverPath}:{port}/{database}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"加载数据库配置失败: {ex.Message}");
            }
        }
    }
}
