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
    /// 应用主窗口的数据 模型
    /// </summary>
    public class MainWindowModel
    {
        public ObservableCollection<SidebarItem> SidebarItems { get; }

        public string WindowTitle { get; set; } = "机床正向设计创新技术平台";
        public int WindowWidth { get; set; } = 1400;
        public int WindowHeight { get; set; } = 900;

        public string DatabaseStatus { get; set; } = "数据库未连接";

        public MainWindowModel()
        {
            SidebarItems = new ObservableCollection<SidebarItem>
            {
                new SidebarItem { Name = "数据库", DisplayName = "数据库", IconPath = "/Resources/Icons/database.png" },
                new SidebarItem { Name = "知识库", DisplayName = "知识库", IconPath = "/Resources/Icons/knowledge.png" },
                new SidebarItem { Name = "模型库", DisplayName = "模型库", IconPath = "/Resources/Icons/model.png" },
                new SidebarItem { Name = "结构建模", DisplayName = "结构建模", IconPath = "/Resources/Icons/modeling.png" },
                new SidebarItem { Name = "结构仿真", DisplayName = "结构仿真", IconPath = "/Resources/Icons/simulation.png" }
            };
        }
    }
}
