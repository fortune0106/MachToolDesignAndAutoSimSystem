using SqlHelper.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using AdvancedWpfTreeGrid;

namespace VariableEditordll.Models
{
    /// <summary>
    /// 复制链接变量
    /// </summary>
    /// <param name="linkedVariable">链接变量</param>
    /// <param name="sourcePath">源文件路径</param>
    /// <returns></returns>
    public delegate bool CopyLinkedVariable(string linkedVariable , out string sourcePath);
    /// <summary>
    /// 部件模型
    /// </summary>
    class OccurrenceModel : TreeGridNode, INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        private string name;
       
        /// <summary>
        /// 后缀图标
        /// </summary>
        public string ImageExtension { get; set; }
        /// <summary>
        /// 变量集合
        /// </summary>
        public SolidEdgeFramework.Variables Variables { get; set; }
        /// <summary>
        /// 模型文档
        /// </summary>
        public dynamic Document { get; set; }
        /// <summary>
        /// 复制链接回调
        /// </summary>
        public CopyLinkedVariable CopyLinkedVariableFromClipboard { get ; set ; }

        /// <summary>
        /// 外部链接变量集合
        /// </summary>
        public List<string> LinkedVariables { get; set; } = new List<string>();

        /// <summary>
        /// 部件对象
        /// </summary>
        public SolidEdgeAssembly.Occurrence Occurrence { get; set; }

        /// <summary>
        /// 顶层部件模型对象
        /// </summary>

        public OccurrenceModel TopOccurrenceModel { get; set; }

        /// <summary>
        /// 所有变量名称集合
        /// </summary>
        public List<string> AllVariableNames { get; set; }

        /// <summary>
        /// 规格规则集合
        /// </summary>
        public string SpecificationRule { get; set; }

        /// <summary>
        /// 是否为总装模型
        /// </summary>
        public bool IsTopAssembly { get; set; }
        /// <summary>
        /// 是否只读
        /// </summary>
        public bool IsReadOnly { get; } = true;
        /// <summary>
        /// 数据库对象模型
        /// </summary>
        public OccurrenceSqlModel SqlModel { get; set; }
        /// <summary>
        /// 是否存在数据表
        /// </summary>
        public bool ExistTable { get; set; }
        /// <summary>
        /// 数据表名称
        /// </summary>
        public string TableName { get; set; }
        /// <summary>
        /// 部件名称
        /// </summary>
        public string Name { get => name; set { name = value; 
                OnPropertyChanged(); } }
        /// <summary>
        /// 公式、范围只读
        /// </summary>
        public bool FormalAndRangeReadOnly { get; } = true;

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
       => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    }
}
