// GearParameters.cs
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace MainPage.Models
{
    public class GearParameters : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        private int _gearAccuracyGrade;
        private double _module;
        private int _teethNumber;
        private double _cAxisAccuracy;
        private double _xAxisRepeat;
        private double _spindleRunout;
        private double _targetPitchError;

        public int GearAccuracyGrade
        {
            get => _gearAccuracyGrade;
            set => SetField(ref _gearAccuracyGrade, value);
        }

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
                GearAccuracyGrade = this.GearAccuracyGrade,
                Module = this.Module,
                TeethNumber = this.TeethNumber,
                TargetPitchError = this.TargetPitchError,
                XAxisRepeat = this.XAxisRepeat,
                CAxisAccuracy = this.CAxisAccuracy,
                SpindleRunout = this.SpindleRunout
            };
        }
    }
}