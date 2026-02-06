// CAxisSimulation.cs
using MainPage.Models;
using MonteCarloSimulation;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MainPage.Models
{
    public class C_AxisSimulation
    {
        private readonly int _numSamples;
        private readonly double[] _cPositions;
        private readonly ErrorModelFunction _errorModel;

        public C_AxisSimulation(int numSamples = 10000, ErrorModelFunction errorModel = null)
        {
            _numSamples = numSamples;
            // C轴位置：0 到 2π，步长 0.02π
            var positions = new List<double>();
            for (double c = 0; c <= 2 * Math.PI; c += 0.02 * Math.PI)
            {
                positions.Add(c);
            }
            _cPositions = positions.ToArray();
            _errorModel = errorModel ?? DefaultErrorModel;
        }

        private GeometricErrors DefaultErrorModel(double c, double[] tValues, double[] kValues)
        {
            // C轴误差模型
            return new GeometricErrors
            {
                Ex = 0.0008 * Math.Sin(c) * kValues[0],
                Ey = 0.001 * Math.Cos(c) * kValues[1],
                Ez = 0.0003 * c * kValues[2],
                Dx = 0.015 * Math.Sin(c) * kValues[3],
                Dy = 0.012 * Math.Cos(c) * kValues[4],
                Dz = 0.008 * c * kValues[5]
            };
        }

        public SimulationResult RunSimulation()
        {
            var kValues = new double[_numSamples][];
            var geoErrorsData = new double[_numSamples, _cPositions.Length, 6];

            for (int sample = 0; sample < _numSamples; sample++)
            {
                // 公差标定值
                double[] tValues = {
                    0.05,    // t1: 床身高差
                    0.03,    // t2: 床身平面度
                    0.10,    // t3: 转轴安装台高度
                    0.03,    // t4: 转轴安装台平面度
                    0.02,    // t5: 转轴直径
                    0.03,    // t6: 径向跳动
                    0.03,    // t7: 轴向跳动
                    0.015,   // t8: 工件台高度
                    0.02,    // t9: 工件台平面度
                    0.0005   // t10: 转角精度
                };

                // 生成k值 (17个)
                double[] currentKValues = new double[17];

                // 高度公差
                currentKValues[0] = ConstraintFunctions.ConstrainKHeightTolerance();  // k1
                currentKValues[4] = ConstraintFunctions.ConstrainKHeightTolerance();  // k5
                currentKValues[12] = ConstraintFunctions.ConstrainKHeightTolerance(); // k13

                // 直径公差
                currentKValues[8] = ConstraintFunctions.ConstrainKHeightTolerance();  // k9
                currentKValues[9] = ConstraintFunctions.ConstrainKHeightTolerance();  // k10

                // 跳动公差
                currentKValues[10] = ConstraintFunctions.ConstrainKHeightTolerance(); // k11
                currentKValues[11] = ConstraintFunctions.ConstrainKHeightTolerance(); // k12
                currentKValues[16] = ConstraintFunctions.ConstrainKHeightTolerance(); // k17

                // 平面度
                var flatness1 = ConstraintFunctions.ConstrainKFlatness();
                currentKValues[1] = flatness1.Item1;  // k2
                currentKValues[2] = flatness1.Item2;  // k3
                currentKValues[3] = flatness1.Item3;  // k4

                var flatness2 = ConstraintFunctions.ConstrainKFlatness();
                currentKValues[5] = flatness2.Item1;  // k6
                currentKValues[6] = flatness2.Item2;  // k7
                currentKValues[7] = flatness2.Item3;  // k8

                var flatness3 = ConstraintFunctions.ConstrainKFlatness();
                currentKValues[13] = flatness3.Item1; // k14
                currentKValues[14] = flatness3.Item2; // k15
                currentKValues[15] = flatness3.Item3; // k16

                kValues[sample] = currentKValues;

                // 计算每个位置
                for (int posIdx = 0; posIdx < _cPositions.Length; posIdx++)
                {
                    double cValue = _cPositions[posIdx];
                    var error = _errorModel(cValue, tValues, currentKValues);

                    geoErrorsData[sample, posIdx, 0] = error.Ex;
                    geoErrorsData[sample, posIdx, 1] = error.Ey;
                    geoErrorsData[sample, posIdx, 2] = error.Ez;
                    geoErrorsData[sample, posIdx, 3] = error.Dx;
                    geoErrorsData[sample, posIdx, 4] = error.Dy;
                    geoErrorsData[sample, posIdx, 5] = error.Dz;
                }
            }

            return new SimulationResult
            {
                Positions = _cPositions,
                KValues = kValues,
                GeoErrorsData = geoErrorsData,
                AxisName = "C"
            };
        }

        public StatisticalAnalysis AnalyzeStatistics(SimulationResult result)
        {
            var analysis = new StatisticalAnalysis
            {
                AxisName = result.AxisName,
                Positions = result.Positions
            };

            int lastPosIndex = result.Positions.Length - 1;

            // 收集最后一个位置的所有样本数据
            var errorsAtEnd = new List<GeometricErrors>();
            for (int i = 0; i < _numSamples; i++)
            {
                errorsAtEnd.Add(new GeometricErrors
                {
                    Ex = result.GeoErrorsData[i, lastPosIndex, 0],
                    Ey = result.GeoErrorsData[i, lastPosIndex, 1],
                    Ez = result.GeoErrorsData[i, lastPosIndex, 2],
                    Dx = result.GeoErrorsData[i, lastPosIndex, 3],
                    Dy = result.GeoErrorsData[i, lastPosIndex, 4],
                    Dz = result.GeoErrorsData[i, lastPosIndex, 5]
                });
            }

            // 计算统计量
            analysis.MeanErrors = CalculateMeanErrors(errorsAtEnd);
            analysis.StdDevErrors = CalculateStdDevErrors(errorsAtEnd);
            analysis.Histograms = CreateHistograms(errorsAtEnd, 50);

            return analysis;
        }

        private GeometricErrors CalculateMeanErrors(List<GeometricErrors> errors)
        {
            var mean = new GeometricErrors();
            int count = errors.Count;

            foreach (var error in errors)
            {
                mean.Ex += error.Ex;
                mean.Ey += error.Ey;
                mean.Ez += error.Ez;
                mean.Dx += error.Dx;
                mean.Dy += error.Dy;
                mean.Dz += error.Dz;
            }

            mean.Ex /= count;
            mean.Ey /= count;
            mean.Ez /= count;
            mean.Dx /= count;
            mean.Dy /= count;
            mean.Dz /= count;

            return mean;
        }

        private GeometricErrors CalculateStdDevErrors(List<GeometricErrors> errors)
        {
            var mean = CalculateMeanErrors(errors);
            var variance = new GeometricErrors();
            int count = errors.Count;

            foreach (var error in errors)
            {
                variance.Ex += Math.Pow(error.Ex - mean.Ex, 2);
                variance.Ey += Math.Pow(error.Ey - mean.Ey, 2);
                variance.Ez += Math.Pow(error.Ez - mean.Ez, 2);
                variance.Dx += Math.Pow(error.Dx - mean.Dx, 2);
                variance.Dy += Math.Pow(error.Dy - mean.Dy, 2);
                variance.Dz += Math.Pow(error.Dz - mean.Dz, 2);
            }

            return new GeometricErrors
            {
                Ex = Math.Sqrt(variance.Ex / (count - 1)),
                Ey = Math.Sqrt(variance.Ey / (count - 1)),
                Ez = Math.Sqrt(variance.Ez / (count - 1)),
                Dx = Math.Sqrt(variance.Dx / (count - 1)),
                Dy = Math.Sqrt(variance.Dy / (count - 1)),
                Dz = Math.Sqrt(variance.Dz / (count - 1))
            };
        }

        private Dictionary<string, Histogram> CreateHistograms(List<GeometricErrors> errors, int bins)
        {
            var histograms = new Dictionary<string, Histogram>();

            // 为每个误差分量创建直方图
            string[] components = { "Ex", "Ey", "Ez", "Dx", "Dy", "Dz" };

            foreach (var component in components)
            {
                var values = component switch
                {
                    "Ex" => errors.Select(e => e.Ex).ToArray(),
                    "Ey" => errors.Select(e => e.Ey).ToArray(),
                    "Ez" => errors.Select(e => e.Ez).ToArray(),
                    "Dx" => errors.Select(e => e.Dx).ToArray(),
                    "Dy" => errors.Select(e => e.Dy).ToArray(),
                    "Dz" => errors.Select(e => e.Dz).ToArray(),
                    _ => Array.Empty<double>()
                };

                histograms[component] = CreateHistogram(values, bins);
            }

            return histograms;
        }

        private Histogram CreateHistogram(double[] values, int bins)
        {
            if (values.Length == 0)
                return new Histogram();

            double min = values.Min();
            double max = values.Max();
            double binWidth = (max - min) / bins;

            var histogram = new Histogram
            {
                BinEdges = new double[bins + 1],
                Counts = new int[bins],
                Probabilities = new double[bins]
            };

            // 设置bin边界
            for (int i = 0; i <= bins; i++)
            {
                histogram.BinEdges[i] = min + i * binWidth;
            }

            // 统计每个bin的数量
            foreach (var value in values)
            {
                int binIndex = (int)Math.Floor((value - min) / binWidth);
                binIndex = Math.Min(Math.Max(binIndex, 0), bins - 1);
                histogram.Counts[binIndex]++;
            }

            // 计算概率
            for (int i = 0; i < bins; i++)
            {
                histogram.Probabilities[i] = (double)histogram.Counts[i] / values.Length;
            }

            return histogram;
        }
    }

    public class StatisticalAnalysis
    {
        public string AxisName { get; set; }
        public double[] Positions { get; set; }
        public GeometricErrors MeanErrors { get; set; }
        public GeometricErrors StdDevErrors { get; set; }
        public Dictionary<string, Histogram> Histograms { get; set; }
    }

    public class Histogram
    {
        public double[] BinEdges { get; set; }
        public int[] Counts { get; set; }
        public double[] Probabilities { get; set; }
    }
}