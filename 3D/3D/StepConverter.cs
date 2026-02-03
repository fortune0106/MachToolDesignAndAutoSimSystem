using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using SolidEdgeFramework;
using SolidEdgeAssembly;

namespace MachToolDesign.Viewer3D
{
    /// <summary>
    /// STEP 文件转换器 - 将 STEP 文件转换为 Solid Edge Assembly 文件
    /// </summary>
    public class StepConverter
    {
        /// <summary>
        /// 将 STEP 文件转换为 Assembly 文件，并返回所有生成的临时文件
        /// </summary>
        /// <param name="stepFilePath">STEP 文件的完整路径</param>
        /// <param name="errorMessage">如果转换失败，返回错误信息</param>
        /// <returns>转换后的所有临时文件列表（包括.asm和.par），失败返回 null</returns>
        public static List<string> ConvertToAsm(string stepFilePath, out string errorMessage)
        {
            SolidEdgeFramework.Application application = null;
            SolidEdgeFramework.Documents documents = null;
            SolidEdgeAssembly.AssemblyDocument asmDoc = null;

            try
            {
                // 记录STEP文件所在目录转换前的文件
                string stepDir = System.IO.Path.GetDirectoryName(stepFilePath);
                var filesBefore = new HashSet<string>(System.IO.Directory.GetFiles(stepDir));

                // 尝试连接到已运行的 Solid Edge 实例
                try
                {
                    application = (SolidEdgeFramework.Application)Marshal.GetActiveObject("SolidEdge.Application");
                }
                catch
                {
                    // 如果没有运行,创建新实例
                    application = (SolidEdgeFramework.Application)Activator.CreateInstance(Type.GetTypeFromProgID("SolidEdge.Application"));
                    application.Visible = false;
                }

                // 创建临时输出文件路径
                string tempDir = System.IO.Path.GetTempPath();
                string tempFileName = "SEPreview_" + Guid.NewGuid().ToString("N") + ".asm";
                string tempAsmPath = System.IO.Path.Combine(tempDir, tempFileName);

                // 打开 STEP 文件并另存为 .asm
                documents = application.Documents;
                asmDoc = (SolidEdgeAssembly.AssemblyDocument)documents.Open(stepFilePath);
                asmDoc.SaveAs(tempAsmPath);
                asmDoc.Close(false);

                // 记录转换后的文件，找出新增的文件
                var filesAfter = new HashSet<string>(System.IO.Directory.GetFiles(stepDir));
                var newFiles = filesAfter.Except(filesBefore).ToList();

                // 添加系统临时目录的主装配文件
                newFiles.Add(tempAsmPath);

                errorMessage = string.Empty;
                return newFiles;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                return null;
            }
            finally
            {
                // 清理 COM 对象
                if (asmDoc != null)
                {
                    try { asmDoc.Close(false); } catch { }
                    Marshal.ReleaseComObject(asmDoc);
                }
                if (documents != null) Marshal.ReleaseComObject(documents);
                if (application != null) Marshal.ReleaseComObject(application);
            }
        }

        /// <summary>
        /// 检查文件是否为 STEP 格式
        /// </summary>
        public static bool IsStepFile(string filePath)
        {
            string ext = System.IO.Path.GetExtension(filePath).ToLower();
            return ext == ".stp" || ext == ".step";
        }
    }
}
