namespace ParametricGeneratorDll.Services
{
    /// <summary>
    /// 配置设置接口
    /// </summary>
    public interface IConfigSettingService
    {
        /// <summary>
        /// 加载服务器路径
        /// </summary>
        string LoadServerPath();
        /// <summary>
        /// 保存服务器路径
        /// </summary>
        /// <param name="serverPath"></param>
        void SaveServerPath(string serverPath);
    }
}