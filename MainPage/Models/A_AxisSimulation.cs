// AAxisSimulation.cs
using MainPage.Models;
using System;
using System.Collections.Generic;

namespace MonteCarloSimulation
{
    public class A_AxisSimulation
    {
        private readonly int _numSamples;
        private readonly double[] _aPositions;
        private readonly ErrorModelFunction _errorModel;

        public A_AxisSimulation(int numSamples = 10000, ErrorModelFunction errorModel = null)
        {
            _numSamples = numSamples;
            // A轴位置：-π/4 到 π/4，步长 0.005π
            var positions = new List<double>();
            for (double a = -Math.PI / 4; a <= Math.PI / 4; a += 0.005 * Math.PI)
            {
                positions.Add(a);
            }
            _aPositions = positions.ToArray();
            _errorModel = errorModel ?? DefaultErrorModel;
        }

        // 默认误差模型（需要根据实际几何模型实现）
        private GeometricErrors DefaultErrorModel(double a, double[] tValues, double[] kValues)
        {
            // 这里应该实现实际的几何误差模型
            // 为示例，返回一个简单的模型
            return new GeometricErrors
            {
                Ex = 0.001 * Math.Sin(a) * kValues[0],
                Ey = 0.002 * Math.Cos(a) * kValues[1],
                Ez = 0.0005 * a * kValues[2],
                Dx = 0.01 * Math.Sin(a) * kValues[3],
                Dy = 0.02 * Math.Cos(a) * kValues[4],
                Dz = 0.005 * a * kValues[5]
            };
        }

        public SimulationResult RunSimulation()
        {
            var kValues = new double[_numSamples][];
            var errors = new GeometricErrors[_numSamples, _aPositions.Length];
            var geoErrorsData = new double[_numSamples, _aPositions.Length, 6];

            for (int sample = 0; sample < _numSamples; sample++)
            {
                // 1. 公差标定值
                double t1 = 0.10;   // 床身高差
                double t2 = 0.03;   // 床身平面度
                double t3 = 0.02;   // 芯轴直径公差
                double t4 = 0.03;   // 径向跳动
                double t5 = 0.03;   // 轴向跳动
                double t6 = 0.001;  // 定位精度
                double t7 = 0.02;   // 工件台高度
                double t8 = 0.02;   // 工件台平面度

                double[] tValues = { t1, t2, t3, t4, t5, t6, t7, t8 };

                // 2. 生成k值
                double[] currentKValues = new double[13];

                // 高度公差比例因子
                currentKValues[0] = ConstraintFunctions.ConstrainKHeightTolerance();  // k1
                currentKValues[4] = ConstraintFunctions.ConstrainKHeightTolerance();  // k5
                currentKValues[5] = ConstraintFunctions.ConstrainKHeightTolerance();  // k6
                currentKValues[6] = ConstraintFunctions.ConstrainKHeightTolerance();  // k7
                currentKValues[7] = ConstraintFunctions.ConstrainKHeightTolerance();  // k8
                currentKValues[8] = ConstraintFunctions.ConstrainKHeightTolerance();  // k9
                currentKValues[9] = ConstraintFunctions.ConstrainKHeightTolerance();  // k10

                // 平面度公差比例因子
                var flatness1 = ConstraintFunctions.ConstrainKFlatness();
                currentKValues[1] = flatness1.Item1;  // k2
                currentKValues[2] = flatness1.Item2;  // k3
                currentKValues[3] = flatness1.Item3;  // k4

                var flatness2 = ConstraintFunctions.ConstrainKFlatness();
                currentKValues[10] = flatness2.Item1; // k11
                currentKValues[11] = flatness2.Item2; // k12
                currentKValues[12] = flatness2.Item3; // k13

                kValues[sample] = currentKValues;

                // 3. 计算每个位置的误差
                for (int posIdx = 0; posIdx < _aPositions.Length; posIdx++)
                {
                    double aValue = _aPositions[posIdx];
                    var error = _errorModel(aValue, tValues, currentKValues);
                    errors[sample, posIdx] = error;

                    // 转换为三维数组格式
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
                Positions = _aPositions,
                KValues = kValues,
                GeoErrorsData = geoErrorsData,
                AxisName = "A"
            };
        }

        public void AnalyzeResults(SimulationResult result)
        {
            // 计算均值
            var meanEx = new double[result.Positions.Length];
            var meanEy = new double[result.Positions.Length];
            var meanEz = new double[result.Positions.Length];
            var meanDx = new double[result.Positions.Length];
            var meanDy = new double[result.Positions.Length];
            var meanDz = new double[result.Positions.Length];

            for (int j = 0; j < result.Positions.Length; j++)
            {
                var exList = new List<double>();
                var eyList = new List<double>();
                var ezList = new List<double>();
                var dxList = new List<double>();
                var dyList = new List<double>();
                var dzList = new List<double>();

                for (int i = 0; i < _numSamples; i++)
                {
                    exList.Add(result.GeoErrorsData[i, j, 0]);
                    eyList.Add(result.GeoErrorsData[i, j, 1]);
                    ezList.Add(result.GeoErrorsData[i, j, 2]);
                    dxList.Add(result.GeoErrorsData[i, j, 3]);
                    dyList.Add(result.GeoErrorsData[i, j, 4]);
                    dzList.Add(result.GeoErrorsData[i, j, 5]);
                }

                meanEx[j] = Statistics.Mean(exList);
                meanEy[j] = Statistics.Mean(eyList);
                meanEz[j] = Statistics.Mean(ezList);
                meanDx[j] = Statistics.Mean(dxList);
                meanDy[j] = Statistics.Mean(dyList);
                meanDz[j] = Statistics.Mean(dzList);
            }

            // 这里可以添加绘图代码或输出结果
            Console.WriteLine("A轴模拟完成");
            Console.WriteLine($"位置数量: {result.Positions.Length}");
            Console.WriteLine($"样本数量: {_numSamples}");
        }
    }

    public class SimulationResult
    {
        public double[] Positions { get; set; }
        public double[][] KValues { get; set; }
        public double[,,] GeoErrorsData { get; set; }
        public string AxisName { get; set; }
    }
}