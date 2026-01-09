using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using MainPage.Configs;
using Newtonsoft.Json;

namespace MainPage.Services
{
    /// <summary>
    /// 手动替换服务 - 打开ReplacementOnly弹窗进行手动替换
    /// </summary>
    public class ManualReplacementService
    {
        /// <summary>
        /// 打开手动替换窗口
        /// </summary>
        public void OpenReplacementWindow()
        {
            try
            {
                // 创建 ReplacementWindow 控件
                var replacementControl = new ReplacementOnly.Views.ReplacementWindow();
                
                // 创建 ViewModel
                var replacementVM = new ReplacementOnly.ViewModels.MainViewModel(
                    new ReplacementOnly.Services.SolidEdgeService(
                        new ReplacementOnly.Services.DesignManagerService(),
                        new ReplacementOnly.Services.FileService()),
                    new ReplacementOnly.Services.FileService(),
                    new ReplacementOnly.Services.DesignManagerService());
                
                // 监听替换完成事件
                replacementVM.OnReplaceCompleted += (newPartName, oldPartName, asmPath) =>
                {
                    try
                    {
                        var replacements = new Dictionary<string, string>
                        {
                            { newPartName, oldPartName }
                        };
                        AutoReplaceService.UpdateMTResultJson(replacements, asmPath);
                        System.Diagnostics.Debug.WriteLine($"已更新MTresult.json: {oldPartName} → {newPartName}, SavePath: {asmPath}");
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"更新MTresult.json失败: {ex.Message}");
                    }
                };
                
                // 自动填充路径
                AutoFillPaths(replacementVM);
                
                replacementControl.DataContext = replacementVM;
                
                var window = new Window
                {
                    Title = "手动替换",
                    Content = replacementControl,
                    Width = 1000,
                    Height = 700,
                    Owner = Application.Current.MainWindow,
                    WindowStartupLocation = WindowStartupLocation.CenterOwner
                };
                
                window.Show();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"打开手动替换窗口失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 自动填充总装路径和保存路径
        /// </summary>
        private void AutoFillPaths(ReplacementOnly.ViewModels.MainViewModel viewModel)
        {
            try
            {
                // 1. 读取SaveSetting.ini
                var settings = LoadSaveSettingConfig();
                if (settings == null || !settings.ContainsKey("SavePath") || !settings.ContainsKey("StandardAssemblyPath"))
                {
                    return;
                }

                string savePath = settings["SavePath"];
                string standardAssemblyPath = settings["StandardAssemblyPath"];

                // 2. 读取chooseresult.json
                var chooseResult = LoadChooseResult();
                if (chooseResult == null || !chooseResult.ContainsKey("AssemblyType") || !chooseResult.ContainsKey("Specification"))
                {
                    return;
                }

                string assemblyType = chooseResult["AssemblyType"];
                string specification = chooseResult["Specification"];
                string folderName = $"{assemblyType}_{specification}";

                // 3. 检查是否已有已保存的ASM文件
                if (File.Exists(PathConfig.ChooseResultJson.Replace("chooseresult.json", "MTresult.json")))
                {
                    try
                    {
                        string mtResultPath = PathConfig.ChooseResultJson.Replace("chooseresult.json", "MTresult.json");
                        string mtJsonContent = File.ReadAllText(mtResultPath);
                        var mtResult = JsonConvert.DeserializeObject<dynamic>(mtJsonContent);
                        string savedAsmPath = mtResult?.SavePath?.ToString();

                        if (!string.IsNullOrEmpty(savedAsmPath) && File.Exists(savedAsmPath))
                        {
                            // 使用已保存的ASM
                            viewModel.AssemblyPath = savedAsmPath;
                            viewModel.SkipSaveAs = true; // 设置标志，不执行另存为
                            System.Diagnostics.Debug.WriteLine($"检测到已保存的ASM，直接使用: {savedAsmPath}");
                            
                            // 直接执行载入命令
                            if (viewModel.LoadAssemblyCommand.CanExecute(null))
                            {
                                viewModel.LoadAssemblyCommand.Execute(null);
                            }
                            return;
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"读取MTresult.json失败: {ex.Message}");
                    }
                }

                // 4. 如果没有已保存的ASM，执行标准流程
                // 查找标准装配ASM文件
                string modelFolderPath = Path.Combine(standardAssemblyPath, folderName);
                
                if (!Directory.Exists(modelFolderPath))
                {
                    return;
                }

                var asmFiles = Directory.GetFiles(modelFolderPath, "*.asm")
                    .Where(f => !Path.GetFileName(f).Contains("new_asm"))
                    .ToList();

                if (asmFiles.Count == 0)
                {
                    return;
                }

                string asmFilePath = asmFiles[0];

                // 4. 设置总装路径
                viewModel.AssemblyPath = asmFilePath;

                // 5. 设置目标保存文件夹路径和子文件夹名称
                viewModel.TargetPath = savePath;
                viewModel.FolderName = folderName;

                // 6. 自动执行载入命令
                if (viewModel.LoadAssemblyCommand.CanExecute(null))
                {
                    viewModel.LoadAssemblyCommand.Execute(null);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"自动填充路径失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 读取SaveSetting.ini配置文件
        /// </summary>
        private Dictionary<string, string> LoadSaveSettingConfig()
        {
            try
            {
                string configPath = PathConfig.SaveSettingFile;
                if (!File.Exists(configPath))
                {
                    return null;
                }

                var settings = new Dictionary<string, string>();
                var lines = File.ReadAllLines(configPath);

                foreach (var line in lines)
                {
                    if (string.IsNullOrWhiteSpace(line) || line.StartsWith("[") || line.StartsWith(";"))
                        continue;

                    var parts = line.Split(new[] { '=' }, 2);
                    if (parts.Length == 2)
                    {
                        settings[parts[0].Trim()] = parts[1].Trim();
                    }
                }

                return settings;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"读取SaveSetting.ini失败: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// 读取chooseresult.json文件
        /// </summary>
        private Dictionary<string, string> LoadChooseResult()
        {
            try
            {
                if (!File.Exists(PathConfig.ChooseResultJson))
                {
                    return null;
                }

                string jsonContent = File.ReadAllText(PathConfig.ChooseResultJson);
                var result = JsonConvert.DeserializeObject<Dictionary<string, string>>(jsonContent);
                return result;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"读取chooseresult.json失败: {ex.Message}");
                return null;
            }
        }
    }
}
