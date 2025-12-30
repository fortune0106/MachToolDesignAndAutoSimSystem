using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace ParametricGeneratorDll.Models
{
    /// <summary>
    /// 变量对象
    /// </summary>
    public class VariableModel :ObservableObject
    {
        
        private string variableValue;
      
        private string editResult;
        /// <summary>
        /// 变量名称
        /// </summary>
        public string VariableName { get; set; }
        /// <summary>
        /// 变量值
        /// </summary>

        public string VariableValue { get => variableValue; set {
                double newValue;
                if(!double.TryParse(value ,out newValue))
                {
                    MessageBox.Show($"请输入正确的数字格式", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                variableValue = value;
                
                OnPropertyChanged(); } }
        /// <summary>
        /// 编辑结果
        /// </summary>
        public string EditResult { get => editResult; set { editResult = value; OnPropertyChanged(); } }
    }
}
