namespace ReplacementOnly.Services
{
    public interface IFileService
    {
        string SelectFile(string filter, string title = null);
        string SaveFile(string filter, string title = null);
        string SelectFolder(string description = null);
        bool ValidatePaths(string sourcePath, string targetPath, out string errorMessage);
        string NormalizePath(string path);
        bool IsFileInDirectory(string filePath, string directoryPath);
        void CopyFileToDirectory(string sourceFile, string targetDirectory, out string newFilePath);
    }
}
