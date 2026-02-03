using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace VariableEditordll.Converters
{
    /// <summary>
    /// 层级转换为边距
    /// </summary>
    class LevelToMarginConverter
    {
        private const double c_IndentSize = 15.0;
        public object Convert(object o, Type type, object parameter,
                             CultureInfo culture)
        {
            return new Thickness((int)o * c_IndentSize, 0, 0, 0);
        }

        public object ConvertBack(object o, Type type, object parameter,
                                  CultureInfo culture)
        {
            throw new NotSupportedException();
        }

      
    }
}
