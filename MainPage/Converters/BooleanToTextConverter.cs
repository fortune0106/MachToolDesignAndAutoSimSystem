using System;
using System.Globalization;
using System.Windows.Data;

namespace MainPage.ViewModels
{
    public class BooleanToTextConverter : IValueConverter
    {
        public static readonly BooleanToTextConverter Instance = new BooleanToTextConverter();

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool boolValue && parameter is string param)
            {
                var parts = param.Split('|');
                return boolValue ? parts[0] : (parts.Length > 1 ? parts[1] : string.Empty);
            }
            return string.Empty;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}