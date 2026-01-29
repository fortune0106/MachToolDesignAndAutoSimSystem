using MainPage.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Input;

namespace MainPage.ViewModels
{
    public class AccuracyAllocationPageViewModel : ViewModelBase
    {
        private bool _isForward = true;
        private string _result = "等待计算...";
        private GearParameters _gearParams = new GearParameters();
        private MachineErrors _machineErrors = new MachineErrors();

        #region 模式选择

        public bool IsForward
        {
            get => _isForward;
            set => SetProperty(ref _isForward, value);
        }

        public bool IsReverse
        {
            get => !_isForward;
            set => SetProperty(ref _isForward, !value);
        }

        #endregion

        #region 参数绑定

        public GearParameters GearParams
        {
            get => _gearParams;
            set => SetProperty(ref _gearParams, value);
        }

        public MachineErrors MachineErrs
        {
            get => _machineErrors;
            set => SetProperty(ref _machineErrors, value);
        }

        #endregion

        #region 输出与命令

        public string Result
        {
            get => _result;
            set => SetProperty(ref _result, value);
        }

        public ICommand CalculateCommand { get; }

        #endregion

        public AccuracyAllocationPageViewModel()
        {
            CalculateCommand = new RelayCommand(ExecuteCalculate);
            SetDefaultValues();
        }

        #region 默认参数

        private void SetDefaultValues()
        {
            // ===== 齿轮 / 工艺参数 =====
            GearParams.GearAccuracyGrade = 6;
            GearParams.Module = 3.0;
            GearParams.TeethNumber = 20;
            GearParams.TargetPitchError = 10.0;

            GearParams.XAxisRepeat = 0.002;
            GearParams.CAxisAccuracy = 5.0;
            GearParams.SpindleRunout = 0.003;

            // ===== X 轴 =====
            MachineErrs.DxX = 0.001;
            MachineErrs.DyX = 0.0005;
            MachineErrs.DzX = 0.0008;
            MachineErrs.ExX = 1e-5;
            MachineErrs.EyX = 2e-5;
            MachineErrs.EzX = 1.5e-5;

            // ===== Z 轴 =====
            MachineErrs.DxZ = 0.0005;
            MachineErrs.DyZ = 0.0003;
            MachineErrs.DzZ = 0.0006;
            MachineErrs.ExZ = 8e-6;
            MachineErrs.EyZ = 1.2e-5;
            MachineErrs.EzZ = 1e-5;
            MachineErrs.Szx = 1e-4;

            // ===== Y 轴 =====
            MachineErrs.DxY = 0.0006;
            MachineErrs.DyY = 0.0004;
            MachineErrs.DzY = 0.0007;
            MachineErrs.ExY = 9e-6;
            MachineErrs.EyY = 1.1e-5;
            MachineErrs.EzY = 1e-5;
            MachineErrs.Syx = 1.5e-4;
            MachineErrs.Syz = 1.2e-4;

            // ===== A 轴 =====
            MachineErrs.DxA = 0.0004;
            MachineErrs.DyA = 0.0003;
            MachineErrs.DzA = 0.0005;
            MachineErrs.ExA = 7e-6;
            MachineErrs.EyA = 9e-6;
            MachineErrs.EzA = 8e-6;
            MachineErrs.DAy = 0.0002;
            MachineErrs.DAz = 0.0003;
            MachineErrs.BetaAz = 5e-6;
            MachineErrs.GammaAy = 4e-6;

            // ===== C 轴 =====
            MachineErrs.DxC = 0.0003;
            MachineErrs.DyC = 0.0002;
            MachineErrs.DzC = 0.0004;
            MachineErrs.ExC = 6e-6;
            MachineErrs.EyC = 8e-6;
            MachineErrs.EzC = 7e-6;
            MachineErrs.DCx = 0.0001;
            MachineErrs.DCy = 0.0002;
            MachineErrs.AlphaCy = 3e-6;
            MachineErrs.BetaCx = 4e-6;
        }

        #endregion

        #region 主计算入口

        private void ExecuteCalculate(object obj)
        {
            try
            {
                if (IsForward)
                    Result = ForwardAnalysis();
                else
                    Result = ReverseAllocation();
            }
            catch (Exception ex)
            {
                Result = $"❌ 计算异常：{ex.Message}";
            }
        }

        #endregion

        #region 正向精度预测

        private string ForwardAnalysis()
        {
            double m = GearParams.Module;
            double z = GearParams.TeethNumber;
            double r = m * z / 2.0;          // 分度圆半径
            double arcsec = Math.PI / 648000.0; // 角秒 → rad

            // ========= 直线轴 =========
            double errX =
                Abs(MachineErrs.DxX, MachineErrs.DyX, MachineErrs.DzX) +
                m * Abs(MachineErrs.ExX, MachineErrs.EyX, MachineErrs.EzX);

            double errY =
                Abs(MachineErrs.DxY, MachineErrs.DyY, MachineErrs.DzY) +
                m * Abs(MachineErrs.ExY, MachineErrs.EyY, MachineErrs.EzY);

            double errZ =
                Abs(MachineErrs.DxZ, MachineErrs.DyZ, MachineErrs.DzZ) +
                m * Abs(MachineErrs.ExZ, MachineErrs.EyZ, MachineErrs.EzZ);

            // ========= A轴（转角 + 偏置 + 安装）=========
            double errA =
                Abs(MachineErrs.DxA, MachineErrs.DyA, MachineErrs.DzA) +
                r * Abs(MachineErrs.ExA, MachineErrs.EyA, MachineErrs.EzA) +
                Abs(MachineErrs.DAy, MachineErrs.DAz) +
                r * Abs(MachineErrs.BetaAz, MachineErrs.GammaAy);

            // ========= C轴（最关键）=========
            double errC =
                Abs(MachineErrs.DxC, MachineErrs.DyC, MachineErrs.DzC) +
                r * Abs(MachineErrs.ExC, MachineErrs.EyC, MachineErrs.EzC) +
                Abs(MachineErrs.DCx, MachineErrs.DCy) +
                r * Abs(MachineErrs.AlphaCy, MachineErrs.BetaCx);

            // ========= 回转精度（页面值 arcsec）=========
            double errCAxis =
                r * GearParams.CAxisAccuracy * arcsec;

            // ========= 直线度 =========
            double errInstall =
                Abs(MachineErrs.Szx, MachineErrs.Syx, MachineErrs.Syz);

            // ========= 其他 =========
            double errSpindle = GearParams.SpindleRunout;
            double errRepeat = GearParams.XAxisRepeat;

            // ========= RSS 合成 =========
            double total =
                Math.Sqrt(
                    errX * errX +
                    errY * errY +
                    errZ * errZ +
                    errA * errA +
                    errC * errC +
                    errCAxis * errCAxis +
                    errInstall * errInstall +
                    errSpindle * errSpindle +
                    errRepeat * errRepeat
                );

            double totalUm = total * 1000.0;

            // ========= 输出 =========
            var sb = new StringBuilder();
            sb.AppendLine("=== 正向精度预测（完整参数）===");
            sb.AppendLine($"综合齿距误差：{totalUm.ToString("F2")} μm");
            sb.AppendLine($"目标齿距误差：{GearParams.TargetPitchError.ToString("F1")} μm");
            sb.AppendLine();
            sb.AppendLine($"判定结果：{(totalUm <= GearParams.TargetPitchError ? "✅ 满足" : "❌ 不满足")}");

            sb.AppendLine();
            sb.AppendLine("—— 主要误差贡献（μm）——");
            sb.AppendLine($"X轴：{(errX * 1000).ToString("F2")}");
            sb.AppendLine($"Y轴：{(errY * 1000).ToString("F2")}");
            sb.AppendLine($"Z轴：{(errZ * 1000).ToString("F2")}");
            sb.AppendLine($"A轴：{(errA * 1000).ToString("F2")}");
            sb.AppendLine($"C轴：{(errC * 1000).ToString("F2")}");
            sb.AppendLine($"C轴回转精度：{(errCAxis * 1000).ToString("F2")}");
            sb.AppendLine($"安装误差：{(errInstall * 1000).ToString("F2")}");
            sb.AppendLine($"主轴跳动：{(errSpindle * 1000).ToString("F2")}");
            sb.AppendLine($"重复定位：{(errRepeat * 1000).ToString("F2")}");

            return sb.ToString();
        }


        #endregion

        #region 逆向精度分配

        private string ReverseAllocation()
        {
            double target = GearParams.TargetPitchError / 1000.0; // μm → mm

            // ===== 权重系数 (经验/示例) =====
            // 按对总误差贡献比例分配（可优化）
            double wX = 0.25;
            double wY = 0.15;
            double wZ = 0.1;
            double wA = 0.15;
            double wC = 0.15;
            double wCAxis = 0.1;
            double wInstall = 0.05;
            double wSpindle = 0.03;
            double wRepeat = 0.02;

            // ===== 允许误差计算 =====
            double E_X = target * Math.Sqrt(wX);
            double E_Y = target * Math.Sqrt(wY);
            double E_Z = target * Math.Sqrt(wZ);
            double E_A = target * Math.Sqrt(wA);
            double E_C = target * Math.Sqrt(wC);
            double E_CAxis = target * Math.Sqrt(wCAxis);
            double E_Install = target * Math.Sqrt(wInstall);
            double E_Spindle = target * Math.Sqrt(wSpindle);
            double E_Repeat = target * Math.Sqrt(wRepeat);

            // ===== 输出 =====
            var sb = new StringBuilder();
            sb.AppendLine("=== 逆向精度分配 ===");
            sb.AppendLine($"目标齿距误差: {GearParams.TargetPitchError.ToString("F1")} μm");
            sb.AppendLine();
            sb.AppendLine("建议允许轴误差（约值）：");
            sb.AppendLine($"X轴综合误差 ≤ {(E_X * 1000).ToString("F3")} μm");
            sb.AppendLine($"Y轴综合误差 ≤ {(E_Y * 1000).ToString("F3")} μm");
            sb.AppendLine($"Z轴综合误差 ≤ {(E_Z * 1000).ToString("F3")} μm");
            sb.AppendLine($"A轴综合误差 ≤ {(E_A * 1000).ToString("F3")} μm");
            sb.AppendLine($"C轴综合误差 ≤ {(E_C * 1000).ToString("F3")} μm");
            sb.AppendLine($"C轴回转精度 ≤ {(E_CAxis * 1000).ToString("F3")} μm");
            sb.AppendLine($"安装误差 ≤ {(E_Install * 1000).ToString("F3")} μm");
            sb.AppendLine($"主轴径向跳动 ≤ {(E_Spindle * 1000).ToString("F3")} μm");
            sb.AppendLine($"X轴重复定位 ≤ {(E_Repeat * 1000).ToString("F3")} μm");
            sb.AppendLine();
            sb.AppendLine("提示：优先改善贡献较大的轴，通常X/A/C轴对齿轮精度影响最大。");

            return sb.ToString();
        }



        #endregion

        #region 工具函数

        private double Abs(params double[] values)
        {
            double sum = 0;
            foreach (var v in values)
                sum += Math.Abs(v);
            return sum;
        }

        #endregion

    }
}
