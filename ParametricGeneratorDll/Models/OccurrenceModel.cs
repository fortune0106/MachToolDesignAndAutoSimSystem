using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ParametricGeneratorDll.Models
{
    public class OccurrenceModel
    {
        /// <summary>
        /// 部件路径
        /// </summary>
        public string Path { get; set; }
        /// <summary>
        /// 部件变量集合
        /// </summary>
        public List<VariableModel> Variables { get; set; }
    }
}
