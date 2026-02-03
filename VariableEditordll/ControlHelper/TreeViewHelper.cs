using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace VariableEditordll.ControlHelper
{
    public static class TreeViewHelper
    {
        public static readonly DependencyProperty SelectedItemProperty =
            DependencyProperty.RegisterAttached(
                "SelectedItem",
                typeof(object),
                typeof(TreeViewHelper),
                new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedItemChanged));

        public static void SetSelectedItem(DependencyObject element, object value)
        {
            element.SetValue(SelectedItemProperty, value);
        }

        public static object GetSelectedItem(DependencyObject element)
        {
            return element.GetValue(SelectedItemProperty);
        }

        private static void OnSelectedItemChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is TreeView treeView && e.NewValue != null)
            {
                SelectTreeViewItem(treeView, e.NewValue);
            }
        }

        private static bool SelectTreeViewItem(ItemsControl parent, object target)
        {
            foreach (object item in parent.Items)
            {
                TreeViewItem tvi = parent.ItemContainerGenerator.ContainerFromItem(item) as TreeViewItem;
                if (tvi != null)
                {
                    if (item == target)
                    {
                        tvi.IsSelected = true;
                        tvi.BringIntoView();
                        return true;
                    }

                    if (SelectTreeViewItem(tvi, target))
                    {
                        tvi.IsExpanded = true;
                        return true;
                    }
                }
            }
            return false;
        }
        // 绑定 TreeView 的 SelectedItemChanged 事件
        public static readonly DependencyProperty IsHookedProperty =
            DependencyProperty.RegisterAttached(
                "IsHooked",
                typeof(bool),
                typeof(TreeViewHelper),
                new PropertyMetadata(false, OnIsHookedChanged));

        public static bool GetIsHooked(DependencyObject obj)
        {
            return (bool)obj.GetValue(IsHookedProperty);
        }

        public static void SetIsHooked(DependencyObject obj, bool value)
        {
            obj.SetValue(IsHookedProperty, value);
        }

        private static void OnIsHookedChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
        {
            if (sender is TreeView treeView)
            {
                if ((bool)e.NewValue)
                {
                    treeView.SelectedItemChanged += (s, ev) =>
                    {
                        SetSelectedItem(treeView, ev.NewValue);
                    };
                }
            }
        }

    }
}
