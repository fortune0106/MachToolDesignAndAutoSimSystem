using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using MainPage.Models;

namespace MainPage.Services
{
    public class RecentProjectsService
    {
        private static readonly string ConfigPath = Path.Combine("configs", "recent_projects.json");
        private static readonly int MaxRecentProjects = 20;

        /// <summary>
        /// 添加项目到最近打开列表
        /// </summary>
        public static void AddRecentProject(string filePath, ProjectType projectType)
        {
            try
            {
                var recentProjects = LoadRecentProjects();

                // 移除已存在的相同路径
                recentProjects.RemoveAll(p => p.FilePath.Equals(filePath, StringComparison.OrdinalIgnoreCase));

                // 添加新项目到列表开头
                var newItem = new RecentProjectItem(
                    Path.GetFileName(filePath),
                    filePath,
                    projectType
                );
                recentProjects.Insert(0, newItem);

                // 限制最大数量
                if (recentProjects.Count > MaxRecentProjects)
                {
                    recentProjects = recentProjects.Take(MaxRecentProjects).ToList();
                }

                SaveRecentProjects(recentProjects);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"添加最近项目失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 加载最近打开的项目列表
        /// </summary>
        public static List<RecentProjectItem> LoadRecentProjects()
        {
            try
            {
                if (!File.Exists(ConfigPath))
                {
                    return new List<RecentProjectItem>();
                }

                var json = File.ReadAllText(ConfigPath, Encoding.UTF8);
                var projects = JsonConvert.DeserializeObject<List<RecentProjectItem>>(json);
                
                // 过滤掉不存在的文件
                return projects?.Where(p => File.Exists(p.FilePath)).ToList() ?? new List<RecentProjectItem>();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"加载最近项目失败: {ex.Message}");
                return new List<RecentProjectItem>();
            }
        }

        /// <summary>
        /// 获取去重的文件夹列表（最多20个）
        /// </summary>
        public static List<FolderItem> GetRecentFolders()
        {
            var recentProjects = LoadRecentProjects();
            
            return recentProjects
                .GroupBy(p => p.FolderPath)
                .Select(g => new FolderItem
                {
                    FolderPath = g.Key,
                    FolderName = Path.GetFileName(g.Key) ?? g.Key,
                    ProjectCount = g.Count(),
                    LastOpenedTime = g.Max(p => p.LastOpenedTime)
                })
                .OrderByDescending(f => f.LastOpenedTime)
                .Take(MaxRecentProjects)
                .ToList();
        }

        /// <summary>
        /// 保存最近项目列表
        /// </summary>
        private static void SaveRecentProjects(List<RecentProjectItem> projects)
        {
            try
            {
                // 确保目录存在
                var directory = Path.GetDirectoryName(ConfigPath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var json = JsonConvert.SerializeObject(projects, Formatting.Indented);
                File.WriteAllText(ConfigPath, json, Encoding.UTF8);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"保存最近项目失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 清空最近项目列表
        /// </summary>
        public static void ClearRecentProjects()
        {
            try
            {
                if (File.Exists(ConfigPath))
                {
                    File.Delete(ConfigPath);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"清空最近项目失败: {ex.Message}");
            }
        }
    }

    /// <summary>
    /// 文件夹项模型
    /// </summary>
    public class FolderItem
    {
        public string FolderPath { get; set; }
        public string FolderName { get; set; }
        public int ProjectCount { get; set; }
        public DateTime LastOpenedTime { get; set; }
        public string Icon => "📁";
        public string DisplayText => $"{FolderName} ({ProjectCount} 个项目)";
    }
}
