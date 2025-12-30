using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace ParametricGeneratorDll.Services
{
    /// <summary>
    /// 配置文件设置服务
    /// </summary>
    public class ConfigSettingService : IConfigSettingService
    {

        public string LoadServerPath()
        {
            string serverPath = "";
            try
            {
                string exeDir = AppDomain.CurrentDomain.BaseDirectory;
                string iniPath = Path.Combine(exeDir, "ServerSetting.ini");
                if (File.Exists(iniPath))
                    serverPath = ReadValue(iniPath, "Setting", "ServerPath");
            }
            catch
            {

            }
            return serverPath;
        }

        public void SaveServerPath(string serverPath)
        {
            try
            {
                string exeDir = AppDomain.CurrentDomain.BaseDirectory;
                string iniPath = Path.Combine(exeDir, "ServerSetting.ini");
                if (File.Exists(iniPath))
                    WriteValue(iniPath, "Setting", "ServerPath", serverPath);
            }
            catch
            {

            }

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
