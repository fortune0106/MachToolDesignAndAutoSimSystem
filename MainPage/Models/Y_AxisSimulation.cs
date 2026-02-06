// YAxisSimulation.cs
using MainPage.Models;
using MonteCarloSimulation;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MainPage.Models
{
    public class Y_AxisSimulation
    {
        private readonly int _numSamples;
        private readonly double[] _yPositions;
        private readonly ErrorModelFunction _errorModel;

        public Y_AxisSimulation(int numSamples = 10000, ErrorModelFunction errorModel = null)
        {
            _numSamples = numSamples;
            // Y轴位置：0 到 800mm，步长10mm
            _yPositions = Enumerable.Range(0, 81).Select(i => i * 10.0).ToArray();
            _errorModel = errorModel ?? DefaultErrorModel;
        }

        // 默认Y轴误差模型
        private GeometricErrors DefaultErrorModel(double y, double[] tValues, double[] kValues)
        {
            // Y轴误差模型（根据实际情况调整）
            // 这里使用与X轴类似但参数不同的模型
            double normalizedY = y / 800.0; // 归一化

            return new GeometricErrors
            {
                // 角度误差 (rad)
                Ex = (0.00015 * Math.Sin(y * Math.PI / 400) + 0.00005 * normalizedY) * kValues[0],
                Ey = (0.00025 * normalizedY + 0.0001 * Math.Cos(y * Math.PI / 200)) * kValues[1],
                Ez = (0.0002 * Math.Sin(y * Math.PI / 300) + 0.00005 * normalizedY) * kValues[2],

                // 直线误差 (mm)
                Dx = (0.008 * normalizedY + 0.004 * Math.Sin(y * Math.PI / 200)) * kValues[3],
                Dy = (0.015 * normalizedY + 0.006 * Math.Cos(y * Math.PI / 150)) * kValues[4], // Y向定位误差
                Dz = (0.006 * Math.Sin(y * Math.PI / 100) + 0.003 * normalizedY) * kValues[5]
            };
        }

        public SimulationResult RunSimulation()
        {
            var kValues = new double[_numSamples][];
            var geoErrorsData = new double[_numSamples, _yPositions.Length, 6];

            for (int sample = 0; sample < _numSamples; sample++)
            {
                // Y轴公差标定值 (22个)
                double[] tValues = {
                    0.10,   // t1: 立柱导轨安装面高度偏差: ±0.05mm
                    0.03,   // t2: 立柱导轨安装面平面度
                    0.02,   // t3: 左导轨高度偏差: ±0.01mm
                    0.015,  // t4: 左导轨平面度
                    0.02,   // t5: 左导轨X向直线度
                    0.02,   // t6: 左导轨Z向直线度
                    0.02,   // t7: 右导轨高度偏差: ±0.01mm
                    0.015,  // t8: 右导轨平面度
                    0.02,   // t9: 右导轨X向直线度
                    0.02,   // t10: 右导轨Z向直线度
                    0.02,   // t11: 右导轨X向平行度
                    0.02,   // t12: 右导轨Z向平行度
                    0.02,   // t13: 滑块L1高度偏差: ±0.01mm
                    0.01,   // t14: 滑块L1平面度
                    0.02,   // t15: 滑块L2高度偏差: ±0.01mm
                    0.01,   // t16: 滑块L2平面度
                    0.02,   // t17: 滑块R1高度偏差: ±0.01mm
                    0.01,   // t18: 滑块R1平面度
                    0.02,   // t19: 滑块R2高度偏差: ±0.01mm
                    0.01,   // t20: 滑块R2平面度
                    0.016,  // t21: 丝杠移动量误差
                    0.008   // t22: 丝杠变动误差
                };

                // 生成k值 (33个)
                double[] currentKValues = new double[33];

                // 高度公差比例因子 (7个)
                currentKValues[0] = ConstraintFunctions.ConstrainKHeightTolerance();  // k1
                currentKValues[4] = ConstraintFunctions.ConstrainKHeightTolerance();  // k5
                currentKValues[8] = ConstraintFunctions.ConstrainKHeightTolerance();  // k9
                currentKValues[16] = ConstraintFunctions.ConstrainKHeightTolerance(); // k17
                currentKValues[20] = ConstraintFunctions.ConstrainKHeightTolerance(); // k21
                currentKValues[24] = ConstraintFunctions.ConstrainKHeightTolerance(); // k25
                currentKValues[28] = ConstraintFunctions.ConstrainKHeightTolerance(); // k29

                // 平面度公差比例因子
                // 立柱导轨安装面平面度 (k2, k3, k4)
                var flatnessColumn = ConstraintFunctions.ConstrainKFlatness();
                currentKValues[1] = flatnessColumn.Item1;  // k2
                currentKValues[2] = flatnessColumn.Item2;  // k3
                currentKValues[3] = flatnessColumn.Item3;  // k4

                // 左导轨平面度 (k6, k7, k8)
                var flatnessLeftRail = ConstraintFunctions.ConstrainKFlatness();
                currentKValues[5] = flatnessLeftRail.Item1;  // k6
                currentKValues[6] = flatnessLeftRail.Item2;  // k7
                currentKValues[7] = flatnessLeftRail.Item3;  // k8

                // 右导轨平面度 (k10, k11, k12)
                var flatnessRightRail = ConstraintFunctions.ConstrainKFlatness();
                currentKValues[9] = flatnessRightRail.Item1;  // k10
                currentKValues[10] = flatnessRightRail.Item2; // k11
                currentKValues[11] = flatnessRightRail.Item3; // k12

                // 滑块平面度
                // 滑块L1平面度 (k18, k19, k20)
                var flatnessSliderL1 = ConstraintFunctions.ConstrainKFlatness();
                currentKValues[17] = flatnessSliderL1.Item1; // k18
                currentKValues[18] = flatnessSliderL1.Item2; // k19
                currentKValues[19] = flatnessSliderL1.Item3; // k20

                // 滑块L2平面度 (k22, k23, k24)
                var flatnessSliderL2 = ConstraintFunctions.ConstrainKFlatness();
                currentKValues[21] = flatnessSliderL2.Item1; // k22
                currentKValues[22] = flatnessSliderL2.Item2; // k23
                currentKValues[23] = flatnessSliderL2.Item3; // k24

                // 滑块R1平面度 (k26, k27, k28)
                var flatnessSliderR1 = ConstraintFunctions.ConstrainKFlatness();
                currentKValues[25] = flatnessSliderR1.Item1; // k26
                currentKValues[26] = flatnessSliderR1.Item2; // k27
                currentKValues[27] = flatnessSliderR1.Item3; // k28

                // 滑块R2平面度 (k30, k31, k32)
                var flatnessSliderR2 = ConstraintFunctions.ConstrainKFlatness();
                currentKValues[29] = flatnessSliderR2.Item1; // k30
                currentKValues[30] = flatnessSliderR2.Item2; // k31
                currentKValues[31] = flatnessSliderR2.Item3; // k32

                // 平行度公差比例因子
                // 左导轨直线度 (k13, k14)
                var parallelismLeft = ConstraintFunctions.ConstrainKParallelism();
                currentKValues[12] = parallelismLeft.Item1; // k13
                currentKValues[13] = parallelismLeft.Item2; // k14

                // 右导轨直线度 (k15, k16)
                var parallelismRight = ConstraintFunctions.ConstrainKParallelism();
                currentKValues[14] = parallelismRight.Item1; // k15
                currentKValues[15] = parallelismRight.Item2; // k16

                // 丝杠误差比例因子 (k33)
                currentKValues[32] = ConstraintFunctions.ConstrainKScrewballTolerance(); // k33

                kValues[sample] = currentKValues;

                // 计算每个位置的误差
                for (int posIdx = 0; posIdx < _yPositions.Length; posIdx++)
                {
                    double yValue = _yPositions[posIdx];
                    var error = _errorModel(yValue, tValues, currentKValues);

                    // 存储到三维数组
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
                Positions = _yPositions,
                KValues = kValues,
                GeoErrorsData = geoErrorsData,
                AxisName = "Y"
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

            if (count == 0) return mean;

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

            if (count <= 1) return new GeometricErrors();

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

            if (errors.Count == 0) return histograms;

            // 为每个误差分量创建直方图
            var exValues = errors.Select(e => e.Ex).ToArray();
            var eyValues = errors.Select(e => e.Ey).ToArray();
            var ezValues = errors.Select(e => e.Ez).ToArray();
            var dxValues = errors.Select(e => e.Dx).ToArray();
            var dyValues = errors.Select(e => e.Dy).ToArray();
            var dzValues = errors.Select(e => e.Dz).ToArray();

            histograms["Ex"] = CreateHistogram(exValues, bins);
            histograms["Ey"] = CreateHistogram(eyValues, bins);
            histograms["Ez"] = CreateHistogram(ezValues, bins);
            histograms["Dx"] = CreateHistogram(dxValues, bins);
            histograms["Dy"] = CreateHistogram(dyValues, bins);
            histograms["Dz"] = CreateHistogram(dzValues, bins);

            return histograms;
        }

        private Histogram CreateHistogram(double[] values, int bins)
        {
            if (values.Length == 0)
                return new Histogram();

            double min = values.Min();
            double max = values.Max();

            // 避免max == min的情况
            if (Math.Abs(max - min) < 1e-10)
            {
                max = min + 1e-10;
            }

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

        public ErrorBandAnalysis CalculateErrorBands(SimulationResult result)
        {
            var analysis = new ErrorBandAnalysis
            {
                AxisName = result.AxisName,
                Positions = result.Positions,
                MeanValues = new GeometricErrors[result.Positions.Length],
                StdDevValues = new GeometricErrors[result.Positions.Length]
            };

            for (int posIdx = 0; posIdx < result.Positions.Length; posIdx++)
            {
                // 收集该位置的所有样本数据
                var exList = new List<double>();
                var eyList = new List<double>();
                var ezList = new List<double>();
                var dxList = new List<double>();
                var dyList = new List<double>();
                var dzList = new List<double>();

                for (int sample = 0; sample < _numSamples; sample++)
                {
                    exList.Add(result.GeoErrorsData[sample, posIdx, 0]);
                    eyList.Add(result.GeoErrorsData[sample, posIdx, 1]);
                    ezList.Add(result.GeoErrorsData[sample, posIdx, 2]);
                    dxList.Add(result.GeoErrorsData[sample, posIdx, 3]);
                    dyList.Add(result.GeoErrorsData[sample, posIdx, 4]);
                    dzList.Add(result.GeoErrorsData[sample, posIdx, 5]);
                }

                analysis.MeanValues[posIdx] = new GeometricErrors
                {
                    Ex = Statistics.Mean(exList),
                    Ey = Statistics.Mean(eyList),
                    Ez = Statistics.Mean(ezList),
                    Dx = Statistics.Mean(dxList),
                    Dy = Statistics.Mean(dyList),
                    Dz = Statistics.Mean(dzList)
                };

                analysis.StdDevValues[posIdx] = new GeometricErrors
                {
                    Ex = Statistics.StdDev(exList),
                    Ey = Statistics.StdDev(eyList),
                    Ez = Statistics.StdDev(ezList),
                    Dx = Statistics.StdDev(dxList),
                    Dy = Statistics.StdDev(dyList),
                    Dz = Statistics.StdDev(dzList)
                };
            }

            return analysis;
        }
    }
}