using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;

namespace VariableEditordll.Converters
{
    /// <summary>
    /// 层级转换为引导线边距
    /// </summary>
   public class LevelToLineMarginConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {

            int level = (int)value;
            return level == 0 ? new Thickness(20, 0, 0, 0) : new Thickness(19, 0, 0, 0);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
