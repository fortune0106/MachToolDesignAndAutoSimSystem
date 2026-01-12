using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Forms;
using System.Drawing;

namespace test_ax
{
    public partial class AsmModelLoaderWindow : Window
    {
        private IntPtr _embeddedHwnd = IntPtr.Zero;
        private int _originalWindowStyle = 0;

        public AsmModelLoaderWindow()
        {
            InitializeComponent();
            DataContext = new AsmModelLoaderViewModel();
            this.Closed += AsmModelLoaderWindow_Closed;
            panelHost.Resize += PanelHost_Resize;
        }

        private void AsmModelLoaderWindow_Closed(object sender, System.EventArgs e)
        {
            UnembedSolidEdge();
            SolidEdgeHelper.ReleaseResources();
        }

        private void BtnEmbedAsm_Click(object sender, RoutedEventArgs e)
        {
            // 选择文件：如果 ViewModel 已有 SelectedFilePath 就使用它，否则弹出对话框
            var vm = DataContext as AsmModelLoaderViewModel;
            string asmPath = vm?.SelectedFilePath;
            if (string.IsNullOrEmpty(asmPath))
            {
                using (var ofd = new OpenFileDialog())
                {
                    ofd.Filter = "Solid Edge 装配体 (*.asm)|*.asm|所有文件 (*.*)|*.*";
                    if (ofd.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
                    asmPath = ofd.FileName;
                }
            }

            // 连接 Solid Edge（若未运行尝试启动）
            if (!SolidEdgeHelper.Connect())
            {
                System.Windows.MessageBox.Show("连接 Solid Edge 失败，请确认已安装并可用，或以管理员权限运行本程序。", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // 打开 asm 文件
            if (!SolidEdgeHelper.OpenAsmFile(asmPath))
            {
                System.Windows.MessageBox.Show("打开 .asm 文件失败。", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // 等待装配体窗口出现（最多等待 10 秒）
            IntPtr asmHwnd = SolidEdgeHelper.WaitForAssemblyWindow(10000, 300);
            if (asmHwnd == IntPtr.Zero)
            {
                string diag = SolidEdgeHelper.GetTopLevelWindowsInfo();
                var win = new DiagnosticWindow(diag);
                win.Owner = this;
                win.ShowDialog();

                System.Windows.MessageBox.Show("打开装配体成功，但未能在系统中检测到装配体窗口（可能窗口创建较慢或 Solid Edge 以管理员运行）。请检查诊断信息。", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // 嵌入并修改样式
            _embeddedHwnd = asmHwnd;
            _originalWindowStyle = GetWindowLong(asmHwnd, GWL_STYLE);
            int style = _originalWindowStyle;
            style &= ~WS_CAPTION;
            style &= ~WS_THICKFRAME;
            SetWindowLong(asmHwnd, GWL_STYLE, style);

            SetParent(asmHwnd, panelHost.Handle);
            try { panelHost.Dock = DockStyle.Fill; } catch { }
            int w = panelHost.ClientSize.Width;
            int h = panelHost.ClientSize.Height;
            MoveWindow(asmHwnd, 0, 0, w, h, true);

            System.Windows.MessageBox.Show("Solid Edge 已嵌入到窗口中，可在面板中操作模型。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void PanelHost_Resize(object sender, EventArgs e)
        {
            if (_embeddedHwnd != IntPtr.Zero)
            {
                MoveWindow(_embeddedHwnd, 0, 0, panelHost.ClientSize.Width, panelHost.ClientSize.Height, true);
            }
        }

        private void BtnUnembedAsm_Click(object sender, RoutedEventArgs e)
        {
            UnembedSolidEdge();
        }

        private void BtnHideUI_Click(object sender, RoutedEventArgs e)
        {
            IntPtr seHwnd = SolidEdgeHelper.GetApplicationWindowHandle();
            if (seHwnd == IntPtr.Zero)
            {
                System.Windows.MessageBox.Show("未找到 Solid Edge 窗口。", "错误", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                return;
            }

            var candidates = SolidEdgeHelper.GetHideCandidates(seHwnd);
            if (candidates == null || candidates.Count == 0)
            {
                System.Windows.MessageBox.Show("未找到可隐藏的工具栏窗口（已跳过可能是主视图的窗口）。", "提示", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
                return;
            }

            var list = new System.Collections.Generic.List<CandidateViewModel>();
            foreach (var c in candidates)
            {
                list.Add(new CandidateViewModel { Hwnd = c.Hwnd, Class = c.Class, Text = c.Text, W = c.W, H = c.H });
            }

            var dlg = new CandidateSelectionWindow(list);
            dlg.Owner = this;
            if (dlg.ShowDialog() == true)
            {
                var handles = dlg.GetSelectedHandles();
                SolidEdgeHelper.HideSelectedWindows(handles);
                System.Windows.MessageBox.Show("已隐藏选定的窗口。", "提示", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
            }
        }

        private void BtnRestoreUI_Click(object sender, RoutedEventArgs e)
        {
            SolidEdgeHelper.RestoreApplicationUI();
        }

        private void BtnDiagnose_Click(object sender, RoutedEventArgs e)
        {
            string diag = SolidEdgeHelper.GetTopLevelWindowsInfo();
            var win = new DiagnosticWindow(diag);
            win.Owner = this;
            win.ShowDialog();
        }

        private void UnembedSolidEdge()
        {
            if (_embeddedHwnd == IntPtr.Zero) return;

            SetParent(_embeddedHwnd, IntPtr.Zero);
            try
            {
                // 恢复样式
                SetWindowLong(_embeddedHwnd, GWL_STYLE, _originalWindowStyle);
                MoveWindow(_embeddedHwnd, 0, 0, 800, 600, true);
            }
            catch { }

            _embeddedHwnd = IntPtr.Zero;
            // 释放 Solid Edge 资源（可选）
            SolidEdgeHelper.ReleaseResources();
        }

        #region Win32
        [DllImport("user32.dll")]
        private static extern IntPtr SetParent(IntPtr hWndChild, IntPtr hWndNewParent);

        [DllImport("user32.dll")]
        private static extern bool MoveWindow(IntPtr hWnd, int X, int Y, int nWidth, int nHeight, bool bRepaint);

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        private const int GWL_STYLE = -16;
        private const int WS_CAPTION = 0x00C00000;
        private const int WS_THICKFRAME = 0x00040000;
        #endregion
    }
}
