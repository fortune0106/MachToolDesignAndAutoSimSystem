using System;
using System.IO;
using System.Text;
using System.Windows.Controls;
using Microsoft.Win32;
using Newtonsoft.Json;
using MainPage.Models;
using MainPage.Views;

namespace MainPage.Services
{
    public class ProjectService
    {
        // 保存项目
        public static bool SaveProject(Page page, string filePath = null)
        {
            try
            {
                ProjectData projectData = null;
                string filter = "";
                string defaultExt = "";

                // 根据页面类型确定保存格式
                if (page is NewMTFDPage mtfdPage)
                {
                    projectData = new ProjectData
                    {
                        ProjectType = ProjectType.MTFD,
                        Name = Path.GetFileNameWithoutExtension(filePath ?? "未命名"),
                        CreatedTime = DateTime.Now,
                        LastModifiedTime = DateTime.Now,
                        Data = mtfdPage.ProjectData
                    };
                    filter = "机床正向设计项目 (*.mtfd)|*.mtfd";
                    defaultExt = ".mtfd";
                    filePath = filePath ?? mtfdPage.FilePath;
                }
                else if (page is NewAIPage aiPage)
                {
                    projectData = new ProjectData
                    {
                        ProjectType = ProjectType.AIInference,
                        Name = Path.GetFileNameWithoutExtension(filePath ?? "未命名"),
                        CreatedTime = DateTime.Now,
                        LastModifiedTime = DateTime.Now,
                        Data = aiPage.ProjectData
                    };
                    filter = "AI推理项目 (*.aiinf)|*.aiinf";
                    defaultExt = ".aiinf";
                    filePath = filePath ?? aiPage.FilePath;
                }
                else if (page is NewModelingPage modelingPage)
                {
                    projectData = new ProjectData
                    {
                        ProjectType = ProjectType.Modeling,
                        Name = Path.GetFileNameWithoutExtension(filePath ?? "未命名"),
                        CreatedTime = DateTime.Now,
                        LastModifiedTime = DateTime.Now,
                        Data = modelingPage.ProjectData
                    };
                    filter = "结构建模项目 (*.modeling)|*.modeling";
                    defaultExt = ".modeling";
                    filePath = filePath ?? modelingPage.FilePath;
                }
                else if (page is NewCAEPage caePage)
                {
                    projectData = new ProjectData
                    {
                        ProjectType = ProjectType.CAE,
                        Name = Path.GetFileNameWithoutExtension(filePath ?? "未命名"),
                        CreatedTime = DateTime.Now,
                        LastModifiedTime = DateTime.Now,
                        Data = caePage.ProjectData
                    };
                    filter = "静动热仿真项目 (*.cae)|*.cae";
                    defaultExt = ".cae";
                    filePath = filePath ?? caePage.FilePath;
                }
                else if (page is NewMBDPage mbdPage)
                {
                    projectData = new ProjectData
                    {
                        ProjectType = ProjectType.MBD,
                        Name = Path.GetFileNameWithoutExtension(filePath ?? "未命名"),
                        CreatedTime = DateTime.Now,
                        LastModifiedTime = DateTime.Now,
                        Data = mbdPage.ProjectData
                    };
                    filter = "多体动力学仿真项目 (*.mbd)|*.mbd";
                    defaultExt = ".mbd";
                    filePath = filePath ?? mbdPage.FilePath;
                }
                //else if (page is NewAccuracyPage accPage)
                //{
                //    projectData = new ProjectData
                //    {
                //        ProjectType = ProjectType.Accuracy,
                //        Name = Path.GetFileNameWithoutExtension(filePath ?? "未命名"),
                //        CreatedTime = DateTime.Now,
                //        LastModifiedTime = DateTime.Now,
                //        Data = accPage.ProjectData
                //    };
                //    filter = "精度分配项目 (*.acc)|*.acc";
                //    defaultExt = ".acc";
                //    filePath = filePath ?? accPage.FilePath;
                //}

                // 如果没有文件路径，弹出保存对话框
                if (string.IsNullOrEmpty(filePath))
                {
                    var dialog = new SaveFileDialog
                    {
                        Filter = filter,
                        DefaultExt = defaultExt,
                        FileName = projectData.Name
                    };

                    if (dialog.ShowDialog() != true)
                        return false;

                    filePath = dialog.FileName;
                }

                // 序列化为JSON并保存
                var json = JsonConvert.SerializeObject(projectData, Formatting.Indented);
                File.WriteAllText(filePath, json, Encoding.UTF8);

                // 更新页面的FilePath属性
                if (page is NewMTFDPage mtfd)
                    mtfd.FilePath = filePath;
                else if (page is NewAIPage ai)
                    ai.FilePath = filePath;
                else if (page is NewModelingPage modeling)
                    modeling.FilePath = filePath;
                else if (page is NewCAEPage cae)
                    cae.FilePath = filePath;
                else if (page is NewMBDPage mbd)
                    mbd.FilePath = filePath;
                //else if (page is NewAccuracyPage acc)
                //    acc.FilePath = filePath;

                // 添加到最近项目列表
                RecentProjectsService.AddRecentProject(filePath, projectData.ProjectType);

                return true;
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"保存失败: {ex.Message}", "错误", 
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                return false;
            }
        }

        // 另存为
        public static bool SaveAsProject(Page page)
        {
            return SaveProject(page, null); // 强制弹出对话框
        }

        // 打开项目（返回项目类型和文件路径）
        public static (ProjectType? projectType, string filePath, ProjectData data) OpenProject()
        {
            try
            {
                var dialog = new OpenFileDialog
                {
                    Filter = "所有项目文件|*.mtfd;*.aiinf;*.modeling;*.cae;*.mbd;*.acc|" +
                             "机床正向设计项目 (*.mtfd)|*.mtfd|" +
                             "AI推理项目 (*.aiinf)|*.aiinf|" +
                             "结构建模项目 (*.modeling)|*.modeling|" +
                             "静动热仿真项目 (*.cae)|*.cae|" +
                             "多体动力学仿真项目 (*.mbd)|*.mbd|" +
                             "精度分配项目 (*.acc)|*.acc"
                };

                if (dialog.ShowDialog() != true)
                    return (null, null, null);

                var filePath = dialog.FileName;
                var json = File.ReadAllText(filePath, Encoding.UTF8);
                var projectData = JsonConvert.DeserializeObject<ProjectData>(json);

                // 添加到最近项目列表
                RecentProjectsService.AddRecentProject(filePath, projectData.ProjectType);

                return (projectData.ProjectType, filePath, projectData);
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"打开失败: {ex.Message}", "错误",
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                return (null, null, null);
            }
        }

        // 加载项目数据到页面
        public static void LoadProjectDataToPage(Page page, ProjectData projectData)
        {
            try
            {
                if (page is NewMTFDPage mtfdPage && projectData.Data != null)
                {
                    var data = JsonConvert.DeserializeObject<MTFDProjectData>(projectData.Data.ToString());
                    mtfdPage.ProjectData = data;
                }
                else if (page is NewAIPage aiPage && projectData.Data != null)
                {
                    var data = JsonConvert.DeserializeObject<AIInferenceProjectData>(projectData.Data.ToString());
                    aiPage.ProjectData = data;
                }
                else if (page is NewModelingPage modelingPage && projectData.Data != null)
                {
                    var data = JsonConvert.DeserializeObject<ModelingProjectData>(projectData.Data.ToString());
                    modelingPage.ProjectData = data;
                }
                else if (page is NewCAEPage caePage && projectData.Data != null)
                {
                    var data = JsonConvert.DeserializeObject<CAEProjectData>(projectData.Data.ToString());
                    caePage.ProjectData = data;
                }
                else if (page is NewMBDPage mbdPage && projectData.Data != null)
                {
                    var data = JsonConvert.DeserializeObject<MBDProjectData>(projectData.Data.ToString());
                    mbdPage.ProjectData = data;
                }
                //else if (page is NewAccuracyPage accPage && projectData.Data != null)
                //{
                //    var data = JsonConvert.DeserializeObject<AccuracyProjectData>(projectData.Data.ToString());
                //    accPage.ProjectData = data;
                //}
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"加载数据失败: {ex.Message}", "错误",
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }
        }
    }
}
