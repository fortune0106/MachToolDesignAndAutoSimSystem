using System;
using MathNet.Numerics.Distributions;

namespace MainPage.Services
{
    /// <summary>
    /// 内层优化 - 搜索最坏工作位置
    /// 对应MATLAB的inner_optimization.m
    /// </summary>
    public class InnerOptimizer
    {
        private readonly double[,] positionBounds;
        private readonly int nSamples;
        private readonly Random random;

        public InnerOptimizer(double[,] positionBounds, int nSamples = 100)
        {
            this.positionBounds = positionBounds;
            this.nSamples = nSamples;
            this.random = new Random();
        }

        /// <summary>
        /// 执行内层优化
        /// </summary>
        /// <param name="errorFunc">误差计算函数</param>
        /// <returns>
        /// maxIp: 最大位置误差
        /// maxIa: 最大角度误差
        /// posMaxIp: 位置误差最大时的位置
        /// posMaxIa: 角度误差最大时的位置
        /// </returns>
        public (double maxIp, double maxIa, double[] posMaxIp, double[] posMaxIa)
            Optimize(Func<double[], double[]> errorFunc)
        {
            int nDims = positionBounds.GetLength(0);
            double[,] samples = LatinHypercubeSampling(nSamples, nDims);

            double[] Ip_values = new double[nSamples];
            double[] Ia_values = new double[nSamples];
            double[][] positions = new double[nSamples][];

            for (int k = 0; k < nSamples; k++)
            {
                double[] currentPos = new double[nDims];
                for (int d = 0; d < nDims; d++)
                {
                    currentPos[d] = samples[k, d];
                }
                positions[k] = currentPos;

                double[] errorVec = errorFunc(currentPos);
                Ip_values[k] = Norm(errorVec, 0, 3);  // 位置误差模
                Ia_values[k] = Norm(errorVec, 3, 3);  // 角度误差模
            }

            // 找到最大值及其索引
            int idx_ip = 0, idx_ia = 0;
            double maxIp = Ip_values[0], maxIa = Ia_values[0];

            for (int i = 1; i < nSamples; i++)
            {
                if (Ip_values[i] > maxIp)
                {
                    maxIp = Ip_values[i];
                    idx_ip = i;
                }
                if (Ia_values[i] > maxIa)
                {
                    maxIa = Ia_values[i];
                    idx_ia = i;
                }
            }

            return (maxIp, maxIa, positions[idx_ip], positions[idx_ia]);
        }

        /// <summary>
        /// 拉丁超立方采样
        /// </summary>
        private double[,] LatinHypercubeSampling(int nSamples, int nDims)
        {
            double[,] samples = new double[nSamples, nDims];

            // 为每个维度生成随机排列的区间
            for (int dim = 0; dim < nDims; dim++)
            {
                double[] intervals = new double[nSamples];
                for (int i = 0; i < nSamples; i++)
                {
                    intervals[i] = (i + random.NextDouble()) / nSamples;
                }

                // 随机打乱
                Shuffle(intervals);

                double lower = positionBounds[dim, 0];
                double upper = positionBounds[dim, 1];
                double range = upper - lower;

                for (int i = 0; i < nSamples; i++)
                {
                    samples[i, dim] = lower + intervals[i] * range;
                }
            }

            return samples;
        }

        private void Shuffle(double[] array)
        {
            for (int i = array.Length - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                double temp = array[i];
                array[i] = array[j];
                array[j] = temp;
            }
        }

        private double Norm(double[] vector, int start, int length)
        {
            double sum = 0;
            for (int i = 0; i < length; i++)
            {
                sum += vector[start + i] * vector[start + i];
            }
            return Math.Sqrt(sum);
        }
    }
}