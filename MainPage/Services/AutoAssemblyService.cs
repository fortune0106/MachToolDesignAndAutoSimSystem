using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using SolidEdgeFramework;
using SolidEdgeAssembly;
using SEApp = SolidEdgeFramework.Application;

namespace MainPage.Services
{
    /// <summary>
    /// 自动装配服务 - 替换后将新子装配的 LIB_TAG_* 参考平面依次对齐到原零件的空间位置
    ///
    /// 原理：
    ///   Occurrence.GetTransform / PutTransform 使用 6 个 double 参数：
    ///     OriginX, OriginY, OriginZ（父坐标系中的平移，单位 SI 米）
    ///     AngleX, AngleY, AngleZ（ZYX 欧拉角，单位 弧度）
    ///
    ///   算法（保持旋转角不变，只修正平移使标签平面原点对齐）：
    ///     1. CaptureTransform(oldOcc)  → oldTx[6]
    ///     2. 用 oldTx 构建旋转矩阵 R_old，计算旧标签平面全局原点：
    ///           p_old_global = R_old * p_a_local + T_old
    ///     3. 替换完成后 GetTransform(newOcc) → newTx[6]（角度部分保留）
    ///     4. 构建 R_new，计算修正平移：
    ///           T_new = p_old_global - R_new * p_b_local
    ///     5. PutTransform(newOcc, T_new, Angle_new)
    ///
    ///   多标签流水线（TagAlignmentPipeline）：按顺序依次执行每个标签的对位，
    ///   任意标签缺失仅跳过该步骤不报错。如需新增标签，在 TagAlignmentPipeline 中追加即可。
    /// </summary>
    public static class AutoAssemblyService
    {
        /// <summary>
        /// 标签对位流水线 — 按数组顺序依次执行对位。
        /// 如需新增标签，在数组末尾追加标签名即可；缺失的标签会被自动跳过。
        /// </summary>
        public static readonly string[] TagAlignmentPipeline = new[]
        {
            "LIB_TAG_MATE",    // 第一步：主定位对位（平移）
            "LIB_TAG_ALIGN",   // 第二步：法向量旋转 + 沿法向量平移贴合
            "LIB_TAG_REGISTER",// 第三步：沿法向量平移贴合（不改旋转）
            // 如需更多标签，在此处继续追加，例如：
            // "LIB_TAG_CUSTOM",
        };

        /// <summary>
        /// 记录 Occurrence 当前变换参数（替换前调用）
        /// </summary>
        /// <returns>double[6] = {OriginX, OriginY, OriginZ, AngleX, AngleY, AngleZ}，失败返回 null</returns>
        public static double[] CaptureTransform(Occurrence occ)
        {
            try
            {
                double ox = 0, oy = 0, oz = 0, ax = 0, ay = 0, az = 0;
                occ.GetTransform(out ox, out oy, out oz, out ax, out ay, out az);
                return new[] { ox, oy, oz, ax, ay, az };
            }
            catch (Exception ex)
            {
                Debug.WriteLine("[AutoAssembly] 记录变换失败: " + ex.Message);
                return null;
            }
        }

        /// <summary>
        /// 替换完成后，按 <see cref="TagAlignmentPipeline"/> 顺序依次执行标签对位。
        /// 流水线中每个标签若在旧/新文件中不存在，则静默跳过该步骤。
        /// </summary>
        /// <param name="customPipeline">可选自定义流水线；传 null 则使用默认 <see cref="TagAlignmentPipeline"/>。</param>
        /// <returns>所有步骤均跳过或成功时返回汇总信息字符串（成功步骤为 null 项被过滤），
        /// 第一个发生异常的步骤立即返回错误字符串（格式与旧方法兼容）。</returns>
        public static string AlignByTagPipeline(
            SEApp seApp,
            Occurrence newOcc,
            double[] oldTransform,
            string oldAsmFilePath,
            string newAsmFilePath,
            string[] customPipeline = null)
        {
            string oldName = System.IO.Path.GetFileName(oldAsmFilePath);
            string newName = System.IO.Path.GetFileName(newAsmFilePath);
            string[] pipeline = customPipeline ?? TagAlignmentPipeline;

            var messages = new System.Collections.Generic.List<string>();
            double[] matePivotGlobal = null; // MATE 完成后记录全局点，供 ALIGN 旋转修正使用

            foreach (string tagName in pipeline)
            {
                bool isAlignTag = tagName.Equals("LIB_TAG_ALIGN", StringComparison.OrdinalIgnoreCase);
                bool isRegisterTag = tagName.Equals("LIB_TAG_REGISTER", StringComparison.OrdinalIgnoreCase);
                string result;

                if (isAlignTag && matePivotGlobal != null)
                    result = AlignByRotationTag(seApp, newOcc, oldTransform, oldAsmFilePath, newAsmFilePath, tagName, matePivotGlobal);
                else if (isRegisterTag)
                    result = AlignByNormalOnlyTag(seApp, newOcc, oldTransform, oldAsmFilePath, newAsmFilePath, tagName);
                else
                    result = AlignBySingleTag(seApp, newOcc, oldTransform, oldAsmFilePath, newAsmFilePath, tagName,
                        out double[] _dummy, ref matePivotGlobal);

                if (result == null)
                {
                    messages.Add(string.Format("[自动对位] ✓ {0}→{1} [{2}] 对位完成", oldName, newName, tagName));
                }
                else if (result.StartsWith("[自动对位] 跳过"))
                {
                    Debug.WriteLine(result);
                }
                else
                {
                    return result;
                }
            }

            if (messages.Count == 0)
                return string.Format("[自动对位] {0}→{1}：流水线中所有标签均未找到，已跳过对位", oldName, newName);

            return null;
        }

        /// <summary>
        /// 平移对位：将新 Occurrence 的指定标签平面原点移到旧装配对应位置。
        /// 成功时将全局原点写入 matePivotGlobal（供后续 ALIGN 旋转修正使用）。
        /// </summary>
        private static string AlignBySingleTag(
            SEApp seApp,
            Occurrence newOcc,
            double[] oldTransform,
            string oldAsmFilePath,
            string newAsmFilePath,
            string tagName,
            out double[] tagGlobalPoint,
            ref double[] matePivotGlobal)
        {
            tagGlobalPoint = null;
            string oldName = System.IO.Path.GetFileName(oldAsmFilePath);
            string newName = System.IO.Path.GetFileName(newAsmFilePath);
            try
            {
                double[] dummy1;
                double[] pOldLocal = GetTagPlaneData(seApp, oldAsmFilePath, tagName, out dummy1, out string oldPlaneErr);
                if (pOldLocal == null)
                    return string.Format("[自动对位] 跳过 {0}→{1} [{2}]：旧文件中未找到（{3}）", oldName, newName, tagName, oldPlaneErr ?? "未知原因");

                double[,] R_old = EulerToMatrix(oldTransform[3], oldTransform[4], oldTransform[5]);
                double[] pOldGlobal = MatMulVec(R_old, pOldLocal);
                pOldGlobal[0] += oldTransform[0]; pOldGlobal[1] += oldTransform[1]; pOldGlobal[2] += oldTransform[2];
                tagGlobalPoint = pOldGlobal;

                double[] dummy2;
                double[] pNewLocal = GetTagPlaneData(seApp, newAsmFilePath, tagName, out dummy2, out string newPlaneErr);
                if (pNewLocal == null)
                    return string.Format("[自动对位] 跳过 {0}→{1} [{2}]：新文件中未找到（{3}）", oldName, newName, tagName, newPlaneErr ?? "未知原因");

                double cox = 0, coy = 0, coz = 0, cax = 0, cay = 0, caz = 0;
                newOcc.GetTransform(out cox, out coy, out coz, out cax, out cay, out caz);

                double[,] R_new = EulerToMatrix(cax, cay, caz);
                double[] pNewInGlobal = MatMulVec(R_new, pNewLocal);
                double newOx = pOldGlobal[0] - pNewInGlobal[0];
                double newOy = pOldGlobal[1] - pNewInGlobal[1];
                double newOz = pOldGlobal[2] - pNewInGlobal[2];

                newOcc.PutTransform(newOx, newOy, newOz, cax, cay, caz);
                seApp.DoIdle();

                // 记录 MATE 全局点
                if (tagName.Equals("LIB_TAG_MATE", StringComparison.OrdinalIgnoreCase))
                    matePivotGlobal = pOldGlobal;

                Debug.WriteLine(string.Format("[AutoAssembly] ✓ [{0}] 平移对位完成 {1}→{2}", tagName, oldName, newName));
                return null;
            }
            catch (Exception ex)
            {
                string err = string.Format("[自动对位] 异常 {0}→{1} [{2}]：{3}", oldName, newName, tagName, ex.Message);
                Debug.WriteLine(err);
                return err;
            }
        }

        /// <summary>
        /// 旋转对位：修正新 Occurrence 的旋转角，使其 ALIGN 平面法向量与旧装配一致，
        /// 以 MATE 全局点（pivot）为旋转中心，旋转后重新计算平移保持 MATE 点不动。
        /// </summary>
        private static string AlignByRotationTag(
            SEApp seApp,
            Occurrence newOcc,
            double[] oldTransform,
            string oldAsmFilePath,
            string newAsmFilePath,
            string tagName,
            double[] pivot)
        {
            string oldName = System.IO.Path.GetFileName(oldAsmFilePath);
            string newName = System.IO.Path.GetFileName(newAsmFilePath);
            try
            {
                // 旧零件 ALIGN 平面局部法向量 → 全局法向量
                double[] nOldLocal;
                GetTagPlaneData(seApp, oldAsmFilePath, tagName, out nOldLocal, out string oldErr);
                if (nOldLocal == null)
                    return string.Format("[自动对位] 跳过 {0}→{1} [{2}]：旧文件中未找到法向量（{3}）", oldName, newName, tagName, oldErr ?? "");

                double[,] R_old = EulerToMatrix(oldTransform[3], oldTransform[4], oldTransform[5]);
                double[] nOld = Normalize(MatMulVec(R_old, nOldLocal));

                // 新零件 ALIGN 平面局部法向量 → 当前全局法向量
                double[] nNewLocal;
                GetTagPlaneData(seApp, newAsmFilePath, tagName, out nNewLocal, out string newErr);
                if (nNewLocal == null)
                    return string.Format("[自动对位] 跳过 {0}→{1} [{2}]：新文件中未找到法向量（{3}）", oldName, newName, tagName, newErr ?? "");

                double cox = 0, coy = 0, coz = 0, cax = 0, cay = 0, caz = 0;
                newOcc.GetTransform(out cox, out coy, out coz, out cax, out cay, out caz);
                double[,] R_cur = EulerToMatrix(cax, cay, caz);
                double[] nNew = Normalize(MatMulVec(R_cur, nNewLocal));

                // 选与 nOld 夹角更小的方向（考虑贴合可能反向）
                double[] nTarget = Dot(nNew, nOld) >= 0 ? nOld : new[] { -nOld[0], -nOld[1], -nOld[2] };

                // 旋转轴 = nNew × nTarget，旋转角 = arccos(nNew · nTarget)
                double[] axis = Cross(nNew, nTarget);
                double sinA = Length(axis);
                double cosA = Dot(nNew, nTarget);
                if (sinA < 1e-9) return null; // 已对齐，无需旋转

                axis = new[] { axis[0] / sinA, axis[1] / sinA, axis[2] / sinA };
                double angle = Math.Atan2(sinA, cosA);

                // Rodrigues 旋转矩阵
                double[,] dR = RodriguesMatrix(axis, angle);

                // 新旋转矩阵 R_result = dR * R_cur
                double[,] R_result = MulMat(dR, R_cur);

                // 提取新欧拉角（ZYX: R = Rz*Ry*Rx）
                double newAy = Math.Asin(-R_result[2, 0]);
                double newAx = Math.Atan2(R_result[2, 1], R_result[2, 2]);
                double newAz = Math.Atan2(R_result[1, 0], R_result[0, 0]);

                // 旋转后，重新计算平移使 pivot 在新旧位置保持一致
                // pivot_global = R_cur * (pivot - T_cur) + T_cur （pivot 在当前 occurrence 中的局部坐标）
                // 新: pivot_global = R_result * p_pivot_local + T_new  →  T_new = pivot_global - R_result * p_pivot_local
                double[] pPivotLocal = new double[]
                {
                    R_cur[0,0]*(pivot[0]-cox) + R_cur[1,0]*(pivot[1]-coy) + R_cur[2,0]*(pivot[2]-coz),
                    R_cur[0,1]*(pivot[0]-cox) + R_cur[1,1]*(pivot[1]-coy) + R_cur[2,1]*(pivot[2]-coz),
                    R_cur[0,2]*(pivot[0]-cox) + R_cur[1,2]*(pivot[1]-coy) + R_cur[2,2]*(pivot[2]-coz),
                };
                double[] pPivotInNew = MatMulVec(R_result, pPivotLocal);
                double newOx = pivot[0] - pPivotInNew[0];
                double newOy = pivot[1] - pPivotInNew[1];
                double newOz = pivot[2] - pPivotInNew[2];

                newOcc.PutTransform(newOx, newOy, newOz, newAx, newAy, newAz);
                seApp.DoIdle();

                // ── 第三步：平移修正，消除 ALIGN 平面间距 ─────────────────────────
                // 旋转后新零件 ALIGN 平面原点 = R_result * pAlignNewLocal + T_after_rotation
                double[] nAlignNewLocal2;
                double[] pAlignNewLocal2 = GetTagPlaneData(seApp, newAsmFilePath, tagName, out nAlignNewLocal2, out string _);
                double[] nAlignOldLocal2;
                double[] pAlignOldLocal2 = GetTagPlaneData(seApp, oldAsmFilePath, tagName, out nAlignOldLocal2, out string _);
                if (pAlignNewLocal2 != null && pAlignOldLocal2 != null)
                {
                    // 旋转后新 ALIGN 平面全局原点
                    double[] pNewAlignGlobal = MatMulVec(R_result, pAlignNewLocal2);
                    pNewAlignGlobal[0] += newOx; pNewAlignGlobal[1] += newOy; pNewAlignGlobal[2] += newOz;
                    // 旧 ALIGN 平面全局原点
                    double[] pOldAlignGlobal = MatMulVec(R_old, pAlignOldLocal2);
                    pOldAlignGlobal[0] += oldTransform[0]; pOldAlignGlobal[1] += oldTransform[1]; pOldAlignGlobal[2] += oldTransform[2];
                    // 沿法向量方向的间距修正（只取法向量分量，避免破坏垂直方向的尺寸）
                    double[] diff = new[] { pOldAlignGlobal[0]-pNewAlignGlobal[0], pOldAlignGlobal[1]-pNewAlignGlobal[1], pOldAlignGlobal[2]-pNewAlignGlobal[2] };
                    double proj = Dot(diff, nTarget);
                    double finalOx = newOx + proj * nTarget[0];
                    double finalOy = newOy + proj * nTarget[1];
                    double finalOz = newOz + proj * nTarget[2];
                    newOcc.PutTransform(finalOx, finalOy, finalOz, newAx, newAy, newAz);
                    seApp.DoIdle();
                    Debug.WriteLine(string.Format("[AutoAssembly] [{0}] 平面间距修正 proj={1:F6}", tagName, proj));
                }

                Debug.WriteLine(string.Format("[AutoAssembly] ✓ [{0}] 旋转修正完成 angle={1:F4}rad", tagName, angle));
                return null;
            }
            catch (Exception ex)
            {
                string err = string.Format("[自动对位] 异常 {0}→{1} [{2}]：{3}", oldName, newName, tagName, ex.Message);
                Debug.WriteLine(err);
                return err;
            }
        }

        /// <summary>
        /// 仅沿法向量方向平移贴合：不改变当前旋转角。
        /// 适用于 REGISTER 这类只需要消除平面间距的标签。
        /// </summary>
        private static string AlignByNormalOnlyTag(
            SEApp seApp,
            Occurrence newOcc,
            double[] oldTransform,
            string oldAsmFilePath,
            string newAsmFilePath,
            string tagName)
        {
            string oldName = System.IO.Path.GetFileName(oldAsmFilePath);
            string newName = System.IO.Path.GetFileName(newAsmFilePath);
            try
            {
                double[] nOldLocal;
                double[] pOldLocal = GetTagPlaneData(seApp, oldAsmFilePath, tagName, out nOldLocal, out string oldErr);
                if (pOldLocal == null || nOldLocal == null)
                    return string.Format("[自动对位] 跳过 {0}→{1} [{2}]：旧文件中未找到平面/法向量（{3}）", oldName, newName, tagName, oldErr ?? "");

                double[,] R_old = EulerToMatrix(oldTransform[3], oldTransform[4], oldTransform[5]);
                double[] pOldGlobal = MatMulVec(R_old, pOldLocal);
                pOldGlobal[0] += oldTransform[0]; pOldGlobal[1] += oldTransform[1]; pOldGlobal[2] += oldTransform[2];
                double[] nTarget = Normalize(MatMulVec(R_old, nOldLocal));

                double[] nNewLocal;
                double[] pNewLocal = GetTagPlaneData(seApp, newAsmFilePath, tagName, out nNewLocal, out string newErr);
                if (pNewLocal == null)
                    return string.Format("[自动对位] 跳过 {0}→{1} [{2}]：新文件中未找到平面（{3}）", oldName, newName, tagName, newErr ?? "");

                double cox = 0, coy = 0, coz = 0, cax = 0, cay = 0, caz = 0;
                newOcc.GetTransform(out cox, out coy, out coz, out cax, out cay, out caz);
                double[,] R_cur = EulerToMatrix(cax, cay, caz);

                // 让法向量方向与目标一致（仅用于确定投影方向，不改当前姿态）
                if (nNewLocal != null)
                {
                    double[] nCur = Normalize(MatMulVec(R_cur, nNewLocal));
                    if (Dot(nCur, nTarget) < 0)
                        nTarget = new[] { -nTarget[0], -nTarget[1], -nTarget[2] };
                }

                double[] pNewGlobal = MatMulVec(R_cur, pNewLocal);
                pNewGlobal[0] += cox; pNewGlobal[1] += coy; pNewGlobal[2] += coz;

                double[] diff = new[] { pOldGlobal[0] - pNewGlobal[0], pOldGlobal[1] - pNewGlobal[1], pOldGlobal[2] - pNewGlobal[2] };
                double proj = Dot(diff, nTarget);
                double newOx = cox + proj * nTarget[0];
                double newOy = coy + proj * nTarget[1];
                double newOz = coz + proj * nTarget[2];

                newOcc.PutTransform(newOx, newOy, newOz, cax, cay, caz);
                seApp.DoIdle();

                Debug.WriteLine(string.Format("[AutoAssembly] ✓ [{0}] 沿法向量平移贴合完成 proj={1:F6}", tagName, proj));
                return null;
            }
            catch (Exception ex)
            {
                string err = string.Format("[自动对位] 异常 {0}→{1} [{2}]：{3}", oldName, newName, tagName, ex.Message);
                Debug.WriteLine(err);
                return err;
            }
        }

        // ─── 数学辅助 ─────────────────────────────────────────────────────────
        private static double[] MatMulVec(double[,] m, double[] v) =>
            new[] { m[0,0]*v[0]+m[0,1]*v[1]+m[0,2]*v[2],
                    m[1,0]*v[0]+m[1,1]*v[1]+m[1,2]*v[2],
                    m[2,0]*v[0]+m[2,1]*v[1]+m[2,2]*v[2] };

        private static double[,] MulMat(double[,] a, double[,] b) => new double[,]
        {
            { a[0,0]*b[0,0]+a[0,1]*b[1,0]+a[0,2]*b[2,0], a[0,0]*b[0,1]+a[0,1]*b[1,1]+a[0,2]*b[2,1], a[0,0]*b[0,2]+a[0,1]*b[1,2]+a[0,2]*b[2,2] },
            { a[1,0]*b[0,0]+a[1,1]*b[1,0]+a[1,2]*b[2,0], a[1,0]*b[0,1]+a[1,1]*b[1,1]+a[1,2]*b[2,1], a[1,0]*b[0,2]+a[1,1]*b[1,2]+a[1,2]*b[2,2] },
            { a[2,0]*b[0,0]+a[2,1]*b[1,0]+a[2,2]*b[2,0], a[2,0]*b[0,1]+a[2,1]*b[1,1]+a[2,2]*b[2,1], a[2,0]*b[0,2]+a[2,1]*b[1,2]+a[2,2]*b[2,2] },
        };

        private static double[] Normalize(double[] v) { double l = Length(v); return l < 1e-12 ? v : new[] { v[0]/l, v[1]/l, v[2]/l }; }
        private static double Length(double[] v) => Math.Sqrt(v[0]*v[0]+v[1]*v[1]+v[2]*v[2]);
        private static double Dot(double[] a, double[] b) => a[0]*b[0]+a[1]*b[1]+a[2]*b[2];
        private static double[] Cross(double[] a, double[] b) => new[] { a[1]*b[2]-a[2]*b[1], a[2]*b[0]-a[0]*b[2], a[0]*b[1]-a[1]*b[0] };

        private static double[,] RodriguesMatrix(double[] k, double angle)
        {
            double c = Math.Cos(angle), s = Math.Sin(angle), t = 1 - c;
            double kx = k[0], ky = k[1], kz = k[2];
            return new double[,]
            {
                { t*kx*kx+c,    t*kx*ky-s*kz, t*kx*kz+s*ky },
                { t*kx*ky+s*kz, t*ky*ky+c,    t*ky*kz-s*kx },
                { t*kx*kz-s*ky, t*ky*kz+s*kx, t*kz*kz+c    },
            };
        }


        [Obsolete("请使用 AlignByTagPipeline 以支持多标签流水线")]
        public static string AlignByLibTagMate(
            SEApp seApp,
            Occurrence newOcc,
            double[] oldTransform,
            string oldAsmFilePath,
            string newAsmFilePath)
        {
            return AlignByTagPipeline(seApp, newOcc, oldTransform, oldAsmFilePath, newAsmFilePath,
                new[] { "LIB_TAG_MATE" });
        }

        /// <summary>
        /// 在指定子装配文件中查找指定名称的参考平面的局部原点和法向量（通用）
        /// normal 可为 null（调用方不需要法向量时传 null 接收即可）
        /// </summary>
        private static double[] GetTagPlaneData(SEApp seApp, string asmFilePath, string tagName,
            out double[] normal, out string errorMsg)
        {
            errorMsg = null;
            normal = null;
            AssemblyDocument doc = null;
            bool openedHere = false;
            Debug.WriteLine(string.Format("[AutoAssembly] GetTagPlaneData 文件={0}, tag={1}",
                System.IO.Path.GetFileName(asmFilePath), tagName));
            try
            {
                if (!System.IO.File.Exists(asmFilePath))
                {
                    errorMsg = "文件不存在: " + asmFilePath;
                    return null;
                }

                doc = FindOpenDocument(seApp, asmFilePath);
                if (doc == null)
                {
                    doc = (AssemblyDocument)seApp.Documents.Open(asmFilePath);
                    seApp.DoIdle();
                    openedHere = true;
                }

                // AssemblyDocument 中参考平面通过 AsmRefPlanes 集合访问（不是 RefPlanes）
                AsmRefPlanes refPlanes;
                int count;
                try
                {
                    refPlanes = doc.AsmRefPlanes;
                    count = refPlanes.Count;
                }
                catch (Exception ex2)
                {
                    errorMsg = "无法获取 AsmRefPlanes（" + ex2.Message + "）";
                    return null;
                }

                Debug.WriteLine(string.Format("[AutoAssembly] {0} 共有 {1} 个参考平面",
                    System.IO.Path.GetFileName(asmFilePath), count));

                var names = new System.Collections.Generic.List<string>();
                for (int i = 1; i <= count; i++)
                {
                    try
                    {
                        AsmRefPlane plane = (AsmRefPlane)refPlanes.Item(i);
                        string pName = (plane.Name ?? "").Trim();
                        names.Add(pName);
                        // 先精确匹配，再 Contains 匹配（应对不可见字符）
                        bool matched = string.Equals(pName, tagName, StringComparison.OrdinalIgnoreCase)
                                    || pName.IndexOf(tagName, StringComparison.OrdinalIgnoreCase) >= 0;
                        if (matched)
                        {
                            // GetRootPoint 参数为 [In][Out]，COM 期望传入已分配数组（不能传 null）
                            Array rootPt = new double[3];
                            try { plane.GetRootPoint(ref rootPt); }
                            catch (Exception grEx)
                            {
                                errorMsg = string.Format("找到平面 {0} 但 GetRootPoint 调用失败: {1}", tagName, grEx.Message);
                                return null;
                            }
                            if (rootPt == null || rootPt.Length < 3)
                            {
                                errorMsg = string.Format("找到平面 {0} 但 GetRootPoint 返回空数组", tagName);
                                return null;
                            }
                            double px = (double)rootPt.GetValue(0);
                            double py = (double)rootPt.GetValue(1);
                            double pz = (double)rootPt.GetValue(2);
                            // 同时读取法向量（局部坐标系）
                            Array normArr = new double[3];
                            try
                            {
                                plane.GetNormal(ref normArr);
                                if (normArr != null && normArr.Length >= 3)
                                    normal = new[] { (double)normArr.GetValue(0), (double)normArr.GetValue(1), (double)normArr.GetValue(2) };
                            }
                            catch { /* 法向量读取失败不影响平移模式 */ }
                            Debug.WriteLine(string.Format("[AutoAssembly] 在 {0} 中找到 {1}，原点: ({2:F6}, {3:F6}, {4:F6})",
                                System.IO.Path.GetFileName(asmFilePath), tagName, px, py, pz));
                            return new[] { px, py, pz };
                        }
                    }
                    catch (Exception iex)
                    {
                        Debug.WriteLine(string.Format("[AutoAssembly] 读取第{0}个平面异常: {1}", i, iex.Message));
                    }
                }

                // 没找到标签平面，列出所有平面名供诊断
                errorMsg = string.Format("文件中无 {0} 平面，共 {1} 个平面: [{2}]",
                    tagName, count, string.Join(", ", names));
                return null;
            }
            catch (Exception ex)
            {
                errorMsg = "读取子装配失败: " + ex.Message;
                Debug.WriteLine("[AutoAssembly] 读取子装配 RefPlane 失败: " + ex.Message);
                return null;
            }
            finally
            {
                if (openedHere && doc != null)
                {
                    try { doc.Close(false); } catch { }
                    try { Marshal.ReleaseComObject(doc); } catch { }
                }
            }
        }

        /// <summary>
        /// 在 Solid Edge 已打开文档列表中查找指定路径的装配体
        /// </summary>
        private static AssemblyDocument FindOpenDocument(SEApp seApp, string filePath)
        {
            try
            {
                var docs = seApp.Documents;
                for (int i = 1; i <= docs.Count; i++)
                {
                    try
                    {
                        var doc = docs.Item(i);
                        if (doc is AssemblyDocument asmDoc &&
                            asmDoc.FullName.Equals(filePath, StringComparison.OrdinalIgnoreCase))
                            return asmDoc;
                    }
                    catch { }
                }
            }
            catch { }
            return null;
        }

        /// <summary>
        /// 将 ZYX 欧拉角（弧度）转换为 3×3 旋转矩阵
        /// SE GetTransform 的角度约定为 AngleX(绕X), AngleY(绕Y), AngleZ(绕Z)，按 ZYX 顺序合成
        /// R = Rz * Ry * Rx
        /// </summary>
        private static double[,] EulerToMatrix(double ax, double ay, double az)
        {
            double cx = Math.Cos(ax), sx = Math.Sin(ax);
            double cy = Math.Cos(ay), sy = Math.Sin(ay);
            double cz = Math.Cos(az), sz = Math.Sin(az);

            // R = Rz * Ry * Rx
            return new double[,]
            {
                {  cy*cz,  cz*sx*sy - cx*sz,  cx*cz*sy + sx*sz },
                {  cy*sz,  cx*cz + sx*sy*sz,  cx*sy*sz - cz*sx },
                { -sy,     cy*sx,             cx*cy            }
            };
        }
    }
}
