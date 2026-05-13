using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.Remoting.Contexts;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.UI.WebControls;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Threading;
using System.Xml.Linq;

namespace MachineAutoSim
{
    /// <summary>
    /// MainWindow.xaml 的交互逻辑
    /// </summary>
    public partial class MainWindow : Window
    {
        private static string absPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\.."));
        private static string simdroidPath = ConfigurationManager.AppSettings["simdroidPath"];
        private static string caeLibrary = ConfigurationManager.AppSettings["CaeModelLibrary"];
        private static string anaType = "";
        private static string pythonPath = "";
        private static string oriIbePath = "";
        private static string geometryPath = "";
        private static string originJsonPath = "";
        private static string changeJsonPath = "";
        private static string replaceJsonPath = "";
        private static string matJson = "";
        private static string logPath = "";
        private static string ibeName = "";
        private static SqlHelp sqlHelp = new SqlHelp();
        private static DataMat dataMat = new DataMat();
        private static CaeModel caeModel = new CaeModel();

        // ========== Windows API ==========
        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetParent(IntPtr hWndChild, IntPtr hWndNewParent);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter,
            int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")]
        private static extern IntPtr GetWindowLong64(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")]
        private static extern IntPtr SetWindowLong64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        private static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]

        private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);

        // 必须加这个API（放到你类的最下面即可）
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool RedrawWindow(IntPtr hWnd, IntPtr lprcUpdate, IntPtr hrgnUpdate, uint flags);

        // 常量
        private const int GWL_STYLE = -16;
        private const int GWL_EXSTYLE = -20;
        private const uint WS_CHILD = 0x40000000;
        private const uint WS_POPUP = 0x80000000;
        private const uint WS_CAPTION = 0x00C00000;
        private const uint WS_THICKFRAME = 0x00040000;
        private const uint WS_SYSMENU = 0x00080000;
        private const uint WS_BORDER = 0x00800000;
        private const uint WS_DLGFRAME = 0x00400000;
        private const uint WS_MINIMIZEBOX = 0x00020000;
        private const uint WS_MAXIMIZEBOX = 0x00010000;
        private const uint WS_EX_APPWINDOW = 0x00040000;
        private const uint SWP_FRAMECHANGED = 0x0020;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOZORDER = 0x0004;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const int SW_HIDE = 0;
        private const int SW_SHOW = 5;
        private const int WM_CLOSE = 0x0010;
        // 成员变量
        private Process externalAppProcess;
        private IntPtr embeddedHwnd = IntPtr.Zero;
        private DispatcherTimer windowMonitorTimer;  // 监控定时器
        private IntPtr firstWindowHwnd = IntPtr.Zero; // 首界面句柄（用于对比）

        public MainWindow()
        {
            InitializeComponent();
            List<string> countries = new List<string> { "静力学仿真", "动力学仿真", "热力学仿真"};
            analysisType.ItemsSource = countries;
            analysisType.SelectedIndex = 0;
            workPath.Text = Properties.Settings.Default.workPath; ;

            // 使用WPF的SizeChanged事件（比WinForms的Resize更可靠）
            hostPanel.SizeChanged += (s, e) =>
            {
                if (embeddedHwnd != IntPtr.Zero && IsWindow(embeddedHwnd))
                {
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        UpdateEmbeddedWindowSize();
                    }), DispatcherPriority.Render);
                }
            };

            this.Loaded += (s, e) =>
            {
                if (embeddedHwnd != IntPtr.Zero && IsWindow(embeddedHwnd))
                {
                    UpdateEmbeddedWindowSize();
                }
            };

            this.Closing += MainWindow_Closing;
        }

        public void ExecutePython(string simdroidPath, string pythonPath, string workDirPath, string oriIbePath, string geometryPath, string originJsonPath, string changePartJson,string replaceJsonPath,string matJson, bool cmdWindow,string logFilePath)
        {
            // 1. 创建计时器
            var timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(100)
            };

            long lastFilePosition = 0;  // 记录上次读取位置
            bool isMonitoring = true;   // 控制标志

            timer.Tick += (sender, e) =>
            {
                if (!isMonitoring || !File.Exists(logFilePath)) return;
                try
                {
                    using (var fs = new FileStream(logFilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    using (var sr = new StreamReader(fs))
                    {
                        // 跳转到上次读取位置
                        fs.Seek(lastFilePosition, SeekOrigin.Begin);

                        // 读取新内容
                        string newContent = sr.ReadToEnd();

                        if (!string.IsNullOrEmpty(newContent))
                        {
                            // 更新上次读取位置
                            lastFilePosition = fs.Position;

                            // 在UI线程更新TextBox
                            solveLog.Dispatcher.Invoke(() =>
                            {
                                solveLog.AppendText(newContent);
                                solveLog.ScrollToEnd();  // 自动滚动到底部
                            });
                        }
                    }
                }
                catch (Exception ex)
                {
                    // 读取失败时显示错误
                    solveLog.Dispatcher.Invoke(() =>
                    {
                        solveLog.AppendText($"\n[读取日志错误] {ex.Message}\n");
                    });
                }
            };

            // 启动计时器
            timer.Start();

            string argument = "";
            if (replaceJsonPath == "")
                argument = $"/k \"\"{simdroidPath}\" \"{pythonPath}\" \"{workDirPath}\" \"{oriIbePath}\" \"{geometryPath}\" \"{originJsonPath}\" \"{changePartJson}\"\"";
            else
                argument = $"/k \"\"{simdroidPath}\" \"{pythonPath}\" \"{workDirPath}\" \"{oriIbePath}\" \"{geometryPath}\" \"{originJsonPath}\" \"{changePartJson}\" \"{replaceJsonPath}\" \"{matJson}\"\"";

            // 2. 配置 CMD 进程
            var psi = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = argument,
                UseShellExecute = false,
                CreateNoWindow = cmdWindow,
            };

            var p = new Process { StartInfo = psi, EnableRaisingEvents = true };

            // 3. 进程退出时停止计时器
            p.Exited += (s, e) =>
            {
                int exitCode = p.ExitCode;

                this.Dispatcher.Invoke(() =>
                {
                    timer.Stop();
                });

                p.Dispose();
            };

            // 4. 启动进程
            p.Start();
        }


        public void ExecuteFirstPython(string simdroidPath, string pythonPath, string workDirPath, string geometryPath, string jsonPath,bool cmdWindow, string logFilePath,string tempMatPath)
        {
            // 1. 创建计时器
            var timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(100)
            };

            long lastFilePosition = 0;  // 记录上次读取位置
            bool isMonitoring = true;   // 控制标志

            timer.Tick += (sender, e) =>
            {
                if (!isMonitoring || !File.Exists(logFilePath)) return;
                try
                {
                    using (var fs = new FileStream(logFilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    using (var sr = new StreamReader(fs))
                    {
                        // 跳转到上次读取位置
                        fs.Seek(lastFilePosition, SeekOrigin.Begin);

                        // 读取新内容
                        string newContent = sr.ReadToEnd();

                        if (!string.IsNullOrEmpty(newContent))
                        {
                            // 更新上次读取位置
                            lastFilePosition = fs.Position;

                            // 在UI线程更新TextBox
                            solveLog.Dispatcher.Invoke(() =>
                            {
                                solveLog.AppendText(newContent);
                                solveLog.ScrollToEnd();  // 自动滚动到底部
                            });
                        }
                    }
                }
                catch (Exception ex)
                {
                    // 读取失败时显示错误
                    solveLog.Dispatcher.Invoke(() =>
                    {
                        solveLog.AppendText($"\n[读取日志错误] {ex.Message}\n");
                    });
                }
            };

            // 启动计时器
            timer.Start();

            string argument = "";
            argument = $"/k \"\"{simdroidPath}\" \"{pythonPath}\" \"{workDirPath}\" \"{geometryPath}\" \"{jsonPath}\" \"{tempMatPath}\"\"";

            // 2. 配置 CMD 进程
            var psi = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = argument,
                UseShellExecute = false,
                CreateNoWindow = cmdWindow,
            };

            var p = new Process { StartInfo = psi, EnableRaisingEvents = true };

            // 3. 进程退出时停止计时器
            p.Exited += (s, e) =>
            {
                int exitCode = p.ExitCode;

                this.Dispatcher.Invoke(() =>
                {
                    timer.Stop();
                });

                p.Dispose();
            };

            // 4. 启动进程
            p.Start();
        }

        private void solveButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!Directory.Exists(simdroidPath) || !File.Exists(simdroidPath + "\\python.exe"))
                {
                    MessageBox.Show("Simdroid路径不存在或不存在python.exe，请检查！");
                }
                else if (!Directory.Exists(workPath.Text))
                {
                    MessageBox.Show("工作路径不存在，请检查！");
                }
                else if (!Function.CheckFileByExtension(workPath.Text, "*.stp", "Modify") && (!Function.CheckFileByExtension(workPath.Text, "*.step", "Modify")))
                {
                    MessageBox.Show("工作路径不存在Modify几何文件，请检查！");
                }
                else if (!Function.CheckFileByExtension(workPath.Text, "*.json", "ChangePart"))
                {
                    MessageBox.Show("工作路径不存在ChangePart.json文件，请检查！");
                }
                else
                {
                    solveLog.Clear();
                    string logType = "";
                    //python脚本路径及分析类型
                    if (analysisType.SelectedIndex == 0)
                    {
                        pythonPath = absPath + "\\script\\Script\\static\\static";
                        anaType = "static";
                        logType = "\\Solving\\SolvingDomain\\solver.log";
                    }
                    else if (analysisType.SelectedIndex == 1)
                    {
                        pythonPath = absPath + "\\script\\Script\\implicit\\implicit";
                        anaType = "implicit";
                        logType = "\\Solving\\SolvingDomain\\solver.log";
                    }
                    else if (analysisType.SelectedIndex == 2)
                    {
                        pythonPath = absPath + "\\script\\Script\\thermal\\thermal";
                        anaType = "thermal";
                        logType = "\\Solving\\StructureWorkbench\\solver.log";
                    }
                    //ibe路径，先读取changeJson，判断是修改尺寸还是替换零件，得到待修改ibe名称，再去数据库中获取ibe和其JSON
                    string[] jsonContent = Function.GetModifyJsonContent(workPath.Text);
                    string[] temp = Function.GetModifyJsonContent2(jsonContent);
                    bool cmdWindow = !Function.GetBool("CmdWindow");
                    //如果temp[0]、[1]、[2]不为空字符串，说明类型为修改尺寸+替换；如果仅[0]为空字符串，说明类型为替换 
                    if (temp[1] != "" && temp[2] != "")
                    {
                        string pythonPath1 = "";
                        string pyName = "";
                        if (temp[0] == "")
                        {
                            pythonPath1 = pythonPath + "_replace.py";
                            pyName = "-replace";
                        }
                        else
                        {
                            pythonPath1 = pythonPath + "_modReplace.py";
                            pyName = "-modReplace";
                        }
                        var (type1, spec1) = Function.SplitByLastUnderscore(temp[1]);
                        //判断原始装配体是否包含型号
                        if (spec1 != "" && type1 != "")
                        {
                            caeModel = sqlHelp.Query<CaeModel>(string.Format("select * from {0} where type='{1}' and spec='{2}';", anaType, type1, spec1), null)[0];
                        }
                        else if (spec1 == "" && type1 != "")
                        {
                            caeModel = sqlHelp.Query<CaeModel>(string.Format("select * from {0} where type='{1}' and spec='';", anaType, type1), null)[0];
                        }
                        Function.CopyFileToNewPath(caeLibrary + "\\" + caeModel.IbePath, workPath.Text, true);
                        Function.CopyFileToNewPath(caeLibrary + "\\" + caeModel.JsonPath, workPath.Text, true);

                        var (type2, spec2) = Function.SplitByLastUnderscore(temp[2]);
                        //判断替换装配体是否包含型号
                        if (spec2 != "" && type2 != "")
                        {
                            caeModel = sqlHelp.Query<CaeModel>(string.Format("select * from {0} where type='{1}' and spec='{2}';", anaType, type2, spec2), null)[0];
                        }
                        else if (spec2 == "" && type2 != "")
                        {
                            caeModel = sqlHelp.Query<CaeModel>(string.Format("select * from {0} where type='{1}' and spec='';", anaType, type2), null)[0];
                        }
                        Function.CopyFileToNewPath(caeLibrary + "\\" + caeModel.IbePath, workPath.Text, true);
                        Function.CopyFileToNewPath(caeLibrary + "\\" + caeModel.JsonPath, workPath.Text, true);

                        string[] unusedMat = Function.GetUnuseMaterial(Function.GetChangePart(jsonContent), workPath.Text + "\\" + Function.JoinPath(type2, spec2) + ".json", Function.ReadMaterialJson(workPath.Text + "\\" + Function.JoinPath(type1, spec1) + ".json", "value"));

                        //生成在原始装配中不存在的材料，供python程序使用
                        Function.writeMat(unusedMat, workPath.Text);
                        oriIbePath = workPath.Text + "\\" + Function.JoinPath(type1, spec1) + ".ibe";
                        geometryPath = workPath.Text + "\\" + Function.FindFirstModifyStepFile(workPath.Text);
                        originJsonPath = workPath.Text + "\\" + Function.JoinPath(type1, spec1) + ".json";
                        changeJsonPath = workPath.Text + "\\" + Function.FindFirstChangeJsonFile(workPath.Text);
                        replaceJsonPath = workPath.Text + "\\" + Function.JoinPath(type2, spec2) + ".json";
                        matJson = workPath.Text + "\\tempMat.json";
                        logPath = workPath.Text + "\\" + Function.JoinPath(type1, spec1) + pyName + logType;
                        if (File.Exists(logPath))
                            File.Delete(logPath);
                        ExecutePython(simdroidPath + "\\python.exe", pythonPath1, workPath.Text, oriIbePath, geometryPath, originJsonPath, changeJsonPath, replaceJsonPath, matJson, cmdWindow, logPath);
                    }
                    else if (temp[0]!="") //如果temp[1]\[2]为空，temp[0]不为空，则仅为修改尺寸
                    {
                        
                        var (type, spec) = Function.SplitByLastUnderscore(temp[0]);
                        //判断原始装配体是否包含型号
                        if (spec != "" && type != "")
                        {
                            caeModel = sqlHelp.Query<CaeModel>(string.Format("select * from {0} where type='{1}' and spec='{2}';", anaType, type, spec), null)[0];
                        }
                        else if (spec == "" && type != "")
                        {
                            caeModel = sqlHelp.Query<CaeModel>(string.Format("select * from {0} where type='{1}' and spec='';", anaType, type), null)[0];
                        }
                        Function.CopyFileToNewPath(caeLibrary + "\\" + caeModel.IbePath, workPath.Text, true);
                        Function.CopyFileToNewPath(caeLibrary + "\\" + caeModel.JsonPath, workPath.Text, true);

                        string pythonPath1 = pythonPath + "_modify.py";
                        oriIbePath = workPath.Text + "\\" + Function.JoinPath(type, spec) + ".ibe";
                        geometryPath = workPath.Text + "\\" + Function.FindFirstModifyStepFile(workPath.Text);
                        originJsonPath = workPath.Text + "\\" + Function.JoinPath(type, spec) + ".json";
                        changeJsonPath = workPath.Text + "\\" + Function.FindFirstChangeJsonFile(workPath.Text);
                        logPath = workPath.Text + "\\" + Function.JoinPath(type, spec) + "-modify" + logType;

                        if (File.Exists(logPath))
                            File.Delete(logPath);
                        ExecutePython(simdroidPath + "\\python.exe", pythonPath1, workPath.Text, oriIbePath, geometryPath, originJsonPath, changeJsonPath, "", "", cmdWindow, logPath); 
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.ErrorLog("提交计算出错", ex);
            }
        }

        private void workPathSelect_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            try
            {
                // 读取上次保存的路径
                string lastPath = Properties.Settings.Default.workPath;
                using (var folderDialog = new System.Windows.Forms.FolderBrowserDialog())
                {
                    // 可选：对话框描述文字
                    folderDialog.Description = "请选择目标文件夹";
                    // 可选：初始目录
                    //folderDialog.SelectedPath = ConfigurationManager.AppSettings["workPath"];
                    // 自动用上一次路径
                    folderDialog.SelectedPath = string.IsNullOrEmpty(lastPath)
                        ? Environment.GetFolderPath(Environment.SpecialFolder.Desktop)
                        : lastPath;
                    // 可选：是否显示新建文件夹按钮（默认true）
                    folderDialog.ShowNewFolderButton = true;
                    // 弹出对话框，判断用户是否确认
                    if (folderDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                    {
                        // 获取选中的文件夹路径
                        workPath.Text = folderDialog.SelectedPath;
                        Properties.Settings.Default.workPath = folderDialog.SelectedPath;
                        Properties.Settings.Default.Save(); // 立即保存
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.ErrorLog("选择json文件出错", ex);
            }
        }

        private void resultButton_Click(object sender, RoutedEventArgs e)
        {

            string[] temp = Function.GetModifyJsonContent2(Function.GetModifyJsonContent(workPath.Text));
            if (temp[0] != "" && temp[1] == "" && temp[2] == "")
            {
                ibeName = temp[0] + "-modify.ibe";
            }
            else if (temp[0] == "" && temp[1] != "" && temp[2] != "")
            {
                ibeName = temp[1] + "-replace.ibe";
            }
            else if (temp[0] != "" && temp[1] != "" && temp[2] != "")
            {
                ibeName = temp[1] + "-modifyReplace.ibe";
            }
            string argument = $"/c \"\"{simdroidPath}\\python.exe\" \"{absPath}\\script\\Script\\openIBE.py\" \"{workPath.Text}\" \"{analysisType.SelectedIndex}\" \"{simdroidPath}\" \"{ibeName}\"\"";
            if (!File.Exists(workPath.Text + "\\" + ibeName))
            {
                MessageBox.Show("工作路径下不存在修改后的ibe:" + ibeName);
            }
            else
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = argument,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WorkingDirectory = workPath.Text
                };
                var p = new Process { StartInfo = psi, EnableRaisingEvents = true };
                StringBuilder errorOutput = new StringBuilder();
                p.ErrorDataReceived += (s, args) =>
                {
                    if (!string.IsNullOrEmpty(args.Data))
                        errorOutput.AppendLine(args.Data);
                };
                p.OutputDataReceived += BatProcess_OutputDataReceived;
                p.Exited += (s, args) =>
                {
                    if (errorOutput.Length > 0)
                    {
                        Dispatcher.Invoke(() =>
                        {
                            MessageBox.Show($"Python错误输出:\n{errorOutput}", "错误",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                        });
                    }
                };
                p.Start();
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();
            }
        }

        private void jsonConfig_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!Directory.Exists(simdroidPath) || !File.Exists(simdroidPath + "\\python.exe"))
                {
                    MessageBox.Show("Simdroid路径不存在或不存在python.exe，请检查！");
                }
                else if (!Directory.Exists(workPath.Text))
                {
                    MessageBox.Show("工作路径不存在，请检查！");
                }
                else if (!Function.CheckFileByExtension1(workPath.Text, "*.stp") && (!Function.CheckFileByExtension1(workPath.Text, "*.step")))
                {
                    MessageBox.Show("工作路径不存在几何文件，请检查！");
                }
                else
                {

                    string geoFileName = Function.FindFirstStepFile(workPath.Text);
                    // 1. 删除文件（如果存在）
                    Function.DeleteFile(workPath.Text, geoFileName.Split('.')[0] + ".ibe");
                    string tempPath = workPath.Text + "\\" + geoFileName.Split('.')[0];
                    Function.DeleteAllFile(tempPath);

                    List<DataMat> mats = sqlHelp.Query<DataMat>(string.Format("select Name from material;"), null);
                    Function.writeMatName(mats, tempPath);

                    pythonPath = absPath + "\\script\\Script\\openJson.py";
                    // 3. 配置Process（异步启动，不等待）
                    ProcessStartInfo startInfo = new ProcessStartInfo
                    {
                        FileName = "cmd.exe",
                        Arguments = $"/c \"\"{simdroidPath + "\\python.exe"}\" \"{pythonPath}\" \"{workPath.Text}\" \"{workPath.Text + "\\" + geoFileName}\" \"{analysisType.SelectedIndex}\" \"{simdroidPath}\"\"",
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        // 可选：重定向错误流（排查Process启动失败原因，不影响异步执行）
                        RedirectStandardError = true,
                        StandardErrorEncoding = Encoding.UTF8
                    };
                    Process.Start(startInfo);
                }
            }
            catch (Exception ex)
            {
                LogHelper.ErrorLog("配置json出错", ex);
            }
        }

        private void ruleConfig_Click(object sender, RoutedEventArgs e)
        {
            // 弹出子窗口
            Window1 child = new Window1();

            // 方式1：非模态（可切回主窗口）
            child.Show();

            // 方式2：模态弹窗（必须关掉子窗口才能操作主窗口）
            // child.ShowDialog();
            child.staticRadio.IsChecked = true;
            child.staticControl.Visibility = Visibility.Visible;
        }

        private void firstSolve_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!Directory.Exists(simdroidPath) || !File.Exists(simdroidPath + "\\python.exe"))
                {
                    MessageBox.Show("Simdroid路径不存在或不存在python.exe，请检查！");
                }
                else if (!Directory.Exists(workPath.Text))
                {
                    MessageBox.Show("工作路径不存在，请检查！");
                }
                else if (!Function.CheckFileByExtension1(workPath.Text, "*.stp") && (!Function.CheckFileByExtension1(workPath.Text, "*.step")))
                {
                    MessageBox.Show("工作路径不存在几何文件，请检查！");
                }
                else
                {
                    string geoFileName = Function.FindFirstStepFile(workPath.Text);
                    string nameWithoutExt = geoFileName.Split('.')[0];
                    if (!Function.SameNameDifExt(workPath.Text, nameWithoutExt, "json"))
                    {
                        MessageBox.Show("工作路径不存在与几何文件同名的json，请检查！");
                    }
                    else
                    {
                        pythonPath = "";
                        //判断工况
                        if (analysisType.SelectedIndex == 0)
                            pythonPath = absPath + "\\script\\Script\\static\\static.py";
                        else if (analysisType.SelectedIndex == 1)
                            pythonPath = absPath + "\\script\\Script\\implicit\\implicit.py";
                        else if (analysisType.SelectedIndex == 2)
                        {
                            pythonPath = absPath + "\\script\\Script\\thermal\\thermal.py";
                            logPath = workPath.Text + "\\" + nameWithoutExt + "\\Solving\\ThermalWorkbench\\solver.log";
                        }
                        geometryPath = workPath.Text + "\\" + geoFileName;
                        string jsonPath = workPath.Text + "\\" + nameWithoutExt + ".json";
                        logPath = workPath.Text + "\\" + nameWithoutExt + "\\Solving\\SolvingDomain\\solver.log";
                        bool cmdWindow = !Function.GetBool("CmdWindow");
                        string[] matNames = Function.GetMatNames(jsonPath);
                        Function.writeMat(matNames, workPath.Text);

                        ExecuteFirstPython(simdroidPath + "\\python.exe", pythonPath, workPath.Text, geometryPath, jsonPath, cmdWindow, logPath, workPath.Text + "\\tempMat.json");
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.ErrorLog("一次计算出错", ex);
            }
        }

        private void saveData_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!Directory.Exists(workPath.Text))
                {
                    MessageBox.Show("工作路径不存在，请检查！");
                }
                else if (!Function.CheckFileByExtension1(workPath.Text, "*.ibe"))
                {
                    MessageBox.Show("工作路径不存在ibe文件，请检查！");
                }
                else
                {
                    string ibeFileName = Function.FindFirstIbeFile(workPath.Text);
                    string nameWithoutExt = ibeFileName.Split('.')[0];
                    if (!Function.SameNameDifExt(workPath.Text, nameWithoutExt, "json"))
                    {
                        MessageBox.Show("工作路径不存在与ibe文件同名的json，请检查！");
                    }
                    else
                    {
                        //判断仿真类型
                        string anaType, type, ibePath, jsonPath = "";
                        string spec = "";
                        if (analysisType.SelectedIndex == 0) { anaType = "static"; }
                        else if (analysisType.SelectedIndex == 1) { anaType = "implicit"; }
                        else { anaType = "thermal"; }
                        //根据文件名得到模型名称和型号
                        string[] names = nameWithoutExt.Split('_');
                        if (names.Length == 1) { type = names[0]; }
                        else if (names.Length == 2)
                        {
                            type = names[0];
                            spec = names[1];
                        }
                        else
                        {
                            type = string.Join("_", names, 0, names.Length - 1);
                            spec = names[names.Length - 1];
                        }
                        ibePath = anaType + "\\\\" + nameWithoutExt + "\\\\" + nameWithoutExt + ".ibe";//拼接ibe路径
                        jsonPath = anaType + "\\\\" + nameWithoutExt + "\\\\" + nameWithoutExt + ".json";//拼接json路径
                        //如果数据库已有相同名称和型号的数据，则询问是否更新，否则插入新的数据
                        List<CaeModel> caeModel = sqlHelp.Query<CaeModel>(string.Format("select * from {0} where type='{1}' and spec='{2}';", anaType, type, spec), null);
                        if (caeModel == null || caeModel.Count == 0)
                        {
                            sqlHelp.Execute(string.Format("insert into {0}(MainId,Type,Spec,IbePath,JsonPath) values(UUID(),'{1}','{2}','{3}','{4}');", anaType, type, spec, ibePath, jsonPath), null);
                            MessageBox.Show("数据库添加成功！");
                        }
                        else
                        {
                            MessageBoxResult result = MessageBox.Show("数据库已有相同名称和型号的数据，是否更新？", "确认", MessageBoxButton.YesNo);
                            if (result == MessageBoxResult.Yes)
                            {
                                sqlHelp.Execute(string.Format("update {0} set IbePath='{1}',JsonPath='{2}' where type='{3}' and spec='{4}';", anaType, ibePath, jsonPath, type, spec), null);
                                MessageBox.Show("数据库更新成功！");
                            }
                        }
                        string destDir = caeLibrary + "\\" + anaType + "\\" + nameWithoutExt;
                        if (!string.IsNullOrEmpty(destDir) && !Directory.Exists(destDir))
                        {
                            Directory.CreateDirectory(destDir);
                        }
                        if (File.Exists(destDir + "\\" + nameWithoutExt + ".ibe"))
                        {
                            MessageBoxResult result = MessageBox.Show("仿真模型本地已存在，是否覆盖？", "确认", MessageBoxButton.YesNo);
                            if (result == MessageBoxResult.Yes)
                            {
                                File.Copy(workPath.Text + "\\" + nameWithoutExt + ".ibe", destDir + "\\" + nameWithoutExt + ".ibe", overwrite: true);
                                File.Copy(workPath.Text + "\\" + nameWithoutExt + ".json", destDir + "\\" + nameWithoutExt + ".json", overwrite: true);
                            }
                        }
                        else
                        {
                            File.Copy(workPath.Text + "\\" + nameWithoutExt + ".ibe", destDir + "\\" + nameWithoutExt + ".ibe", overwrite: true);
                            File.Copy(workPath.Text + "\\" + nameWithoutExt + ".json", destDir + "\\" + nameWithoutExt + ".json", overwrite: true);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.ErrorLog("提交计算出错", ex);
            }
        }


        private static IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex)
        {
            if (IntPtr.Size == 8)
                return GetWindowLong64(hWnd, nIndex);
            else
                return new IntPtr(GetWindowLong(hWnd, nIndex));
        }

        private static IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong)
        {
            if (IntPtr.Size == 8)
                return SetWindowLong64(hWnd, nIndex, dwNewLong);
            else
                return new IntPtr(SetWindowLong(hWnd, nIndex, dwNewLong.ToInt32()));
        }

        // 1. 方法定义：进程输出数据接收的事件处理器
        private void BatProcess_OutputDataReceived(object sender, DataReceivedEventArgs e)
        {
            // 2. 过滤空行：如果bat输出的是空内容，直接退出，不处理
            if (string.IsNullOrEmpty(e.Data)) return;

            // 3. 筛选目标行：只处理以"APP_PID:"开头的输出行（自定义标识）
            if (e.Data.StartsWith("APP_PID:"))
            {
                // 4. 截取PID字符串：跳过前8个字符（"APP_PID:"长度=8），并去除首尾空格
                string pidStr = e.Data.Substring(8).Trim();

                // 5. 安全转换字符串为整数PID：转换成功才继续
                if (int.TryParse(pidStr, out int appPid))
                {
                    // 6. 核心：切回WPF主线程（UI线程）执行后续操作
                    Dispatcher.Invoke(async () =>
                    {
                        try
                        {
                            // 7. 根据PID获取外部应用的进程对象
                            externalAppProcess = Process.GetProcessById(appPid);

                            // 8. 异步执行：查找并嵌入外部应用的窗口
                            await FindAndEmbedWindowAsync(appPid);
                        }
                        catch (Exception ex)
                        {
                            // 9. 异常捕获：弹窗提示错误（如PID无效、进程已退出）
                            MessageBox.Show($"处理PID失败: {ex.Message}");
                        }
                    });
                }
            }
        }

        private async Task FindAndEmbedWindowAsync(int processId)
        {
            IntPtr mainWindowHwnd = IntPtr.Zero;
            IntPtr tempSplashWindow = IntPtr.Zero;
            int attempts = 0;
            const int maxAttempts = 1000;
            // ✅ 核心优化1：把查找间隔从200ms改成50ms，极速查找，主界面刚创建就抓到
            const int retryDelayMs = 50;

            while (attempts < maxAttempts && mainWindowHwnd == IntPtr.Zero)
            {
                attempts++;
                var windowList = GetProcessWindows(processId);

                // 1. 识别临时首界面，只标记不嵌入
                if (tempSplashWindow == IntPtr.Zero && windowList.Count == 1)
                {
                    var firstWindow = windowList[0];
                    if (IsWindowValid(firstWindow.hwnd))
                    {
                        tempSplashWindow = firstWindow.hwnd;
                        ShowWindow(tempSplashWindow, SW_HIDE);
                        SetWindowPos(tempSplashWindow, IntPtr.Zero, -32000, -32000, 0, 0, SWP_NOSIZE | SWP_NOMOVE);
                    }
                }

                // 2. 首界面已关闭 → 立即捕获主界面
                if (tempSplashWindow != IntPtr.Zero)
                {
                    bool splashClosed = !IsWindow(tempSplashWindow);
                    if (splashClosed && windowList.Count == 1)
                    {
                        var targetWindow = windowList[0];
                        if (IsWindowValid(targetWindow.hwnd))
                        {
                            mainWindowHwnd = targetWindow.hwnd;
                            // ✅ 核心优化2：找到窗口的【瞬间】直接隐藏，不给它显示的机会
                            ShowWindow(mainWindowHwnd, SW_HIDE);
                            break;
                        }
                    }
                }

                await Task.Delay(retryDelayMs);
            }

            if (mainWindowHwnd == IntPtr.Zero)
            {
                MessageBox.Show("未找到主界面，程序启动异常");
                return;
            }

            // ✅ 核心优化3：双重保险隐藏（彻底杜绝闪现）
            ShowWindow(mainWindowHwnd, SW_HIDE);
            // 移动到屏幕外，彻底不显示
            SetWindowPos(mainWindowHwnd, IntPtr.Zero, -32000, -32000, 0, 0, SWP_NOSIZE | SWP_NOMOVE);

            embeddedHwnd = mainWindowHwnd;
            StartWindowMonitor(processId);
            await EmbedWindowInternalAsync();
        }


        // 窗口有效性校验
        private bool IsWindowValid(IntPtr hwnd)
        {
            return hwnd != IntPtr.Zero && IsWindow(hwnd) && IsWindowVisible(hwnd);
        }

        // 方法定义：传入进程ID，返回 窗口句柄+窗口标题+窗口类名 的元组列表
        private List<(IntPtr hwnd, string title, string className)> GetProcessWindows(int processId)
        {
            // 1. 创建空列表，存储筛选后的有效窗口信息
            var result = new List<(IntPtr, string, string)>();

            // 2. 核心：调用Win32 API 枚举系统所有【顶层窗口】
            // 每找到一个窗口，就执行一次括号内的回调函数
            EnumWindows((hwnd, lParam) =>
            {
                // 3. 获取当前窗口所属的【进程ID】
                GetWindowThreadProcessId(hwnd, out uint pid);

                // 4. 第一层过滤：窗口属于目标进程 + 窗口是【可见】的
                if (pid == processId && IsWindowVisible(hwnd))
                {
                    // 5. 获取窗口标题（Windows API需要用StringBuilder接收文本）
                    var titleBuilder = new StringBuilder(256);
                    GetWindowText(hwnd, titleBuilder, 256);
                    string title = titleBuilder.ToString();

                    // 6. 获取窗口类名（区分窗口类型，如记事本、浏览器、控制台）
                    var classBuilder = new StringBuilder(256);
                    GetClassName(hwnd, classBuilder, 256);
                    string className = classBuilder.ToString();

                    // 7. 第二层过滤：只保留【有标题】+【非控制台窗口】
                    // 排除无标题控件、CMD控制台（ConsoleWindowClass是控制台固定类名）
                    if (!string.IsNullOrWhiteSpace(title) && className != "ConsoleWindowClass")
                    {
                        // 8. 符合所有条件，加入结果列表
                        result.Add((hwnd, title, className));
                    }
                }

                // 9. 返回true：继续枚举下一个窗口；返回false则停止枚举
                return true;
            }, IntPtr.Zero);

            // 10. 返回所有符合条件的窗口信息
            return result;
        }

        private void StartWindowMonitor(int processId)
        {
            windowMonitorTimer?.Stop();
            windowMonitorTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(10) };
            int checkCount = 0;
            windowMonitorTimer.Tick += async (s, e) =>
            {
                checkCount++;
                // 首界面关闭了
                if (firstWindowHwnd != IntPtr.Zero && !IsWindow(firstWindowHwnd))
                {
                    // 立即查找主界面
                    var windows = GetProcessWindows(processId)
                        .Where(w => w.className != "ConsoleWindowClass" && w.hwnd != firstWindowHwnd)
                        .OrderByDescending(w => w.title.Length)
                        .ToList();
                    if (windows.Any())
                    {
                        IntPtr mainWindowHwnd = windows.First().hwnd;
                        if (IsWindow(mainWindowHwnd))
                        {
                            windowMonitorTimer.Stop();
                            // 找到主界面后，立刻移出屏幕 + 隐藏，绝对不闪现
                            SetWindowPos(mainWindowHwnd, IntPtr.Zero, -30000, -30000, 0, 0,
                                SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);
                            ShowWindow(mainWindowHwnd, SW_HIDE);
                            await Task.Delay(30);
                            // 然后正常嵌入（完全使用你原来的逻辑）
                            await Dispatcher.InvokeAsync(async () =>
                            {
                                embeddedHwnd = mainWindowHwnd;
                                await EmbedWindowInternalAsync();
                            });
                            return;
                        }
                    }
                }
                if (checkCount > 1500)
                {
                    windowMonitorTimer.Stop();
                }
            };
            windowMonitorTimer.Start();
        }

        private void UpdateEmbeddedWindowSize()
        {
            if (embeddedHwnd == IntPtr.Zero || !IsWindow(embeddedHwnd))
                return;
            //WinForms 专用：确保拿到真实客户区大小
            hostPanel.PerformLayout();  // 代替 UpdateLayout
            hostPanel.Invalidate();     // 代替 InvalidateVisual
            int width = hostPanel.ClientSize.Width;
            int height = hostPanel.ClientSize.Height;
            SetWindowPos(
                embeddedHwnd,
                IntPtr.Zero,
                0, 0,
                width,
                height,
                SWP_NOZORDER | SWP_NOACTIVATE
            );
            // 🔥 强制外部窗口重绘（关键！解决“不操作就不刷新”）
            RedrawWindow(embeddedHwnd, IntPtr.Zero, IntPtr.Zero,
                0x0001 | 0x0002 | 0x0004);
        }

        private async Task EmbedWindowInternalAsync()
        {
            if (!IsWindow(embeddedHwnd))
                return;
            IntPtr parentHwnd = hostPanel.Handle;
            try
            {
                ShowWindow(embeddedHwnd, SW_HIDE);
                await Task.Delay(30);
                // ========== 你的原有样式代码不动 ==========
                IntPtr stylePtr = GetWindowLongPtr(embeddedHwnd, GWL_STYLE);
                IntPtr exStylePtr = GetWindowLongPtr(embeddedHwnd, GWL_EXSTYLE);
                uint style = (uint)stylePtr.ToInt64();
                uint exStyle = (uint)exStylePtr.ToInt64();
                uint newStyle = (style & ~(
                    WS_CAPTION |
                    WS_THICKFRAME |
                    WS_SYSMENU |
                    WS_BORDER |
                    WS_DLGFRAME |
                    WS_MINIMIZEBOX |
                    WS_MAXIMIZEBOX |
                    WS_POPUP
                )) | WS_CHILD;
                uint newExStyle = (exStyle & ~WS_EX_APPWINDOW);
                SetWindowLongPtr(embeddedHwnd, GWL_STYLE, new IntPtr(newStyle));
                SetWindowLongPtr(embeddedHwnd, GWL_EXSTYLE, new IntPtr(newExStyle));
                SetWindowPos(embeddedHwnd, IntPtr.Zero, 0, 0, 0, 0,
                    SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED);
                // ========== 原有代码结束 ==========
                // 设置父窗口
                IntPtr result = SetParent(embeddedHwnd, parentHwnd);
                if (result == IntPtr.Zero)
                {
                    int error = System.Runtime.InteropServices.Marshal.GetLastWin32Error();
                    string errorMsg = new System.ComponentModel.Win32Exception(error).Message;
                    MessageBox.Show($"SetParent失败!\n错误码: {error}\n错误信息: {errorMsg}");
                    return;
                }
                // 🔥 核心修复：连续2次精准适配（解决初始不匹配）
                await Task.Delay(20);
                UpdateEmbeddedWindowSize();
                await Task.Delay(50);
                UpdateEmbeddedWindowSize();
                // 显示窗口
                ShowWindow(embeddedHwnd, SW_SHOW);
                // 最终保险
                await Task.Delay(80);
                UpdateEmbeddedWindowSize();
                // 新增：再多刷新几次，彻底保证充满
                await Task.Delay(100);
                UpdateEmbeddedWindowSize();
                await Task.Delay(200);
                UpdateEmbeddedWindowSize();
                if (embeddedHwnd != firstWindowHwnd)
                {
                    windowMonitorTimer?.Stop();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"嵌入过程异常: {ex.Message}");
            }
        }

        // 添加关闭事件处理
        private void MainWindow_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            try
            {
                // 方法一：优先尝试优雅关闭（推荐先尝试）
                if (externalAppProcess != null && !externalAppProcess.HasExited)
                {
                    // 先尝试正常关闭外部程序（发送关闭消息）
                    if (embeddedHwnd != IntPtr.Zero && IsWindow(embeddedHwnd))
                    {
                        // 发送 WM_CLOSE 消息，让外部程序正常退出（保存、提示等）
                        SendMessage(embeddedHwnd, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);

                        // 等待最多 3 秒，让程序有时间正常退出
                        if (!externalAppProcess.WaitForExit(3000))
                        {
                            // 如果没退出，则强制杀死进程
                            externalAppProcess.Kill();
                        }
                    }
                    else
                    {
                        // 如果没有句柄，直接杀进程
                        externalAppProcess.Kill();
                    }
                }
            }
            catch (Exception ex)
            {
                // 防止关闭时异常导致 WPF 无法正常退出
                LogHelper.ErrorLog("关闭嵌入程序时出错", ex);
            }
        }


    }
}
