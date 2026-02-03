using SolidEdgeFramework;

namespace VariableEditordll.Services
{
    /// <summary>
    /// 属性出来接口服务
    /// </summary>
    interface IPropertyHandlerService
    {
        /// <summary>
        /// 获取属性值
        /// </summary>
        /// <param name="document">模型文档</param>
        /// <param name="propertyName">属性名称</param>
        /// <returns>属性值</returns>
        string GetPropertyValue(dynamic document, string propertyName);
        /// <summary>
        /// 设置属性值
        /// </summary>
        /// <param name="document">模型文档</param>
        /// <param name="propertyName">属性名</param>
        /// <param name="propertyValue">属性值</param>
        void SetPropertyValue(dynamic document, string propertyName, string propertyValue);
    }
}