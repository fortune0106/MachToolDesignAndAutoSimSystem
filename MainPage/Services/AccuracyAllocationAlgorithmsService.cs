using System;
using System.Collections.Generic;
using System.Linq;

namespace MainPage.Algorithms
{
    /// <summary>
    /// 精度分配算法全集
    /// </summary>
    public static class AccuracyAllocationAlgorithmsService
    {
        /* =====================================================
         * 1️⃣ 等分法
         * =====================================================*/
        public static List<AllocationResult> EqualAllocation(double targetError,List<ErrorSource> sources)
        {
            double each = targetError / sources.Count;

            return sources.Select(s => new AllocationResult
            {
                Name = s.Name,
                AllocatedError = each
            }).ToList();
        }

        /* =====================================================
         * 2️⃣ 加权分配法（最常用）
         * =====================================================*/
        public static List<AllocationResult> WeightedAllocation(double targetError,List<ErrorSource> sources)
        {
            double sumWeight = sources.Sum(s => s.Weight);

            return sources.Select(s => new AllocationResult
            {
                Name = s.Name,
                AllocatedError = targetError * s.Weight / sumWeight
            }).ToList();
        }

        /* =====================================================
         * 3️⃣ 均方根分配法（RSS / ISO）
         * =====================================================*/
        public static List<AllocationResult> RSSAllocation(double targetError,List<ErrorSource> sources)
        {
            double sumFactor = sources.Sum(s => s.Weight);

            return sources.Select(s => new AllocationResult
            {
                Name = s.Name,
                AllocatedError = Math.Sqrt(s.Weight / sumFactor) * targetError
            }).ToList();
        }

        /* =====================================================
         * 4️⃣ 灵敏度分配法（高端机床）
         * =====================================================*/
        public static List<AllocationResult> SensitivityAllocation(double targetError,List<ErrorSource> sources)
        {
            // Σ(Si²)
            double sumSq = sources.Sum(s => s.Sensitivity * s.Sensitivity);

            return sources.Select(s =>
            {
                double wi = (s.Sensitivity * s.Sensitivity) / sumSq;

                // RSS 逆向分配公式
                double allocated =
                    (targetError / s.Sensitivity) * Math.Sqrt(wi);

                return new AllocationResult
                {
                    Name = s.Name,
                    AllocatedError = allocated
                };
            }).ToList();
        }

        /* =====================================================
         * 5️⃣ 约束修正分配（工程改造）
         * =====================================================*/
        public static List<AllocationResult> ConstrainedAllocation(double targetError,List<ErrorSource> sources)
        {
            var results = WeightedAllocation(targetError, sources);

            foreach (var r in results)
            {
                var src = sources.First(s => s.Name == r.Name);

                if (r.AllocatedError < src.Min)
                    r.AllocatedError = src.Min;
                else if (r.AllocatedError > src.Max)
                    r.AllocatedError = src.Max;
            }

            return results;
        }

        /* =====================================================
         * 6️⃣ 经验修正
         * =====================================================*/
        public static void ApplyExperienceFactor(List<AllocationResult> results,double factor)
        {
            foreach (var r in results)
            {
                r.AllocatedError *= factor;
            }
        }
    }
}
