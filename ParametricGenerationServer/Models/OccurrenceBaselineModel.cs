using System;

namespace ParametricGenerationServer.Models
{
    /// <summary>
    /// 部件基线数据模型（纯数据，无COM对象引用）
    /// </summary>
    public class OccurrenceBaselineModel
    {
        /// <summary>
        /// 部件文件名
        /// </summary>
        public string OccurrenceFileName { get; set; }

        /// <summary>
        /// 部件名称
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// 部件ID
        /// </summary>
        public int OccurrenceID { get; set; }

        /// <summary>
        /// 初始位置矩阵
        /// </summary>
        public double[] OldMatrix { get; set; }

        /// <summary>
        /// 是否为子装配
        /// </summary>
        public bool IsSubassembly { get; set; }
    }
}
