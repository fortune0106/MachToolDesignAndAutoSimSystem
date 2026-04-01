using Microsoft.Extensions.Logging;
using MySqlConnector;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SqlHelper.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
namespace SqlHelper.Services
{
    /// <summary>
    /// Mysql数据库连接
    /// </summary>
    public class MySqlDatabase : IDatabase
    {
        public bool SqlConnectCheck(string connString, out string result)
        {
            result = "";
            try
            {
                using (var conn = new MySqlConnection(connString))
                {
                    conn.Open();
                    result = $"成功连接";
                    return true;

                }
            }
            catch (MySqlException ex)
            {
                switch (ex.Number)
                {
                    case 0:
                        result = $"服务器拒绝连接：{ex.Message}";
                        break;
                    case 1042:
                        result = $"无法解析服务器地址";
                        break;
                    case 1045:
                        result = $"认证失败：请检查用户名/密码";
                        break;
                    default:
                        result = $"MySQL错误({ex.Number})：{ex.Message}";
                        break;
                }
                return false;
            }
            catch (TimeoutException)
            {
                result = "连接超时：请检查网络或服务器状态";
                return false;
            }
            catch (Exception ex)
            {
                result = $"系统错误：{ex.GetType().Name} - {ex.Message}";
                return false;
            }
        }
        /// <summary>
        /// 用于测试是否连接模型数据库
        /// </summary>
        /// <param name="result"></param>
        /// <returns></returns>
        public bool SqlConnectCheck(out string result)
        {
            result = "";
            try
            {
                using (var conn = new MySqlConnection(DbConfig.ConnectionString))
                {
                    conn.Open();
                    result = $"成功连接";
                    return true;

                }
            }
            catch (MySqlException ex)
            {
                switch (ex.Number)
                {
                    case 0:
                        result = $"服务器拒绝连接：{ex.Message}";
                        break;
                    case 1042:
                        result = $"无法解析服务器地址";
                        break;
                    case 1045:
                        result = $"认证失败：请检查用户名/密码";
                        break;
                    default:
                        result = $"MySQL错误({ex.Number})：{ex.Message}";
                        break;
                }
                return false;
            }
            catch (TimeoutException)
            {
                result = "连接超时：请检查网络或服务器状态";
                return false;
            }
            catch (Exception ex)
            {
                result = $"系统错误：{ex.GetType().Name} - {ex.Message}";
                return false;
            }
        }


        public int CreateAssemblyTable(OccurrenceSqlModel root, string assemblyType, string assemblySpecification, string specificationRule, out string resultInfo)
        {
            int result = 0;
            resultInfo = "";
            using (var conn = new MySqlConnection(DbConfig.ConnectionString))
            {
                conn.Open();
                result = CreateAllStandardAssembliesTableInfo(conn, assemblyType, root.OccurrenceName, assemblySpecification, specificationRule, out resultInfo);
                if (result != 0) return result;
                string tableName = $"{assemblyType}_{assemblySpecification}";
                try
                {

                    string sql = $@"
            CREATE TABLE IF NOT EXISTS `{tableName}` (
            id BIGINT PRIMARY KEY,
            parent_id BIGINT NULL,
            name VARCHAR(255) NOT NULL,
            path VARCHAR(1000) NOT NULL,
            variables JSON,
            equation TEXT,
            FOREIGN KEY (parent_id) REFERENCES `{tableName}`(id) ON DELETE CASCADE
        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;";
                    using (var cmd = new MySqlCommand(sql, conn))
                    {
                        cmd.ExecuteNonQuery();
                    }
                }
                catch (Exception ex)
                {
                    resultInfo = $"创建{tableName}错误：{ex.Message}";
                    return -1;
                }

                try
                {

                    using (var cmd = new MySqlCommand($"TRUNCATE TABLE {tableName}", conn)) //清除表中数据
                    {
                        cmd.ExecuteNonQuery();
                    }
                    using (var tran = conn.BeginTransaction())
                    {
                        try
                        {
                            InsertNodeRecursive(conn, tran, tableName, root, assemblyType, assemblySpecification);
                            tran.Commit();
                        }
                        catch
                        {
                            tran.Rollback();
                            throw;
                        }
                    }

                }
                catch (Exception ex)
                {
                    resultInfo = $"写入{tableName}错误：{ex.Message}";
                    return -1;
                }

            }
            return result;
        }


        public bool GetStandardAssemblyInfo(string assemblyPath, out string type, out string spec, out string rule)
        {
            type = "";
            spec = "";
            rule = "";
            bool existInfo = true;
            try
            {
                using (var conn = new MySqlConnection(DbConfig.ConnectionString))
                {
                    conn.Open();
                    if (!CheckExistTable(conn, "StandardAssembliesTable"))
                        return false;
                    string sql = @"
            SELECT Type, Spec, SpecRule
            FROM StandardAssembliesTable
            WHERE Path = @path";
                    using (var cmd = new MySqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@path", assemblyPath);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                type = reader.GetString("Type");
                                spec = reader.GetString("Spec");
                                rule = reader.GetString("SpecRule");
                            }
                            else
                            {
                                existInfo = false;
                            }
                        }
                    }
                    if (existInfo)
                        existInfo = CheckExistTable(conn, $"{type}_{spec}");
                }
            }
            catch
            {
                existInfo = false;
            }
            return existInfo;
        }

        public int GetAssemblyTypesAndSpecifications(out List<(string Type, string Spec,string description)> results, out string resultStr)
        {
            resultStr = "";
            results = new List<(string Type, string Spec,string description)>();
            try
            {
                using (var conn = new MySqlConnection(DbConfig.ConnectionString))
                {
                    conn.Open();
                    if (!CheckExistTable(conn, "StandardAssembliesTable")) //不存在标准库表
                    {
                        resultStr = "不存在标准库表";
                        return -1;
                    }
                    else
                    {
                        string sql = "SELECT DISTINCT Type, Spec,description FROM StandardAssembliesTable";
                        using (var cmd = new MySqlCommand(sql, conn))
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                string type = reader.GetString("Type");
                                string spec = reader.GetString("Spec");
                                string descri = reader.GetString("description");

                                results.Add((type, spec, descri));
                            }
                        }
                        var grouped = results
                            .GroupBy(r => r.Type)
                            .Select(g => new
                            {
                                Type = g.Key,
                                Specs = g.Select(x => x.Spec).Distinct().ToList()
                            })
                            .ToList();
                    }
                }
            }
            catch (Exception ex)
            {
                resultStr = $"获取数据错误:{ex.Message}";
                return -1;
            }
            return 0;
        }
        // 加载机床模型总库 返回 0 -1 
        public int LoadAssemblyTableAndSpecificationTable(string tableName, out List<OccurrenceSqlModel> occurrenceSqlModels, out string resultInfo)
        {
            occurrenceSqlModels = new List<OccurrenceSqlModel>();
            resultInfo = "";
            try
            {
                using (var conn = new MySqlConnection(DbConfig.ConnectionString))
                {
                    conn.Open();
                    //if (!CheckExistTable(conn, "StandardAssembliesTable")) //不存在标准库总表
                    //{
                    //    resultInfo = "不存在标准库总表";
                    //    return -1;
                    //}
                    //if (!CheckExistTable(conn, tableName)) //不存在标准库表
                    //{
                    //    resultInfo = "不存在标准库表";
                    //    return -1;
                    //}
                    string sql = $"SELECT ID, Parent_ID, Name, Path, Variables FROM `{tableName}`";
                    using (var cmd = new MySqlCommand(sql, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var row = new OccurrenceSqlModel
                            {
                                ID = reader.GetInt64("ID"),
                                OccurrenceName = reader.GetString("Name"),
                            };
                            if (!reader.IsDBNull(reader.GetOrdinal("Parent_ID")))
                                row.ParentID = reader.GetInt64("Parent_ID");

                            if (!reader.IsDBNull(reader.GetOrdinal("Path")))
                                row.OccurrencePath = reader.GetString("Path");

                            if (!reader.IsDBNull(reader.GetOrdinal("Variables")))
                            {
                                var Variables = JsonConvert.DeserializeObject<List<dynamic>>(reader.GetString("variables"));
                                foreach (var item in Variables)
                                {
                                    row.Variables.Add(item);
                                }
                            }
                            occurrenceSqlModels.Add(row);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                resultInfo = $"加载错误:{ex.Message}";
                return -1;
            }

            return 0;
        }

        /// <summary>
        /// 校验是否存在表
        /// </summary>
        /// <param name="conn">数据库连接</param>
        /// <param name="tableName">表名</param>
        /// <returns>结果</returns>
        private bool CheckExistTable(MySqlConnection conn, string tableName)
        {
            try
            {
                string dbName = conn.Database;
                // 1. 检查表是否存在
                string checkTableSql = @"SELECT COUNT(*) 
                                 FROM information_schema.tables 
                                 WHERE table_schema = @db
                                   AND table_name = @table";
                using (var cmdCheck = new MySqlCommand(checkTableSql, conn))
                {
                    cmdCheck.Parameters.AddWithValue("@db", dbName);
                    cmdCheck.Parameters.AddWithValue("@table", tableName);
                    var count = Convert.ToInt32(cmdCheck.ExecuteScalar());
                    if (count != 0)
                    {
                        return true; // 表不存在
                    }
                }
                return false;

            }
            catch
            {
                return false;
            }

        }

        public bool CheckIsKeyVariable(string tableName, string path, string variableName)
        {
            try
            {
                string sql = $@"SELECT JSON_SEARCH(variables, 'one', @varName) IS NOT NULL AS found
                        FROM `{tableName}`
                        WHERE path = @path
                        LIMIT 1";
                using (var conn = new MySqlConnection(DbConfig.ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@varName", variableName);
                        cmd.Parameters.AddWithValue("@path", path);
                        var result = cmd.ExecuteScalar();
                        if (result != null && result != DBNull.Value)
                        {
                            return Convert.ToInt32(result) == 1;
                        }
                    }
                }
            }
            catch
            {
                return false;
            }
            return false;
        }

        /// <summary>
        /// 获取指定表中某字段的所有值
        /// </summary>
        /// <param name="tableName">表名</param>
        /// <param name="fieldName">字段名</param>
        /// <param name="distinct">是否去重</param>
        /// <param name="values">返回的值集合</param>
        /// <param name="resultInfo">返回的信息</param>
        /// <returns>0 成功；-1 错误</returns>
        public int GetFieldValues(string tableName, string fieldName, bool distinct, out List<string> values, out string resultInfo)
        {
            values = new List<string>();
            resultInfo = "";
            try
            {
                using (var conn = new MySqlConnection(DbConfig.ConnectionString))
                {
                    conn.Open();
                    if (!CheckExistTable(conn, tableName))
                    {
                        resultInfo = "表不存在";
                        return -1;
                    }
                    string dbName = conn.Database;
                    string checkColumnSql = @"SELECT COUNT(*) FROM information_schema.columns WHERE table_schema=@db AND table_name=@table AND column_name=@column";
                    using (var cmdCheck = new MySqlCommand(checkColumnSql, conn))
                    {
                        cmdCheck.Parameters.AddWithValue("@db", dbName);
                        cmdCheck.Parameters.AddWithValue("@table", tableName);
                        cmdCheck.Parameters.AddWithValue("@column", fieldName);
                        if (Convert.ToInt32(cmdCheck.ExecuteScalar()) == 0)
                        {
                            resultInfo = "字段不存在";
                            return -1;
                        }
                    }
                    string distinctClause = distinct ? "DISTINCT " : "";
                    string sql = $@"SELECT {distinctClause}`{fieldName}` FROM `{tableName}`";
                    using (var cmd = new MySqlCommand(sql, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var val = reader.IsDBNull(0) ? "" : reader.GetValue(0).ToString();
                            values.Add(val);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                resultInfo = $"获取字段值错误:{ex.Message}";
                return -1;
            }
            return 0;
        }

        /// <summary>
        /// 获取指定表全部数据（按行返回，每行为字段名->值 映射）
        /// </summary>
        /// <param name="tableName">表名</param>
        /// <param name="rows">返回的行集合，每行为 字段->值 的字典</param>
        /// <param name="resultInfo">返回的信息</param>
        /// <returns>0 成功；-1 错误</returns>
        public int GetTableAllData(string tableName, out List<Dictionary<string, string>> rows, out string resultInfo)
        {
            rows = new List<Dictionary<string, string>>();
            resultInfo = "";
            try
            {
                using (var conn = new MySqlConnection(DbConfig.ConnectionString))
                {
                    conn.Open();
                    if (!CheckExistTable(conn, tableName))
                    {
                        resultInfo = $"表不存在：{tableName}";
                        return -1;
                    }

                    var sql = $"SELECT * FROM `{tableName}`";
                    using (var cmd = new MySqlCommand(sql, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var row = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                            for (int i = 0; i < reader.FieldCount; i++)
                            {
                                var fieldName = reader.GetName(i);
                                row[fieldName] = reader.IsDBNull(i) ? string.Empty : reader.GetValue(i).ToString();
                            }
                            rows.Add(row);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                resultInfo = $"获取表数据错误:{ex.Message}";
                return -1;
            }
            return 0;
        }

        /// <summary>
        /// 获取指定表中多个字段的值（按行返回，每行为字段名->值 映射）
        /// </summary>
        /// <param name="tableName">表名</param>
        /// <param name="fieldNames">字段名集合（按顺序）</param>
        /// <param name="distinct">是否对整行去重</param>
        /// <param name="rows">返回的行集合，每行为 字段->值 的字典</param>
        /// <param name="resultInfo">返回的信息</param>
        /// <returns>0 成功；-1 错误</returns>
        public int GetFieldValues(string tableName, IEnumerable<string> fieldNames, bool distinct, out List<Dictionary<string, string>> rows, out string resultInfo)
        {
            rows = new List<Dictionary<string, string>>();
            resultInfo = "";
            try
            {
                if (fieldNames == null || !fieldNames.Any())
                {
                    resultInfo = "字段列表为空";
                    return -1;
                }
                var fieldsList = fieldNames.ToList();
                using (var conn = new MySqlConnection(DbConfig.ConnectionString))
                {
                    conn.Open();
                    if (!CheckExistTable(conn, tableName))
                    {
                        resultInfo = $"{tableName}表不存在";
                        return -1;
                    }
                    string dbName = conn.Database;
                    string checkColumnSql = @"SELECT COUNT(*) FROM information_schema.columns WHERE table_schema=@db AND table_name=@table AND column_name=@column";
                    foreach (var f in fieldsList)
                    {
                        using (var cmdCheck = new MySqlCommand(checkColumnSql, conn))
                        {
                            cmdCheck.Parameters.AddWithValue("@db", dbName);
                            cmdCheck.Parameters.AddWithValue("@table", tableName);
                            cmdCheck.Parameters.AddWithValue("@column", f);
                            if (Convert.ToInt32(cmdCheck.ExecuteScalar()) == 0)
                            {
                                resultInfo = $"字段不存在:{f}";
                                return -1;
                            }
                        }
                    }
                    string distinctClause = distinct ? "DISTINCT " : "";
                    string selectFields = string.Join(", ", fieldsList.Select(f => $"`{f}`"));
                    string sql = $@"SELECT {distinctClause}{selectFields} FROM `{tableName}`";
                    using (var cmd = new MySqlCommand(sql, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var row = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                            for (int i = 0; i < fieldsList.Count; i++)
                            {
                                var val = reader.IsDBNull(i) ? "" : reader.GetValue(i).ToString();
                                row[fieldsList[i]] = val;
                            }
                            rows.Add(row);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                resultInfo = $"获取字段值错误:{ex.Message}";
                return -1;
            }
            return 0;
        }

        /// <summary>
        /// 递归插入节点
        /// </summary>
        /// <param name="conn">sql连接</param>
        /// <param name="tran">事务</param>
        /// <param name="tableName">表名</param>
        /// <param name="node">插入节点</param>
        private void InsertNodeRecursive(MySqlConnection conn, MySqlTransaction tran, string tableName, OccurrenceSqlModel node, string assemblyType, string assemblySpecification)
        {
            string insertSql = $@"
            INSERT INTO `{tableName}` (id, parent_id, name, path, variables, equation) 
            VALUES (@id, @parentId, @name, @path, @variables, @equation)";
            string occurrencePath = $"{assemblyType}_{assemblySpecification}\\{node.OccurrenceName}";
            using (var cmd = new MySqlCommand(insertSql, conn, tran))
            {
                cmd.Parameters.AddWithValue("@id", node.ID);
                cmd.Parameters.AddWithValue("@parentId", node.ParentID);
                cmd.Parameters.AddWithValue("@name", node.OccurrenceName ?? "");
                cmd.Parameters.AddWithValue("@path", occurrencePath ?? "");
                cmd.Parameters.AddWithValue("@variables", JsonConvert.SerializeObject(node.Variables));
                cmd.Parameters.AddWithValue("@equation", (object)node.Equation ?? DBNull.Value);
                cmd.ExecuteNonQuery();
            }
            // 递归插入子节点
            foreach (var child in node.Children)
            {
                InsertNodeRecursive(conn, tran, tableName, child, assemblyType, assemblySpecification);
            }
        }
        /// <summary>
        /// 创建总装表信息
        /// </summary>
        /// <param name="conn">sql连接</param>
        /// <param name="assemblyType">总装类型</param>
        /// <param name="assemblyPath">总装路径</param>
        /// <param name="assemblySpecification">总装规格</param>
        /// <param name="specificationRule">规格规则</param>
        /// <returns></returns>
        private int CreateAllStandardAssembliesTableInfo(MySqlConnection conn, string assemblyType, string assemblyName, string assemblySpecification,
            string specificationRule, out string resultInfo)
        {
            resultInfo = "";
            string assemblyPath = $"{assemblyType}_{assemblySpecification}\\{assemblyName}";
            try
            {
                EnsureTableExists(conn);
            }
            catch (Exception ex)
            {
                resultInfo = $"总表存在错误:{ex.Message}";
                return -1;
            }

            string queryByPath = "SELECT Type, Spec, SpecRule, Path FROM StandardAssembliesTable WHERE Path = @path";
            try
            {

                using (var cmd = new MySqlCommand(queryByPath, conn))
                {

                    cmd.Parameters.AddWithValue("@path", assemblyPath);

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            string dbType = reader.GetString("Type");
                            string dbSpec = reader.GetString("Spec");
                            string dbSpecRule = reader.GetString("SpecRule");
                            string dbPath = reader.GetString("Path");
                            reader.Close();

                            if (dbType == assemblyType && dbSpec == assemblySpecification && dbSpecRule == specificationRule && dbPath == assemblyPath)
                                return 0;
                            else
                            {
                                if (CheckTypeAndSpecDuplicate(conn, assemblyType, assemblySpecification, " AND Path <> @path", assemblyPath)) //类型和规格都相同
                                {
                                    resultInfo = $"该总装类型已经规格存在！";
                                    return -1;
                                }
                                if (CheckTypeAndSpecRuleDuplicate(conn, assemblyType, specificationRule, " AND Path <> @path", assemblyPath)) //类型和规则都相同
                                {
                                    resultInfo = $"{assemblyType}类型中该规则条件已经存在！";
                                    return -1;
                                }
                                UpdateRecord(conn, assemblyType, assemblySpecification, specificationRule, assemblyPath);
                                DeleteTable(conn, $"{dbType}_{dbSpec}");
                            }
                        }
                        else
                        {
                            reader.Close();
                            if (CheckTypeAndSpecDuplicate(conn, assemblyType, assemblySpecification, "", "")) //类型和规格都相同
                            {
                                resultInfo = $"该总装类型已经规格存在！";
                                return -1;
                            }
                            if (CheckTypeAndSpecRuleDuplicate(conn, assemblyType, specificationRule, "", "")) //类型和规则都相同{
                            {
                                resultInfo = $"{assemblyType}类型中该规则条件已经存在！";
                                return -1;
                            }
                            InsertRecord(conn, assemblyType, assemblySpecification, specificationRule, assemblyPath);
                        }
                    }
                }

            }
            catch (Exception ex)
            {
                resultInfo = $"错误:{ex.Message}";
                return -1;
            }
            return 0;
        }
        /// <summary>
        /// 插入新数据
        /// </summary>
        /// <param name="conn"></param>
        /// <param name="type"></param>
        /// <param name="spec"></param>
        /// <param name="specRule"></param>
        /// <param name="path"></param>
        private void InsertRecord(MySqlConnection conn, string type, string spec, string specRule, string path)
        {
            string sql = "INSERT INTO StandardAssembliesTable (Type, Spec, SpecRule, Path) VALUES (@t, @s, @sr, @p)";
            using (var cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@t", type);
                cmd.Parameters.AddWithValue("@s", spec);
                cmd.Parameters.AddWithValue("@sr", specRule);
                cmd.Parameters.AddWithValue("@p", path);
                cmd.ExecuteNonQuery();
            }

        }
        /// <summary>
        /// 删除指定表
        /// </summary>
        /// <param name="conn">sql连接</param>
        /// <param name="tableName">表名</param>
        private void DeleteTable(MySqlConnection conn, string tableName)
        {
            string sql = $"DROP TABLE IF EXISTS `{tableName}`;";

            using (var cmd = new MySqlCommand(sql, conn))
            {
                cmd.ExecuteNonQuery();
            }
        }
        /// <summary>
        /// 更新数据行
        /// </summary>
        /// <param name="conn">sql连接</param>
        /// <param name="type">总装类型</param>
        /// <param name="spec">总装规格</param>
        /// <param name="specRule">规则</param>
        /// <param name="path">总装路径</param>
        private void UpdateRecord(MySqlConnection conn, string type, string spec, string specRule, string path)
        {
            string sql = "UPDATE StandardAssembliesTable SET Type=@t, Spec=@s, SpecRule=@sr WHERE Path=@p";
            using (var cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@t", type);
                cmd.Parameters.AddWithValue("@s", spec);
                cmd.Parameters.AddWithValue("@sr", specRule);
                cmd.Parameters.AddWithValue("@p", path);
                cmd.ExecuteNonQuery();
            }
        }
        /// <summary>
        /// 判断总表是否存在，若是不存在则进行创建
        /// </summary>
        /// <param name="conn"></param>
        private void EnsureTableExists(MySqlConnection conn)
        {
            string createSql = @"
            CREATE TABLE IF NOT EXISTS StandardAssembliesTable (
                Type VARCHAR(255) NOT NULL,
                Spec VARCHAR(255) NOT NULL,
                SpecRule VARCHAR(255) NOT NULL,
                Path VARCHAR(500) NOT NULL UNIQUE
            );";
            using (var cmd = new MySqlCommand(createSql, conn))
            {
                cmd.ExecuteNonQuery();
            }

        }
        /// <summary>
        /// 校验类型和规格是否存在重复
        /// </summary>
        /// <param name="conn">sql连接</param>
        /// <param name="type">类型</param>
        /// <param name="spec">规格</param>
        /// <param name="samePath"></param>
        /// <param name="path"></param>
        /// <returns></returns>
        private bool CheckTypeAndSpecDuplicate(MySqlConnection conn, string type, string spec, string samePath, string path)
        {
            string sql = $"SELECT COUNT(*) FROM StandardAssembliesTable WHERE Type = @type AND Spec = @spec{samePath}";
            using (var cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@type", type);
                cmd.Parameters.AddWithValue("@spec", spec);
                if (!string.IsNullOrEmpty(samePath))
                    cmd.Parameters.AddWithValue("@path", path);
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }

        }

        private bool CheckTypeAndSpecRuleDuplicate(MySqlConnection conn, string type, string specRule, string samePath, string path)
        {
            string sql = $"SELECT COUNT(*) FROM StandardAssembliesTable WHERE Type = @type AND SpecRule = @specRule{samePath}";
            using (var cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@type", type);
                cmd.Parameters.AddWithValue("@specRule", specRule);
                if (!string.IsNullOrEmpty(samePath))
                    cmd.Parameters.AddWithValue("@path", path);
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        /// <summary>
        /// 更新公式列（equation）到数据表
        /// </summary>
        public int UpdateEquations(string tableName, Dictionary<string, string> equations, out string resultInfo)
        {
            resultInfo = "";
            try
            {
                using (var conn = new MySqlConnection(DbConfig.ConnectionString))
                {
                    conn.Open();

                    // 如果 equation 列不存在则添加
                    string checkCol = $@"SELECT COUNT(*) FROM information_schema.COLUMNS
                        WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = @tbl AND COLUMN_NAME = 'equation'";
                    using (var cmd = new MySqlCommand(checkCol, conn))
                    {
                        cmd.Parameters.AddWithValue("@tbl", tableName);
                        if (Convert.ToInt32(cmd.ExecuteScalar()) == 0)
                        {
                            using (var alter = new MySqlCommand($"ALTER TABLE `{tableName}` ADD COLUMN equation TEXT", conn))
                                alter.ExecuteNonQuery();
                        }
                    }

                    // 批量更新
                    using (var tran = conn.BeginTransaction())
                    {
                        try
                        {
                            string updateSql = $"UPDATE `{tableName}` SET equation = @eq WHERE path = @path";
                            foreach (var kv in equations)
                            {
                                using (var cmd = new MySqlCommand(updateSql, conn, tran))
                                {
                                    cmd.Parameters.AddWithValue("@eq", kv.Value);
                                    cmd.Parameters.AddWithValue("@path", kv.Key);
                                    cmd.ExecuteNonQuery();
                                }
                            }
                            tran.Commit();
                        }
                        catch
                        {
                            tran.Rollback();
                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                resultInfo = $"更新公式错误：{ex.Message}";
                return -1;
            }
            return 0;
        }

        /// <summary>
        /// 执行一个或多个SQL语句（批处理）
        /// </summary>
        /// <param name="connectionString">数据库连接字符串</param>
        /// <param name="sqlStatements">要执行的SQL语句列表</param>
        /// <param name="resultInfo">执行结果信息</param>
        /// <returns>0 成功；-1 错误</returns>
        public int ExecuteSql(string connectionString, List<string> sqlStatements, out string resultInfo)
        {
            resultInfo = "";

            if (sqlStatements == null || sqlStatements.Count == 0)
            {
                resultInfo = "SQL语句列表为空";
                return -1;
            }

            try
            {
                using (var conn = new MySqlConnection(connectionString))
                {
                    conn.Open();
                    int totalAffectedRows = 0;

                    using (var tran = conn.BeginTransaction())
                    {
                        try
                        {
                            foreach (var sql in sqlStatements)
                            {
                                if (string.IsNullOrWhiteSpace(sql))
                                    continue;

                                using (var cmd = new MySqlCommand(sql, conn, tran))
                                {
                                    // 判断是否为查询语句（SELECT）
                                    bool isQuery = sql.TrimStart().StartsWith("SELECT", StringComparison.OrdinalIgnoreCase);

                                    if (isQuery)
                                    {
                                        // 如果是查询语句，使用ExecuteReader
                                        using (var reader = cmd.ExecuteReader())
                                        {
                                            // 读取但不处理结果集，只统计行数
                                            int rowCount = 0;
                                            while (reader.Read())
                                            {
                                                rowCount++;
                                            }
                                            totalAffectedRows += rowCount;
                                        }
                                    }
                                    else
                                    {
                                        // 非查询语句执行ExecuteNonQuery
                                        int affectedRows = cmd.ExecuteNonQuery();
                                        totalAffectedRows += affectedRows;
                                    }
                                }
                            }

                            tran.Commit();
                            resultInfo = $"批处理执行成功，共处理 {totalAffectedRows} 行数据";
                            return 0;
                        }
                        catch (Exception ex)
                        {
                            tran.Rollback();
                            throw; // 重新抛出异常，由外层catch处理
                        }
                    }
                }
            }
            catch (MySqlException ex)
            {
                switch (ex.Number)
                {
                    case 0:
                        resultInfo = $"服务器拒绝连接：{ex.Message}";
                        break;
                    case 1042:
                        resultInfo = $"无法解析服务器地址";
                        break;
                    case 1045:
                        resultInfo = $"认证失败：请检查用户名/密码";
                        break;
                    case 1146:
                        resultInfo = $"表不存在：{ex.Message}";
                        break;
                    case 1064:
                        resultInfo = $"SQL语法错误：{ex.Message}";
                        break;
                    default:
                        resultInfo = $"MySQL错误({ex.Number})：{ex.Message}";
                        break;
                }
                return -1;
            }
            catch (TimeoutException)
            {
                resultInfo = "连接超时：请检查网络或服务器状态";
                return -1;
            }
            catch (Exception ex)
            {
                resultInfo = $"系统错误：{ex.GetType().Name} - {ex.Message}";
                return -1;
            }
        }

        /// <summary>
        /// 执行一个或多个SQL语句（批处理），并返回每个SQL语句的执行结果
        /// </summary>
        /// <param name="connectionString">数据库连接字符串</param>
        /// <param name="sqlStatements">要执行的SQL语句列表</param>
        /// <param name="results">每个SQL语句的执行结果（如果是查询语句，返回数据行；如果是非查询语句，返回影响行数）</param>
        /// <param name="resultInfo">执行结果信息</param>
        /// <returns>0 成功；-1 错误</returns>
        public int ExecuteSqlWithResults(string connectionString, List<string> sqlStatements, out List<object> results, out string resultInfo)
        {
            results = new List<object>();
            resultInfo = "";

            if (sqlStatements == null || sqlStatements.Count == 0)
            {
                resultInfo = "SQL语句列表为空";
                return -1;
            }

            try
            {
                using (var conn = new MySqlConnection(connectionString))
                {
                    conn.Open();

                    using (var tran = conn.BeginTransaction())
                    {
                        try
                        {
                            foreach (var sql in sqlStatements)
                            {
                                if (string.IsNullOrWhiteSpace(sql))
                                    continue;

                                using (var cmd = new MySqlCommand(sql, conn, tran))
                                {
                                    // 判断是否为查询语句（SELECT）
                                    bool isQuery = sql.TrimStart().StartsWith("SELECT", StringComparison.OrdinalIgnoreCase);

                                    if (isQuery)
                                    {
                                        // 查询语句：返回数据行
                                        var queryResults = new List<Dictionary<string, object>>();
                                        using (var reader = cmd.ExecuteReader())
                                        {
                                            while (reader.Read())
                                            {
                                                var row = new Dictionary<string, object>();
                                                for (int i = 0; i < reader.FieldCount; i++)
                                                {
                                                    string columnName = reader.GetName(i);
                                                    object value = reader.IsDBNull(i) ? null : reader.GetValue(i);
                                                    row[columnName] = value;
                                                }
                                                queryResults.Add(row);
                                            }
                                        }
                                        results.Add(new { Type = "Query", Data = queryResults, RowCount = queryResults.Count });
                                    }
                                    else
                                    {
                                        // 非查询语句：返回影响行数
                                        int affectedRows = cmd.ExecuteNonQuery();
                                        results.Add(new { Type = "NonQuery", AffectedRows = affectedRows });
                                    }
                                }
                            }

                            tran.Commit();
                            resultInfo = $"批处理执行成功，共执行 {sqlStatements.Count} 条语句";
                            return 0;
                        }
                        catch (Exception ex)
                        {
                            tran.Rollback();
                            throw;
                        }
                    }
                }
            }
            catch (MySqlException ex)
            {
                switch (ex.Number)
                {
                    case 0:
                        resultInfo = $"服务器拒绝连接：{ex.Message}";
                        break;
                    case 1042:
                        resultInfo = $"无法解析服务器地址";
                        break;
                    case 1045:
                        resultInfo = $"认证失败：请检查用户名/密码";
                        break;
                    case 1146:
                        resultInfo = $"表不存在：{ex.Message}";
                        break;
                    case 1064:
                        resultInfo = $"SQL语法错误：{ex.Message}";
                        break;
                    default:
                        resultInfo = $"MySQL错误({ex.Number})：{ex.Message}";
                        break;
                }
                return -1;
            }
            catch (TimeoutException)
            {
                resultInfo = "连接超时：请检查网络或服务器状态";
                return -1;
            }
            catch (Exception ex)
            {
                resultInfo = $"系统错误：{ex.GetType().Name} - {ex.Message}";
                return -1;
            }
        }

    }
}
