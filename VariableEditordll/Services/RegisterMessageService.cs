using CommunityToolkit.Mvvm.Messaging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using VariableEditordll.ViewModels;

namespace VariableEditordll.Services
{
    /// <summary>
    /// 消息注册服务
    /// </summary>
    class RegisterMessageService : IRegisterMessageService
    {
        /// <summary>
        /// 消息接口
        /// </summary>
        private readonly IMessenger _messenger;
        public RegisterMessageService(IMessenger messenger)
        {
            _messenger = messenger;
        }
        public void ResigterCloseWindowMessage( Window closeWindow)
        {
            try
            {
                _messenger.Register<CloseWindowMessage>(closeWindow, (recipient, message) =>
                {

                    var vm = closeWindow.DataContext as WindowViewModelBase;
                    if (vm != null)
                    {
                        if (message.WindowId == vm.WindowId)
                            closeWindow.Close();

                    }
                });
            }
            catch
            {

            }
        }

        
    }
}
