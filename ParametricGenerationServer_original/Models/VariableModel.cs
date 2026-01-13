using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ParametricGenerationServer.Models
{
    /// <summary>
    /// 变量对象
    /// </summary>
    public class VariableModel
    {
        /// <summary>
        /// 变量名
        /// </summary>
        public string VariableName { get; set; }
        /// <summary>
        /// 变量值
        /// </summary>
        public string VariableValue { get; set; }
        /// <summary>
        /// 编辑结果
        /// </summary>
        public string EditResult { get; set; }
    }
}
