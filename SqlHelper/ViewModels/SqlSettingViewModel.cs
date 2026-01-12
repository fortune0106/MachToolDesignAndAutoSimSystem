using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SqlHelper.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace SqlHelper.ViewModels
{
  public  class SqlSettingViewModel : ObservableObject
    {
        private ISqlSettingService _sqlSettingService;
        private IDatabase _mysqlDatabase;

        private string serverPath;
        private string port;
        private string database;
        private string userName;
        private string password;

        /// <summary>
        /// 服务器路径
        /// </summary>
        public string ServerPath { get => serverPath; set { serverPath = value; OnPropertyChanged(); } }
        /// <summary>
        /// 端口
        /// </summary>
        public string Port { get => port; set { port = value; OnPropertyChanged(); } }
        /// <summary>
        /// 数据库名称
        /// </summary>
        public string Database
        {
            get => database; set
            {
                database = value;
                OnPropertyChanged();
            }
        }
        /// <summary>
        /// 用户名
        /// </summary>
        public string UserName
        {
            get => userName; set
            {
                userName = value;
                OnPropertyChanged();
            }
        }
        /// <summary>
        /// 密码
        /// </summary>
        public string Password
        {
            get => password; set
            {
                password = value;
                OnPropertyChanged();
            }
        }
        public RelayCommand SqlConnectTestCommand { get; }
        // ISqlSettingService IDatabase app 依赖注入
        public SqlSettingViewModel(ISqlSettingService sqlSettingService,IDatabase mysqlDatabase)
        {
            SqlConnectTestCommand = new RelayCommand(SqlConnectTest);
            this._sqlSettingService = sqlSettingService;
            _mysqlDatabase = mysqlDatabase;
            string server, port, database, userName, password;
            _sqlSettingService.LoadSqlSetting(out server, out port, out database, out userName, out password);
            ServerPath = server;
            Port = port;
            Database = database;
            UserName = userName;
            Password = password;
        }
        /// <summary>
        /// 数据库测试连接
        /// </summary>
        public void SqlConnectTest()
        {
            try
            {
                string result;
                // 构建连接字符串
                string connString = $"server={serverPath};port={port};database={database};" +
                    $"user={userName};password={password};";
                bool success = _mysqlDatabase.SqlConnectCheck(connString, out result);
                if (success)
                {
                    MessageBox.Show(result, "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    _sqlSettingService.SaveSqlSetting(ServerPath, Port, Database, UserName, Password);
                    DbConfig.ConnectionString = $"Server={ServerPath};Port={port};Database={database};" +
               $"User={userName};Password={password};";
                }
                else
                {
                    MessageBox.Show(result, "提示", MessageBoxButton.OK, MessageBoxImage.Error);
                }

            }
            catch (Exception ex)
            {
                MessageBox.Show($"测试错误+{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }
           
        }
    }
}
