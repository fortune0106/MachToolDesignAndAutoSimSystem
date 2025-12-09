using VariableEditor.Models;

namespace VariableEditor.Services
{
    /// <summary>
    /// 新建规格接口
    /// </summary>
    interface ICreateNewSpecificationService
    {
        /// <summary>
        /// 替换模型新建规格
        /// </summary>
        /// <param name="replacePath">替换模型路径</param>
        /// <param name="oldOccurrence">原有模型</param>
        /// <param name="specificationName">规格名称</param>
        /// <param name="specificationPath">新规格路径</param>
        /// <param name="specificationFormula">规格规则</param>
        bool CreateNewSpectification(string replacePath, OccurrenceModel oldOccurrence, string specificationName, string specificationPath, string specificationFormula);
    }
}