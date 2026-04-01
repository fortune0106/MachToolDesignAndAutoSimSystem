using SqlHelper.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SqlHelper.Services
{
    /// <summary>
    /// 数据库接口
    /// </summary>
    public interface IDatabase
    {
        /// <summary>
        /// 数据库连接校验
        /// </summary>
        /// <param name="connString">连接字符串</param>
        /// <param name="result">校验结果</param>
        /// <returns></returns>
        bool SqlConnectCheck(string connString, out string result);

        /// <summary>
        /// 测试连接数据库（使用默认连接字符串）
        /// </summary>
        /// <param name="result">校验结果</param>
        /// <returns></returns>
        bool SqlConnectCheck(out string result);

        /// <summary>
        /// 判断是否为关键变量
        /// </summary>
        /// <param name="tableName">数据表名</param>
        /// <param name="path">部件路径</param>
        /// <param name="variableName">变量名称</param>
        /// <returns></returns>
        bool CheckIsKeyVariable(string tableName, string path, string variableName);

        /// <summary>
        /// 创建总表
        /// </summary>
        /// <param name="root">部件根节点对象</param>
        /// <param name="assemblyType">总装类型</param>
        /// <param name="assemblySpecification">总装规格</param>
        /// <param name="specificationRule">总装规则</param>
        /// <param name="resultInfo">创建结果信息</param>
        /// <returns></returns>
        int CreateAssemblyTable(OccurrenceSqlModel root, string assemblyType, string assemblySpecification, string specificationRule,out string resultInfo);

        /// <summary>
        /// 获取总表信息
        /// </summary>
        /// <param name="assemblyPath">总装模型路径</param>
        /// <param name="type">模型类型</param>
        /// <param name="spec">规格</param>
        /// <param name="rule">规则</param>
        bool GetStandardAssemblyInfo(string assemblyPath, out string type, out string spec, out string rule);

        /// <summary>
        /// 获取总装类型和规格集合
        /// </summary>
        /// <param name="results">类型和规格集合</param>
        /// <param name="resultStr">结果</param>
        /// <returns></returns>
        int GetAssemblyTypesAndSpecifications(out List<(string Type, string Spec,string description)> results, out string resultStr);

        /// <summary>
        /// 加载总装表和规格表
        /// </summary>
        /// <param name="tableName">表名</param>
        /// <param name="occurrenceSqlModels">部件对象信息集合</param>
        /// <param name="resultInfo">加载结果</param>
        /// <returns></returns>
         int LoadAssemblyTableAndSpecificationTable(string tableName, out List<OccurrenceSqlModel> occurrenceSqlModels, out string resultInfo);

        /// <summary>
        /// 获取指定表中某字段的所有值
        /// </summary>
        /// <param name="tableName">表名</param>
        /// <param name="fieldName">字段名</param>
        /// <param name="distinct">是否去重</param>
        /// <param name="values">返回的值集合</param>
        /// <param name="resultInfo">返回的信息</param>
        /// <returns>0 成功；-1 错误</returns>
        int GetFieldValues(string tableName, string fieldName, bool distinct, out List<string> values, out string resultInfo);

        /// <summary>
        /// 获取指定表中多个字段的值（按行返回，每行为字段名->值 映射）
        /// </summary>
        /// <param name="tableName">表名</param>
        /// <param name="fieldNames">字段名集合（按顺序）</param>
        /// <param name="distinct">是否对整行去重</param>
        /// <param name="rows">返回的行集合，每行为 字段->值 的字典</param>
        /// <param name="resultInfo">返回的信息</param>
        /// <returns>0 成功；-1 错误</returns>
        int GetFieldValues(string tableName, IEnumerable<string> fieldNames, bool distinct, out List<Dictionary<string, string>> rows, out string resultInfo);

        /// <summary>
        /// 更新公式列（equation）到数据表
        /// </summary>
        /// <param name="tableName">数据表名（类型_规格）</param>
        /// <param name="equations">部件路径 → 公式文本 的映射</param>
        /// <param name="resultInfo">执行结果信息</param>
        /// <returns>0 成功；-1 错误</returns>
        int UpdateEquations(string tableName, Dictionary<string, string> equations, out string resultInfo);

        int ExecuteSql(string connectionString, List<string> sqlStatements, out string resultInfo);
        int ExecuteSqlWithResults(string connectionString, List<string> sqlStatements, out List<object> results, out string resultInfo);

        /// <summary>
        /// 获取指定表全部数据（按行返回，每行为字段名->值 映射）
        /// </summary>
        /// <param name="tableName">表名</param>
        /// <param name="rows">返回的行集合，每行为 字段->值 的字典</param>
        /// <param name="resultInfo">返回的信息</param>
        /// <returns>0 成功；-1 错误</returns>
        public int GetTableAllData(string tableName, out List<Dictionary<string, string>> rows, out string resultInfo);

    }
}