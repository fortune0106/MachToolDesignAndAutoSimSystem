namespace ParametricGenerationServer.Services
{
    /// <summary>
    /// 配置文件接口
    /// </summary>
    public interface IConfigSettingService
    {
        /// <summary>
        /// 加载保存位置
        /// </summary>
        /// <param name="dirName">型号规格文件夹名称</param>
        /// <param name="requestType">请求类型（如 Simple）</param>
        /// <returns></returns>
        string LoadSavePath(string dirName, string requestType = null);

        /// <summary>
        /// 加载标准文件存放路径
        /// </summary>
        /// <returns></returns>
        string LoadStandardAssemblyPath();
    }
}