using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace MainPage.Services
{
    /// <summary>
    /// 应用程序配置服务
    /// 读取 INI 配置文件
    /// 对应原始 Python: configparser 的使用
    /// </summary>
    public class AppConfigService
    {
        private readonly Dictionary<string, Dictionary<string, string>> _config;
        private readonly string _configPath;

        /// <summary>
        /// API Key
        /// </summary>
        public string ApiKey { get; private set; } = string.Empty;

        public AppConfigService()
        {
            _config = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

            // 确定配置文件路径
            _configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "configs", "app_config.ini");

            // 备选路径
            if (!File.Exists(_configPath))
            {
                _configPath = Path.Combine(Directory.GetCurrentDirectory(), "configs", "app_config.ini");
            }

            LoadConfig();
        }

        public AppConfigService(string configPath)
        {
            _config = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
            _configPath = configPath;
            LoadConfig();
        }

        /// <summary>
        /// 加载配置文件
        /// </summary>
        private void LoadConfig()
        {
            if (!File.Exists(_configPath))
            {
                Console.WriteLine($"配置文件不存在: {_configPath}");
                SetDefaultValues();
                return;
            }

            try
            {
                var lines = File.ReadAllLines(_configPath);
                string currentSection = null;

                foreach (var line in lines)
                {
                    var trimmedLine = line.Trim();

                    // 跳过空行和注释
                    if (string.IsNullOrEmpty(trimmedLine) || trimmedLine.StartsWith(";") || trimmedLine.StartsWith("#"))
                        continue;

                    // 节头 [Section]
                    if (trimmedLine.StartsWith("[") && trimmedLine.EndsWith("]"))
                    {
                        currentSection = trimmedLine.Substring(1, trimmedLine.Length - 2).Trim();
                        if (!_config.ContainsKey(currentSection))
                        {
                            _config[currentSection] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        }
                        continue;
                    }

                    // 键值对 key = value
                    if (currentSection != null && trimmedLine.Contains('='))
                    {
                        var separatorIndex = trimmedLine.IndexOf('=');
                        var key = trimmedLine.Substring(0, separatorIndex).Trim();
                        var value = trimmedLine.Substring(separatorIndex + 1).Trim();
                        _config[currentSection][key] = value;
                    }
                }

                // 读取 API Key
                ApiKey = GetValue("DEEPSEEK_CONFIG", "api_key", string.Empty);

                Console.WriteLine($"成功加载配置文件: {_configPath}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"读取配置文件出错: {ex.Message}");
                SetDefaultValues();
            }
        }

        /// <summary>
        /// 设置默认值
        /// </summary>
        private void SetDefaultValues()
        {
            ApiKey = string.Empty;

            // 添加默认接口选项
            _config["Interfaces"] = new Dictionary<string, string>
            {
                { "interface1", "平行接口" },
                { "interface2", "交错接口" },
                { "interface3", "相交接口" }
            };
        }

        /// <summary>
        /// 获取配置值
        /// </summary>
        public string GetValue(string section, string key, string defaultValue = "")
        {
            if (_config.TryGetValue(section, out var sectionDict))
            {
                if (sectionDict.TryGetValue(key, out var value))
                {
                    return value;
                }
            }
            return defaultValue;
        }

        /// <summary>
        /// 获取接口选项列表
        /// </summary>
        public List<string> GetInterfaceOptions()
        {
            try
            {
                if (_config.TryGetValue("Interfaces", out var interfaces))
                {
                    return interfaces.Values
                        .OrderBy(v => v)
                        .ToList();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"读取接口配置出错: {ex.Message}");
            }

            // 返回默认值
            return new List<string> { "平行接口", "交错接口", "相交接口" };
        }

        /// <summary>
        /// 获取机床配置参数
        /// </summary>
        public Dictionary<string, string> GetMechToolConfig()
        {
            if (_config.TryGetValue("Mech_Tool_Config", out var mechConfig))
            {
                return new Dictionary<string, string>(mechConfig);
            }

            // 返回默认配置
            return new Dictionary<string, string>
            {
                { "spindle_speed", "主轴转速" },
                { "cutting_speed", "切削速度" },
                { "tool_type", "刀具类型" },
                { "cooling_method", "冷却方式" }
            };
        }

        /// <summary>
        /// 获取整个配置节
        /// </summary>
        public Dictionary<string, string> GetSection(string section)
        {
            if (_config.TryGetValue(section, out var sectionDict))
            {
                return new Dictionary<string, string>(sectionDict);
            }
            return new Dictionary<string, string>();
        }

        /// <summary>
        /// 检查配置节是否存在
        /// </summary>
        public bool HasSection(string section)
        {
            return _config.ContainsKey(section);
        }

        /// <summary>
        /// 获取所有配置节名称
        /// </summary>
        public IEnumerable<string> GetSections()
        {
            return _config.Keys;
        }
    }
}
