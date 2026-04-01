using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using SqlHelper.Models;
using SqlHelper.Services;
using MainPage.ViewModels.NewProject;
using MainPage.Models;
using System.Windows;

namespace MainPage.Services
{
    /// <summary>
    /// 机床建模结果服务
    /// </summary>
    public class MTresultService
    {
        private readonly IDatabase _database;
        private readonly Action<string> _logAction;

        public MTresultService(IDatabase database, Action<string> logAction)
        {
            _database = database;
            _logAction = logAction;
        }

        /// <summary>        /// 从本地MTresult.json加载显示数据
        /// </summary>
        public (string machineToolName, string parameter2Info, ObservableCollection<PartSelectionInfo> partSelections) LoadFromLocalJson()
        {
            try
            {
                if (!File.Exists(PathConfig.MTResultJson))
                {
                    MessageBox.Show($"MTresult.json不存在");

                    return (null, null, new ObservableCollection<PartSelectionInfo>());
                }

                string jsonContent = File.ReadAllText(PathConfig.MTResultJson);
                var data = JsonConvert.DeserializeObject<dynamic>(jsonContent);

                if (data?.Parts == null)
                {
                    MessageBox.Show("MTresult.json解析失败或无数据");
                   //AddLog("MTresult.json解析失败或无数据");
                    return (null, null, new ObservableCollection<PartSelectionInfo>());
                }

                string machineToolName = data.MachineToolName?.ToString() ?? "机床A";
                string parameter2Info = data.Parameter2Info?.ToString() ?? "参数2: 待定";
                var partSelections = ParsePartsFromJson(data.Parts);

                // 补充父项名称
                FillParentNames(partSelections);
                //AddLog($"加载 {partSelections.Count} 个零件");
                return (machineToolName, parameter2Info, partSelections);
            }
            catch (Exception ex)
            {
                AddLog($"加载失败: {ex.Message}");
                return (null, null, new ObservableCollection<PartSelectionInfo>());
            }
        }

        /// <summary>
        /// 从chooseresult.json查询数据库并生成MTresult.json
        /// </summary>
        public void InitializeFromDatabase()
        {
            try
            {
                if (!File.Exists(PathConfig.ChooseResultJson))
                {
                    AddLog("chooseresult.json不存在");
                    return;
                }

                var config = JsonConvert.DeserializeObject<MachineConfig>(
                    File.ReadAllText(PathConfig.ChooseResultJson));

                if (config == null || string.IsNullOrEmpty(config.AssemblyType) || 
                    string.IsNullOrEmpty(config.Specification))
                {
                    AddLog("配置文件格式错误");
                    return;
                }

                AddLog($"查询数据库 - {config.AssemblyType}_{config.Specification}");

                if (_database == null)
                {
                    AddLog("数据库服务未初始化");
                    return;
                }
                
                var partSelections = LoadPartsFromDatabase(config.AssemblyType, config.Specification);
                SaveToJson(config.AssemblyType, config.Specification, partSelections);
            }
            catch (Exception ex)
            {
                AddLog($"初始化失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 从数据库加载零件信息
        /// </summary>
        private ObservableCollection<PartSelectionInfo> LoadPartsFromDatabase(string assemblyType, string specification)
        {
            try
            {
                string tableName = $"{assemblyType}_{specification}";
                AddLog($"查询表: {tableName}");

                int result = _database.LoadAssemblyTableAndSpecificationTable(
                    tableName, out List<OccurrenceSqlModel> occurrenceSqlModels, out string resultInfo);

                if (result != 0 || occurrenceSqlModels == null || occurrenceSqlModels.Count == 0)
                {
                    AddLog($"查询失败或无数据: {resultInfo}");
                    return new ObservableCollection<PartSelectionInfo>();
                }

                var partSelections = new ObservableCollection<PartSelectionInfo>();
                foreach (var occ in occurrenceSqlModels)
                {
                    var part = CreatePartFromOccurrence(occ);
                    if (part != null)
                    {
                        partSelections.Add(part);
                    }
                }

                // 补充父项名称
                FillParentNames(partSelections);

                AddLog($"查询到 {partSelections.Count} 个零件");
                return partSelections;
            }
            catch (Exception ex)
            {
                AddLog($"数据库查询异常: {ex.Message}");
                return new ObservableCollection<PartSelectionInfo>();
            }
        }

        /// <summary>
        /// 保存到MTresult.json
        /// </summary>
        private void SaveToJson(string machineToolName, string parameter2Info, ObservableCollection<PartSelectionInfo> parts)
        {
            try
            {
                // 确保所有零件都有 VariablesJson_modify 字段
                foreach (var part in parts)
                {
                    if (string.IsNullOrEmpty(part.VariablesJson_modify))
                    {
                        part.VariablesJson_modify = part.VariablesJson;
                    }
                }
                
                var jsonData = new
                {
                    MachineToolName = machineToolName,
                    Parameter2Info = parameter2Info,
                    Parts = parts.ToList(),
                    SaveTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                };

                File.WriteAllText(PathConfig.MTResultJson, 
                    JsonConvert.SerializeObject(jsonData, Formatting.Indented));

                AddLog($"已保存到 MTresult.json");
                
                // 立即生成 MTresultSend.json
                MTresultConversionService.ConvertToSendFormat();
                AddLog("已自动生成 MTresultSend.json");
            }
            catch (Exception ex)
            {
                AddLog($"保存失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 从JSON解析零件列表
        /// </summary>
        private ObservableCollection<PartSelectionInfo> ParsePartsFromJson(dynamic parts)
        {
            var result = new ObservableCollection<PartSelectionInfo>();
            foreach (var part in parts)
            {
                result.Add(new PartSelectionInfo
                {
                    Id = part.Id ?? 0,
                    ParentId = part.ParentId,
                    PartName = part.PartName?.ToString() ?? "",
                    Path = part.Path?.ToString() ?? "",
                    VariablesJson = part.VariablesJson?.ToString() ?? "[]",
                    VariablesJson_modify = part.VariablesJson_modify?.ToString(),
                    ParentName = part.ParentName?.ToString() ?? "",
                    Replace = part.Replace ?? false,
                    OldPartName = part.OldPartName?.ToString() ?? ""
                });
            }
            return result;
        }

        /// <summary>
        /// 补充所有零件的父项名称
        /// </summary>
        private void FillParentNames(ObservableCollection<PartSelectionInfo> parts)
        {
            foreach (var part in parts.Where(p => p.ParentId.HasValue && string.IsNullOrEmpty(p.ParentName)))
            {
                part.ParentName = BuildParentPath(part.ParentId.Value, parts);
            }
        }

        /// <summary>
        /// 从数据库记录创建零件信息
        /// </summary>
        private PartSelectionInfo CreatePartFromOccurrence(OccurrenceSqlModel occ)
        {
            try
            {
                var paramsList = new List<string>();
                string variablesJson = "[]";

                // 处理variables字段
                if (occ.Variables != null && occ.Variables.Count > 0)
                {
                    foreach (var v in occ.Variables)
                    {
                        var result = ExtractVariableProperties(v);
                        if (!string.IsNullOrEmpty(result.Item1))
                        {
                            paramsList.Add($"{result.Item1}:{result.Item2}");
                        }
                    }
                    
                    // 序列化variables为JSON字符串
                    try
                    {
                        variablesJson = JsonConvert.SerializeObject(occ.Variables);
                    }
                    catch
                    {
                        variablesJson = "[]";
                    }
                }

                // 直接访问OccurrenceSqlModel的属性
                int id = Convert.ToInt32(occ.ID);
                int? parentId = occ.ParentID.HasValue ? Convert.ToInt32(occ.ParentID.Value) : (int?)null;
                string path = occ.OccurrencePath ?? "";

                return new PartSelectionInfo
                {
                    Id = id,
                    ParentId = parentId,
                    PartName = occ.OccurrenceName ?? "未命名零件",
                    Path = path,
                    VariablesJson = variablesJson,
                    VariablesJson_modify = variablesJson  // 初始化为VariablesJson的值
                };
            }
            catch (Exception ex)
            {
                AddLog($"处理零件 {occ.OccurrenceName} 失败: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// 提取变量属性（DisplayName和Value）
        /// </summary>
        private (string displayName, string value) ExtractVariableProperties(dynamic variable)
        {
            try
            {
                // 尝试直接访问动态属性
                string displayName = variable.DisplayName?.ToString() ?? "";
                string value = variable.Value?.ToString() ?? "";
                return (displayName, value);
            }
            catch
            {
                // 如果失败，尝试通过反射访问
                try
                {
                    var type = variable.GetType();
                    var displayName = type.GetProperty("DisplayName")?.GetValue(variable)?.ToString() ?? "";
                    var value = type.GetProperty("Value")?.GetValue(variable)?.ToString() ?? "";
                    return (displayName, value);
                }
                catch
                {
                    return ("", "");
                }
            }
        }

        /// <summary>
        /// 递归构建父项完整路径
        /// </summary>
        /// <param name="parentId">父项ID</param>
        /// <param name="allParts">所有零件集合</param>
        /// <returns>父项路径，格式：顶层\\中层\\直接父项</returns>
        private string BuildParentPath(int parentId, ObservableCollection<PartSelectionInfo> allParts)
        {
            var parent = allParts.FirstOrDefault(p => p.Id == parentId);
            if (parent == null) return "";

            // 如果父项还有父项，递归构建路径
            if (parent.ParentId.HasValue)
            {
                var grandParentPath = BuildParentPath(parent.ParentId.Value, allParts);
                return string.IsNullOrEmpty(grandParentPath) 
                    ? parent.PartName 
                    : $"{grandParentPath}\\{parent.PartName}";
            }

            return parent.PartName;
        }

        /// <summary>
        /// 添加日志
        /// </summary>
        private void AddLog(string message)
        {
            _logAction?.Invoke(message);
        }
    }

    /// <summary>
    /// 机床配置类（用于JSON反序列化）
    /// </summary>
    public class MachineConfig
    {
        public string AssemblyType { get; set; }
        public string Specification { get; set; }
    }
}
