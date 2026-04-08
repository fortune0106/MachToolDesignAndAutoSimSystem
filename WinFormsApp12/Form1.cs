using Newtonsoft.Json.Linq;
using System;
using System.Configuration;
using System.Diagnostics;
using System.Formats.Tar;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows.Forms;
using System.Xml.Linq;
using WinFormsApp;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;


namespace WinFormsApp1
{
    public partial class Form1 : Form
    {
        private static string absPath = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\..")) + "\\script";
        private static string workPath = absPath;
        private static string simdroidPath = "";
        private static string geometryPath = "";
        private static string materialCsvPath = "";
        private static string jsonPath = "";
        private static string pythonPath = "";
        private static string logPath = "";
        private static SqlHelp sqlHelp = new SqlHelp();
        private static DataMat dataMat = new DataMat();
        private static CaeModel caeModel = new CaeModel();
        public Form1()
        {
            InitializeComponent();
        }
        private void Form1_Load(object sender, EventArgs e)
        {
            try
            {
                List<string> nameList = new List<string>();
                JObject jsonObj = JObject.Parse(File.ReadAllText(absPath + "\\other\\model.json"));
                foreach (JProperty prop in jsonObj.Properties())
                {
                    nameList.Add(prop.Name);
                }
                comboBox2.Items.AddRange(nameList.ToArray());
                comboBox2.SelectedIndex = 0;

                JToken? node = jsonObj[comboBox2.Text];
                JArray nodeArray = (JArray)node;
                richTextBox2.Lines = nodeArray.ToObject<string[]>();

                string[] items1 = { "通用静力分析", "隐式动力学分析", "热力学分析" };
                comboBox1.Items.AddRange(items1);
                comboBox1.SelectedIndex = 0;

                if (Directory.Exists(WinFormsApp.Properties.Settings.Default.libraryPath))
                {
                    textBox2.Text = WinFormsApp.Properties.Settings.Default.libraryPath;
                }
                if (Directory.Exists(WinFormsApp.Properties.Settings.Default.simdroidPath))
                {
                    textBox3.Text = WinFormsApp.Properties.Settings.Default.simdroidPath;
                }
                richTextBox1.Clear();
            }
            catch (Exception ex)
            {
                LogHelper.ErrorLog("首页加载出错", ex);
            }
        }

        private void comboBox2_SelectedIndexChanged(object sender, EventArgs e)
        {
            try
            {
                JObject jsonObj = JObject.Parse(File.ReadAllText(absPath + "\\other\\model.json"));
                JToken? node = jsonObj[comboBox2.Text];
                JArray nodeArray = (JArray)node;
                richTextBox2.Lines = nodeArray.ToObject<string[]>();
            }
            catch (Exception ex)
            {
                LogHelper.ErrorLog("模型列表加载出错", ex);
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            try
            {
                OpenFileDialog openFileDialog = new OpenFileDialog();
                openFileDialog.Filter = "STEP 文件 (*.step;*.stp)|*.step;*.stp|" + "IGES 文件 (*.iges;*.igs)|*.iges;*.igs";
                openFileDialog.Title = "请选择几何文件";

                //核心：自动用上一次文件所在的路径
                string lastPath = WinFormsApp.Properties.Settings.Default.geoPath;

                if (!string.IsNullOrEmpty(lastPath) && Directory.Exists(Path.GetDirectoryName(lastPath)))
                {
                    // 打开上一次文件所在的文件夹
                    openFileDialog.InitialDirectory = Path.GetDirectoryName(lastPath);
                }
                else
                {
                    // 没有记录 → 默认打开桌面
                    openFileDialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                }

                // 选择文件
                if (openFileDialog.ShowDialog() == DialogResult.OK)
                {
                    // 获取选择的文件完整路径
                    string selectedFile = openFileDialog.FileName;

                    // 显示到你的文本框（你自己改控件名）
                    textBox1.Text = selectedFile;

                    //保存这次选择的文件路径（下次自动用）
                    WinFormsApp.Properties.Settings.Default.geoPath = selectedFile;
                    WinFormsApp.Properties.Settings.Default.Save();
                }
            }
            catch (Exception ex)
            {
                LogHelper.ErrorLog("选择几何文件出错", ex);
            }
        }


        private void button9_Click(object sender, EventArgs e)
        {
            try
            {
                if (textBox3.Text == "" || !Directory.Exists(textBox3.Text)|| !File.Exists(textBox3.Text + "\\python.exe"))
                {
                    MessageBox.Show("Simdroid路径不存在或路径下没有python程序，请检查！");
                }
                else if (textBox2.Text == ""|| !Directory.Exists(textBox2.Text))
                {
                    MessageBox.Show("仿真库路径不存在，请选择！");
                }
                else if (textBox1.Text == ""|| !File.Exists(textBox1.Text))
                {
                    MessageBox.Show("几何文件不存在，请检查！");
                }
                else
                {
                    string fileName = Path.GetFileNameWithoutExtension(textBox1.Text);
                    // 1. 删除文件（如果存在）
                    DeleteFileIfExists(textBox2.Text+"\\"+fileName+".ibe");
                    string matNamePath = textBox2.Text + "\\" + fileName;
                    if (!Directory.Exists(matNamePath))
                        Directory.CreateDirectory(matNamePath);
                    
                    List<DataMat> mats = sqlHelp.Query<DataMat>(string.Format("select Name from material;"), null);
                    writeMatName(mats, matNamePath);

                    pythonPath = absPath + "\\openJson.py";
                    // 3. 配置Process（异步启动，不等待）
                    ProcessStartInfo startInfo = new ProcessStartInfo
                    {
                        FileName = "cmd.exe",
                        Arguments = $"/c \"\"{textBox3.Text + "\\python.exe"}\" \"{pythonPath}\" \"{textBox2.Text}\" \"{textBox1.Text}\" \"{comboBox1.SelectedIndex}\" \"{textBox3.Text}\"\"",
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
                LogHelper.ErrorLog("查看结果出错", ex);
            }
        }

        public static bool GetBool(string key, bool defaultValue = false) =>
                bool.TryParse(ConfigurationManager.AppSettings[key], out bool v) ? v : defaultValue;

        private void button5_Click(object sender, EventArgs e)
        {
            try
            {
                bool perform = true;
                if (textBox3.Text == "" || !Directory.Exists(textBox3.Text) || !File.Exists(textBox3.Text + "\\python.exe"))
                {
                    MessageBox.Show("Simdroid路径不存在或路径下没有python程序，请检查！");
                }
                else if (textBox2.Text == "" || !Directory.Exists(textBox2.Text))
                {
                    MessageBox.Show("仿真库路径不存在，请选择！");
                }
                else if (textBox1.Text == "" || !File.Exists(textBox1.Text))
                {
                    MessageBox.Show("几何文件不存在，请检查！");
                }
                else if (textBox7.Text == ""|| !File.Exists(textBox7.Text))
                {
                    MessageBox.Show("配置json文件不存在，请检查！");
                    perform = false;
                }

                if (perform)
                {
                    richTextBox1.Clear();
                    textBox4.Text = textBox2.Text + "\\" + getIbeName(textBox7.Text) + ".ibe";
                    simdroidPath = textBox3.Text + "\\python.exe";
                    workPath = textBox2.Text;
                    geometryPath = textBox1.Text;

                    jsonPath = textBox7.Text;

                    string name = getIbeName(textBox7.Text);
                    logPath = textBox2.Text + "\\" + name + "\\Solving\\SolvingDomain\\solver.log";
                    bool cmdWindow = !GetBool("CmdWindow");
                    timer1.Start();

                    writeMat(jsonPath);//读取材料文件并写入临时txt文件
                    materialCsvPath = absPath + "\\other\\tempMat.json";
                    //判断工况
                    if (comboBox1.SelectedIndex == 0)
                        pythonPath = absPath + "\\static\\static.py";
                    else if (comboBox1.SelectedIndex == 1)
                        pythonPath = absPath + "\\implicit\\implicit.py";
                    else if (comboBox1.SelectedIndex == 2)
                    {
                        pythonPath = absPath + "\\thermal\\thermal.py";
                        logPath = textBox2.Text + "\\" + name + "\\Solving\\StructureWorkbench\\solver.log";
                    }
                    if (File.Exists(logPath))
                        File.Delete(logPath);

                    var psi = new ProcessStartInfo
                    {
                        FileName = "cmd.exe",
                        Arguments = $"/k \"\"{simdroidPath}\" \"{pythonPath}\" \"{workPath}\" \"{geometryPath}\" \"{materialCsvPath}\" \"{jsonPath}\"\"",
                        UseShellExecute = false,
                        CreateNoWindow = cmdWindow,
                    };
                    var p = new Process { StartInfo = psi, EnableRaisingEvents = true };

                    p.Exited += (s, e) =>
                    {
                        int exitCode = p.ExitCode;        // 0 表示正常
                        this.Invoke(() =>   // WinForms 跨线程
                        {
                            timer1.Stop();
                        });
                    };
                    p.Start();
                }
            }
            catch (Exception ex)
            {
                LogHelper.ErrorLog("提交计算出错", ex);
            }
        }

        private void button3_Click(object sender, EventArgs e)
        {
            try
            {
                // 读取上次保存的路径
                string lastPath = WinFormsApp.Properties.Settings.Default.libraryPath;
                using (var folderDialog = new System.Windows.Forms.FolderBrowserDialog())
                {
                    // 可选：对话框描述文字
                    folderDialog.Description = "请选择目标文件夹";

                    // 可选：初始目录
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
                        textBox2.Text = folderDialog.SelectedPath;
                        WinFormsApp.Properties.Settings.Default.libraryPath = folderDialog.SelectedPath;
                        WinFormsApp.Properties.Settings.Default.Save(); // 立即保存
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.ErrorLog("选择仿真库路径出错", ex);
            }

        }

        private void button6_Click(object sender, EventArgs e)
        {
            try
            {
                // 读取上次保存的路径
                string lastPath = WinFormsApp.Properties.Settings.Default.simdroidPath;
                using (var folderDialog = new System.Windows.Forms.FolderBrowserDialog())
                {
                    // 可选：对话框描述文字
                    folderDialog.Description = "请选择目标文件夹";

                    // 可选：初始目录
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
                        textBox3.Text = folderDialog.SelectedPath;
                        WinFormsApp.Properties.Settings.Default.simdroidPath = folderDialog.SelectedPath;
                        WinFormsApp.Properties.Settings.Default.Save(); // 立即保存
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.ErrorLog("选择Simdroid路径出错", ex);
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            try
            {
                if ((textBox4.Text == "")|| (!File.Exists(textBox4.Text)))
                {
                    MessageBox.Show("请检查待查看模型路径！");
                }
                else if (textBox3.Text == "")
                {
                    MessageBox.Show("Simdroid路径不存在，请选择！");
                }
                else if (!File.Exists(textBox3.Text + "\\python.exe"))
                {
                    MessageBox.Show("Simdroid路径下不存在python.exe，请检查！");
                }
                else
                {
                    pythonPath = absPath + "\\openIBE.py";
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "cmd.exe",
                        Arguments = $"/c \"\"{textBox3.Text + "\\python.exe"}\" \"{pythonPath}\" \"{textBox4.Text}\" \"{textBox3.Text}\" \"{comboBox1.SelectedIndex}\"\"",
                        UseShellExecute = false,
                        CreateNoWindow = true,
                    });
                }
            }
            catch (Exception ex)
            {
                LogHelper.ErrorLog("查看结果出错", ex);
            }
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            long lastPos = 0;
            if (File.Exists(logPath))
            {
                richTextBox1.Clear();
                using (var fs = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    fs.Seek(lastPos, SeekOrigin.Begin);

                    using (var sr = new StreamReader(fs))
                    {
                        string newText = sr.ReadToEnd();
                        if (!string.IsNullOrEmpty(newText))
                        {
                            richTextBox1.AppendText(newText);
                            richTextBox1.SelectionStart = richTextBox1.TextLength;
                            richTextBox1.ScrollToCaret();
                        }
                        lastPos = fs.Position;
                    }
                }
            }
        }

        public string getIbeName(string path)
        {
            string jsonString = File.ReadAllText(path);
            using JsonDocument doc = JsonDocument.Parse(jsonString);
            JsonElement root = doc.RootElement;
            string name = root.GetProperty("IbeName").ToString();
            return name;
        }

        private void writeMat(string path)
        {
            try
            {
                string jsonString = File.ReadAllText(path);
                using JsonDocument doc = JsonDocument.Parse(jsonString);
                JsonElement root = doc.RootElement;
                if (root.TryGetProperty("Material", out JsonElement materialElement) &&
        materialElement.ValueKind == JsonValueKind.Object)
                {
                    List<string> materials = materialElement.EnumerateObject().Select(p => p.Value.ToString()).Distinct().ToList();

                    JObject root1 = new JObject();
                    if (materials.Count > 0)
                    {
                        SqlHelp sqlHelp = new SqlHelp();
                        DataMat dataMat = new DataMat();
                        foreach (string m in materials)
                        {
                            dataMat = sqlHelp.Query<DataMat>(string.Format("select * from material where name='{0}';", m), null)[0];
                            JObject level2 = new JObject();
                            level2["Name"] = dataMat.Name;
                            level2["ElasticModulus"] = dataMat.ElasticModulus;
                            level2["PoissonRatio"] = dataMat.PoissonRatio;
                            level2["Density"] = dataMat.Density;
                            level2["Conductivity"] = dataMat.Conductivity;
                            level2["Expansion"] = dataMat.Expansion;
                            level2["SpecificHeat"] = dataMat.SpecificHeat;
                            root1[m] = level2;
                        }
                        File.WriteAllText(absPath + "\\other\\tempMat.json", root1.ToString(Newtonsoft.Json.Formatting.Indented));
                    }
                    else
                    {
                        File.WriteAllText(absPath + "\\other\\tempMat.json", "{}");
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.ErrorLog("写入材料出错", ex);
            }
        }

        private void button8_Click(object sender, EventArgs e)
        {

            MessageBox.Show("1、在【机床型号】下拉框中选择型号，可在【部件名称列表】中显示部件名\n2、【Simdroid目录】：需选择Simdroid安装路径，如C:\\IBE\\Simdroid5.0\\bin，用于调用python.exe\n3、【仿真库路径】：存储IBE及计算文件的位置\n4、【几何文件】：选择用于建模的几何文件路径\n5、【初次建模】：【待修改IBE文件】不可选，【几何文件】和【配置json文件】都选择初始建模的文件\n6、【修改模型】：【待修改IBE文件】选择需替换部件的IBE模型，【几何文件】和【配置json文件】选择修改所用的文件\n7、【配置json文件】：存储模型的设置信息\n8、【仿真分析类型】：选择仿真分析步类型\n9、【提交计算】：所有信息设置完成后，点击按钮即可开始，在App.config中的\"cwdWindow\"可设置是否打开cmd运行窗口\n10、【查看结果】：点击【提交计算】后，【待查看结果IBE】路径中自动填入计算中的IBE路径，计算完成后点击【查看结果】即可打开Simdroid查看结果，若没有提交计算，则点击【待查看结果IBE】选择IBE路径，然后再点击【查看结果】进行查看\n11、【求解日志浏览器】：提交计算后，日志浏览器将在日志文件产生后实时读取求解进度");
        }

        private void pictureBox1_Click(object sender, EventArgs e)
        {
            try
            {
                OpenFileDialog openFileDialog = new OpenFileDialog();
                openFileDialog.Filter = "json 文件 (*.json)|*.json";
                openFileDialog.Title = "请选择json文件";

                //核心：自动用上一次文件所在的路径
                string lastPath = WinFormsApp.Properties.Settings.Default.jsonPath;

                if (!string.IsNullOrEmpty(lastPath) && Directory.Exists(Path.GetDirectoryName(lastPath)))
                {
                    // 打开上一次文件所在的文件夹
                    openFileDialog.InitialDirectory = Path.GetDirectoryName(lastPath);
                }
                else
                {
                    // 没有记录 → 默认打开桌面
                    openFileDialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                }

                // 选择文件
                if (openFileDialog.ShowDialog() == DialogResult.OK)
                {
                    // 获取选择的文件完整路径
                    string selectedFile = openFileDialog.FileName;

                    textBox7.Text = selectedFile;

                    //保存这次选择的文件路径（下次自动用）
                    WinFormsApp.Properties.Settings.Default.jsonPath = selectedFile;
                    WinFormsApp.Properties.Settings.Default.Save();
                }
            }
            catch (Exception ex)
            {
                LogHelper.ErrorLog("选择json文件出错", ex);
            }
        }

        private void pictureBox2_Click(object sender, EventArgs e)
        {
            try
            {
                using (OpenFileDialog openFileDialog = new OpenFileDialog())
                {
                    string path = WinFormsApp.Properties.Settings.Default.libraryPath;
                    if (Directory.Exists(path))
                    {
                        openFileDialog.InitialDirectory = path;
                    }
                    else
                    {
                        openFileDialog.InitialDirectory = absPath;
                    }
                    openFileDialog.Filter = "IBE 文件 (*.ibe)|*.ibe";
                    if (openFileDialog.ShowDialog() == DialogResult.OK)
                    {
                        textBox4.Text = openFileDialog.FileName;
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.ErrorLog("选择ibe文件出错", ex);
            }
        }

        private void button4_Click(object sender, EventArgs e)
        {
            try
            {
                string type,spec, ibeName, ibePath, jsonPath, analysisType;            

                if (textBox2.Text == "") { MessageBox.Show("仿真库路径为空，请选择！"); }
                else if (textBox1.Text == "") { MessageBox.Show("几何文件为空，请选择！"); }
                else if (!File.Exists(textBox1.Text)) { MessageBox.Show("几何文件不存在，请检查！"); }
                else if (textBox7.Text == "") { MessageBox.Show("json配置文件为空，请选择！"); }
                else if (!File.Exists(textBox7.Text)) { MessageBox.Show("json配置文件不存在，请检查！"); }
                else if (Path.GetFileName(textBox1.Text).Split('.')[0] != Path.GetFileName(textBox7.Text).Split('.')[0]) { MessageBox.Show("json配置文件和几何文件不同名，请检查！"); }
                else if (!File.Exists(textBox2.Text+"\\"+ Path.GetFileName(textBox1.Text).Split('.')[0] + ".ibe")){ MessageBox.Show("待保存IBE文件不存在，请检查！");}
                else
                {
                    //判断仿真类型
                    if (comboBox1.SelectedIndex == 0) { analysisType = "static"; }
                    else if (comboBox1.SelectedIndex == 1) { analysisType = "implicit"; }
                    else { analysisType = "thermal"; }
                    //根据几何文件名得到模型名称和型号
                    ibeName = Path.GetFileName(textBox1.Text).Split('.')[0];
                    string[] names = ibeName.Split("_");
                    type = names[0];
                    if (names.Length == 2) { spec = names[1]; }
                    else { spec = ""; }
                    ibePath = analysisType+ "\\\\" + ibeName+ "\\\\" + ibeName + ".ibe";//拼接ibe路径
                    jsonPath = analysisType + "\\\\" + ibeName + "\\\\" + ibeName + ".json";//拼接json路径
                    //如果数据库已有相同名称和型号的数据，则询问是否更新，否则插入新的数据
                    List<CaeModel> caeModel = sqlHelp.Query<CaeModel>(string.Format("select * from {0} where type='{1}' and spec='{2}';", analysisType,type,spec), null);
                    if (caeModel == null || caeModel.Count == 0)
                    {
                        sqlHelp.Execute(string.Format("insert into {0}(MainId,Type,Spec,IbePath,JsonPath) values(UUID(),'{1}','{2}','{3}','{4}');", analysisType, type, spec, ibePath, jsonPath), null);
                        MessageBox.Show("数据库添加成功！");
                    }
                    else
                    {
                        DialogResult result = MessageBox.Show("数据库已有相同名称和型号的数据，是否更新？", "确认", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                        if (result == DialogResult.Yes)
                        {
                            sqlHelp.Execute(string.Format("update {0} set IbePath='{1}',JsonPath='{2}' where type='{3}' and spec='{4}';", analysisType, ibePath, jsonPath, type, spec), null);
                            MessageBox.Show("数据库更新成功！");
                        }
                    }
                    string destDir = textBox2.Text + "\\" + analysisType + "\\" + ibeName;
                    if (!string.IsNullOrEmpty(destDir) && !Directory.Exists(destDir))
                    {
                        Directory.CreateDirectory(destDir);
                    }
                    if (File.Exists(destDir + "\\" + ibeName + ".ibe"))
                    {
                        DialogResult result = MessageBox.Show("仿真模型已存在，本地是否覆盖？", "确认", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                        if (result == DialogResult.Yes)
                        {
                            File.Copy(textBox2.Text + "\\" + ibeName + ".ibe", destDir + "\\" + ibeName + ".ibe", overwrite: true);
                            File.Copy(textBox7.Text, destDir + "\\" + ibeName + ".json", overwrite: true);
                        }
                    }
                    else
                    {
                        File.Copy(textBox2.Text + "\\" + ibeName + ".ibe", destDir + "\\" + ibeName + ".ibe");
                        File.Copy(textBox7.Text, destDir + "\\" + ibeName + ".json", overwrite: true);
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.ErrorLog("提交计算出错", ex);
            }
        }


        /// <summary>
        /// 判断文件是否存在，存在则删除
        /// </summary>
        /// <param name="filePath">文件完整路径</param>
        private void DeleteFileIfExists(string filePath)
        {
            try
            {
                // 检查文件是否存在
                if (File.Exists(filePath))
                {
                    // 删除文件
                    File.Delete(filePath);
                    Console.WriteLine($"文件已删除：{filePath}");
                }
                else
                {
                    Console.WriteLine($"文件不存在，无需删除：{filePath}");
                }
            }
            catch (IOException ex)
            {
                // 捕获文件被占用、路径无效等IO异常
                Console.WriteLine($"删除文件失败：{filePath}，原因：{ex.Message}");
            }
            catch (UnauthorizedAccessException ex)
            {
                // 捕获权限不足异常（研究所环境常见，如域权限限制）
                Console.WriteLine($"无权限删除文件：{filePath}，原因：{ex.Message}");
            }
            catch (Exception ex)
            {
                // 捕获其他未知异常
                Console.WriteLine($"删除文件时发生未知错误：{filePath}，原因：{ex.Message}");
            }
        }

        /// <summary>
        /// 判断文件夹是否存在，存在则删除（包含所有子文件和子文件夹）
        /// </summary>
        /// <param name="folderPath">文件夹路径</param>
        private void DeleteFolderIfExists(string folderPath)
        {
            try
            {
                // 检查文件夹是否存在
                if (Directory.Exists(folderPath))
                {
                    // true 表示递归删除子目录和文件，false 仅删除空文件夹
                    Directory.Delete(folderPath, true);
                    Console.WriteLine($"文件夹已删除：{folderPath}");
                }
                else
                {
                    Console.WriteLine($"文件夹不存在，无需删除：{folderPath}");
                }
            }
            catch (IOException ex)
            {
                Console.WriteLine($"删除文件夹失败：{folderPath}，原因：{ex.Message}");
            }
            catch (UnauthorizedAccessException ex)
            {
                Console.WriteLine($"无权限删除文件夹：{folderPath}，原因：{ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"删除文件夹时发生未知错误：{folderPath}，原因：{ex.Message}");
            }
        }

        private void writeMatName(List<DataMat> mats, string matFilePath)
        {
            try
            {
                // 创建根节点
                JObject root = new JObject();
                foreach (DataMat mat in mats)
                {
                    root[mat.Name] = "";
                }
                File.WriteAllText(matFilePath + "\\matName.json", root.ToString(Newtonsoft.Json.Formatting.Indented));
            }
            catch (Exception ex)
            {
                LogHelper.ErrorLog("写入材料名出错", ex);
            }
        }

  
    }
}
