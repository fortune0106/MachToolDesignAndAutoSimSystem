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

        // 滑块误差
        private Matrix<double> GetSliderErrorMatrix(string sliderName)
        {
            int index = 0;
            switch (sliderName)
            {
                case "L1": index = 0; break;
                case "L2": index = 4; break;
                case "R1": index = 8; break;
                case "R2": index = 12; break;
            }

            double dz_height = parameters.k[16 + index] * parameters.t[12 + index];
            double dz_flatness = parameters.k[17 + index] * parameters.t[13 + index];
            double Ex_flatness = parameters.k[18 + index] * parameters.t[13 + index] / parameters.slider_longth_y;
            double Ey_flatness = parameters.k[19 + index] * parameters.t[13 + index] / parameters.slider_longth_x;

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

                // 滑块误差
                var T_slider_error = GetSliderErrorMatrix(sliderName);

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

        private Matrix<double> ScrewToHomogeneous(Vector<double> screw)
        {
            // 实现略，同A轴
            // 实际实现应包含完整的旋量转齐次变换逻辑
            return Matrix<double>.Build.DenseIdentity(4);
        }
    }
}