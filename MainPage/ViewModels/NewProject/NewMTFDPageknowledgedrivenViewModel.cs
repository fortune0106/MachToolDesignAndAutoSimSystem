using System.Collections.ObjectModel;
using System.Windows.Input;

namespace MainPage.ViewModels.NewProject
{
    public class NewMTFDPageknowledgedrivenViewModel : ViewModelBase
    {
        private string _selectedPartType;
        private string _selectedPartMaterial;
        private string _selectedProcessMethod;
        private string _modulusMin = "1";
        private string _modulusMax = "50";
        private string _teethCountMin = "10";
        private string _teethCountMax = "17";
        private string _pressureAngleMin = "15";
        private string _pressureAngleMax = "20";
        private string _cuttingDepthMin = "0.5";
        private string _cuttingDepthMax = "5";
        private string _feedRateMin = "0.1";
        private string _feedRateMax = "0.5";
        private string _selectedDimensionToleranceGrade;
        private string _selectedShapePositionToleranceGrade;

        public NewMTFDPageknowledgedrivenViewModel()
        {
            // 初始化命令
            PreviousCommand = new RelayCommand(_ => GoPrevious());
            NextCommand = new RelayCommand(_ => GoNext());
            AddParameterCommand = new RelayCommand(_ => AddParameter());
            DeleteParameterCommand = new RelayCommand(_ => DeleteParameter());
        }

        #region 属性

        public string SelectedPartType
        {
            get => _selectedPartType;
            set => SetProperty(ref _selectedPartType, value);
        }

        public string SelectedPartMaterial
        {
            get => _selectedPartMaterial;
            set => SetProperty(ref _selectedPartMaterial, value);
        }

        public string SelectedProcessMethod
        {
            get => _selectedProcessMethod;
            set => SetProperty(ref _selectedProcessMethod, value);
        }

        public string ModulusMin
        {
            get => _modulusMin;
            set => SetProperty(ref _modulusMin, value);
        }

        public string ModulusMax
        {
            get => _modulusMax;
            set => SetProperty(ref _modulusMax, value);
        }

        public string TeethCountMin
        {
            get => _teethCountMin;
            set => SetProperty(ref _teethCountMin, value);
        }

        public string TeethCountMax
        {
            get => _teethCountMax;
            set => SetProperty(ref _teethCountMax, value);
        }

        public string PressureAngleMin
        {
            get => _pressureAngleMin;
            set => SetProperty(ref _pressureAngleMin, value);
        }

        public string PressureAngleMax
        {
            get => _pressureAngleMax;
            set => SetProperty(ref _pressureAngleMax, value);
        }

        public string CuttingDepthMin
        {
            get => _cuttingDepthMin;
            set => SetProperty(ref _cuttingDepthMin, value);
        }

        public string CuttingDepthMax
        {
            get => _cuttingDepthMax;
            set => SetProperty(ref _cuttingDepthMax, value);
        }

        public string FeedRateMin
        {
            get => _feedRateMin;
            set => SetProperty(ref _feedRateMin, value);
        }

        public string FeedRateMax
        {
            get => _feedRateMax;
            set => SetProperty(ref _feedRateMax, value);
        }

        public string SelectedDimensionToleranceGrade
        {
            get => _selectedDimensionToleranceGrade;
            set => SetProperty(ref _selectedDimensionToleranceGrade, value);
        }

        public string SelectedShapePositionToleranceGrade
        {
            get => _selectedShapePositionToleranceGrade;
            set => SetProperty(ref _selectedShapePositionToleranceGrade, value);
        }

        #endregion

        #region 命令

        public ICommand PreviousCommand { get; }
        public ICommand NextCommand { get; }
        public ICommand AddParameterCommand { get; }
        public ICommand DeleteParameterCommand { get; }

        #endregion

        #region 方法

        private void GoPrevious()
        {
            // 上一步逻辑
        }

        private void GoNext()
        {
            // 下一步逻辑（开始AI推理）
        }

        private void AddParameter()
        {
            // 添加参数逻辑
        }

        private void DeleteParameter()
        {
            // 删除参数逻辑
        }

        #endregion
    }
}
