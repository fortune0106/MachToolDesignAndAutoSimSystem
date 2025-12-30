using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ParametricGeneratorDll.Models
{
    /// <summary>
    /// 数据库对象信息
    /// </summary>
    public class DatabaseInfo
    {
        /// <summary>
        /// 类型
        /// </summary>
        public string Type { get; set; }
        /// <summary>
        /// 规格集合
        /// </summary>

        public ObservableCollection<string> Specifications { get; set; } = new ObservableCollection<string>();
    }
}
