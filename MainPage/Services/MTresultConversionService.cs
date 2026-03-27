using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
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

                // 从 JSON 读取 ASM 替换的子零件信息
                var removedParts = new List<string>();
                var addedParts = new List<string>();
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

                var json = BuildJson(
                    savePath,
                    chooseResult.ContainsKey("AssemblyType") ? chooseResult["AssemblyType"] : "",
                    chooseResult.ContainsKey("Specification") ? chooseResult["Specification"] : "",
                    mtResult?.Parts,
                    removedParts,
                    addedParts
                );

                File.WriteAllText(sendJsonPath, json);
                WriteSimpleSendJson(sendJsonPath);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"转换失败: {ex.Message}");
            }
        }

        private static string BuildJson(string savePath, string type, string spec, dynamic parts, List<string> removedParts, List<string> addedParts)
        {
            var sb = new StringBuilder();
            sb.Append("{\n");
            sb.Append("  \"form\": \"model\",\n");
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
            List<string> changedParts = BuildSizeChangeParts(parts, removedParts, addedParts, $"{type}_{spec}");
            sb.Append("  \"sizechangeparts\": [\n");
            sb.Append(string.Join(",\n", changedParts.Select(p => $"    \"{JsonEscape(p)}\"")) + "\n");
            sb.Append("  ]\n");
            sb.Append("}");
            return sb.ToString();
        }

        /// <summary>
        /// 构建 sizechangeparts 数组：
        /// 1. 替换（Replace=true）：添加 "旧零件名(remove)", "新零件名(replace)"
        /// 2. ASM 替换时：还需添加子零件的 remove/replace（从 JSON 读取）
        /// 3. 尺寸修改（VariablesJson != VariablesJson_modify）：添加零件名
        /// 4. 自动添加变更零件的上级装配（排除顶层总装）
        /// </summary>
        private static List<string> BuildSizeChangeParts(dynamic parts, List<string> removedParts, List<string> addedParts, string currentTable)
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
                    string sourceTable = part.SourceTable?.ToString() ?? "";
                    
                    // 只处理有 OldPartName 的（顶层替换件）
                    if (!string.IsNullOrEmpty(oldPartName) && !string.IsNullOrEmpty(newPartName))
                    {
                        // 旧件来源 = 当前机床表
                        result.Add(string.IsNullOrEmpty(currentTable)
                            ? $"{oldPartName}(remove)"
                            : $"{currentTable}:{oldPartName}(remove)");
                        // 新件来源 = 数据库查到的表
                        result.Add(string.IsNullOrEmpty(sourceTable)
                            ? $"{newPartName}(replace)"
                            : $"{sourceTable}:{newPartName}(replace)");
                        
                        // 如果是 ASM 替换，添加子零件的 remove/replace（从 JSON 读取）
                        if (newPartName.EndsWith(".asm", StringComparison.OrdinalIgnoreCase))
                        {
                            // 添加被删除的旧子零件
                            foreach (var childName in removedParts)
                            {
                                if (!result.Contains($"{childName}(remove)"))
                                {
                                    result.Add($"{childName}(remove)");
                                }
                            }
                            // 添加新增的子零件
                            foreach (var childName in addedParts)
                            {
                                if (!result.Contains($"{childName}(replace)"))
                                {
                                    result.Add($"{childName}(replace)");
                                }
                            }
                        }
                        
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
                        result.Add(string.IsNullOrEmpty(currentTable)
                            ? partName
                            : $"{currentTable}:{partName}");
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
            string partName = part.PartName?.ToString() ?? "";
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
                    if (origName != modName)
                    {
                        System.Diagnostics.Debug.WriteLine($"[IsPartModified] {partName}: DisplayName 不同 '{origName}' vs '{modName}'");
                        return true;
                    }
                    
                    // 比较 Value（数值比较）
                    string origValue = origVar.ContainsKey("Value") ? origVar["Value"]?.ToString() : "";
                    string modValue = modVar.ContainsKey("Value") ? modVar["Value"]?.ToString() : "";
                    
                    // 尝试转换为数值比较
                    if (decimal.TryParse(origValue, out decimal origNum) && decimal.TryParse(modValue, out decimal modNum))
                    {
                        if (origNum != modNum)
                        {
                            System.Diagnostics.Debug.WriteLine($"[IsPartModified] {partName}: Value 数值不同 {origNum} vs {modNum}");
                            return true;
                        }
                    }
                    else
                    {
                        // 非数值则字符串比较
                        if (origValue != modValue)
                        {
                            System.Diagnostics.Debug.WriteLine($"[IsPartModified] {partName}: Value 字符串不同 '{origValue}' vs '{modValue}'");
                            return true;
                        }
                    }
                }
                
                return false;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[IsPartModified] {partName}: 解析异常 {ex.Message}");
                // 解析失败，回退到字符串比较
                return JsonConvert.SerializeObject(JsonConvert.DeserializeObject(original)) 
                    != JsonConvert.SerializeObject(JsonConvert.DeserializeObject(modified));
            }
        }

         /// <summary>
        /// 发送 MTresultSend.json 到服务器
        /// </summary>
        /// <returns>返回(是否成功, 消息)</returns>
        public static async System.Threading.Tasks.Task<(bool Success, string Message)> SendToServerAsync()
        {
            try
            {
                string jsonFilePath = Path.Combine(Path.GetDirectoryName(PathConfig.MTResultJson), "MTresultSend.json");
                if (!File.Exists(jsonFilePath))
                {
                    return (false, "MTresultSend.json 文件不存在，请先保存尺寸修改");
                }

                // 读取服务器地址
                string serverUrl = LoadServerUrl();
                if (string.IsNullOrEmpty(serverUrl))
                {
                    return (false, "服务器地址未配置，请在 ServerSetting.ini 中配置");
                }

                // 读取 JSON 内容
                string jsonString = File.ReadAllText(jsonFilePath);
                var sendData = JsonConvert.DeserializeObject<dynamic>(jsonString);
                bool needUpdatePath = string.IsNullOrEmpty(sendData?.StandardAssemblyPath?.ToString());

                // 发送主文件前先生成并快照 Simple 文件，后续发送使用该时刻内容
                WriteSimpleSendJson(jsonFilePath);
                string simpleJsonFilePath = Path.Combine(Path.GetDirectoryName(PathConfig.MTResultJson), "MTresultSend_Simple.json");
                if (!File.Exists(simpleJsonFilePath))
                {
                    return (false, "MTresultSend_Simple.json 文件不存在，请先保存尺寸修改");
                }
                string simpleSnapshotJson = File.ReadAllText(simpleJsonFilePath);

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
                            WriteSimpleSendJson(jsonFilePath);
                        }
                        else
                        {
                            WriteSimpleSendJson(jsonFilePath);
                        }

                        // 主请求 success 后再发送 Simple 请求
                        var simpleContent = new System.Net.Http.StringContent(simpleSnapshotJson, System.Text.Encoding.UTF8, "application/json");
                        var simpleResponse = await client.PostAsync(serverUrl, simpleContent);
                        simpleResponse.EnsureSuccessStatusCode();
                        string simpleResult = await simpleResponse.Content.ReadAsStringAsync();
                        System.Diagnostics.Debug.WriteLine($"Simple服务器返回: {simpleResult}");

                        var simpleResponseModel = JsonConvert.DeserializeObject<dynamic>(simpleResult);
                        string simpleStatus = simpleResponseModel?.status?.ToString() ?? simpleResponseModel?.Status?.ToString() ?? "";
                        if (!string.Equals(simpleStatus, "success", StringComparison.OrdinalIgnoreCase))
                        {
                            string simpleErrorMsg = simpleResponseModel?.result?.ToString() ?? simpleResponseModel?.Result?.ToString() ?? simpleResponseModel?.Message?.ToString() ?? "未知错误";
                            return (false, $"Simple发送失败：{simpleErrorMsg}");
                        }
                        
                        string message = string.IsNullOrEmpty(generatedPath) 
                            ? "发送成功！服务器已处理参数修改。" 
                            : $"发送成功！\n生成路径：{generatedPath}";
                        return (true, message);
                    }
                    else
                    {
                        string errorMsg = responseModel?.result?.ToString() ?? responseModel?.Result?.ToString() ?? responseModel?.Message?.ToString() ?? "未知错误";
                        return (false, $"发送失败：{errorMsg}");
                    }
                }
            }
            catch (System.Threading.Tasks.TaskCanceledException ex)
            {
                return (false, $"请求超时，请稍后重试。\n详细信息:{ex.Message}");
            }
            catch (System.Net.Http.HttpRequestException ex)
            {
                return (false, $"无法连接到服务器，请检查网络或服务器是否启动。\n详细信息:{ex.Message}");
            }
            catch (Exception ex)
            {
                return (false, $"发送过程中发生错误：{ex.Message}");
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

        private static void WriteSimpleSendJson(string sendJsonPath)
        {
            try
            {
                if (!File.Exists(sendJsonPath)) return;

                string sendJsonContent = File.ReadAllText(sendJsonPath);
                var sendData = JsonConvert.DeserializeObject<dynamic>(sendJsonContent);
                if (sendData == null) return;

                string standardAssemblyPath = sendData?.StandardAssemblyPath?.ToString() ?? "";
                string simpleAssemblyPath = ConvertToSimpleAssemblyPath(standardAssemblyPath);
                string simpleJsonContent = ReplaceStandardAssemblyPath(sendJsonContent, simpleAssemblyPath);
                simpleJsonContent = ReplaceJsonStringValue(simpleJsonContent, "form", "Simple");

                string simpleJsonPath = Path.Combine(Path.GetDirectoryName(sendJsonPath), "MTresultSend_Simple.json");
                File.WriteAllText(simpleJsonPath, simpleJsonContent);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"生成 MTresultSend_Simple.json 失败: {ex.Message}");
            }
        }

        private static string ConvertToSimpleAssemblyPath(string standardAssemblyPath)
        {
            if (string.IsNullOrWhiteSpace(standardAssemblyPath)) return "";

            try
            {
                string path = standardAssemblyPath.Trim();

                // 幂等：已经是 Simple 路径则不再修改
                if (path.IndexOf("\\Simple\\", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return path;
                }

                // 兼容旧规则：models -> Simple
                if (path.IndexOf("\\models\\", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return Regex.Replace(path, @"\\models\\?", @"\Simple\", RegexOptions.IgnoreCase);
                }

                // 通用规则：在倒数第二段前插入 Simple（即倒数第三个位置）
                string normalized = path.TrimEnd('\\');
                if (string.IsNullOrEmpty(normalized)) return path;

                var segments = normalized.Split(new[] { '\\' }, StringSplitOptions.RemoveEmptyEntries).ToList();
                if (segments.Count < 2) return path;

                int insertIndex = Math.Max(segments.Count - 2, 0);
                if (insertIndex > 0 && segments[insertIndex - 1].Equals("Simple", StringComparison.OrdinalIgnoreCase))
                {
                    return normalized;
                }

                segments.Insert(insertIndex, "Simple");
                return string.Join("\\", segments);
            }
            catch
            {
                return standardAssemblyPath;
            }
        }

        private static string ReplaceStandardAssemblyPath(string jsonContent, string newPath)
        {
            if (string.IsNullOrEmpty(jsonContent)) return jsonContent;

            const string pattern = "(\\\"StandardAssemblyPath\\\"\\s*:\\s*\\\")(?<path>(?:\\\\.|[^\\\"])*)\\\"";
            string escapedNewPath = JsonEscape(newPath ?? "");

            return Regex.Replace(
                jsonContent,
                pattern,
                m => m.Groups[1].Value + escapedNewPath + "\"",
                RegexOptions.CultureInvariant,
                TimeSpan.FromSeconds(1)
            );
        }

        private static string ReplaceJsonStringValue(string jsonContent, string propertyName, string newValue)
        {
            if (string.IsNullOrEmpty(jsonContent) || string.IsNullOrEmpty(propertyName)) return jsonContent;

            string pattern = $"(\\\"{Regex.Escape(propertyName)}\\\"\\s*:\\s*\\\")(?<value>(?:\\\\.|[^\\\"])*)\\\"";
            string escapedValue = JsonEscape(newValue ?? "");

            return Regex.Replace(
                jsonContent,
                pattern,
                m => m.Groups[1].Value + escapedValue + "\"",
                RegexOptions.CultureInvariant,
                TimeSpan.FromSeconds(1)
            );
        }
    }
}
