using System;
using System.Collections.Generic;
using MathNet.Numerics.LinearAlgebra;

namespace MainPage.Models
{
    public class Y_AxisErrorModel
    {
        public class YParameters
        {
            // 公差参数
            public double[] t = new double[22]; // t1_Y 到 t22_Y
            public double[] k = new double[33]; // k1_Y 到 k33_Y

            // 几何参数
            public double longth_guiderail_y_Carriage = 1116;  // 单根导轨Y向长度
            public double width_guiderail_z_Carriage = 72;     // 导轨Z向宽度
            public double h_guide_VP = 63.1;                   // 导轨安装面高度
            public double d_guide_VP = 256;                    // 左右导轨间距
            public double d_sliders_VP = 433;                  // 同导轨滑块间距
            public double slider_height_VP = 39.1;             // 滑块高度
            public double slider_longth_y_VP = 210;            // 滑块Y向长度
            public double slider_longth_z_VP = 72;             // 滑块Z向长度
            public double P_Y = 10;                           // 丝杆导程
            public double screw_length_VP = 1000;              // 丝杠长度
            public double Y_position;                         // Y轴位置
        }

        public class YErrorComponents
        {
            public double ExY, EyY, EzY;  // 角度误差 (rad)
            public double DxY, DyY, DzY;  // 位置误差 (mm)
        }

        private YParameters parameters;

        public Y_AxisErrorModel(YParameters parameters)
        {
            this.parameters = parameters;
        }

        // 直线度误差函数
        private double StraightnessError(double tolerance, double position, double length)
        {
            return tolerance * Math.Sin(2 * Math.PI * position / length);
        }

        // 小旋量转齐次变换矩阵
        private Matrix<double> ScrewToHomogeneous(Vector<double> screw)
        {
            return MathUtilities.ScrewToHomogeneousTransform(screw);
        }

        // 横向托板误差
        private Matrix<double> GetCarriageErrorMatrix()
        {
            // 高度公差
            double dx_height = parameters.k[0] * parameters.t[0];
            var screw_height = Vector<double>.Build.DenseOfArray(
                new double[] { 0, 0, 0, dx_height, 0, 0 });

            // 平面度
            double dx_flatness = parameters.k[1] * parameters.t[1];
            double Ey_flatness = parameters.k[2] * (parameters.t[1] / parameters.width_guiderail_z_Carriage);
            double Ez_flatness = parameters.k[3] * (parameters.t[1] / parameters.longth_guiderail_y_Carriage);
            var screw_flatness = Vector<double>.Build.DenseOfArray(
                new double[] { 0, Ey_flatness, Ez_flatness, dx_flatness, 0, 0 });

            var screw_total = screw_height + screw_flatness;
            return ScrewToHomogeneous(screw_total);
        }

        // 上导轨误差
        private Vector<double> GetUpperGuideRailScrew(double Y)
        {
            // 高度公差
            double dx_height = parameters.k[4] * parameters.t[2];
            var screw_height = Vector<double>.Build.DenseOfArray(
                new double[] { 0, 0, 0, dx_height, 0, 0 });

            // 平面度
            double dx_flatness = parameters.k[5] * parameters.t[3];
            double Ey_flatness = parameters.k[6] * (parameters.t[3] / parameters.width_guiderail_z_Carriage);
            double Ez_flatness = parameters.k[7] * (parameters.t[3] / parameters.longth_guiderail_y_Carriage);
            var screw_flatness = Vector<double>.Build.DenseOfArray(
                new double[] { 0, Ey_flatness, Ez_flatness, dx_flatness, 0, 0 });

            // 直线度
            double dx_straightness = StraightnessError(parameters.t[4], Y, parameters.longth_guiderail_y_Carriage);
            double dz_straightness = StraightnessError(parameters.t[5], Y, parameters.longth_guiderail_y_Carriage);
            var screw_straightness = Vector<double>.Build.DenseOfArray(
                new double[] { 0, 0, 0, dx_straightness, 0, dz_straightness });

            return screw_height + screw_flatness + screw_straightness;
        }

        // 下导轨误差
        private Vector<double> GetLowerGuideRailScrew(double Y)
        {
            // 高度公差
            double dx_height = parameters.k[8] * parameters.t[6];
            var screw_height = Vector<double>.Build.DenseOfArray(
                new double[] { 0, 0, 0, dx_height, 0, 0 });

            // 平面度
            double dx_flatness = parameters.k[9] * parameters.t[7];
            double Ey_flatness = parameters.k[10] * (parameters.t[7] / parameters.width_guiderail_z_Carriage);
            double Ez_flatness = parameters.k[11] * (parameters.t[7] / parameters.longth_guiderail_y_Carriage);
            var screw_flatness = Vector<double>.Build.DenseOfArray(
                new double[] { 0, Ey_flatness, Ez_flatness, dx_flatness, 0, 0 });

            // 直线度
            double dx_straightness = StraightnessError(parameters.t[8], Y, parameters.longth_guiderail_y_Carriage);
            double dz_straightness = StraightnessError(parameters.t[9], Y, parameters.longth_guiderail_y_Carriage);
            var screw_straightness = Vector<double>.Build.DenseOfArray(
                new double[] { 0, 0, 0, dx_straightness, 0, dz_straightness });

            // 平行度误差
            // X向平行度
            double dx_parallelism_X = parameters.k[12] * parameters.t[10];
            double Ez_parallelism_X = parameters.k[13] * (parameters.t[10] / parameters.longth_guiderail_y_Carriage);

            // Z向平行度
            double dz_parallelism_Z = parameters.k[14] * parameters.t[11];
            double Ex_parallelism_Z = parameters.k[15] * (parameters.t[11] / parameters.longth_guiderail_y_Carriage);

            var screw_parallelism = Vector<double>.Build.DenseOfArray(
                new double[] {Ex_parallelism_Z, 0, Ez_parallelism_X,
                             dx_parallelism_X, 0, dz_parallelism_Z});

            return screw_height + screw_flatness + screw_straightness + screw_parallelism;
        }

        // 滑块误差 - 修复索引越界问题
        private Matrix<double> GetSliderErrorMatrix(string sliderName)
        {
            int tIndex = 0;
            int kIndex = 0;

            switch (sliderName)
            {
                case "VPU1":
                    tIndex = 12; // t13_Y
                    kIndex = 16; // k17_Y
                    break;
                case "VPU2":
                    tIndex = 13; // t14_Y
                    kIndex = 20; // k21_Y
                    break;
                case "VPD1":
                    tIndex = 14; // t15_Y
                    kIndex = 24; // k25_Y
                    break;
                case "VPD2":
                    tIndex = 15; // t16_Y
                    kIndex = 28; // k29_Y
                    break;
                default:
                    throw new ArgumentException($"未知的滑块名称: {sliderName}");
            }

            // 确保索引在范围内
            if (tIndex >= parameters.t.Length)
            {
                tIndex = parameters.t.Length - 1;
            }

            if (kIndex >= parameters.k.Length)
            {
                kIndex = parameters.k.Length - 4; // 后退4个位置，确保有4个k参数可用
            }

            // 高度公差
            double dx_height = parameters.k[kIndex] * parameters.t[tIndex];
            var screw_height = Vector<double>.Build.DenseOfArray(
                new double[] { 0, 0, 0, dx_height, 0, 0 });

            // 平面度
            double dx_flatness = parameters.k[kIndex + 1] * parameters.t[tIndex + 1];
            double Ey_flatness = parameters.k[kIndex + 2] * parameters.t[tIndex + 1] / parameters.slider_longth_z_VP;
            double Ez_flatness = parameters.k[kIndex + 3] * parameters.t[tIndex + 1] / parameters.slider_longth_y_VP;
            var screw_flatness = Vector<double>.Build.DenseOfArray(
                new double[] { 0, Ey_flatness, Ez_flatness, dx_flatness, 0, 0 });

            var screw_total = screw_height + screw_flatness;
            return ScrewToHomogeneous(screw_total);
        }

        // 丝杠误差
        private Matrix<double> GetBallScrewErrorMatrix()
        {
            // 系统误差
            double dy_ep = parameters.k[32] * parameters.t[20] * parameters.Y_position / parameters.screw_length_VP;

            // 周期性误差
            double dy_vu = 0.5 * parameters.t[21] * Math.Sin(2 * Math.PI * parameters.Y_position / parameters.P_Y);

            var screw = Vector<double>.Build.DenseOfArray(
                new double[] { 0, 0, 0, 0, dy_ep + dy_vu, 0 });

            return ScrewToHomogeneous(screw);
        }

        // 计算滑块理想和实际位置
        private void CalculateSliderPositions(
            out List<Vector<double>> idealPoints,
            out List<Vector<double>> actualPoints)
        {
            idealPoints = new List<Vector<double>>();
            actualPoints = new List<Vector<double>>();

            string[] sliderNames = { "VPU1", "VPU2", "VPD1", "VPD2" };
            double[] y_positions = {
                parameters.Y_position + parameters.d_sliders_VP,
                parameters.Y_position,
                parameters.Y_position + parameters.d_sliders_VP,
                parameters.Y_position
            };

            var T_carriage_error = GetCarriageErrorMatrix();

            for (int i = 0; i < 4; i++)
            {
                double currentY = y_positions[i];
                string sliderName = sliderNames[i];

                // 确定导轨类型
                bool isUpper = sliderName.StartsWith("VPU");

                // 变换矩阵：横向托板到导轨
                var T_VP_to_rail = isUpper ?
                    Matrix<double>.Build.DenseOfArray(new double[,] {
                        {1, 0, 0, parameters.h_guide_VP},
                        {0, 1, 0, 0},
                        {0, 0, 1, parameters.d_guide_VP / 2},
                        {0, 0, 0, 1}
                    }) :
                    Matrix<double>.Build.DenseOfArray(new double[,] {
                        {1, 0, 0, parameters.h_guide_VP},
                        {0, 1, 0, 0},
                        {0, 0, 1, -parameters.d_guide_VP / 2},
                        {0, 0, 0, 1}
                    });

                // 导轨到当前位置
                var T_rail_to_point = Matrix<double>.Build.DenseOfArray(new double[,] {
                    {1, 0, 0, 0},
                    {0, 1, 0, currentY},
                    {0, 0, 1, 0},
                    {0, 0, 0, 1}
                });

                // 导轨到滑块安装面
                var T_translate_to_slider = Matrix<double>.Build.DenseOfArray(new double[,] {
                    {1, 0, 0, parameters.slider_height_VP},
                    {0, 1, 0, 0},
                    {0, 0, 1, 0},
                    {0, 0, 0, 1}
                });

                // 导轨误差
                var screw_rail = isUpper ?
                    GetUpperGuideRailScrew(currentY) :
                    GetLowerGuideRailScrew(currentY);
                var T_rail_error = ScrewToHomogeneous(screw_rail);

                // 滑块误差 - 添加安全检查
                Matrix<double> T_slider_error;
                try
                {
                    T_slider_error = GetSliderErrorMatrix(sliderName);
                }
                catch (Exception)
                {
                    // 如果出错，使用单位矩阵
                    T_slider_error = Matrix<double>.Build.DenseIdentity(4);
                }

                // 计算位姿
                var T_ideal = T_VP_to_rail * T_rail_to_point * T_translate_to_slider;
                var T_actual = T_carriage_error * T_VP_to_rail * T_rail_to_point *
                              T_rail_error * T_translate_to_slider * T_slider_error;

                // 计算顶部中心点
                var point = Vector<double>.Build.DenseOfArray(new double[] { 0, 0, 0, 1 });

                idealPoints.Add((T_ideal * point).SubVector(0, 3));
                actualPoints.Add((T_actual * point).SubVector(0, 3));
            }
        }

        // 计算Y轴误差（最小二乘法）
        public YErrorComponents CalculateYErrors()
        {
            try
            {
                // 获取滑块点
                List<Vector<double>> idealPoints, actualPoints;
                CalculateSliderPositions(out idealPoints, out actualPoints);

                // 添加驱动点
                var T_screw_ideal = Matrix<double>.Build.DenseOfArray(new double[,] {
                    {1, 0, 0, parameters.h_guide_VP + parameters.slider_height_VP},
                    {0, 1, 0, parameters.Y_position + parameters.d_guide_VP / 2},
                    {0, 0, 1, 0},
                    {0, 0, 0, 1}
                });

                var T_screw_actual = T_screw_ideal * GetBallScrewErrorMatrix();

                var screwPoint = Vector<double>.Build.DenseOfArray(new double[] { 0, 0, 0, 1 });
                idealPoints.Add((T_screw_ideal * screwPoint).SubVector(0, 3));
                actualPoints.Add((T_screw_actual * screwPoint).SubVector(0, 3));

                // 构建观测向量和系数矩阵
                int nPoints = idealPoints.Count;
                var dP = Vector<double>.Build.Dense(nPoints * 3);
                var A = Matrix<double>.Build.Dense(nPoints * 3, 6);

                for (int i = 0; i < nPoints; i++)
                {
                    var ideal = idealPoints[i];
                    var actual = actualPoints[i];
                    var displacement = actual - ideal;

                    // 填充观测向量
                    dP[i * 3] = displacement[0];
                    dP[i * 3 + 1] = displacement[1];
                    dP[i * 3 + 2] = displacement[2];

                    // 构建系数矩阵行
                    double x = ideal[0], y = ideal[1], z = ideal[2];

                    A.SetRow(i * 3, new double[] { 1, 0, 0, 0, -z, y });
                    A.SetRow(i * 3 + 1, new double[] { 0, 1, 0, z, 0, -x });
                    A.SetRow(i * 3 + 2, new double[] { 0, 0, 1, -y, x, 0 });
                }

                // 最小二乘求解
                var platform_error = (A.Transpose() * A).Inverse() * (A.Transpose() * dP);

                return new YErrorComponents
                {
                    DxY = platform_error[0],
                    DyY = platform_error[1],
                    DzY = platform_error[2],
                    ExY = platform_error[3],
                    EyY = platform_error[4],
                    EzY = platform_error[5]
                };
            }
            catch (Exception ex)
            {
                // 如果计算出错，返回零值
                return new YErrorComponents
                {
                    DxY = 0,
                    DyY = 0,
                    DzY = 0,
                    ExY = 0,
                    EyY = 0,
                    EzY = 0
                };
            }
        }
    }
}