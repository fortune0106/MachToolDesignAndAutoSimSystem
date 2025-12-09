using CommunityToolkit.Mvvm.Messaging;
using System.Windows;

namespace VariableEditor.Services
{
    /// <summary>
    /// 消息注册接口
    /// </summary>
   public interface IRegisterMessageService
    {
        /// <summary>
        /// 注册关闭窗口信息接口
        /// </summary>
        /// <param name="closeWindow"></param>
        void ResigterCloseWindowMessage(Window closeWindow);
    }
}