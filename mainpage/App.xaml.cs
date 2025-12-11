using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using MainPage.Views;

namespace MainPage
{
    /// <summary>
    /// App.xaml 的交互逻辑
    /// </summary>
    public partial class App : Application
    {
        /// <summary>
        /// 标签页关闭按钮点击事件（全局处理）
        /// </summary>
        public void TabCloseButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is TabItem tabItem)
            {
                // 查找父级 TabControl
                var tabControl = FindParentTabControl(tabItem);
                if (tabControl != null)
                {
                    // 如果关闭的是当前选中的标签页，切换到首页
                    if (tabControl.SelectedItem == tabItem)
                    {
                        tabControl.SelectedIndex = 0;
                    }
                    
                    // 从 TabControl 中移除该标签页
                    tabControl.Items.Remove(tabItem);
                }
            }
        }

        /// <summary>
        /// 查找 TabItem 的父级 TabControl
        /// </summary>
        private TabControl FindParentTabControl(TabItem tabItem)
        {
            var parent = tabItem.Parent;
            while (parent != null)
            {
                if (parent is TabControl tabControl)
                    return tabControl;
                if (parent is FrameworkElement fe)
                    parent = fe.Parent;
                else
                    break;
            }
            return null;
        }
    }
}
