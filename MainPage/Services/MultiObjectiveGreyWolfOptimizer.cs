using MainPage.Models;
using MainPage.Services;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MainPage.Services
{
    /// <summary>
    /// 多目标灰狼优化算法 - 求解Pareto最优解集
    /// 对应MATLAB的tolerance_design_plan_calculate1.m
    /// </summary>
    public class MultiObjectiveGreyWolfOptimizer
    {
        // 优化参数
        private int nWolves;                // 狼群数目
        private int nIterations;             // 迭代次数
        private int nObjectives = 3;          // 目标函数数 (位置精度, 角度精度, 成本)
        private int nVariables;                // 决策变量数目 (公差变量个数)
        private double[] lowerBounds;          // 下界
        private double[] upperBounds;          // 上界
        private double[] nominalTolerances;    // 名义公差值
        private double toleranceVariation;      // 公差变化范围 (±15%)
        private double kValue;                  // 制造随机性常数
        private int archiveMaxSize;              // Pareto存档最大容量
        private WeightParameters _weights;

        // 齿面参数
        private double uVal;
        private double thetaVal;
        private double[,] positionBounds;   // 位置约束范围 [5,2]

        // 误差计算器
        private GearfaceErrorCalculator errorCalculator;

        // 优化结果
        public double[,] ParetoFront { get; private set; }      // Pareto前沿目标值 [n_pareto, 3]
        public double[,] ParetoSet { get; private set; }        // Pareto解集 [n_pareto, n_vars]
        public double[,] ParetoPosIp { get; private set; }      // 最坏位置（位置误差）
        public double[,] ParetoPosIa { get; private set; }      // 最坏位置（角度误差）

        // 随机数生成器
        private Random random = new Random();

        public MultiObjectiveGreyWolfOptimizer(
            int nWolves = 100,
            int nIterations = 800,
            int archiveMaxSize = 100,
            double toleranceVariation = 0.15,
            WeightParameters weights = null)
        {
            this.nWolves = nWolves;
            this.nIterations = nIterations;
            this.archiveMaxSize = archiveMaxSize;
            this.toleranceVariation = toleranceVariation;
            _weights = weights ?? new WeightParameters
            {
                PositionWeight = 0.33,
                AngleWeight = 0.33,
                CostWeight = 0.34
            };
        }

        /// <summary>
        /// 初始化优化器
        /// </summary>
        public void Initialize(
            double[] nominalTolerances,
            double[] lowerBounds,
            double[] upperBounds,
            double kValue,
            double uVal,
            double thetaVal,
            double[,] positionBounds,
            GearfaceErrorCalculator errorCalculator)
        {
            this.nominalTolerances = nominalTolerances;
            this.lowerBounds = lowerBounds;
            this.upperBounds = upperBounds;
            this.kValue = kValue;
            this.uVal = uVal;
            this.thetaVal = thetaVal;
            this.positionBounds = positionBounds;
            this.errorCalculator = errorCalculator;

            nVariables = nominalTolerances.Length;
        }

        /// <summary>
        /// 执行优化
        /// </summary>
        public void Optimize()
        {
            Console.WriteLine("开始多目标灰狼优化...");
            var watch = System.Diagnostics.Stopwatch.StartNew();

            // 1. 初始化狼群位置
            double[,] wolvesPosition = InitializeWolvesPosition();
            double[,] objectValues = new double[nWolves, nObjectives];
            double[,] posMaxIpAll = new double[nWolves, 5];   // 位置误差最大时的位置
            double[,] posMaxIaAll = new double[nWolves, 5];   // 角度误差最大时的位置

            // 2. 评估初始狼群
            Console.WriteLine("初始化阶段...");
            for (int i = 0; i < nWolves; i++)
            {
                if ((i + 1) % 10 == 0 || i == 0)
                    Console.WriteLine($"  评估第 {i + 1}/{nWolves} 个精度方案...");

                double[] tVal = GetRow(wolvesPosition, i);

                // 内层优化：找到最坏情况下的位置和角度误差
                var (maxIp, maxIa, posMaxIp, posMaxIa) = InnerOptimization(tVal);

                double cost = CalculateCost(tVal);

                SetRow(objectValues, i, new double[] { maxIp, maxIa, cost });
                SetRow(posMaxIpAll, i, posMaxIp);
                SetRow(posMaxIaAll, i, posMaxIa);
            }

            // 3. 初始化Pareto前沿
            (ParetoFront, ParetoSet) = UpdateParetoFront(objectValues, wolvesPosition);

            // 同步Pareto解的最坏位置
            var (paretoPosIp, paretoPosIa) = SyncParetoPositions(
                ParetoSet, wolvesPosition, posMaxIpAll, posMaxIaAll);

            // 4. 主迭代循环
            for (int iter = 0; iter < nIterations; iter++)
            {
                double a = 2 - iter * (2.0 / nIterations); // 线性递减系数

                // 从Pareto前沿中选择Alpha, Beta, Delta
                var leaders = SelectLeaders(ParetoFront, ParetoSet);

                // 更新每只狼的位置
                for (int i = 0; i < nWolves; i++)
                {
                    // 计算新位置
                    double[] newPosition = CalculateNewPosition(
                        wolvesPosition, i, leaders.alpha, leaders.beta, leaders.delta, a);

                    // 边界处理
                    newPosition = ApplyBounds(newPosition);

                    // 评估新方案
                    var (newMaxIp, newMaxIa, newPosMaxIp, newPosMaxIa) = InnerOptimization(newPosition);
                    double newCost = CalculateCost(newPosition);
                    double[] newObjectives = new double[] { newMaxIp, newMaxIa, newCost };

                    // 基于Pareto支配更新
                    double[] currentObjectives = GetRow(objectValues, i);
                    if (Dominates(newObjectives, currentObjectives))
                    {
                        SetRow(wolvesPosition, i, newPosition);
                        SetRow(objectValues, i, newObjectives);
                        SetRow(posMaxIpAll, i, newPosMaxIp);
                        SetRow(posMaxIaAll, i, newPosMaxIa);
                    }
                }

                // 更新Pareto前沿
                var allObj = MergeArrays(objectValues, ParetoFront);
                var allPos = MergeArrays(wolvesPosition, ParetoSet);
                var allPosIp = MergeArrays(posMaxIpAll, paretoPosIp);
                var allPosIa = MergeArrays(posMaxIaAll, paretoPosIa);

                var (newParetoFront, newParetoSet) = UpdateParetoFront(allObj, allPos);

                // 同步更新最坏位置
                var (newParetoPosIp, newParetoPosIa) = SyncParetoPositions(
                    newParetoSet, allPos, allPosIp, allPosIa);

                // 存档裁剪（基于拥挤距离）
                if (newParetoFront.GetLength(0) > archiveMaxSize)
                {
                    (newParetoFront, newParetoSet, newParetoPosIp, newParetoPosIa) =
                        PruneArchiveByCrowding(newParetoFront, newParetoSet, newParetoPosIp, newParetoPosIa);
                }

                // 更新存档
                ParetoFront = newParetoFront;
                ParetoSet = newParetoSet;
                paretoPosIp = newParetoPosIp;
                paretoPosIa = newParetoPosIa;

                if ((iter + 1) % 50 == 0)
                    Console.WriteLine($"Iteration {iter + 1}/{nIterations} completed, Pareto Solutions: {ParetoFront.GetLength(0)}");
            }

            // 保存最终Pareto解的最坏位置
            ParetoPosIp = paretoPosIp;
            ParetoPosIa = paretoPosIa;

            watch.Stop();
            Console.WriteLine($"最终Pareto解的数量: {ParetoFront.GetLength(0)}");
            Console.WriteLine($"优化完成，耗时: {watch.Elapsed.TotalSeconds.ToString("F2")} 秒");
        }

        /// <summary>
        /// 计算Pareto最优解在初始公差下的齿面误差
        /// </summary>
        public (double[] positionErrors, double[] angleErrors) CalculateErrorsWithInitialTolerances()
        {
            int nPareto = ParetoSet.GetLength(0);
            double[] positionErrors = new double[nPareto];
            double[] angleErrors = new double[nPareto];

            Console.WriteLine("\n计算 Pareto 最优解对应的最坏位置在初始公差下的齿面误差...");

            for (int i = 0; i < nPareto; i++)
            {
                double[] tNominal = nominalTolerances;
                double[] posIp = GetRow(ParetoPosIp, i);
                double[] posIa = GetRow(ParetoPosIa, i);

                double[] errorVecIp = errorCalculator.Calculate(
                    tNominal, kValue, posIp, uVal, thetaVal);

                double[] errorVecIa = errorCalculator.Calculate(
                    tNominal, kValue, posIa, uVal, thetaVal);

                positionErrors[i] = Norm(errorVecIp.Take(3).ToArray());
                angleErrors[i] = Norm(errorVecIa.Skip(3).Take(3).ToArray());
            }

            Console.WriteLine("计算完成...");
            return (positionErrors, angleErrors);
        }

        #region 私有辅助方法

        /// <summary>
        /// 初始化狼群位置 - 在上下界之间均匀随机采样
        /// </summary>
        private double[,] InitializeWolvesPosition()
        {
            double[,] positions = new double[nWolves, nVariables];

            for (int i = 0; i < nWolves; i++)
            {
                for (int j = 0; j < nVariables; j++)
                {
                    positions[i, j] = lowerBounds[j] +
                        (upperBounds[j] - lowerBounds[j]) * random.NextDouble();
                }
            }
            return positions;
        }

        /// <summary>
        /// 内层优化：找到最坏情况下的位置
        /// 对应MATLAB的inner_optimization.m
        /// </summary>
        private (double maxIp, double maxIa, double[] posMaxIp, double[] posMaxIa)
            InnerOptimization(double[] toleranceValues)
        {
            int nSamples = 100;
            int nDims = positionBounds.GetLength(0);

            // 生成采样点（拉丁超立方采样）
            double[,] samples = LatinHypercubeSampling(nSamples, nDims);

            double maxIp = double.MinValue;
            double maxIa = double.MinValue;
            double[] bestPosIp = new double[nDims];
            double[] bestPosIa = new double[nDims];

            for (int k = 0; k < nSamples; k++)
            {
                double[] currentPos = new double[nDims];
                for (int d = 0; d < nDims; d++)
                {
                    currentPos[d] = samples[k, d];
                }

                double[] errorVec = errorCalculator.Calculate(
                    toleranceValues, kValue, currentPos, uVal, thetaVal);

                double ip = Norm(errorVec, 0, 3);  // 位置误差模
                double ia = Norm(errorVec, 3, 3);  // 角度误差模

                if (ip > maxIp)
                {
                    maxIp = ip;
                    Array.Copy(currentPos, bestPosIp, nDims);
                }
                if (ia > maxIa)
                {
                    maxIa = ia;
                    Array.Copy(currentPos, bestPosIa, nDims);
                }
            }

            return (maxIp, maxIa, bestPosIp, bestPosIa);
        }

        /// <summary>
        /// 拉丁超立方采样
        /// </summary>
        private double[,] LatinHypercubeSampling(int nSamples, int nDims)
        {
            double[,] samples = new double[nSamples, nDims];

            for (int dim = 0; dim < nDims; dim++)
            {
                // 生成区间 [0,1) 内的随机分层
                double[] intervals = new double[nSamples];
                for (int i = 0; i < nSamples; i++)
                {
                    intervals[i] = (i + random.NextDouble()) / nSamples;
                }

                // 随机打乱
                Shuffle(intervals);

                double lower = positionBounds[dim, 0];
                double upper = positionBounds[dim, 1];
                double range = upper - lower;

                for (int i = 0; i < nSamples; i++)
                {
                    samples[i, dim] = lower + intervals[i] * range;
                }
            }

            return samples;
        }

        private void Shuffle(double[] array)
        {
            for (int i = array.Length - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                double temp = array[i];
                array[i] = array[j];
                array[j] = temp;
            }
        }

        /// <summary>
        /// 成本计算 - 调用CostCalculator
        /// </summary>
        private double CalculateCost(double[] toleranceValues)
        {
            return CostCalculator.CalculateCost(toleranceValues);
        }

        /// <summary>
        /// 更新Pareto前沿 - 筛选非支配解
        /// </summary>
        private (double[,] newFront, double[,] newSet) UpdateParetoFront(
            double[,] objectives, double[,] positions)
        {
            int n = objectives.GetLength(0);
            bool[] isDominated = new bool[n];

            for (int i = 0; i < n; i++)
            {
                if (isDominated[i]) continue;
                for (int j = 0; j < n; j++)
                {
                    if (i == j) continue;
                    if (Dominates(GetRow(objectives, j), GetRow(objectives, i)))
                    {
                        isDominated[i] = true;
                        break;
                    }
                }
            }

            int paretoCount = isDominated.Count(d => !d);
            double[,] paretoFront = new double[paretoCount, nObjectives];
            double[,] paretoSet = new double[paretoCount, nVariables];

            int idx = 0;
            for (int i = 0; i < n; i++)
            {
                if (!isDominated[i])
                {
                    SetRow(paretoFront, idx, GetRow(objectives, i));
                    SetRow(paretoSet, idx, GetRow(positions, i));
                    idx++;
                }
            }

            return (paretoFront, paretoSet);
        }

        /// <summary>
        /// 同步Pareto解的最坏位置
        /// </summary>
        private (double[,] posIp, double[,] posIa) SyncParetoPositions(
            double[,] paretoSet, double[,] allPos, double[,] allPosIp, double[,] allPosIa)
        {
            int nPareto = paretoSet.GetLength(0);
            double[,] paretoPosIp = new double[nPareto, 5];
            double[,] paretoPosIa = new double[nPareto, 5];

            for (int i = 0; i < nPareto; i++)
            {
                double[] paretoRow = GetRow(paretoSet, i);
                bool found = false;

                for (int j = 0; j < allPos.GetLength(0) && !found; j++)
                {
                    bool match = true;
                    for (int k = 0; k < nVariables; k++)
                    {
                        if (Math.Abs(paretoRow[k] - allPos[j, k]) > 1e-10)
                        {
                            match = false;
                            break;
                        }
                    }

                    if (match)
                    {
                        SetRow(paretoPosIp, i, GetRow(allPosIp, j));
                        SetRow(paretoPosIa, i, GetRow(allPosIa, j));
                        found = true;
                    }
                }

                if (!found)
                {
                    // 如果没找到，使用默认值
                    SetRow(paretoPosIp, i, new double[5]);
                    SetRow(paretoPosIa, i, new double[5]);
                }
            }

            return (paretoPosIp, paretoPosIa);
        }

        /// <summary>
        /// 从Pareto前沿中选择Alpha, Beta, Delta狼
        /// </summary>
        private (double[] alpha, double[] beta, double[] delta) SelectLeaders(
            double[,] paretoFront, double[,] paretoSet)
        {
            int n = paretoFront.GetLength(0);

            if (n < 3)
            {
                // 如果Pareto解少于3个，随机选择或复制
                double[] alpha = GetRow(paretoSet, 0);
                double[] beta = n > 1 ? GetRow(paretoSet, 1) : alpha;
                double[] delta = n > 2 ? GetRow(paretoSet, 2) : beta;
                return (alpha, beta, delta);
            }

            // 基于拥挤距离选择
            double[] crowding = CalculateCrowdingDistance(paretoFront);
            var indices = Enumerable.Range(0, n)
                .OrderByDescending(i => crowding[i])
                .ToArray();

            return (
                GetRow(paretoSet, indices[0]),
                GetRow(paretoSet, indices[1]),
                GetRow(paretoSet, indices[2])
            );
        }

        /// <summary>
        /// 计算拥挤距离
        /// </summary>
        private double[] CalculateCrowdingDistance(double[,] front)
        {
            int n = front.GetLength(0);
            int m = front.GetLength(1);
            double[] distance = new double[n];

            for (int obj = 0; obj < m; obj++)
            {
                var values = Enumerable.Range(0, n)
                    .Select(i => new { Index = i, Value = front[i, obj] })
                    .OrderBy(x => x.Value)
                    .ToArray();

                distance[values[0].Index] = double.PositiveInfinity;
                distance[values[n - 1].Index] = double.PositiveInfinity;

                double minVal = values[0].Value;
                double maxVal = values[n - 1].Value;
                double range = maxVal - minVal;

                for (int i = 1; i < n - 1; i++)
                {
                    if (range > 1e-10)
                    {
                        distance[values[i].Index] +=
                            (values[i + 1].Value - values[i - 1].Value) / range;
                    }
                }
            }

            return distance;
        }

        /// <summary>
        /// 基于拥挤距离裁剪存档
        /// </summary>
        private (double[,] front, double[,] set, double[,] posIp, double[,] posIa)
            PruneArchiveByCrowding(
            double[,] front, double[,] set, double[,] posIp, double[,] posIa)
        {
            int n = front.GetLength(0);
            double[] crowding = CalculateCrowdingDistance(front);

            var sortedIndices = Enumerable.Range(0, n)
                .OrderByDescending(i => crowding[i])
                .Take(archiveMaxSize)
                .ToArray();

            double[,] newFront = new double[archiveMaxSize, nObjectives];
            double[,] newSet = new double[archiveMaxSize, nVariables];
            double[,] newPosIp = new double[archiveMaxSize, 5];
            double[,] newPosIa = new double[archiveMaxSize, 5];

            for (int i = 0; i < archiveMaxSize; i++)
            {
                int idx = sortedIndices[i];
                SetRow(newFront, i, GetRow(front, idx));
                SetRow(newSet, i, GetRow(set, idx));
                SetRow(newPosIp, i, GetRow(posIp, idx));
                SetRow(newPosIa, i, GetRow(posIa, idx));
            }

            return (newFront, newSet, newPosIp, newPosIa);
        }

        /// <summary>
        /// 计算新位置（灰狼位置更新公式）
        /// </summary>
        private double[] CalculateNewPosition(
            double[,] wolvesPosition, int wolfIdx,
            double[] alphaPos, double[] betaPos, double[] deltaPos, double a)
        {
            int nVars = nVariables;

            // 与Alpha的距离和移动
            double[] r1 = RandomVector(nVars);
            double[] r2 = RandomVector(nVars);
            double[] A1 = r1.Select(r => 2 * a * r - a).ToArray();
            double[] C1 = r2.Select(r => 2 * r).ToArray();

            double[] D_alpha = new double[nVars];
            double[] X1 = new double[nVars];
            for (int j = 0; j < nVars; j++)
            {
                D_alpha[j] = Math.Abs(C1[j] * alphaPos[j] - wolvesPosition[wolfIdx, j]);
                X1[j] = alphaPos[j] - A1[j] * D_alpha[j];
            }

            // 与Beta的距离和移动
            r1 = RandomVector(nVars);
            r2 = RandomVector(nVars);
            double[] A2 = r1.Select(r => 2 * a * r - a).ToArray();
            double[] C2 = r2.Select(r => 2 * r).ToArray();

            double[] D_beta = new double[nVars];
            double[] X2 = new double[nVars];
            for (int j = 0; j < nVars; j++)
            {
                D_beta[j] = Math.Abs(C2[j] * betaPos[j] - wolvesPosition[wolfIdx, j]);
                X2[j] = betaPos[j] - A2[j] * D_beta[j];
            }

            // 与Delta的距离和移动
            r1 = RandomVector(nVars);
            r2 = RandomVector(nVars);
            double[] A3 = r1.Select(r => 2 * a * r - a).ToArray();
            double[] C3 = r2.Select(r => 2 * r).ToArray();

            double[] D_delta = new double[nVars];
            double[] X3 = new double[nVars];
            for (int j = 0; j < nVars; j++)
            {
                D_delta[j] = Math.Abs(C3[j] * deltaPos[j] - wolvesPosition[wolfIdx, j]);
                X3[j] = deltaPos[j] - A3[j] * D_delta[j];
            }

            // 新位置 = 三者的平均值
            double[] newPos = new double[nVars];
            for (int j = 0; j < nVars; j++)
            {
                newPos[j] = (X1[j] + X2[j] + X3[j]) / 3.0;
            }

            return newPos;
        }

        private double[] RandomVector(int length)
        {
            double[] vec = new double[length];
            for (int i = 0; i < length; i++)
                vec[i] = random.NextDouble();
            return vec;
        }

        /// <summary>
        /// 边界处理
        /// </summary>
        private double[] ApplyBounds(double[] position)
        {
            double[] bounded = new double[position.Length];
            for (int i = 0; i < position.Length; i++)
            {
                bounded[i] = Math.Max(position[i], lowerBounds[i]);
                bounded[i] = Math.Min(bounded[i], upperBounds[i]);
            }
            return bounded;
        }

        /// <summary>
        /// Pareto支配关系判断（最小化问题）
        /// </summary>
        private bool Dominates(double[] a, double[] b)
        {
            bool atLeastOneBetter = false;
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] > b[i]) return false; // 假设最小化问题
                if (a[i] < b[i]) atLeastOneBetter = true;
            }
            return atLeastOneBetter;
        }

        /// <summary>
        /// 计算向量范数
        /// </summary>
        private double Norm(double[] vector)
        {
            return Math.Sqrt(vector.Sum(x => x * x));
        }

        private double Norm(double[] vector, int start, int length)
        {
            double sum = 0;
            for (int i = 0; i < length; i++)
            {
                sum += vector[start + i] * vector[start + i];
            }
            return Math.Sqrt(sum);
        }

        // 矩阵辅助方法
        private double[] GetRow(double[,] matrix, int row)
        {
            int cols = matrix.GetLength(1);
            double[] result = new double[cols];
            for (int j = 0; j < cols; j++)
                result[j] = matrix[row, j];
            return result;
        }

        private void SetRow(double[,] matrix, int row, double[] values)
        {
            int cols = matrix.GetLength(1);
            for (int j = 0; j < cols; j++)
                matrix[row, j] = values[j];
        }

        private double[,] MergeArrays(double[,] a, double[,] b)
        {
            if (b == null || b.GetLength(0) == 0)
                return a;

            int rowsA = a.GetLength(0);
            int rowsB = b.GetLength(0);
            int cols = a.GetLength(1);
            double[,] result = new double[rowsA + rowsB, cols];

            for (int i = 0; i < rowsA; i++)
                for (int j = 0; j < cols; j++)
                    result[i, j] = a[i, j];

            for (int i = 0; i < rowsB; i++)
                for (int j = 0; j < cols; j++)
                    result[rowsA + i, j] = b[i, j];

            return result;
        }

        #endregion
    }
}