using System;
using System.Collections.Generic;
using MathNet.Numerics.LinearAlgebra;

namespace MainPage.Models
{
    public class X_AxisErrorModel
    {
        public class XParameters
        {
            // 公差参数 (简化为数组便于管理)
            public double[] t = new double[23]; // t1_X 到 t23_X
            public double[] k = new double[34]; // k1_X 到 k34_X

            // 几何参数
            public double longth_guiderail_x = 1425;
            public double width_guiderail_y = 115;
            public double h_guide = 101.5;
            public double d_guide = 624;
            public double slider_height = 24.5;
            public double slider_longth_x = 210;
            public double slider_longth_y = 138;
            public double d_sliders = 433;
            public double P_X = 10; // 丝杆导程
            public double screw_length = 1000;
            public double X_position; // X轴位置
        }

        public class XErrorComponents
        {
            public double ExX, EyX, EzX;
            public double DxX, DyX, DzX;
        }

        private XParameters parameters;

        public X_AxisErrorModel(XParameters parameters)
        {
            this.parameters = parameters;
        }

        // 直线度误差函数
        private double StraightnessError(double tolerance, double position, double length)
        {
            return tolerance * Math.Sin(2 * Math.PI * position / length);
        }

        // 床身误差
        private Matrix<double> GetBedErrorMatrix()
        {
            double dz_height = parameters.k[0] * parameters.t[0];
            double dz_flatness = parameters.k[1] * parameters.t[1];
            double Ex_flatness = parameters.k[2] * parameters.t[1] / parameters.width_guiderail_y;
            double Ey_flatness = parameters.k[3] * parameters.t[1] / parameters.longth_guiderail_x;

            var screw = Vector<double>.Build.DenseOfArray(
                new double[] { Ex_flatness, Ey_flatness, 0, 0, 0, dz_height + dz_flatness });

            return ScrewToHomogeneous(screw);
        }

        // 左导轨误差
        private Vector<double> GetLeftGuideRailScrew(double X)
        {
            double dz_height = parameters.k[4] * parameters.t[2];
            double dz_flatness = parameters.k[5] * parameters.t[3];
            double Ex_flatness = parameters.k[6] * parameters.t[3] / parameters.width_guiderail_y;
            double Ey_flatness = parameters.k[7] * parameters.t[3] / parameters.longth_guiderail_x;

            double dy_straightness = StraightnessError(parameters.t[4], X, parameters.longth_guiderail_x);
            double dz_straightness = StraightnessError(parameters.t[5], X, parameters.longth_guiderail_x);

            return Vector<double>.Build.DenseOfArray(new double[] {
                Ex_flatness, Ey_flatness, 0, 0,
                dy_straightness, dz_height + dz_flatness + dz_straightness
            });
        }

        // 右导轨误差
        private Vector<double> GetRightGuideRailScrew(double X)
        {
            double dz_height = parameters.k[8] * parameters.t[6];
            double dz_flatness = parameters.k[9] * parameters.t[7];
            double Ex_flatness = parameters.k[10] * parameters.t[7] / parameters.width_guiderail_y;
            double Ey_flatness = parameters.k[11] * parameters.t[7] / parameters.longth_guiderail_x;

            double dy_straightness = StraightnessError(parameters.t[8], X, parameters.longth_guiderail_x);
            double dz_straightness = StraightnessError(parameters.t[9], X, parameters.longth_guiderail_x);

            // 平行度
            double dy_parallelism = parameters.k[12] * parameters.t[10];
            double Ez_parallelism = parameters.k[13] * (parameters.t[10] / parameters.longth_guiderail_x);

            double dz_parallelism = parameters.k[14] * parameters.t[11];
            double Ey_parallelism = parameters.k[15] * (parameters.t[11] / parameters.longth_guiderail_x);

            return Vector<double>.Build.DenseOfArray(new double[] {
                Ex_flatness + Ey_parallelism,
                Ey_flatness,
                Ez_parallelism,
                0,
                dy_straightness + dy_parallelism,
                dz_height + dz_flatness + dz_straightness + dz_parallelism
            });
        }

        // 滑块误差 - 修复索引越界问题
        private Matrix<double> GetSliderErrorMatrix(string sliderName)
        {
            int tIndex = 0;
            int kIndex = 0;

            switch (sliderName)
            {
                case "L1":
                    tIndex = 12; // t13_X
                    kIndex = 16; // k17_X
                    break;
                case "L2":
                    tIndex = 13; // t14_X
                    kIndex = 20; // k21_X
                    break;
                case "R1":
                    tIndex = 14; // t15_X
                    kIndex = 24; // k25_X
                    break;
                case "R2":
                    tIndex = 15; // t16_X
                    kIndex = 28; // k29_X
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

            double dz_height = parameters.k[kIndex] * parameters.t[tIndex];
            double dz_flatness = parameters.k[kIndex + 1] * parameters.t[tIndex + 1];
            double Ex_flatness = parameters.k[kIndex + 2] * parameters.t[tIndex + 1] / parameters.slider_longth_y;
            double Ey_flatness = parameters.k[kIndex + 3] * parameters.t[tIndex + 1] / parameters.slider_longth_x;

            var screw = Vector<double>.Build.DenseOfArray(
                new double[] { Ex_flatness, Ey_flatness, 0, 0, 0, dz_height + dz_flatness });

            return ScrewToHomogeneous(screw);
        }

        // 丝杠误差
        private Matrix<double> GetBallScrewErrorMatrix()
        {
            double dx_ep = parameters.k[32] * parameters.t[20] * parameters.X_position / parameters.screw_length;
            double dx_v2pi = 0.5 * parameters.t[21] * Math.Sin(2 * Math.PI * parameters.X_position / parameters.P_X);

            var screw = Vector<double>.Build.DenseOfArray(
                new double[] { 0, 0, 0, dx_ep + dx_v2pi, 0, 0 });

            return ScrewToHomogeneous(screw);
        }

        // 计算滑块理想和实际位置
        private void CalculateSliderPositions(
            out List<Vector<double>> idealPoints,
            out List<Vector<double>> actualPoints)
        {
            idealPoints = new List<Vector<double>>();
            actualPoints = new List<Vector<double>>();

            string[] sliderNames = { "L1", "L2", "R1", "R2" };
            double[] x_positions = {
                parameters.X_position + parameters.d_sliders,
                parameters.X_position,
                parameters.X_position + parameters.d_sliders,
                parameters.X_position
            };

            var T_bed_error = GetBedErrorMatrix();

            for (int i = 0; i < 4; i++)
            {
                double currentX = x_positions[i];
                string sliderName = sliderNames[i];

                // 变换矩阵
                var T_B_to_rail = (i < 2) ? // 左导轨
                    Matrix<double>.Build.DenseOfArray(new double[,] {
                        {1, 0, 0, 0},
                        {0, 1, 0, parameters.d_guide / 2},
                        {0, 0, 1, parameters.h_guide},
                        {0, 0, 0, 1}
                    }) :
                    Matrix<double>.Build.DenseOfArray(new double[,] {
                        {1, 0, 0, 0},
                        {0, 1, 0, -parameters.d_guide / 2},
                        {0, 0, 1, parameters.h_guide},
                        {0, 0, 0, 1}
                    });

                var T_rail_to_point = Matrix<double>.Build.DenseOfArray(new double[,] {
                    {1, 0, 0, currentX},
                    {0, 1, 0, 0},
                    {0, 0, 1, 0},
                    {0, 0, 0, 1}
                });

                var T_rail_to_slider = Matrix<double>.Build.DenseOfArray(new double[,] {
                    {1, 0, 0, 0},
                    {0, 1, 0, 0},
                    {0, 0, 1, parameters.slider_height},
                    {0, 0, 0, 1}
                });

                // 导轨误差
                var screw_rail = (i < 2) ?
                    GetLeftGuideRailScrew(currentX) :
                    GetRightGuideRailScrew(currentX);
                var T_rail_actual = ScrewToHomogeneous(screw_rail);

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
                var T_ideal = T_B_to_rail * T_rail_to_point * T_rail_to_slider;
                var T_actual = T_bed_error * T_B_to_rail * T_rail_to_point *
                              T_rail_actual * T_rail_to_slider * T_slider_error;

                // 计算顶部中心点
                var point = Vector<double>.Build.DenseOfArray(new double[] { 0, 0, 0, 1 });

                idealPoints.Add((T_ideal * point).SubVector(0, 3));
                actualPoints.Add((T_actual * point).SubVector(0, 3));
            }
        }

        // 计算X轴误差（最小二乘法）
        public XErrorComponents CalculateXErrors()
        {
            try
            {
                // 获取滑块点
                List<Vector<double>> idealPoints, actualPoints;
                CalculateSliderPositions(out idealPoints, out actualPoints);

                // 添加驱动点
                var T_screw_ideal = Matrix<double>.Build.DenseOfArray(new double[,] {
                    {1, 0, 0, parameters.X_position + parameters.d_sliders / 2},
                    {0, 1, 0, 0},
                    {0, 0, 1, parameters.h_guide + parameters.slider_height},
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

                return new XErrorComponents
                {
                    DxX = platform_error[0],
                    DyX = platform_error[1],
                    DzX = platform_error[2],
                    ExX = platform_error[3],
                    EyX = platform_error[4],
                    EzX = platform_error[5]
                };
            }
            catch (Exception ex)
            {
                // 如果计算出错，返回零值
                return new XErrorComponents
                {
                    DxX = 0,
                    DyX = 0,
                    DzX = 0,
                    ExX = 0,
                    EyX = 0,
                    EzX = 0
                };
            }
        }

        private Matrix<double> ScrewToHomogeneous(Vector<double> screw)
        {
            // 旋量到齐次变换矩阵
            double wx = screw[0];
            double wy = screw[1];
            double wz = screw[2];
            double vx = screw[3];
            double vy = screw[4];
            double vz = screw[5];

            // 计算旋转向量θ
            double theta = Math.Sqrt(wx * wx + wy * wy + wz * wz);

            if (theta < 1e-10)
            {
                // 小角度近似
                return Matrix<double>.Build.DenseOfArray(new double[,] {
                    {1, -wz, wy, vx},
                    {wz, 1, -wx, vy},
                    {-wy, wx, 1, vz},
                    {0, 0, 0, 1}
                });
            }
            else
            {
                // 罗德里格斯公式
                double wx_n = wx / theta;
                double wy_n = wy / theta;
                double wz_n = wz / theta;

                double cosTheta = Math.Cos(theta);
                double sinTheta = Math.Sin(theta);
                double versTheta = 1 - cosTheta;

                double R11 = cosTheta + wx_n * wx_n * versTheta;
                double R12 = wx_n * wy_n * versTheta - wz_n * sinTheta;
                double R13 = wx_n * wz_n * versTheta + wy_n * sinTheta;

                double R21 = wy_n * wx_n * versTheta + wz_n * sinTheta;
                double R22 = cosTheta + wy_n * wy_n * versTheta;
                double R23 = wy_n * wz_n * versTheta - wx_n * sinTheta;

                double R31 = wz_n * wx_n * versTheta - wy_n * sinTheta;
                double R32 = wz_n * wy_n * versTheta + wx_n * sinTheta;
                double R33 = cosTheta + wz_n * wz_n * versTheta;

                // 计算平移部分
                var wx_matrix = Matrix<double>.Build.DenseOfArray(new double[,] {
                    {0, -wz_n, wy_n},
                    {wz_n, 0, -wx_n},
                    {-wy_n, wx_n, 0}
                });

                var I = Matrix<double>.Build.DenseIdentity(3);
                var translation = (I * sinTheta + wx_matrix * versTheta + wx_matrix * wx_matrix * (theta - sinTheta)) *
                                 Vector<double>.Build.DenseOfArray(new double[] { vx, vy, vz }) / theta;

                return Matrix<double>.Build.DenseOfArray(new double[,] {
                    {R11, R12, R13, translation[0]},
                    {R21, R22, R23, translation[1]},
                    {R31, R32, R33, translation[2]},
                    {0, 0, 0, 1}
                });
            }
        }
    }
}