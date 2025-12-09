using ParametricGenerationServer.Models;
using System.Collections.Generic;

namespace ParametricGenerationServer.Services
{
    /// <summary>
    /// 创建总装模型服务
    /// </summary>
    public interface ICreateAssemblyService
    {
        /// <summary>
        /// 创建总装模型
        /// </summary>
        /// <param name="occurrenceModels">存在修改变量的部件对象集合</param>
        /// <param name="standardAssemblyPath">标准总装文件路径</param>
        /// <param name="savePath">总装文件保存路径</param>
        /// <param name="resultInfo">创建结果信息</param>
        /// <returns></returns>
        int CreateAssemblyModel(List<OccurrenceModel> occurrenceModels, string standardAssemblyPath, string savePath, out string resultInfo);
    }
}