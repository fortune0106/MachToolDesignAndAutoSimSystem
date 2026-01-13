using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace ParametricGenerationServer.Services
{
    /// <summary>
    /// 配置文件设置服务
    /// </summary>
    public class ConfigSettingService : IConfigSettingService
    {
        public string LoadSavePath(string dirName)
        {
            string savePath = "";
            try
            {
                string exeDir = AppDomain.CurrentDomain.BaseDirectory;
                string iniPath = Path.Combine(exeDir, "SaveSetting.ini");
                if (File.Exists(iniPath))
                {
                    savePath = ReadValue(iniPath, "Setting", "SavePath");
                    savePath = GetIncrementedFolderPath(Path.Combine(savePath, dirName));
                    if (Path.IsPathRooted(savePath))
                        Directory.CreateDirectory(savePath);
                }
            }
            catch
            {

            }
            return savePath;

        }

        public string LoadStandardAssemblyPath()
        {
            string standardAssemblyPath = "";
            try
            {
                string exeDir = AppDomain.CurrentDomain.BaseDirectory;
                string iniPath = Path.Combine(exeDir, "SaveSetting.ini");
                if (File.Exists(iniPath))
                {
                    standardAssemblyPath = ReadValue(iniPath, "Setting", "StandardAssemblyPath");
                }
            }
            catch
            {

            }
            return standardAssemblyPath;
        }

  

        /// <summary>
        /// 获取保存路径
        /// </summary>
        /// <param name="basePath">基础路径</param>
        /// <returns></returns>
        private string GetIncrementedFolderPath(string basePath)
        {
            if (!Directory.Exists(basePath)) return basePath;
            int counter = 1;
            string newPath;
            do
            {
                newPath = $"{basePath}_{counter}";
                counter++;
            } while (Directory.Exists(newPath));
            return newPath;
        }

        [DllImport("kernel32")]
        private static extern int GetPrivateProfileString(string section, string key, string def,
       StringBuilder retVal, int size, string filePath);

        [DllImport("kernel32")]
        private static extern long WritePrivateProfileString(string section, string key,
            string val, string filePath);

        /// <summary>
        /// 读取INI文件值
        /// </summary>
        private string ReadValue(string filePath, string section, string key, string defaultValue = "")
        {
            const int bufferSize = 255;
            var sb = new StringBuilder(bufferSize);
            GetPrivateProfileString(section, key, defaultValue, sb, bufferSize, filePath);
            return sb.ToString();
        }

        /// <summary>
        /// 写入INI文件值
        /// </summary>
        private void WriteValue(string filePath, string section, string key, string value)
        {
            WritePrivateProfileString(section, key, value, filePath);
        }
    }
}
