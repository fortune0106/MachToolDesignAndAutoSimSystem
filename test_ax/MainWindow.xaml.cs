using Microsoft.Win32;
using SolidEdgeAssembly;  // 装配体专属对象（核心，用于操作 .asm 文件）
using SolidEdgeFramework; // Solid Edge 核心框架
using SolidEdgePart;      // 零件对象（用于读取装配体中的零件信息）
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

// 修改 using 语句，避免命名冲突
using SEApplication = SolidEdgeFramework.Application;

namespace test_ax
{
    /// <summary>
    /// MainWindow.xaml 的交互逻辑
    /// </summary>
    public partial class MainWindow : System.Windows.Window
    {
        public MainWindow()
        {
            InitializeComponent();
            this.Closed += Window_Closed;
        }
        // 声明全局变量（方便后续操作）
        private SEApplication seApp = null;
        private SolidEdgeAssembly.AssemblyDocument seAsmDoc = null;

        /// <summary>
        /// 连接/启动 Solid Edge
        /// </summary>
        /// <returns>是否连接成功</returns>
        private bool ConnectSolidEdge()
        {
            try
            {
                // 尝试连接已运行的 Solid Edge 实例
                seApp = (SEApplication)Marshal.GetActiveObject("SolidEdge.Application");
            }
            catch (Exception)
            {
                // 无运行实例，启动新的 Solid Edge 实例
                Type seType = Type.GetTypeFromProgID("SolidEdge.Application");
                seApp = (SEApplication)Activator.CreateInstance(seType);
                // 显示 Solid Edge 窗口（默认隐藏，需手动显示）
                seApp.Visible = true;
                seApp.WindowState = 3;
            }

            // 禁用弹出提示（避免操作过程中弹出对话框阻塞程序）
            seApp.DisplayAlerts = false;
            return seApp != null;
        }
        /// <summary>
        /// 打开 .asm 装配体文件
        /// </summary>
        /// <param name="asmFilePath">.asm 文件完整路径（如 D:\MachineTool.asm）</param>
        /// <returns>是否打开成功</returns>
        private bool OpenAsmFile(string asmFilePath)
        {
            if (seApp == null || !System.IO.File.Exists(asmFilePath))
            {
                MessageBox.Show("Solid Edge 未连接或文件不存在！");
                return false;
            }

            try
            {
                // 获取装配体文档集合
                var asmDocs = seApp.Documents;
                // 打开 .asm 文件
                seAsmDoc = (AssemblyDocument)asmDocs.Open(asmFilePath);
                MessageBox.Show($"成功打开装配体：{seAsmDoc.Name}");
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"打开 .asm 文件失败：{ex.Message}");
                return false;
            }
        }
        /// <summary>
        /// 读取 .asm 装配体核心内容
        /// </summary>
        /// <returns>装配体信息字符串（用于显示）</returns>
        private string ReadAsmContent()
        {
            if (seAsmDoc == null)
            {
                return "请先打开 .asm 装配体文件！";
            }

            StringBuilder asmInfo = new StringBuilder();
            try
            {
                // 1. 读取装配体基本信息
                asmInfo.AppendLine("=== 装配体基本信息 ===");
                asmInfo.AppendLine($"文件名称：{seAsmDoc.Name}");
                asmInfo.AppendLine($"文件路径：{seAsmDoc.FullName}");
                asmInfo.AppendLine($"组件总数（含子装配体）：{seAsmDoc.Occurrences.Count}");
                asmInfo.AppendLine();

                // 2. 读取装配体中的所有组件（零件/子装配体，即 BOM 清单核心）
                asmInfo.AppendLine("=== 装配体组件清单 ===");
                SolidEdgeAssembly.Occurrences occurrences = seAsmDoc.Occurrences;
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
                    asmInfo.AppendLine($"    约束状态：<未实现检测>");
                    asmInfo.AppendLine();
                    index++;
                }

                // 3. 读取装配约束信息（可选，按需提取）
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

        private void btnShowAsmContent_Click(object sender, RoutedEventArgs e)
        {
            string asmContent = ReadAsmContent();
            txtAsmInfo.Text = asmContent;
        }

        private void OpenAsmViewer_Click(object sender, RoutedEventArgs e)
        {
            var win = new AsmModelLoaderWindow();
            win.Owner = this;
            win.Show();
        }

        /// <summary>
        /// 释放 Solid Edge COM 资源
        /// </summary>
        private void ReleaseSolidEdgeResource()
        {
            // 关闭 .asm 文件
            if (seAsmDoc != null)
            {
                seAsmDoc.Close();
                Marshal.ReleaseComObject(seAsmDoc);
                seAsmDoc = null;
            }

            // 退出 Solid Edge（若为程序启动的实例，按需选择是否退出）
            if (seApp != null)
            {
                seApp.Quit();
                Marshal.ReleaseComObject(seApp);
                seApp = null;
            }

            // 强制垃圾回收
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        // 窗体关闭时自动释放
        private void Window_Closed(object sender, EventArgs e)
        {
            ReleaseSolidEdgeResource();
        }

        private void btnOperateAsm_Click(object sender, RoutedEventArgs e)
        {
            // 1. 连接 Solid Edge
            if (!ConnectSolidEdge())
            {
                return;
            }

            // 2. 选择 .asm 文件（通过文件对话框）
            var ofd = new Microsoft.Win32.OpenFileDialog();
            ofd.Filter = "Solid Edge 装配体文件 (*.asm)|*.asm|所有文件 (*.*)|*.*";
            if (ofd.ShowDialog() != true)
            {
                return;
            }

            // 3. 打开 .asm 文件
            if (!OpenAsmFile(ofd.FileName))
            {
                return;
            }

            // 4. 读取并显示内容
            btnShowAsmContent_Click(null, null);
        }
    }
}
