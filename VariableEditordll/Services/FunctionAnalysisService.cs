using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml.Linq;
using VariableEditordll.Models;
using VariableEditordll.Services;

namespace VariableEditordll.Services
{
    /// <summary>
    /// 函数解析
    /// </summary>
    class FunctionAnalysisService : IGetFunctions
    {
        public List<FunctionBase> GetFunctions(int functionType, string filePath)
        {
            List<FunctionBase> functions = new List<FunctionBase>();
            switch (functionType)
            {
                case 0:
                case 1:
                    functions = ParseXmlFile(filePath);
                    break;
                case 2:
                    functions = ParseFile(filePath);
                    break;
            }
            return functions;
        }

        /// <summary>
        /// 解析Vb脚本文件
        /// </summary>
        /// <param name="filePath"></param>
        private List<FunctionBase> ParseFile(string filePath)
        {
            var functions = new List<FunctionBase>();
            var lines = File.ReadAllLines(filePath);
            var currentFunction = new FunctionBase();
            bool inFunction = false;
            foreach (var line in lines)
            {
                string trimmed = line.Trim();

                if (trimmed.StartsWith("Function ", StringComparison.OrdinalIgnoreCase))
                {
                    inFunction = true;
                    currentFunction = new FunctionBase();

                    // 解析函数声明
                    var match = Regex.Match(trimmed,
                        @"Function\s+([^\s(]+)\s*(\(([^)]*)\))?\s*(As\s+([^\s]+))?",
                        RegexOptions.IgnoreCase);

                    if (match.Success)
                    {
                        string fullPathWithoutExtension = Path.Combine(Path.GetDirectoryName(filePath), Path.GetFileNameWithoutExtension(filePath));
                        currentFunction.FunctionName = fullPathWithoutExtension + "." + match.Groups[1].Value;
                        currentFunction.Description = "本地定义的函数 - 查看本地文档";
                        currentFunction.ReturnString = "函数摘要";
                        currentFunction.InputLimit = false;
                        currentFunction.InputDescription = "参见文件或本地文档以获取参数列表。";
                        currentFunction.Parameters = ParseParameters(match.Groups[3].Value);
                        currentFunction.InputString = "参数列表";
                        currentFunction.ReturnString = match.Groups[5].Success ?
                            match.Groups[5].Value : "Variant";
                    }
                }
                else if (inFunction && trimmed.StartsWith("End Function", StringComparison.OrdinalIgnoreCase))
                {
                    functions.Add(currentFunction);
                    inFunction = false;
                }
            }
            return functions;
        }

        /// <summary>
        /// 解析xml文件
        /// </summary>
        /// <param name="xmlFilePath">配置文件路径</param>
        private List<FunctionBase> ParseXmlFile(string xmlFilePath)
        {

            XDocument doc = XDocument.Load(xmlFilePath);
            var functions = doc.Element("Functions")?
                .Elements("Function")
                .Select(f => new FunctionBase
                {
                    FunctionName = (string)f.Element("FunctionName"),
                    Description = (string)f.Element("Description"),
                    ReturnString = (string)f.Element("ReturnString"),
                    InputString = (string)f.Element("InputString"),
                    InputDescription = (string)f.Element("InputDescription"),
                    InputLimit = bool.TryParse((string)f.Element("InputLimit"), out bool result) && result,
                    Parameters = f.Element("Parameters")?
                        .Elements("Parameter")
                        .Where(p => p.Attribute("name") != null)
                         .Select(e => new Parameter
                         {
                             Name = e.Attribute("name").Value,
                             Value = "" ,
                             ParameterType="Double"
                         }).ToList()
                }).ToList();

            return functions;

        }
        /// <summary>
        /// 解析函数参数
        /// </summary>
        /// <param name="paramText">参数文本</param>
        /// <returns></returns>
        private List<Parameter> ParseParameters(string paramText)
        {
            var parameters = new List<Parameter>();
            if (string.IsNullOrWhiteSpace(paramText)) return parameters;

            foreach (var param in paramText.Split(','))
            {
                var parts = param.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length > 2)
                    parameters.Add(new Parameter() { Name = parts[0], Value = "" , ParameterType= parts[2]});
            }

            return parameters;
        }
    }
}
