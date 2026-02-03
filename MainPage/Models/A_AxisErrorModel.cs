using System;
using MathNet.Numerics;
using MathNet.Numerics.LinearAlgebra;

namespace MainPage.Models
{
    public class A_AxisErrorModel
    {
        // 参数类
        public class AParameters
        {
            public double t1_A, t2_A, t3_A, t4_A, t5_A, t6_A, t7_A;
            public double k1_A, k2_A, k3_A, k4_A, k5_A, k6_A, k7_A, k8_A, k9_A, k10_A, k11_A, k12_A;
            public double A_angle; // 旋转角度
            public double longth_motor_y = 500;
            public double width_motor_z = 500;
            public double L_Adriveaix = 500;
            public double R_Aaix = 400;
            public double height_horizontal_plate = 500;
            public double diameter_horizontal_plate = 500;
        }

        public class AErrorComponents
        {
            public double ExA, EyA, EzA;  // 角度误差 (rad)
            public double DxA, DyA, DzA;  // 位置误差 (mm)
        }

        private AParameters parameters;
        private Random random;

        public A_AxisErrorModel(AParameters parameters)
        {
            this.parameters = parameters;
            this.random = new Random();
        }

        // 小旋量转换为齐次变换矩阵
        private Matrix<double> ScrewToHomogeneous(Vector<double> screw)
        {
            // screw = [ωx, ωy, ωz, vx, vy, vz]
            var R = Matrix<double>.Build.DenseIdentity(3);
            var p = Vector<double>.Build.Dense(3);

            // 对于微小旋转，R ≈ I + [ω]×
            if (screw.SubVector(0, 3).L2Norm() > 0)
            {
                var omega = screw.SubVector(0, 3);
                var theta = omega.L2Norm();
                var k = omega / theta;

                // Rodrigues 旋转公式
                var K = Matrix<double>.Build.DenseOfArray(new double[,] {
                    {0, -k[2], k[1]},
                    {k[2], 0, -k[0]},
                    {-k[1], k[0], 0}
                });

                R = Matrix<double>.Build.DenseIdentity(3)
                    + Math.Sin(theta) * K
                    + (1 - Math.Cos(theta)) * K * K;

                p = screw.SubVector(3, 3);
            }

            // 构建齐次变换矩阵
            var T = Matrix<double>.Build.Dense(4, 4);
            T.SetSubMatrix(0, 0, R);
            T.SetSubMatrix(0, 3, p.ToColumnMatrix());
            T[3, 0] = 0; T[3, 1] = 0; T[3, 2] = 0; T[3, 3] = 1;

            return T;
        }

        // 电机安装面误差
        private Matrix<double> GetMotorErrorMatrix()
        {
            // 高度公差
            double dx_motor_height = parameters.k1_A * parameters.t1_A;
            var screw_motor_height = Vector<double>.Build.DenseOfArray(
                new double[] { 0, 0, 0, dx_motor_height, 0, 0 });

            // 平面度
            double dx_motor_flatness = parameters.k2_A * parameters.t2_A;
            double Ey_motor_flatness = parameters.k3_A * (parameters.t2_A / parameters.width_motor_z);
            double Ez_motor_flatness = parameters.k4_A * (parameters.t2_A / parameters.longth_motor_y);
            var screw_motor_flatness = Vector<double>.Build.DenseOfArray(
                new double[] {0, Ey_motor_flatness, Ez_motor_flatness,
                             dx_motor_flatness, 0, 0});

            var screw_motor = screw_motor_height + screw_motor_flatness;
            return ScrewToHomogeneous(screw_motor);
        }

        // 传动轴误差
        private Matrix<double> GetDriveAxleErrorMatrix()
        {
            // 直径公差
            double dy_diameter = parameters.k5_A * parameters.t3_A;
            double dz_diameter = parameters.k6_A * parameters.t3_A;
            var screw_diameter = Vector<double>.Build.DenseOfArray(
                new double[] { 0, 0, 0, 0, dy_diameter, dz_diameter });

            // 径向跳动
            double Aaix_e = parameters.k7_A * parameters.t4_A / 2.0;
            double Aaix_initial_phase = random.NextDouble() * 2 * Math.PI;
            double dy_radial = Aaix_e * Math.Cos(Aaix_initial_phase);
            double dz_radial = Aaix_e * Math.Sin(Aaix_initial_phase);
            var screw_radial = Vector<double>.Build.DenseOfArray(
                new double[] { 0, 0, 0, 0, dy_radial, dz_radial });

            // 轴向跳动
            double Aaix_phi_a = random.NextDouble() * 2 * Math.PI;
            double Aaix_omega_tilt = (parameters.k8_A * parameters.t5_A) / (2 * parameters.R_Aaix);
            double Ey_axial = Aaix_omega_tilt * Math.Cos(Aaix_phi_a);
            double Ez_axial = Aaix_omega_tilt * Math.Sin(Aaix_phi_a);
            var screw_axial = Vector<double>.Build.DenseOfArray(
                new double[] { 0, Ey_axial, Ez_axial, 0, 0, 0 });

            var screw_total = screw_diameter + screw_radial + screw_axial;
            return ScrewToHomogeneous(screw_total);
        }

        // 横向托板误差
        private Matrix<double> GetHorizontalPlateErrorMatrix()
        {
            // 高度公差
            double dx_height = parameters.k9_A * parameters.t6_A;
            var screw_height = Vector<double>.Build.DenseOfArray(
                new double[] { dx_height, 0, 0, 0, 0, 0 });

            // 平面度
            double dx_flatness = parameters.k10_A * parameters.t7_A;
            double Ey_flatness = parameters.k11_A * (parameters.t7_A / parameters.diameter_horizontal_plate);
            double Ez_flatness = parameters.k12_A * (parameters.t7_A / parameters.diameter_horizontal_plate);
            var screw_flatness = Vector<double>.Build.DenseOfArray(
                new double[] { 0, Ey_flatness, Ez_flatness, dx_flatness, 0, 0 });

            var screw_total = screw_height + screw_flatness;
            return ScrewToHomogeneous(screw_total);
        }

        // 计算A轴6自由度误差
        public AErrorComponents CalculateAErrors()
        {
            // 理想变换矩阵
            var TMS_DA = Matrix<double>.Build.DenseOfArray(new double[,] {
                {1, 0, 0, parameters.L_Adriveaix / 2},
                {0, Math.Cos(parameters.A_angle), -Math.Sin(parameters.A_angle), 0},
                {0, Math.Sin(parameters.A_angle), Math.Cos(parameters.A_angle), 0},
                {0, 0, 0, 1}
            });

            var TDA_HS = Matrix<double>.Build.DenseOfArray(new double[,] {
                {1, 0, 0, parameters.L_Adriveaix / 2 + parameters.height_horizontal_plate},
                {0, 1, 0, 0},
                {0, 0, 1, 0},
                {0, 0, 0, 1}
            });

            // 实际变换矩阵
            var T_motor_error = GetMotorErrorMatrix();
            var T_drive_error = GetDriveAxleErrorMatrix();
            var T_plate_error = GetHorizontalPlateErrorMatrix();

            var ideal_T = TMS_DA * TDA_HS;
            var actual_T = T_motor_error * TMS_DA * T_drive_error * TDA_HS * T_plate_error;

            // 误差矩阵
            var T_error = ideal_T.Inverse() * actual_T;

            // 提取位置误差
            var position_error = T_error.Column(3).SubVector(0, 3);

            // 提取姿态误差（微小旋转近似）
            var R_error = T_error.SubMatrix(0, 3, 0, 3);

            var errors = new AErrorComponents
            {
                DxA = position_error[0],
                DyA = position_error[1],
                DzA = position_error[2],
                ExA = 0.5 * (R_error[2, 1] - R_error[1, 2]),
                EyA = 0.5 * (R_error[0, 2] - R_error[2, 0]),
                EzA = 0.5 * (R_error[1, 0] - R_error[0, 1])
            };

            return errors;
        }
    }
}