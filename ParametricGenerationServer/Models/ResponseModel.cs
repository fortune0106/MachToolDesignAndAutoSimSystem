using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ParametricGenerationServer.Models
{
    /// <summary>
    /// 返回数据
    /// </summary>
    public class ResponseModel
    {
        /// <summary>
        /// 状态
        /// </summary>
        public string Status { get; set; }

        /// <summary>
        /// 生成结果
        /// </summary>
        public string Result { get; set; }

        /// <summary>
        /// 部件集合
        /// </summary>
        public List<OccurrenceModel> Occurrences { get; set; }

        /// <summary>
        /// 生成的总装文件路径
        /// </summary>
        public string TopAssemblyPath { get; set; }
    }
}
