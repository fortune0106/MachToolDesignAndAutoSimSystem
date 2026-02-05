using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace MainPage.Models
{
    public class MachineErrors : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        // X轴几何误差
        private double _dxX;  // X向位移误差
        private double _dyX;  // Y向位移误差
        private double _dzX;  // Z向位移误差
        private double _exX;  // 绕X轴转角误差
        private double _eyX;  // 绕Y轴转角误差
        private double _ezX;  // 绕Z轴转角误差

        // Z轴几何误差
        private double _dxZ;
        private double _dyZ;
        private double _dzZ;
        private double _exZ;
        private double _eyZ;
        private double _ezZ;
        private double _szx;  // 垂直度误差

        // A轴几何误差
        private double _dxA;
        private double _dyA;
        private double _dzA;
        private double _exA;
        private double _eyA;
        private double _ezA;
        private double _dAy;
        private double _dAz;
        private double _betaAz;
        private double _gammaAy;

        // Y轴几何误差
        private double _dxY;
        private double _dyY;
        private double _dzY;
        private double _exY;
        private double _eyY;
        private double _ezY;
        private double _syx;
        private double _syz;

        // C轴几何误差
        private double _dxC;
        private double _dyC;
        private double _dzC;
        private double _exC;
        private double _eyC;
        private double _ezC;
        private double _dCx;
        private double _dCy;
        private double _alphaCy;
        private double _betaCx;

        // X轴几何误差属性
        public double DxX
        {
            get => _dxX;
            set => SetField(ref _dxX, value);
        }

        public double DyX
        {
            get => _dyX;
            set => SetField(ref _dyX, value);
        }

        public double DzX
        {
            get => _dzX;
            set => SetField(ref _dzX, value);
        }

        public double ExX
        {
            get => _exX;
            set => SetField(ref _exX, value);
        }

        public double EyX
        {
            get => _eyX;
            set => SetField(ref _eyX, value);
        }

        public double EzX
        {
            get => _ezX;
            set => SetField(ref _ezX, value);
        }

        // Z轴几何误差属性
        public double DxZ
        {
            get => _dxZ;
            set => SetField(ref _dxZ, value);
        }

        public double DyZ
        {
            get => _dyZ;
            set => SetField(ref _dyZ, value);
        }

        public double DzZ
        {
            get => _dzZ;
            set => SetField(ref _dzZ, value);
        }

        public double ExZ
        {
            get => _exZ;
            set => SetField(ref _exZ, value);
        }

        public double EyZ
        {
            get => _eyZ;
            set => SetField(ref _eyZ, value);
        }

        public double EzZ
        {
            get => _ezZ;
            set => SetField(ref _ezZ, value);
        }

        public double Szx
        {
            get => _szx;
            set => SetField(ref _szx, value);
        }

        // A轴几何误差属性
        public double DxA
        {
            get => _dxA;
            set => SetField(ref _dxA, value);
        }

        public double DyA
        {
            get => _dyA;
            set => SetField(ref _dyA, value);
        }

        public double DzA
        {
            get => _dzA;
            set => SetField(ref _dzA, value);
        }

        public double ExA
        {
            get => _exA;
            set => SetField(ref _exA, value);
        }

        public double EyA
        {
            get => _eyA;
            set => SetField(ref _eyA, value);
        }

        public double EzA
        {
            get => _ezA;
            set => SetField(ref _ezA, value);
        }

        public double DAy
        {
            get => _dAy;
            set => SetField(ref _dAy, value);
        }

        public double DAz
        {
            get => _dAz;
            set => SetField(ref _dAz, value);
        }

        public double BetaAz
        {
            get => _betaAz;
            set => SetField(ref _betaAz, value);
        }

        public double GammaAy
        {
            get => _gammaAy;
            set => SetField(ref _gammaAy, value);
        }

        // Y轴几何误差属性
        public double DxY
        {
            get => _dxY;
            set => SetField(ref _dxY, value);
        }

        public double DyY
        {
            get => _dyY;
            set => SetField(ref _dyY, value);
        }

        public double DzY
        {
            get => _dzY;
            set => SetField(ref _dzY, value);
        }

        public double ExY
        {
            get => _exY;
            set => SetField(ref _exY, value);
        }

        public double EyY
        {
            get => _eyY;
            set => SetField(ref _eyY, value);
        }

        public double EzY
        {
            get => _ezY;
            set => SetField(ref _ezY, value);
        }

        public double Syx
        {
            get => _syx;
            set => SetField(ref _syx, value);
        }

        public double Syz
        {
            get => _syz;
            set => SetField(ref _syz, value);
        }

        // C轴几何误差属性
        public double DxC
        {
            get => _dxC;
            set => SetField(ref _dxC, value);
        }

        public double DyC
        {
            get => _dyC;
            set => SetField(ref _dyC, value);
        }

        public double DzC
        {
            get => _dzC;
            set => SetField(ref _dzC, value);
        }

        public double ExC
        {
            get => _exC;
            set => SetField(ref _exC, value);
        }

        public double EyC
        {
            get => _eyC;
            set => SetField(ref _eyC, value);
        }

        public double EzC
        {
            get => _ezC;
            set => SetField(ref _ezC, value);
        }

        public double DCx
        {
            get => _dCx;
            set => SetField(ref _dCx, value);
        }

        public double DCy
        {
            get => _dCy;
            set => SetField(ref _dCy, value);
        }

        public double AlphaCy
        {
            get => _alphaCy;
            set => SetField(ref _alphaCy, value);
        }

        public double BetaCx
        {
            get => _betaCx;
            set => SetField(ref _betaCx, value);
        }

        /// <summary>
        /// 获取所有误差参数的字典表示（用于调试或显示）
        /// </summary>
        public System.Collections.Generic.Dictionary<string, double> GetAllErrors()
        {
            return new System.Collections.Generic.Dictionary<string, double>
            {
                // X轴
                { "DxX", DxX }, { "DyX", DyX }, { "DzX", DzX },
                { "ExX", ExX }, { "EyX", EyX }, { "EzX", EzX },
                
                // Z轴
                { "DxZ", DxZ }, { "DyZ", DyZ }, { "DzZ", DzZ },
                { "ExZ", ExZ }, { "EyZ", EyZ }, { "EzZ", EzZ },
                { "Szx", Szx },
                
                // A轴
                { "DxA", DxA }, { "DyA", DyA }, { "DzA", DzA },
                { "ExA", ExA }, { "EyA", EyA }, { "EzA", EzA },
                { "DAy", DAy }, { "DAz", DAz },
                { "BetaAz", BetaAz }, { "GammaAy", GammaAy },
                
                // Y轴
                { "DxY", DxY }, { "DyY", DyY }, { "DzY", DzY },
                { "ExY", ExY }, { "EyY", EyY }, { "EzY", EzY },
                { "Syx", Syx }, { "Syz", Syz },
                
                // C轴
                { "DxC", DxC }, { "DyC", DyC }, { "DzC", DzC },
                { "ExC", ExC }, { "EyC", EyC }, { "EzC", EzC },
                { "DCx", DCx }, { "DCy", DCy },
                { "AlphaCy", AlphaCy }, { "BetaCx", BetaCx }
            };
        }

        /// <summary>
        /// 设置所有误差参数为零（用于重置）
        /// </summary>
        public void ResetToZero()
        {
            // X轴
            DxX = 0; DyX = 0; DzX = 0;
            ExX = 0; EyX = 0; EzX = 0;

            // Z轴
            DxZ = 0; DyZ = 0; DzZ = 0;
            ExZ = 0; EyZ = 0; EzZ = 0;
            Szx = 0;

            // A轴
            DxA = 0; DyA = 0; DzA = 0;
            ExA = 0; EyA = 0; EzA = 0;
            DAy = 0; DAz = 0;
            BetaAz = 0; GammaAy = 0;

            // Y轴
            DxY = 0; DyY = 0; DzY = 0;
            ExY = 0; EyY = 0; EzY = 0;
            Syx = 0; Syz = 0;

            // C轴
            DxC = 0; DyC = 0; DzC = 0;
            ExC = 0; EyC = 0; EzC = 0;
            DCx = 0; DCy = 0;
            AlphaCy = 0; BetaCx = 0;
        }

        /// <summary>
        /// 设置所有误差参数为典型值（用于快速设置）
        /// </summary>
        public void SetToTypicalValues()
        {
            // X轴
            DxX = 0.001;
            DyX = 0.0005;
            DzX = 0.0008;
            ExX = 0.00001;
            EyX = 0.00002;
            EzX = 0.000015;

            // Z轴
            DxZ = 0.0005;
            DyZ = 0.0003;
            DzZ = 0.0006;
            ExZ = 0.000008;
            EyZ = 0.000012;
            EzZ = 0.00001;
            Szx = 0.0001;

            // A轴
            DxA = 0.0004;
            DyA = 0.0003;
            DzA = 0.0005;
            ExA = 0.000007;
            EyA = 0.000009;
            EzA = 0.000008;
            DAy = 0.0002;
            DAz = 0.0003;
            BetaAz = 0.000005;
            GammaAy = 0.000004;

            // Y轴
            DxY = 0.0006;
            DyY = 0.0004;
            DzY = 0.0007;
            ExY = 0.000009;
            EyY = 0.000011;
            EzY = 0.00001;
            Syx = 0.00015;
            Syz = 0.00012;

            // C轴
            DxC = 0.0003;
            DyC = 0.0002;
            DzC = 0.0004;
            ExC = 0.000006;
            EyC = 0.000008;
            EzC = 0.000007;
            DCx = 0.0001;
            DCy = 0.0002;
            AlphaCy = 0.000003;
            BetaCx = 0.000004;
        }

        /// <summary>
        /// 获取指定轴的误差参数
        /// </summary>
        /// <param name="axis">轴名称：X, Z, A, Y, C</param>
        /// <returns>误差参数字典</returns>
        public System.Collections.Generic.Dictionary<string, double> GetAxisErrors(string axis)
        {
            var result = new System.Collections.Generic.Dictionary<string, double>();

            switch (axis.ToUpper())
            {
                case "X":
                    result.Add("DxX", DxX);
                    result.Add("DyX", DyX);
                    result.Add("DzX", DzX);
                    result.Add("ExX", ExX);
                    result.Add("EyX", EyX);
                    result.Add("EzX", EzX);
                    break;

                case "Z":
                    result.Add("DxZ", DxZ);
                    result.Add("DyZ", DyZ);
                    result.Add("DzZ", DzZ);
                    result.Add("ExZ", ExZ);
                    result.Add("EyZ", EyZ);
                    result.Add("EzZ", EzZ);
                    result.Add("Szx", Szx);
                    break;

                case "A":
                    result.Add("DxA", DxA);
                    result.Add("DyA", DyA);
                    result.Add("DzA", DzA);
                    result.Add("ExA", ExA);
                    result.Add("EyA", EyA);
                    result.Add("EzA", EzA);
                    result.Add("DAy", DAy);
                    result.Add("DAz", DAz);
                    result.Add("BetaAz", BetaAz);
                    result.Add("GammaAy", GammaAy);
                    break;

                case "Y":
                    result.Add("DxY", DxY);
                    result.Add("DyY", DyY);
                    result.Add("DzY", DzY);
                    result.Add("ExY", ExY);
                    result.Add("EyY", EyY);
                    result.Add("EzY", EzY);
                    result.Add("Syx", Syx);
                    result.Add("Syz", Syz);
                    break;

                case "C":
                    result.Add("DxC", DxC);
                    result.Add("DyC", DyC);
                    result.Add("DzC", DzC);
                    result.Add("ExC", ExC);
                    result.Add("EyC", EyC);
                    result.Add("EzC", EzC);
                    result.Add("DCx", DCx);
                    result.Add("DCy", DCy);
                    result.Add("AlphaCy", AlphaCy);
                    result.Add("BetaCx", BetaCx);
                    break;
            }

            return result;
        }

        /// <summary>
        /// 根据MATLAB变量名获取误差值
        /// </summary>
        /// <param name="variableName">MATLAB变量名，如"DxX", "Szx"等</param>
        /// <returns>误差值</returns>
        public double GetErrorByVariableName(string variableName)
        {
            switch (variableName)
            {
                // X轴
                case "DxX": return DxX;
                case "DyX": return DyX;
                case "DzX": return DzX;
                case "ExX": return ExX;
                case "EyX": return EyX;
                case "EzX": return EzX;

                // Z轴
                case "DxZ": return DxZ;
                case "DyZ": return DyZ;
                case "DzZ": return DzZ;
                case "ExZ": return ExZ;
                case "EyZ": return EyZ;
                case "EzZ": return EzZ;
                case "Szx": return Szx;

                // A轴
                case "DxA": return DxA;
                case "DyA": return DyA;
                case "DzA": return DzA;
                case "ExA": return ExA;
                case "EyA": return EyA;
                case "EzA": return EzA;
                case "DAy": return DAy;
                case "DAz": return DAz;
                case "BetaAz": return BetaAz;
                case "GammaAy": return GammaAy;

                // Y轴
                case "DxY": return DxY;
                case "DyY": return DyY;
                case "DzY": return DzY;
                case "ExY": return ExY;
                case "EyY": return EyY;
                case "EzY": return EzY;
                case "Syx": return Syx;
                case "Syz": return Syz;

                // C轴
                case "DxC": return DxC;
                case "DyC": return DyC;
                case "DzC": return DzC;
                case "ExC": return ExC;
                case "EyC": return EyC;
                case "EzC": return EzC;
                case "DCx": return DCx;
                case "DCy": return DCy;
                case "AlphaCy": return AlphaCy;
                case "BetaCx": return BetaCx;

                default:
                    throw new System.ArgumentException($"未知的误差变量名: {variableName}");
            }
        }

        /// <summary>
        /// 根据MATLAB变量名设置误差值
        /// </summary>
        /// <param name="variableName">MATLAB变量名</param>
        /// <param name="value">误差值</param>
        public void SetErrorByVariableName(string variableName, double value)
        {
            switch (variableName)
            {
                // X轴
                case "DxX": DxX = value; break;
                case "DyX": DyX = value; break;
                case "DzX": DzX = value; break;
                case "ExX": ExX = value; break;
                case "EyX": EyX = value; break;
                case "EzX": EzX = value; break;

                // Z轴
                case "DxZ": DxZ = value; break;
                case "DyZ": DyZ = value; break;
                case "DzZ": DzZ = value; break;
                case "ExZ": ExZ = value; break;
                case "EyZ": EyZ = value; break;
                case "EzZ": EzZ = value; break;
                case "Szx": Szx = value; break;

                // A轴
                case "DxA": DxA = value; break;
                case "DyA": DyA = value; break;
                case "DzA": DzA = value; break;
                case "ExA": ExA = value; break;
                case "EyA": EyA = value; break;
                case "EzA": EzA = value; break;
                case "DAy": DAy = value; break;
                case "DAz": DAz = value; break;
                case "BetaAz": BetaAz = value; break;
                case "GammaAy": GammaAy = value; break;

                // Y轴
                case "DxY": DxY = value; break;
                case "DyY": DyY = value; break;
                case "DzY": DzY = value; break;
                case "ExY": ExY = value; break;
                case "EyY": EyY = value; break;
                case "EzY": EzY = value; break;
                case "Syx": Syx = value; break;
                case "Syz": Syz = value; break;

                // C轴
                case "DxC": DxC = value; break;
                case "DyC": DyC = value; break;
                case "DzC": DzC = value; break;
                case "ExC": ExC = value; break;
                case "EyC": EyC = value; break;
                case "EzC": EzC = value; break;
                case "DCx": DCx = value; break;
                case "DCy": DCy = value; break;
                case "AlphaCy": AlphaCy = value; break;
                case "BetaCx": BetaCx = value; break;

                default:
                    throw new System.ArgumentException($"未知的误差变量名: {variableName}");
            }
        }

        // INotifyPropertyChanged 支持方法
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
        public MachineErrors Clone()
        {
            var clone = new MachineErrors();

            // 使用反射自动复制所有属性
            var properties = typeof(MachineErrors).GetProperties();
            foreach (var prop in properties)
            {
                if (prop.CanWrite && prop.CanRead)
                {
                    prop.SetValue(clone, prop.GetValue(this));
                }
            }

            return clone;
        }
    }
}