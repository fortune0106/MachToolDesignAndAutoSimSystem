using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MainPage.Models
{
    // 权重参数类
    public class WeightParameters
    {
        public double PositionWeight { get; set; }
        public double AngleWeight { get; set; }
        public double CostWeight { get; set; }

        public bool IsValid()
        {
            double sum = PositionWeight + AngleWeight + CostWeight;
            return Math.Abs(sum - 1.0) < 0.01;
        }
    }
}
