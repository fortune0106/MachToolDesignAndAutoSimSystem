using System;
using System.Collections.Generic;

namespace MainPage.Models
{
    /// <summary>
    /// 优化建议项
    /// </summary>
    public class SuggestionItem
    {
        /// <summary>
        /// 原始零件名称
        /// </summary>
        public string FromPart { get; set; }

        /// <summary>
        /// 建议替换为的零件名称
        /// </summary>
        public string ToPart { get; set; }

        /// <summary>
        /// 显示文本：ToPart → FromPart
        /// </summary>
        public string DisplayText => $"{ToPart} → {FromPart}";
    }
    /// <summary>
    /// 自动替换事件参数
    /// </summary>

    public class AutoReplaceEventArgs : EventArgs
    {
        public string OutputPath { get; set; }
        public string AsmFilePath { get; set; }
        public int ReplaceCount { get; set; }
        public List<string> SkippedItems { get; set; } = new List<string>();
    }
    /// <summary>
    /// 尺寸修改完成事件参数
    /// </summary>
    public class SizeModifyEventArgs : EventArgs
    {
        public bool Success { get; set; }
        public string Message { get; set; }
    }
}
