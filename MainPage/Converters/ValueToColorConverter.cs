using System;
using System.Windows.Data;
using System.Windows.Media;

namespace MainPage.Converters  // 替换为您的实际命名空间
{
    public class ValueToColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value is double doubleValue)
            {
                // 可以根据需要调整阈值
                if (doubleValue < 0.01) return new SolidColorBrush(Colors.Green);
                if (doubleValue < 0.03) return new SolidColorBrush(Colors.Blue);
                if (doubleValue < 0.05) return new SolidColorBrush(Colors.Orange);
                return new SolidColorBrush(Colors.Red);
            }
            return new SolidColorBrush(Colors.Black);
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}