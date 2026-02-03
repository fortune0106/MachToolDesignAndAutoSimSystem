using SolidEdgeAssembly;
using SqlHelper.Models;
using System.Collections.Generic;
using VariableEditordll.Models;

namespace VariableEditordll.Services
{
    /// <summary>
    /// 加载所有部件接口服务
    /// </summary>
    interface IAllOccurrencesLoadService
    {
        /// <summary>
        /// 加载所有部件集合
        /// </summary>
        /// <param name="occurrences">部件集合</param>
        /// <param name="rootElement">根元素</param>
        /// <param name="addedOccurrences">已经添加的部件集合</param>
        void LoadOccurrences(Occurrences occurrences, OccurrenceModel rootElement, OccurrenceModel parentElement, 
            List<string> addedOccurrences, OccurrenceSqlModel parentOccurrenceSqlModel, CopyLinkedVariable CopyLinkedVariable, int parentID, ref int id);
    }
}