using System.Collections.Generic;

namespace MainPage.Algorithms
{
    /// <summary>
    /// 单个误差源
    /// </summary>
    public class ErrorSource
    {
        public string Name { get; set; }          // 误差名称
        public double Weight { get; set; }        // 权重
        public double Sensitivity { get; set; }   // 灵敏度系数
        public double Min { get; set; }            // 最小可达
        public double Max { get; set; }            // 最大允许
    }

    /// <summary>
    /// 分配结果
    /// </summary>
    public class AllocationResult
    {
        public string Name { get; set; }
        public double AllocatedError { get; set; }
    }
}
