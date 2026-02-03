using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows.Input;
using MainPage.Models;
using MainPage.Services;
using Newtonsoft.Json;

namespace MainPage.ViewModels
{
    /// <summary>
    /// 自动替换事件参数
    /// </summary>
    public class AutoReplaceEventArgs : EventArgs
    {
        public string OutputPath { get; set; }
        public string AsmFilePath { get; set; }
        public int ReplaceCount { get; set; }
        public List<string> SkippedItems { get; set; } = new List<string>();
    }
    /// <summary>
    /// 构型设计建议对话框 ViewModel
    /// </summary>
    public class ConfigurationSuggestionDialogViewModel : ViewModelBase
    {
        private ObservableCollection<SuggestionItem> _suggestions;

        public ConfigurationSuggestionDialogViewModel()
        {
            Suggestions = new ObservableCollection<SuggestionItem>();
            
            // 初始化命令
            AutoReplaceCommand = new RelayCommand(ExecuteAutoReplace);
            ManualReplaceCommand = new RelayCommand(ExecuteManualReplace);
            CloseCommand = new RelayCommand(ExecuteClose);
            RemoveSuggestionCommand = new RelayCommand(ExecuteRemoveSuggestion);
        }

        #region 属性

        /// <summary>
        /// 优化建议列表
        /// </summary>
        public ObservableCollection<SuggestionItem> Suggestions
        {
            get => _suggestions;
            set => SetProperty(ref _suggestions, value);
        }

        #endregion

        #region 命令

        /// <summary>
        /// 自动替换命令
        /// </summary>
        public ICommand AutoReplaceCommand { get; }

        /// <summary>
        /// 手动替换命令
        /// </summary>
        public ICommand ManualReplaceCommand { get; }

        /// <summary>
        /// 关闭命令
        /// </summary>
        public ICommand CloseCommand { get; }

        /// <summary>
        /// 删除建议命令
        /// </summary>
        public ICommand RemoveSuggestionCommand { get; }

        #endregion

        #region 事件

        /// <summary>
        /// 自动替换请求事件
        /// </summary>
        public event EventHandler<AutoReplaceEventArgs> AutoReplaceRequested;

        /// <summary>
        /// 手动替换请求事件
        /// </summary>
        public event EventHandler ManualReplaceRequested;

        /// <summary>
        /// 关闭请求事件
        /// </summary>
        public event EventHandler CloseRequested;

        #endregion

        #region 命令执行

        private void ExecuteAutoReplace(object parameter)
        {
            // 显示加载窗口
            var loadingWindow = new Views.LoadingWindow("正在自动替换中......");
            loadingWindow.Show();

            try
            {
                // 保存剩余建议到JSON
                SaveRemainingToJson();

                // 调用Service执行自动替换
                var service = new AutoReplaceService();
                string outputPath = service.Execute(out string errorMessage, out int replaceCount, out List<string> skippedItems, out string asmFilePath);

                // 关闭加载窗口
                loadingWindow.Close();

                // 激活主窗口，防止窗口跑到后面
                System.Windows.Application.Current.MainWindow?.Activate();

                if (outputPath != null)
                {
                    // 成功 - 触发事件并传递替换信息
                    var eventArgs = new AutoReplaceEventArgs
                    {
                        OutputPath = outputPath,
                        AsmFilePath = asmFilePath,
                        ReplaceCount = replaceCount,
                        SkippedItems = skippedItems ?? new List<string>()
                    };
                    AutoReplaceRequested?.Invoke(this, eventArgs);
                    
                    // 显示成功提示
                    System.Windows.MessageBox.Show(
                        "替换成功！",
                        "成功",
                        System.Windows.MessageBoxButton.OK,
                        System.Windows.MessageBoxImage.Information);
                }
                else
                {
                    // 失败
                    System.Windows.MessageBox.Show(
                        $"自动替换失败:\n{errorMessage}",
                        "错误",
                        System.Windows.MessageBoxButton.OK,
                        System.Windows.MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                // 确保加载窗口关闭
                loadingWindow.Close();
                
                // 激活主窗口
                System.Windows.Application.Current.MainWindow?.Activate();
                
                System.Windows.MessageBox.Show(
                    $"自动替换异常:\n{ex.Message}",
                    "错误",
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Error);
            }
        }

        private void ExecuteManualReplace(object parameter)
        {
            ManualReplaceRequested?.Invoke(this, EventArgs.Empty);
        }

        private void ExecuteClose(object parameter)
        {
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }

        private void ExecuteRemoveSuggestion(object parameter)
        {
            if (parameter is SuggestionItem item)
            {
                Suggestions.Remove(item);
            }
        }

        /// <summary>
        /// 保存剩余建议到JSON文件
        /// </summary>
        private void SaveRemainingToJson()
        {
            string jsonPath = PathConfig.ModifySuggestionsModifyJson;
            
            try
            {
                // 将建议列表转为字典格式
                var dict = new Dictionary<string, string>();
                foreach (var suggestion in Suggestions)
                {
                    dict[suggestion.FromPart] = suggestion.ToPart;
                }

                // 序列化为JSON并保存
                string jsonContent = JsonConvert.SerializeObject(dict, Formatting.Indented);
                File.WriteAllText(jsonPath, jsonContent);
            }
            catch (Exception ex)
            {
                // 静默失败，不阻断用户操作
                System.Diagnostics.Debug.WriteLine($"保存建议失败: {ex.Message}");
            }
        }

        #endregion
    }
}
