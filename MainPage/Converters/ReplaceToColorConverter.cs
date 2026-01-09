using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace MainPage.Converters
{
    /// <summary>
    /// 将Replace属性转换为字体颜色：true = 红色，false = 默认颜色
    /// </summary>
    public class ReplaceToColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isReplaced && isReplaced)
            {
                return new SolidColorBrush(Colors.Red);
            }
            
            // 默认颜色（绿色）
            return new SolidColorBrush(Color.FromRgb(0x81, 0xC7, 0x84));
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
