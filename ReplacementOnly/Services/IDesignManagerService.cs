namespace ReplacementOnly.Services
{
    public interface IDesignManagerService
    {
        void PackageAssembly(string sourceAssemblyPath, string targetDirectory);
    }
}
