using Dapper;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.UI.WebControls;
using System.Windows.Media.Media3D;


namespace MachineAutoSim
{

    public class Function
    {
        /// <summary>
        /// 检查文件后缀
        /// </summary>
        /// <param name="folderPath">目标路径</param>
        /// <param name="searchPattern">后缀名</param>
        /// <returns></returns>
        public static bool CheckFileByExtension(string folderPath, string searchPattern,string containStr)
        {
            // 优化：使用EnumerateFiles（延迟加载，大文件夹下效率更高）
            // EnumerateFiles不会一次性加载所有文件路径到内存，适合文件数量多的场景
            foreach (string file in Directory.EnumerateFiles(folderPath, searchPattern))
            {
                // 只要找到一个符合的文件，立即返回true，无需遍历全部
                if (file.Contains(containStr))
                    return true;
            }
            return false;
        }

        public static bool CheckFileByExtension1(string folderPath, string searchPattern)
        {
            // 优化：使用EnumerateFiles（延迟加载，大文件夹下效率更高）
            // EnumerateFiles不会一次性加载所有文件路径到内存，适合文件数量多的场景
            foreach (string file in Directory.EnumerateFiles(folderPath, searchPattern))
            {
                // 只要找到一个符合的文件，立即返回true，无需遍历全部
                return true;
            }
            return false;
        }

        /// <summary>
        /// 查找文件夹下后缀为json且名称含modify的文件，找到后返回内容并终止循环
        /// </summary>
        /// <param name="folderPath">目标文件夹路径</param>
        /// <returns>符合条件的文件名（无则返回null）</returns>
        public static string[] GetModifyJsonContent(string folderPath)
        {
            // 遍历文件夹下的所有文件（仅当前目录，不包含子文件夹）
            foreach (string filePath in Directory.EnumerateFiles(folderPath))
            {
                // 获取文件名（含扩展名，不含路径）
                string fileName = Path.GetFileName(filePath);
                // 获取文件扩展名（含.，比如.json）
                string extension = Path.GetExtension(filePath);

                // 检查条件：扩展名是.json（不区分大小写）、文件名包含ChangePart
                if (extension.Equals(".json", StringComparison.OrdinalIgnoreCase)&& fileName.Contains("ChangePart"))
                {
                    string jsonContent = File.ReadAllText(folderPath+"\\"+fileName, System.Text.Encoding.UTF8);
                    // 将JSON字符串解析为JObject（可动态访问节点）
                    JObject jsonObj = JObject.Parse(jsonContent);
                    JArray changePartArray = (JArray)jsonObj["ChangePart"];
                    return changePartArray.ToObject<string[]>();
                }
            }
            // 无匹配文件
            return null;
        }


        // 判断是仅修改尺寸还是替换，如果是替换则获取装配体名称
        public static string[] GetModifyJsonContent2(string[] jsonContent)
        {
            string[] temp = new string[3] { "", "", "" };
            foreach (string content in jsonContent)
            {
                if (content.EndsWith("par(remove)"))
                    temp[1] = content.Split(':')[0];
                else if (content.EndsWith("par(replace)"))
                    temp[2] = content.Split(':')[0];
                else if (content.EndsWith(".par"))
                    temp[0] = content.Split(':')[0];
            }
            return temp;
        }

        /// <summary>
        /// 读取装配体json文件材料节点下的值
        /// </summary>
        /// <param name="oriJson"></param>
        /// <returns></returns>
        public static string[] ReadMaterialJson(string json,string property)
        {
            string jsonContent = File.ReadAllText(json, System.Text.Encoding.UTF8);
            // 将JSON字符串解析为JObject（可动态访问节点）
            JObject jsonObj = JObject.Parse(jsonContent);
            JToken materialToken = jsonObj["Material"];

            List<string> materialValues = new List<string>();
            if (property == "value")
            {
                foreach (JProperty prop in materialToken.Children<JProperty>())
                {
                    materialValues.Add(prop.Value.ToString());
                }
            }
            else if(property == "name")
            {
                foreach (JProperty prop in materialToken.Children<JProperty>())
                {
                    materialValues.Add(prop.Name.ToString());
                }
            }
            return materialValues.ToArray();
        }


        /// <summary>
        /// 找到changepart.json中替换后的零件，返回数组
        /// </summary>
        /// <param name="originalArray">原始字符串数组</param>
        /// <returns>处理后的新字符串数组，无数据则返回空数组</returns>
        public static string[] GetChangePart(string[] changeJson)
        {           
            List<string> resultList = new List<string>();
            foreach (string str in changeJson)
            {
                // 步骤1：筛选包含.par(replace)的元素
                if (!str.Contains(".par(replace)"))
                    continue;
                //分割，获取替换的部件名
                string temp = str.Split(':')[1].Split('.')[0];
                resultList.Add(temp);
            }
            // 转为数组返回
            return resultList.ToArray();
        }

        /// <summary>
        /// 找到缺少的材料
        /// </summary>
        /// <param name="originalArray">原始字符串数组</param>
        /// <returns>处理后的新字符串数组，无数据则返回空数组</returns>
        public static string[] GetUnuseMaterial(string[] changePart,string replaceJson, string[] originMat)
        {
            //1、首先读取replaceJson的内容
            string jsonContent = File.ReadAllText(replaceJson, System.Text.Encoding.UTF8);
            // 将JSON字符串解析为JObject（可动态访问节点）
            JObject jsonObj = JObject.Parse(jsonContent);

            //建立新的数组，对changePart中的部件名，在replaceJson中去获取材料名，然后判断在originMat中是否存在，不存在，则返回名称数组
            List<string> noMatList = new List<string>();
            foreach (string str in changePart)
            {
                string matName = (string)jsonObj["Material"][str];
                if (!originMat.Contains(matName))
                    noMatList.Add(matName);
            }
            // 转为数组返回
            return noMatList.ToArray();
        }

        /// <summary>
        /// 将字符串按最后一个下划线_分割，返回分割后的左右两部分
        /// </summary>
        /// <param name="input">待分割的字符串</param>
        /// <returns>元组(左部分, 右部分)：左部分=最后一个_之前的内容，右部分=最后一个_之后的内容</returns>
        public static (string LeftPart, string RightPart) SplitByLastUnderscore(string input)
        {
            // 1. 处理空值/空字符串
            if (string.IsNullOrEmpty(input))
            {
                return ("", "");
            }

            // 2. 找到最后一个_的索引
            int lastUnderscoreIndex = input.LastIndexOf('_');

            // 3. 未找到_ → 返回原字符串和空字符串
            if (lastUnderscoreIndex == -1)
            {
                return (input, "");
            }

            // 4. 截取左部分（0到最后一个_的索引）
            string leftPart = input.Substring(0, lastUnderscoreIndex);
            // 5. 截取右部分（最后一个_的索引+1到末尾）
            string rightPart = input.Substring(lastUnderscoreIndex + 1);
            return (leftPart, rightPart);
        }


        public static void writeMat(string[] matName,string matFilePath)
        {
            try
            {
                // 创建根节点
                JObject root = new JObject();
                if (matName.Length > 0)
                {
                    SqlHelp sqlHelp = new SqlHelp();
                    DataMat dataMat = new DataMat();
                    foreach (string m in matName)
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
                        root[m] = level2;
                    }
                    File.WriteAllText(matFilePath + "\\tempMat.json", root.ToString(Newtonsoft.Json.Formatting.Indented));
                }
                else
                {
                    File.WriteAllText(matFilePath + "\\tempMat.json", "{}");
                }
                
            }
            catch (Exception ex)
            {
                LogHelper.ErrorLog("写入材料出错", ex);
            }
        }


        /// <summary>
        /// 从JSON字符串读取一级节点值 → 去重 → 返回字符串数组
        /// </summary>
        /// <param name="json">JSON字符串</param>
        /// <returns>去重后的一级节点字符串数组</returns>
        public static string[] GetMatNames(string jsonPath)
        {
            try
            {
                // 解析JSON
                string json = File.ReadAllText(jsonPath);
                JObject root = JObject.Parse(json);

                // 定位到Material节点
                JToken materialNode = root["Material"];
                if (materialNode == null || !materialNode.HasValues)
                {
                    // Material节点不存在或为空时，返回空数组
                    return Array.Empty<string>();
                }

                // 遍历Material节点的所有子属性，收集值（自动转为字符串）
                List<string> materialValues = new List<string>();
                foreach (JProperty prop in materialNode.Children<JProperty>())
                {
                    string value = prop.Value?.ToString() ?? string.Empty;
                    materialValues.Add(value);
                }

                // 去重并转为数组
                string[] distinctValues = materialValues.Distinct().ToArray();

                return distinctValues;
            }
            catch (Exception ex)
            {
                // 可根据需求改为日志记录
                Console.WriteLine($"解析Material节点失败：{ex.Message}");
                return Array.Empty<string>();
            }
        }


        /// <summary>
        /// 判断字符串按_分割后最后一个有效元素是否为纯数字字符串
        /// </summary>
        /// <param name="input">待判断的字符串</param>
        /// <returns>是纯数字则返回true，否则返回false</returns>
        public static bool IsLastSegmentNumeric(string input)
        {
            // 1. 处理空值/空字符串
            if (string.IsNullOrEmpty(input))
            {
                return false;
            }
            // 2. 按_分割，移除空元素（关键：避免空元素干扰）
            string[] segments = input.Split('_');

            // 3. 分割后无有效元素（比如输入是"___"）
            //if (segments.Length == 0)
            //{
            //    return false;
            //}
            // 4. 验证是否为纯数字（out _ 表示不接收解析后的数值，仅判断是否成功）
            return long.TryParse(segments[segments.Length - 1], out _);
        }

        /// <summary>
        /// 创建文件夹方法，不存在，则新建，存在则删除并新建
        /// </summary>
        /// <param name="path">路径</param>
        public static void CreateFileFolder(string path)
        {
            try
            {
                if (!Directory.Exists(path))
                {
                    Directory.CreateDirectory(path);
                }
                else
                {
                    DirectoryInfo directoryInfo = new DirectoryInfo(path);
                    directoryInfo.Delete(true);
                    Directory.CreateDirectory(path);
                }
            }
            catch (Exception ex)
            {
                LogHelper.ErrorLog("创建文件夹出错", ex);
            }

        }

        /// <summary>
        /// 获取文件夹下的所有文件（不获取子文件夹）
        /// </summary>
        /// <param name="path">路径</param>
        /// <returns></returns>
        public static FileInfo[] GetAllFiles(string path)
        {
            try
            {
                if (!Directory.Exists(path))
                {
                    throw new Exception("路径不存在！");
                }
                else
                {
                    var files = new List<FileInfo>();
                    files.AddRange(new DirectoryInfo(path).GetFiles());//获取文件夹下所有文件
                    var tmpdics = new DirectoryInfo(path).GetDirectories();//获取文件夹下所有子文件夹
                    foreach (var dic in tmpdics)
                    {
                        files.AddRange(GetAllFiles(dic.FullName));//递归获取文件
                    }
                    return files.ToArray();
                }

            }
            catch (Exception ex)
            {
                LogHelper.ErrorLog("获取文件出错", ex);
                return null;
            }
        }

        /// <summary>
        /// 删除单个文件方法
        /// </summary>
        /// <param name="dir">文件夹路径</param>
        /// <param name="key">识别名</param>
        public static void DeleteFile(string path, string key)
        {
            try
            {
                if (!Directory.Exists(path))
                {
                    throw new Exception("路径不存在！");
                }
                else
                {
                    List<FileInfo> files = new List<FileInfo>();
                    files.AddRange(new DirectoryInfo(path).GetFiles());
                    foreach (FileInfo file in files)
                    {
                        if (file.Name == key)
                        {
                            File.SetAttributes(file.FullName, FileAttributes.Normal);
                            File.Delete(file.FullName);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.ErrorLog("删除文件出错", ex);
            }
        }

        /// <summary>
        /// 删除路径下的文件及子文件夹中的文件
        /// </summary>
        /// <param name="path"></param>
        public static void DeleteAllFile(string path)
        {
            try
            {
                // 1. 校验：路径不存在，直接退出（避免异常）
                if (!Directory.Exists(path))
                    return;

                // 2. 获取目录下所有文件（包含子目录，沿用你的GetAllFiles方法）
                List<FileInfo> fileList = new List<FileInfo>();
                fileList.AddRange(GetAllFiles(path));
                // 校验：无任何文件可删除，直接退出
                if (fileList == null || fileList.Count == 0)
                    return;

                // 3. 删除所有文件（保留原逻辑：清除只读属性，防止删除失败）
                foreach (FileInfo file in fileList)
                {
                    File.SetAttributes(file.FullName, FileAttributes.Normal);
                    file.Delete(); // 直接用FileInfo删除，更简洁
                }
                // 4. 【新增】删除所有空的子文件夹（递归清理）
                DeleteEmptySubDirectories(path);
            }
            catch (Exception ex)
            {
                LogHelper.ErrorLog("删除子文件及文件夹出错", ex);
            }
        }

        /// <summary>
        /// 【辅助方法】递归删除所有空的子目录
        /// </summary>
        private static void DeleteEmptySubDirectories(string directoryPath)
        {
            // 递归处理所有子目录
            foreach (var subDir in Directory.GetDirectories(directoryPath))
            {
                // 先递归删除子目录里面的空目录
                DeleteEmptySubDirectories(subDir);

                // 判断子目录是否为空，为空则删除
                if (Directory.GetFiles(subDir).Length == 0 && Directory.GetDirectories(subDir).Length == 0)
                {
                    Directory.Delete(subDir);
                }
            }
        }

        public static void writeMatName(List<DataMat> mats, string matFilePath)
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


        /// <summary>
        /// 处理TextEdit文本框，为空则返回null，不为空返回自身文本
        /// </summary>
        /// <param name="text"></param>
        /// <returns></returns>
        public static string TextEditFunc(string text)
        {
            if (text == string.Empty) { return null; }
            else { return text; }
        }

        /// <summary>
        /// 读取文件内容，返回字符串列表
        /// </summary>
        /// <param name="path"></param>
        /// <returns></returns>
        public static List<string> ReadFile(string path)
        {
            try
            {
                string[] dataPar = File.ReadAllLines(path, Encoding.UTF8);  // 读取内容，结果为字符串列表
                List<string> dataList = new List<string>(dataPar);
                dataList.Remove(dataList[0]);
                return dataList;
            }
            catch (Exception ex)
            {
                LogHelper.ErrorLog("读取文件出错", ex);
                return null;
            }
        }

        /// <summary>
        /// 读取txt文件并生成datatable对象
        /// </summary>
        /// <param name="path">txt文件路径</param>
        /// <param name="xName">字段名1</param>
        /// <param name="yName">字段名2</param>
        /// <returns></returns>
        public static DataTable SetDataTable(string path, string xName, string yName)
        {
            try
            {
                string[] data = File.ReadAllLines(path, Encoding.UTF8);  // 读取内容，结果为字符串列表
                List<string> dataList = new List<string>(data);

                DataTable dataTable = new DataTable();
                dataTable.Columns.Add(xName, typeof(double));
                dataTable.Columns.Add(yName, typeof(double));
                for (int i = 1; i < dataList.Count; i++)
                {
                    DataRow dr = dataTable.NewRow();
                    string[] data0 = dataList[i].Split(' ');
                    dr[xName] = Convert.ToDouble(data0[0]);
                    dr[yName] = Convert.ToDouble(data0[1]);
                    dataTable.Rows.Add(dr);
                }
                return dataTable;
            }
            catch (Exception ex)
            {
                LogHelper.ErrorLog("生成datatable出错", ex);
                return null;
            }
        }

        /// <summary>
        /// 复制文件到指定文件夹
        /// </summary>
        /// <param name="sourcePath"></param>
        /// <param name="desPath"></param>
        /// <param name="newFileName"></param>
        public static void CopyFile(string sourcePath, string desPath, string newFileName)
        {
            try
            {
                FileInfo fileInfo = new FileInfo(sourcePath);
                fileInfo.CopyTo(desPath + @"\" + newFileName, true);
            }
            catch (Exception ex)
            {
                LogHelper.ErrorLog("复制文件出错", ex);
            }
        }

        /// <summary>
        /// 将文件复制到新路径，保持原文件名不变
        /// </summary>
        /// <param name="sourceFilePath">源文件的完整路径（包含文件名）</param>
        /// <param name="targetDirectory">目标文件夹路径（仅文件夹，不含文件名）</param>
        /// <param name="overwrite">是否覆盖已存在的目标文件，默认true</param>
        public static void CopyFileToNewPath(string sourceFilePath, string targetDirectory, bool overwrite = true)
        {
            try
            {
                // 1. 校验源文件是否存在
                if (!File.Exists(sourceFilePath))
                {
                    throw new FileNotFoundException("源文件不存在", sourceFilePath);
                }
                // 2. 获取源文件的文件名（保证复制后文件名不变）
                string fileName = Path.GetFileName(sourceFilePath);
                // 3. 拼接目标文件的完整路径（目标文件夹 + 原文件名）
                string targetFilePath = Path.Combine(targetDirectory, fileName);
                // 4. 确保目标文件夹存在（不存在则自动创建）
                //Directory.CreateDirectory(targetDirectory);
                // 5. 执行文件复制
                File.Copy(sourceFilePath, targetFilePath, overwrite);
            }
            catch (Exception ex)
            {
                LogHelper.ErrorLog("复制文件出错", ex);
            }
        }

        /// <summary>
        /// 查找指定目录下第一个符合条件的文件（.stp/.step + 名称含_modify）
        /// </summary>
        /// <param name="directoryPath">目标目录路径</param>
        /// <returns>第一个匹配的文件名（仅文件名，不含路径）；无匹配则返回null</returns>
        public static string FindFirstModifyStepFile(string directoryPath)
        {
            // 枚举目录下所有文件，高效筛选符合条件的文件
            var matchedFile = Directory.EnumerateFiles(directoryPath)
                .FirstOrDefault(filePath =>
                    // 条件1：文件名包含_Modify（区分大小写，如需忽略则用IndexOf+StringComparison）
                    Path.GetFileName(filePath).Contains("_Modify")
                    // 条件2：扩展名是.stp或.step（忽略大小写）
                    && (Path.GetExtension(filePath).Equals(".stp", StringComparison.OrdinalIgnoreCase)
                        || Path.GetExtension(filePath).Equals(".step", StringComparison.OrdinalIgnoreCase)));

            // 仅返回文件名（不含路径），如需完整路径可直接返回matchedFile
            return matchedFile != null ? Path.GetFileName(matchedFile) : null;
        }

        public static string FindFirstStepFile(string directoryPath)
        {
            // 枚举目录下所有文件，高效筛选符合条件的文件
            var matchedFile = Directory.EnumerateFiles(directoryPath)
                .FirstOrDefault(filePath =>
                    (Path.GetExtension(filePath).Equals(".stp", StringComparison.OrdinalIgnoreCase)
                    || Path.GetExtension(filePath).Equals(".step", StringComparison.OrdinalIgnoreCase)));
            // 仅返回文件名（不含路径），如需完整路径可直接返回matchedFile
            return matchedFile != null ? Path.GetFileName(matchedFile) : null;
        }

        public static string FindFirstIbeFile(string directoryPath)
        {
            // 枚举目录下所有文件，高效筛选符合条件的文件
            var matchedFile = Directory.EnumerateFiles(directoryPath)
                .FirstOrDefault(filePath =>
                    Path.GetExtension(filePath).Equals(".ibe", StringComparison.OrdinalIgnoreCase));
            // 仅返回文件名（不含路径），如需完整路径可直接返回matchedFile
            return matchedFile != null ? Path.GetFileName(matchedFile) : null;
        }

        /// <summary>
        /// 查找指定目录下第一个符合条件的文件（.json + 名称含_ChangePart）
        /// </summary>
        /// <param name="directoryPath">目标目录路径</param>
        /// <returns>第一个匹配的文件名（仅文件名，不含路径）；无匹配则返回null</returns>
        public static string FindFirstChangeJsonFile(string directoryPath)
        {
            // 枚举目录下所有文件，高效筛选符合条件的文件
            var matchedFile = Directory.EnumerateFiles(directoryPath)
                .FirstOrDefault(filePath =>
                    // 条件1：文件名包含_ChangePart（区分大小写，如需忽略则用IndexOf+StringComparison）
                    Path.GetFileName(filePath).Contains("_ChangePart")
                    // 条件2：扩展名是json（忽略大小写）
                    && (Path.GetExtension(filePath).Equals(".json", StringComparison.OrdinalIgnoreCase)));

            // 仅返回文件名（不含路径），如需完整路径可直接返回matchedFile
            return matchedFile != null ? Path.GetFileName(matchedFile) : null;
        }

        public static bool GetBool(string key, bool defaultValue = false) =>
                bool.TryParse(ConfigurationManager.AppSettings[key], out bool v) ? v : defaultValue;

        public static string JoinPath(string type,string spec)
        {
            if (spec == "")
                return type;
            else
                return type+"_"+spec;
        }

        /// <summary>
        /// 检查目录下是否存在：主文件名完全相同，且同时拥有指定扩展名 + 其他扩展名
        /// </summary>
        /// <param name="directoryPath">目录路径</param>
        /// <param name="mainFileName">主文件名（不含扩展名，必须完全相等）</param>
        /// <param name="extension">指定扩展名（如 json）</param>
        /// <returns>存在返回 true，否则 false</returns>
        public static bool SameNameDifExt(string directoryPath, string mainFileName, string extension)
        {
            try
            {
                // 路径不存在
                if (!Directory.Exists(directoryPath))
                    return false;

                // 格式化指定扩展名（自动加 . 转小写）
                string targetExt = extension.Trim().ToLower();
                if (!targetExt.StartsWith("."))
                    targetExt = "." + targetExt;

                // 获取所有文件
                var files = Directory.GetFiles(directoryPath);

                // 筛选：主文件名 完全相等 的文件
                var matchedFiles = files
                    .Where(f => Path.GetFileNameWithoutExtension(f).Equals(mainFileName, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                // 不足2个直接返回
                if (matchedFiles.Count < 2)
                    return false;

                // 获取所有不同扩展名
                var extensions = matchedFiles
                    .Select(f => Path.GetExtension(f).ToLower())
                    .Distinct()
                    .ToList();

                // 判断：包含指定扩展名，并且还有其他扩展名
                return extensions.Contains(targetExt) && extensions.Any(e => e != targetExt);
            }
            catch
            {
                return false;
            }
        }
    }
}
