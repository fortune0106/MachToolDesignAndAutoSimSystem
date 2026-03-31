using System;
using System.Windows.Forms;

namespace WinFormsApp1
{
    public class LogHelper
    {
        /// <summary>
        /// LogManager类，它用来管理所有的Logger。它的GetLogger静态方法，可以获得配置文件中相应的Logger
        /// </summary>
        public static readonly log4net.ILog logerror = log4net.LogManager.GetLogger("logerror");

        public static void ErrorLog(string info, Exception se)
        {
            if (logerror.IsErrorEnabled)
            {
                logerror.Error(info, se);
                MessageBox.Show(info + ":" + se.Message);
            }
        }
    }
}
