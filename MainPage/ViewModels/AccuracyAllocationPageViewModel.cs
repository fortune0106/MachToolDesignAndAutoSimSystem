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

            if (gearAccuracyGrade.HasValue) newParams.GearAccuracyGrade = gearAccuracyGrade.Value;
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

            // ========= 齿形误差计算 =========
            // 齿形误差主要受刀具轨迹、主轴跳动和C轴回转精度影响
            double profileError = Math.Sqrt(
                Math.Pow(errC * 0.3, 2) +           // C轴误差对齿形的影响系数
                Math.Pow(errCAxis * 0.5, 2) +        // 回转精度对齿形的影响
                Math.Pow(errSpindle * 0.8, 2) +       // 主轴跳动对齿形的影响
                Math.Pow(errX * 0.2, 2)               // X轴误差对齿形的影响
            );

            // ========= 齿向误差计算 =========
            // 齿向误差主要受导轨直线度、Z轴和A轴误差影响
            double helixError = Math.Sqrt(
                Math.Pow(errZ * 0.6, 2) +             // Z轴误差对齿向的影响
                Math.Pow(errA * 0.4, 2) +              // A轴误差对齿向的影响
                Math.Pow(errInstall * 0.7, 2) +         // 安装误差对齿向的影响
                Math.Pow(errY * 0.3, 2)                 // Y轴误差对齿向的影响
            );
            // ========= 综合误差RSS合成 =========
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

            double totalUm = total;
            // ========= 齿距累积误差 =========
            double pitchAccumulatedError = total;      // 原有的综合误差作为齿距累积误差

            // ========= 单齿齿距误差 =========
            double pitchSingleError = pitchAccumulatedError * 0.3;  // 单齿齿距误差约为累积误差的30%

            // ========= 精度等级评估 =========
            string pitchGrade = GetDINGrade(pitchSingleError, m);
            string profileGrade = GetDINGrade(profileError, m);
            string helixGrade = GetDINGrade(helixError, m);
            string overallGrade = GetOverallGrade(pitchGrade, profileGrade, helixGrade);

            // ========= 输出 =========
            var sb = new StringBuilder();
            sb.AppendLine("=== 正向精度预测（完整参数）===");
            sb.AppendLine($"【综合误差】");
            sb.AppendLine($"齿距误差 ：{pitchAccumulatedError.ToString("F2")} μm，精度等级：{pitchGrade}");
            //sb.AppendLine($"单齿齿距误差 (fpt)：{pitchSingleError.ToString("F2")} μm");
            sb.AppendLine($"齿形误差 ：{profileError.ToString("F2")} μm，精度等级：{profileGrade}");
            sb.AppendLine($"齿向误差 ：{helixError.ToString("F2")} μm，精度等级：{helixGrade}");
            sb.AppendLine();

            //sb.AppendLine($"【精度等级 DIN 3962】");
            //sb.AppendLine($"齿距精度等级：{pitchGrade}");
            //sb.AppendLine($"齿形精度等级：{profileGrade}");
            //sb.AppendLine($"齿向精度等级：{helixGrade}");
            //sb.AppendLine($"精度等级：{overallGrade}");
            sb.AppendLine();

            sb.AppendLine($"目标齿距误差：{GearParams.TargetPitchError.ToString("F2")} μm");
            sb.AppendLine($"判定结果：{(totalUm <= GearParams.TargetPitchError ? "✅ 满足" : "❌ 不满足")}");

            // 详细误差分解（可选，取消注释以显示）
            /*
            sb.AppendLine();
            sb.AppendLine("—— 主要误差贡献（μm）——");
            sb.AppendLine($"X轴：{(errX * 1000).ToString("F6")}");
            sb.AppendLine($"Y轴：{(errY * 1000).ToString("F6")}");
            sb.AppendLine($"Z轴：{(errZ * 1000).ToString("F6")}");
            sb.AppendLine($"A轴：{(errA * 1000).ToString("F6")}");
            sb.AppendLine($"C轴：{(errC * 1000).ToString("F6")}");
            sb.AppendLine($"C轴回转精度：{(errCAxis * 1000).ToString("F6")}");
            sb.AppendLine($"安装误差：{(errInstall * 1000).ToString("F6")}");
            sb.AppendLine($"主轴跳动：{(errSpindle * 1000).ToString("F6")}");
            sb.AppendLine($"重复定位：{(errRepeat * 1000).ToString("F6")}");
            sb.AppendLine();
            sb.AppendLine("—— 齿形/齿向误差分解 ——");
            sb.AppendLine($"齿形误差：C轴影响 {errC * 0.3:F2} μm, 回转精度 {errCAxis * 0.5:F2} μm, 主轴跳动 {errSpindle * 0.8:F2} μm");
            sb.AppendLine($"齿向误差：Z轴影响 {errZ * 0.6:F2} μm, A轴影响 {errA * 0.4:F2} μm, 安装误差 {errInstall * 0.7:F2} μm");
            */

            return sb.ToString();
        }

        /// <summary>
        /// 根据DIN 3962标准评估精度等级
        /// </summary>
        private string GetDINGrade(double error, double module)
        {
            // DIN 3962 精度等级对应的齿距误差限值（μm）
            // 基于常用标准简化版，实际应用需根据具体标准调整
            var gradeLimits = new Dictionary<int, double[]>
    {
        // 精度等级: [最小模数, 最大模数, 齿距误差限值]
        { 1, new double[] { 1, 16, 2.5 } },
        { 2, new double[] { 1, 16, 4.0 } },
        { 3, new double[] { 1, 16, 6.0 } },
        { 4, new double[] { 1, 16, 9.0 } },
        { 5, new double[] { 1, 16, 13.0 } },
        { 6, new double[] { 1, 16, 18.0 } },
        { 7, new double[] { 1, 16, 25.0 } },
        { 8, new double[] { 1, 16, 36.0 } },
        { 9, new double[] { 1, 16, 50.0 } },
        { 10, new double[] { 1, 16, 71.0 } },
        { 11, new double[] { 1, 16, 100.0 } },
        { 12, new double[] { 1, 16, 140.0 } }
    };

            // 根据模数范围选择最合适的等级
            foreach (var grade in gradeLimits.OrderBy(g => g.Key))
            {
                if (module >= grade.Value[0] && module <= grade.Value[1])
                {
                    if (error <= grade.Value[2])
                        return grade.Key.ToString();
                }
            }

            // 超出标准范围
            if (error > gradeLimits[12][2])
                return ">12 (超出标准)";

            return "无法确定";
        }

        /// <summary>
        /// 计算综合精度等级
        /// </summary>
        private string GetOverallGrade(string pitchGrade, string profileGrade, string helixGrade)
        {
            var grades = new List<int>();

            if (int.TryParse(pitchGrade, out int p)) grades.Add(p);
            if (int.TryParse(profileGrade, out int pf)) grades.Add(pf);
            if (int.TryParse(helixGrade, out int h)) grades.Add(h);

            if (grades.Count == 0)
                return "无法确定";

            // 取最差等级作为综合等级
            int worstGrade = grades.Max();

            // 如果所有等级都在合理范围内，返回平均值（向上取整）
            if (worstGrade - grades.Min() <= 2)
                return Math.Ceiling(grades.Average()).ToString();

            return worstGrade.ToString();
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