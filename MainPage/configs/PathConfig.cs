//using System;
//using System.IO;

//namespace MainPage.Configs
//{
//    /// <summary>
//    /// 统一的文件路径配置
//    /// </summary>
//    /// 侯老师，我们一般不这么写
//    public static class PathConfig
//    {
//        /// <summary>
//        /// 应用程序基础目录
//        /// </summary>
//        public static readonly string BaseDirectory = AppDomain.CurrentDomain.BaseDirectory;

//        /// <summary>
//        /// data 数据文件目录
//        /// </summary>
//        public static readonly string DataDirectory = Path.Combine(BaseDirectory, "data");

//        static PathConfig()
//        {
//            // 确保data目录存在
//            if (!Directory.Exists(DataDirectory))
//            {
//                Directory.CreateDirectory(DataDirectory);
//            }
//        }

//        /// <summary>
//        /// SaveSetting.ini 配置文件路径
//        /// </summary>
//        public static readonly string SaveSettingFile = Path.Combine(BaseDirectory, "SaveSetting.ini");

//        /// <summary>
//        /// 机床选型结果 JSON 文件路径
//        /// </summary>
//        public static readonly string ChooseResultJson = Path.Combine(DataDirectory, "chooseresult.json");

//        /// <summary>
//        /// 优化建议原始 JSON 文件路径
//        /// </summary>
//        public static readonly string ModifySuggestionsJson = Path.Combine(DataDirectory, "ModifySuggestions.json");

//        /// <summary>
//        /// 优化建议修改后 JSON 文件路径
//        /// </summary>
//        public static readonly string ModifySuggestionsModifyJson = Path.Combine(DataDirectory, "ModifySuggestions_modify.json");

//        /// <summary>
//        /// 机床建模结果 JSON 文件路径
//        /// </summary>
//        public static readonly string MTResultJson = Path.Combine(DataDirectory, "MTresult.json");
//    }
//}