using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SqlHelper.Models
{
    /// <summary>
    /// 数据库部件对象
    /// </summary>
   public class OccurrenceSqlModel :ObservableObject

    {
        private string occurrenceName;

        /// <summary>
        /// 部件ID
        /// </summary>
        public long ID { get; set; }

        /// <summary>
        /// 父部件ID
        /// </summary>
        public long? ParentID { get; set; }

        /// <summary>
        /// 子部件集合
        /// </summary>
        public ObservableCollection<OccurrenceSqlModel> Children { get; set; } = new ObservableCollection<OccurrenceSqlModel>();

        /// <summary>
        /// 变量集合
        /// </summary>
        public ObservableCollection<dynamic> Variables { get; set; } = new ObservableCollection<dynamic>();

        /// <summary>
        /// 图标
        /// </summary>
        public string ImageExtension { get; set; }
        ///// <summary>
        ///// 部件名称
        ///// </summary>
        public string OccurrenceName { get => occurrenceName; set { occurrenceName = value; OnPropertyChanged(); } }

        /// <summary>
        /// 公式 JSON（保存到数据库用）
        /// </summary>
        public string Equation { get; set; }

        /// <summary>
        /// 部件路径
        /// </summary>
        public string OccurrencePath { get; set; }
    }
}
