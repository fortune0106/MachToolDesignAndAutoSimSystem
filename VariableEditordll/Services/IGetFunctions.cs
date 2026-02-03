using System.Collections.Generic;
using VariableEditordll.Models;

namespace VariableEditordll.Services
{
    interface IGetFunctions
    {
        /// <summary>
        /// 获取所选函数类型下的函数集合
        /// </summary>
        /// <param name="functionType">函数类型</param>
        /// <param name="filePath">配置文件路径</param>
        /// <returns></returns>
        List<FunctionBase> GetFunctions(int functionType, string filePath);
    }
}