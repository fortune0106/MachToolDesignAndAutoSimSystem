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
            RemoveSizeModificationCommand = new RelayCommand(ExecuteRemoveSizeModification);
            SizeModifyCommand = new RelayCommand(ExecuteSizeModify);
            CombinedReplaceAndModifyCommand = new RelayCommand(ExecuteCombinedReplaceAndModify);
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

        /// <summary>
        /// 尺寸修改数据（透传保存，暂不处理）
        /// </summary>
        public Dictionary<string, string> SizeModifications { get; set; }

        /// <summary>
        /// 用于界面绑定的尺寸修改列表
        /// </summary>
        public IEnumerable<KeyValuePair<string, string>> SizeModificationItems =>
            SizeModifications?.ToList() ?? new List<KeyValuePair<string, string>>();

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

        /// <summary>
        /// 删除尺寸修改命令
        /// </summary>
        public ICommand RemoveSizeModificationCommand { get; }

        /// <summary>
        /// 尺寸修改命令
        /// </summary>
        public ICommand SizeModifyCommand { get; }

        /// <summary>
        /// 替换+尺寸修改组合命令
        /// </summary>
        public ICommand CombinedReplaceAndModifyCommand { get; }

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

        /// <summary>
        /// 尺寸修改完成事件
        /// </summary>
        public event EventHandler<SizeModifyEventArgs> SizeModifyCompleted;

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

                // 调用Service执行双轮替换
                var service = new AutoReplaceService();
                string outputPath = service.ExecuteDualRound(out string errorMessage, out int replaceCount, out List<string> skippedItems, out string asmFilePath);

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
                    
                    // 替换成功，事件已触发，不再弹窗
                    System.Diagnostics.Debug.WriteLine($"自动替换成功，共替换 {replaceCount} 个零件");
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

        private void ExecuteRemoveSizeModification(object parameter)
        {
            if (parameter is KeyValuePair<string, string> kvp && SizeModifications != null)
            {
                SizeModifications.Remove(kvp.Key);
                OnPropertyChanged(nameof(SizeModificationItems));
            }
        }

        private async void ExecuteSizeModify(object parameter)
        {
            if (SizeModifications == null || SizeModifications.Count == 0)
            {
                System.Windows.MessageBox.Show("没有尺寸修改数据", "提示",
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
                return;
            }

            var loadingWindow = new Views.LoadingWindow("正在修改尺寸中......");
            loadingWindow.Show();

            try
            {
                var (success, message) = await SizeModificationService.ApplyAndSendAsync(
                    new Dictionary<string, string>(SizeModifications));

                loadingWindow.Close();
                System.Windows.Application.Current.MainWindow?.Activate();

                SizeModifyCompleted?.Invoke(this, new SizeModifyEventArgs
                {
                    Success = success,
                    Message = message
                });

                if (success)
                {
                    System.Windows.MessageBox.Show(message, "成功",
                        System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
                }
                else
                {
                    System.Windows.MessageBox.Show(message, "错误",
                        System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                loadingWindow.Close();
                System.Windows.Application.Current.MainWindow?.Activate();

                System.Windows.MessageBox.Show($"尺寸修改异常:\n{ex.Message}", "错误",
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }
        }

        private async void ExecuteCombinedReplaceAndModify(object parameter)
        {
            var loadingWindow = new Views.LoadingWindow("正在自动替换中......");
            loadingWindow.Show();

            try
            {
                // ── 第一步：自动替换 ──
                SaveRemainingToJson();

                var service = new AutoReplaceService();
                string outputPath = service.ExecuteDualRound(out string errorMessage, out int replaceCount, out List<string> skippedItems, out string asmFilePath);

                if (outputPath == null)
                {
                    loadingWindow.Close();
                    System.Windows.Application.Current.MainWindow?.Activate();
                    System.Windows.MessageBox.Show($"自动替换失败:\n{errorMessage}", "错误",
                        System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                    return;
                }

                // 通知替换完成
                AutoReplaceRequested?.Invoke(this, new AutoReplaceEventArgs
                {
                    OutputPath = outputPath,
                    AsmFilePath = asmFilePath,
                    ReplaceCount = replaceCount,
                    SkippedItems = skippedItems ?? new List<string>()
                });

                // 组合流程要求：第二轮替换完成后再执行尺寸修改。
                loadingWindow.SetMessage("简化模型自动替换中......");
                service.WaitForRound2Completion();

                // ── 第二步：尺寸修改 ──
                bool sizeModifySuccess = false;
                string sizeModifyMessage = "";

                if (SizeModifications != null && SizeModifications.Count > 0)
                {
                    loadingWindow.SetMessage("正在修改尺寸中......");

                    var (success, message) = await SizeModificationService.ApplyAndSendAsync(
                        new Dictionary<string, string>(SizeModifications));

                    sizeModifySuccess = success;
                    sizeModifyMessage = message;

                    SizeModifyCompleted?.Invoke(this, new SizeModifyEventArgs
                    {
                        Success = success,
                        Message = message
                    });
                }

                loadingWindow.Close();
                System.Windows.Application.Current.MainWindow?.Activate();

                // 汇报结果
                string resultMsg = $"自动替换完成：共替换 {replaceCount} 个零件";
                if (skippedItems != null && skippedItems.Count > 0)
                    resultMsg += $"\n跳过 {skippedItems.Count} 条";

                if (SizeModifications != null && SizeModifications.Count > 0)
                {
                    resultMsg += sizeModifySuccess
                        ? "\n尺寸修改成功"
                        : $"\n尺寸修改失败: {sizeModifyMessage}";
                }

                System.Windows.MessageBox.Show(resultMsg,
                    sizeModifySuccess || SizeModifications == null || SizeModifications.Count == 0 ? "成功" : "部分完成",
                    System.Windows.MessageBoxButton.OK,
                    sizeModifySuccess || SizeModifications == null || SizeModifications.Count == 0
                        ? System.Windows.MessageBoxImage.Information
                        : System.Windows.MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                loadingWindow.Close();
                System.Windows.Application.Current.MainWindow?.Activate();
                System.Windows.MessageBox.Show($"操作异常:\n{ex.Message}", "错误",
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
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
                // 将建议列表转为字典格式（带"替换零件"包装层）
                var dict = new Dictionary<string, string>();
                foreach (var suggestion in Suggestions)
                {
                    dict[suggestion.FromPart] = suggestion.ToPart;
                }
                var wrapper = new Dictionary<string, object> { ["替换零件"] = dict };
                if (SizeModifications != null && SizeModifications.Count > 0)
                    wrapper["尺寸修改"] = SizeModifications;

                // 序列化为JSON并保存
                string jsonContent = JsonConvert.SerializeObject(wrapper, Formatting.Indented);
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

    /// <summary>
    /// 尺寸修改完成事件参数
    /// </summary>
    public class SizeModifyEventArgs : EventArgs
    {
        public bool Success { get; set; }
        public string Message { get; set; }
    }
}
