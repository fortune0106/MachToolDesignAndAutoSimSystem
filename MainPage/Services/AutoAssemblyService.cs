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
            "LIB_TAG_MATE",    // 第一步：主定位对位
            // "LIB_TAG_ALIGN",   // 第二步：辅助对位（暂时禁用，测试中）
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

            foreach (string tagName in pipeline)
            {
                string result = AlignBySingleTag(seApp, newOcc, oldTransform, oldAsmFilePath, newAsmFilePath, tagName);
                if (result == null)
                {
                    // 成功，记录成功消息
                    messages.Add(string.Format("[自动对位] ✓ {0}→{1} [{2}] 对位完成", oldName, newName, tagName));
                }
                else if (result.StartsWith("[自动对位] 跳过"))
                {
                    // 标签不存在，跳过，记录但不视为错误
                    Debug.WriteLine(result);
                }
                else
                {
                    // 真正的错误（警告/异常），追加标签名后返回
                    return result;
                }
            }

            // 返回所有成功消息，或表示无可用标签
            if (messages.Count == 0)
                return string.Format("[自动对位] {0}→{1}：流水线中所有标签均未找到，已跳过对位", oldName, newName);

            return null; // 至少一个标签成功 → 上层记录各条成功日志
        }

        /// <summary>
        /// 替换完成后，将新 Occurrence 的指定标签平面对齐到旧 Occurrence 的对应标签平面全局位置
        /// （单步，内部使用）。
        /// </summary>
        /// <returns>null = 成功；以"[自动对位] 跳过"开头 = 标签缺失可跳过；其他字符串 = 错误/警告</returns>
        private static string AlignBySingleTag(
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
                // ── Step 1：读取旧子装配标签平面局部原点 ─────────────────────────
                double[] pOldLocal = GetTagPlaneOrigin(seApp, oldAsmFilePath, tagName, out string oldPlaneErr);
                if (pOldLocal == null)
                {
                    return string.Format("[自动对位] 跳过 {0}→{1} [{2}]：旧文件中未找到（{3}）",
                        oldName, newName, tagName, oldPlaneErr ?? "未知原因");
                }
                Debug.WriteLine(string.Format("[AutoAssembly] 旧 {0} [{1}] 局部原点: ({2:F6}, {3:F6}, {4:F6})",
                    oldName, tagName, pOldLocal[0], pOldLocal[1], pOldLocal[2]));

                // ── Step 2：计算旧标签平面全局原点 ───────────────────────────────
                Debug.WriteLine(string.Format("[AutoAssembly] 旧变换: T=({0:F6},{1:F6},{2:F6}) A=({3:F6},{4:F6},{5:F6})",
                    oldTransform[0], oldTransform[1], oldTransform[2],
                    oldTransform[3], oldTransform[4], oldTransform[5]));
                double[,] R_old = EulerToMatrix(oldTransform[3], oldTransform[4], oldTransform[5]);
                double[] pOldGlobal = new double[]
                {
                    R_old[0,0]*pOldLocal[0] + R_old[0,1]*pOldLocal[1] + R_old[0,2]*pOldLocal[2] + oldTransform[0],
                    R_old[1,0]*pOldLocal[0] + R_old[1,1]*pOldLocal[1] + R_old[1,2]*pOldLocal[2] + oldTransform[1],
                    R_old[2,0]*pOldLocal[0] + R_old[2,1]*pOldLocal[1] + R_old[2,2]*pOldLocal[2] + oldTransform[2]
                };
                Debug.WriteLine(string.Format("[AutoAssembly] [{0}] 目标全局坐标: ({1:F6}, {2:F6}, {3:F6})",
                    tagName, pOldGlobal[0], pOldGlobal[1], pOldGlobal[2]));

                // ── Step 3：读取新子装配标签平面局部原点 ─────────────────────────
                double[] pNewLocal = GetTagPlaneOrigin(seApp, newAsmFilePath, tagName, out string newPlaneErr);
                if (pNewLocal == null)
                {
                    return string.Format("[自动对位] 跳过 {0}→{1} [{2}]：新文件中未找到（{3}）",
                        oldName, newName, tagName, newPlaneErr ?? "未知原因");
                }
                Debug.WriteLine(string.Format("[AutoAssembly] 新 {0} [{1}] 局部原点: ({2:F6}, {3:F6}, {4:F6})",
                    newName, tagName, pNewLocal[0], pNewLocal[1], pNewLocal[2]));

                // ── Step 4：读取新 Occurrence 当前变换 ───────────────────────────
                double cox = 0, coy = 0, coz = 0, cax = 0, cay = 0, caz = 0;
                newOcc.GetTransform(out cox, out coy, out coz, out cax, out cay, out caz);
                Debug.WriteLine(string.Format("[AutoAssembly] 新 Occurrence 当前变换: T=({0:F6},{1:F6},{2:F6}) A=({3:F6},{4:F6},{5:F6})",
                    cox, coy, coz, cax, cay, caz));

                // ── Step 5：计算修正平移 T_new = p_old_global - R_new * p_b_local ─
                double[,] R_new = EulerToMatrix(cax, cay, caz);
                double newOx = pOldGlobal[0] - (R_new[0,0]*pNewLocal[0] + R_new[0,1]*pNewLocal[1] + R_new[0,2]*pNewLocal[2]);
                double newOy = pOldGlobal[1] - (R_new[1,0]*pNewLocal[0] + R_new[1,1]*pNewLocal[1] + R_new[1,2]*pNewLocal[2]);
                double newOz = pOldGlobal[2] - (R_new[2,0]*pNewLocal[0] + R_new[2,1]*pNewLocal[1] + R_new[2,2]*pNewLocal[2]);
                Debug.WriteLine(string.Format("[AutoAssembly] [{0}] 修正后平移: T=({1:F6},{2:F6},{3:F6})", tagName, newOx, newOy, newOz));

                // ── Step 6：写回变换（保持旋转角不变）──────────────────────────
                newOcc.PutTransform(newOx, newOy, newOz, cax, cay, caz);
                seApp.DoIdle();

                // 验证写回是否生效
                double vox = 0, voy = 0, voz = 0, vax = 0, vay = 0, vaz = 0;
                newOcc.GetTransform(out vox, out voy, out voz, out vax, out vay, out vaz);
                bool changed = Math.Abs(vox - cox) > 1e-9 || Math.Abs(voy - coy) > 1e-9 || Math.Abs(voz - coz) > 1e-9;
                if (!changed && (Math.Abs(newOx - cox) > 1e-9 || Math.Abs(newOy - coy) > 1e-9 || Math.Abs(newOz - coz) > 1e-9))
                {
                    string warn = string.Format("[自动对位] 警告 {0}→{1} [{2}]：PutTransform 调用成功但位置未发生变化，" +
                        "可能受装配约束限制。当前T=({3:F6},{4:F6},{5:F6})",
                        oldName, newName, tagName, vox, voy, voz);
                    Debug.WriteLine(warn);
                    return warn;
                }

                Debug.WriteLine(string.Format("[AutoAssembly] ✓ [{0}] 对位成功 {1}→{2}，已到达全局 ({3:F4},{4:F4},{5:F4})",
                    tagName, oldName, newName, pOldGlobal[0], pOldGlobal[1], pOldGlobal[2]));
                return null; // 成功
            }
            catch (Exception ex)
            {
                string err = string.Format("[自动对位] 异常 {0}→{1} [{2}]：{3}", oldName, newName, tagName, ex.Message);
                Debug.WriteLine(err);
                return err;
            }
        }

        /// <summary>
        /// 向后兼容包装 — 仅执行 LIB_TAG_MATE 对位（等同于旧行为）。
        /// 新代码请使用 <see cref="AlignByTagPipeline"/>。
        /// </summary>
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
        /// 在指定子装配文件中查找指定名称的参考平面的局部原点坐标（通用）
        /// </summary>
        private static double[] GetTagPlaneOrigin(SEApp seApp, string asmFilePath, string tagName, out string errorMsg)
        {
            errorMsg = null;
            AssemblyDocument doc = null;
            bool openedHere = false;
            Debug.WriteLine(string.Format("[AutoAssembly] GetTagPlaneOrigin 文件={0}, tag={1}",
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
                            try
                            {
                                plane.GetRootPoint(ref rootPt);
                            }
                            catch (Exception grEx)
                            {
                                errorMsg = string.Format("找到平面 {0} 但 GetRootPoint 调用失败: {1}", tagName, grEx.Message);
                                return null;
                            }
                            if (rootPt != null && rootPt.Length >= 3)
                            {
                                double px = (double)rootPt.GetValue(0);
                                double py = (double)rootPt.GetValue(1);
                                double pz = (double)rootPt.GetValue(2);
                                Debug.WriteLine(string.Format("[AutoAssembly] 在 {0} 中找到 {1}，原点: ({2:F6}, {3:F6}, {4:F6})",
                                    System.IO.Path.GetFileName(asmFilePath), tagName, px, py, pz));
                                return new[] { px, py, pz };
                            }
                            else
                            {
                                errorMsg = string.Format("找到平面 {0} 但 GetRootPoint 返回空数组", tagName);
                                return null;
                            }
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
