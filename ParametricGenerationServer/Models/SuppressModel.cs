using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ParametricGenerationServer.Models
{
    /// <summary>
    /// 抑制对象
    /// </summary>
    public class SuppressModel
    {
        /// <summary>
        /// 抑制部件的父文档
        /// </summary>
        public SolidEdgeFramework.SolidEdgeDocument ParentDocument { get; set; }
        /// <summary>
        /// 抑制部件
        /// </summary>
        public SolidEdgeAssembly.Occurrence suppressOccurrence { get; set; }
    }
}
