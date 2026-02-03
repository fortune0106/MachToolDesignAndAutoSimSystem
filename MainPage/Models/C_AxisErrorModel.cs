using System;
using MathNet.Numerics.LinearAlgebra;

namespace MainPage.Models
{
    public class C_AxisErrorModel
    {
        public class CParameters
        {
            // 公差参数
            public double t1_C, t2_C, t3_C, t4_C, t5_C, t6_C, t7_C, t8_C, t9_C;
            public double k1_C, k2_C, k3_C, k4_C, k5_C, k6_C, k7_C, k8_C, k9_C, k10_C,
                         k11_C, k12_C, k13_C, k14_C, k15_C, k16_C;

            // 几何参数
            public double longth_bed_x = 2860, width_bed_y = 1500;
            public double longth_WM_x = 1000, width_WM_y = 500;
            public double height_axisplatform = 40;
            public double R_Caix = 200;
            public double L_Caix = 500;
            public double height_workplatform = 40;
            public double diameter_workplatform = 300;
            public double C_angle; // C轴旋转角度
        }

        public class CErrorComponents
        {
            public double ExC, EyC, EzC;
            public double DxC, DyC, DzC;
        }

        private CParameters parameters;
        private Random random;

        public C_AxisErrorModel(CParameters parameters)
        {
            this.parameters = parameters;
            this.random = new Random();
        }

        // 小旋量转齐次变换矩阵
        private Matrix<double> ScrewToHomogeneous(Vector<double> screw)
        {
            // screw = [ωx, ωy, ωz, vx, vy, vz]
            double wx = screw[0], wy = screw[1], wz = screw[2];
            double vx = screw[3], vy = screw[4], vz = screw[5];

            double theta = Math.Sqrt(wx * wx + wy * wy + wz * wz);

            if (theta < 1e-10) // 纯平移或微小旋量
            {
                // 对于微小旋量，使用近似
                var transformMatrix = Matrix<double>.Build.DenseIdentity(4);
                transformMatrix[0, 3] = vx;
                transformMatrix[1, 3] = vy;
                transformMatrix[2, 3] = vz;

                // 微小旋转近似
                if (theta > 1e-15)
                {
                    transformMatrix[0, 1] = -wz;
                    transformMatrix[0, 2] = wy;
                    transformMatrix[1, 0] = wz;
                    transformMatrix[1, 2] = -wx;
                    transformMatrix[2, 0] = -wy;
                    transformMatrix[2, 1] = wx;

                    // 保持旋转矩阵的正交性（近似）
                    for (int i = 0; i < 3; i++)
                    {
                        transformMatrix[i, i] = 1;
                    }
                }

                return transformMatrix;
            }

            // 归一化旋转轴
            double kx = wx / theta;
            double ky = wy / theta;
            double kz = wz / theta;

            // Rodrigues 旋转公式
            double c = Math.Cos(theta);
            double s = Math.Sin(theta);
            double v = 1 - c;

            // 旋转矩阵
            var rotationMatrix = Matrix<double>.Build.DenseOfArray(new double[,] {
                {kx * kx * v + c,      kx * ky * v - kz * s, kx * kz * v + ky * s},
                {kx * ky * v + kz * s, ky * ky * v + c,      ky * kz * v - kx * s},
                {kx * kz * v - ky * s, ky * kz * v + kx * s, kz * kz * v + c}
            });

            // 计算平移向量（使用旋量理论的指数映射）
            var identityMatrix = Matrix<double>.Build.DenseIdentity(3);
            var KMatrix = Matrix<double>.Build.DenseOfArray(new double[,] {
                {0, -kz, ky},
                {kz, 0, -kx},
                {-ky, kx, 0}
            });

            var KKMatrix = KMatrix * KMatrix;
            var AMatrix = identityMatrix * theta + KMatrix * (1 - c) + KKMatrix * (theta - s);

            var vVector = Vector<double>.Build.DenseOfArray(new double[] { vx, vy, vz });
            var translation = (AMatrix * vVector) / theta;

            // 构建齐次变换矩阵
            var homogeneousMatrix = Matrix<double>.Build.Dense(4, 4);
            homogeneousMatrix.SetSubMatrix(0, 0, rotationMatrix);
            homogeneousMatrix[0, 3] = translation[0];
            homogeneousMatrix[1, 3] = translation[1];
            homogeneousMatrix[2, 3] = translation[2];
            homogeneousMatrix[3, 0] = 0;
            homogeneousMatrix[3, 1] = 0;
            homogeneousMatrix[3, 2] = 0;
            homogeneousMatrix[3, 3] = 1;

            return homogeneousMatrix;
        }

        // 床身误差
        private Matrix<double> GetBedErrorMatrix()
        {
            double dz_bed_height = parameters.k1_C * parameters.t1_C;
            var screw_height = Vector<double>.Build.DenseOfArray(
                new double[] { 0, 0, 0, 0, 0, dz_bed_height });

            double dz_bed_flatness = parameters.k2_C * parameters.t2_C;
            double Ex_bed_flatness = parameters.k3_C * (parameters.t2_C / parameters.width_bed_y);
            double Ey_bed_flatness = parameters.k4_C * (parameters.t2_C / parameters.longth_bed_x);
            var screw_flatness = Vector<double>.Build.DenseOfArray(
                new double[] { Ex_bed_flatness, Ey_bed_flatness, 0, 0, 0, dz_bed_flatness });

            var screw_total = screw_height + screw_flatness;
            return ScrewToHomogeneous(screw_total);
        }

        // 转轴安装台误差
        private Matrix<double> GetWheelMountErrorMatrix()
        {
            double dz_height = parameters.k5_C * parameters.t3_C;
            var screw_height = Vector<double>.Build.DenseOfArray(
                new double[] { 0, 0, 0, 0, 0, dz_height });

            double dz_flatness = parameters.k6_C * parameters.t4_C;
            double Ex_flatness = parameters.k7_C * (parameters.t4_C / parameters.width_WM_y);
            double Ey_flatness = parameters.k8_C * (parameters.t4_C / parameters.longth_WM_x);
            var screw_flatness = Vector<double>.Build.DenseOfArray(
                new double[] { Ex_flatness, Ey_flatness, 0, 0, 0, dz_flatness });

            var screw_total = screw_height + screw_flatness;
            return ScrewToHomogeneous(screw_total);
        }

        // 芯轴误差
        private Matrix<double> GetCoreAxleErrorMatrix()
        {
            // 直径公差
            double dx_diameter = parameters.k9_C * (parameters.t5_C / 2);
            double dy_diameter = parameters.k10_C * (parameters.t5_C / 2);
            var screw_diameter = Vector<double>.Build.DenseOfArray(
                new double[] { 0, 0, 0, dx_diameter, dy_diameter, 0 });

            // 径向跳动
            double Caix_e = parameters.k11_C * parameters.t6_C / 2;
            double Caix_initial_phase = random.NextDouble() * 2 * Math.PI;
            double dx_radial = Caix_e * Math.Cos(Caix_initial_phase);
            double dy_radial = Caix_e * Math.Sin(Caix_initial_phase);
            var screw_radial = Vector<double>.Build.DenseOfArray(
                new double[] { 0, 0, 0, dx_radial, dy_radial, 0 });

            // 轴向跳动
            double Caix_phi_a = random.NextDouble() * 2 * Math.PI;
            double Caix_omega_tilt = (parameters.k12_C * parameters.t7_C) / (2 * parameters.R_Caix);
            double Ex_axial = Caix_omega_tilt * Math.Cos(Caix_phi_a);
            double Ey_axial = Caix_omega_tilt * Math.Sin(Caix_phi_a);
            var screw_axial = Vector<double>.Build.DenseOfArray(
                new double[] { Ex_axial, Ey_axial, 0, 0, 0, 0 });

            var screw_total = screw_diameter + screw_radial + screw_axial;
            return ScrewToHomogeneous(screw_total);
        }

        // 工作台误差
        private Matrix<double> GetWorkPlatformErrorMatrix()
        {
            double dz_height = parameters.k13_C * parameters.t8_C;
            var screw_height = Vector<double>.Build.DenseOfArray(
                new double[] { 0, 0, 0, 0, 0, dz_height });

            double dz_flatness = parameters.k14_C * parameters.t9_C;
            double Ex_flatness = parameters.k15_C * (parameters.t9_C / parameters.diameter_workplatform);
            double Ey_flatness = parameters.k16_C * (parameters.t9_C / parameters.diameter_workplatform);
            var screw_flatness = Vector<double>.Build.DenseOfArray(
                new double[] { Ex_flatness, Ey_flatness, 0, 0, 0, dz_flatness });

            var screw_total = screw_height + screw_flatness;
            return ScrewToHomogeneous(screw_total);
        }

        // 计算C轴误差
        public CErrorComponents CalculateCErrors()
        {
            // 理想变换矩阵
            var TBM_Matrix = Matrix<double>.Build.DenseOfArray(new double[,] {
                {1, 0, 0, 0},
                {0, 1, 0, 0},
                {0, 0, 1, parameters.height_axisplatform},
                {0, 0, 0, 1}
            });

            var TMA_Matrix = Matrix<double>.Build.DenseOfArray(new double[,] {
                {Math.Cos(parameters.C_angle), -Math.Sin(parameters.C_angle), 0, 0},
                {Math.Sin(parameters.C_angle), Math.Cos(parameters.C_angle), 0, 0},
                {0, 0, 1, parameters.L_Caix / 2},
                {0, 0, 0, 1}
            });

            var TAW_Matrix = Matrix<double>.Build.DenseOfArray(new double[,] {
                {1, 0, 0, 0},
                {0, 1, 0, 0},
                {0, 0, 1, parameters.L_Caix / 2 + parameters.height_workplatform},
                {0, 0, 0, 1}
            });

            // 实际变换矩阵
            var T_bed_error = GetBedErrorMatrix();
            var T_WM_error = GetWheelMountErrorMatrix();
            var T_Caix_error = GetCoreAxleErrorMatrix();
            var T_workplatform_error = GetWorkPlatformErrorMatrix();

            var idealTransform = TBM_Matrix * TMA_Matrix * TAW_Matrix;
            var actualTransform = T_bed_error * TBM_Matrix * T_WM_error *
                                 TMA_Matrix * T_Caix_error * TAW_Matrix * T_workplatform_error;

            // 误差矩阵
            var errorMatrix = idealTransform.Inverse() * actualTransform;

            // 提取误差
            var errors = new CErrorComponents
            {
                DxC = errorMatrix[0, 3],
                DyC = errorMatrix[1, 3],
                DzC = errorMatrix[2, 3]
            };

            var R_error = errorMatrix.SubMatrix(0, 3, 0, 3);

            // 微小旋转角度提取
            errors.ExC = 0.5 * (R_error[2, 1] - R_error[1, 2]);
            errors.EyC = 0.5 * (R_error[0, 2] - R_error[2, 0]);
            errors.EzC = 0.5 * (R_error[1, 0] - R_error[0, 1]);

            return errors;
        }
    }
}