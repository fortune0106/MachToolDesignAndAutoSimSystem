using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections.ObjectModel;

namespace MainPage.Models
{
    public class SidebarItem
    {
        public string Name { get; set; } = string.Empty;
        public string IconPath { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
    }

    /// <summary>
    /// 应用主窗口的数据模型
    /// </summary>
    public class MainWindowModel
    {
        public string WindowTitle { get; set; } = "机床正向设计创新技术平台";
        public int WindowWidth { get; set; } = 1400;
        public int WindowHeight { get; set; } = 900;

        public string DatabaseStatus { get; set; } = "数据库未连接";

        // 作为 Grid 背景图的绑定源（可用相对路径或 pack URI）
        // 确保图片已添加到项目并设置为 Resource
        public string BackgroundImagePath { get; set; } ="pack://application:,,,/Res/images/BG.png";
        // 跨程序引用使用以下路径格式：
        // public string BackgroundImagePath { get; set; } = "pack://application:,,,/MainPage;component/Res/images/BG.png";
        public MainWindowModel()
        {

        }
    }
}