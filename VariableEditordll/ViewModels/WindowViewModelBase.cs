using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace VariableEditordll.ViewModels
{
    /// <summary>
    /// viewModel基类
    /// </summary>
    class WindowViewModelBase : ObservableObject
    {
        /// <summary>
        /// 窗口唯一GUID
        /// </summary>
        public Guid WindowId { get; } = Guid.NewGuid();
    }
}
