using System;

namespace MainPage.Algorithms
{
    /// <summary>
    /// 齿轮加工误差模型
    /// </summary>
    public static class GearErrorModelService
    {
        /// <summary>
        /// 齿距误差模型
        /// Fp ≈ r·θc + Δx/m + δs
        /// </summary>
        public static double PitchError(double module,int teeth,double cAxisArcSec,double xAxisError,double spindleRunout)
        {
            double radius = module * teeth / 2.0;

            // arcsec → rad
            double theta = cAxisArcSec * Math.PI / (180.0 * 3600.0);

            return radius * theta + xAxisError / module + spindleRunout;
        }
    }
}
