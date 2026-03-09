using System;
using System.Numerics;

namespace MainPage.Services
{
    /// <summary>
    /// 齿面误差计算 - 对应MATLAB的gearface_error_calculate_fast.m
    /// </summary>
    public class GearfaceErrorCalculator
    {
        // 几何误差计算委托
        public delegate double[] GeoErrorsFunc(double[] t, double k, double[] motionPosition);

        private readonly GeoErrorsFunc geoFunc;
        private readonly Func<double, double, double[]> rWormFunc;  // 齿面点函数
        private readonly Func<double, double, double[]> nWormFunc;  // 法向量函数
        private readonly Matrix4x4 T_gwi;  // 常数矩阵

        public GearfaceErrorCalculator(
            GeoErrorsFunc geoFunc,
            Func<double, double, double[]> rWormFunc,
            Func<double, double, double[]> nWormFunc,
            Matrix4x4 T_gwi)
        {
            this.geoFunc = geoFunc;
            this.rWormFunc = rWormFunc;
            this.nWormFunc = nWormFunc;
            this.T_gwi = T_gwi;
        }

        /// <summary>
        /// 计算齿面误差
        /// </summary>
        /// <returns>6维误差向量 [dx,dy,dz,dα,dβ,dγ]</returns>
        public double[] Calculate(
            double[] t_current,
            double k_current,
            double[] motion_position_val,
            double u_val,
            double Theta_val)
        {
            // 运动位置
            double X_val = motion_position_val[0];
            double Y_val = motion_position_val[1];
            double Z_val = motion_position_val[2];
            double A_val = motion_position_val[3];
            double C_val = motion_position_val[4];

            // 计算当前公差/随机性下的几何误差向量 (30×1)
            double[] geo_errors_values = geoFunc(t_current, k_current, motion_position_val);

            // 装配误差假定均为0
            double Szx = 0, Syx = 0, Syz = 0, DAy = 0, DAz = 0;
            double BetaAz = 0, GammaAy = 0, DCx = 0, DCy = 0;
            double AlphaCy = 0, BetaCx = 0;

            // 床身R几何误差模块
            Matrix4x4 TpRC = Matrix4x4.Identity;
            Matrix4x4 TpeRC = Matrix4x4.Identity;
            Matrix4x4 TmRC = Matrix4x4.Identity;
            Matrix4x4 TmeRC = Matrix4x4.Identity;
            Matrix4x4 TRe = TpRC * TpeRC * TmRC * TmeRC;

            // 旋转轴C轴几何误差模块
            Matrix4x4 TpCG = Matrix4x4.Identity;
            Matrix4x4 TpeCG = new Matrix4x4(
                1, 0, (float)BetaCx, (float)DCx,
                0, 1, (float)-AlphaCy, (float)DCy,
                (float)-BetaCx, (float)AlphaCy, 1, 0,
                0, 0, 0, 1
            );
            Matrix4x4 TmCG = new Matrix4x4(
                (float)Math.Cos(C_val), (float)-Math.Sin(C_val), 0, 0,
                (float)Math.Sin(C_val), (float)Math.Cos(C_val), 0, 0,
                0, 0, 1, 0,
                0, 0, 0, 1
            );
            Matrix4x4 TmeCG = new Matrix4x4(
                1, (float)-geo_errors_values[29], (float)geo_errors_values[28], (float)geo_errors_values[24],
                (float)geo_errors_values[29], 1, (float)-geo_errors_values[27], (float)geo_errors_values[25],
                (float)-geo_errors_values[28], (float)geo_errors_values[27], 1, (float)geo_errors_values[26],
                0, 0, 0, 1
            );
            Matrix4x4 TCe = TpCG * TpeCG * TmCG * TmeCG;

            // 直线轴X轴几何误差模块
            Matrix4x4 TpRX = Matrix4x4.Identity;
            Matrix4x4 TpeRX = Matrix4x4.Identity;
            Matrix4x4 TmRX = new Matrix4x4(
                1, 0, 0, (float)X_val,
                0, 1, 0, 0,
                0, 0, 1, 0,
                0, 0, 0, 1
            );
            Matrix4x4 TmeRX = new Matrix4x4(
                1, (float)-geo_errors_values[5], (float)geo_errors_values[4], (float)geo_errors_values[0],
                (float)geo_errors_values[5], 1, (float)-geo_errors_values[3], (float)geo_errors_values[1],
                (float)-geo_errors_values[4], (float)geo_errors_values[3], 1, (float)geo_errors_values[2],
                0, 0, 0, 1
            );
            Matrix4x4 TXe = TpRX * TpeRX * TmRX * TmeRX;

            // 直线轴Z轴几何误差模块
            Matrix4x4 TpXZ = Matrix4x4.Identity;
            Matrix4x4 TpeXZ = new Matrix4x4(
                1, 0, (float)Szx, 0,
                0, 1, 0, 0,
                (float)-Szx, 0, 1, 0,
                0, 0, 0, 1
            );
            Matrix4x4 TmXZ = new Matrix4x4(
                1, 0, 0, 0,
                0, 1, 0, 0,
                0, 0, 1, (float)Z_val,
                0, 0, 0, 1
            );
            Matrix4x4 TmeXZ = new Matrix4x4(
                1, (float)-geo_errors_values[17], (float)geo_errors_values[16], (float)geo_errors_values[12],
                (float)geo_errors_values[17], 1, (float)-geo_errors_values[15], (float)geo_errors_values[13],
                (float)-geo_errors_values[16], (float)geo_errors_values[15], 1, (float)geo_errors_values[14],
                0, 0, 0, 1
            );
            Matrix4x4 TZe = TpXZ * TpeXZ * TmXZ * TmeXZ;

            // 旋转轴A轴几何误差模块
            Matrix4x4 TpZA = Matrix4x4.Identity;
            Matrix4x4 TpeZA = new Matrix4x4(
                1, (float)-GammaAy, (float)BetaAz, 0,
                (float)GammaAy, 1, 0, (float)DAy,
                (float)-BetaAz, 0, 1, (float)DAz,
                0, 0, 0, 1
            );
            Matrix4x4 TmZA = new Matrix4x4(
                1, 0, 0, 0,
                0, (float)Math.Cos(A_val), (float)-Math.Sin(A_val), 0,
                0, (float)Math.Sin(A_val), (float)Math.Cos(A_val), 0,
                0, 0, 0, 1
            );
            Matrix4x4 TmeZA = new Matrix4x4(
                1, (float)-geo_errors_values[23], (float)geo_errors_values[22], (float)geo_errors_values[18],
                (float)geo_errors_values[23], 1, (float)-geo_errors_values[21], (float)geo_errors_values[19],
                (float)-geo_errors_values[22], (float)geo_errors_values[21], 1, (float)geo_errors_values[20],
                0, 0, 0, 1
            );
            Matrix4x4 TAe = TpZA * TpeZA * TmZA * TmeZA;

            // 直线轴Y轴几何误差模块
            Matrix4x4 TpAY = Matrix4x4.Identity;
            Matrix4x4 TpeAY = new Matrix4x4(
                1, (float)-Syx, 0, 0,
                (float)Syx, 1, (float)-Syz, 0,
                0, (float)Syz, 1, 0,
                0, 0, 0, 1
            );
            Matrix4x4 TmAY = new Matrix4x4(
                1, 0, 0, 0,
                0, 1, 0, (float)Y_val,
                0, 0, 1, 0,
                0, 0, 0, 1
            );
            Matrix4x4 TmeAY = new Matrix4x4(
                1, (float)-geo_errors_values[11], (float)geo_errors_values[10], (float)geo_errors_values[6],
                (float)geo_errors_values[11], 1, (float)-geo_errors_values[9], (float)geo_errors_values[7],
                (float)-geo_errors_values[10], (float)geo_errors_values[9], 1, (float)geo_errors_values[8],
                0, 0, 0, 1
            );
            Matrix4x4 TYe = TpAY * TpeAY * TmAY * TmeAY;

            // 刀具P几何误差模块
            Matrix4x4 TpYP = Matrix4x4.Identity;
            Matrix4x4 TpeYP = Matrix4x4.Identity;
            Matrix4x4 TmYP = Matrix4x4.Identity;
            Matrix4x4 TmeYP = Matrix4x4.Identity;
            Matrix4x4 TPe = TpYP * TpeYP * TmYP * TmeYP;

            // 理想运动模型
            Matrix4x4 TRGi = TpRC * TmRC * TpCG * TmCG;
            Matrix4x4 TRPi = TpRX * TmRX * TpXZ * TmXZ * TpZA * TmZA * TpAY * TmAY * TpYP * TmYP;

            Matrix4x4 TGPi = Invert(TRGi) * TRPi;

            // 实际运动模型
            Matrix4x4 TRGr = TRe * TCe;
            Matrix4x4 TRPr = TRe * TXe * TZe * TAe * TYe * TPe;
            Matrix4x4 TGPr = Invert(TRGr) * TRPr;

            // 获取当前u,Theta下的齿面点
            double[] r_w = rWormFunc(u_val, Theta_val);
            double[] n_w = nWormFunc(u_val, Theta_val);

            Vector4 r_w_vec = new Vector4((float)r_w[0], (float)r_w[1], (float)r_w[2], 1);
            Vector4 n_w_vec = new Vector4((float)n_w[0], (float)n_w[1], (float)n_w[2], 0);

            // 计算理想和实际齿面位姿
            Vector4 r_ideal_vec = Vector4.Transform(Vector4.Transform(r_w_vec, T_gwi), TGPi);
            Vector4 r_actual_vec = Vector4.Transform(Vector4.Transform(r_w_vec, T_gwi), TGPr);
            Vector4 n_ideal_vec = Vector4.Transform(Vector4.Transform(n_w_vec, T_gwi), TGPi);
            Vector4 n_actual_vec = Vector4.Transform(Vector4.Transform(n_w_vec, T_gwi), TGPr);

            // 位置误差和角度误差
            double[] pos_err = new double[3]
            {
                r_actual_vec.X - r_ideal_vec.X,
                r_actual_vec.Y - r_ideal_vec.Y,
                r_actual_vec.Z - r_ideal_vec.Z
            };

            double[] ang_err = new double[3]
            {
                n_actual_vec.X - n_ideal_vec.X,
                n_actual_vec.Y - n_ideal_vec.Y,
                n_actual_vec.Z - n_ideal_vec.Z
            };

            // 输出6维向量
            return new double[]
            {
                pos_err[0], pos_err[1], pos_err[2],
                ang_err[0], ang_err[1], ang_err[2]
            };
        }

        private static Matrix4x4 Invert(Matrix4x4 m)
        {
            Matrix4x4 inv;
            Matrix4x4.Invert(m, out inv);
            return inv;
        }
    }
}