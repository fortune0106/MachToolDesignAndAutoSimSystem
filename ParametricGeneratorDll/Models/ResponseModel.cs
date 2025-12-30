using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ParametricGeneratorDll.Models
{
    /// <summary>
    /// 返回对象
    /// </summary>
    public class ResponseModel
    {
        /// <summary>
        /// 返回状态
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
    }
}
