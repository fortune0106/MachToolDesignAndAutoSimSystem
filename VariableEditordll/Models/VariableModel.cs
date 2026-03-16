using Newtonsoft.Json;
using SolidEdgeFramework;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using AdvancedWpfTreeGrid;


namespace VariableEditordll.Models
{
    [JsonObject(MemberSerialization.OptIn)]
    /// <summary>
    /// 变量对象
    /// </summary>
    public class VariableModel : TreeGridNode, INotifyPropertyChanged
    {

        private string variableName;
        private string value;
        private string type;
        private string displayName;
        private string formula;
        private string range;
        private bool isReadOnly;
        private string note;
        private string unit;
        private bool formalAndRangeReadOnly;
        public event PropertyChangedEventHandler PropertyChanged;
        private CopyLinkedVariable copyLinkedVariableFromClipboard;
        private bool isKeyVariable;
        private bool isEdited;
        private bool isLoading;
        private string resultImage = @"..\Res\正确.ico";
        private string result;
        private string comment;


        /// <summary>
        /// 变量显示名称是否有效
        /// </summary>
        public bool VariableDisplayNameValid { get; set; }
        /// <summary>
        /// 变量类型
        /// </summary>

        public string VariableType { get; set; }

        /// <summary>
        /// 变量名称
        /// </summary>

        public string VariableName { get => variableName; set { variableName = value; OnPropertyChanged(); } }
        /// <summary>
        /// 值编辑开关
        /// </summary>
        public bool CanEditValue { get; set; } = false;

        /// <summary>
        /// 显示名称
        /// </summary>
        [JsonProperty]
        public string DisplayName
        {
            get => displayName; set
            {
                string oldValue = displayName;
                displayName = value;
                if (Variable.DisplayName != displayName && !IsLoading)
                {
                    Regex regex = new Regex(@"^[a-zA-Z\u4e00-\u9fa5][a-zA-Z0-9_\u4e00-\u9fa5]*$");//Regex regex = new Regex(@"a-zA-Z\u4e00-\u9fa5][a-zA-Z0-9_\u4e00-\u9fa5]*$");
                    bool isValid = regex.IsMatch(displayName);
                    if (isValid)
                    {
                        OccurrenceModel occurrenceModel = this.ParentNode.ParentNode as OccurrenceModel;
                        var allNames = occurrenceModel.TopOccurrenceModel.AllVariableNames;
                        if (!allNames.Any(x => x.Equals(displayName, StringComparison.OrdinalIgnoreCase)))
                        {
                            string oldName = Variable.DisplayName;
                            try
                            {
                                if (GetOccurrenceIsReadonly(occurrenceModel))
                                    return;
                                if (Variable is SolidEdgeFrameworkSupport.Dimension)
                                    Variable.VariableTableName = displayName;
                                else
                                    Variable.Name = displayName;
                            }
                            catch
                            {
                                displayName = oldValue;
                                return;
                            }
                            allNames.Add(displayName);
                            if (allNames.Contains(oldValue))
                                allNames.Remove(oldValue);
                            VariableName = displayName;
                            VariableDisplayNameValid = true;
                        }
                        else
                        {
                            MessageBox.Show($"变量命名称已存在，请重新命名。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                            displayName = oldValue;
                        }
                    }
                    else
                    {
                        MessageBox.Show($"变量命名不符合规则，请以字母或汉字开头，且应只包含字母、汉字、数字和下划线。不能使用标点符号。", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
                        displayName = oldValue;
                    }
                }
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// 变量值
        /// </summary>
        [JsonProperty]
        public string Value
        {
            get => value; set
            {

                if (!CanEditValue)
                {
                    if (double.TryParse(value, out double newValue))
                    {
                        if (!IsReadOnly && !formalAndRangeReadOnly && !IsLoading)
                        {
                          
                            if (double.TryParse(this.value, out double oldValue))
                            {
                                double tempValue = double.NaN;
                                try
                                {
                                    tempValue = Variable.Value;
                                    if (oldValue != newValue)
                                    {
                                        OccurrenceModel occurrenceModel = this.ParentNode.ParentNode as OccurrenceModel;
                                        if (GetOccurrenceIsReadonly(occurrenceModel))
                                            return;
                                        dynamic unitValue = UnitsOfMeasure.ParseUnit((int)Variable.UnitsType, value);
                                        Variable.Value = unitValue;
                                        if (Variable.Value != unitValue)
                                        {
                                            MessageBox.Show($"修改错误", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                                            string trueValue= UnitsOfMeasure.FormatUnit((int)Variable.UnitsType, Variable.Value);
                                            string[] valueInfos = trueValue.Split(' ');
                                            if (valueInfos.Length > 0)
                                                this.value = valueInfos[0];
                                            return;

                                        }
                                        if (occurrenceModel.IsTopAssembly)
                                            occurrenceModel.Document.UpdateAll();
                                        else
                                            occurrenceModel.TopOccurrenceModel.Document.UpdateAll();
                                    }
                                }
                                catch (Exception ex)
                                {
                                    if (!double.IsNaN(tempValue))
                                        Variable.Value = tempValue;
                                    MessageBox.Show($"{ ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                                    return;
                                }

                            }
                        }
                    }
                    else
                    {
                        MessageBox.Show($"请输入正确的数字类型", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                        return;
                    }
                }
                this.value = value;
                OnPropertyChanged();
            }
        }
        /// <summary>
        /// 变量类型
        /// </summary>

        public string Type { get => type; set => type = value; }

        /// <summary>
        /// 公式
        /// </summary>

        public string Formula
        {
            get => formula; set
            {
                if (formula != value && !IsLoading)
                {
                    isEdited = true;
                    Result = "";
                    ResultImage = "";
                }
                formula = value;
                if (string.IsNullOrEmpty(Variable.Formula) || string.IsNullOrWhiteSpace(Variable.Formula))
                    IsReadOnly = false;
                else
                    IsReadOnly = true;
                OnPropertyChanged();
            }
        }
        /// <summary>
        /// 是否只读
        /// </summary>

        public bool IsReadOnly { get => isReadOnly; set { isReadOnly = value; OnPropertyChanged(); } }
        /// <summary>
        /// 注释
        /// </summary>

        public string Note { get => note; set => note = value; }
        /// <summary>
        /// 单位
        /// </summary>

        public string Unit { get => unit; set => unit = value; }
        /// <summary>
        /// 范围
        /// </summary>

        public string Range
        {
            get => range; set
            {
                if (range != value && !IsLoading)
                {
                    isEdited = true;
                    Result = "";
                    ResultImage = "";
                }
                range = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// 范围离散类型
        /// </summary>

        public RangeLimitType LimitType { get; set; }

        /// <summary>
        /// 公式和范围是否只读
        /// </summary>

        public bool FormalAndRangeReadOnly { get => formalAndRangeReadOnly; set { formalAndRangeReadOnly = value; OnPropertyChanged(); } }

        /// <summary>
        /// 模型文档
        /// </summary>

        public SolidEdgeDocument Document { get; set; }
        /// <summary>
        /// 测量单位
        /// </summary>

        public UnitsOfMeasure UnitsOfMeasure { get; set; }
        /// <summary>
        /// 软件变量
        /// </summary>

        public dynamic Variable { get; set; }
        /// <summary>
        /// 是否为关键变量
        /// </summary>

        public bool IsKeyVariable
        {
            get => isKeyVariable; set
            {
                if (value && !IsLoading)
                {
                    if (IsReadOnly)
                    {
                        MessageBox.Show($"该变量为只读", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    if (string.IsNullOrEmpty(displayName))
                    {
                        MessageBox.Show($"请先设置变量名称", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    OccurrenceModel occurrenceModel = this.ParentNode.ParentNode as OccurrenceModel;
                    if (!occurrenceModel.SqlModel.Variables.Contains(this)) occurrenceModel.SqlModel.Variables.Add(this);

                }
                else if (!value && !IsLoading)
                {
                    OccurrenceModel occurrenceModel = this.ParentNode.ParentNode as OccurrenceModel;
                    if (occurrenceModel.SqlModel.Variables.Contains(this)) occurrenceModel.SqlModel.Variables.Remove(this);
                }
                isKeyVariable = value;
                OnPropertyChanged();
            }
        }
        /// <summary>
        /// 复制链接变量方法
        /// </summary>
        public CopyLinkedVariable CopyLinkedVariableFromClipboard { get => copyLinkedVariableFromClipboard; set => copyLinkedVariableFromClipboard = value; }


        /// <summary>
        /// 变量是否被编辑
        /// </summary>
        public bool IsEdited { get => isEdited; set { isEdited = value; OnPropertyChanged(); } }
        /// <summary>
        /// 变量是否加载完成
        /// </summary>
        public bool IsLoading { get => isLoading; set => isLoading = value; }
        /// <summary>
        /// 写入结果图片
        /// </summary>
        public string ResultImage { get => resultImage; set { resultImage = value; OnPropertyChanged(); } }
        /// <summary>
        /// 写入结果
        /// </summary>
        public string Result { get => result; set { result = value; OnPropertyChanged(); } }
        /// <summary>
        /// 注释
        /// </summary>
        public string Comment
        {
            get => comment; set
            {
                if (comment != value && !IsLoading)
                {
                    isEdited = true;
                    Result = "";
                    ResultImage = "";
                }
                comment = value; OnPropertyChanged();
            }
        }

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
       => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

        private bool GetOccurrenceIsReadonly(OccurrenceModel occurrenceModel)
        {

            if (!occurrenceModel.IsTopAssembly)
            {
                try
                {
                    occurrenceModel.Occurrence.MakeWritable();
                }
                catch
                {
                    MessageBox.Show($"该部件为只读模型，无法修改", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return true;
                }

            }
            return false;
        }
    }
}
