using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace MainPage.Converters
{
    /// <summary>
    /// 步骤指示器颜色转换器：当前步骤显示蓝色，其他步骤灰色
    /// </summary>
    public class StepColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is int currentStep && parameter is string stepParam && int.TryParse(stepParam, out int targetStep))
            {
                return currentStep == targetStep ? Color.FromRgb(33, 150, 243) : Color.FromRgb(224, 224, 224);
            }
            return Color.FromRgb(224, 224, 224);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
