using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace ParametricGenerationServer.Models
{
    /// <summary>
    /// 请求数据
    /// </summary>
    public class RequestModel
    {

        /// <summary>
        /// 标准总装路径
        /// </summary>
        public string StandardAssemblyPath { get; set; }

        /// <summary>
        /// 总装类型
        /// </summary>
        public string Type { get; set; }

        /// <summary>
        /// 请求模式（如 model / Simple）
        /// </summary>
        [JsonProperty("form")]
        public string form { get; set; }
        /// <summary>
        /// 总装规格
        /// </summary>
        public string Spec { get; set; }
        /// <summary>
        /// 部件集合
        /// </summary>
        public List<OccurrenceModel> Occurrences { get; set; }

        /// <summary>
        /// 尺寸变化零件名称集合
        /// </summary>
        public List<string> SizeChangeParts { get; set; }

        /// <summary>
        /// 可选的修改标识或参数
        /// </summary>
        public string Modify { get; set; }
    }
}
