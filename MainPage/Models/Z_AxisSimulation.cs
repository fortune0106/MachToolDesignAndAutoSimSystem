// ZAxisSimulation.cs
using MainPage.Models;
using MonteCarloSimulation;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MainPage.Models
{
    public class Z_AxisSimulation
    {
        private readonly int _numSamples;
        private readonly double[] _zPositions;
        private readonly ErrorModelFunction _errorModel;

        public Z_AxisSimulation(int numSamples = 10000, ErrorModelFunction errorModel = null)
        {
            _numSamples = numSamples;
            // Z轴位置：0 到 1000mm，步长10mm
            _zPositions = Enumerable.Range(0, 101).Select(i => i * 10.0).ToArray();
            _errorModel = errorModel ?? DefaultErrorModel;
        }

        // 默认Z轴误差模型
        private GeometricErrors DefaultErrorModel(double z, double[] tValues, double[] kValues)
        {
            // Z轴误差模型（垂直轴，通常重力影响较大）
            double normalizedZ = z / 1000.0; // 归一化

            return new GeometricErrors
            {
                // 角度误差 (rad) - Z轴通常有较大的俯仰和偏摆
                Ex = (0.0001 * Math.Sin(z * Math.PI / 500) + 0.00005 * normalizedZ) * kValues[0],
                Ey = (0.0003 * normalizedZ + 0.00015 * Math.Cos(z * Math.PI / 250)) * kValues[1], // 俯仰误差较大
                Ez = (0.00025 * Math.Sin(z * Math.PI / 350) + 0.0001 * normalizedZ) * kValues[2],

                // 直线误差 (mm) - Z轴定位精度要求高
                Dx = (0.006 * normalizedZ + 0.003 * Math.Sin(z * Math.PI / 150)) * kValues[3],
                Dy = (0.005 * Math.Cos(z * Math.PI / 120) + 0.002 * normalizedZ) * kValues[4],
                Dz = (0.01 * normalizedZ + 0.004 * Math.Sin(z * Math.PI / 80)) * kValues[5] // Z向定位误差
            };
        }

        public SimulationResult RunSimulation()
        {
            var kValues = new double[_numSamples][];
            var geoErrorsData = new double[_numSamples, _zPositions.Length, 6];

            for (int sample = 0; sample < _numSamples; sample++)
            {
                // Z轴公差标定值 (22个)
                double[] tValues = {
                    0.10,   // t1: 床身高度偏差: ±0.05mm
                    0.03,   // t2: 床身平面度
                    0.02,   // t3: 左导轨高度偏差: ±0.01mm
                    0.015,  // t4: 左导轨平面度
                    0.02,   // t5: 左导轨X向直线度
                    0.02,   // t6: 左导轨Y向直线度
                    0.02,   // t7: 右导轨高度偏差: ±0.01mm
                    0.015,  // t8: 右导轨平面度
                    0.02,   // t9: 右导轨X向直线度
                    0.02,   // t10: 右导轨Y向直线度
                    0.02,   // t11: 右导轨X向平行度
                    0.02,   // t12: 右导轨Y向平行度
                    0.02,   // t13: 滑块PL1高度偏差: ±0.01mm
                    0.01,   // t14: 滑块PL1平面度
                    0.02,   // t15: 滑块PL2高度偏差: ±0.01mm
                    0.01,   // t16: 滑块PL2平面度
                    0.02,   // t17: 滑块PR1高度偏差: ±0.01mm
                    0.01,   // t18: 滑块PR1平面度
                    0.02,   // t19: 滑块PR2高度偏差: ±0.01mm
                    0.01,   // t20: 滑块PR2平面度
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
                // 床身平面度 (k2, k3, k4)
                var flatnessBed = ConstraintFunctions.ConstrainKFlatness();
                currentKValues[1] = flatnessBed.Item1;  // k2
                currentKValues[2] = flatnessBed.Item2;  // k3
                currentKValues[3] = flatnessBed.Item3;  // k4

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
                // 滑块PL1平面度 (k18, k19, k20)
                var flatnessSliderPL1 = ConstraintFunctions.ConstrainKFlatness();
                currentKValues[17] = flatnessSliderPL1.Item1; // k18
                currentKValues[18] = flatnessSliderPL1.Item2; // k19
                currentKValues[19] = flatnessSliderPL1.Item3; // k20

                // 滑块PL2平面度 (k22, k23, k24)
                var flatnessSliderPL2 = ConstraintFunctions.ConstrainKFlatness();
                currentKValues[21] = flatnessSliderPL2.Item1; // k22
                currentKValues[22] = flatnessSliderPL2.Item2; // k23
                currentKValues[23] = flatnessSliderPL2.Item3; // k24

                // 滑块PR1平面度 (k26, k27, k28)
                var flatnessSliderPR1 = ConstraintFunctions.ConstrainKFlatness();
                currentKValues[25] = flatnessSliderPR1.Item1; // k26
                currentKValues[26] = flatnessSliderPR1.Item2; // k27
                currentKValues[27] = flatnessSliderPR1.Item3; // k28

                // 滑块PR2平面度 (k30, k31, k32)
                var flatnessSliderPR2 = ConstraintFunctions.ConstrainKFlatness();
                currentKValues[29] = flatnessSliderPR2.Item1; // k30
                currentKValues[30] = flatnessSliderPR2.Item2; // k31
                currentKValues[31] = flatnessSliderPR2.Item3; // k32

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
                for (int posIdx = 0; posIdx < _zPositions.Length; posIdx++)
                {
                    double zValue = _zPositions[posIdx];
                    var error = _errorModel(zValue, tValues, currentKValues);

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
                Positions = _zPositions,
                KValues = kValues,
                GeoErrorsData = geoErrorsData,
                AxisName = "Z"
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

        // Z轴特有方法：重力补偿分析
        public GravityCompensationAnalysis AnalyzeGravityCompensation(SimulationResult result)
        {
            var analysis = new GravityCompensationAnalysis
            {
                AxisName = result.AxisName,
                Positions = result.Positions
            };

            // 计算每个位置的垂直误差（Dz）与位置的关系
            var verticalErrorsByPosition = new List<double>[result.Positions.Length];
            for (int i = 0; i < result.Positions.Length; i++)
            {
                verticalErrorsByPosition[i] = new List<double>();
            }

            for (int sample = 0; sample < _numSamples; sample++)
            {
                for (int posIdx = 0; posIdx < result.Positions.Length; posIdx++)
                {
                    verticalErrorsByPosition[posIdx].Add(result.GeoErrorsData[sample, posIdx, 5]); // Dz
                }
            }

            // 计算趋势线（线性回归）
            var positions = result.Positions.Select(p => p).ToArray();
            var meanDzByPosition = verticalErrorsByPosition.Select(list => Statistics.Mean(list)).ToArray();

            analysis.GravitySlope = CalculateLinearRegressionSlope(positions, meanDzByPosition);
            analysis.GravityOffset = CalculateLinearRegressionOffset(positions, meanDzByPosition);

            return analysis;
        }

        private double CalculateLinearRegressionSlope(double[] x, double[] y)
        {
            if (x.Length != y.Length || x.Length < 2)
                return 0;

            double sumX = 0, sumY = 0, sumXY = 0, sumX2 = 0;
            int n = x.Length;

            for (int i = 0; i < n; i++)
            {
                sumX += x[i];
                sumY += y[i];
                sumXY += x[i] * y[i];
                sumX2 += x[i] * x[i];
            }

            return (n * sumXY - sumX * sumY) / (n * sumX2 - sumX * sumX);
        }

        private double CalculateLinearRegressionOffset(double[] x, double[] y)
        {
            if (x.Length != y.Length || x.Length < 2)
                return 0;

            double sumX = 0, sumY = 0, sumXY = 0, sumX2 = 0;
            int n = x.Length;

            for (int i = 0; i < n; i++)
            {
                sumX += x[i];
                sumY += y[i];
                sumXY += x[i] * y[i];
                sumX2 += x[i] * x[i];
            }

            double slope = (n * sumXY - sumX * sumY) / (n * sumX2 - sumX * sumX);
            return (sumY - slope * sumX) / n;
        }
    }

    // Z轴重力补偿分析
    public class GravityCompensationAnalysis
    {
        public string AxisName { get; set; }
        public double[] Positions { get; set; }
        public double GravitySlope { get; set; } // 重力引起的误差斜率 (mm/mm)
        public double GravityOffset { get; set; } // 零位误差 (mm)

        public double GetCompensatedError(double position)
        {
            // 计算重力补偿后的误差
            return GravityOffset + GravitySlope * position;
        }
    }
}