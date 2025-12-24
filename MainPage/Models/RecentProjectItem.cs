using System;
using System.IO;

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
        /// 项目类型
        /// </summary>
        public ProjectType ProjectType { get; set; }

        /// <summary>
        /// 项目所在文件夹路径
        /// </summary>
        public string FolderPath { get; set; }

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

        public RecentProjectItem(string fileName, string filePath, ProjectType projectType)
        {
            FileName = fileName;
            FilePath = filePath;
            ProjectType = projectType;
            FolderPath = Path.GetDirectoryName(filePath);
            Icon = GetIconForProjectType(projectType);
            LastOpenedTime = DateTime.Now;
        }

        private string GetIconForProjectType(ProjectType type)
        {
            return type switch
            {
                ProjectType.MTFD => "/Res/New/NewMTFD.png",
                ProjectType.AIInference => null, // AI使用TextBlock显示
                ProjectType.Modeling => "/Res/icons/model1.png",
                ProjectType.CAE => "/Res/icons/simulation.png",
                ProjectType.MBD => "/Res/icons/动力.png",
                ProjectType.Accuracy => "/Res/icons/Assignment.png",
                _ => null
            };
        }
    }
}
