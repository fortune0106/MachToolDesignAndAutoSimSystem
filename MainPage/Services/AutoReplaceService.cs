using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using Newtonsoft.Json;
using MainPage.Configs;
using DesignManager;
using SolidEdgeFramework;
using SolidEdgeAssembly;

// 别名解决命名空间冲突
using IOPath = System.IO.Path;
using SEApp = SolidEdgeFramework.Application;

namespace MainPage.Services
{
    /// <summary>
    /// 自动替换服务 - 负责处理机床模型的自动替换业务逻辑
    /// </summary>
    public class AutoReplaceService
    {

        /// <summary>
        /// 执行自动替换
        /// </summary>
        /// <param name="errorMessage">错误信息输出</param>
        /// <returns>成功返回输出路径，失败返回null</returns>
        public string Execute(out string errorMessage)
        {
            errorMessage = null;

            try
            {
                // 1. 读取SaveSetting.ini
                var settings = LoadSaveSettingConfig();
                if (settings == null || !settings.ContainsKey("SavePath") || !settings.ContainsKey("StandardAssemblyPath"))
                {
                    errorMessage = "SaveSetting.ini配置不完整";
                    return null;
                }

                string savePath = settings["SavePath"];
                string standardAssemblyPath = settings["StandardAssemblyPath"];

                // 2. 读取chooseresult.json
                var chooseResult = LoadChooseResult();
                if (chooseResult == null || !chooseResult.ContainsKey("AssemblyType") || !chooseResult.ContainsKey("Specification"))
                {
                    errorMessage = "chooseresult.json数据不完整";
                    return null;
                }

                string assemblyType = chooseResult["AssemblyType"];
                string specification = chooseResult["Specification"];
                string folderName = $"{assemblyType}_{specification}";

                // 3. 查找ASM文件
                string modelFolderPath = IOPath.Combine(standardAssemblyPath, folderName);
                
                if (!Directory.Exists(modelFolderPath))
                {
                    errorMessage = $"模型文件夹不存在: {folderName}";
                    return null;
                }

                var asmFiles = Directory.GetFiles(modelFolderPath, "*.asm")
                    .Where(f => !IOPath.GetFileName(f).Contains("new_asm"))
                    .ToList();

                if (asmFiles.Count == 0)
                {
                    errorMessage = "未找到有效的ASM文件";
                    return null;
                }

                string asmFilePath = asmFiles[0];

                // 4. 准备保存路径
                string outputPath = IOPath.Combine(savePath, folderName);
                
                if (Directory.Exists(outputPath))
                {
                    // 强制结束所有Solid Edge进程
                    KillSolidEdgeProcesses();
                    
                    // 尝试删除文件夹，最多重试3次
                    bool deleted = false;
                    for (int i = 0; i < 3; i++)
                    {
                        try
                        {
                            Directory.Delete(outputPath, true);
                            deleted = true;
                            break;
                        }
                        catch (IOException)
                        {
                            System.Threading.Thread.Sleep(1000);
                        }
                        catch (UnauthorizedAccessException)
                        {
                            System.Threading.Thread.Sleep(1000);
                        }
                    }
                    
                    if (!deleted)
                    {
                        // 删除失败，使用时间戳创建新文件夹
                        string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                        string newFolderName = $"{folderName}_{timestamp}";
                        outputPath = IOPath.Combine(savePath, newFolderName);
                        System.Diagnostics.Debug.WriteLine($"无法删除旧文件夹，使用新路径: {outputPath}");
                    }
                }
                
                Directory.CreateDirectory(outputPath);

                // 5. 调用打包函数导出模型
                string resultAssemblyPath = ExportStandardAssemblyModel(asmFilePath, outputPath, out string exportError);
                
                if (string.IsNullOrEmpty(resultAssemblyPath))
                {
                    errorMessage = $"模型导出失败: {exportError}";
                    return null;
                }

                // 等待Solid Edge完全释放文件（给DesignManager时间关闭）
                System.Threading.Thread.Sleep(2000);

                // 等待文件可访问
                int retryCount = 0;
                while (retryCount < 10)
                {
                    try
                    {
                        // 尝试打开文件检查是否可访问
                        using (var fs = new FileStream(resultAssemblyPath, FileMode.Open, FileAccess.Read, FileShare.None))
                        {
                            // 文件可访问，退出等待
                            break;
                        }
                    }
                    catch (IOException)
                    {
                        // 文件仍被占用，等待500ms后重试
                        System.Threading.Thread.Sleep(500);
                        retryCount++;
                    }
                }

                if (retryCount >= 10)
                {
                    errorMessage = "文件被占用，无法进行替换操作";
                    return null;
                }

                // 6. 应用替换建议
                ApplyReplacements(resultAssemblyPath, standardAssemblyPath, outputPath);

                return outputPath;
            }
            catch (Exception ex)
            {
                errorMessage = $"自动替换异常: {ex.Message}";
                return null;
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

        /// <summary>
        /// 导出标准装配体模型（调用DesignManager）
        /// </summary>
        private string ExportStandardAssemblyModel(string standardAssemblyPath, string savePath, out string errorMessage)
        {
            string topAssemblyPath = "";
            errorMessage = null;
            DesignManager.Application application = null;

            try
            {
                if (!File.Exists(standardAssemblyPath))
                {
                    errorMessage = "标准模型文件不存在";
                    return "";
                }

                // 使用静态绑定创建DesignManager应用
                application = new DesignManager.Application();
                application.DisplayAlerts = 0;
                application.Visible = 0;

                application.OpenFileInDesignManager(standardAssemblyPath);
                application.SetActionForAllFiles(DesignManagerAction.SaveAsAllAction, savePath);

                if (application.PerformAction() == 0)
                {
                    topAssemblyPath = IOPath.Combine(savePath, IOPath.GetFileName(standardAssemblyPath));
                }
                else
                {
                    errorMessage = "设计管理器打包失败";
                }
            }
            catch (COMException comEx)
            {
                errorMessage = $"COM错误: {comEx.Message} (0x{comEx.ErrorCode.ToString("X")})";
            }
            catch (Exception ex)
            {
                errorMessage = $"设计管理器错误: {ex.Message}";
            }
            finally
            {
                if (application != null)
                {
                    try
                    {
                        application.Quit();
                        Marshal.ReleaseComObject(application);
                        application = null;
                    }
                    catch { }
                }

                // 强制垃圾回收，释放COM对象
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();

                // 等待DesignManager进程完全退出
                System.Threading.Thread.Sleep(3000);
            }

            return topAssemblyPath;
        }

        /// <summary>
        /// 应用替换建议（读取ModifySuggestions_modify.json并执行替换）
        /// </summary>
        /// <param name="resultAssemblyPath">导出的装配体路径</param>
        /// <param name="standardAssemblyPath">标准装配路径（从SaveSetting.ini读取）</param>
        /// <param name="outputPath">输出文件夹路径</param>
        private void ApplyReplacements(string resultAssemblyPath, string standardAssemblyPath, string outputPath)
        {
            SEApp seApp = null;
            AssemblyDocument asmDoc = null;

            try
            {
                if (!File.Exists(PathConfig.ModifySuggestionsModifyJson))
                {
                    MessageBox.Show($"替换建议文件不存在: {PathConfig.ModifySuggestionsModifyJson}", "警告", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!File.Exists(resultAssemblyPath))
                {
                    MessageBox.Show($"装配体文件不存在: {resultAssemblyPath}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                string jsonContent = File.ReadAllText(PathConfig.ModifySuggestionsModifyJson);
                var replacements = JsonConvert.DeserializeObject<Dictionary<string, string>>(jsonContent);

                if (replacements == null || replacements.Count == 0)
                {
                    MessageBox.Show("ModifySuggestions_modify.json 中没有替换建议", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                // 构建零件库路径
                string componentLibraryPath = IOPath.Combine(standardAssemblyPath, "Component_Library");
                if (!Directory.Exists(componentLibraryPath))
                {
                    MessageBox.Show($"零件库目录不存在: {componentLibraryPath}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // 创建replace文件夹（如果已存在则沿用）
                string replaceFolderPath = IOPath.Combine(outputPath, "replace");
                if (!Directory.Exists(replaceFolderPath))
                {
                    Directory.CreateDirectory(replaceFolderPath);
                    Debug.WriteLine($"创建replace文件夹: {replaceFolderPath}");
                }
                else
                {
                    Debug.WriteLine($"沿用已存在的replace文件夹: {replaceFolderPath}");
                }

                // 创建 Solid Edge 应用
                Type seType = Type.GetTypeFromProgID("SolidEdge.Application");
                seApp = (SEApp)Activator.CreateInstance(seType);
                seApp.DisplayAlerts = false;
                seApp.Visible = false; // 后台运行

                // 打开装配体文件
                asmDoc = (AssemblyDocument)seApp.Documents.Open(resultAssemblyPath);
                seApp.DoIdle(); // 等待Solid Edge完成操作

                // 遍历替换清单，逐个查找并替换
                int replaceCount = 0;
                foreach (var replacement in replacements)
                {
                    string newPartName = replacement.Key;   // 用来替换的新零件（从零件库）
                    string oldPartName = replacement.Value; // 被替换的旧零件（在装配中）
                    string sourcePartPath = IOPath.Combine(componentLibraryPath, newPartName);

                    if (!File.Exists(sourcePartPath))
                    {
                        Debug.WriteLine($"零件库中未找到: {sourcePartPath}");
                        continue;
                    }

                    // 目标零件路径
                    string targetPartPath = IOPath.Combine(replaceFolderPath, newPartName);
                    
                    // 如果replace文件夹中已有同名零件，沿用现有的
                    if (File.Exists(targetPartPath))
                    {
                        Debug.WriteLine($"沿用已有零件: replace\\{newPartName}");
                    }
                    else
                    {
                        // 复制零件到replace文件夹
                        try
                        {
                            File.Copy(sourcePartPath, targetPartPath, false); // 不覆盖
                            Debug.WriteLine($"已复制零件: {newPartName} → replace\\");
                        }
                        catch (Exception copyEx)
                        {
                            Debug.WriteLine($"复制零件失败 {newPartName}: {copyEx.Message}");
                            continue;
                        }
                    }

                    // 在整个装配树中查找匹配的Occurrence
                    Occurrence foundOcc = FindOccurrenceByName(asmDoc.Occurrences, oldPartName);
                    
                    if (foundOcc != null)
                    {
                        try
                        {
                            // 替换（ReplaceAll=true表示替换所有相同的实例）
                            foundOcc.Replace(targetPartPath, true, Type.Missing);
                            seApp.DoIdle();
                            replaceCount++;
                            Debug.WriteLine($"成功替换: {oldPartName} → {newPartName}");
                        }
                        catch (Exception replaceEx)
                        {
                            Debug.WriteLine($"替换失败 {oldPartName}: {replaceEx.Message}");
                        }
                    }
                    else
                    {
                        Debug.WriteLine($"未找到零件: {oldPartName}");
                    }
                }

                // 保存装配体
                if (replaceCount > 0)
                {
                    asmDoc.Save();
                    MessageBox.Show($"替换成功！共替换了 {replaceCount} 个零件", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show("未找到需要替换的零件，请检查ModifySuggestions_modify.json文件", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"应用替换建议时发生异常: {ex.Message}\n\n详细信息: {ex.StackTrace}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                // 清理资源
                if (asmDoc != null)
                {
                    try
                    {
                        asmDoc.Close(false); // false = 不再次保存
                        Marshal.ReleaseComObject(asmDoc);
                        asmDoc = null;
                    }
                    catch { }
                }

                if (seApp != null)
                {
                    try
                    {
                        seApp.Quit();
                        Marshal.ReleaseComObject(seApp);
                        seApp = null;
                    }
                    catch { }
                }

                // 强制垃圾回收，彻底释放COM对象
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
            }
        }

        /// <summary>
        /// 强制结束所有Solid Edge相关进程
        /// </summary>
        private void KillSolidEdgeProcesses()
        {
            try
            {
                string[] processNames = { "Edge", "DesignManager", "SolidEdge" };
                
                foreach (string processName in processNames)
                {
                    var processes = Process.GetProcessesByName(processName);
                    foreach (var process in processes)
                    {
                        try
                        {
                            process.Kill();
                            process.WaitForExit(3000); // 等待最多3秒
                        }
                        catch (Exception ex)
                        {
                            Debug.WriteLine($"无法结束进程 {processName}: {ex.Message}");
                        }
                    }
                }

                // 等待进程完全退出
                System.Threading.Thread.Sleep(500);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"结束Solid Edge进程时出错: {ex.Message}");
            }
        }

        /// <summary>
        /// 递归查找匹配文件名的Occurrence
        /// </summary>
        /// <param name="occurrences">当前层级的Occurrences</param>
        /// <param name="targetFileName">要查找的文件名（例如：part.par）</param>
        /// <returns>找到的Occurrence，未找到返回null</returns>
        private Occurrence FindOccurrenceByName(Occurrences occurrences, string targetFileName)
        {
            if (occurrences == null) return null;

            for (int i = 1; i <= occurrences.Count; i++)
            {
                try
                {
                    Occurrence occ = occurrences.Item(i);
                    
                    // 获取零件文件路径
                    string occPath = "";
                    try 
                    { 
                        occPath = occ.OccurrenceFileName; 
                    }
                    catch 
                    { 
                        try { occPath = occ.OccurrenceDocument.FullName; } 
                        catch { }
                    }

                    if (string.IsNullOrEmpty(occPath)) continue;

                    string occFileName = IOPath.GetFileName(occPath);
                    string ext = IOPath.GetExtension(occPath).ToLower();

                    // 只处理.asm和.par文件
                    if (ext != ".asm" && ext != ".par") continue;

                    // 检查文件名是否匹配
                    if (occFileName.Equals(targetFileName, StringComparison.OrdinalIgnoreCase))
                    {
                        return occ; // 找到了，立即返回
                    }

                    // 如果是.asm文件，递归查找其子零件
                    if (ext == ".asm")
                    {
                        try
                        {
                            var subDoc = occ.OccurrenceDocument as AssemblyDocument;
                            if (subDoc != null && subDoc.Occurrences != null)
                            {
                                Occurrence found = FindOccurrenceByName(subDoc.Occurrences, targetFileName);
                                if (found != null)
                                {
                                    return found; // 在子装配中找到了
                                }
                            }
                        }
                        catch (Exception subEx)
                        {
                            Debug.WriteLine($"访问子装配体失败: {subEx.Message}");
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"处理Occurrence失败: {ex.Message}");
                }
            }

            return null; // 没找到
        }
    }
}
