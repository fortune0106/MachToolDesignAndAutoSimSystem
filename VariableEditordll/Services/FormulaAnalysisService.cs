using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using VariableEditordll.Models;

namespace VariableEditordll.Services
{
    /// <summary>
    /// 公式解析服务
    /// </summary>
    class FormulaAnalysisService : IFormulaAnalysisService
    {

        // 运算符列表
        readonly string[] operators = { "+", "-", "*", "/", "%", "^", "<=", ">=", "<>", "<", ">", "=" };

        // 支持的函数名
        readonly HashSet<string> functions = new HashSet<string>(
           new[] { "sin", "cos", "tan", "abs", "acos", "asin", "atn", "degrees", "exp", "fix", "int", "log", "pi", "radians", "rnd", "sgn", "sqr", "if" },
           StringComparer.OrdinalIgnoreCase
       );

        // 正则模式
        readonly Regex numberRegex = new Regex(@"^[+-]?\d+(\.\d+)?$", RegexOptions.Compiled);
        readonly Regex variableRegex = new Regex(@"^[A-Za-z\u4E00-\u9FFF][A-Za-z0-9_\u4E00-\u9FFF]*$", RegexOptions.Compiled);
        readonly Regex operatorRegex = new Regex(@"^(<=|>=|<>|=|<|>|\+|-|\*|/|%|\^)$", RegexOptions.Compiled);
        readonly Regex functionRegex = new Regex(@"^([A-Za-z]+)\((.*)\)$", RegexOptions.Compiled);
        readonly Regex vbScriptRegex = new Regex(@"^([A-Za-z]:\\(?:[^\\/:*?""<>|\r\n]+\\)*[^\\/:*?""<>|\r\n]+)\.([^()]+)\((.*?)\)$", RegexOptions.Compiled);

        /// <summary>
        /// 解析表达式
        /// </summary>
        /// <param name="expr">表达式</param>
        /// <returns></returns>
        private bool ParseExpression(string expr)
        {
            var tokens = Tokenize(expr);
            bool lastTokenIsOperator = true;//上一个token是否为运算符
            int index = 0;
            foreach (var token in tokens)
            {
                index++;
                if (numberRegex.IsMatch(token))
                {
                    lastTokenIsOperator = false;
                    continue;
                }
                if (operatorRegex.IsMatch(token))
                {

                    if (!lastTokenIsOperator && index < tokens.Count)
                    {
                        lastTokenIsOperator = true;
                        continue;
                    }
                    else
                        throw new Exception($"运算符连接错误");
                }
                if (variableRegex.IsMatch(token))
                {
                    if (functions.Contains(token))
                    {
                        throw new Exception($"函数{token}不包含参数");
                    }
                    lastTokenIsOperator = false;
                    continue;
                }


                var funcMatch = functionRegex.Match(token);
                if (funcMatch.Success)
                {
                    var funcName = funcMatch.Groups[1].Value;
                    if (!functions.Contains(funcName))
                        throw new Exception($"未知函数: {funcName}");
                    ParseParameters(funcMatch.Groups[2].Value, funcName);
                    lastTokenIsOperator = false;
                    continue;
                }

                var vbMatch = vbScriptRegex.Match(token);
                if (vbMatch.Success)
                {
                    ParseParameters(vbMatch.Groups[3].Value, null);
                    lastTokenIsOperator = false;
                    continue;
                }

                throw new Exception($"{token}公式错误");
            }
            return true;
        }


        /// <summary>
        /// VB脚本函数变量名解析
        /// </summary>
        /// <param name="formula">公式</param>
        /// <param name="linkedVariables">变量名称集合</param>
        /// <returns></returns>
        private string VbScriptFuncAnalysis(string formula, HashSet<string> linkedVariables)
        {
            var pathFuncPattern = @"[A-Za-z]:\\(?:[^\\/:*?""<>|\r\n]+\\)*[^\\/:*?""<>|\r\n\.]+\.[A-Za-z_]\w*\((?>[^()]|\((?<Depth>)|\)(?<-Depth>))*(?(Depth)(?!))\)";
            var pathFuncParts = Regex.Matches(formula, pathFuncPattern)
                                  .Cast<Match>()
                                  .Select(m => m.Value);
            foreach (string pathFuncPart in pathFuncParts)
            {
                // 提取参数部分中的变量
                var argsPart = Regex.Match(pathFuncPart, @"\((.*)\)").Groups[1].Value;
                argsPart = VbScriptFuncAnalysis(argsPart, linkedVariables);
                var argIds = Regex.Matches(argsPart, @"\b[a-zA-Z\u4e00-\u9fa5][a-zA-Z0-9\u4e00-\u9fa5_]*\b|")
                                  .Cast<Match>()
                                  .Select(m => m.Value);
                foreach (var v in argIds)
                {
                    if (!functions.Contains(v.ToUpper()) && !string.IsNullOrWhiteSpace(v) &&
                        Regex.IsMatch(v, @"\b[a-zA-Z\u4e00-\u9fa5][a-zA-Z0-9\u4e00-\u9fa5_]*\b|"))
                    {
                        linkedVariables.Add(v);
                    }
                }
                formula = formula.Replace(pathFuncPart, "");  //去除脚本函数匹配
            }
            return formula;

        }


        // 按运算符分割，保留括号内结构
        List<string> Tokenize(string expr)
        {
            var tokens = new List<string>();
            string current = "";
            int depth = 0;
            int i = 0;
            // 按优先长度匹配运算符
            var sortedOps = new List<string>(operators);
            sortedOps.Sort((a, b) => b.Length.CompareTo(a.Length));

            while (i < expr.Length)
            {
                if (expr[i] == '(') { depth++; current += expr[i]; i++; continue; }
                if (expr[i] == ')') { depth--; current += expr[i]; i++; continue; }
                bool matchedOp = false;
                if (depth == 0)
                {
                    foreach (var op in sortedOps)
                    {
                        if (expr.Substring(i).StartsWith(op))
                        {
                            if (!string.IsNullOrWhiteSpace(current)) tokens.Add(current.Trim());
                            tokens.Add(op);
                            current = "";
                            i += op.Length;
                            matchedOp = true;
                            break;
                        }
                    }
                }
                if (!matchedOp)
                {
                    current += expr[i];
                    i++;
                }
            }
            if (!string.IsNullOrWhiteSpace(current))
                tokens.Add(current.Trim());
            return tokens;
        }


        // 解析参数列表，递归校验
        private void ParseParameters(string paramContent, string functionName)
        {
            // 参数按逗号分割，但需要保持括号匹配
            var parameters = new List<string>();
            string current = "";
            int depth = 0;
            foreach (var ch in paramContent)
            {
                if (ch == '(') { depth++; current += ch; }
                else if (ch == ')') { depth--; current += ch; }
                else if (ch == ',' && depth == 0)
                {
                    parameters.Add(current.Trim());
                    current = "";
                }
                else
                {
                    current += ch;
                }
            }
            if (!string.IsNullOrWhiteSpace(current))
                parameters.Add(current.Trim());
            if (!string.IsNullOrEmpty(functionName))
            {
                switch (functionName.ToLower())
                {
                    case "pi":
                        if (parameters.Count > 0)
                            throw new Exception("PI不能包含参数");
                        break;
                    case "if":
                        if (parameters.Count != 3)
                            throw new Exception("if函数参数错误");
                        break;
                    default:
                        if (parameters.Count != 1)
                            throw new Exception($"{functionName}函数参数错误");
                        break;

                }
            }
            else
            if (parameters.Count < 1) throw new Exception("脚本参数不能为空");
            foreach (var param in parameters)
            {
                if (string.IsNullOrWhiteSpace(param))
                    throw new Exception("函数/脚本参数不能为空");
                ParseExpression(param); // 递归校验参数
            }
        }
        public bool FormulaCheck(string formula, string formulaName, List<string> allVariableNames, out string checkResultStr)
        {
            checkResultStr = "";
            if (string.IsNullOrEmpty(formula))
                return true;
            bool result = true;
            try
            {
                result = ParseExpression(formula);
            }
            catch (Exception ex)
            {
                checkResultStr = ex.Message;
                return false;
            }
            if (result)
            {
                HashSet<string> linkedVariableNames = FormulaAnalysis(formula);
                var allNames = allVariableNames?.Select((v) => v.ToUpper());
                if (linkedVariableNames?.Count > 0 &&allNames!=null)
                {
                    foreach (var linkedVariableName in linkedVariableNames)
                    {
                        if (!allNames.Contains(linkedVariableName.ToUpper()))
                        {
                            result = false;
                            checkResultStr = $"{formulaName}不包含变量名{linkedVariableName}";
                            break;
                        }
                    }
                }

            }
            return result;
        }

        public HashSet<string> FormulaAnalysis(string formula)
        {
            try
            {
                HashSet<string> linkedVariables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                Regex regex = new Regex(@"\b[a-zA-Z\u4e00-\u9fa5][a-zA-Z0-9\u4e00-\u9fa5_]*\b");//(@"\b[a-zA-Z][a-zA-Z0-9_]*\b");
                formula = VbScriptFuncAnalysis(formula, linkedVariables);
                MatchCollection matches = regex.Matches(formula);
                foreach (Match match in matches)
                {
                    string token = match.Value;
                    if (!functions.Contains(token.ToUpper()) && !string.IsNullOrWhiteSpace(token))
                    {
                        linkedVariables.Add(token);
                    }
                }
                return linkedVariables;

            }
            catch
            {
                return null;
            }

        }


    }
}
