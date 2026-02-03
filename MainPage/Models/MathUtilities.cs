using MathNet.Numerics.LinearAlgebra;
using System;

namespace MainPage.Models
{
    public static class MathUtilities
    {
        // 旋量转齐次变换矩阵
        public static Matrix<double> ScrewToHomogeneousTransform(Vector<double> screw)
        {
            // screw = [ωx, ωy, ωz, vx, vy, vz]
            double wx = screw[0], wy = screw[1], wz = screw[2];
            double vx = screw[3], vy = screw[4], vz = screw[5];

            double theta = Math.Sqrt(wx * wx + wy * wy + wz * wz);

            if (theta < 1e-10) // 纯平移
            {
                return Matrix<double>.Build.DenseOfArray(new double[,] {
                    {1, 0, 0, vx},
                    {0, 1, 0, vy},
                    {0, 0, 1, vz},
                    {0, 0, 0, 1}
                });
            }

            // 归一化旋转轴
            double kx = wx / theta;
            double ky = wy / theta;
            double kz = wz / theta;

            // Rodrigues 公式
            double c = Math.Cos(theta);
            double s = Math.Sin(theta);
            double v = 1 - c;

            var R = Matrix<double>.Build.DenseOfArray(new double[,] {
                {kx * kx * v + c, kx * ky * v - kz * s, kx * kz * v + ky * s},
                {kx * ky * v + kz * s, ky * ky * v + c, ky * kz * v - kx * s},
                {kx * kz * v - ky * s, ky * kz * v + kx * s, kz * kz * v + c}
            });

            // 平移部分
            var I = Matrix<double>.Build.DenseIdentity(3);
            var K = Matrix<double>.Build.DenseOfArray(new double[,] {
                {0, -kz, ky},
                {kz, 0, -kx},
                {-ky, kx, 0}
            });

            var KK = K * K;
            var A = I * theta + K * (1 - c) + KK * (theta - s);

            var translation = A * Vector<double>.Build.DenseOfArray(new double[] { vx, vy, vz }) / theta;

            // 构建齐次变换矩阵
            var T = Matrix<double>.Build.Dense(4, 4);
            T.SetSubMatrix(0, 0, R);
            T[0, 3] = translation[0];
            T[1, 3] = translation[1];
            T[2, 3] = translation[2];
            T[3, 3] = 1;

            return T;
        }

        // 提取旋转矩阵的欧拉角（微小旋转近似）
        public static Vector<double> ExtractSmallAngles(Matrix<double> R)
        {
            return Vector<double>.Build.DenseOfArray(new double[] {
                0.5 * (R[2, 1] - R[1, 2]),
                0.5 * (R[0, 2] - R[2, 0]),
                0.5 * (R[1, 0] - R[0, 1])
            });
        }
    }
}