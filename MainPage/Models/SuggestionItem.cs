using System;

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
}
