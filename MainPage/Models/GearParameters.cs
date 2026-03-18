// GearParameters.cs
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace MainPage.Models
{
    public class GearParameters : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        private double _module;                    // 模数 mn (mm)
        private int _teethNumber;                   // 齿数 z
        private double _profileShiftCoefficient;    // 变位系数 xn
        private int _gearType;                    // 齿轮性质（可选项）
        private double _faceWidth;                    // 齿宽 b (mm)
        private double _helixAngle;                   // 螺旋角 β (°)
        private double _normalPressureAngle;          // 法向压力角 an (°)
        private double _addendumCoefficient;           // 齿顶高系数 ha*
        private double _clearanceCoefficient;          // 顶隙系数 hc*

        // 保留原有的机床精度参数
        private double _cAxisAccuracy;
        private double _xAxisRepeat;
        private double _spindleRunout;
        private double _targetPitchError;

        // 新参数属性
        public double Module
        {
            get => _module;
            set => SetField(ref _module, value);
        }

        public int TeethNumber
        {
            get => _teethNumber;
            set => SetField(ref _teethNumber, value);
        }

        public double ProfileShiftCoefficient
        {
            get => _profileShiftCoefficient;
            set => SetField(ref _profileShiftCoefficient, value);
        }

        public int GearType
        {
            get => _gearType;
            set => SetField(ref _gearType, value);
        }

        public double FaceWidth
        {
            get => _faceWidth;
            set => SetField(ref _faceWidth, value);
        }

        public double HelixAngle
        {
            get => _helixAngle;
            set => SetField(ref _helixAngle, value);
        }

        public double NormalPressureAngle
        {
            get => _normalPressureAngle;
            set => SetField(ref _normalPressureAngle, value);
        }

        public double AddendumCoefficient
        {
            get => _addendumCoefficient;
            set => SetField(ref _addendumCoefficient, value);
        }

        public double ClearanceCoefficient
        {
            get => _clearanceCoefficient;
            set => SetField(ref _clearanceCoefficient, value);
        }

        // 保留原有精度参数
        public double CAxisAccuracy
        {
            get => _cAxisAccuracy;
            set => SetField(ref _cAxisAccuracy, value);
        }

        public double XAxisRepeat
        {
            get => _xAxisRepeat;
            set => SetField(ref _xAxisRepeat, value);
        }

        public double SpindleRunout
        {
            get => _spindleRunout;
            set => SetField(ref _spindleRunout, value);
        }

        public double TargetPitchError
        {
            get => _targetPitchError;
            set => SetField(ref _targetPitchError, value);
        }

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        protected bool SetField<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
        {
            if (Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        public GearParameters Clone()
        {
            return new GearParameters
            {
                Module = this.Module,
                TeethNumber = this.TeethNumber,
                ProfileShiftCoefficient = this.ProfileShiftCoefficient,
                GearType = this.GearType,
                FaceWidth = this.FaceWidth,
                HelixAngle = this.HelixAngle,
                NormalPressureAngle = this.NormalPressureAngle,
                AddendumCoefficient = this.AddendumCoefficient,
                ClearanceCoefficient = this.ClearanceCoefficient,
                CAxisAccuracy = this.CAxisAccuracy,
                XAxisRepeat = this.XAxisRepeat,
                SpindleRunout = this.SpindleRunout,
                TargetPitchError = this.TargetPitchError
            };
        }
    }
}