using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace VariableEditordll.Models
{
    /// <summary>
    /// 范围限制开闭区间类型
    /// </summary>
    enum IntervalType
    {
        OpenOpen = 5,    // ()
        OpenClosed = 13,  // (]
        OpenInfinite = 1,   //(
        InfiniteOpen = 4,   // )
        ClosedOpen = 7,  // [)
        ClosedClosed = 15,// []
        CloseInfinite = 3, //[
        InfiniteClose = 12, // ]
        Invalid =-1       //无效的
    }
}
