using System.Collections.Generic;
using VariableEditordll.Models;

namespace VariableEditordll.Services
{
    interface ILoadVariableListService
    {
        /// <summary>
        /// 加载变量表
        /// </summary>
        /// <param name="occurrenceModel">部件模型</param>
        void LoadVariables(OccurrenceModel occurrenceModel);
        /// <summary>
        /// 加载关键变量
        /// </summary>
        /// <param name="variableModels">变量模型集合</param>
        void LoadKeyVariables(IEnumerable<VariableModel> variableModels);
    }
}