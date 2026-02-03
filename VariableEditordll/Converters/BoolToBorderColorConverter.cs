using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Data;
using System.Windows.Media;

namespace VariableEditordll.Converters
{
    /// <summary>
    /// bool值转换为名称边框颜色
    /// </summary>
    class BoolToBorderColorConverter : IValueConverter
    {
        object IValueConverter.Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool nameValid = (bool)value;
            return nameValid ? Brushes.Transparent : Brushes.Red;
        }

        object IValueConverter.ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
