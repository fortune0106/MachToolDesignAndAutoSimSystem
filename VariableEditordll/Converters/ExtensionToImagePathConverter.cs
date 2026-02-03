using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Data;

namespace VariableEditordll.Converters
{
    /// <summary>
    /// 名称后缀转换为图标路径
    /// </summary>
    class ExtensionToImagePathConverter : IValueConverter
    { 
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string extension = value.ToString();
            return GetImageSource(extension);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// 获取图标
        /// </summary>
        /// <param name="extension">文件后缀</param>
        /// <returns></returns>
        private string GetImageSource(string extension)
        {
            string imageSource = "";
            switch (extension.ToLower())
            {
                case ".par":
                    imageSource = @"..\Res\109.ico";
                    break;
                case ".asm":
                    imageSource = @"..\Res\104.ico";
                    break;
                case ".psm":
                    imageSource = @"..\Res\103.ico";
                    break;

            }
            return imageSource;
        }
    }

  
}
