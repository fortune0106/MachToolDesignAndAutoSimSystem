using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ParametricGenerationServer.Models
{
    /// <summary>
    /// 部件修改信息模型
    /// </summary>
    public class OccurrenceEditInfoModel
    {
        /// <summary>
        /// 部件对象
        /// </summary>
       public  SolidEdgeAssembly.Occurrence Occurrence;

        /// <summary>
        /// 初始位置矩阵
        /// </summary>
        public Array OldMatrix { get; set; }
        /// <summary>
        /// 修改后的位置矩阵
        /// </summary>
        public Array NewMatrix { get; set; }
        /// <summary>
        /// 是否存在变量编辑
        /// </summary>
        public bool IsExistEdit { get; set; }
    }
}
