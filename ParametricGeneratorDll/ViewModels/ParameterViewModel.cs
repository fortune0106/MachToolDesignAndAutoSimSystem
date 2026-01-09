using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;
using ParametricGeneratorDll.Models;
using ParametricGeneratorDll.Services;
using SqlHelper.Models;
using SqlHelper.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Forms;
using MessageBox = System.Windows.MessageBox;

//从数据库读取机床组件的参数，在界面上展示给用户修改，然后将修改后的参数发送给服务器进行模型生成

namespace ParametricGeneratorDll.ViewModels
{
    public class ParameterViewModel : ObservableObject
    {
        /// <summary>
        /// 服务接口
        /// </summary>
        private IDatabase _database;
        private IConfigSettingService _configSettingService;
        private IServiceProvider _serviceProvider;
        private IShowVariableEditResultService _showVariableEditResultService;

        /// <summary>
        /// 服务器地址
        /// </summary>
        public string ServerUrl { get; set; }

        /// <summary>
        /// 请求数据
        /// </summary>
        private RequestModel requestModel;

        /// <summary>
        /// 总装类型
        /// </summary>
        public string AssemblyType { get; set; }
        /// <summary>
        /// 总装规格
        /// </summary>
        public string Specification { get; set; }

        /// <summary>
        /// 参数变量信息集合
        /// </summary>
        public ObservableCollection<ParameterInfo> ParameterInfos { get => parameterInfos; set { parameterInfos = value; OnPropertyChanged(); } }

        /// <summary>
        /// 生成参数化总装模型命令
        /// </summary>
        public AsyncRelayCommand<Window> CreateParametricAssemblyCommand { get; }

        /// <summary>
        /// 参数变量界面加载命令
        /// </summary>
        public RelayCommand ParameterWindowLoadedCommand { get; }

        /// <summary>
        /// 参数信息集合
        /// </summary>
        private ObservableCollection<ParameterInfo> parameterInfos;

        public ParameterViewModel(IDatabase database, IConfigSettingService configSettingService, IServiceProvider serviceProvider,
            IShowVariableEditResultService showVariableEditResultService)
        {
            _showVariableEditResultService = showVariableEditResultService;
            _serviceProvider = serviceProvider;
            _database = database;
            _configSettingService = configSettingService;
            CreateParametricAssemblyCommand = new AsyncRelayCommand<Window>(CreateParametricAssembly);
            ParameterWindowLoadedCommand = new RelayCommand(ParameterWindowLoaded);
            ServerUrl = _configSettingService.LoadServerPath();
        }

        /// <summary>
        /// 参数窗口加载
        /// </summary>
        public void ParameterWindowLoaded()
        {
            LoadParameterInfos();
        }

        /// <summary>
        /// 加载总装模型的参数信息
        /// </summary>
        public void LoadParameterInfos()
        {
            try
            {
                string tableName = $"{AssemblyType}_{Specification}";
                ParameterInfos = new ObservableCollection<ParameterInfo>();
                List<OccurrenceSqlModel> occurrenceSqlModels;
                string resultInfo;
                int result = _database.LoadAssemblyTableAndSpecificationTable(tableName, out occurrenceSqlModels, out resultInfo);
                switch (result)
                {
                    case 0:
                        var topAssembly = occurrenceSqlModels.Where((o) => o.ID == 1 && o.ParentID == null).ToList();
                        if (topAssembly.Count == 1)
                        {
                            string topAssemblyPath = $"{AssemblyType}_{Specification}\\{topAssembly[0].OccurrenceName}"; //topAssembly[0].OccurrencePath;
                            requestModel = new RequestModel() { StandardAssemblyPath = topAssemblyPath, Type = AssemblyType, Spec = Specification };
                            List<OccurrenceModel> occurrences = new List<OccurrenceModel>();
                            foreach (var occurrenceSqlModel in occurrenceSqlModels)
                            {
                                OccurrenceModel occurrenceModel = new OccurrenceModel();
                                List<VariableModel> variables = new List<VariableModel>();
                                for (int i = 0; i < occurrenceSqlModel.Variables.Count; i++)
                                {
                                    ParameterInfo parameterInfo = null;
                                    VariableModel variableModel = new VariableModel()
                                    {
                                        VariableName = occurrenceSqlModel.Variables[i].DisplayName,
                                        VariableValue = occurrenceSqlModel.Variables[i].Value
                                    };
                                    string occPath = $"{AssemblyType}_{Specification}\\{occurrenceSqlModel.OccurrenceName}";
                                    if (i == 0)    //第一行变量，包含模型信息
                                    {
                                        occurrenceModel.Path = occPath;
                                        parameterInfo = new ParameterInfo()
                                        {
                                            ID = occurrenceSqlModel.ID,
                                            ParentID = occurrenceSqlModel.ParentID,
                                            OccurrenceName = occurrenceSqlModel.OccurrenceName,
                                            OccurrencePath = occPath,
                                            VariableModel = variableModel
                                        };
                                    }
                                    else        //其余行变量，只包含变量信息
                                    {
                                        parameterInfo = new ParameterInfo()
                                        {
                                            OccurrencePath = occPath,
                                            VariableModel = variableModel
                                        };
                                    }
                                    variables.Add(variableModel);
                                    ParameterInfos.Add(parameterInfo);
                                }
                                occurrenceModel.Variables = variables;
                                if (occurrenceModel.Variables.Count > 0)
                                    occurrences.Add(occurrenceModel);
                            }
                            requestModel.Occurrences = occurrences;
                        }

                        break;
                    case -1:
                        MessageBox.Show($"{resultInfo}", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                        break;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"参数信息加载错误，{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }
           

        }

        /// <summary>
        /// 生成参数化总装
        /// </summary>

        public async Task CreateParametricAssembly(Window currentWindow)
        {
            _configSettingService.SaveServerPath(ServerUrl);
            var loadingWindow = _serviceProvider.GetRequiredService<Views.LoadingWindow>();
            
            // 获取主窗口（currentWindow可能为null，因为是在Page中）
            Window ownerWindow = currentWindow ?? System.Windows.Application.Current.MainWindow;
            
            if (ownerWindow != null)
            {
                ownerWindow.IsEnabled = false;
                loadingWindow.Owner = ownerWindow;
            }
            loadingWindow.Show();
            string jsonString = JsonConvert.SerializeObject(requestModel);
    //        System.Net.ServicePointManager.ServerCertificateValidationCallback +=
    //(sender, cert, chain, sslPolicyErrors) => true;
            using (var client = new HttpClient())
            {
                try
                {
                    client.Timeout = TimeSpan.FromMinutes(5); //超时校验，目前设置5分钟超时
                    var content = new StringContent(jsonString, Encoding.UTF8, "application/json");
                    HttpResponseMessage response = await client.PostAsync(ServerUrl, content);
                    // 确保服务器返回成功状态码
                    response.EnsureSuccessStatusCode();
                    string result = await response.Content.ReadAsStringAsync();
                    if (loadingWindow.IsLoaded)
                        loadingWindow.Close();
                    ResponseModel responseModel = null;
                    try
                    {
                        responseModel = JsonConvert.DeserializeObject<ResponseModel>(result);
                    }
                    catch (JsonException jsonEx)
                    {
                        MessageBox.Show("返回数据解析失败：" + jsonEx.Message, "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                    if (responseModel?.Status == "success")
                    {
                        _showVariableEditResultService.ShowVariableEditResult(parameterInfos, responseModel.Occurrences);
                        MessageBox.Show("修改成功");
                    }
                    else
                    {
                        MessageBox.Show($"修改失败：{responseModel?.Result ?? "未知错误"}", "错误", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
                catch (TaskCanceledException ex)
                {
                    if (loadingWindow.IsLoaded)
                        loadingWindow.Close();
                    MessageBox.Show($"请求超时，请稍后重试。\n详细信息:{ex.Message}", "超时", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
                catch (HttpRequestException ex)
                {
                    if (loadingWindow.IsLoaded)
                        loadingWindow.Close();
                    MessageBox.Show($"无法连接到服务器，请检查网络或服务器是否启动。\n详细信息:{ex.Message}", "网络错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                catch (Exception ex)
                {
                    if (loadingWindow.IsLoaded)
                        loadingWindow.Close();
                    MessageBox.Show("请求过程中发生错误：" + ex.Message, "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            
            // 重新启用窗口
            if (ownerWindow != null)
            {
                ownerWindow.IsEnabled = true;
            }
        }

        /// <summary>
        /// 替换装配：从 MTresultSend.json 读取数据并发送到服务器
        /// </summary>
        public async Task CreateReplaceAssembly(Window currentWindow, string jsonFilePath)
        {
            if (!File.Exists(jsonFilePath))
            {
                MessageBox.Show($"文件不存在: {jsonFilePath}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            _configSettingService.SaveServerPath(ServerUrl);
            var loadingWindow = _serviceProvider.GetRequiredService<Views.LoadingWindow>();
            
            Window ownerWindow = currentWindow ?? System.Windows.Application.Current.MainWindow;
            
            if (ownerWindow != null)
            {
                ownerWindow.IsEnabled = false;
                loadingWindow.Owner = ownerWindow;
            }
            loadingWindow.Show();

            // 直接读取 JSON 文件内容
            string jsonString = File.ReadAllText(jsonFilePath);

            using (var client = new HttpClient())
            {
                try
                {
                    client.Timeout = TimeSpan.FromMinutes(5);
                    var content = new StringContent(jsonString, Encoding.UTF8, "application/json");
                    HttpResponseMessage response = await client.PostAsync(ServerUrl, content);
                    response.EnsureSuccessStatusCode();
                    string result = await response.Content.ReadAsStringAsync();
                    
                    if (loadingWindow.IsLoaded)
                        loadingWindow.Close();
                    
                    ResponseModel responseModel = null;
                    try
                    {
                        responseModel = JsonConvert.DeserializeObject<ResponseModel>(result);
                    }
                    catch (JsonException jsonEx)
                    {
                        MessageBox.Show("返回数据解析失败：" + jsonEx.Message, "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                    
                    if (responseModel?.Status == "success")
                    {
                        MessageBox.Show("替换成功");
                    }
                    else
                    {
                        MessageBox.Show($"替换失败：{responseModel?.Result ?? "未知错误"}", "错误", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
                catch (TaskCanceledException ex)
                {
                    if (loadingWindow.IsLoaded)
                        loadingWindow.Close();
                    MessageBox.Show($"请求超时，请稍后重试。\n详细信息:{ex.Message}", "超时", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
                catch (HttpRequestException ex)
                {
                    if (loadingWindow.IsLoaded)
                        loadingWindow.Close();
                    MessageBox.Show($"无法连接到服务器，请检查网络或服务器是否启动。\n详细信息:{ex.Message}", "网络错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                catch (Exception ex)
                {
                    if (loadingWindow.IsLoaded)
                        loadingWindow.Close();
                    MessageBox.Show("请求过程中发生错误：" + ex.Message, "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            
            if (ownerWindow != null)
            {
                ownerWindow.IsEnabled = true;
            }
        }

    }
}
