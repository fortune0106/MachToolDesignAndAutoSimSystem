// GearErrorAnalysisModel.cs
using System;

namespace MainPage.Models
{

    public class ErrorAnalysisResult
    {
        public double[,] PositionErrors { get; set; } // 位置误差矩阵
        public double[,] AngleErrors { get; set; } // 角度误差矩阵
        public double[,] TotalErrors { get; set; } // 总误差矩阵
        public double MaxError { get; set; }
        public double MinError { get; set; }
        public double AverageError { get; set; }
        public bool IsForwardMode { get; set; }
        public string AnalysisSummary { get; set; }
    }
}