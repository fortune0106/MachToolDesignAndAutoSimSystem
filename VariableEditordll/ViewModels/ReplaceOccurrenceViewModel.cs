using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Forms;
using VariableEditordll.Models;
using VariableEditordll.Services;
using MessageBox = System.Windows.MessageBox;

namespace VariableEditordll.ViewModels
{
    class ReplaceOccurrenceViewModel : WindowViewModelBase
    {
        /// <summary>
        /// 接口服务
        /// </summary>
        private IReplaceOccurrenceService _replaceOccurrenceService;
        private IMessenger _messenger;

        private string selectedReplaceModelPath;
        private string toReplaceModelName;

        /// <summary>
        /// 选择的替换模型路径
        /// </summary>
        public string SelectedReplaceModelPath { get => selectedReplaceModelPath; set { selectedReplaceModelPath = value; OnPropertyChanged(); } }
        /// <summary>
        /// 要替换的模型名称
        /// </summary>
        public string ToReplaceModelName { get => toReplaceModelName; set => toReplaceModelName = value; }

        /// <summary>
        /// 要替换的部件对象
        /// </summary>
        public OccurrenceModel SelectedOccurrenceModel { get; set; }
        /// <summary>
        /// 替换命令
        /// </summary>
        public RelayCommand ReplaceSelectedOccurrenceCommand { get; }
        /// <summary>
        /// 选择替换模型命令
        /// </summary>
        public RelayCommand SelectReplaceModelPathCommand { get; }
        /// <summary>
        /// 取消命令
        /// </summary>
        public RelayCommand CancelCommand { get; }

        public ReplaceOccurrenceViewModel(IReplaceOccurrenceService replaceOccurrenceService, IMessenger messenger)
        {
            _replaceOccurrenceService = replaceOccurrenceService;
            _messenger = messenger;
            ReplaceSelectedOccurrenceCommand = new RelayCommand(ReplaceOccurrence);
            SelectReplaceModelPathCommand = new RelayCommand(SelectReplaceModelPath);
            CancelCommand = new RelayCommand(Cancel);
        }
        /// <summary>
        /// 取消
        /// </summary>
        public void Cancel()
        {
            _messenger.Send(new CloseWindowMessage(WindowId));
        }

        /// <summary>
        /// 选择替换模型
        /// </summary>
        public void SelectReplaceModelPath()
        {
            try
            {
                string extension = Path.GetExtension(ToReplaceModelName).Remove(0, 1);
                var openFileDialog = new System.Windows.Forms.OpenFileDialog();
                openFileDialog.Filter = $"{extension.ToUpper()} files|*.{extension.ToLower()}";
                if (openFileDialog.ShowDialog() == DialogResult.OK)
                {
                    SelectedReplaceModelPath = openFileDialog.FileName;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"选择替换模型错误,{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }
        /// <summary>
        /// 替换部件
        /// </summary>
        public void ReplaceOccurrence()
        {
            try
            {
                if (!File.Exists(selectedReplaceModelPath))
                {
                    MessageBox.Show("替换模型不存在，请重新选择", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                if ((Path.GetExtension(ToReplaceModelName).ToLower() == ".asm" || Path.GetExtension(SelectedReplaceModelPath).ToLower() == ".asm")
                    && (Path.GetExtension(ToReplaceModelName).ToLower() != Path.GetExtension(SelectedReplaceModelPath).ToLower()))
                {
                    MessageBox.Show("请选择对应类型的替换模型", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                bool success = _replaceOccurrenceService.ReplaceNewOccurrence(SelectedReplaceModelPath, SelectedOccurrenceModel);
                if (success)
                    _messenger.Send(new CloseWindowMessage(WindowId));
                else
                    MessageBox.Show($"替换模型错误", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"替换模型错误,{ex.Message}", "提示", MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }
    }
}
