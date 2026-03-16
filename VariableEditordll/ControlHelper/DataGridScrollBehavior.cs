using System.Windows;
using System.Windows.Controls;

namespace VariableEditordll.ControlHelper
{
    /// <summary>
    /// DataGrid 自动滚动附加行为：当绑定的 ScrollTarget 值变化时，自动调用 ScrollIntoView
    /// </summary>
    public static class DataGridScrollBehavior
    {
        public static readonly DependencyProperty ScrollTargetProperty =
            DependencyProperty.RegisterAttached(
                "ScrollTarget",
                typeof(object),
                typeof(DataGridScrollBehavior),
                new PropertyMetadata(null, OnScrollTargetChanged));

        public static object GetScrollTarget(DependencyObject obj) => obj.GetValue(ScrollTargetProperty);
        public static void SetScrollTarget(DependencyObject obj, object value) => obj.SetValue(ScrollTargetProperty, value);

        private static void OnScrollTargetChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is DataGrid dataGrid && e.NewValue != null)
            {
                dataGrid.ScrollIntoView(e.NewValue);
            }
        }
    }
}
