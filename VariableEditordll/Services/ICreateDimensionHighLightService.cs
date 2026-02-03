using SolidEdgeFramework;
using VariableEditordll.Models;

namespace VariableEditordll.Services
{
    /// <summary>
    /// 创建尺寸对象高亮服务接口
    /// </summary>
    interface ICreateDimensionHighLightService
    {
        /// <summary>
        /// 创建尺寸高亮引用
        /// </summary>
        /// <param name="selectedVariable">选择的尺寸变量对象</param>
        /// <param name="lastSelectedDim">上次选择的尺寸</param>
        void CreateDimensionHighLight(VariableModel selectedVariable,ref SolidEdgeFrameworkSupport.Dimension lastSelectedDim);

        /// <summary>
        /// 清除尺寸高亮
        /// </summary>
        /// <param name="assemblyDocument">当前总装文档</param>
        /// <param name="lastSelectedDim">上次选择的尺寸</param>
        void ClearDimensionHighLight(SolidEdgeAssembly.AssemblyDocument assemblyDocument, SolidEdgeFrameworkSupport.Dimension lastSelectedDim);
    }
}