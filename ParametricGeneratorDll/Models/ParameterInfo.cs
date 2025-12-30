using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace ParametricGeneratorDll.Models
{
    //参数信息类
    public class ParameterInfo : ObservableObject
    {
      
        /// <summary>
        /// 部件ID
        /// </summary>
        public long? ID { get; set; }

        /// <summary>
        /// 父部件ID
        /// </summary>
        public long? ParentID { get; set; }

        /// <summary>
        /// 部件名称
        /// </summary>
        public string OccurrenceName { get; set; }


        /// <summary>
        /// 部件的相对路径
        /// </summary>
        public string OccurrencePath { get; set; }

        /// <summary>
        /// 变量对象
        /// </summary>
        public VariableModel VariableModel { get; set; }

    }
}
