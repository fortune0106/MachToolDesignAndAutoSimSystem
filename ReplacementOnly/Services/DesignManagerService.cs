using System;
using DesignManager;

namespace ReplacementOnly.Services
{
    public class DesignManagerService : IDesignManagerService
    {
        public void PackageAssembly(string sourceAssemblyPath, string targetDirectory)
        {
            DesignManager.Application dmApp = null;
            try
            {
                dmApp = new DesignManager.Application
                {
                    DisplayAlerts = 0,
                    Visible = 0
                };

                dmApp.OpenFileInDesignManager(sourceAssemblyPath);
                dmApp.SetActionForAllFiles(DesignManagerAction.SaveAsAllAction, targetDirectory);

                if (dmApp.PerformAction() != 0)
                    throw new Exception("Design Manager 打包失败");
            }
            finally
            {
                if (dmApp != null)
                {
                    try { dmApp.Quit(); }
                    catch { }
                }
            }
        }
    }
}
