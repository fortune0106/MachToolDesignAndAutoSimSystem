namespace SqlHelper.Services
{
    /// <summary>
    /// 数据库设置接口
    /// </summary>
  public  interface ISqlSettingService
    {
        /// <summary>
        /// 加载数据库设置
        /// </summary>
        /// <param name="serverPath">服务器地址</param>
        /// <param name="port">端口</param>
        /// <param name="database">数据库名称</param>
        /// <param name="userName">用户名</param>
        /// <param name="password">密码</param>
        void LoadSqlSetting(out string serverPath, out string port, out string database, out string userName, out string password);
        /// <summary>
        /// 保存数据库设置
        /// </summary>
        /// <param name="serverPath">服务器地址</param>
        /// <param name="port">端口</param>
        /// <param name="database">数据库名称</param>
        /// <param name="userName">用户名</param>
        /// <param name="password">密码</param>
        void SaveSqlSetting(string serverPath, string port, string database, string userName, string password);
      

     
    }
}