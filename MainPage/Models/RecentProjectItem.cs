using System;

namespace MainPage.Models
{
    /// <summary>
    /// 最近项目项模型
    /// </summary>
    public class RecentProjectItem
    {
        /// <summary>
        /// 项目文件名
        /// </summary>
        public string FileName { get; set; }

        /// <summary>
        /// 项目完整路径
        /// </summary>
        public string FilePath { get; set; }

        /// <summary>
        /// 项目类型图标
        /// </summary>
        public string Icon { get; set; }

        /// <summary>
        /// 最后打开时间
        /// </summary>
        public DateTime LastOpenedTime { get; set; }

        /// <summary>
        /// 格式化的最后打开时间
        /// </summary>
        public string LastOpenedTimeFormatted => LastOpenedTime.ToString("yyyy-MM-dd HH:mm");

        public RecentProjectItem()
        {
            Icon = "📄";
            LastOpenedTime = DateTime.Now;
        }

        public RecentProjectItem(string fileName, string filePath, string icon = "📄")
        {
            FileName = fileName;
            FilePath = filePath;
            Icon = icon;
            LastOpenedTime = DateTime.Now;
        }
    }
}
