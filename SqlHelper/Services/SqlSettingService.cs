using MySqlConnector;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace SqlHelper.Services
{
    /// <summary>
    /// 数据库设置服务
    /// </summary>
    public class SqlSettingService : ISqlSettingService
    {
        public void LoadSqlSetting(out string serverPath, out string port, out string database, out string userName, out string password)
        {
            serverPath = "";
            port = "";
            database = "";
            userName = "";
            password = "";
                try
                {
                    string exeDir = AppDomain.CurrentDomain.BaseDirectory;
                    string iniPath = Path.Combine(exeDir, "SqlSetting.ini");
                    if (File.Exists(iniPath))
                    {
                        serverPath = ReadValue(iniPath, "Setting", "server");
                        database = ReadValue(iniPath, "Setting", "database");
                        port = ReadValue(iniPath, "Setting", "Port");
                        userName = ReadValue(iniPath, "Setting", "userName");
                        password = ReadValue(iniPath, "Setting", "password");
                    }
                }
                catch
                {

                }
        }
        public void LoadSqlSettingFromIni(string IniDbName, out string database, out string serverPath, out string port, out string userName, out string password)
        {
            serverPath = "";
            port = "";
            userName = "";
            password = "";
            database = "";
            try
            {
                string exeDir = AppDomain.CurrentDomain.BaseDirectory;
                string iniPath = Path.Combine(exeDir, "SqlSetting.ini");
                if (File.Exists(iniPath))
                {
                    serverPath = ReadValue(iniPath, IniDbName, "server");
                    port = ReadValue(iniPath, IniDbName, "port");
                    database = ReadValue(iniPath, IniDbName, "database");
                    userName = ReadValue(iniPath, IniDbName, "userName");
                    password = ReadValue(iniPath, IniDbName, "password");
                }
            }
            catch
            {

            }
        }

        public void SaveSqlSetting(string serverPath, string port, string database, string userName, string password)
        {
            try
            {
                string exeDir = AppDomain.CurrentDomain.BaseDirectory;
                string iniPath = Path.Combine(exeDir, "SqlSetting.ini");
                WriteValue(iniPath, "Setting", "server", serverPath);
                WriteValue(iniPath, "Setting", "port", port);
                WriteValue(iniPath, "Setting", "database", database);
                WriteValue(iniPath, "Setting", "userName", userName);
                WriteValue(iniPath, "Setting", "password", password);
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
