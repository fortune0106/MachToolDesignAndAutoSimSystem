using System.Collections.Generic;
using VariableEditordll.Models;

namespace VariableEditordll.Services
{
    /// <summary>
    /// 公式解析接口
    /// </summary>
    interface IFormulaAnalysisService
    {
        /// <summary>
        /// 公式解析
        /// </summary>
        /// <param name="_variableModel">变量对象</param>
        /// <param name="isSpecificationCheck">是否为规格校验</param>
        /// <returns>公式中包含的变量名称集合</returns>
        HashSet<string> FormulaAnalysis(string formula);

        /// <summary>
        /// 公式校验
        /// </summary>
        /// <param name="formula">公式</param>
        /// <param name="formulaName">公式名称</param>
        /// <param name="allVariableNames">变量名称集合</param>
        /// <param name="isSpecificationCheck">是否为规格校验</param>
        /// <returns>是否合法</returns>
        bool FormulaCheck(string formula, string formulaName, List<string> allVariableNames ,  out string checkResultStr);
    }
}