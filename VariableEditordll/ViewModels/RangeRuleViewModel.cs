using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using VariableEditordll.Models;
using VariableEditordll.Services;

namespace VariableEditordll.ViewModels
{
    /// <summary>
    /// 变量范围规则
    /// </summary>
    class RangeRuleViewModel : WindowViewModelBase
    {
        /// <summary>
        /// 服务接口
        /// </summary>
        private IRangeLimitAnalysisService _rangeLimitAnalysisService;
        private readonly IMessenger _messenger;

        private List<string> maxRangeLimits = new List<string>() { "大于等于", "大于", "无" };
        private List<string> minRangeLimits = new List<string>() { "小于等于", "小于", "无" };
        private string discreteValuesStr;
        private string range;
        private bool discreteValuesLimit = true;
        private string maxRangeLimit;
        private string minRangeLimit;
        private VariableModel variableModel;
        private string maxRangeValue;
        private string minRangeValue;
        /// <summary>
        /// 离散值字符
        /// </summary>
        public string DiscreteValuesStr { get => discreteValuesStr; set { discreteValuesStr = value; OnPropertyChanged(); } }
        /// <summary>
        /// 范围字符
        /// </summary>
        public string Range { get => range; set { range = value; OnPropertyChanged(); } }
        /// <summary>
        /// 是否为离散值限制
        /// </summary>
        public bool DiscreteValuesLimit { get => discreteValuesLimit; set { discreteValuesLimit = value; OnPropertyChanged(); } }
        /// <summary>
        /// 最大范围限制类型
        /// </summary>
        public string MaxRangeLimit { get => maxRangeLimit; set { maxRangeLimit = value; OnPropertyChanged(); } }
        /// <summary>
        /// 最小范围限制类型
        /// </summary>
        public string MinRangeLimit { get => minRangeLimit; set { minRangeLimit = value; OnPropertyChanged(); } }
        /// <summary>
        /// 最大限制值
        /// </summary>
        public string MaxRangeValue { get => maxRangeValue; set { maxRangeValue = value; OnPropertyChanged(); } }
        /// <summary>
        /// 最小限制值
        /// </summary>
        public string MinRangeValue { get => minRangeValue; set { minRangeValue = value; OnPropertyChanged(); } }
        /// <summary>
        /// 确定命令
        /// </summary>
        public RelayCommand ConfirmCommand { get; }
        /// <summary>
        /// 取消命令
        /// </summary>
        public RelayCommand CancelCommand { get; }
        /// <summary>
        /// 最大值限制类型集合
        /// </summary>
        public List<string> MaxRangeLimits { get => maxRangeLimits; set => maxRangeLimits = value; }
        /// <summary>
        /// 最小值限制类型集合
        /// </summary>
        public List<string> MinRangeLimits { get => minRangeLimits; set => minRangeLimits = value; }
        /// <summary>
        /// 变量对象
        /// </summary>
        internal VariableModel VariableModel { get => variableModel; set => variableModel = value; }

        public RangeRuleViewModel(IRangeLimitAnalysisService rangeLimitAnalysisService , IMessenger messenger)
        {
            _rangeLimitAnalysisService = rangeLimitAnalysisService;
            _messenger = messenger;
            ConfirmCommand = new RelayCommand(Confirm);
            CancelCommand = new RelayCommand(Cancel);
        }
        /// <summary>
        /// 取消设置
        /// </summary>
        public void Cancel()
        {
            _messenger.Send(new CloseWindowMessage(WindowId));
        }
        /// <summary>
        /// 确认值范围
        /// </summary>
        public void Confirm()
        {
            try
            {
                double value = double.Parse(VariableModel.Value);
                if (discreteValuesLimit) //离散值限制
                {
                    if (!string.IsNullOrEmpty(DiscreteValuesStr))
                    {
                        if (!_rangeLimitAnalysisService.AnalysisDiscreteLimit(DiscreteValuesStr, VariableModel.Unit))
                        {
                            MessageBox.Show($"语法错误", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                            return;
                        }
                        MatchCollection matches = Regex.Matches(DiscreteValuesStr, @"\d+\.\d+|\d+");
                        List<string> discrtetValues = new List<string>();
                        foreach (var matchValue in matches)
                        {
                            if (!discrtetValues.Contains(matchValue.ToString()))
                                discrtetValues.Add(matchValue.ToString());
                        }
                        if (discrtetValues.Count > 0)
                        {
                            string discreteRange = "{";
                            List<double> transformValues = new List<double>();
                            foreach (var discrtetValue in discrtetValues)
                            {
                                double doubleValue;
                                if (double.TryParse(discrtetValue, out doubleValue))
                                {
                                    transformValues.Add(doubleValue);
                                }
                            }
                            if (transformValues.Count > 0) //包含离散值
                            {
                                if (!transformValues.Contains(value))
                                    transformValues.Add(value);
                                transformValues.Sort();
                                foreach (var transformValue in transformValues)
                                {
                                    double trueValue = VariableModel.UnitsOfMeasure.ParseUnit((int)VariableModel.Variable.UnitsType, transformValue.ToString());
                                    string unitValue = VariableModel.UnitsOfMeasure.FormatUnit((int)VariableModel.Variable.UnitsType, trueValue);
                                    if (discreteRange == "{")
                                    {
                                        discreteRange += unitValue;
                                    }
                                    else
                                    {
                                        discreteRange += ";" + unitValue;
                                    }
                                }
                                discreteRange += "}";
                                VariableModel.Range = discreteRange;
                            }
                        }
                    }
                }
                else //最大最小值限制
                {
                    bool hasValue = false;
                    if (string.IsNullOrEmpty(MaxRangeLimit) || MaxRangeLimit == "无")  //最大值限制
                    {
                        range += "(";
                    }
                    else
                    {
                        switch (MaxRangeLimit)
                        {
                            case "大于等于":
                                range += "[";
                                break;
                            case "大于":
                                range += "(";
                                break;
                        }
                        double doubleValue;
                        if (double.TryParse(MaxRangeValue, out doubleValue))
                        {
                            if (doubleValue >= value)
                            {
                                range = "[";
                                doubleValue = value;
                            }
                            double trueValue = VariableModel.UnitsOfMeasure.ParseUnit((int)VariableModel.Variable.UnitsType, doubleValue.ToString());
                            string unitValue = VariableModel.UnitsOfMeasure.FormatUnit((int)VariableModel.Variable.UnitsType, trueValue);
                            range += unitValue;
                            hasValue = true;
                        }
                    }
                    range += ";";
                    if (string.IsNullOrEmpty(MinRangeLimit) || MinRangeLimit == "无") //最小值限制
                    {
                        range += ")";
                    }
                    else
                    {
                        double doubleValue;
                        if (double.TryParse(MinRangeValue, out doubleValue))
                        {
                            if (doubleValue <= value)
                            {
                                doubleValue = value;
                                MinRangeLimit = "小于等于";
                            }
                            double trueValue = VariableModel.UnitsOfMeasure.ParseUnit((int)VariableModel.Variable.UnitsType, doubleValue.ToString());
                            string unitValue = VariableModel.UnitsOfMeasure.FormatUnit((int)VariableModel.Variable.UnitsType, trueValue);
                            range += unitValue;
                            hasValue = true;
                        }
                        switch (MinRangeLimit)
                        {
                            case "小于等于":
                                range += "]";
                                break;
                            case "小于":
                                range += ")";
                                break;
                        }
                    }
                    if (hasValue)
                    {
                        VariableModel.Range = range;
                    }
                }
                _messenger.Send(new CloseWindowMessage(WindowId));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"变量范围限制错误:{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }
          
        }
    }
}
