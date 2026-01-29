// GearAccuracyAnalyzer.cs
using MainPage.Models;
using System;
using System.Linq;

namespace MainPage.ViewModels
{
    public class GearAccuracyAnalyzerModel
    {
        public ErrorAnalysisResult Analyze(GearParameters gearParams, MachineErrors machineErrors, bool isForwardMode)
        {
            // 1. 计算齿轮基本参数
            double beta = 18.0 * Math.PI / 180.0; // 螺旋角18度转弧度
            double alpha_n = 20.0 * Math.PI / 180.0; // 法向压力角20度转弧度

            // 计算端面压力角和基圆半径
            double alpha_t = Math.Atan(Math.Tan(alpha_n) / Math.Cos(beta));
            double rb = gearParams.Module * gearParams.TeethNumber * Math.Cos(alpha_t) / (2 * Math.Cos(beta));

            // 2. 定义分析点网格
            int numPoints = 5;
            double[] u = Linspace(0, Math.Tan(Math.Acos(rb / (rb + 2 * gearParams.Module))), numPoints);
            double[] theta = Linspace(0, 50 / (gearParams.Module * gearParams.TeethNumber / (2 * Math.Sin(beta))), numPoints);

            // 3. 初始化误差矩阵
            double[,] positionErrors = new double[numPoints, numPoints];
            double[,] angleErrors = new double[numPoints, numPoints];
            double[,] totalErrors = new double[numPoints, numPoints];

            // 4. 在网格点上计算误差
            for (int i = 0; i < numPoints; i++)
            {
                for (int j = 0; j < numPoints; j++)
                {
                    // 计算理想位置和实际位置
                    var idealPos = CalculateIdealPosition(u[i], theta[j], gearParams);
                    var actualPos = CalculateActualPosition(u[i], theta[j], gearParams, machineErrors);

                    // 计算位置误差
                    double dx = actualPos.X - idealPos.X;
                    double dy = actualPos.Y - idealPos.Y;
                    double dz = actualPos.Z - idealPos.Z;

                    positionErrors[i, j] = Math.Sqrt(dx * dx + dy * dy + dz * dz);

                    // 计算角度误差
                    var idealNormal = CalculateIdealNormal(u[i], theta[j], gearParams);
                    var actualNormal = CalculateActualNormal(u[i], theta[j], gearParams, machineErrors);

                    angleErrors[i, j] = CalculateAngleBetweenVectors(idealNormal, actualNormal);

                    // 总误差（可以加权计算）
                    totalErrors[i, j] = positionErrors[i, j] + angleErrors[i, j] * 0.1; // 角度误差权重0.1
                }
            }

            // 5. 计算结果统计
            return new ErrorAnalysisResult
            {
                PositionErrors = positionErrors,
                AngleErrors = angleErrors,
                TotalErrors = totalErrors,
                MaxError = totalErrors.Cast<double>().Max(),
                MinError = totalErrors.Cast<double>().Min(),
                AverageError = totalErrors.Cast<double>().Average(),
                IsForwardMode = isForwardMode,
                AnalysisSummary = GenerateSummary(gearParams, totalErrors)
            };
        }

        private Vector3D CalculateIdealPosition(double u, double theta, GearParameters gearParams)
        {
            // 实现MATLAB中的理想位置计算
            double beta = 18.0 * Math.PI / 180.0;
            double alpha_n = 20.0 * Math.PI / 180.0;
            double alpha_t = Math.Atan(Math.Tan(alpha_n) / Math.Cos(beta));
            double rb = gearParams.Module * gearParams.TeethNumber * Math.Cos(alpha_t) / (2 * Math.Cos(beta));

            double sigma0 = Math.PI / (2 * gearParams.TeethNumber) - (Math.Tan(alpha_t) - alpha_t);

            // 渐开线坐标
            double x = rb * Math.Cos(sigma0 + u) + rb * u * Math.Sin(sigma0 + u);
            double y = rb * Math.Sin(sigma0 + u) - rb * u * Math.Cos(sigma0 + u);

            // 螺旋变换
            double p = gearParams.Module * gearParams.TeethNumber / (2 * Math.Sin(beta));

            double x_gear = x * Math.Cos(theta) - y * Math.Sin(theta);
            double y_gear = x * Math.Sin(theta) + y * Math.Cos(theta);
            double z_gear = p * theta;

            return new Vector3D(x_gear, y_gear, z_gear);
        }

        private Vector3D CalculateActualPosition(double u, double theta, GearParameters gearParams, MachineErrors errors)
        {
            // 基于几何误差模型计算实际位置
            var idealPos = CalculateIdealPosition(u, theta, gearParams);

            // 应用几何误差影响
            // 这里简化处理，实际应根据MATLAB的误差传递模型
            double errorX = errors.DxX + errors.EyX * idealPos.Z - errors.EzX * idealPos.Y;
            double errorY = errors.DyX + errors.EzX * idealPos.X - errors.ExX * idealPos.Z;
            double errorZ = errors.DzX + errors.ExX * idealPos.Y - errors.EyX * idealPos.X;

            return new Vector3D(
                idealPos.X + errorX,
                idealPos.Y + errorY,
                idealPos.Z + errorZ
            );
        }

        private Vector3D CalculateIdealNormal(double u, double theta, GearParameters gearParams)
        {
            // 计算理想法向量
            return new Vector3D(0, 0, 1); // 简化处理
        }

        private Vector3D CalculateActualNormal(double u, double theta, GearParameters gearParams, MachineErrors errors)
        {
            // 计算考虑误差的法向量
            var idealNormal = CalculateIdealNormal(u, theta, gearParams);

            // 应用角度误差
            return new Vector3D(
                idealNormal.X + errors.ExX,
                idealNormal.Y + errors.EyX,
                idealNormal.Z + errors.EzX
            );
        }

        private double CalculateAngleBetweenVectors(Vector3D v1, Vector3D v2)
        {
            double dot = v1.X * v2.X + v1.Y * v2.Y + v1.Z * v2.Z;
            double mag1 = Math.Sqrt(v1.X * v1.X + v1.Y * v1.Y + v1.Z * v1.Z);
            double mag2 = Math.Sqrt(v2.X * v2.X + v2.Y * v2.Y + v2.Z * v2.Z);

            double cosAngle = dot / (mag1 * mag2);

            // 使用自定义的 Clamp 方法
            cosAngle = MathHelper.Clamp(cosAngle, -1.0, 1.0);

            return Math.Acos(cosAngle);
        }

        private string GenerateSummary(GearParameters gearParams, double[,] errors)
        {
            double maxError = errors.Cast<double>().Max() * 1000; // 转换为μm
            double targetError = gearParams.TargetPitchError;

            if (maxError <= targetError)
            {
                return string.Format("✅ 精度满足要求\n最大齿面误差: {0:F2}μm ≤ 目标值: {1:F2}μm", maxError, targetError);
            }
            else
            {
                return string.Format("⚠️ 精度不满足要求\n最大齿面误差: {0:F2}μm > 目标值: {1:F2}μm\n建议调整机床几何误差参数", maxError, targetError);
            }
        }

        private double[] Linspace(double start, double end, int count)
        {
            double[] result = new double[count];
            double step = (end - start) / (count - 1);

            for (int i = 0; i < count; i++)
            {
                result[i] = start + i * step;
            }

            return result;
        }
    }

    public struct Vector3D
    {
        public double X { get; }
        public double Y { get; }
        public double Z { get; }

        public Vector3D(double x, double y, double z)
        {
            X = x;
            Y = y;
            Z = z;
        }
    }

    // 添加这个扩展方法或工具类
    public static class MathHelper
    {
        public static double Clamp(double value, double min, double max)
        {
            if (value < min)
                return min;
            if (value > max)
                return max;
            return value;
        }

        public static int Clamp(int value, int min, int max)
        {
            if (value < min)
                return min;
            if (value > max)
                return max;
            return value;
        }

        public static float Clamp(float value, float min, float max)
        {
            if (value < min)
                return min;
            if (value > max)
                return max;
            return value;
        }
    }
}