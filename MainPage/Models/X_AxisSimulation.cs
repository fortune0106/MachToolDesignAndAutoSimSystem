// XAxisSimulation.cs
using MainPage.Models;
using MonteCarloSimulation;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MainPage.Models
{
    public class X_AxisSimulation
    {
        private readonly int _numSamples;
        private readonly double[] _xPositions;
        private readonly ErrorModelFunction _errorModel;

        public X_AxisSimulation(int numSamples = 10000, ErrorModelFunction errorModel = null)
        {
            _numSamples = numSamples;
            // X轴位置：0 到 1000mm，步长20mm
            _xPositions = Enumerable.Range(0, 51).Select(i => i * 20.0).ToArray();
            _errorModel = errorModel ?? DefaultErrorModel;
        }

        private GeometricErrors DefaultErrorModel(double x, double[] tValues, double[] kValues)
        {
            // X轴误差模型（直线轴）
            return new GeometricErrors
            {
                Ex = 0.0002 * Math.Sin(x / 100) * kValues[0],
                Ey = 0.0003 * (x / 1000) * kValues[1],
                Ez = 0.0001 * Math.Cos(x / 200) * kValues[2],
                Dx = 0.02 * (x / 1000) * kValues[3],  // 定位误差
                Dy = 0.015 * Math.Sin(x / 500) * kValues[4],  // 水平直线度
                Dz = 0.01 * Math.Cos(x / 300) * kValues[5]   // 垂直直线度
            };
        }

        public SimulationResult RunSimulation()
        {
            var kValues = new double[_numSamples][];
            var geoErrorsData = new double[_numSamples, _xPositions.Length, 6];

            for (int sample = 0; sample < _numSamples; sample++)
            {
                // 公差标定值 (23个)
                double[] tValues = {
                    0.01,   // t1: 床身高差
                    0.03,   // t2: 床身平面度
                    0.016,  // t3: 左导轨高度
                    0.015,  // t4: 左导轨平面度
                    0.008,  // t5: 左导轨Y向直线度
                    0.003,  // t6: 左导轨Z向直线度
                    0.016,  // t7: 右导轨高度
                    0.015,  // t8: 右导轨平面度
                    0.008,  // t9: 右导轨Y向直线度
                    0.003,  // t10: 右导轨Z向直线度
                    0.008,  // t11: Y向平行度
                    0.008,  // t12: Z向平行度
                    0.016,  // t13: 滑块L1高度
                    0.01,   // t14: 滑块L1平面度
                    0.016,  // t15: 滑块L2高度
                    0.01,   // t16: 滑块L2平面度
                    0.016,  // t17: 滑块R1高度
                    0.01,   // t18: 滑块R1平面度
                    0.016,  // t19: 滑块R2高度
                    0.01,   // t20: 滑块R2平面度
                    0.044,  // t21: 丝杠移动误差
                    0.015,  // t22: 丝杠变动误差
                    0.01    // t23: 电机控制精度
                };

                // 生成k值 (34个)
                double[] currentKValues = new double[34];

                // 高度公差
                currentKValues[0] = ConstraintFunctions.ConstrainKHeightTolerance();  // k1
                currentKValues[4] = ConstraintFunctions.ConstrainKHeightTolerance();  // k5
                currentKValues[8] = ConstraintFunctions.ConstrainKHeightTolerance();  // k9
                currentKValues[16] = ConstraintFunctions.ConstrainKHeightTolerance(); // k17
                currentKValues[20] = ConstraintFunctions.ConstrainKHeightTolerance(); // k21
                currentKValues[24] = ConstraintFunctions.ConstrainKHeightTolerance(); // k25
                currentKValues[28] = ConstraintFunctions.ConstrainKHeightTolerance(); // k29

                // 平面度
                var flatnessBed = ConstraintFunctions.ConstrainKFlatness();
                currentKValues[1] = flatnessBed.Item1;  // k2
                currentKValues[2] = flatnessBed.Item2;  // k3
                currentKValues[3] = flatnessBed.Item3;  // k4

                var flatnessLeftRail = ConstraintFunctions.ConstrainKFlatness();
                currentKValues[5] = flatnessLeftRail.Item1;  // k6
                currentKValues[6] = flatnessLeftRail.Item2;  // k7
                currentKValues[7] = flatnessLeftRail.Item3;  // k8

                var flatnessRightRail = ConstraintFunctions.ConstrainKFlatness();
                currentKValues[9] = flatnessRightRail.Item1;  // k10
                currentKValues[10] = flatnessRightRail.Item2; // k11
                currentKValues[11] = flatnessRightRail.Item3; // k12

                var flatnessSliderL1 = ConstraintFunctions.ConstrainKFlatness();
                currentKValues[17] = flatnessSliderL1.Item1; // k18
                currentKValues[18] = flatnessSliderL1.Item2; // k19
                currentKValues[19] = flatnessSliderL1.Item3; // k20

                var flatnessSliderL2 = ConstraintFunctions.ConstrainKFlatness();
                currentKValues[21] = flatnessSliderL2.Item1; // k22
                currentKValues[22] = flatnessSliderL2.Item2; // k23
                currentKValues[23] = flatnessSliderL2.Item3; // k24

                var flatnessSliderR1 = ConstraintFunctions.ConstrainKFlatness();
                currentKValues[25] = flatnessSliderR1.Item1; // k26
                currentKValues[26] = flatnessSliderR1.Item2; // k27
                currentKValues[27] = flatnessSliderR1.Item3; // k28

                var flatnessSliderR2 = ConstraintFunctions.ConstrainKFlatness();
                currentKValues[29] = flatnessSliderR2.Item1; // k30
                currentKValues[30] = flatnessSliderR2.Item2; // k31
                currentKValues[31] = flatnessSliderR2.Item3; // k32

                // 平行度
                var parallelismLeft = ConstraintFunctions.ConstrainKParallelism();
                currentKValues[12] = parallelismLeft.Item1; // k13
                currentKValues[13] = parallelismLeft.Item2; // k14

                var parallelismRight = ConstraintFunctions.ConstrainKParallelism();
                currentKValues[14] = parallelismRight.Item1; // k15
                currentKValues[15] = parallelismRight.Item2; // k16

                // 丝杠误差
                currentKValues[32] = ConstraintFunctions.ConstrainKScrewballTolerance(); // k33
                currentKValues[33] = ConstraintFunctions.ConstrainKScrewballTolerance(); // k34

                kValues[sample] = currentKValues;

                // 计算每个位置
                for (int posIdx = 0; posIdx < _xPositions.Length; posIdx++)
                {
                    double xValue = _xPositions[posIdx];
                    var error = _errorModel(xValue, tValues, currentKValues);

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
                Positions = _xPositions,
                KValues = kValues,
                GeoErrorsData = geoErrorsData,
                AxisName = "X"
            };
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

    public class ErrorBandAnalysis
    {
        public string AxisName { get; set; }
        public double[] Positions { get; set; }
        public GeometricErrors[] MeanValues { get; set; }
        public GeometricErrors[] StdDevValues { get; set; }

        public GeometricErrors GetUpperBound(int positionIndex)
        {
            return new GeometricErrors
            {
                Ex = MeanValues[positionIndex].Ex + StdDevValues[positionIndex].Ex,
                Ey = MeanValues[positionIndex].Ey + StdDevValues[positionIndex].Ey,
                Ez = MeanValues[positionIndex].Ez + StdDevValues[positionIndex].Ez,
                Dx = MeanValues[positionIndex].Dx + StdDevValues[positionIndex].Dx,
                Dy = MeanValues[positionIndex].Dy + StdDevValues[positionIndex].Dy,
                Dz = MeanValues[positionIndex].Dz + StdDevValues[positionIndex].Dz
            };
        }

        public GeometricErrors GetLowerBound(int positionIndex)
        {
            return new GeometricErrors
            {
                Ex = MeanValues[positionIndex].Ex - StdDevValues[positionIndex].Ex,
                Ey = MeanValues[positionIndex].Ey - StdDevValues[positionIndex].Ey,
                Ez = MeanValues[positionIndex].Ez - StdDevValues[positionIndex].Ez,
                Dx = MeanValues[positionIndex].Dx - StdDevValues[positionIndex].Dx,
                Dy = MeanValues[positionIndex].Dy - StdDevValues[positionIndex].Dy,
                Dz = MeanValues[positionIndex].Dz - StdDevValues[positionIndex].Dz
            };
        }
    }
}