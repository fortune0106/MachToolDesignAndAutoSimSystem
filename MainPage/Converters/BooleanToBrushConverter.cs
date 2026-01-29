using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace MainPage.ViewModels
{
    public class BooleanToBrushConverter : IValueConverter
    {
        public static readonly BooleanToBrushConverter Instance = new BooleanToBrushConverter();

        private static readonly SolidColorBrush ForwardBrush = new SolidColorBrush(Color.FromRgb(74, 144, 226)); // #4A90E2
        private static readonly SolidColorBrush ReverseBrush = new SolidColorBrush(Color.FromRgb(92, 184, 92));  // #5CB85C

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool boolValue)
            {
                return boolValue ? ForwardBrush : ReverseBrush;
            }
            return Brushes.Gray;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}