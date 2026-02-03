namespace VariableEditordll.Services
{
    /// <summary>
    /// 范围限制分析接口
    /// </summary>
    interface IRangeLimitAnalysisService
    {
        /// <summary>
        /// 分析离散值限制是否有效
        /// </summary>
        /// <param name="input">输入值</param>
        /// <param name="unint">单位</param>
        /// <returns>是否有效</returns>
        bool AnalysisDiscreteLimit(string input, string unint);
        /// <summary>
        /// 范围限制分析
        /// </summary>
        /// <param name="input">输入值</param>
        /// <param name="unint">单位</param>
        /// <returns>是否有效</returns>
        bool AnalysisRangeLimit(string input, string unint);
    }
}