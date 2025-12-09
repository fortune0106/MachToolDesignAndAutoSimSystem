using VariableEditor.Models;

namespace VariableEditor.Services
{
    interface IWriteToVariableService
    {
        /// <summary>
        /// 编辑变量
        /// </summary>
        /// <param name="variableModel">变量表对象</param>
        void EditVariable(VariableModel variableModel);
    }
}