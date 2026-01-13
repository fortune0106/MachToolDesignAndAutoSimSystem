using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using MainPage.Models;

namespace MainPage.Services
{
    /// <summary>
    /// MTresult.json 转换服务：生成 MTresultSend.json
    /// </summary>
    public class MTresultConversionService
    {
        /// <summary>
        /// 将 MTresult.json 转换为 MTresultSend.json
        /// </summary>
        public static void ConvertToSendFormat()
        {
            try
            {
                if (!File.Exists(PathConfig.MTResultJson)) return;

                var mtResult = JsonConvert.DeserializeObject<dynamic>(File.ReadAllText(PathConfig.MTResultJson));
                var chooseResult = File.Exists(PathConfig.ChooseResultJson) 
                    ? JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(PathConfig.ChooseResultJson))
                    : new Dictionary<string, string>();

                string savePath = mtResult?.SavePath?.ToString() ?? "";
                string sendJsonPath = Path.Combine(Path.GetDirectoryName(PathConfig.MTResultJson), "MTresultSend.json");
                
                // 仅当 SavePath 为空且现有 StandardAssemblyPath 有值时保留，否则覆盖
                if (string.IsNullOrEmpty(savePath) && File.Exists(sendJsonPath))
                {
                    var existingSend = JsonConvert.DeserializeObject<dynamic>(File.ReadAllText(sendJsonPath));
                    string existingPath = existingSend?.StandardAssemblyPath?.ToString() ?? "";
                    if (!string.IsNullOrEmpty(existingPath)) savePath = existingPath;
                }

                var json = BuildJson(
                    savePath,
                    chooseResult.ContainsKey("AssemblyType") ? chooseResult["AssemblyType"] : "",
                    chooseResult.ContainsKey("Specification") ? chooseResult["Specification"] : "",
                    mtResult?.Parts
                );

                File.WriteAllText(sendJsonPath, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"转换失败: {ex.Message}");
            }
        }

        private static string BuildJson(string savePath, string type, string spec, dynamic parts)
        {
            var sb = new StringBuilder();
            sb.Append("{\n");
            sb.Append($"  \"StandardAssemblyPath\": \"{JsonEscape(savePath)}\",\n");
            sb.Append($"  \"Type\": \"{JsonEscape(type)}\",\n");
            sb.Append($"  \"Spec\": \"{JsonEscape(spec)}\",\n");
            
            var occurrences = new List<string>();
            
            if (parts != null)
            {
                foreach (var part in parts)
                {
                    // 只使用 VariablesJson_modify
                    var vars = ParseVariables(part.VariablesJson_modify?.ToString() ?? "[]");
                    if (vars.Count > 0)
                    {
                        string path = part.Path?.ToString() ?? "";
                        bool replace = part.Replace != null && (bool)part.Replace;
                        if (replace && path.Contains("\\"))
                        {
                            int idx = path.IndexOf('\\');
                            path = path.Insert(idx + 1, "replace\\");
                        }
                        occurrences.Add(BuildOccurrence(path, vars));
                    }
                }
            }

            sb.Append("  \"Occurrences\": [\n");
            sb.Append(string.Join(",\n", occurrences) + "\n");
            sb.Append("  ],\n");
            
            // 构建 sizechangeparts：只要是替换（Replace=true）就添加，格式为 "旧零件名(remove) 新零件名(replace)"
            List<string> changedParts = BuildSizeChangeParts(parts);
            sb.Append("  \"sizechangeparts\": [\n");
            sb.Append(string.Join(",\n", changedParts.Select(p => $"    \"{JsonEscape(p)}\"")) + "\n");
            sb.Append("  ]\n");
            sb.Append("}");
            return sb.ToString();
        }

        /// <summary>
        /// 构建 sizechangeparts 数组：
        /// 1. 替换（Replace=true）：添加 "旧零件名(remove)", "新零件名(replace)"
        /// 2. 尺寸修改（VariablesJson != VariablesJson_modify）：添加零件名
        /// 3. 自动添加变更零件的上级装配（排除顶层总装）
        /// </summary>
        private static List<string> BuildSizeChangeParts(dynamic parts)
        {
            var result = new List<string>();
            if (parts == null) return result;

            foreach (var part in parts)
            {
                bool replace = part.Replace != null && (bool)part.Replace;
                string parentName = part.ParentName?.ToString() ?? "";
                
                // 处理替换件
                if (replace)
                {
                    string oldPartName = part.OldPartName?.ToString() ?? "";
                    string newPartName = part.PartName?.ToString() ?? "";
                    
                    if (!string.IsNullOrEmpty(oldPartName) && !string.IsNullOrEmpty(newPartName))
                    {
                        result.Add($"{oldPartName}(remove)");
                        result.Add($"{newPartName}(replace)");
                        // 添加上级装配
                        AddParentAssemblies(result, parentName);
                    }
                }
                // 处理尺寸修改件（非替换但尺寸被修改）
                else if (IsPartModified(part))
                {
                    string partName = part.PartName?.ToString() ?? "";
                    if (!string.IsNullOrEmpty(partName))
                    {
                        result.Add(partName);
                        // 添加上级装配
                        AddParentAssemblies(result, parentName);
                    }
                }
            }
            
            return result;
        }

        /// <summary>
        /// 添加上级装配到 sizechangeparts（排除顶层总装，避免重复）
        /// </summary>
        /// <param name="result">结果列表</param>
        /// <param name="parentName">父级路径，格式：ass11.asm\\ass-gongzuotai.asm</param>
        private static void AddParentAssemblies(List<string> result, string parentName)
        {
            if (string.IsNullOrEmpty(parentName)) return;
            
            // 按 \ 分割父级路径（ParentName中是单个反斜杠）
            var levels = parentName.Split(new[] { '\\' }, StringSplitOptions.RemoveEmptyEntries);
            
            // 跳过第一级（顶层总装），从第二级开始添加
            for (int i = 1; i < levels.Length; i++)
            {
                string asm = levels[i].Trim();
                // 只添加 .asm 文件且避免重复
                if (asm.EndsWith(".asm", StringComparison.OrdinalIgnoreCase) && !result.Contains(asm))
                {
                    result.Add(asm);
                }
            }
        }

        private static string BuildOccurrence(string path, List<dynamic> vars)
        {
            var sb = new StringBuilder();
            sb.Append("    {\n");
            sb.Append($"      \"Path\": \"{JsonEscape(path)}\",\n");
            sb.Append("      \"Variables\": [\n");
            
            var varLines = vars.Select(v => 
                $"        {{ \"VariableName\": \"{JsonEscape(v.DisplayName?.ToString() ?? "")}\", \"VariableValue\": \"{JsonEscape(v.Value?.ToString() ?? "")}\", \"EditResult\": null }}"
            );
            
            sb.Append(string.Join(",\n", varLines) + "\n");
            sb.Append("      ]\n");
            sb.Append("    }");
            return sb.ToString();
        }

        private static string JsonEscape(string str) => str.Replace("\\", "\\\\").Replace("\"", "\\\"");

        private static List<dynamic> ParseVariables(string variablesJson)
        {
            try
            {
                return JsonConvert.DeserializeObject<List<dynamic>>(variablesJson) ?? new List<dynamic>();
            }
            catch
            {
                return new List<dynamic>();
            }
        }

        /// <summary>
        /// 检测零件是否被修改（VariablesJson != VariablesJson_modify）
        /// </summary>
        private static bool IsPartModified(dynamic part)
        {
            string original = part.VariablesJson?.ToString();
            string modified = part.VariablesJson_modify?.ToString();
            
            // 如果任一为空，比较是否相等
            if (string.IsNullOrEmpty(original) && string.IsNullOrEmpty(modified)) return false;
            if (string.IsNullOrEmpty(original) || string.IsNullOrEmpty(modified)) return true;
            
            try
            {
                var originalVars = JsonConvert.DeserializeObject<List<Dictionary<string, object>>>(original);
                var modifiedVars = JsonConvert.DeserializeObject<List<Dictionary<string, object>>>(modified);
                
                if (originalVars == null || modifiedVars == null) return true;
                if (originalVars.Count != modifiedVars.Count) return true;
                
                // 逐个比较变量，对数值进行数值比较
                for (int i = 0; i < originalVars.Count; i++)
                {
                    var origVar = originalVars[i];
                    var modVar = modifiedVars[i];
                    
                    // 比较 DisplayName
                    string origName = origVar.ContainsKey("DisplayName") ? origVar["DisplayName"]?.ToString() : "";
                    string modName = modVar.ContainsKey("DisplayName") ? modVar["DisplayName"]?.ToString() : "";
                    if (origName != modName) return true;
                    
                    // 比较 Value（数值比较）
                    string origValue = origVar.ContainsKey("Value") ? origVar["Value"]?.ToString() : "";
                    string modValue = modVar.ContainsKey("Value") ? modVar["Value"]?.ToString() : "";
                    
                    // 尝试转换为数值比较
                    if (decimal.TryParse(origValue, out decimal origNum) && decimal.TryParse(modValue, out decimal modNum))
                    {
                        if (origNum != modNum) return true;
                    }
                    else
                    {
                        // 非数值则字符串比较
                        if (origValue != modValue) return true;
                    }
                }
                
                return false;
            }
            catch
            {
                // 解析失败，回退到字符串比较
                return JsonConvert.SerializeObject(JsonConvert.DeserializeObject(original)) 
                    != JsonConvert.SerializeObject(JsonConvert.DeserializeObject(modified));
            }
        }

         /// <summary>
        /// 发送 MTresultSend.json 到服务器
        /// </summary>
        public static async System.Threading.Tasks.Task SendToServerAsync()
        {
            try
            {
                string jsonFilePath = Path.Combine(Path.GetDirectoryName(PathConfig.MTResultJson), "MTresultSend.json");
                if (!File.Exists(jsonFilePath))
                {
                    System.Windows.MessageBox.Show("MTresultSend.json 文件不存在，请先保存尺寸修改", "错误", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                    return;
                }

                // 读取服务器地址
                string serverUrl = LoadServerUrl();
                if (string.IsNullOrEmpty(serverUrl))
                {
                    System.Windows.MessageBox.Show("服务器地址未配置，请在 ServerSetting.ini 中配置", "错误", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                    return;
                }

                // 读取 JSON 内容
                string jsonString = File.ReadAllText(jsonFilePath);
                var sendData = JsonConvert.DeserializeObject<dynamic>(jsonString);
                bool needUpdatePath = string.IsNullOrEmpty(sendData?.StandardAssemblyPath?.ToString());

                using (var client = new System.Net.Http.HttpClient())
                {
                    client.Timeout = TimeSpan.FromMinutes(5);
                    var content = new System.Net.Http.StringContent(jsonString, System.Text.Encoding.UTF8, "application/json");
                    var response = await client.PostAsync(serverUrl, content);
                    response.EnsureSuccessStatusCode();
                    string result = await response.Content.ReadAsStringAsync();

                    // 调试：显示服务器返回的原始内容
                    System.Diagnostics.Debug.WriteLine($"服务器返回: {result}");

                    var responseModel = JsonConvert.DeserializeObject<dynamic>(result);
                    string status = responseModel?.status?.ToString() ?? responseModel?.Status?.ToString() ?? "";
                    
                    if (status.ToLower() == "success")
                    {
                        string generatedPath = responseModel?.TopAssemblyPath?.ToString() ?? responseModel?.topAssemblyPath?.ToString() ?? "";
                        
                        // 如果 StandardAssemblyPath 为空且服务器返回了路径，更新文件
                        if (needUpdatePath && !string.IsNullOrEmpty(generatedPath))
                        {
                            sendData.StandardAssemblyPath = generatedPath;
                            File.WriteAllText(jsonFilePath, JsonConvert.SerializeObject(sendData, Formatting.Indented));
                        }
                        
                        string message = string.IsNullOrEmpty(generatedPath) 
                            ? "发送成功！服务器已处理参数修改。" 
                            : $"发送成功！\n生成路径：{generatedPath}";
                        System.Windows.MessageBox.Show(message, "成功", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
                    }
                    else
                    {
                        string errorMsg = responseModel?.result?.ToString() ?? responseModel?.Result?.ToString() ?? responseModel?.Message?.ToString() ?? "未知错误";
                        System.Windows.MessageBox.Show($"发送失败：{errorMsg}", "错误", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                    }
                }
            }
            catch (System.Threading.Tasks.TaskCanceledException ex)
            {
                System.Windows.MessageBox.Show($"请求超时，请稍后重试。\n详细信息:{ex.Message}", "超时", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            }
            catch (System.Net.Http.HttpRequestException ex)
            {
                System.Windows.MessageBox.Show($"无法连接到服务器，请检查网络或服务器是否启动。\n详细信息:{ex.Message}", "网络错误", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"发送过程中发生错误：{ex.Message}", "错误", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }
        }

        private static string LoadServerUrl()
        {
            try
            {
                string iniPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ServerSetting.ini");
                if (!File.Exists(iniPath)) return "";

                var lines = File.ReadAllLines(iniPath);
                foreach (var line in lines)
                {
                    if (line.StartsWith("ServerPath="))
                    {
                        return line.Substring("ServerPath=".Length).Trim();
                    }
                }
            }
            catch { }
            return "";
        }
    }
}
