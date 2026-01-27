using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
namespace MainPage.Services
{
    public class AppConfigService
    {
        private readonly IConfigurationRoot _configuration;
        private readonly string _configPath;

        /// API Key
        public string ApiKey { get; private set; } = string.Empty;

        // 构造函数
        public AppConfigService()
        {
            _configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "configs", "app_config.json");
            if (!File.Exists(_configPath))
            {
                System.Diagnostics.Debug.WriteLine($"配置文件不存在:{_configPath}");
                // 创建空配置，避免后续null引用
                var builder = new ConfigurationBuilder();
                _configuration = builder.Build();
                return;
            }
            _configuration = BuildConfiguration(_configPath);
            LoadApiKey();
        }

        public AppConfigService(string configPath)
        {
            _configPath = configPath;
            _configuration = BuildConfiguration(_configPath);
            LoadApiKey();
        }
        private IConfigurationRoot BuildConfiguration(string path)
        {
            var builder = new ConfigurationBuilder()
                .AddJsonFile(path, optional: true, reloadOnChange: true);
            return builder.Build();
        }

        private void LoadApiKey()
        {
            ApiKey = GetValue("DEEPSEEK_CONFIG", "api_key", string.Empty);
        }

        /// 获取配置值
        public string GetValue(string section, string key, string defaultValue = "")
        {
            var value = _configuration[$"{section}:{key}"];
            return string.IsNullOrEmpty(value) ? defaultValue : value;
        }
        /// 获取整个配置节
        public Dictionary<string, string> GetSection(string section)
        {
            var sec = _configuration.GetSection(section);
            if (sec.Exists())
            {
                return sec.GetChildren()
                    .Where(x => !string.IsNullOrEmpty(x.Value))
                    .ToDictionary(x => x.Key, x => x.Value);
            }
            return new Dictionary<string, string>();
        }
        /// 检查配置节是否存在
        public bool HasSection(string section)
        {
            return _configuration.GetSection(section).Exists();
        }

        /// 获取所有配置节名称
        public IEnumerable<string> GetSections()
        {
            return _configuration.GetChildren().Select(x => x.Key);
        }
        public IEnumerable<IConfigurationSection> GetSectionChildren(string section)
        {
            return _configuration.GetSection(section).GetChildren();
        }
        // 
        public void GetSectionValues(string section, ObservableCollection<string> collection)
        {
            collection.Clear();
            var sec = _configuration.GetSection(section);
            if (sec.Exists())
            {
                foreach (var item in sec.GetChildren())
                {
                    if (!string.IsNullOrEmpty(item.Value))
                        collection.Add(item.Value);
                }
            }
            else
            {
                collection.Add("未加载");
            }
        }
        public void GetSubSectionValues(string section, string subSection, ObservableCollection<string> collection)
        {
            collection.Clear();
            var sec = _configuration.GetSection(section).GetSection(subSection);
            if (sec.Exists())
            {
                foreach (var item in sec.GetChildren())
                {
                    if (!string.IsNullOrEmpty(item.Value))
                        collection.Add(item.Value);
                }
            }
            else
            {
                collection.Add("未加载");
            }
        }
    }
}