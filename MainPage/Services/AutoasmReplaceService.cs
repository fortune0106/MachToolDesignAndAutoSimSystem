using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using MainPage.Models;
using MainPage.ViewModels.NewProject;
using MySqlConnector;
using Newtonsoft.Json;

namespace MainPage.Services
{
    /// <summary>
    /// ASM 装配体批量替换服务
    /// </summary>
    public static class AutoasmReplaceService
    {
        /// <summary>
        /// 最近一次 ASM 替换被删除的旧零件名称列表（不含顶层 ASM）
        /// </summary>
        public static List<string> LastRemovedChildParts { get; private set; } = new List<string>();

        /// <summary>
        /// 最近一次 ASM 替换新增的子零件名称列表（不含顶层 ASM）
        /// </summary>
        public static List<string> LastAddedChildParts { get; private set; } = new List<string>();

        /// <summary>
        /// 清除上次 ASM 替换的记录
        /// </summary>
        public static void ClearLastAsmReplacementRecords()
        {
            LastRemovedChildParts.Clear();
            LastAddedChildParts.Clear();
        }

        /// <summary>
        /// 处理 ASM 替换
        /// </summary>
        /// <returns>数据库来源表名，失败返回 null</returns>
        public static string HandleAsmReplacement(string newAsmName, string oldAsmName, string asmPath = null)
        {
            Debug.WriteLine($"[AutoasmReplaceService] 新ASM: {newAsmName}, 旧ASM: {oldAsmName}");
            
            // 清除上次记录
            ClearLastAsmReplacementRecords();
            
            try
            {
                // 1. 读取 MTresult.json
                if (!File.Exists(PathConfig.MTResultJson))
                {
                    MessageBox.Show($"MTresult.json 不存在: {PathConfig.MTResultJson}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    return null;
                }

                string jsonContent = File.ReadAllText(PathConfig.MTResultJson);
                var mtResult = JsonConvert.DeserializeObject<dynamic>(jsonContent);

                if (mtResult?.Parts == null)
                {
                    MessageBox.Show("MTresult.json 格式错误或 Parts 为空", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    return null;
                }

                // 2. 转换为 PartSelectionInfo 列表
                var parts = new List<PartSelectionInfo>();
                foreach (var part in mtResult.Parts)
                {
                    parts.Add(new PartSelectionInfo
                    {
                        Id = part.Id != null ? (int)part.Id : 0,
                        ParentId = part.ParentId != null ? (int?)part.ParentId : null,
                        PartName = part.PartName?.ToString() ?? "",
                        Path = part.Path?.ToString() ?? "",
                        VariablesJson = part.VariablesJson?.ToString() ?? "[]",
                        VariablesJson_modify = part.VariablesJson_modify?.ToString() ?? "[]",
                        ParentName = part.ParentName?.ToString() ?? "",
                        Replace = part.Replace != null ? (bool)part.Replace : false,
                        OldPartName = part.OldPartName?.ToString() ?? ""
                    });
                }

                Debug.WriteLine($"[AutoasmReplaceService] MTresult 中共有 {parts.Count} 条记录");

                // 3. 找到旧 ASM
                var oldAsm = parts.FirstOrDefault(p => p.PartName.Equals(oldAsmName, StringComparison.OrdinalIgnoreCase));
                if (oldAsm == null)
                {
                    MessageBox.Show($"MTresult.json 中未找到旧 ASM: {oldAsmName}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    return null;
                }

                int oldAsmId = oldAsm.Id;
                int? oldAsmParentId = oldAsm.ParentId;
                string oldAsmPath = oldAsm.Path;

                Debug.WriteLine($"[AutoasmReplaceService] 找到旧 ASM: Id={oldAsmId}, ParentId={oldAsmParentId}");

                // 读取当前机床表名（用于标注 RemovedParts 来源）
                string currentTable = null;
                try
                {
                    var chooseJson = File.ReadAllText(PathConfig.ChooseResultJson);
                    var choose = JsonConvert.DeserializeObject<Dictionary<string, string>>(chooseJson);
                    if (choose != null && choose.ContainsKey("AssemblyType") && choose.ContainsKey("Specification"))
                        currentTable = $"{choose["AssemblyType"]}_{choose["Specification"]}";
                }
                catch { }

                // 4. 递归删除旧 ASM + 所有子零件，并保存被删除的子零件名称
                var idsToRemove = GetAllDescendantIds(parts, oldAsmId);
                idsToRemove.Add(oldAsmId);
                
                // 保存被删除的子零件名称（不含顶层 ASM），带来源表名前缀
                foreach (var id in idsToRemove)
                {
                    var part = parts.FirstOrDefault(p => p.Id == id);
                    if (part != null && id != oldAsmId)
                    {
                        LastRemovedChildParts.Add(string.IsNullOrEmpty(currentTable)
                            ? part.PartName
                            : $"{currentTable}:{part.PartName}");
                    }
                }
                
                int removedCount = idsToRemove.Count;
                parts.RemoveAll(p => idsToRemove.Contains(p.Id));

                Debug.WriteLine($"[AutoasmReplaceService] 已删除 {removedCount} 条记录（旧ASM + 子零件），子零件: {string.Join(", ", LastRemovedChildParts)}");

                // 5. 从数据库查询新 ASM + 子零件
                var queryResult = QueryAsmWithChildrenFromDatabase(newAsmName);
                var newAsmParts = queryResult.Parts;
                string sourceTable = queryResult.SourceTable;
                if (newAsmParts == null || newAsmParts.Count == 0)
                {
                    MessageBox.Show($"数据库中未找到新 ASM: {newAsmName}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    return null;
                }

                Debug.WriteLine($"[AutoasmReplaceService] 从数据库查询到 {newAsmParts.Count} 条记录，来源表: {sourceTable}");

                // 6. ID 重映射
                int maxId = parts.Count > 0 ? parts.Max(p => p.Id) : 0;
                var idMapping = new Dictionary<int, int>();

                foreach (var newPart in newAsmParts)
                {
                    maxId++;
                    idMapping[newPart.Id] = maxId;
                }

                // 7. 添加新 ASM + 子零件
                bool isFirstPart = true;
                foreach (var newPart in newAsmParts)
                {
                    int newId = idMapping[newPart.Id];
                    int? newParentId = null;

                    if (newPart.ParentId.HasValue && idMapping.ContainsKey(newPart.ParentId.Value))
                    {
                        newParentId = idMapping[newPart.ParentId.Value];
                    }
                    else
                    {
                        // 顶层 ASM 继承旧 ASM 的 ParentId
                        newParentId = oldAsmParentId;
                    }

                    // 更新路径
                    string newPath = newPart.Path;
                    if (!string.IsNullOrEmpty(oldAsmPath))
                    {
                        int lastSep = Math.Max(oldAsmPath.LastIndexOf('\\'), oldAsmPath.LastIndexOf('/'));
                        if (lastSep >= 0)
                        {
                            string parentDir = oldAsmPath.Substring(0, lastSep + 1);
                            newPath = parentDir + newPart.PartName;
                        }
                    }

                    // 保存新增的子零件名称（不含顶层 ASM），带来源表名前缀
                    if (!isFirstPart)
                    {
                        LastAddedChildParts.Add(string.IsNullOrEmpty(sourceTable)
                            ? newPart.PartName
                            : $"{sourceTable}:{newPart.PartName}");
                    }

                    parts.Add(new PartSelectionInfo
                    {
                        Id = newId,
                        ParentId = newParentId,
                        PartName = newPart.PartName,
                        Path = newPath,
                        VariablesJson = newPart.VariablesJson,
                        VariablesJson_modify = newPart.VariablesJson,
                        ParentName = "",
                        Replace = true,
                        OldPartName = isFirstPart ? oldAsmName : "",
                        SourceTable = sourceTable
                    });
                    
                    isFirstPart = false;
                }

                Debug.WriteLine($"[AutoasmReplaceService] 新增子零件: {string.Join(", ", LastAddedChildParts)}");

                // 8. 填充 ParentName
                FillParentNames(parts);

                // 9. 保存 MTresult.json，包含 RemovedParts 和 AddedParts
                var updatedData = new
                {
                    MachineToolName = mtResult.MachineToolName?.ToString() ?? "",
                    Parameter2Info = mtResult.Parameter2Info?.ToString() ?? "",
                    SavePath = asmPath ?? (mtResult.SavePath?.ToString() ?? ""),
                    Parts = parts,
                    RemovedParts = LastRemovedChildParts.ToList(),
                    AddedParts = LastAddedChildParts.ToList(),
                    SaveTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                };

                string updatedJson = JsonConvert.SerializeObject(updatedData, Formatting.Indented);
                File.WriteAllText(PathConfig.MTResultJson, updatedJson);

                Debug.WriteLine($"ASM 替换完成: {oldAsmName} → {newAsmName}, 删除 {removedCount} 条, 添加 {newAsmParts.Count} 条");
                return sourceTable;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"ASM 替换失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                Debug.WriteLine($"[AutoasmReplaceService] 异常: {ex.Message}\n{ex.StackTrace}");
                return null;
            }
        }

        /// <summary>
        /// 递归获取所有子孙 ID
        /// </summary>
        private static HashSet<int> GetAllDescendantIds(List<PartSelectionInfo> parts, int parentId)
        {
            var result = new HashSet<int>();
            var children = parts.Where(p => p.ParentId == parentId).ToList();

            foreach (var child in children)
            {
                result.Add(child.Id);
                var descendants = GetAllDescendantIds(parts, child.Id);
                foreach (var d in descendants) result.Add(d);
            }

            return result;
        }

        /// <summary>
        /// 填充 ParentName（完整路径格式：顶层\\中层\\直接父项）
        /// </summary>
        private static void FillParentNames(List<PartSelectionInfo> parts)
        {
            foreach (var part in parts)
            {
                if (part.ParentId.HasValue)
                {
                    part.ParentName = BuildParentPath(part.ParentId.Value, parts);
                }
            }
        }

        /// <summary>
        /// 递归构建父项路径
        /// </summary>
        private static string BuildParentPath(int parentId, List<PartSelectionInfo> allParts)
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
        /// 从数据库查询 ASM + 所有子零件
        /// </summary>
        private static (List<PartSelectionInfo> Parts, string SourceTable) QueryAsmWithChildrenFromDatabase(string asmName)
        {
            var result = new List<PartSelectionInfo>();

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

                    // 2. 遍历所有表查找 ASM
                    int asmId = -1;
                    string foundTable = null;

                    foreach (var tableName in tableNames)
                    {
                        if (tableName.Equals("StandardAssembliesTable", StringComparison.OrdinalIgnoreCase)) continue;

                        string sql = $"SELECT id, parent_id, name, path, variables FROM `{tableName}` WHERE name = @asmName LIMIT 1";
                        using (var cmd = new MySqlCommand(sql, conn))
                        {
                            cmd.Parameters.AddWithValue("@asmName", asmName);
                            using (var reader = cmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    asmId = reader.GetInt32("id");
                                    foundTable = tableName;
                                    result.Add(new PartSelectionInfo
                                    {
                                        Id = asmId,
                                        ParentId = reader.IsDBNull(reader.GetOrdinal("parent_id")) ? null : (int?)reader.GetInt32("parent_id"),
                                        PartName = reader.GetString("name"),
                                        Path = reader.IsDBNull(reader.GetOrdinal("path")) ? "" : reader.GetString("path"),
                                        VariablesJson = reader.IsDBNull(reader.GetOrdinal("variables")) ? "[]" : reader.GetString("variables")
                                    });
                                    break;
                                }
                            }
                        }
                    }

                    if (asmId == -1) return (result, null);

                    // 3. 递归查询子零件
                    QueryChildrenRecursive(conn, asmId, result, foundTable);

                    return (result, foundTable);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[AutoasmReplaceService] 查询数据库失败: {ex.Message}");
            }

            return (result, null);
        }

        /// <summary>
        /// 递归查询子零件
        /// </summary>
        private static void QueryChildrenRecursive(MySqlConnection conn, int parentId, List<PartSelectionInfo> result, string tableName)
        {
            string sql = $"SELECT id, parent_id, name, path, variables FROM `{tableName}` WHERE parent_id = @parentId";
            var children = new List<PartSelectionInfo>();

            using (var cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@parentId", parentId);
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        children.Add(new PartSelectionInfo
                        {
                            Id = reader.GetInt32("id"),
                            ParentId = reader.IsDBNull(reader.GetOrdinal("parent_id")) ? null : (int?)reader.GetInt32("parent_id"),
                            PartName = reader.GetString("name"),
                            Path = reader.IsDBNull(reader.GetOrdinal("path")) ? "" : reader.GetString("path"),
                            VariablesJson = reader.IsDBNull(reader.GetOrdinal("variables")) ? "[]" : reader.GetString("variables")
                        });
                    }
                }
            }

            result.AddRange(children);

            // 递归查询子 ASM 的子零件
            foreach (var child in children)
            {
                string ext = System.IO.Path.GetExtension(child.PartName).ToLower();
                if (ext == ".asm")
                {
                    QueryChildrenRecursive(conn, child.Id, result, tableName);
                }
            }
        }

        /// <summary>
        /// 从所有机床表中查询 ASM 及其子零件（测试用弹窗）
        /// </summary>
        public static string QueryAsmFromAllMachineTables(string asmName)
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"查询 ASM: {asmName}");
            sb.AppendLine("========================================");

            try
            {
                using (var conn = new MySqlConnection(SqlHelper.Services.DbConfig.ConnectionString))
                {
                    conn.Open();
                    sb.AppendLine($"连接字符串: {SqlHelper.Services.DbConfig.ConnectionString}");
                    sb.AppendLine($"当前数据库: {conn.Database}");
                    sb.AppendLine();

                    // 1. 获取所有表名
                    var tableNames = new List<string>();
                    string sqlTables = "SHOW TABLES";
                    
                    using (var cmd = new MySqlCommand(sqlTables, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            tableNames.Add(reader.GetString(0));
                        }
                    }
                    sb.AppendLine($"当前数据库中的表 ({tableNames.Count}个):");
                    foreach (var t in tableNames)
                    {
                        sb.AppendLine($"  - {t}");
                    }
                    sb.AppendLine();

                    // 2. 遍历所有表查找 ASM（排除 StandardAssembliesTable）
                    int asmId = -1;
                    string foundTable = null;

                    foreach (var tableName in tableNames)
                    {
                        if (tableName.Equals("StandardAssembliesTable", StringComparison.OrdinalIgnoreCase)) continue;
                        
                        string sqlAsm = $"SELECT id, parent_id, name, path, variables FROM `{tableName}` WHERE name = @asmName LIMIT 1";
                        
                        using (var cmd = new MySqlCommand(sqlAsm, conn))
                        {
                            cmd.Parameters.AddWithValue("@asmName", asmName);
                            using (var reader = cmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    asmId = reader.GetInt32("id");
                                    foundTable = tableName;
                                    sb.AppendLine($"✓ 在表 [{tableName}] 中找到 ASM:");
                                    sb.AppendLine($"  ID: {asmId}");
                                    sb.AppendLine($"  ParentId: {(reader.IsDBNull(reader.GetOrdinal("parent_id")) ? "NULL" : reader.GetInt32("parent_id").ToString())}");
                                    sb.AppendLine($"  Name: {reader.GetString("name")}");
                                    sb.AppendLine($"  Path: {(reader.IsDBNull(reader.GetOrdinal("path")) ? "" : reader.GetString("path"))}");
                                    sb.AppendLine($"  Variables: {(reader.IsDBNull(reader.GetOrdinal("variables")) ? "[]" : reader.GetString("variables"))}");
                                    break;
                                }
                            }
                        }
                    }

                    if (asmId == -1)
                    {
                        sb.AppendLine($"✗ 在所有机床表中未找到 ASM: {asmName}");
                        return sb.ToString();
                    }

                    sb.AppendLine();

                    // 3. 查询子零件
                    sb.AppendLine("子零件列表:");
                    string sqlChildren = $"SELECT id, parent_id, name, path, variables FROM `{foundTable}` WHERE parent_id = @parentId";
                    
                    using (var cmd = new MySqlCommand(sqlChildren, conn))
                    {
                        cmd.Parameters.AddWithValue("@parentId", asmId);
                        using (var reader = cmd.ExecuteReader())
                        {
                            int count = 0;
                            while (reader.Read())
                            {
                                count++;
                                sb.AppendLine($"  [{count}] ID={reader.GetInt32("id")}, Name={reader.GetString("name")}");
                            }
                            if (count == 0)
                            {
                                sb.AppendLine("  (无子零件)");
                            }
                            else
                            {
                                sb.AppendLine($"  共 {count} 个子零件");
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                sb.AppendLine($"查询失败: {ex.Message}");
            }

            return sb.ToString();
        }
    }
}
