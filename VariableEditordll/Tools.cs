using System.Collections.Generic;
using System.Linq;
using VariableEditordll.Models;
using AdvancedWpfTreeGrid;
using System;

namespace VariableEditordll
{
    //工具类
    public static class Tools
    {
        /// <summary>
        /// 获取所有的变量表对象
        /// </summary>
        /// <param name="collection"></param>
        /// <returns></returns>
        public static IEnumerable<VariableModel> GetAllVariables(IEnumerable<TreeGridNode> collection)
        {
            return collection.SelectMany(item =>
            {
                if (item is VariableModel varItem)
                {
                    return new[] { varItem };
                }
                else if (item is OccurrenceModel occItem)
                {
                    return GetAllVariables(occItem.ChildNodes);
                }
                else
                {
                    VariableTypeModel varTypeItem = item as VariableTypeModel;
                    return GetAllVariables(varTypeItem.ChildNodes);
                }
            });
        }

     
    }
}
