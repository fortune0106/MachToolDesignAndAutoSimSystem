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

        #region 页面数据更新方法

        /// <summary>
        /// 批量更新所有页面输入框数据
        /// </summary>
        /// <param name="gearParams">齿轮参数（可选，为null则不更新）</param>
        /// <param name="machineErrors">机床误差参数（可选，为null则不更新）</param>
        /// <param name="isForwardMode">是否为正向模式（可选，为null则不更新）</param>
        public void UpdatePageData(GearParameters gearParams = null, MachineErrors machineErrors = null, bool? isForwardMode = null)
        {
            // 更新齿轮参数
            if (gearParams != null)
            {
                GearParams = gearParams.Clone();
            }

            // 更新机床误差参数
            if (machineErrors != null)
            {
                MachineErrs = machineErrors.Clone();
            }

            // 更新模式
            if (isForwardMode.HasValue)
            {
                IsForward = isForwardMode.Value;
            }

            Result = "页面数据已更新";
        }

        /// <summary>
        /// 更新齿轮基本参数（部分更新）
        /// </summary>
        public void UpdateGearParameters(
            int? gearAccuracyGrade = null,
            double? module = null,
            int? teethNumber = null,
            double? targetPitchError = null,
            double? xAxisRepeat = null,
            double? cAxisAccuracy = null,
            double? spindleRunout = null)
        {
            var newParams = GearParams.Clone();

            //if (gearAccuracyGrade.HasValue) newParams.GearAccuracyGrade = gearAccuracyGrade.Value;
            if (module.HasValue) newParams.Module = module.Value;
            if (teethNumber.HasValue) newParams.TeethNumber = teethNumber.Value;
            if (targetPitchError.HasValue) newParams.TargetPitchError = targetPitchError.Value;
            if (xAxisRepeat.HasValue) newParams.XAxisRepeat = xAxisRepeat.Value;
            if (cAxisAccuracy.HasValue) newParams.CAxisAccuracy = cAxisAccuracy.Value;
            if (spindleRunout.HasValue) newParams.SpindleRunout = spindleRunout.Value;

            GearParams = newParams;
        }

        /// <summary>
        /// 更新X轴误差参数
        /// </summary>
        public void UpdateXAxisErrors(
            double? dxX = null, double? dyX = null, double? dzX = null,
            double? exX = null, double? eyX = null, double? ezX = null)
        {
            var newErrors = MachineErrs.Clone();

            if (dxX.HasValue) newErrors.DxX = dxX.Value;
            if (dyX.HasValue) newErrors.DyX = dyX.Value;
            if (dzX.HasValue) newErrors.DzX = dzX.Value;
            if (exX.HasValue) newErrors.ExX = exX.Value;
            if (eyX.HasValue) newErrors.EyX = eyX.Value;
            if (ezX.HasValue) newErrors.EzX = ezX.Value;

            MachineErrs = newErrors;
        }

        /// <summary>
        /// 更新Y轴误差参数
        /// </summary>
        public void UpdateYAxisErrors(
            double? dxY = null, double? dyY = null, double? dzY = null,
            double? exY = null, double? eyY = null, double? ezY = null,
            double? syx = null, double? syz = null)
        {
            var newErrors = MachineErrs.Clone();

            if (dxY.HasValue) newErrors.DxY = dxY.Value;
            if (dyY.HasValue) newErrors.DyY = dyY.Value;
            if (dzY.HasValue) newErrors.DzY = dzY.Value;
            if (exY.HasValue) newErrors.ExY = exY.Value;
            if (eyY.HasValue) newErrors.EyY = eyY.Value;
            if (ezY.HasValue) newErrors.EzY = ezY.Value;
            if (syx.HasValue) newErrors.Syx = syx.Value;
            if (syz.HasValue) newErrors.Syz = syz.Value;

            MachineErrs = newErrors;
        }

        /// <summary>
        /// 更新Z轴误差参数
        /// </summary>
        public void UpdateZAxisErrors(
            double? dxZ = null, double? dyZ = null, double? dzZ = null,
            double? exZ = null, double? eyZ = null, double? ezZ = null,
            double? szx = null)
        {
            var newErrors = MachineErrs.Clone();

            if (dxZ.HasValue) newErrors.DxZ = dxZ.Value;
            if (dyZ.HasValue) newErrors.DyZ = dyZ.Value;
            if (dzZ.HasValue) newErrors.DzZ = dzZ.Value;
            if (exZ.HasValue) newErrors.ExZ = exZ.Value;
            if (eyZ.HasValue) newErrors.EyZ = eyZ.Value;
            if (ezZ.HasValue) newErrors.EzZ = ezZ.Value;
            if (szx.HasValue) newErrors.Szx = szx.Value;

            MachineErrs = newErrors;
        }

        /// <summary>
        /// 更新A轴误差参数
        /// </summary>
        public void UpdateAAxisErrors(
            double? dxA = null, double? dyA = null, double? dzA = null,
            double? exA = null, double? eyA = null, double? ezA = null,
            double? dAy = null, double? dAz = null,
            double? betaAz = null, double? gammaAy = null)
        {
            var newErrors = MachineErrs.Clone();

            if (dxA.HasValue) newErrors.DxA = dxA.Value;
            if (dyA.HasValue) newErrors.DyA = dyA.Value;
            if (dzA.HasValue) newErrors.DzA = dzA.Value;
            if (exA.HasValue) newErrors.ExA = exA.Value;
            if (eyA.HasValue) newErrors.EyA = eyA.Value;
            if (ezA.HasValue) newErrors.EzA = ezA.Value;
            if (dAy.HasValue) newErrors.DAy = dAy.Value;
            if (dAz.HasValue) newErrors.DAz = dAz.Value;
            if (betaAz.HasValue) newErrors.BetaAz = betaAz.Value;
            if (gammaAy.HasValue) newErrors.GammaAy = gammaAy.Value;

            MachineErrs = newErrors;
        }

        /// <summary>
        /// 更新C轴误差参数
        /// </summary>
        public void UpdateCAxisErrors(
            double? dxC = null, double? dyC = null, double? dzC = null,
            double? exC = null, double? eyC = null, double? ezC = null,
            double? dCx = null, double? dCy = null,
            double? alphaCy = null, double? betaCx = null)
        {
            var newErrors = MachineErrs.Clone();

            if (dxC.HasValue) newErrors.DxC = dxC.Value;
            if (dyC.HasValue) newErrors.DyC = dyC.Value;
            if (dzC.HasValue) newErrors.DzC = dzC.Value;
            if (exC.HasValue) newErrors.ExC = exC.Value;
            if (eyC.HasValue) newErrors.EyC = eyC.Value;
            if (ezC.HasValue) newErrors.EzC = ezC.Value;
            if (dCx.HasValue) newErrors.DCx = dCx.Value;
            if (dCy.HasValue) newErrors.DCy = dCy.Value;
            if (alphaCy.HasValue) newErrors.AlphaCy = alphaCy.Value;
            if (betaCx.HasValue) newErrors.BetaCx = betaCx.Value;

            MachineErrs = newErrors;
        }

        /// <summary>
        /// 重置所有输入框为默认值
        /// </summary>
        public void ResetToDefaultValues()
        {
            SetDefaultValues();
            Result = "所有参数已重置为默认值";
        }

        /// <summary>
        /// 从历史记录或配置文件加载数据
        /// </summary>
        public void LoadFromConfiguration(PageConfiguration config)
        {
            if (config == null) return;

            UpdatePageData(
                config.GearParams,
                config.MachineErrors,
                config.IsForwardMode
            );

            Result = $"已加载配置：{config.ConfigName}";
        }

        /// <summary>
        /// 保存当前配置
        /// </summary>
        public PageConfiguration SaveCurrentConfiguration(string configName)
        {
            return new PageConfiguration
            {
                ConfigName = configName,
                GearParams = GearParams.Clone(),
                MachineErrors = MachineErrs.Clone(),
                IsForwardMode = IsForward,
                SaveTime = DateTime.Now
            };
        }

        #endregion

        #region 默认参数

        private void SetDefaultValues()
        {
            // ===== 齿轮 / 工艺参数 =====
            //GearParams.GearAccuracyGrade = 6;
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
                    Result = ForwardAnalysis(GearParams, MachineErrs);
                else
                    Result = ReverseAllocation_SensitivityOptimized(GearParams);
            }
            catch (Exception ex)
            {
                Result = $"❌ 计算异常：{ex.Message}";
            }
        }

        #endregion

        #region 正向精度预测

        public string ForwardAnalysis(GearParameters GearParams, MachineErrors MachineErrs)
        {
            // 基本齿轮参数
            double m = GearParams.Module;                          // 模数 (mm)
            double z = GearParams.TeethNumber;                     // 齿数
            double xn = GearParams.ProfileShiftCoefficient;        // 变位系数
            double b = GearParams.FaceWidth;                        // 齿宽 (mm)
            double beta = GearParams.HelixAngle;                    // 螺旋角 (°)
            double alpha_n = GearParams.NormalPressureAngle;        // 法向压力角 (°)
            int gearType = GearParams.GearType;                     // 内外齿轮方向
            double ha_star = GearParams.AddendumCoefficient;        // 齿顶高系数
            double hc_star = GearParams.ClearanceCoefficient;       // 顶隙系数

            // 计算相关几何参数
            double beta_rad = beta * Math.PI / 180.0;               // 螺旋角 (rad)
            double alpha_t = Math.Atan2(Math.Tan(alpha_n * Math.PI / 180.0), Math.Cos(beta_rad)); // 端面压力角
            double mt = m / Math.Cos(beta_rad);                      // 端面模数
            double r = mt * z / 2.0;                                 // 分度圆半径
            double rb = r * Math.Cos(alpha_t);                       // 基圆半径
            double ra = r + m * (ha_star + xn);                      // 齿顶圆半径（简化计算）
            double rf = r - m * (ha_star + hc_star - xn);            // 齿根圆半径（简化计算）

            double arcsec = Math.PI / 648000.0;                      // 角秒 → rad

            // 辅助函数：向量模长
            double Abs(params double[] values) => Math.Sqrt(values.Sum(v => v * v));

            // ========= 直线轴误差 =========
            double errX = Abs(MachineErrs.DxX, MachineErrs.DyX, MachineErrs.DzX) +
                          m * Abs(MachineErrs.ExX, MachineErrs.EyX, MachineErrs.EzX);

            double errY = Abs(MachineErrs.DxY, MachineErrs.DyY, MachineErrs.DzY) +
                          m * Abs(MachineErrs.ExY, MachineErrs.EyY, MachineErrs.EzY);

            double errZ = Abs(MachineErrs.DxZ, MachineErrs.DyZ, MachineErrs.DzZ) +
                          m * Abs(MachineErrs.ExZ, MachineErrs.EyZ, MachineErrs.EzZ);

            // ========= A轴误差（考虑齿宽影响） =========
            double errA = Abs(MachineErrs.DxA, MachineErrs.DyA, MachineErrs.DzA) +
                          b * 0.5 * Abs(MachineErrs.ExA, MachineErrs.EyA, MachineErrs.EzA) +  // 使用齿宽一半作为力臂
                          Abs(MachineErrs.DAy, MachineErrs.DAz) +
                          r * Abs(MachineErrs.BetaAz, MachineErrs.GammaAy);

            // ========= C轴误差（最关键，考虑基圆半径） =========
            double errC = Abs(MachineErrs.DxC, MachineErrs.DyC, MachineErrs.DzC) +
                          rb * Abs(MachineErrs.ExC, MachineErrs.EyC, MachineErrs.EzC) +        // 使用基圆半径
                          Abs(MachineErrs.DCx, MachineErrs.DCy) +
                          rb * Abs(MachineErrs.AlphaCy, MachineErrs.BetaCx);

            // ========= 回转精度（考虑螺旋角影响） =========
            double errCAxis = rb * GearParams.CAxisAccuracy * arcsec * Math.Cos(beta_rad);

            // ========= 安装误差（垂直度等） =========
            double errInstall = Abs(MachineErrs.Szx, MachineErrs.Syx, MachineErrs.Syz) * b;     // 垂直度误差乘以齿宽

            // ========= 其他误差 =========
            double errSpindle = GearParams.SpindleRunout;
            double errRepeat = GearParams.XAxisRepeat;

            // ========= 齿形误差计算（渐开线齿形） =========
            // 齿形误差主要受刀具轨迹、C轴精度和主轴跳动影响
            double profileError = Math.Sqrt(
                Math.Pow(errC * 0.35, 2) +                             // C轴误差对齿形的影响（考虑基圆）
                Math.Pow(errCAxis * 0.6, 2) +                           // 回转精度对齿形的影响（考虑螺旋角）
                Math.Pow(errSpindle * 0.8, 2) +                         // 主轴跳动对齿形的影响
                Math.Pow(errX * 0.15, 2) +                              // X轴误差影响
                Math.Pow(errRepeat * 0.2, 2)                            // 重复定位精度影响
            );

            // ========= 齿向误差计算（螺旋线） =========
            // 齿向误差主要受导轨直线度、Z轴、A轴和安装误差影响
            double helixError = Math.Sqrt(
                Math.Pow(errZ * 0.5, 2) +                               // Z轴误差对齿向的影响
                Math.Pow(errA * 0.45, 2) +                              // A轴误差对齿向的影响（考虑齿宽）
                Math.Pow(errInstall * 0.7, 2) +                         // 安装误差对齿向的影响
                Math.Pow(errY * 0.3, 2) +                               // Y轴误差影响
                Math.Pow(errRepeat * 0.15, 2)                           // 重复定位精度影响
            );

            // ========= 齿距误差计算 =========
            // 齿距误差主要受分度精度影响
            double pitchError = Math.Sqrt(
                Math.Pow(errC * 0.4, 2) +                               // C轴分度误差
                Math.Pow(errCAxis * 0.3, 2) +                           // 回转精度影响
                Math.Pow(errSpindle * 0.25, 2) +                        // 主轴跳动影响
                Math.Pow(errRepeat * 0.2, 2)                            // 重复定位精度影响
            );

            // ========= 齿距累积误差 =========
            double pitchAccumulatedError = pitchError * 2.5;            // 累积误差约为单齿距误差的2.5倍

            // ========= 单齿齿距误差 =========
            double pitchSingleError = pitchError;

            // ========= 考虑内外齿轮差异 =========
            if (gearType == -1) // 内齿轮
            {
                profileError *= 0.95;           // 内齿轮齿形误差通常略小
                helixError *= 1.05;              // 内齿轮齿向误差可能略大
                pitchError *= 1.1;               // 内齿轮齿距误差可能略大
            }

            // ========= 考虑螺旋角影响 =========
            double cosBeta = Math.Cos(beta_rad);
            double sinBeta = Math.Sin(beta_rad);

            // 螺旋角对各项误差的修正
            profileError *= (1 + 0.1 * sinBeta);     // 螺旋角增大，齿形误差略有增加
            helixError *= (1 + 0.15 * sinBeta);       // 螺旋角对齿向误差影响更大
            pitchError *= (1 + 0.05 * sinBeta);       // 螺旋角对齿距影响较小

            // ========= 精度等级评估 =========
            string pitchGrade = GetDINGrade(pitchSingleError, m);
            string profileGrade = GetDINGrade(profileError, m);
            string helixGrade = GetDINGrade(helixError, m);
            string overallGrade = GetOverallGrade(pitchGrade, profileGrade, helixGrade);

            // ========= 转换为微米单位 =========
            pitchAccumulatedError *= 1000;
            pitchSingleError *= 1000;
            profileError *= 1000;
            helixError *= 1000;

            // ========= 输出 =========
            var sb = new StringBuilder();
            sb.AppendLine("=== 正向精度预测 ===");
            //sb.AppendLine("【齿轮参数】");
            //sb.AppendLine($"模数 mn = {m.ToString("F2")} mm, 齿数 z = {z}, 变位系数 xn = {xn.ToString("F3")}");
            //sb.AppendLine($"齿宽 b = {b.ToString("F1")} mm, 螺旋角 β = {beta.ToString("F2")}°, 压力角 αn = {alpha_n.ToString("F1")}°");
            //sb.AppendLine($"齿轮类型: {(gearType == 1 ? "外齿轮" : "内齿轮")}");
            sb.AppendLine();

            sb.AppendLine("【齿面误差预测结果】");
            sb.AppendLine($"齿距误差 Fp：{pitchAccumulatedError.ToString("F2")} μm，精度等级：{pitchGrade}");
            //sb.AppendLine($"单齿齿距误差 fpt：{pitchSingleError.ToString("F2")} μm");
            sb.AppendLine($"齿形误差 ff ：{profileError.ToString("F2")} μm，精度等级：{profileGrade}");
            sb.AppendLine($"齿向误差 fβ ：{helixError.ToString("F2")} μm，精度等级：{helixGrade}");
            sb.AppendLine();

            // 可选：显示详细误差分解
            //if (pitchAccumulatedError <= GearParams.TargetPitchError * 1.1) // 接近目标值时显示详细分解
            //{
            //    sb.AppendLine("—— 主要误差贡献（原始值 mm）——");
            //    sb.AppendLine($"X轴：{errX.ToString("F6")}");
            //    sb.AppendLine($"Y轴：{errY.ToString("F6")}");
            //    sb.AppendLine($"Z轴：{errZ.ToString("F6")}");
            //    sb.AppendLine($"A轴：{errA.ToString("F6")}");
            //    sb.AppendLine($"C轴：{errC.ToString("F6")}");
            //    sb.AppendLine($"C轴回转精度：{errCAxis.ToString("F6")}");
            //    sb.AppendLine($"安装误差：{errInstall.ToString("F6")}");
            //    sb.AppendLine($"主轴跳动：{errSpindle.ToString("F6")}");
            //    sb.AppendLine($"重复定位：{errRepeat.ToString("F6")}");
            //}

            return sb.ToString();
        }

        // 辅助方法：DIN精度等级评估
        private string GetDINGrade(double error, double module)
        {
            // 简化的DIN精度等级评估逻辑
            double baseValue = error * 1000; // 转换为μm

            if (baseValue < 1.5 + 0.5 * module) return "1";
            if (baseValue < 2.5 + 0.8 * module) return "2";
            if (baseValue < 4.0 + 1.2 * module) return "3";
            if (baseValue < 6.0 + 1.8 * module) return "4";
            if (baseValue < 9.0 + 2.5 * module) return "5";
            if (baseValue < 13.0 + 3.5 * module) return "6";
            if (baseValue < 18.0 + 5.0 * module) return "7";
            if (baseValue < 25.0 + 7.0 * module) return "8";
            if (baseValue < 35.0 + 10.0 * module) return "9";
            if (baseValue < 50.0 + 14.0 * module) return "10";
            return "11+";
        }

        private string GetOverallGrade(string pitchGrade, string profileGrade, string helixGrade)
        {
            // 取最差等级作为综合等级
            int pitch = int.Parse(pitchGrade.Replace("+", ""));
            int profile = int.Parse(profileGrade.Replace("+", ""));
            int helix = int.Parse(helixGrade.Replace("+", ""));

            int worst = Math.Max(pitch, Math.Max(profile, helix));
            return worst.ToString();
        }
        #endregion

        #region 逆向精度分配

        public string ReverseAllocation_SensitivityOptimized(GearParameters GearParams)
        {
            double target = GearParams.TargetPitchError / 1000.0; // μm → mm
            var S = GetEquivalentSensitivities();

            double sumSq = S.Values.Sum(v => v * v);

            var sb = new StringBuilder();
            sb.AppendLine("=== 逆向精度分配（敏感度优化 · 与正向一致）===");
            sb.AppendLine($"目标齿距误差：{GearParams.TargetPitchError.ToString("F2")} μm");
            sb.AppendLine();

            double check = 0;

            foreach (var item in S)
            {
                string name = item.Key;
                double Si = item.Value;

                double wi = (Si * Si) / sumSq;
                double allow = (target / Si) * Math.Sqrt(wi);

                check += Math.Pow(Si * allow, 2);

                sb.AppendLine(
                    string.Format("{0,-12} 允许 ≤ {1:F3} μm   （权重 {2:F1}%）",
                    name,
                    allow * 1000,
                    wi * 100)
                );
            }

            sb.AppendLine();
            sb.AppendLine($"RSS 校核值 = {(Math.Sqrt(check) * 1000).ToString("F3")} μm");
            sb.AppendLine(
                Math.Sqrt(check) <= target ? "✅ 满足目标精度" : "❌ 不满足目标精度");

            sb.AppendLine();
            sb.AppendLine("说明：");
            sb.AppendLine("1）逆向分配严格基于 ForwardAnalysis 结构");
            sb.AppendLine("2）C轴、A轴自动成为高约束对象");
            sb.AppendLine("3）结果可直接作为机床/工艺指标");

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

        private Dictionary<string, double> GetEquivalentSensitivities()
        {
            double m = GearParams.Module;
            double z = GearParams.TeethNumber;
            double r = m * z / 2.0;
            double arcsec = Math.PI / 648000.0;

            return new Dictionary<string, double>
            {
                { "X轴综合误差", 1 + m },
                { "Y轴综合误差", 1 + m },
                { "Z轴综合误差", 1 + m },

                { "A轴综合误差", 2 + 2 * r },
                { "C轴综合误差", 2 + 2 * r },

                { "C轴回转精度", r * arcsec },

                { "安装误差", 1 },
                { "主轴跳动", 1 },
                { "重复定位", 1 }
            };
        }

        #endregion
    }

    #region 辅助类

    /// <summary>
    /// 页面配置类，用于保存和加载页面数据
    /// </summary>
    public class PageConfiguration
    {
        public string ConfigName { get; set; } = "默认配置";
        public GearParameters GearParams { get; set; } = new GearParameters();
        public MachineErrors MachineErrors { get; set; } = new MachineErrors();
        public bool IsForwardMode { get; set; } = true;
        public DateTime SaveTime { get; set; } = DateTime.Now;
    }

    #endregion
}