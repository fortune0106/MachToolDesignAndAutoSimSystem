// StatusTextConverter.cs
using System;
using System.Globalization;
using System.Windows.Data;

namespace MainPage.Converters
{
    public class StatusTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string text)
            {
                if (text.Contains("等待计算"))
                    return "⚪ 等待输入参数并执行计算";
                if (text.Contains("计算错误"))
                    return "❌ 计算过程中出现错误";
                if (text.Contains("满足要求"))
                    return "✅ 分析完成，精度满足要求";
                if (text.Contains("不满足要求"))
                    return "⚠️ 分析完成，精度不满足要求";
                return "📈 分析完成，查看详细结果";
            }
            return "⚪ 等待计算";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}