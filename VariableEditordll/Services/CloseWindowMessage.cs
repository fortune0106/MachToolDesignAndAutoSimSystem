using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace VariableEditordll.Services
{
    /// <summary>
    /// 关闭窗口信息
    /// </summary>
    class CloseWindowMessage
    {
        /// <summary>
        /// 窗口ID
        /// </summary>
        public Guid WindowId { get; }
        public CloseWindowMessage(Guid id)
        {
            WindowId = id;
        }
    }
}
