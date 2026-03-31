using System;
using System.IO;
using System.Text;

namespace MainPage.Services
{
    /// <summary>
    /// 简单的日志类，用于将消息写入 log 文件夹中的日志文件（文件名包含日期和时间）
    /// </summary>
    public static class Logger
    {
        // 日志文件夹路径（项目根目录下的 log 文件夹）
        private static readonly string LogDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "log");

        // 日志文件名（基于应用启动时的日期和时间）
        private static readonly string LogFileName = string.Format("{0:yyyy-MM-dd_HH-mm-ss}.txt", DateTime.Now);

        // 日志文件路径
        private static readonly string LogFilePath = Path.Combine(LogDirectory, LogFileName);

        // 锁对象，确保线程安全（多线程写入时不冲突）
        private static readonly object LockObject = new object();

        // 静态构造函数：初始化时创建 log 文件夹（如果不存在）
        static Logger()
        {
            if (!Directory.Exists(LogDirectory))
            {
                Directory.CreateDirectory(LogDirectory);
            }
        }

        /// <summary>
        /// 记录普通信息日志,日志保存路径为项目根目录下的 log 文件夹，文件名包含日期和时间，格式为 "yyyy-MM-dd_HH-mm-ss.txt"。
        /// </summary>
        /// <param name="message">要记录的消息</param>
        public static void Log(string message)
        {
            WriteToFile(string.Format("[{0:yyyy-MM-dd HH:mm:ss}] INFO: {1}", DateTime.Now, message));
        }

        /// <summary>
        /// 记录错误日志
        /// </summary>
        /// <param name="message">要记录的错误消息</param>
        public static void LogError(string message)
        {
            WriteToFile(string.Format("[{0:yyyy-MM-dd HH:mm:ss}] ERROR: {1}", DateTime.Now, message));
        }

        /// <summary>
        /// 内部方法：写入文件
        /// </summary>
        /// <param name="content">完整日志内容</param>
        private static void WriteToFile(string content)
        {
            lock (LockObject)  // 加锁防止多线程冲突
            {
                using (var writer = new StreamWriter(LogFilePath, true, Encoding.UTF8))  // 追加模式，UTF-8 编码
                {
                    writer.WriteLine(content);
                }
            }
        }
    }
}