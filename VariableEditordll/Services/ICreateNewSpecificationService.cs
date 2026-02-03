using VariableEditordll.Models;

namespace VariableEditordll.Services
{
    /// <summary>
    /// 新建规格接口
    /// </summary>
    interface ICreateNewSpecificationService
    {
        
        /// <summary>
        /// 创新新规格
        /// </summary>
        /// <param name="topDocumentFileName">总装文档名称</param>
        /// <param name="newTopDocumentName">新规格总装文档名称</param>
        /// <returns></returns>
        string CreateNewSpecification( string topDocumentFileName,string newTopDocumentName);


    }
}