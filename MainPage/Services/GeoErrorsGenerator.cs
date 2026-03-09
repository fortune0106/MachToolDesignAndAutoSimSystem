using System;

namespace MainPage.Services
{
    /// <summary>
    /// 几何误差生成函数 - 对应MATLAB的geo_errors函数
    /// </summary>
    public static class GeoErrorsGenerator
    {
        /// <summary>
        /// 生成30维几何误差向量
        /// </summary>
        public static double[] Generate(double[] t, double k, double[] motionPosition)
        {
            // 根据您的实际模型实现
            // 这里仅作为示例
            double[] errors = new double[30];
            Random rand = new Random();

            for (int i = 0; i < 30; i++)
            {
                // 误差与公差和随机性相关
                errors[i] = k * t[i % t.Length] * (rand.NextDouble() * 2 - 1);
            }

            return errors;
        }
    }
}