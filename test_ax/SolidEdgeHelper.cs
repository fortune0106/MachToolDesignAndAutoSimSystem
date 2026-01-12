using SolidEdgeAssembly;
using SolidEdgeFramework;
using SEApplication = SolidEdgeFramework.Application;
using System;
using System.Runtime.InteropServices;
using System.Text;

namespace test_ax
{
    // 简单封装 Solid Edge 装配体读取逻辑，供 ViewModel 调用
    public static class SolidEdgeHelper
    {
        private static SEApplication seApp = null;
        private static AssemblyDocument seAsmDoc = null;

        public static bool Connect()
        {
            try
            {
                seApp = (SEApplication)Marshal.GetActiveObject("SolidEdge.Application");
            }
            catch
            {
                try
                {
                    Type seType = Type.GetTypeFromProgID("SolidEdge.Application");
                    seApp = (SEApplication)Activator.CreateInstance(seType);
                    seApp.Visible = true;
                    seApp.WindowState = 3;
                }
                catch (Exception)
                {
                    seApp = null;
                }
            }

            if (seApp != null)
            {
                try { seApp.DisplayAlerts = false; } catch { }
            }

            return seApp != null;
        }

        public static bool OpenAsmFile(string asmFilePath)
        {
            if (seApp == null || string.IsNullOrEmpty(asmFilePath) || !System.IO.File.Exists(asmFilePath))
                return false;

            try
            {
                var docs = seApp.Documents;
                seAsmDoc = (AssemblyDocument)docs.Open(asmFilePath);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static string ReadAsmContent()
        {
            if (seAsmDoc == null)
                return "请先打开 .asm 装配体文件！";

            StringBuilder asmInfo = new StringBuilder();
            try
            {
                asmInfo.AppendLine("=== 装配体基本信息 ===");
                asmInfo.AppendLine($"文件名称：{seAsmDoc.Name}");
                asmInfo.AppendLine($"文件路径：{seAsmDoc.FullName}");
                try { asmInfo.AppendLine($"组件总数（含子装配体）：{seAsmDoc.Occurrences.Count}"); } catch { }
                asmInfo.AppendLine();

                asmInfo.AppendLine("=== 装配体组件清单 ===");
                var occurrences = seAsmDoc.Occurrences;
                int index = 1;
                foreach (SolidEdgeAssembly.Occurrence occ in occurrences)
                {
                    asmInfo.AppendLine($"[{index}] 组件名称：{occ.Name}");
                    string filePath = "<未知>";
                    try { filePath = occ.OccurrenceFileName; } catch { }
                    bool isSub = false;
                    try { isSub = filePath.EndsWith(".asm", StringComparison.OrdinalIgnoreCase); } catch { }
                    asmInfo.AppendLine($"    组件类型：{(isSub ? "子装配体" : "单个零件")}");
                    asmInfo.AppendLine($"    原始文件路径：{filePath}");
                    asmInfo.AppendLine($"    组件数量（装配实例数）：{occ.Quantity}");
                    asmInfo.AppendLine();
                    index++;
                }

                asmInfo.AppendLine("=== 装配约束信息 ===");
                object constraints = null;
                try { constraints = seAsmDoc.GetType().InvokeMember("Constraints", System.Reflection.BindingFlags.GetProperty, null, seAsmDoc, null); } catch { }
                dynamic dynConstraints = constraints;
                int constraintCount = 0;
                try { constraintCount = dynConstraints.Count; } catch { constraintCount = 0; }
                if (dynConstraints != null && constraintCount > 0)
                {
                    for (int i = 1; i <= constraintCount; i++)
                    {
                        dynamic constraint = null;
                        try { constraint = dynConstraints.Item(i); } catch { continue; }
                        string occ1 = "?", occ2 = "?";
                        try { if (constraint.Occurrence1 != null) occ1 = constraint.Occurrence1.Name; } catch { }
                        try { if (constraint.Occurrence2 != null) occ2 = constraint.Occurrence2.Name; } catch { }
                        string typeStr = "?";
                        try { typeStr = constraint.Type.ToString(); } catch { }
                        asmInfo.AppendLine($"约束 {i}：{typeStr}（关联组件：{occ1} ↔ {occ2}）");
                    }
                }
                else
                {
                    asmInfo.AppendLine("该装配体无明确装配约束！");
                }

                return asmInfo.ToString();
            }
            catch (Exception ex)
            {
                return $"读取 .asm 内容失败：{ex.Message}";
            }
        }

        public static void ReleaseResources()
        {
            if (seAsmDoc != null)
            {
                try { seAsmDoc.Close(); } catch { }
                try { Marshal.ReleaseComObject(seAsmDoc); } catch { }
                seAsmDoc = null;
            }
            if (seApp != null)
            {
                try { seApp.Quit(); } catch { }
                try { Marshal.ReleaseComObject(seApp); } catch { }
                seApp = null;
            }
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        // 尝试查找当前装配体窗口句柄（根据装配体文件名匹配窗口标题）
        public static IntPtr FindAssemblyWindowHandle()
        {
            if (seAsmDoc == null)
                return IntPtr.Zero;

            string titleHint = seAsmDoc.Name; // 通常窗口标题包含文件名
            IntPtr found = IntPtr.Zero;

            EnumWindows((hwnd, lParam) =>
            {
                int length = GetWindowTextLength(hwnd);
                if (length == 0) return true; // continue
                var sb = new System.Text.StringBuilder(length + 1);
                GetWindowText(hwnd, sb, sb.Capacity);
                string text = sb.ToString();
                if (text.IndexOf(titleHint, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    found = hwnd;
                    return false; // stop
                }
                return true; // continue
            }, IntPtr.Zero);

            return found;
        }

        // 返回 Solid Edge 主应用窗口句柄（如果已连接）
        public static IntPtr GetApplicationWindowHandle()
        {
            // 首先尝试查找当前打开的装配体窗口
            IntPtr asmHwnd = FindAssemblyWindowHandle();
            if (asmHwnd != IntPtr.Zero) return asmHwnd;

            // 如果找不到，尝试通过进程寻找 Solid Edge 主窗口
            try
            {
                var procs = System.Diagnostics.Process.GetProcessesByName("SolidEdge");
                foreach (var p in procs)
                {
                    if (p.MainWindowHandle != IntPtr.Zero) return p.MainWindowHandle;
                }
            }
            catch { }

            return IntPtr.Zero;
        }

        // 返回当前系统中具有标题的顶层窗口信息（便于调试）
        public static string GetTopLevelWindowsInfo()
        {
            var sb = new System.Text.StringBuilder();
            try
            {
                EnumWindows((hwnd, lParam) =>
                {
                    int length = GetWindowTextLength(hwnd);
                    if (length == 0) return true;
                    var tb = new System.Text.StringBuilder(length + 1);
                    GetWindowText(hwnd, tb, tb.Capacity);
                    string title = tb.ToString();

                    uint pid = 0;
                    GetWindowThreadProcessId(hwnd, out pid);
                    string procName = "";
                    try { var p = System.Diagnostics.Process.GetProcessById((int)pid); procName = p.ProcessName; } catch { }

                    sb.AppendLine($"HWND: 0x{hwnd.ToString("X8")} PID: {pid} Proc: {procName} Title: {title}");
                    return true;
                }, IntPtr.Zero);
            }
            catch (Exception ex)
            {
                sb.AppendLine("枚举顶层窗口失败：" + ex.Message);
            }

            sb.AppendLine();
            sb.AppendLine("正在查找 SolidEdge 进程：");
            try
            {
                var procs = System.Diagnostics.Process.GetProcessesByName("SolidEdge");
                foreach (var p in procs)
                {
                    sb.AppendLine($"PID: {p.Id} Name: {p.ProcessName} MainWindowHandle: 0x{p.MainWindowHandle.ToInt64():X}");
                }
                if (procs.Length == 0) sb.AppendLine("未找到名为 SolidEdge 的进程。");
            }
            catch (Exception ex)
            {
                sb.AppendLine("获取进程信息失败：" + ex.Message);
            }

            return sb.ToString();
        }

        // 等待装配体窗口出现（OpenAsmFile 后窗口可能需要一点时间创建）
        public static IntPtr WaitForAssemblyWindow(int timeoutMs = 10000, int intervalMs = 300)
        {
            if (seAsmDoc == null) return IntPtr.Zero;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < timeoutMs)
            {
                IntPtr h = FindAssemblyWindowHandle();
                if (h != IntPtr.Zero) return h;
                System.Threading.Thread.Sleep(intervalMs);
            }
            return IntPtr.Zero;
        }

        // 使用 PrintWindow 抓取窗口到 Bitmap
        public static System.Windows.Media.Imaging.BitmapSource CaptureAssemblyWindowPreview()
        {
            IntPtr hwnd = FindAssemblyWindowHandle();
            if (hwnd == IntPtr.Zero) return null;

            RECT rc;
            if (!GetWindowRect(hwnd, out rc)) return null;

            int width = rc.Right - rc.Left;
            int height = rc.Bottom - rc.Top;
            if (width <= 0 || height <= 0) return null;

            IntPtr hBitmap = IntPtr.Zero;
            IntPtr hdc = IntPtr.Zero;
            IntPtr memdc = IntPtr.Zero;
            try
            {
                hdc = GetWindowDC(hwnd);
                memdc = CreateCompatibleDC(hdc);
                hBitmap = CreateCompatibleBitmap(hdc, width, height);
                IntPtr old = SelectObject(memdc, hBitmap);

                // Try PrintWindow first
                bool success = PrintWindow(hwnd, memdc, 0);
                if (!success)
                {
                    // Fallback to BitBlt
                    const int SRCCOPY = 0x00CC0020;
                    const int CAPTUREBLT = 0x40000000;
                    BitBlt(memdc, 0, 0, width, height, hdc, 0, 0, SRCCOPY | CAPTUREBLT);
                }

                SelectObject(memdc, old);

                // Convert hBitmap to BitmapSource
                var bitmap = System.Windows.Interop.Imaging.CreateBitmapSourceFromHBitmap(hBitmap, IntPtr.Zero, System.Windows.Int32Rect.Empty, System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
                // Freeze so it can be safely used across threads (avoid DependencyObject threading issues)
                try { bitmap.Freeze(); } catch { }
                return bitmap;
            }
            catch
            {
                return null;
            }
            finally
            {
                if (hBitmap != IntPtr.Zero) DeleteObject(hBitmap);
                if (memdc != IntPtr.Zero) DeleteDC(memdc);
                if (hdc != IntPtr.Zero) ReleaseDC(hwnd, hdc);
            }
        }

        // 隐藏/恢复 Solid Edge 的工具栏等子窗口（方案 A：通过枚举子窗口并 Hide/Show）
        private static System.Collections.Generic.List<System.IntPtr> _hiddenHandles = new System.Collections.Generic.List<System.IntPtr>();

        public class CandidateInfo
        {
            public System.IntPtr Hwnd { get; set; }
            public string Class { get; set; }
            public string Text { get; set; }
            public int W { get; set; }
            public int H { get; set; }
        }

        public static System.Collections.Generic.List<CandidateInfo> GetHideCandidates(IntPtr mainHwnd)
        {
            var list = new System.Collections.Generic.List<CandidateInfo>();
            if (mainHwnd == IntPtr.Zero) return list;

            // 获取 mainHwnd 的进程 id，确保只隐藏同一进程的子窗口
            uint mainPid = 0;
            try { GetWindowThreadProcessId(mainHwnd, out mainPid); } catch { mainPid = 0; }

            try
            {
                EnumChildWindows(mainHwnd, (hwnd, lParam) =>
                {
                    // 只考虑属于同一进程的子窗口
                    uint pid = 0;
                    try { GetWindowThreadProcessId(hwnd, out pid); } catch { pid = 0; }
                    if (mainPid != 0 && pid != mainPid) return true;

                    var sbClass = new System.Text.StringBuilder(256);
                    GetClassName(hwnd, sbClass, sbClass.Capacity);
                    var cls = sbClass.ToString();

                    var sbText = new System.Text.StringBuilder(256);
                    GetWindowText(hwnd, sbText, sbText.Capacity);
                    var text = sbText.ToString();

                    // 先尝试过滤掉可能是主视图/装配体视图的子窗口（按标题匹配装配体文件名）
                    bool skipDueToAssembly = false;
                    try
                    {
                        if (seAsmDoc != null)
                        {
                            string asmName = seAsmDoc.Name ?? string.Empty;
                            if (!string.IsNullOrEmpty(asmName) && text.IndexOf(asmName, StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                skipDueToAssembly = true;
                            }
                        }
                    }
                    catch { }

                    // 获取窗口大小，避免隐藏大型视图区（可能是 3D 渲染面板）
                    int cw = 0, ch = 0;
                    try
                    {
                        RECT childRect;
                        if (GetWindowRect(hwnd, out childRect))
                        {
                            ch = childRect.Bottom - childRect.Top;
                            cw = childRect.Right - childRect.Left;
                        }
                    }
                    catch { }

                    // 更严格的匹配：只有高度较小且明确为工具栏/命令栏才列为候选
                    bool isMatch = (
                        (cls.IndexOf("Toolbar", StringComparison.OrdinalIgnoreCase) >= 0
                        || cls.IndexOf("ReBar", StringComparison.OrdinalIgnoreCase) >= 0
                        || text.IndexOf("Toolbar", StringComparison.OrdinalIgnoreCase) >= 0
                        || text.IndexOf("CommandBar", StringComparison.OrdinalIgnoreCase) >= 0)
                        && ch > 0 && ch <= 120 && cw >= 100);

                    if (isMatch && !skipDueToAssembly)
                    {
                        list.Add(new CandidateInfo { Hwnd = hwnd, Class = cls, Text = text, W = cw, H = ch });
                    }

                    return true;
                }, IntPtr.Zero);
            }
            catch { }

            return list;
        }

        public static void HideSelectedWindows(System.Collections.Generic.List<System.IntPtr> handles)
        {
            if (handles == null) return;
            foreach (var h in handles)
            {
                try
                {
                    ShowWindow(h, SW_HIDE);
                    // 如果隐藏后导致无法找到装配体主窗口，立即恢复并跳过该句柄
                    System.Threading.Thread.Sleep(100);
                    IntPtr asmHwnd = FindAssemblyWindowHandle();
                    if (asmHwnd == IntPtr.Zero)
                    {
                        // 恢复
                        ShowWindow(h, SW_SHOW);
                        try { System.Windows.MessageBox.Show($"隐藏窗口 0x{h.ToString("X8")} 会导致找不到装配体主窗口，已恢复该窗口。", "警告", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning); } catch { }
                        continue;
                    }

                    _hiddenHandles.Add(h);
                }
                catch { }
            }
        }

        public static void RestoreApplicationUI()
        {
            foreach (var h in _hiddenHandles)
            {
                try { ShowWindow(h, SW_SHOW); } catch { }
            }
            _hiddenHandles.Clear();
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool EnumChildWindows(IntPtr hWndParent, EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true, CharSet = System.Runtime.InteropServices.CharSet.Auto)]
        private static extern int GetClassName(IntPtr hWnd, System.Text.StringBuilder lpClassName, int nMaxCount);

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        private const int SW_HIDE = 0;
        private const int SW_SHOW = 5;

        #region Win32
        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
        private static extern int GetWindowTextLength(IntPtr hWnd);

        [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true, CharSet = System.Runtime.InteropServices.CharSet.Auto)]
        private static extern int GetWindowText(IntPtr hWnd, System.Text.StringBuilder lpString, int nMaxCount);

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [System.Runtime.InteropServices.DllImport("user32.dll")] 
        private static extern IntPtr GetWindowDC(IntPtr hWnd);

        [System.Runtime.InteropServices.DllImport("user32.dll")] 
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [System.Runtime.InteropServices.DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [System.Runtime.InteropServices.DllImport("gdi32.dll")]
        private static extern bool DeleteDC(IntPtr hdc);

        [System.Runtime.InteropServices.DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleBitmap(IntPtr hdc, int nWidth, int nHeight);

        [System.Runtime.InteropServices.DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr hObject);

        [System.Runtime.InteropServices.DllImport("gdi32.dll")]
        private static extern IntPtr SelectObject(IntPtr hdc, IntPtr hObject);

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool PrintWindow(IntPtr hwnd, IntPtr hdcBlt, uint nFlags);

        [System.Runtime.InteropServices.DllImport("gdi32.dll")] 
        private static extern bool BitBlt(IntPtr hdcDest, int nXDest, int nYDest, int nWidth, int nHeight, IntPtr hdcSrc, int nXSrc, int nYSrc, System.Int32 rop);

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }
        #endregion
    }
}
