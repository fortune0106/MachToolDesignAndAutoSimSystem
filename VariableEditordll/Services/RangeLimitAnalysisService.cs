using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace VariableEditordll.Services
{
    /// <summary>
    /// 范围限制分析服务
    /// </summary>
    class RangeLimitAnalysisService : IRangeLimitAnalysisService
    {
        public bool AnalysisDiscreteLimit(string input, string unit)
        {
            try
            {
                if (string.IsNullOrEmpty(input))
                    return true;
                string processed = input.Trim();
                bool hasBraces = processed.StartsWith("{") && processed.EndsWith("}");
                if (hasBraces) processed = processed.Substring(1, processed.Length - 2).Trim();
                string inner = processed;
                if (string.IsNullOrEmpty(inner))
                    return false;
                // 分割条目
                string[] values = inner.Split(';')
                                       .Select(x => x.Trim())
                                       .Where(x => !string.IsNullOrEmpty(x))
                                       .ToArray();

                return CheckValue(values, unit);
            }
            catch
            {
                return false;
            }
           
        }

        public bool AnalysisRangeLimit(string input, string unit)
        {
            try
            {
                if (string.IsNullOrEmpty(input))
                    return true;
                // 验证边界符号格式
                Regex rangeRegex = new Regex(@"^([(\[])\s*([^;]*)\s*;\s*([^)\]]*)\s*([)\]])$", RegexOptions.Compiled);
                var match = rangeRegex.Match(input.Trim());
                if (!match.Success)
                    return false;
                string content = input.Substring(1, input.Length - 2).Trim();
                // 分割数值对
                string[] values = content.Split(';')
                                       .Select(x => x.Trim())
                                       .Where(x => !string.IsNullOrEmpty(x))
                                       .ToArray();
                if (values.Length > 2 || values.Length < 1)
                    return false;
                return CheckValue(values, unit);
            }
            catch
            {
                return false;
            }
           
        }

        private bool CheckValue(string[] values, string unit)
        {
            // 验证数值格式
            foreach (var value in values)
            {
                string escapedUnit = "";
                if (!string.IsNullOrEmpty(unit))
                     escapedUnit = Regex.Escape(unit);

                // 匹配正负整数、小数、科学计数法，数字与单位之间可有空格
                string pattern = @"^[+-]?(?:\d+(?:\.\d+)?|\.\d+)(?:[eE][+-]?\d+)?\s*(?:" + escapedUnit + ")?$";
                if (!Regex.IsMatch(value.Trim(), pattern, RegexOptions.IgnoreCase))
                    return false;
            }
            return true ;
        }
    }
}
