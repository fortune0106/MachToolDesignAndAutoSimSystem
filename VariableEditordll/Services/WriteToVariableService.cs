using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using VariableEditordll.Models;

namespace VariableEditordll.Services
{

    /// <summary>
    /// 写入变量表服务
    /// </summary>
    class WriteToVariableService : IWriteToVariableService
    {
        /// <summary>
        /// 变量对象
        /// </summary>
        private VariableModel _variableModel;
        /// <summary>
        /// 复制链接变量委托
        /// </summary>
        private CopyLinkedVariable _copyLinkedVariable;
        /// <summary>
        /// 公式分析服务
        /// </summary>
        private IFormulaAnalysisService _formulaAnalysisService;
        private IRangeLimitAnalysisService _rangeLimitAnalysisService;

        public WriteToVariableService(IFormulaAnalysisService formulaAnalysisService, IRangeLimitAnalysisService rangeLimitAnalysisService)
        {
            this._formulaAnalysisService = formulaAnalysisService;
            this._rangeLimitAnalysisService = rangeLimitAnalysisService;
        }

        public void EditVariable(VariableModel variableModel)
        {
            try
            {
                _variableModel = variableModel;
                _variableModel.IsEdited = false;
                OccurrenceModel occurrenceModel = _variableModel.ParentNode.ParentNode as OccurrenceModel;
                _copyLinkedVariable = _variableModel.CopyLinkedVariableFromClipboard;
                try
                {
                    if (!occurrenceModel.IsTopAssembly)
                        occurrenceModel.Occurrence.MakeWritable();
                }
                catch
                {
                    UpdateResult(@"..\Res\错误.ico", "该文件为只读文件");
                    return;
                }
                string checkResult;
                bool variableCheck = _formulaAnalysisService.FormulaCheck(_variableModel.Formula, "", occurrenceModel.TopOccurrenceModel.AllVariableNames, out checkResult);
                if (!variableCheck)
                {
                    UpdateResult(@"..\Res\错误.ico", "公式错误;" + checkResult);
                    return;
                }
                if (!_rangeLimitAnalysisService.AnalysisDiscreteLimit(_variableModel.Range, _variableModel.Unit) && !_rangeLimitAnalysisService.AnalysisRangeLimit(_variableModel.Range, _variableModel.Unit))
                {
                    UpdateResult(@"..\Res\错误.ico", "范围限制错误:语法错误");
                    return;
                }
                try
                {
                    HashSet<string> linkedVariableNames = _formulaAnalysisService.FormulaAnalysis(_variableModel.Formula);
                    if (linkedVariableNames != null)
                        AddLinkedVariableFromClipboard(linkedVariableNames);
                    _variableModel.Variable.Formula = _variableModel.Formula;
                    _variableModel.Variable.SetComment(_variableModel.Comment);
                    WriteRange();
                    _variableModel.IsReadOnly = !string.IsNullOrEmpty(_variableModel.Variable.Formula);
                }
                catch (Exception ex)
                {
                    UpdateResult(@"..\Res\错误.ico", ex.Message);
                    return;
                }
                _variableModel.Formula = _variableModel.Variable.Formula;
                UpdateResult(@"..\Res\正确.ico", "");
            }
            catch (Exception ex)
            {
                UpdateResult(@"..\Res\错误.ico", ex.Message);
            }
           
        }
        /// <summary>
        /// 更新变量写入结果
        /// </summary>
        /// <param name="image"></param>
        /// <param name="result"></param>
        private void UpdateResult(string image, string result)
        {
            _variableModel.ResultImage = image;
            _variableModel.Result = result;
        }

        /// <summary>
        /// 添加变量离散值限制
        /// </summary>
        private void AddVariableDiscreteLimit()
        {
            MatchCollection matches = Regex.Matches(_variableModel.Range, @"\d+\.\d+|\d+");
            if (matches != null)
            {
                Array discreteValues = Array.CreateInstance(typeof(double), matches.Count);
                int i = 0;
                foreach (var match in matches)
                {
                    double trueValue = _variableModel.UnitsOfMeasure.ParseUnit((int)_variableModel.Variable.UnitsType, match.ToString());
                    discreteValues.SetValue(trueValue, i);
                    i++;
                }
                _variableModel.Variable.SetValueDiscreteValues(discreteValues);
            }
        }

        /// <summary>
        /// 添加变量范围限制
        /// </summary>
        private void AddVariableRangeLimit()
        {
            string input = _variableModel.Range;
            Regex RangeRegex = new Regex(@"^([(\[])\s*([^;]*)\s*;\s*([^)\]]*)\s*([)\]])$", RegexOptions.Compiled);
            var match = RangeRegex.Match(input.Trim());
            if (!match.Success)
                return;
            char leftBracket = match.Groups[1].Value[0];
            string minStr = match.Groups[2].Value;
            string maxStr = match.Groups[3].Value;
            char rightBracket = match.Groups[4].Value[0];
            bool leftIsNull, rightIsNull;
            // 提取数值部分（忽略单位）
            double min = ExtractNumber(minStr, out leftIsNull);
            double max = ExtractNumber(maxStr, out rightIsNull);
            // 确定区间类型
            IntervalType type = GetIntervalType(leftBracket, leftIsNull, rightBracket, rightIsNull);
            //写入范围
            if (type != IntervalType.Invalid)
            {
                double trueMinValue = _variableModel.UnitsOfMeasure.ParseUnit((int)_variableModel.Variable.UnitsType, min.ToString());
                double trueMaxValue = _variableModel.UnitsOfMeasure.ParseUnit((int)_variableModel.Variable.UnitsType, max.ToString());
                _variableModel.Variable.SetValueRangeValues(trueMinValue, (int)type, trueMaxValue);
            }
                

        }
        /// <summary>
        /// 提取数字
        /// </summary>
        /// <param name="input">输入值</param>
        /// <param name="isNull">是否为空</param>
        /// <returns></returns>
        private double ExtractNumber(string input, out bool isNull)
        {
            isNull = false;
            if (string.IsNullOrWhiteSpace(input))
            {
                isNull = true;
                return 0;
            }
            // 提取数字部分（包括小数点和负号）
            var numMatch = Regex.Match(input.Trim(), @"[-+]?\d*\.?\d+");
            if (!numMatch.Success)
            {
                isNull = true;
                return 0;
            }
            return double.Parse(numMatch.Value);
        }

        /// <summary>
        /// 返回范围区间类型
        /// </summary>
        /// <param name="left">左区间</param>
        /// <param name="leftIsNull">左值是否为空</param>
        /// <param name="right">右区间</param>
        /// <param name="rightIsNull">右值是否为空</param>
        /// <returns></returns>
        private IntervalType GetIntervalType(char left, bool leftIsNull, char right, bool rightIsNull)
        {
            if (leftIsNull && rightIsNull) return IntervalType.Invalid;
            if (left == '(' && rightIsNull) return IntervalType.OpenInfinite;
            if (leftIsNull && right == ')') return IntervalType.InfiniteOpen;
            if (left == '[' && rightIsNull) return IntervalType.CloseInfinite;
            if (leftIsNull && right == ']') return IntervalType.InfiniteClose;
            if (left == '(' && right == ')') return IntervalType.OpenOpen;
            if (left == '(' && right == ']') return IntervalType.OpenClosed;
            if (left == '[' && right == ')') return IntervalType.ClosedOpen;
            if (left == '[' && right == ']') return IntervalType.ClosedClosed;
            return IntervalType.Invalid;
        }
        /// <summary>
        /// 写入变量范围
        /// </summary>
        private void WriteRange()
        {
            try
            {
                if (string.IsNullOrEmpty(_variableModel.Range))   ///范围限制设置为空
                    _variableModel.Variable.SetValueRangeValues(0, 0, 0);
                else if (_variableModel.Range.StartsWith("{")) //离散限制
                    AddVariableDiscreteLimit();
                else
                    AddVariableRangeLimit();
            }
            catch
            {
                throw new Exception("写入变量范围限制异常");
            }

        }


        /// <summary>
        /// 添加粘贴板上链接的变量
        /// </summary>
        /// <param name="linkedVariables"></param>
        private void AddLinkedVariableFromClipboard(HashSet<string> linkedVariables)
        {
            try
            {
                OccurrenceModel occurrenceModel = _variableModel.ParentNode.ParentNode as OccurrenceModel;
                var variableModels = occurrenceModel?.ChildNodes?
                              .SelectMany(vt => vt?.ChildNodes?.OfType<VariableModel>() ?? Enumerable.Empty<VariableModel>())
                              .ToList()
                    ?? new List<VariableModel>();
                foreach (var variableName in linkedVariables)
                {
                    if (variableModels?.Where((v) => variableName == v.VariableName).Count() < 1)//当前集合不包含新增变量名称
                    {
                        if (occurrenceModel.LinkedVariables.Contains(variableName)) continue;
                        string sourcePath;
                        bool hasCopied = _copyLinkedVariable.Invoke(variableName, out sourcePath);
                        if (hasCopied)
                        {
                            SolidEdgeFramework.variable linkedVariable = occurrenceModel.Variables.AddFromClipboard(variableName);
                            occurrenceModel.LinkedVariables.Add(variableName);
                            AddAttributeInfo(linkedVariable, "LinkVariableInfo", "VariableName", linkedVariable.DisplayName);
                            AddAttributeInfo(linkedVariable, "LinkVariableInfo", "SourcePath", sourcePath);
                        }
                    }

                }
            }
            catch
            {
                throw new Exception("粘贴变量异常");
            }
        }

        /// <summary>
        /// 添加attribute属性信息
        /// </summary>
        /// <param name="variable">变量对象包括variable和dim</param>
        /// <param name="attributeSetName">属性集合名称</param>
        /// <param name="attributeName">属性名称</param>
        /// <param name="attributeValue">属性值</param>
        private void AddAttributeInfo(dynamic variable, string attributeSetName, string attributeName, string attributeValue)
        {
            if (variable != null)
            {
                SolidEdgeFramework.AttributeSets attributeSets = variable.AttributeSets;
                if (variable.IsAttributeSetPresent[attributeSetName])
                {
                    SolidEdgeFramework.AttributeSet attributeSet = attributeSets.Item(attributeSetName);
                    SolidEdgeFramework.Attribute attribute = attributeSet.Item(attributeName);
                    if (attribute == null)
                    {
                        attribute = attributeSet.Add(attributeName, SolidEdgeFramework.AttributeTypeConstants.seStringUnicode);
                        attribute.Value = attributeValue;
                    }
                    else
                    {
                        if (string.IsNullOrEmpty(attributeValue))
                        {
                            attributeSets.Remove(attributeSetName);
                        }
                        else
                        {
                            attribute.Value = attributeValue;
                        }
                    }
                }
                else
                {
                    SolidEdgeFramework.AttributeSet attributeSet = attributeSets.Add(attributeSetName);
                    SolidEdgeFramework.Attribute attribute = attributeSet.Add(attributeName, SolidEdgeFramework.AttributeTypeConstants.seStringUnicode);
                    attribute.Value = attributeValue;
                }


            }

        }
    }
}
