using MainPage.Models;
using MathNet.Numerics.LinearAlgebra;
using System;
using System.Collections.Generic;

namespace MainPage.Models
{
    public class Z_AxisErrorModel
    {
        public class ZParameters
        {
            // 公差参数
            public double[] t = new double[22]; // t1_Z 到 t22_Z
            public double[] k = new double[33]; // k1_Z 到 k33_Z

            // 几何参数
            public double longth_guiderail_z_pillar = 1316;  // 单根导轨Z向长度
            public double width_guiderail_y_pillar = 53;     // 导轨Y向宽度
            public double h_guide_pillar = 38.85;            // 导轨安装面高度
            public double d_guide_pillar = 688.5;            // 左右导轨间距
            public double d_sliders_pillar = 433;            // 同导轨滑块间距
            public double slider_height_pillar = 24.5;       // 滑块高度
            public double slider_longth_z_pillar = 210;      // 滑块Z向长度
            public double slider_longth_y_pillar = 138;      // 滑块Y向长度
            public double P_Z = 10;                         // 丝杆导程
            public double screw_length_pillar = 1000;        // 丝杠长度
            public double Z_position;                       // Z轴位置
        }

        public class ZErrorComponents
        {
            public double ExZ, EyZ, EzZ;  // 角度误差 (rad)
            public double DxZ, DyZ, DzZ;  // 位置误差 (mm)
        }

        private ZParameters parameters;

        public Z_AxisErrorModel(ZParameters parameters)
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

        // 立柱导轨安装面误差
        private Matrix<double> GetPillarErrorMatrix()
        {
            // 长度公差
            double dx_length = parameters.k[0] * parameters.t[0];
            var screw_length = Vector<double>.Build.DenseOfArray(
                new double[] { 0, 0, 0, dx_length, 0, 0 });

            // 平面度
            double dx_flatness = parameters.k[1] * parameters.t[1];
            double Ey_flatness = parameters.k[2] * (parameters.t[1] / parameters.longth_guiderail_z_pillar);
            double Ez_flatness = parameters.k[3] * (parameters.t[1] / parameters.width_guiderail_y_pillar);
            var screw_flatness = Vector<double>.Build.DenseOfArray(
                new double[] { 0, Ey_flatness, Ez_flatness, dx_flatness, 0, 0 });

            var screw_total = screw_length + screw_flatness;
            return ScrewToHomogeneous(screw_total);
        }

        // 左导轨误差（立柱）
        private Vector<double> GetLeftPillarGuideRailScrew(double Z)
        {
            // 高度公差
            double dx_height = parameters.k[4] * parameters.t[2];
            var screw_height = Vector<double>.Build.DenseOfArray(
                new double[] { 0, 0, 0, dx_height, 0, 0 });

            // 平面度
            double dx_flatness = parameters.k[5] * parameters.t[3];
            double Ey_flatness = parameters.k[6] * (parameters.t[3] / parameters.longth_guiderail_z_pillar);
            double Ez_flatness = parameters.k[7] * (parameters.t[3] / parameters.width_guiderail_y_pillar);
            var screw_flatness = Vector<double>.Build.DenseOfArray(
                new double[] { 0, Ey_flatness, Ez_flatness, dx_flatness, 0, 0 });

            // 直线度
            double dx_straightness = StraightnessError(parameters.t[4], Z, parameters.longth_guiderail_z_pillar);
            double dy_straightness = StraightnessError(parameters.t[5], Z, parameters.longth_guiderail_z_pillar);
            var screw_straightness = Vector<double>.Build.DenseOfArray(
                new double[] { 0, 0, 0, dx_straightness, dy_straightness, 0 });

            return screw_height + screw_flatness + screw_straightness;
        }

        // 右导轨误差（立柱）
        private Vector<double> GetRightPillarGuideRailScrew(double Z)
        {
            // 高度公差
            double dx_height = parameters.k[8] * parameters.t[6];
            var screw_height = Vector<double>.Build.DenseOfArray(
                new double[] { 0, 0, 0, dx_height, 0, 0 });

            // 平面度
            double dx_flatness = parameters.k[9] * parameters.t[7];
            double Ey_flatness = parameters.k[10] * (parameters.t[7] / parameters.longth_guiderail_z_pillar);
            double Ez_flatness = parameters.k[11] * (parameters.t[7] / parameters.width_guiderail_y_pillar);
            var screw_flatness = Vector<double>.Build.DenseOfArray(
                new double[] { 0, Ey_flatness, Ez_flatness, dx_flatness, 0, 0 });

            // 直线度
            double dx_straightness = StraightnessError(parameters.t[8], Z, parameters.longth_guiderail_z_pillar);
            double dy_straightness = StraightnessError(parameters.t[9], Z, parameters.longth_guiderail_z_pillar);
            var screw_straightness = Vector<double>.Build.DenseOfArray(
                new double[] { 0, 0, 0, dx_straightness, dy_straightness, 0 });

            // 平行度误差
            // X向平行度
            double dx_parallelism_X = parameters.k[12] * parameters.t[10];
            double Ey_parallelism_X = parameters.k[13] * (parameters.t[10] / parameters.longth_guiderail_z_pillar);

            // Y向平行度
            double dy_parallelism_Y = parameters.k[14] * parameters.t[11];
            double Ez_parallelism_Y = parameters.k[15] * (parameters.t[11] / parameters.longth_guiderail_z_pillar);

            var screw_parallelism = Vector<double>.Build.DenseOfArray(
                new double[] {0, Ey_parallelism_X, Ez_parallelism_Y,
                             dx_parallelism_X, dy_parallelism_Y, 0});

            return screw_height + screw_flatness + screw_straightness + screw_parallelism;
        }

        // 滑块误差（立柱） - 修复索引越界问题
        private Matrix<double> GetPillarSliderErrorMatrix(string sliderName)
        {
            int tIndex = 0;
            int kIndex = 0;

            switch (sliderName)
            {
                case "PL1":
                    tIndex = 12; // t13_Z
                    kIndex = 16; // k17_Z
                    break;
                case "PL2":
                    tIndex = 13; // t14_Z
                    kIndex = 20; // k21_Z
                    break;
                case "PR1":
                    tIndex = 14; // t15_Z
                    kIndex = 24; // k25_Z
                    break;
                case "PR2":
                    tIndex = 15; // t16_Z
                    kIndex = 28; // k29_Z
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
            double Ey_flatness = parameters.k[kIndex + 2] * parameters.t[tIndex + 1] / parameters.slider_longth_z_pillar;
            double Ez_flatness = parameters.k[kIndex + 3] * parameters.t[tIndex + 1] / parameters.slider_longth_y_pillar;
            var screw_flatness = Vector<double>.Build.DenseOfArray(
                new double[] { 0, Ey_flatness, Ez_flatness, dx_flatness, 0, 0 });

            var screw_total = screw_height + screw_flatness;
            return ScrewToHomogeneous(screw_total);
        }

        // 丝杠误差（立柱）
        private Matrix<double> GetPillarBallScrewErrorMatrix()
        {
            // 系统误差
            double dz_ep = parameters.k[32] * parameters.t[20] * parameters.Z_position / parameters.screw_length_pillar;

            // 周期性误差
            double dz_v2pi = 0.5 * parameters.t[21] * Math.Sin(2 * Math.PI * parameters.Z_position / parameters.P_Z);

            var screw = Vector<double>.Build.DenseOfArray(
                new double[] { 0, 0, 0, 0, 0, dz_ep + dz_v2pi });

            return ScrewToHomogeneous(screw);
        }

        // 计算滑块理想和实际位置（立柱）
        private void CalculatePillarSliderPositions(
            out List<Vector<double>> idealPoints,
            out List<Vector<double>> actualPoints)
        {
            idealPoints = new List<Vector<double>>();
            actualPoints = new List<Vector<double>>();

            string[] sliderNames = { "PL1", "PL2", "PR1", "PR2" };
            double[] z_positions = {
                parameters.Z_position + parameters.d_sliders_pillar,
                parameters.Z_position,
                parameters.Z_position + parameters.d_sliders_pillar,
                parameters.Z_position
            };

            var T_pillar_error = GetPillarErrorMatrix();

            for (int i = 0; i < 4; i++)
            {
                double currentZ = z_positions[i];
                string sliderName = sliderNames[i];

                // 确定导轨类型
                bool isLeft = sliderName.StartsWith("PL");

                // 变换矩阵：立柱安装面到导轨
                var T_P_to_rail = isLeft ?
                    Matrix<double>.Build.DenseOfArray(new double[,] {
                        {1, 0, 0, parameters.h_guide_pillar},
                        {0, 1, 0, parameters.d_guide_pillar / 2},
                        {0, 0, 1, 0},
                        {0, 0, 0, 1}
                    }) :
                    Matrix<double>.Build.DenseOfArray(new double[,] {
                        {1, 0, 0, parameters.h_guide_pillar},
                        {0, 1, 0, -parameters.d_guide_pillar / 2},
                        {0, 0, 1, 0},
                        {0, 0, 0, 1}
                    });

                // 导轨到当前位置
                var T_rail_to_point = Matrix<double>.Build.DenseOfArray(new double[,] {
                    {1, 0, 0, 0},
                    {0, 1, 0, 0},
                    {0, 0, 1, currentZ},
                    {0, 0, 0, 1}
                });

                // 导轨到滑块安装面
                var T_translate_to_slider = Matrix<double>.Build.DenseOfArray(new double[,] {
                    {1, 0, 0, parameters.slider_height_pillar},
                    {0, 1, 0, 0},
                    {0, 0, 1, 0},
                    {0, 0, 0, 1}
                });

                // 导轨误差
                var screw_rail = isLeft ?
                    GetLeftPillarGuideRailScrew(currentZ) :
                    GetRightPillarGuideRailScrew(currentZ);
                var T_rail_error = ScrewToHomogeneous(screw_rail);

                // 滑块误差 - 添加安全检查
                Matrix<double> T_slider_error;
                try
                {
                    T_slider_error = GetPillarSliderErrorMatrix(sliderName);
                }
                catch (Exception)
                {
                    // 如果出错，使用单位矩阵
                    T_slider_error = Matrix<double>.Build.DenseIdentity(4);
                }

                // 计算位姿
                var T_ideal = T_P_to_rail * T_rail_to_point * T_translate_to_slider;
                var T_actual = T_pillar_error * T_P_to_rail * T_rail_to_point *
                              T_rail_error * T_translate_to_slider * T_slider_error;

                // 计算顶部中心点
                var point = Vector<double>.Build.DenseOfArray(new double[] { 0, 0, 0, 1 });

                idealPoints.Add((T_ideal * point).SubVector(0, 3));
                actualPoints.Add((T_actual * point).SubVector(0, 3));
            }
        }

        // 计算Z轴误差（最小二乘法）
        public ZErrorComponents CalculateZErrors()
        {
            try
            {
                // 获取滑块点
                List<Vector<double>> idealPoints, actualPoints;
                CalculatePillarSliderPositions(out idealPoints, out actualPoints);

                // 添加驱动点
                var T_screw_ideal = Matrix<double>.Build.DenseOfArray(new double[,] {
                    {1, 0, 0, parameters.h_guide_pillar + parameters.slider_height_pillar},
                    {0, 1, 0, 0},
                    {0, 0, 1, parameters.Z_position + parameters.d_sliders_pillar / 2},
                    {0, 0, 0, 1}
                });

                var T_screw_actual = T_screw_ideal * GetPillarBallScrewErrorMatrix();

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

                return new ZErrorComponents
                {
                    DxZ = platform_error[0],
                    DyZ = platform_error[1],
                    DzZ = platform_error[2],
                    ExZ = platform_error[3],
                    EyZ = platform_error[4],
                    EzZ = platform_error[5]
                };
            }
            catch (Exception ex)
            {
                // 如果计算出错，返回零值
                return new ZErrorComponents
                {
                    DxZ = 0,
                    DyZ = 0,
                    DzZ = 0,
                    ExZ = 0,
                    EyZ = 0,
                    EzZ = 0
                };
            }
        }
    }
}