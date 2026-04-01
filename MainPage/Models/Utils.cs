using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MainPage.Models
{
    public static class PathConfig
    {
        /// <summary>
        /// 应用程序基础目录
        /// </summary>
        public static readonly string BaseDirectory = AppDomain.CurrentDomain.BaseDirectory;

        /// <summary>
        /// data 数据文件目录
        /// </summary>
        public static readonly string DataDirectory = Path.Combine(BaseDirectory, "data");

        static PathConfig()
        {
            // 确保data目录存在
            if (!Directory.Exists(DataDirectory))
            {
                Directory.CreateDirectory(DataDirectory);
            }
        }

        /// <summary>
        /// SaveSetting.ini 配置文件路径
        /// </summary>
        public static readonly string SaveSettingFile = Path.Combine(BaseDirectory, "SaveSetting.ini");

        /// <summary>
        /// 机床选型结果 JSON 文件路径
        /// </summary>
        public static readonly string ChooseResultJson = Path.Combine(DataDirectory, "chooseresult.json");

        /// <summary>
        /// 优化建议原始 JSON 文件路径
        /// </summary>
        public static readonly string ModifySuggestionsJson = Path.Combine(DataDirectory, "ModifySuggestions.json");

        /// <summary>
        /// 优化建议修改后 JSON 文件路径
        /// </summary>
        public static readonly string ModifySuggestionsModifyJson = Path.Combine(DataDirectory, "ModifySuggestions_modify.json");
        /// <summary>
        /// 机床建模结果 JSON 文件路径
        /// </summary>
        public static readonly string MTResultJson = Path.Combine(DataDirectory, "MTresult.json");

        #region 临时文件清理

        /// <summary>
        /// 需要在退出时清理的临时文件列表（相对于 DataDirectory）
        /// </summary>
        private static readonly string[] TempFiles = {
            "MTresultSend.json",
            "MTresultSend_Simple.json",
            // 后续可添加更多临时文件...
        };

        /// <summary>
        /// 清理临时文件（应用退出时调用）
        /// </summary>
        public static void CleanupTempFiles()
        {
            foreach (var fileName in TempFiles)
            {
                try
                {
                    var filePath = Path.Combine(DataDirectory, fileName);
                    if (File.Exists(filePath))
                    {
                        File.Delete(filePath);
                        System.Diagnostics.Debug.WriteLine($"已删除临时文件: {fileName}");
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"删除临时文件失败 {fileName}: {ex.Message}");
                }
            }
        }

        #endregion
    }
    /// <summary>通用工具方法</summary>
    public static class Utils
    {
        public static int Clamp(int value, int min, int max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        public static double Clamp(double value, double min, double max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
        /// <summary>
        /// 获取挡墙临时文件夹路径加上data
        /// return PathConfig.DataDirectory;
        /// public static readonly string DataDirectory = Path.Combine(BaseDirectory, "data");
        /// </summary>
        /// <returns></returns>
        public static string GetTempFolderPath()
        {
            return PathConfig.DataDirectory;
        }
    }
}
