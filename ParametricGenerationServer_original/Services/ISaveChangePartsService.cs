using ParametricGenerationServer.Models;
using SolidEdgeAssembly;
using System.Collections.Generic;

namespace ParametricGenerationServer.Services
{
    public interface ISaveChangePartsService
    {
        /// <summary>
        /// 保存修改部件模型
        /// </summary>
        /// <param name="topAssemblyDocument">总装文档</param>
        /// <param name="savePath">保存路径</param>
        /// <param name="suppressModels">抑制模型集合</param>
        /// <param name="resultInfo">保存结果</param>
        int SaveChangeParts(AssemblyDocument topAssemblyDocument, string savePath, List<SuppressModel> suppressModels,out string resultInfo);

        /// <summary>
        /// 保存修改模型JSon
        /// </summary>
        /// <param name="changeParts">改变的部件集合</param>
        /// <param name="savePath">保存路径</param>
        /// <param name="resultInfo"></param>
        public int SaveChangePartsJson(List<string> changeParts, string savePath, out string resultInfo);
    }
}