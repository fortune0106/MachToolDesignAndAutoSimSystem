using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace VariableEditordll.Services
{
    /// <summary>
    /// 规格规则字符解析
    /// </summary>
    class SpecificationRuleAnalysisService : ISpecificationRuleAnalysisService
    {
        /// <summary>
        /// 解析正则表达式
        /// </summary>
        private readonly Regex pattern = new Regex(
       @"^\((.*?)\)\s*(>=|<=|>|<|=)\s*\((.*?)\)$",
       RegexOptions.Compiled);

        public (string left, string op, string right) Parse(string input)
        {
            try
            {
                var match = pattern.Match(input);
                if (!match.Success)
                    return ("", "", "");
                return (
                    match.Groups[1].Value,
                    match.Groups[2].Value,
                    match.Groups[3].Value
                );
            }
            catch
            {
                return ("", "", "");
            }
            
        }
    }
}
