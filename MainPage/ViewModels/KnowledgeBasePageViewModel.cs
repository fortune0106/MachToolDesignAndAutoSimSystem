using MainPage.ViewModels;
using MainPage.Views;
using MySqlConnector;
using SqlHelper.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Navigation;
using MainPage.Services;

namespace MainPage.ViewModels
{
    public class KnowledgeBasePageViewModel: ViewModelBase
    {
        // 数据库操作 接口
        private readonly IDatabase _database;
        // 应用配置服务
        private readonly AppConfigService _appConfigService;

        private string _connectionString;
        private string _status = "未连接";
        private string _selectedTable;
        // wpf自带的数据预览控件
        private DataView _tableView;
        // 追踪对应的数据表 用于保存数据
        private DataTable _currentDataTable;
        // 追踪新增的行
        private DataRow _newRow;

        public ObservableCollection<string> TableNames { get; } = new ObservableCollection<string>();

        public string Status
        {
            get => _status;
            set => SetProperty(ref _status, value);
        }

        public string SelectedTable
        {
            get => _selectedTable;
            set
            {
                if (SetProperty(ref _selectedTable, value) && !string.IsNullOrEmpty(value))
                {
                    _ = LoadSelectedTableAsync(value);
                }
            }
        }

        public DataView TableView
        {
            get => _tableView;
            set => SetProperty(ref _tableView, value);
        }

        public RelayCommand ConnectCommand { get; }
        public RelayCommand DisconnectCommand { get; }
        public RelayCommand RefreshCommand { get; }
        public RelayCommand AddRowCommand { get; }
        public RelayCommand DeleteRowCommand { get; }
        public RelayCommand EditRowCommand { get; }
        public RelayCommand SaveCommand { get; }
        public ICommand OpenInferencePage { get; }

        public KnowledgeBasePageViewModel(IDatabase database, AppConfigService appConfigService)
        {
            _database = database;
            _appConfigService = appConfigService;
            ConnectCommand = new RelayCommand(_ => _ = ConnectAsync());
            DisconnectCommand = new RelayCommand(_ => Disconnect());
            RefreshCommand = new RelayCommand(_ => _ = RefreshAsync());
            AddRowCommand = new RelayCommand(_ => AddRow());
            DeleteRowCommand = new RelayCommand(_ => DeleteRow());
            EditRowCommand = new RelayCommand(_ => EditRow());
            SaveCommand = new RelayCommand(_ => _ = SaveAsync());
            OpenInferencePage = new RelayCommand(_ => OnOpenInferencePage());
        }

        private async Task ConnectAsync()
        {
            try
            {
                // 从 app_config.json 的 RuleBase_Confige 节读取配置
                var server = _appConfigService.GetValue("RuleBase_Confige", "mysql", "");
                var port = _appConfigService.GetValue("RuleBase_Confige", "port", "3306");
                var database = _appConfigService.GetValue("RuleBase_Confige", "data_base", "");
                var userName = _appConfigService.GetValue("RuleBase_Confige", "id", "");
                var password = _appConfigService.GetValue("RuleBase_Confige", "password", "");
                
                if (string.IsNullOrWhiteSpace(server))
                {
                    Status = "未配置规则库，请在 configs/app_config.json 中设置 RuleBase_Confige";
                    return;
                }

                var connString = $"server={server};port={port};database={database};user={userName};password={password};";
                if (!_database.SqlConnectCheck(connString, out var result))
                {
                    Status = result;
                    return;
                }

                _connectionString = connString;
                Status = "已连接，加载表...";
                await LoadTableNamesAsync();
                Status = "已连接";
            }
            catch (Exception ex)
            {
                Status = $"连接错误: {ex.Message}";
            }
        }

        private void Disconnect()
        {
            _connectionString = null;
            TableNames.Clear();
            TableView = null;
            SelectedTable = null;
            Status = "已断开";
        }

        private async Task RefreshAsync()
        {
            if (string.IsNullOrEmpty(_connectionString))
            {
                Status = "请先连接数据库";
                return;
            }

            if (string.IsNullOrEmpty(SelectedTable))
            {
                await LoadTableNamesAsync();
                Status = "表列表已刷新";
            }
            else
            {
                await LoadSelectedTableAsync(SelectedTable);
                Status = $"已刷新 {SelectedTable}";
            }
        }

        private async Task LoadTableNamesAsync()
        {
            if (string.IsNullOrEmpty(_connectionString)) return;

            try
            {
                using var conn = new MySqlConnection(_connectionString);
                await conn.OpenAsync();
                using var cmd = new MySqlCommand("SHOW TABLES", conn);
                using var reader = await cmd.ExecuteReaderAsync();

                TableNames.Clear();
                while (await reader.ReadAsync())
                {
                    TableNames.Add(reader.GetString(0));
                }

                if (TableNames.Count > 0 && string.IsNullOrEmpty(SelectedTable))
                {
                    SelectedTable = TableNames[0];
                }
            }
            catch (Exception ex)
            {
                Status = $"获取表失败: {ex.Message}";
            }
        }

        private async Task LoadSelectedTableAsync(string tableName)
        {
            if (string.IsNullOrEmpty(_connectionString) || string.IsNullOrEmpty(tableName)) return;

            try
            {
                using var conn = new MySqlConnection(_connectionString);
                await conn.OpenAsync();
                var sql = $"SELECT * FROM `{tableName}` LIMIT 500"; // 避免一次取太多
                using var cmd = new MySqlCommand(sql, conn);
                using var reader = await cmd.ExecuteReaderAsync();
                var dt = new DataTable();
                dt.Load(reader);
                _currentDataTable = dt;
                TableView = dt.DefaultView;
                Status = $"已加载 {tableName} (前 500 行)";
            }
            catch (Exception ex)
            {
                Status = $"读取表失败: {ex.Message}";
            }
        }

        /// <summary>
        /// 新增一行（追加空行）
        /// </summary>
        private void AddRow()
        {
            if (_currentDataTable == null)
            {
                Status = "请先加载数据表";
                return;
            }

            try
            {
                _newRow = _currentDataTable.NewRow();
                _currentDataTable.Rows.Add(_newRow);
                Status = "已添加新行，请填写数据后点保存";
            }
            catch (Exception ex)
            {
                Status = $"新增行错误: {ex.Message}";
            }
        }

        /// <summary>
        /// 删除选中行
        /// </summary>
        private void DeleteRow()
        {
            if (TableView == null || TableView.Count == 0)
            {
                Status = "请先选中要删除的行";
                return;
            }

            try
            {
                var rowView = TableView[TableView.Table.Rows.IndexOf(TableView.Table.Rows[0])];
                if (rowView != null)
                {
                    var dataRow = rowView.Row;
                    dataRow.Delete();
                    Status = "已标记删除，点保存提交到数据库";
                }
            }
            catch (Exception ex)
            {
                Status = $"删除行错误: {ex.Message}";
            }
        }

        /// <summary>
        /// 编辑选中行（提示用户在 DataGrid 中双击编辑）
        /// </summary>
        private void EditRow()
        {
            if (TableView == null || TableView.Count == 0)
            {
                Status = "请先选中要编辑的行，然后在表格中双击单元格编辑";
                return;
            }

            Status = "请在表格中双击单元格进行编辑，编辑完后点保存";
        }

        /// <summary>
        /// 保存修改到数据库
        /// </summary>
        private async Task SaveAsync()
        {
            if (string.IsNullOrEmpty(_connectionString) || _currentDataTable == null)
            {
                Status = "请先连接数据库并选择表";
                return;
            }

            if (string.IsNullOrEmpty(SelectedTable))
            {
                Status = "未选择数据表";
                return;
            }

            try
            {
                int addCount = 0, updateCount = 0, deleteCount = 0;

                using var conn = new MySqlConnection(_connectionString);
                await conn.OpenAsync();

                foreach (DataRow row in _currentDataTable.Rows)
                {
                    if (row.RowState == DataRowState.Added)
                    {
                        // 构建 INSERT 语句
                        var columns = new System.Text.StringBuilder();
                        var values = new System.Text.StringBuilder();
                        int paramCount = 0;

                        using var cmd = new MySqlCommand { Connection = conn };
                        foreach (DataColumn col in _currentDataTable.Columns)
                        {
                            if (row[col] != null && row[col] != DBNull.Value)
                            {
                                columns.Append($"`{col.ColumnName}`,");
                                values.Append($"@p{paramCount},");
                                cmd.Parameters.AddWithValue($"@p{paramCount}", row[col]);
                                paramCount++;
                            }
                        }

                        if (paramCount > 0)
                        {
                            columns.Length--; // 移除最后的逗号
                            values.Length--;
                            cmd.CommandText = $"INSERT INTO `{SelectedTable}` ({columns}) VALUES ({values})";
                            await cmd.ExecuteNonQueryAsync();
                            addCount++;
                        }
                    }
                    else if (row.RowState == DataRowState.Modified)
                    {
                        // 构建 UPDATE 语句
                        var setPart = new System.Text.StringBuilder();
                        var wherePart = new System.Text.StringBuilder();
                        int paramCount = 0;

                        using var cmd = new MySqlCommand { Connection = conn };

                        // 找主键（通常是第一列或 id 列）
                        DataColumn primaryKeyCol = null;
                        foreach (DataColumn col in _currentDataTable.Columns)
                        {
                            if (col.ColumnName.Equals("id", StringComparison.OrdinalIgnoreCase))
                            {
                                primaryKeyCol = col;
                                break;
                            }
                        }
                        if (primaryKeyCol == null && _currentDataTable.Columns.Count > 0)
                            primaryKeyCol = _currentDataTable.Columns[0];

                        if (primaryKeyCol != null)
                        {
                            foreach (DataColumn col in _currentDataTable.Columns)
                            {
                                if (col != primaryKeyCol)
                                {
                                    setPart.Append($"`{col.ColumnName}`=@p{paramCount},");
                                    cmd.Parameters.AddWithValue($"@p{paramCount}", row[col] ?? DBNull.Value);
                                    paramCount++;
                                }
                            }

                            if (setPart.Length > 0)
                            {
                                setPart.Length--; // 移除最后的逗号
                                cmd.Parameters.AddWithValue($"@pk{paramCount}", row[primaryKeyCol] ?? DBNull.Value);
                                cmd.CommandText = $"UPDATE `{SelectedTable}` SET {setPart} WHERE `{primaryKeyCol.ColumnName}`=@pk{paramCount}";
                                await cmd.ExecuteNonQueryAsync();
                                updateCount++;
                            }
                        }
                    }
                    else if (row.RowState == DataRowState.Deleted)
                    {
                        // 构建 DELETE 语句
                        DataColumn primaryKeyCol = null;
                        foreach (DataColumn col in _currentDataTable.Columns)
                        {
                            if (col.ColumnName.Equals("id", StringComparison.OrdinalIgnoreCase))
                            {
                                primaryKeyCol = col;
                                break;
                            }
                        }
                        if (primaryKeyCol == null && _currentDataTable.Columns.Count > 0)
                            primaryKeyCol = _currentDataTable.Columns[0];

                        if (primaryKeyCol != null)
                        {
                            using var cmd = new MySqlCommand($"DELETE FROM `{SelectedTable}` WHERE `{primaryKeyCol.ColumnName}`=@pk", conn);
                            cmd.Parameters.AddWithValue("@pk", row[primaryKeyCol, DataRowVersion.Original] ?? DBNull.Value);
                            await cmd.ExecuteNonQueryAsync();
                            deleteCount++;
                        }
                    }
                }

                _currentDataTable.AcceptChanges(); // 提交所有更改
                Status = $"保存成功 (新增:{addCount} 更新:{updateCount} 删除:{deleteCount})";
                _newRow = null;
            }
            catch (Exception ex)
            {
                Status = $"保存错误: {ex.Message}";
                MessageBox.Show($"保存时出错:\n{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OnOpenInferencePage()
        {
            OnOpenInferencePageRequested?.Invoke(this, EventArgs.Empty);
        }
        public event EventHandler OnOpenInferencePageRequested;

    }
}