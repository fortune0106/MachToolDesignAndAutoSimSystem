using System;
using System.IO;
using System.Windows;
using Microsoft.Win32;

namespace ReplacementOnly.Services
{
    public class FileService : IFileService
    {
        public string SelectFile(string filter, string title = null)
        {
            var dlg = new OpenFileDialog { Filter = filter, Title = title };
            return dlg.ShowDialog(GetActiveWindow()) == true ? dlg.FileName : null;
        }

        public string SaveFile(string filter, string title = null)
        {
            var dlg = new SaveFileDialog { Filter = filter, Title = title ?? "另存副本为" };
            return dlg.ShowDialog(GetActiveWindow()) == true ? dlg.FileName : null;
        }

        public string SelectFolder(string description = null)
        {
            var dlg = new System.Windows.Forms.FolderBrowserDialog
            {
                Description = description ?? "选择保存文件夹",
                ShowNewFolderButton = true
            };
            return dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK ? dlg.SelectedPath : null;
        }

        public bool ValidatePaths(string sourcePath, string targetPath, out string errorMessage)
        {
            errorMessage = null;

            if (!File.Exists(sourcePath))
            {
                errorMessage = "无效源文件";
                return false;
            }

            if (string.IsNullOrWhiteSpace(targetPath))
            {
                errorMessage = "请指定保存文件夹";
                return false;
            }

            string sourceDir = NormalizePath(Path.GetDirectoryName(sourcePath));
            string targetDir = NormalizePath(targetPath);

            if (sourceDir == targetDir)
            {
                errorMessage = "目标文件夹不能与源文件夹相同，请选择一个新的空文件夹以实现独立化。";
                return false;
            }

            return true;
        }

        public string NormalizePath(string path)
        {
            try { return Path.GetFullPath(path); }
            catch { return path; }
        }

        public bool IsFileInDirectory(string filePath, string directoryPath)
        {
            string normalizedFile = NormalizePath(filePath);
            string normalizedDir = NormalizePath(directoryPath);
            return normalizedFile.StartsWith(normalizedDir, StringComparison.OrdinalIgnoreCase);
        }

        public void CopyFileToDirectory(string sourceFile, string targetDirectory, out string newFilePath)
        {
            if (!Directory.Exists(targetDirectory))
                Directory.CreateDirectory(targetDirectory);

            string fileName = Path.GetFileName(sourceFile);
            newFilePath = Path.Combine(targetDirectory, fileName);
            
            File.Copy(sourceFile, newFilePath, true);
            
            try
            {
                File.SetAttributes(newFilePath, FileAttributes.Normal);
            }
            catch { }
        }

        private Window GetActiveWindow()
        {
            return Application.Current?.Windows.Count > 0 
                ? Application.Current.MainWindow 
                : null;
        }
    }
}
