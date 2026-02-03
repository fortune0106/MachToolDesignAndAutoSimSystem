using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace VariableEditordll.Models
{
    /// <summary>
    /// 函数基类
    /// </summary>
   public class FunctionBase
    {
       
        /// <summary>
        /// 函数名称
        /// </summary>
        public string FunctionName { get ; set ; }
        /// <summary>
        /// 返回字符串
        /// </summary>
        public string ReturnString { get; set ; }
        /// <summary>
        /// 输入字符串
        /// </summary>
        public string InputString { get; set ; }
        /// <summary>
        /// 输入限制
        /// </summary>
        public bool InputLimit { get; set; }
        /// <summary>
        /// 参数集合
        /// </summary>
        public List<Parameter> Parameters { get; set; }
        /// <summary>
        /// 函数描述
        /// </summary>
        public string Description { get; set ; }
        /// <summary>
        /// 输入描述
        /// </summary>
        public string InputDescription { get; set; }

      
    }
}
