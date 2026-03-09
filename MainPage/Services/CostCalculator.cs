using System;

namespace MainPage.Services
{
    /// <summary>
    /// 成本计算函数 - 对应MATLAB的cost_calculate.m
    /// </summary>
    public static class CostCalculator
    {
        /// <summary>
        /// 公差类别定义
        /// 1:外部尺寸, 2:平面度, 3:直线度, 4:跳动, 5:位置
        /// </summary>
        private static readonly int[] Category = new int[]
        {
            // X轴 (1-22)
            1,2,1,2,3,3,1,2,3,3,5,5,1,2,1,2,1,2,1,2,5,5,
            // Y轴 (23-44)
            1,2,1,2,3,3,1,2,3,3,5,5,1,2,1,2,1,2,1,2,5,5,
            // Z轴 (45-66)
            1,2,1,2,3,3,1,2,3,3,5,5,1,2,1,2,1,2,1,2,5,5,
            // A轴 (67-73)
            1,2,1,4,4,1,2,
            // C轴 (74-82)
            1,2,1,2,1,4,4,1,2
        };

        /// <summary>
        /// 计算总成本
        /// </summary>
        /// <param name="t">82个公差值的数组</param>
        /// <returns>总成本</returns>
        public static double CalculateCost(double[] t)
        {
            double costTotal = 0.0;

            for (int i = 0; i < t.Length; i++)
            {
                double Ti = t[i];
                double cost = 0.0;

                switch (Category[i])
                {
                    case 1: // 外部尺寸公差
                        cost = 15.1138 * Math.Exp(-422874 * Ti) + Ti / (0.8611 * Ti + 0.01508);
                        break;
                    case 2: // 平面度公差
                        cost = 5.026 * Math.Exp(-15.8903 * Ti) + Ti / (0.3927 * Ti + 0.1176);
                        break;
                    case 3: // 直线度公差
                        cost = 2.784 * Math.Exp(-36.63 * Ti) + 1.125 * Math.Exp(0.00075);
                        break;
                    case 4: // 跳动公差
                        cost = 0.0373 * Math.Exp(-3.087 * Ti);
                        break;
                    case 5: // 位置公差
                        if (Ti <= 0.13)
                            cost = 8.2369 * Math.Exp(-35.8049 * Ti) + 1.3071 * Math.Exp(0.0063 / Ti);
                        else
                            cost = 1.23036;
                        break;
                }

                costTotal += cost;
            }

            return costTotal;
        }
    }
}