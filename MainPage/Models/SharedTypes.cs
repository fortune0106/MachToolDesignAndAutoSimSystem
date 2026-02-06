// SharedTypes.cs
using System;
using System.Collections.Generic;

namespace MainPage.Models
{
    // 几何误差结果结构
    public struct GeometricErrors
    {
        public double Ex; // 滚转误差 (rad)
        public double Ey; // 俯仰误差 (rad)
        public double Ez; // 偏摆误差 (rad)
        public double Dx; // X向定位误差 (mm)
        public double Dy; // Y向水平直线度 (mm)
        public double Dz; // Z向垂直直线度 (mm)
    }

    // 随机数生成器（包含各种分布）
    public static class RandomGenerator
    {
        private static readonly Random _random = new Random();
        private static readonly object _syncLock = new object();

        // 均匀分布
        public static double Uniform(double min, double max)
        {
            lock (_syncLock)
            {
                return min + _random.NextDouble() * (max - min);
            }
        }

        // 正态分布（Box-Muller变换）
        public static double Normal(double mean, double stdDev)
        {
            lock (_syncLock)
            {
                double u1 = 1.0 - _random.NextDouble();
                double u2 = 1.0 - _random.NextDouble();
                double randStdNormal = Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Sin(2.0 * Math.PI * u2);
                return mean + stdDev * randStdNormal;
            }
        }

        // 三角分布
        public static double Triangular(double min, double max, double mode)
        {
            lock (_syncLock)
            {
                double u = _random.NextDouble();
                double f = (mode - min) / (max - min);

                if (u <= f)
                    return min + Math.Sqrt(u * (max - min) * (mode - min));
                else
                    return max - Math.Sqrt((1 - u) * (max - min) * (max - mode));
            }
        }
    }

    // 约束函数（模拟MATLAB中的constrainK函数）
    public static class ConstraintFunctions
    {
        // 高度公差比例因子（均匀分布 -1 到 1）
        public static double ConstrainKHeightTolerance()
        {
            return RandomGenerator.Uniform(-1, 1);
        }

        // 平面度公差比例因子（返回三个相关的k值）
        public static Tuple<double, double, double> ConstrainKFlatness()
        {
            // 平面度通常具有相关性，使用相同的随机数生成相关值
            double baseValue = RandomGenerator.Uniform(-1, 1);
            return new Tuple<double, double, double>(
                baseValue,
                baseValue * RandomGenerator.Uniform(0.8, 1.2), // 略有变化
                baseValue * RandomGenerator.Uniform(0.8, 1.2)
            );
        }

        // 平行度误差比例因子
        public static Tuple<double, double> ConstrainKParallelism()
        {
            double baseValue = RandomGenerator.Uniform(-1, 1);
            return new Tuple<double, double>(
                baseValue,
                baseValue * RandomGenerator.Uniform(0.9, 1.1)
            );
        }

        // 丝杠误差比例因子
        public static double ConstrainKScrewballTolerance()
        {
            return RandomGenerator.Uniform(-1, 1);
        }
    }

    // 统计分析工具
    public static class Statistics
    {
        public static double Mean(IEnumerable<double> values)
        {
            double sum = 0;
            int count = 0;

            foreach (var value in values)
            {
                sum += value;
                count++;
            }

            return count > 0 ? sum / count : 0;
        }

        public static double StdDev(IEnumerable<double> values)
        {
            var mean = Mean(values);
            double sumSquares = 0;
            int count = 0;

            foreach (var value in values)
            {
                sumSquares += Math.Pow(value - mean, 2);
                count++;
            }

            return count > 1 ? Math.Sqrt(sumSquares / (count - 1)) : 0;
        }

        public static double RMS(IEnumerable<double> values)
        {
            double sumSquares = 0;
            int count = 0;

            foreach (var value in values)
            {
                sumSquares += value * value;
                count++;
            }

            return count > 0 ? Math.Sqrt(sumSquares / count) : 0;
        }
    }

    // 模拟matlabFunction的委托
    public delegate GeometricErrors ErrorModelFunction(double position, double[] tValues, double[] kValues);
}