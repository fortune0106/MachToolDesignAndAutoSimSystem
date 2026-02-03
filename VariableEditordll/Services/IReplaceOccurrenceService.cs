using VariableEditordll.Models;

namespace VariableEditordll.Services
{
    /// <summary>
    /// 替换部件服务接口
    /// </summary>
    interface IReplaceOccurrenceService
    {
        /// <summary>
        /// 替换新部件模型
        /// </summary>
        /// <param name="replacePath">替换模型路径</param>
        /// <param name="oldOccurrence">原有部件对象</param>
        /// <returns></returns>
        bool ReplaceNewOccurrence(string replacePath, OccurrenceModel oldOccurrence);
    }
}