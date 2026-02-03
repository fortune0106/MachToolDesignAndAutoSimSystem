namespace VariableEditordll.Services
{
    /// <summary>
    /// 规格规则字符解析服务
    /// </summary>
    interface ISpecificationRuleAnalysisService
    {
        /// <summary>
        /// 解析输入规格规则字符
        /// </summary>
        /// <param name="input">输入字符</param>
        /// <returns>返回解析元组</returns>
        (string left, string op, string right) Parse(string input);
    }
}