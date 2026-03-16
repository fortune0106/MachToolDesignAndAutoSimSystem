using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MainPage.Models
{
    // OptimizationResultData.cs
    public class OptimizationResultData
    {
        public int SolutionIndex { get; set; }
        public double ComprehensiveEvaluation { get; set; }
        public double[] Weights { get; set; }
        public double[] PrecisionCost { get; set; }
        public double[] Tolerances { get; set; }
        public double[][] ParetoFront { get; set; }
        public int ParetoCount => ParetoFront?.Length ?? 0;
        public WeightParameters UserWeights { get; set; }

        public string ToExportString()
        {
            var sb = new StringBuilder();
            sb.AppendLine("===== 逆向分配优化结果 =====");
            sb.AppendLine($"导出时间: {DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")}");
            sb.AppendLine();

            sb.AppendLine("【基础信息】");
            sb.AppendLine($"最优方案索引: {SolutionIndex + 1}");
            sb.AppendLine($"综合评价值: {ComprehensiveEvaluation.ToString("F4")}");
            sb.AppendLine();

            sb.AppendLine("【权重组合】");
            sb.AppendLine($"位置精度权重: {Weights[0].ToString("F4")}");
            sb.AppendLine($"角度精度权重: {Weights[1].ToString("F4")}");
            sb.AppendLine($"成本权重: {Weights[2].ToString("F4")}");
            sb.AppendLine();

            sb.AppendLine("【目标函数值】");
            sb.AppendLine($"位置精度: {PrecisionCost[0].ToString("F6")}");
            sb.AppendLine($"角度精度: {PrecisionCost[1].ToString("F6")}");
            sb.AppendLine($"成本: {PrecisionCost[2].ToString("F6")}");

            return sb.ToString();
        }
    }
}
