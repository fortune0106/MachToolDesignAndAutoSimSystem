using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace VariableEditordll.Models
{
    /// <summary>
    /// 函数变量对象
    /// </summary>
   public class Parameter
    {
    
        /// <summary>
        /// 参数名称
        /// </summary>
        public string Name { get ; set; }
        /// <summary>
        /// 参数值
        /// </summary>
        public string Value { get; set; }
        /// <summary>
        /// 参数类型
        /// </summary>
        public string ParameterType { get; set; }
    }
}
