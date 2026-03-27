using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using Newtonsoft.Json;
using DesignManager;
using SolidEdgeFramework;
using SolidEdgeAssembly;
using MySqlConnector;
using MainPage.Models;
using MainPage.ViewModels.NewProject;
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
        private static System.Windows.Window _round2ProgressWindow;
        private System.Threading.Thread _round2Thread;

        public AutoReplaceService()
        {
        }

        private static void ShowRound2ProgressPopup()
        {
            try
            {
                if (System.Windows.Application.Current == null) return;

                System.Windows.Application.Current.Dispatcher.BeginInvoke(new Action(() =>
                {
                    try
                    {
                        if (_round2ProgressWindow != null)
                        {
                            return;
                        }

                        _round2ProgressWindow = new System.Windows.Window
                        {
                            Title = "提示",
                            Width = 320,
                            Height = 120,
                            WindowStartupLocation = WindowStartupLocation.CenterScreen,
                            ResizeMode = ResizeMode.NoResize,
                            WindowStyle = WindowStyle.ToolWindow,
                            ShowInTaskbar = false,
                            Topmost = true,
                            Content = new Grid
                            {
                                Margin = new Thickness(16),
                                Children =
                                {
                                    new TextBlock
                                    {
                                        Text = "简化模型自动替换中",
                                        HorizontalAlignment = HorizontalAlignment.Center,
                                        VerticalAlignment = VerticalAlignment.Center,
                                        FontSize = 16
                                    }
                                }
                            }
                        };

                        _round2ProgressWindow.Show();
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"[ExecuteDualRound] 显示第二轮提示窗失败: {ex.Message}");
                    }
                }));
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ExecuteDualRound] 调度第二轮提示窗失败: {ex.Message}");
            }
        }

        private static void CloseRound2ProgressPopup()
        {
            try
            {
                if (System.Windows.Application.Current == null) return;

                System.Windows.Application.Current.Dispatcher.BeginInvoke(new Action(() =>
                {
                    try
                    {
                        if (_round2ProgressWindow == null) return;

                        _round2ProgressWindow.Close();
                        _round2ProgressWindow = null;
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"[ExecuteDualRound] 关闭第二轮提示窗失败: {ex.Message}");
                    }
                }));
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ExecuteDualRound] 调度关闭第二轮提示窗失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 执行自动替换
        /// </summary>
        /// <param name="errorMessage">错误信息输出</param>
        /// <param name="replaceCount">替换的零件数量</param>
        /// <param name="skippedItems">跳过的替换项及原因</param>
        /// <param name="asmFilePath">输出ASM文件完整路径</param>
        /// <returns>成功返回输出路径，失败返回null</returns>
        public string Execute(out string errorMessage, out int replaceCount, out List<string> skippedItems, out string asmFilePath)
        {
            errorMessage = null;            asmFilePath = null;
            try
            {
                // 1. 读取SaveSetting.ini
                var settings = LoadSaveSettingConfig();
                if (settings == null || !settings.ContainsKey("SavePath") || !settings.ContainsKey("StandardAssemblyPath"))
                {
                    errorMessage = "SaveSetting.ini配置不完整";
                    replaceCount = 0;
                    skippedItems = new List<string>();
                    return null;
                }

                string savePath = settings["SavePath"];
                string standardAssemblyPath = settings["StandardAssemblyPath"];

                // 2. 读取chooseresult.json
                var chooseResult = LoadChooseResult();
                if (chooseResult == null || !chooseResult.ContainsKey("AssemblyType") || !chooseResult.ContainsKey("Specification"))
                {
                    errorMessage = "chooseresult.json数据不完整";
                    replaceCount = 0;
                    skippedItems = new List<string>();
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
                    replaceCount = 0;
                    skippedItems = new List<string>();
                    return null;
                }

                var asmFiles = Directory.GetFiles(modelFolderPath, "*.asm")
                    .Where(f => !IOPath.GetFileName(f).Contains("new_asm"))
                    .ToList();

                if (asmFiles.Count == 0)
                {
                    errorMessage = "未找到有效的ASM文件";
                    replaceCount = 0;
                    skippedItems = new List<string>();
                    return null;
                }

                string sourceAsmPath = asmFiles[0];

                // 4. 检查是否已有已保存的ASM文件
                string resultAssemblyPath = null;
                string outputPath = null;
                bool useExistingSave = false;

                string sendJsonPath = IOPath.Combine(IOPath.GetDirectoryName(PathConfig.MTResultJson), "MTresultSend.json");
                if (File.Exists(sendJsonPath))
                {
                    try
                    {
                        string sendJsonContent = File.ReadAllText(sendJsonPath);
                        var sendData = JsonConvert.DeserializeObject<dynamic>(sendJsonContent);
                        string savedAsmPath = sendData?.StandardAssemblyPath?.ToString();

                        if (!string.IsNullOrEmpty(savedAsmPath) && File.Exists(savedAsmPath))
                        {
                            resultAssemblyPath = savedAsmPath;
                            outputPath = IOPath.GetDirectoryName(savedAsmPath);
                            useExistingSave = true;
                            Debug.WriteLine($"检测到已保存的ASM，直接使用: {savedAsmPath}");
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"读取MTresultSend.json失败: {ex.Message}");
                    }
                }

                // 5. 如果没有已保存的ASM，执行标准流程（准备保存路径和导出模型）
                if (!useExistingSave)
                {
                    outputPath = IOPath.Combine(savePath, folderName);
                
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
                        errorMessage = $"文件夹已被占用，请手动删除后重试: {outputPath}";
                        replaceCount = 0;
                        skippedItems = new List<string>();
                        return null;
                    }
                }
                
                Directory.CreateDirectory(outputPath);

                // 5. 调用打包函数导出模型
                resultAssemblyPath = ExportStandardAssemblyModel(sourceAsmPath, outputPath, out string exportError);
                
                if (string.IsNullOrEmpty(resultAssemblyPath))
                {
                    errorMessage = $"模型导出失败: {exportError}";
                    replaceCount = 0;
                    skippedItems = new List<string>();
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
                    replaceCount = 0;
                    skippedItems = new List<string>();
                    return null;
                }
                }

                // 6. 应用替换建议
                int actualReplaceCount = ApplyReplacements(resultAssemblyPath, standardAssemblyPath, outputPath, out List<string> skipped);
                replaceCount = actualReplaceCount;
                skippedItems = skipped;
                asmFilePath = resultAssemblyPath;

                return outputPath;
            }
            catch (Exception ex)
            {
                errorMessage = $"自动替换异常: {ex.Message}";
                replaceCount = 0;
                skippedItems = new List<string>();
                return null;
            }
        }

        /// <summary>
        /// 读取SaveSetting.ini配置文件
        /// </summary>
        /// <summary>
        /// 读取INI或JSON配置文件
        /// </summary>
        private Dictionary<string, string> LoadConfig(string filePath, bool isJson = false)
        {
            try
            {
                if (!File.Exists(filePath)) return null;

                if (isJson)
                {
                    return JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(filePath));
                }

                // INI格式
                var settings = new Dictionary<string, string>();
                foreach (var line in File.ReadAllLines(filePath))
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
                Debug.WriteLine($"读取配置文件失败 {filePath}: {ex.Message}");
                return null;
            }
        }

        private Dictionary<string, string> LoadSaveSettingConfig() => LoadConfig(PathConfig.SaveSettingFile);
        
        private Dictionary<string, string> LoadChooseResult() => LoadConfig(PathConfig.ChooseResultJson, true);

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
        /// <param name="skippedItems">跳过的替换项及原因</param>
        /// <returns>替换的零件数量</returns>
        private int ApplyReplacements(string resultAssemblyPath, string standardAssemblyPath, string outputPath, out List<string> skippedItems)
        {
            SEApp seApp = null;
            AssemblyDocument asmDoc = null;            skippedItems = new List<string>();
            try
            {
                if (!File.Exists(PathConfig.ModifySuggestionsModifyJson))
                {
                    MessageBox.Show($"替换建议文件不存在: {PathConfig.ModifySuggestionsModifyJson}", "警告", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return 0;
                }

                if (!File.Exists(resultAssemblyPath))
                {
                    MessageBox.Show($"装配体文件不存在: {resultAssemblyPath}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    return 0;
                }

                string jsonContent = File.ReadAllText(PathConfig.ModifySuggestionsModifyJson);
                var wrapper = JsonConvert.DeserializeObject<Dictionary<string, Dictionary<string, string>>>(jsonContent);
                Dictionary<string, string> replacements = null;
                if (wrapper != null && wrapper.ContainsKey("替换零件"))
                    replacements = wrapper["替换零件"];

                if (replacements == null || replacements.Count == 0)
                {
                    MessageBox.Show("ModifySuggestions_modify.json 中没有替换建议", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return 0;
                }

                // 更新MTresult.json并保存ASM路径，同时获取来源表映射
                UpdateMTResultJson(replacements, resultAssemblyPath, out var sourceTableMap);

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
                    string newPartName = replacement.Key;   // 用来替换的新零件
                    string oldPartName = replacement.Value; // 被替换的旧零件（在装配中）
                    
                    // 根据来源表名在对应文件夹中递归查找模型文件
                    string sourcePartPath = null;
                    if (sourceTableMap.TryGetValue(newPartName, out string srcTable))
                    {
                        string tableFolderPath = IOPath.Combine(standardAssemblyPath, srcTable);
                        if (Directory.Exists(tableFolderPath))
                        {
                            var found = Directory.GetFiles(tableFolderPath, newPartName, SearchOption.AllDirectories);
                            if (found.Length > 0)
                                sourcePartPath = found[0];
                        }
                    }

                    // 回退：如果来源表文件夹找不到，尝试 Component_Library
                    if (sourcePartPath == null)
                    {
                        string fallbackPath = IOPath.Combine(standardAssemblyPath, "Component_Library");
                        if (Directory.Exists(fallbackPath))
                        {
                            var found = Directory.GetFiles(fallbackPath, newPartName, SearchOption.AllDirectories);
                            if (found.Length > 0)
                                sourcePartPath = found[0];
                        }
                    }

                    if (sourcePartPath == null)
                    {
                        string message = $"未找到模型文件: {newPartName}（来源表: {(sourceTableMap.ContainsKey(newPartName) ? sourceTableMap[newPartName] : "未知")})）";
                        Debug.WriteLine(message);
                        skippedItems.Add(message);
                        continue;
                    }

                    Debug.WriteLine($"找到模型文件: {newPartName} → {sourcePartPath}");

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
                            string ext = IOPath.GetExtension(newPartName).ToLower();
                            if (ext == ".asm")
                            {
                                // ASM 文件需要使用 DesignManager 打包，以复制所有依赖的子零件
                                PackageAssemblyWithDesignManager(sourcePartPath, replaceFolderPath);
                                Debug.WriteLine($"已打包装配体: {newPartName} → replace\\");
                            }
                            else
                            {
                                File.Copy(sourcePartPath, targetPartPath, false); // 不覆盖
                                Debug.WriteLine($"已复制零件: {newPartName} → replace\\");
                            }
                        }
                        catch (Exception copyEx)
                        {
                            string message = $"复制零件失败: {newPartName} ({copyEx.Message})";
                            Debug.WriteLine(message);
                            skippedItems.Add(message);
                            continue;
                        }
                    }

                    // 在整个装配树中查找匹配的Occurrence
                    Occurrence foundOcc = FindOccurrenceByName(asmDoc.Occurrences, oldPartName);
                    
                    if (foundOcc != null)
                    {
                        try
                        {
                            // 替换前：如果是 .asm，记录旧 Occurrence 的变换矩阵，用于替换后自动对位
                            string partExt = IOPath.GetExtension(newPartName).ToLower();
                            double[] oldTransform = null;
                            string oldOccFilePath = null;
                            if (partExt == ".asm")
                            {
                                oldTransform = AutoAssemblyService.CaptureTransform(foundOcc);
                                try { oldOccFilePath = foundOcc.OccurrenceFileName; } catch { }
                                Debug.WriteLine($"[AutoAssembly] 替换前记录变换矩阵: {oldPartName}");
                            }

                            // 替换（ReplaceAll=true表示替换所有相同的实例）
                            foundOcc.Replace(targetPartPath, true, Type.Missing);
                            seApp.DoIdle();
                            replaceCount++;
                            Debug.WriteLine($"成功替换: {oldPartName} → {newPartName}");

                            // 替换后：对 .asm 执行 LIB_TAG_MATE 自动对位
                            if (partExt == ".asm" && oldTransform != null)
                            {
                                // 替换后需要重新查找新的 Occurrence（已替换为 newPartName）
                                Occurrence newOcc = FindOccurrenceByName(asmDoc.Occurrences, newPartName);
                                if (newOcc != null)
                                {
                                    string srcFilePath = oldOccFilePath ?? IOPath.Combine(standardAssemblyPath, oldPartName);
                                    string alignErr = AutoAssemblyService.AlignByTagPipeline(
                                        seApp, newOcc,
                                        oldTransform,
                                        srcFilePath,
                                        targetPartPath);
                                    if (alignErr != null)
                                        skippedItems.Add(alignErr);
                                    else
                                        skippedItems.Add($"[自动对位] ✓ {oldPartName}→{newPartName} 标签流水线对位完成");
                                }
                                else
                                {
                                    string alignWarn = $"[自动对位] 替换后未找到新 Occurrence: {newPartName}，跳过对位";
                                    Debug.WriteLine(alignWarn);
                                    skippedItems.Add(alignWarn);
                                }
                            }
                            else if (partExt == ".asm" && oldTransform == null)
                            {
                                skippedItems.Add($"[自动对位] {oldPartName} 替换前未能记录变换矩阵（CaptureTransform 失败），跳过对位");
                            }
                        }
                        catch (Exception replaceEx)
                        {
                            string message = $"替换操作失败: {oldPartName} → {newPartName} ({replaceEx.Message})";
                            Debug.WriteLine(message);
                            skippedItems.Add(message);
                        }
                    }
                    else
                    {
                        string message = $"装配中未找到零件: {oldPartName}";
                        Debug.WriteLine(message);
                        skippedItems.Add(message);
                    }
                }

                // 保存装配体（先保存，再弹窗，避免弹窗阻塞导致模型不显示）
                if (replaceCount > 0)
                {
                    asmDoc.Save();
                    Debug.WriteLine($"替换成功！共替换了 {replaceCount} 个零件");
                }
                else
                {
                    Debug.WriteLine("未找到需要替换的零件，请检查ModifySuggestions_modify.json文件");
                }

                return replaceCount;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"应用替换建议时发生异常: {ex.Message}\n\n详细信息: {ex.StackTrace}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                return 0;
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

            return 0;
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

        /// <summary>
        /// 更新MTresult.json中的替换零件信息
        /// </summary>
        /// <param name="replacements">替换清单（新零件名:旧零件名）</param>
        /// <param name="asmPath">ASM文件完整路径（可选，用于更新SavePath字段）</param>
        /// <param name="sourceTableMap">输出：新零件名 → 数据库来源表名的映射</param>
        public static void UpdateMTResultJson(Dictionary<string, string> replacements, string asmPath, out Dictionary<string, string> sourceTableMap)
        {
            sourceTableMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (!File.Exists(PathConfig.MTResultJson))
                {
                    Debug.WriteLine($"MTresult.json文件不存在: {PathConfig.MTResultJson}");
                    return;
                }

                // 读取MTresult.json
                string jsonContent = File.ReadAllText(PathConfig.MTResultJson);
                var mtResult = JsonConvert.DeserializeObject<dynamic>(jsonContent);

                if (mtResult?.Parts == null)
                {
                    Debug.WriteLine("MTresult.json格式错误或Parts为空");
                    return;
                }

                // 转换为PartSelectionInfo列表
                var parts = new List<ViewModels.NewProject.PartSelectionInfo>();
                foreach (var part in mtResult.Parts)
                {
                    parts.Add(new ViewModels.NewProject.PartSelectionInfo
                    {
                        Id = part.Id != null ? (int)part.Id : 0,
                        ParentId = part.ParentId != null ? (int?)part.ParentId : null,
                        PartName = part.PartName?.ToString() ?? "",
                        Path = part.Path?.ToString() ?? "",
                        VariablesJson = part.VariablesJson?.ToString() ?? "[]",
                        VariablesJson_modify = part.VariablesJson_modify?.ToString() ?? "[]",
                        ParentName = part.ParentName?.ToString() ?? "",
                        Replace = part.Replace != null ? (bool)part.Replace : false,
                        OldPartName = part.OldPartName?.ToString() ?? "",
                        SourceTable = part.SourceTable?.ToString() ?? ""
                    });
                }

                // ====== 第一阶段：先处理所有 ASM 替换 ======
                bool hasAsmReplacement = false;
                foreach (var replacement in replacements)
                {
                    string newPartFileName = replacement.Key;
                    string oldPartFileName = replacement.Value;
                    string ext = System.IO.Path.GetExtension(newPartFileName).ToLower();
                    
                    if (ext == ".asm")
                    {
                        string asmSourceTable = AutoasmReplaceService.HandleAsmReplacement(newPartFileName, oldPartFileName, asmPath);
                        if (!string.IsNullOrEmpty(asmSourceTable))
                            sourceTableMap[newPartFileName] = asmSourceTable;
                        hasAsmReplacement = true;
                    }
                }

                // 如果有 ASM 替换，重新读取 MTresult.json
                if (hasAsmReplacement)
                {
                    Debug.WriteLine("[UpdateMTResultJson] ASM 替换完成，重新读取 MTresult.json");
                    string refreshedJson = File.ReadAllText(PathConfig.MTResultJson);
                    var refreshedResult = JsonConvert.DeserializeObject<dynamic>(refreshedJson);
                    mtResult = refreshedResult;
                    
                    parts.Clear();
                    foreach (var part in refreshedResult.Parts)
                    {
                        parts.Add(new ViewModels.NewProject.PartSelectionInfo
                        {
                            Id = part.Id != null ? (int)part.Id : 0,
                            ParentId = part.ParentId != null ? (int?)part.ParentId : null,
                            PartName = part.PartName?.ToString() ?? "",
                            Path = part.Path?.ToString() ?? "",
                            VariablesJson = part.VariablesJson?.ToString() ?? "[]",
                            VariablesJson_modify = part.VariablesJson_modify?.ToString() ?? "[]",
                            ParentName = part.ParentName?.ToString() ?? "",
                            Replace = part.Replace != null ? (bool)part.Replace : false,
                            OldPartName = part.OldPartName?.ToString() ?? "",
                            SourceTable = part.SourceTable?.ToString() ?? ""
                        });
                    }
                }

                // 读取当前机床表名（用于 PAR 替换的前缀）
                string currentTable = null;
                try
                {
                    var chooseJson = File.ReadAllText(PathConfig.ChooseResultJson);
                    var choose = JsonConvert.DeserializeObject<Dictionary<string, string>>(chooseJson);
                    if (choose != null && choose.ContainsKey("AssemblyType") && choose.ContainsKey("Specification"))
                        currentTable = $"{choose["AssemblyType"]}_{choose["Specification"]}";
                }
                catch { }

                // ====== 第二阶段：处理所有非 ASM 替换（PAR、PSM 等单零件替换）======
                var parReplacements = new List<(string oldName, string newName, string sourceTable)>();
                
                foreach (var replacement in replacements)
                {
                    string newPartFileName = replacement.Key;
                    string oldPartFileName = replacement.Value;
                    string ext = System.IO.Path.GetExtension(newPartFileName).ToLower();

                    // 跳过 ASM（已在第一阶段处理）
                    if (ext == ".asm") continue;

                    // 从数据库查询新零件信息
                    var newPartInfo = QueryFunctionalComponent(newPartFileName);
                    if (newPartInfo.Name == null)
                    {
                        Debug.WriteLine($"数据库中未找到新零件: {newPartFileName}");
                        continue;
                    }

                    // 记录来源表
                    if (!string.IsNullOrEmpty(newPartInfo.SourceTable))
                        sourceTableMap[newPartFileName] = newPartInfo.SourceTable;

                    Debug.WriteLine($"[PAR替换] 查询到新零件: {newPartInfo.Name}, 来源表: {newPartInfo.SourceTable}");

                    // 在MTresult中查找旧零件（通过PartName匹配）
                    var oldPart = parts.FirstOrDefault(p => p.PartName.Equals(oldPartFileName, StringComparison.OrdinalIgnoreCase));
                    if (oldPart == null)
                    {
                        Debug.WriteLine($"MTresult.json中未找到旧零件: {oldPartFileName}");
                        continue;
                    }

                    // 保存旧零件名
                    oldPart.OldPartName = oldPart.PartName;
                    
                    // 记录 PAR 替换信息（用于更新 RemovedParts 和 AddedParts）
                    parReplacements.Add((oldPartFileName, newPartInfo.Name, newPartInfo.SourceTable));
                    
                    // 更新零件信息
                    oldPart.PartName = newPartInfo.Name;
                    oldPart.VariablesJson = newPartInfo.VariablesJson;
                    
                    // 更新Path：保留父目录，替换文件名
                    if (!string.IsNullOrEmpty(oldPart.Path))
                    {
                        int lastSeparator = Math.Max(oldPart.Path.LastIndexOf('\\'), oldPart.Path.LastIndexOf('/'));
                        if (lastSeparator >= 0)
                        {
                            string parentPath = oldPart.Path.Substring(0, lastSeparator + 1);
                            oldPart.Path = parentPath + newPartInfo.Name;
                        }
                        else
                        {
                            oldPart.Path = newPartInfo.Name;
                        }
                    }
                    else
                    {
                        oldPart.Path = newPartInfo.Name;
                    }
                    
                    oldPart.Replace = true;
                    oldPart.SourceTable = newPartInfo.SourceTable;
                    
                    // 只更新被替换零件的 VariablesJson_modify
                    oldPart.VariablesJson_modify = oldPart.VariablesJson;

                    Debug.WriteLine($"已更新MTresult.json: {oldPartFileName} → {newPartInfo.Name}, Path: {oldPart.Path}");
                }

                // 合并 RemovedParts 和 AddedParts（ASM + PAR 替换信息）
                var removedParts = new List<string>();
                var addedParts = new List<string>();
                
                // 保留 ASM 替换的信息
                if (mtResult?.RemovedParts != null)
                {
                    foreach (var item in mtResult.RemovedParts)
                        removedParts.Add(item.ToString());
                }
                if (mtResult?.AddedParts != null)
                {
                    foreach (var item in mtResult.AddedParts)
                        addedParts.Add(item.ToString());
                }
                
                // 添加 PAR 替换的信息
                foreach (var (oldName, newName, sourceTable) in parReplacements)
                {
                    // 旧 PAR 来源 = 当前机床表
                    removedParts.Add(string.IsNullOrEmpty(currentTable) ? oldName : $"{currentTable}:{oldName}");
                    // 新 PAR 来源 = 数据库查到的表
                    addedParts.Add(string.IsNullOrEmpty(sourceTable) ? newName : $"{sourceTable}:{newName}");
                }

                // 保存更新后的MTresult.json
                var updatedData = new
                {
                    MachineToolName = mtResult.MachineToolName?.ToString() ?? "",
                    Parameter2Info = mtResult.Parameter2Info?.ToString() ?? "",
                    SavePath = asmPath ?? (mtResult.SavePath?.ToString() ?? ""),
                    Parts = parts,
                    RemovedParts = removedParts,
                    AddedParts = addedParts,
                    SaveTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                };

                string updatedJson = JsonConvert.SerializeObject(updatedData, Formatting.Indented);
                File.WriteAllText(PathConfig.MTResultJson, updatedJson);

                Debug.WriteLine("MTresult.json更新成功");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"更新MTresult.json失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 从数据库遍历所有机床表查询零件信息（排除 StandardAssembliesTable）
        /// </summary>
        private static (string Name, string VariablesJson, string SourceTable) QueryFunctionalComponent(string partFileName)
        {
            try
            {
                using (var conn = new MySqlConnection(SqlHelper.Services.DbConfig.ConnectionString))
                {
                    conn.Open();

                    // 1. 获取所有表名
                    var tableNames = new List<string>();
                    using (var cmd = new MySqlCommand("SHOW TABLES", conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read()) tableNames.Add(reader.GetString(0));
                    }

                    // 2. 遍历所有表查找零件
                    foreach (var tableName in tableNames)
                    {
                        // 排除 StandardAssembliesTable
                        if (tableName.Equals("StandardAssembliesTable", StringComparison.OrdinalIgnoreCase)) continue;

                        string sql = $"SELECT name, variables FROM `{tableName}` WHERE name = @partName LIMIT 1";
                        using (var cmd = new MySqlCommand(sql, conn))
                        {
                            cmd.Parameters.AddWithValue("@partName", partFileName);
                            using (var reader = cmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    string name = reader["name"]?.ToString() ?? "";
                                    string variables = reader["variables"]?.ToString() ?? "[]";
                                    Debug.WriteLine($"[QueryFunctionalComponent] 在表 {tableName} 中找到零件: {name}");
                                    return (name, variables, tableName);
                                }
                            }
                        }
                    }
                }

                Debug.WriteLine($"数据库中未找到零件: {partFileName}");
                return (null, null, null);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"查询零件失败: {ex.Message}");
                return (null, null, null);
            }
        }

        /// <summary>
        /// 使用 DesignManager 打包装配体（ASM）及其所有依赖文件到目标目录
        /// </summary>
        /// <param name="sourceAssemblyPath">源装配体路径</param>
        /// <param name="targetDirectory">目标目录</param>
        private void PackageAssemblyWithDesignManager(string sourceAssemblyPath, string targetDirectory)
        {
            DesignManager.Application dmApp = null;
            try
            {
                dmApp = new DesignManager.Application
                {
                    DisplayAlerts = 0,
                    Visible = 0
                };

                dmApp.OpenFileInDesignManager(sourceAssemblyPath);
                dmApp.SetActionForAllFiles(DesignManagerAction.SaveAsAllAction, targetDirectory);

                if (dmApp.PerformAction() != 0)
                    throw new Exception("Design Manager 打包装配体失败");
            }
            finally
            {
                if (dmApp != null)
                {
                    try { dmApp.Quit(); }
                    catch { }
                }
            }
        }

        // ========== 第二次替换（Simple模式）流程 ==========

        /// <summary>
        /// 派生 Simple 配置（在内存中）
        /// SavePath + \Simple，StandardAssemblyPath: models → Simple
        /// </summary>
        private Dictionary<string, string> DeriveSimpleConfig(Dictionary<string, string> standardConfig)
        {
            var simpleConfig = new Dictionary<string, string>(standardConfig);
            
            try
            {
                // SavePath 添加 \Simple 后缀
                if (simpleConfig.ContainsKey("SavePath"))
                {
                    simpleConfig["SavePath"] = IOPath.Combine(standardConfig["SavePath"], "Simple");
                }
                
                // StandardAssemblyPath 中的 models → Simple
                if (simpleConfig.ContainsKey("StandardAssemblyPath"))
                {
                    string path = standardConfig["StandardAssemblyPath"];
                    // 将 models 目录替换为 Simple
                    path = Regex.Replace(path, @"\\models\\?", @"\Simple\", RegexOptions.IgnoreCase);
                    simpleConfig["StandardAssemblyPath"] = path;
                }
                
                Debug.WriteLine($"Simple配置派生成功: SavePath={simpleConfig["SavePath"]}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Simple配置派生失败: {ex.Message}");
            }
            
            return simpleConfig;
        }

        /// <summary>
        /// 第二轮替换（Simple模式）- 仅替换+装配，不更新JSON文件
        /// </summary>
        /// <param name="resultAssemblyPath">导出的装配体路径</param>
        /// <param name="standardAssemblyPath">标准装配路径</param>
        /// <param name="outputPath">输出文件夹路径</param>
        /// <param name="skippedItems">跳过的替换项</param>
        /// <returns>替换的零件数量</returns>
        private int ApplyReplacements_SimpleMode(string resultAssemblyPath, string standardAssemblyPath, string outputPath, string originStandardAssemblyPath, out List<string> skippedItems)
        {
            SEApp seApp = null;
            AssemblyDocument asmDoc = null;
            skippedItems = new List<string>();
            
            try
            {
                if (!File.Exists(PathConfig.ModifySuggestionsModifyJson))
                {
                    Debug.WriteLine($"替换建议文件不存在: {PathConfig.ModifySuggestionsModifyJson}");
                    return 0;
                }

                if (!File.Exists(resultAssemblyPath))
                {
                    Debug.WriteLine($"装配体文件不存在: {resultAssemblyPath}");
                    return 0;
                }

                string jsonContent = File.ReadAllText(PathConfig.ModifySuggestionsModifyJson);
                var wrapper = JsonConvert.DeserializeObject<Dictionary<string, Dictionary<string, string>>>(jsonContent);
                Dictionary<string, string> replacements = null;
                if (wrapper != null && wrapper.ContainsKey("替换零件"))
                    replacements = wrapper["替换零件"];

                if (replacements == null || replacements.Count == 0)
                {
                    Debug.WriteLine("No replacements found in ModifySuggestions_modify.json");
                    return 0;
                }

                // 创建 replace 文件夹
                string replaceFolderPath = IOPath.Combine(outputPath, "replace");
                if (!Directory.Exists(replaceFolderPath))
                {
                    Directory.CreateDirectory(replaceFolderPath);
                }

                // 创建 Solid Edge 应用
                Type seType = Type.GetTypeFromProgID("SolidEdge.Application");
                seApp = (SEApp)Activator.CreateInstance(seType);
                seApp.DisplayAlerts = false;
                seApp.Visible = false;

                // 打开装配体
                asmDoc = (AssemblyDocument)seApp.Documents.Open(resultAssemblyPath);
                seApp.DoIdle();

                int replaceCount = 0;

                // 遍历替换清单
                foreach (var replacement in replacements)
                {
                    string newPartName = replacement.Key;
                    string oldPartName = replacement.Value;

                    // 查找新零件文件 - 递归搜索整个标准库路径（不依赖表名猜测）
                    string sourcePartPath = null;
                    
                    // 方案1：先尝试按 Split('_')[0] 的表文件夹查找（快速路径）
                    string tableFolderPath = IOPath.Combine(standardAssemblyPath, newPartName.Split('_')[0]);
                    if (Directory.Exists(tableFolderPath))
                    {
                        var found = Directory.GetFiles(tableFolderPath, newPartName, SearchOption.AllDirectories);
                        if (found.Length > 0)
                            sourcePartPath = found[0];
                    }

                    // 方案2：如果仍未找到，递归搜索整个标准库路径
                    if (sourcePartPath == null)
                    {
                        try
                        {
                            var allMatches = Directory.GetFiles(standardAssemblyPath, newPartName, SearchOption.AllDirectories);
                            if (allMatches.Length > 0)
                            {
                                sourcePartPath = allMatches[0];
                                Debug.WriteLine($"[SimpleMode] 递归搜索找到: {newPartName} → {sourcePartPath}");
                            }
                        }
                        catch (Exception searchEx)
                        {
                            Debug.WriteLine($"[SimpleMode] 递归搜索异常: {searchEx.Message}");
                        }
                    }

                    if (sourcePartPath == null)
                    {
                        Debug.WriteLine($"[SimpleMode] ❌ 未找到模型文件: {newPartName}");
                        skippedItems.Add($"未找到模型文件: {newPartName}");
                        continue;
                    }

                    Debug.WriteLine($"[SimpleMode] ✓ 找到模型文件: {newPartName} → {sourcePartPath}");

                    // 目标零件路径
                    string targetPartPath = IOPath.Combine(replaceFolderPath, newPartName);
                    
                    // 复制零件到 replace 文件夹（如果不存在）
                    if (!File.Exists(targetPartPath))
                    {
                        try
                        {
                            string ext = IOPath.GetExtension(newPartName).ToLower();
                            if (ext == ".asm")
                            {
                                PackageAssemblyWithDesignManager(sourcePartPath, replaceFolderPath);
                            }
                            else
                            {
                                File.Copy(sourcePartPath, targetPartPath, false);
                            }
                        }
                        catch (Exception copyEx)
                        {
                            Debug.WriteLine($"[SimpleMode] ❌ 复制零件失败: {newPartName} ({copyEx.Message})");
                            skippedItems.Add($"复制零件失败: {newPartName}");
                            continue;
                        }
                    }

                    // 查找并替换
                    Occurrence foundOcc = FindOccurrenceByName(asmDoc.Occurrences, oldPartName);
                    
                    if (foundOcc != null)
                    {
                        try
                        {
                            string partExt = IOPath.GetExtension(newPartName).ToLower();
                            double[] oldTransform = null;
                            string oldOccFilePath = null;
                            
                            if (partExt == ".asm")
                            {
                                oldTransform = AutoAssemblyService.CaptureTransform(foundOcc);
                                try { oldOccFilePath = foundOcc.OccurrenceFileName; } catch { }
                                if (oldTransform == null)
                                {
                                    Debug.WriteLine($"[SimpleMode] ⚠️ CaptureTransform 失败: {oldPartName}，将跳过自动对位");
                                }
                                else
                                {
                                    Debug.WriteLine($"[SimpleMode] ✓ 记录变换矩阵: {oldPartName}");
                                }
                            }

                            // 执行替换
                            foundOcc.Replace(targetPartPath, true, Type.Missing);
                            seApp.DoIdle();
                            replaceCount++;
                            Debug.WriteLine($"[SimpleMode] 替换成功: {oldPartName} → {newPartName}");

                            // 替换后等待一下，让 Solid Edge 刷新内部状态
                            System.Threading.Thread.Sleep(500);

                            // 自动对位（仅 ASM）
                            if (partExt == ".asm" && oldTransform != null)
                            {
                                Occurrence newOcc = FindOccurrenceByName(asmDoc.Occurrences, newPartName);
                                if (newOcc != null)
                                {
                                    // 与第一轮保持一致：优先使用 Occurrence 自带文件路径，避免手工拼接路径偏差
                                    string oldAsmPath = oldOccFilePath;
                                    if (string.IsNullOrWhiteSpace(oldAsmPath))
                                    {
                                        oldAsmPath = IOPath.Combine(
                                            string.IsNullOrEmpty(originStandardAssemblyPath) ? standardAssemblyPath : originStandardAssemblyPath,
                                            oldPartName);
                                    }
                                    string alignErr = AutoAssemblyService.AlignByTagPipeline(seApp, newOcc, oldTransform, 
                                        oldAsmPath, targetPartPath);
                                    if (alignErr != null)
                                    {
                                        Debug.WriteLine($"[SimpleMode] 自动对位异常: {alignErr}");
                                        skippedItems.Add($"[自动对位] {oldPartName}→{newPartName} 失败: {alignErr}");
                                    }
                                    else
                                    {
                                        Debug.WriteLine($"[SimpleMode] 自动对位成功: {oldPartName} → {newPartName}");
                                        skippedItems.Add($"[自动对位] ✓ {oldPartName}→{newPartName} 对位完成");
                                    }
                                }
                                else
                                {
                                    string alignWarn = $"[SimpleMode] 替换后未找到新 Occurrence: {newPartName}，跳过对位";
                                    Debug.WriteLine(alignWarn);
                                    skippedItems.Add(alignWarn);
                                }
                            }
                        }
                        catch (Exception replaceEx)
                        {
                            Debug.WriteLine($"[SimpleMode] 替换失败: {oldPartName} → {newPartName} ({replaceEx.Message})");
                            skippedItems.Add($"替换失败: {oldPartName}");
                        }
                    }
                    else
                    {
                        Debug.WriteLine($"[SimpleMode] 装配中未找到零件: {oldPartName}");
                        skippedItems.Add($"装配中未找到零件: {oldPartName}");
                    }
                }

                // 保存装配体
                if (replaceCount > 0)
                {
                    asmDoc.Save();
                    Debug.WriteLine($"[SimpleMode] 替换完成，共 {replaceCount} 个零件");
                }

                return replaceCount;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SimpleMode] 异常: {ex.Message}");
                return 0;
            }
            finally
            {
                if (asmDoc != null)
                {
                    try { asmDoc.Close(false); Marshal.ReleaseComObject(asmDoc); }
                    catch { }
                }

                if (seApp != null)
                {
                    try { seApp.Quit(); Marshal.ReleaseComObject(seApp); }
                    catch { }
                }

                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
            }
        }

        /// <summary>
        /// 执行双轮替换：第一轮标准模式 + 第二轮 Simple 模式
        /// 第一轮更新 JSON 文件，第二轮仅替换+装配，不更新 JSON
        /// UI 将获得第一轮的结果，第二轮在后台执行
        /// </summary>
        /// <param name="errorMessage">错误信息</param>
        /// <param name="replaceCount">第一轮替换数量</param>
        /// <param name="skippedItems">第一轮跳过的项</param>
        /// <param name="asmFilePath">第一轮输出的ASM文件路径</param>
        /// <returns>第一轮输出路径；失败返回null</returns>
        public string ExecuteDualRound(out string errorMessage, out int replaceCount, out List<string> skippedItems, out string asmFilePath)
        {
            errorMessage = null;
            replaceCount = 0;
            skippedItems = new List<string>();
            asmFilePath = null;

            try
            {
                // ===== 第一轮：标准模式 =====
                Debug.WriteLine("[ExecuteDualRound] 开始第一轮替换（标准模式）");
                string round1Output = Execute(out errorMessage, out replaceCount, out skippedItems, out asmFilePath);
                
                if (string.IsNullOrEmpty(round1Output))
                {
                    Debug.WriteLine($"[ExecuteDualRound] 第一轮失败: {errorMessage}");
                    return null;
                }

                Debug.WriteLine($"[ExecuteDualRound] 第一轮完成: 替换 {replaceCount} 个零件，输出: {round1Output}");

                // ===== 第二轮：Simple 模式（异步在后台执行）=====
                ShowRound2ProgressPopup();

                // Solid Edge 是 COM 自动化对象，需在 STA 线程中调用；
                // 使用 Task.Run 会落在线程池 MTA 线程，可能导致第二轮与第一轮行为不一致。
                _round2Thread = new System.Threading.Thread(() => ExecuteDualRoundRound2());
                _round2Thread.IsBackground = true;
                if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                {
                    _round2Thread.SetApartmentState(System.Threading.ApartmentState.STA);
                }
                _round2Thread.Start();

                return round1Output;
            }
            catch (Exception ex)
            {
                errorMessage = $"双轮替换异常: {ex.Message}";
                Debug.WriteLine($"[ExecuteDualRound] 异常: {ex.StackTrace}");
                return null;
            }
        }

        /// <summary>
        /// 等待第二轮替换完成（仅用于需要严格串行流程的调用方）。
        /// </summary>
        public void WaitForRound2Completion()
        {
            try
            {
                var thread = _round2Thread;
                if (thread != null && thread.IsAlive)
                {
                    thread.Join();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ExecuteDualRound] 等待第二轮完成异常: {ex.Message}");
            }
        }

        /// <summary>
        /// 执行双轮替换的第二轮（Simple 模式）- 在后台异步执行
        /// </summary>
        private void ExecuteDualRoundRound2()
        {
            try
            {
                Debug.WriteLine("[ExecuteDualRound Round2] 开始第二轮替换（Simple 模式）");

                var settings = LoadSaveSettingConfig();
                if (settings == null)
                {
                    Debug.WriteLine("[ExecuteDualRound Round2] 无法加载 SaveSetting.ini");
                    return;
                }

                // 派生 Simple 配置
                var simpleConfig = DeriveSimpleConfig(settings);
                string simpleSavePath = simpleConfig["SavePath"];
                string simpleStandardPath = simpleConfig["StandardAssemblyPath"];

                // 检查 Simple 标准路径是否存在
                if (!Directory.Exists(simpleStandardPath))
                {
                    Debug.WriteLine($"[ExecuteDualRound Round2] ⚠️ 未找到简化模型库: {simpleStandardPath}");
                    return;
                }

                // 检查 Simple 模型是否存在
                var chooseResult = LoadChooseResult();
                if (chooseResult == null)
                {
                    Debug.WriteLine("[ExecuteDualRound Round2] 无法加载 chooseresult.json");
                    return;
                }

                string assemblyType = chooseResult.ContainsKey("AssemblyType") ? chooseResult["AssemblyType"] : "";
                string specification = chooseResult.ContainsKey("Specification") ? chooseResult["Specification"] : "";
                
                if (string.IsNullOrEmpty(assemblyType) || string.IsNullOrEmpty(specification))
                {
                    Debug.WriteLine("[ExecuteDualRound Round2] AssemblyType 或 Specification 为空");
                    return;
                }

                string folderName = $"{assemblyType}_{specification}";

                // 第二轮先尝试复用 MTresultSend_Simple.json 中已保存的 ASM 路径（与第一轮逻辑一致）
                string simpleResultAsm = null;
                bool useExistingSimpleSave = false;
                string simpleSendJsonPath = IOPath.Combine(IOPath.GetDirectoryName(PathConfig.MTResultJson), "MTresultSend_Simple.json");
                if (File.Exists(simpleSendJsonPath))
                {
                    try
                    {
                        string simpleSendJsonContent = File.ReadAllText(simpleSendJsonPath);
                        var simpleSendData = JsonConvert.DeserializeObject<dynamic>(simpleSendJsonContent);
                        string savedSimpleAsmPath = simpleSendData?.StandardAssemblyPath?.ToString();

                        if (!string.IsNullOrEmpty(savedSimpleAsmPath) && File.Exists(savedSimpleAsmPath))
                        {
                            simpleResultAsm = savedSimpleAsmPath;
                            simpleSavePath = IOPath.GetDirectoryName(savedSimpleAsmPath);
                            useExistingSimpleSave = true;
                            Debug.WriteLine($"[ExecuteDualRound Round2] 检测到已保存的简化 ASM，直接使用: {savedSimpleAsmPath}");
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"[ExecuteDualRound Round2] 读取 MTresultSend_Simple.json 失败: {ex.Message}");
                    }
                }

                // 第二轮保存路径追加 AssemblyType_Specification
                if (!simpleSavePath.EndsWith(folderName, StringComparison.OrdinalIgnoreCase))
                {
                    simpleSavePath = IOPath.Combine(simpleSavePath, folderName);
                }

                // 仅当没有可复用的已保存简化 ASM 时，才执行打包导出流程
                if (!useExistingSimpleSave)
                {
                    string simpleModelPath = IOPath.Combine(simpleStandardPath, folderName);

                    if (!Directory.Exists(simpleModelPath))
                    {
                        Debug.WriteLine($"[ExecuteDualRound Round2] ⚠️ 未找到简化模型: {simpleModelPath}");
                        Debug.WriteLine($"[ExecuteDualRound Round2] 请确保在 {simpleStandardPath} 中包含 {folderName} 文件夹及相应的模型数据");
                        return;
                    }

                    // 查找 Simple 模型的 ASM 文件
                    var simpleAsmFiles = Directory.GetFiles(simpleModelPath, "*.asm")
                        .Where(f => !IOPath.GetFileName(f).Contains("new_asm"))
                        .ToList();

                    if (simpleAsmFiles.Count == 0)
                    {
                        Debug.WriteLine($"[ExecuteDualRound Round2] ⚠️ 简化模型为空（无 ASM 文件）: {simpleModelPath}");
                        return;
                    }

                    string simpleSourceAsm = simpleAsmFiles[0];

                    // 清理输出目录
                    if (Directory.Exists(simpleSavePath))
                    {
                        KillSolidEdgeProcesses();
                        try { Directory.Delete(simpleSavePath, true); }
                        catch (Exception delEx) { Debug.WriteLine($"删除目录失败: {delEx.Message}"); }
                    }

                    Directory.CreateDirectory(simpleSavePath);

                    // 导出 Simple 模型
                    simpleResultAsm = ExportStandardAssemblyModel(simpleSourceAsm, simpleSavePath, out string round2ExportError);

                    if (string.IsNullOrEmpty(simpleResultAsm))
                    {
                        Debug.WriteLine($"[ExecuteDualRound Round2] ⚠️ 简化模型导出失败: {round2ExportError}");
                        return;
                    }

                    System.Threading.Thread.Sleep(2000);

                    // 等待文件可访问
                    int retryCount = 0;
                    while (retryCount < 10)
                    {
                        try
                        {
                            using (var fs = new FileStream(simpleResultAsm, FileMode.Open, FileAccess.Read, FileShare.None)) { }
                            break;
                        }
                        catch (IOException)
                        {
                            System.Threading.Thread.Sleep(500);
                            retryCount++;
                        }
                    }

                    if (retryCount >= 10)
                    {
                        Debug.WriteLine("[ExecuteDualRound Round2] ⚠️ 简化模型文件被占用");
                        return;
                    }
                }

                // 获取第一轮的原始标准库路径（用于自动对位中查找旧零件）
                string originStandardAssemblyPath = settings.ContainsKey("StandardAssemblyPath") 
                    ? settings["StandardAssemblyPath"] 
                    : "";

                // 执行 Simple 模式替换（不更新 JSON）
                int round2Count = ApplyReplacements_SimpleMode(simpleResultAsm, simpleStandardPath, simpleSavePath, originStandardAssemblyPath, out List<string> round2Skipped);

                Debug.WriteLine($"[ExecuteDualRound Round2] ✓ 第二轮完成: 替换 {round2Count} 个零件，输出: {simpleSavePath}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ExecuteDualRound Round2] 异常: {ex.Message}\n{ex.StackTrace}");
            }
            finally
            {
                CloseRound2ProgressPopup();
            }
        }
    }
}
