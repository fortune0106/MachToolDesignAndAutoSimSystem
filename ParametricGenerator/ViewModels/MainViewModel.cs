using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using ParametricGenerator.Models;
using ParametricGenerator.Views;
using SqlHelper.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace ParametricGenerator.ViewModels
{
    class MainViewModel : ObservableObject
    {
        /// <summary>
        /// 服务接口
        /// </summary>
        private ISqlSettingService _sqlSettingService;
        private IServiceProvider _serviceProvider;
        private IDatabase _database;

      
        private ObservableCollection<DatabaseInfo> databaseInfos;
        private DatabaseInfo selectedDatabaseInfo;
        private string selectedSpecification;

        /// <summary>
        /// 刷新命令
        /// </summary>
        public RelayCommand RefreshCommand { get; }
        /// <summary>
        /// 数据库设置命令
        /// </summary>
        public RelayCommand<Window> SqlSettingCommand { get; }
        /// <summary>
        /// 模型生成命令
        /// </summary>
        public RelayCommand<Window> CreateAssemblyCommand { get; }
        /// <summary>
        /// 查询出的数据库信息集合
        /// </summary>
        public ObservableCollection<DatabaseInfo> DatabaseInfos
        {
            get => databaseInfos; set
            {
                databaseInfos = value;

                OnPropertyChanged();
            }
        }

        /// <summary>
        /// 选中的数据库对象
        /// </summary>
        public DatabaseInfo SelectedDatabaseInfo
        {
            get => selectedDatabaseInfo; set
            {
                selectedDatabaseInfo = value;
                if ( selectedDatabaseInfo?.Specifications.Count > 0)
                    SelectedSpecification = selectedDatabaseInfo.Specifications[0];
                OnPropertyChanged();
            }
        }
        /// <summary>
        /// 选中的规格
        /// </summary>
        public string SelectedSpecification { get => selectedSpecification; set { selectedSpecification = value; OnPropertyChanged(); } }

        public MainViewModel(IServiceProvider serviceProvider, IDatabase database, ISqlSettingService sqlSettingService)
        {
            _database = database;
            _serviceProvider = serviceProvider;
            _sqlSettingService = sqlSettingService;
            SqlSettingCommand = new RelayCommand<Window>(SqlSetting);
            CreateAssemblyCommand = new RelayCommand<Window>(CreateAssembly);
            RefreshCommand = new RelayCommand(Refresh);
            LoadStandardAssemblyInfos();
        }
        /// <summary>
        /// 刷新
        /// </summary>
        public void Refresh()
        {
            LoadStandardAssemblyInfos();
        }
        /// <summary>
        /// 生成总装模型
        /// </summary>
        /// <param name="currentWindow"></param>
        public void CreateAssembly(Window currentWindow)
        {
            try
            {
                if (SelectedDatabaseInfo == null)
                {
                    MessageBox.Show($"请选择正确的总装类型与规格", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
                var _parameterViewModel = _serviceProvider.GetRequiredService<ParameterViewModel>();
                _parameterViewModel.AssemblyType = SelectedDatabaseInfo.Type;
                _parameterViewModel.Specification = selectedSpecification;
                var _parameterWindow = _serviceProvider.GetRequiredService<ParameterWindow>();
                _parameterWindow.DataContext = _parameterViewModel;
                _parameterWindow.Owner = currentWindow;
                _parameterWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                _parameterWindow.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"生成模型错误，{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }
          
        }

        /// <summary>
        /// 数据库设置窗口
        /// </summary>
        /// <param name="currentWindow"></param>
        public void SqlSetting(Window currentWindow)
        {
            try
            {
                var _sqlSettingViewModel = _serviceProvider.GetRequiredService<SqlHelper.ViewModels.SqlSettingViewModel>();
                var _sqlSettingWindow = _serviceProvider.GetRequiredService<SqlHelper.Views.SqlSettingWindow>();
                _sqlSettingWindow.DataContext = _sqlSettingViewModel;
                _sqlSettingWindow.Owner = currentWindow;
                _sqlSettingWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                _sqlSettingWindow.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"数据库设置窗口启动错误，{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }

        /// <summary>
        /// 加载总表信息集合
        /// </summary>
        private void LoadStandardAssemblyInfos()
        {
            try
            {
                string connectResult, server, port, databaseStr, userName, password;
                _sqlSettingService.LoadSqlSetting(out server, out port, out databaseStr, out userName, out password);
                SqlHelper.Services.DbConfig.ConnectionString = $"Server={server};Port={port};Database={databaseStr};" +
                $"User={userName};Password={password};";
                if (!_database.SqlConnectCheck(DbConfig.ConnectionString, out connectResult))
                {
                    MessageBox.Show($"数据库连接失败：{connectResult}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
                DatabaseInfos = new ObservableCollection<DatabaseInfo>();
                List<(string Type, string Spec)> results;
                string resultStr;
                int result = _database.GetAssemblyTypesAndSpecifications(out results, out resultStr);
                switch (result)
                {
                    case 0:
                        // 使用 LINQ 按 Type 分组，并去重 Spec
                        var grouped = results
                            .GroupBy(r => r.Type)
                            .Select(g => new
                            {
                                Type = g.Key,
                                Specs = g.Select(x => x.Spec).Distinct().ToList()
                            })
                            .ToList();
                        foreach (var item in grouped)
                        {
                            DatabaseInfo databaseInfo = new DatabaseInfo() { Type = item.Type };
                            foreach (var spec in item.Specs)
                            {
                                databaseInfo.Specifications.Add(spec);
                            }
                            DatabaseInfos.Add(databaseInfo);

                        }
                        if (DatabaseInfos.Count > 0)
                            SelectedDatabaseInfo = DatabaseInfos[0];
                        break;
                    case -1:
                        MessageBox.Show($"{resultStr}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
                        break;
                }
            }
            catch (Exception ex )
            {
                MessageBox.Show($"加载数据表错误{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }
           
        }
    }
}
