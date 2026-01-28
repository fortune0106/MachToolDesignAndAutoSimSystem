using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using MainPage.ViewModels;
using MainPage.ViewModels.NewProject;
using System.IO;
using MainPage.Models;

namespace MainPage.Views
{
    /// <summary>
    /// NewMTFDPageModelingControl.xaml 的交互逻辑
    /// 模型加载 - 使用View3DControl
    /// </summary>
    public partial class NewMTFDPageModelingControl : UserControl
    {
        private readonly NewMTFDPageModelingViewModel viewModel;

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
            if (dialog.DataContext is ConfigurationSuggestionDialogViewModel vm)
            {
                vm.Suggestions.Clear();
                foreach (var item in suggestions)
                {
                    vm.Suggestions.Add(item);
                }
                
                // 监听自动替换完成事件
                vm.AutoReplaceRequested += (s, args) =>
                {
                    viewModel.AddLog($"自动替换完成：共替换 {args.ReplaceCount} 个零件");
                    
                    if (args.SkippedItems != null && args.SkippedItems.Count > 0)
                    {
                        viewModel.AddLog($"跳过 {args.SkippedItems.Count} 条替换：");
                        foreach (var item in args.SkippedItems)
                        {
                            viewModel.AddLog($"  - {item}");
                        }
                    }
                    
                    viewModel.AddLog($"模型已保存到：{args.AsmFilePath}");
                };
            }

            // 监听对话框关闭事件
            dialog.Closed += (s, e) =>
            {
                var closedDialog = s as ConfigurationSuggestionDialog;
                if (closedDialog != null && closedDialog.IsConfirmed)
                {
                    if (closedDialog.IsAutoReplace)
                    {
                        viewModel.AddLog("用户选择：自动替换");
                        // FileWatcher会自动检测MTresult.json变化并刷新界面
                    }
                    else
                    {
                        // 手动替换逻辑
                        viewModel.AddLog("用户选择：手动替换 - 双立柱➡️单立柱");
                        
                        // 打开手动替换窗口
                        var manualReplaceService = new Services.ManualReplacementService();
                        manualReplaceService.OpenReplacementWindow();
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
                Filter = "3D模型文件|*.obj;*.stl;*.3ds;*.off;*.lwo;*.ply;*.stp;*.step;*.asm;*.par;*.psm|" +
                         "OBJ文件|*.obj|" +
                         "STL文件|*.stl|" +
                         "STEP文件|*.stp;*.step|" +
                         "Solid Edge文件|*.asm;*.par;*.psm|" +
                         "所有文件|*.*"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    // 使用View3DControl加载模型
                    view3DControl.LoadModel(dialog.FileName);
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

        /// <summary>
        /// 从JSON文件加载优化建议
        /// </summary>
        private List<Models.SuggestionItem> LoadSuggestionsFromJson()
        {
            string jsonPath = PathConfig.ModifySuggestionsJson;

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
