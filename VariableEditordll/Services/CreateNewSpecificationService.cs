using SqlHelper.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using VariableEditordll.Models;
using AdvancedWpfTreeGrid;

namespace VariableEditordll.Services
{

    /// <summary>
    /// 新建规格服务
    /// </summary>
    class CreateNewSpecificationService : ICreateNewSpecificationService
    {
        /// <summary>
        /// 加载变量接口
        /// </summary>
        ILoadVariableListService _loadVariableListService;
        public CreateNewSpecificationService(ILoadVariableListService loadVariableListService)
        {
            _loadVariableListService = loadVariableListService;
        }

   

        public string CreateNewSpecification( string topDocumentFileName, string newTopDocumentName)
        {

            DesignManager.Application dmApplication = null;
            try
            {
                dmApplication = new DesignManager.Application(); 
                dmApplication.DisplayAlerts =0;
                dmApplication.Visible =0;
                DesignManager.Document document = dmApplication.OpenFileInDesignManager(topDocumentFileName);
                string savePath = GetIncrementedFolderPath( Path.Combine(Path.GetDirectoryName(topDocumentFileName), Path.GetFileNameWithoutExtension(newTopDocumentName)));
                dmApplication.SetActionForAllFiles(DesignManager.DesignManagerAction.SaveAsAllAction, savePath);
                if (dmApplication.PerformAction() == 0)
                {
                    document.Close();
                    string oldTopDocumentFileName = Path.Combine(savePath, Path.GetFileName(topDocumentFileName));
                    string newTopDocumentFileName = Path.Combine(savePath, newTopDocumentName);
                    dmApplication.OpenFileInDesignManager(oldTopDocumentFileName);
                    object[] inputFileNames = new object[1] { oldTopDocumentFileName };
                    object[] inputActions = new object[1] { DesignManager.DesignManagerAction.RenameAction };
                    object[] listOfNewFileNames = new object[1] { newTopDocumentFileName };
                    dmApplication.SetAction(1, inputFileNames, inputActions, listOfNewFileNames);
                    if (dmApplication.PerformAction() == 0)
                    {
                        if (File.Exists(newTopDocumentFileName))
                            return newTopDocumentFileName;
                    }
                }

            }
            catch (Exception ex)
            {

            }
            finally
            {
                if (dmApplication != null) dmApplication.Quit();
            }
            return "";
        }

        /// <summary>
        /// 获取保存路径
        /// </summary>
        /// <param name="basePath">基础路径</param>
        /// <returns></returns>
        private string GetIncrementedFolderPath(string basePath)
        {
            if (!Directory.Exists(basePath)) return basePath;
            int counter = 1;
            string newPath;
            do
            {
                newPath = $"{basePath}_{counter}";
                counter++;
            } while (Directory.Exists(newPath));
            return newPath;
        }

        


    }
}
