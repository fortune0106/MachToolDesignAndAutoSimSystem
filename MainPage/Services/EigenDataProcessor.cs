using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace MainPage.Services
{
    public class EigenDataProcessor
    {
        /// <summary>
        /// 处理指定目录下的第一个txt文件，输出JSON格式
        /// </summary>
        /// <param name="directoryPath">目录路径</param>
        /// <returns>JSON字符串</returns>
        public string ProcessFirstTxtFile(string directoryPath)
        {
            if (!Directory.Exists(directoryPath))
                throw new DirectoryNotFoundException($"目录不存在: {directoryPath}");

            var txtFiles = Directory.GetFiles(directoryPath, "*.txt");

            if (txtFiles.Length == 0)
                throw new FileNotFoundException($"目录下没有找到txt文件: {directoryPath}");

            return ProcessFile(txtFiles[0]);
        }

        /// <summary>
        /// 处理指定路径的txt文件，输出JSON格式
        /// </summary>
        /// <param name="filePath">文件完整路径</param>
        /// <returns>JSON字符串</returns>
        public string ProcessFile(string filePath)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException($"文件不存在: {filePath}");

            var lines = File.ReadAllLines(filePath);

            var result = new Dictionary<string, object>();
            var currentSection = "";
            var currentData = new List<Dictionary<string, object>>();

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (string.IsNullOrWhiteSpace(line)) continue;

                // 检测章节标题
                if (line.Contains("Modal Frequency") && line.Contains("Period"))
                {
                    if (!string.IsNullOrEmpty(currentSection) && currentData.Count > 0)
                        result[currentSection] = currentData;

                    currentSection = "modal_data";
                    currentData = new List<Dictionary<string, object>>();
                    i++;
                    continue;
                }

                if (line.Contains("Participation Mass Coefficient"))
                {
                    if (!string.IsNullOrEmpty(currentSection) && currentData.Count > 0)
                        result[currentSection] = currentData;

                    currentSection = "participation_mass";
                    currentData = new List<Dictionary<string, object>>();
                    i++;
                    continue;
                }

                if (line.Contains("Mode Participation Coefficient"))
                {
                    if (!string.IsNullOrEmpty(currentSection) && currentData.Count > 0)
                        result[currentSection] = currentData;

                    currentSection = "mode_participation_coefficient";
                    currentData = new List<Dictionary<string, object>>();
                    i++;
                    continue;
                }

                // 解析数据行
                var parts = line.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 2) continue;

                if (double.TryParse(parts[0], out _))
                {
                    var rowData = new Dictionary<string, object>();

                    for (int j = 0; j < parts.Length; j++)
                    {
                        if (double.TryParse(parts[j], out double numValue))
                            rowData[$"col_{j + 1}"] = numValue;
                        else
                            rowData[$"col_{j + 1}"] = parts[j];
                    }
                    currentData.Add(rowData);
                }
            }

            if (!string.IsNullOrEmpty(currentSection) && currentData.Count > 0)
                result[currentSection] = currentData;

            result["source_file"] = Path.GetFileName(filePath);
            result["parse_time"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            };

            return JsonSerializer.Serialize(result, options);
        }
    }
}
