using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AdvancedWpfTreeGrid;

namespace VariableEditordll.Models
{
    /// <summary>
    /// 变量类型模型
    /// </summary>
    class VariableTypeModel : TreeGridNode
    {
        /// <summary>
        /// 变量类型对象
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// 公式、范围只读
        /// </summary>
        public bool FormalAndRangeReadOnly { get; } = true;
        /// <summary>
        /// 该行只读
        /// </summary>
        public bool IsReadOnly { get; } = true;
    }
}
