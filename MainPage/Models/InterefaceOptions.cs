using MainPage.Services;
using MainPage.ViewModels;

namespace MainPage.Models
{
    /// <summary>
    /// 接口选项模型
    /// 用于界面复选框绑定
    /// </summary>
    public class InterfaceOption : ViewModelBase
    {
        private string _name;
        private bool _isSelected;

        /// <summary>
        /// 接口名称
        /// </summary>
        public string Name
        {
            get => _name;
            set => SetProperty(ref _name, value);
        }

        /// <summary>
        /// 是否选中
        /// </summary>
        public bool IsSelected
        {
            get => _isSelected;
            set => SetProperty(ref _isSelected, value);
        }
    }
}
