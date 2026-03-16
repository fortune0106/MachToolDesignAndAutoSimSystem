using System;
using System.Collections.Generic;
using System.Linq;

namespace MainPage.Services
{
    /// <summary>
    /// 精度分配方案综合评价与选择决策
    /// 对应MATLAB的Comprehensive_Evaluation_Pareto_Solution_Set2.m
    /// </summary>
    public class ComprehensiveEvaluator
    {
        private double[,] paretoFront;      // Pareto前沿解集 [m, 3] - [位置精度, 角度精度, 成本]
        private double[,] paretoSet;         // Pareto解集 [m, n_vars]

        // 权重组合
        private double[] weightCostTotal;     // 成本权重集合 {0,0.1,...,1}
        private double[] weightPosFactors;    // 位置精度权重因子 {0,0.25,0.5,0.75,1}
        private double[,] allWeightsMatrix;   // 所有权重组合 [n_weight, 3]

        // 评价结果
        private double[,] decisionMatrix;     // 规范化决策矩阵 [m, 3]
        private double[,] comprehensiveEvaluation; // 综合评价值 [m, n_weight]
        private int[] bestSolutionPerWeight;   // 每个权重下的最优方案索引
        private double[] bestEvaluationValues;  // 对应的评价值
        private double[,] bestPrecisionCostPlan; // 最优方案对应的精度、成本值
        private double[,] bestPrecisionAllocationPlan; // 最优方案对应的决策变量值

        public ComprehensiveEvaluator(double[,] paretoFront, double[,] paretoSet)
        {
            this.paretoFront = paretoFront ?? throw new ArgumentNullException(nameof(paretoFront));
            this.paretoSet = paretoSet ?? throw new ArgumentNullException(nameof(paretoSet));
        }

        /// <summary>
        /// 执行综合评价
        /// </summary>
        public void Evaluate(double[] selectedWeights)
        {
            Console.WriteLine("\n===== 开始综合评价 =====");

            // 1. 生成权重组合
            GenerateWeightCombinations(selectedWeights);

            // 2. 构建规范化决策矩阵
            BuildDecisionMatrix();

            int m = paretoFront.GetLength(0);          // 方案数
            int nWeight = allWeightsMatrix.GetLength(0); // 权重组数

            comprehensiveEvaluation = new double[m, nWeight];

            // 3. 对每组权重进行TOPSIS评价
            for (int w = 0; w < nWeight; w++)
            {
                double[] weights = GetRow(allWeightsMatrix, w);

                // 构造加权规范矩阵
                double[,] weightedMatrix = new double[m, 3];
                for (int i = 0; i < m; i++)
                {
                    for (int j = 0; j < 3; j++)
                    {
                        weightedMatrix[i, j] = weights[j] * decisionMatrix[i, j];
                    }
                }

                // 求正、负理想解
                double[] positiveIdeal = new double[3];
                double[] negativeIdeal = new double[3];
                for (int j = 0; j < 3; j++)
                {
                    positiveIdeal[j] = double.MaxValue;
                    negativeIdeal[j] = double.MinValue;

                    for (int i = 0; i < m; i++)
                    {
                        if (weightedMatrix[i, j] < positiveIdeal[j])
                            positiveIdeal[j] = weightedMatrix[i, j];
                        if (weightedMatrix[i, j] > negativeIdeal[j])
                            negativeIdeal[j] = weightedMatrix[i, j];
                    }
                }

                // 计算各方案到正负理想解的距离
                double[] distToPositive = new double[m];
                double[] distToNegative = new double[m];

                for (int i = 0; i < m; i++)
                {
                    double sumPos = 0, sumNeg = 0;
                    for (int j = 0; j < 3; j++)
                    {
                        sumPos += Math.Pow(weightedMatrix[i, j] - positiveIdeal[j], 2);
                        sumNeg += Math.Pow(weightedMatrix[i, j] - negativeIdeal[j], 2);
                    }
                    distToPositive[i] = Math.Sqrt(sumPos);
                    distToNegative[i] = Math.Sqrt(sumNeg);
                }

                // 计算综合评价值
                for (int i = 0; i < m; i++)
                {
                    double denominator = distToPositive[i] + distToNegative[i];
                    comprehensiveEvaluation[i, w] = denominator > 1e-10 ?
                        distToNegative[i] / denominator : 0;
                }
            }

            // 4. 选择最优方案
            SelectBestSolutions();

            Console.WriteLine("综合评价完成");
        }

        /// <summary>
        /// 生成权重组合
        /// 对应MATLAB中的权重生成逻辑
        /// </summary>
        private void GenerateWeightCombinations(double[] selectedWeights)
        {
            // 成本权重: 0:0.1:1
            weightCostTotal = Enumerable.Range(0, 11).Select(i => i * 0.1).ToArray();
            // 位置精度权重因子: {0,0.25,0.5,0.75,1}
            weightPosFactors = new double[] { 0, 0.25, 0.5, 0.75, 1 };

            var combinations = new List<double[]>();

            foreach (double wCost in weightCostTotal)
            {
                double remain = 1 - wCost;
                foreach (double posFactor in weightPosFactors)
                {
                    double wPos = posFactor * remain;
                    double wAng = 1 - wCost - wPos;

                    // 确保权重非负
                    if (wAng >= -1e-10)
                    {
                        combinations.Add(new double[] { wPos, wAng, wCost });
                    }
                }
            }

            allWeightsMatrix = new double[combinations.Count, 3];
            for (int i = 0; i < combinations.Count; i++)
            {
                //allWeightsMatrix[i, 0] = combinations[i][0];
                //allWeightsMatrix[i, 1] = combinations[i][1];
                //allWeightsMatrix[i, 2] = combinations[i][2];
                allWeightsMatrix[i, 0] = selectedWeights[0];
                allWeightsMatrix[i, 1] = selectedWeights[1];
                allWeightsMatrix[i, 2] = selectedWeights[2];
            }

            Console.WriteLine($"生成 {combinations.Count} 组权重组合");
        }

        /// <summary>
        /// 构建规范化决策矩阵
        /// 对应MATLAB中的规范化处理：bij = 1 - aij / max(aj)
        /// </summary>
        private void BuildDecisionMatrix()
        {
            int m = paretoFront.GetLength(0);
            decisionMatrix = new double[m, 3];

            // 计算每列的最大值用于归一化
            double[] maxValues = new double[3];
            for (int j = 0; j < 3; j++)
            {
                maxValues[j] = double.MinValue;
                for (int i = 0; i < m; i++)
                {
                    if (paretoFront[i, j] > maxValues[j])
                        maxValues[j] = paretoFront[i, j];
                }
            }

            // 规范化: bij = 1 - aij / max(aj)
            for (int i = 0; i < m; i++)
            {
                for (int j = 0; j < 3; j++)
                {
                    if (maxValues[j] > 1e-10)
                        decisionMatrix[i, j] = 1 - paretoFront[i, j] / maxValues[j];
                    else
                        decisionMatrix[i, j] = 0;
                }
            }
        }

        /// <summary>
        /// 选择每个权重组合下的最优方案
        /// 对应MATLAB中的最优方案选择逻辑
        /// </summary>
        private void SelectBestSolutions()
        {
            int nWeight = allWeightsMatrix.GetLength(0);
            int m = paretoFront.GetLength(0);

            bestSolutionPerWeight = new int[nWeight];
            bestEvaluationValues = new double[nWeight];
            bestPrecisionCostPlan = new double[nWeight, 3];
            bestPrecisionAllocationPlan = new double[nWeight, paretoSet.GetLength(1)];

            for (int w = 0; w < nWeight; w++)
            {
                // 获取当前权重下的综合评价值
                double[] eval = new double[m];
                for (int i = 0; i < m; i++)
                {
                    eval[i] = comprehensiveEvaluation[i, w];
                }

                // 找出最大值及其索引
                int bestIdx = 0;
                double maxVal = eval[0];
                for (int i = 1; i < m; i++)
                {
                    if (eval[i] > maxVal)
                    {
                        maxVal = eval[i];
                        bestIdx = i;
                    }
                }

                bestSolutionPerWeight[w] = bestIdx;
                bestEvaluationValues[w] = maxVal;

                // 存储对应的精度成本和决策变量
                for (int j = 0; j < 3; j++)
                    bestPrecisionCostPlan[w, j] = paretoFront[bestIdx, j];

                for (int j = 0; j < paretoSet.GetLength(1); j++)
                    bestPrecisionAllocationPlan[w, j] = paretoSet[bestIdx, j];
            }
        }

        /// <summary>
        /// 输出结果
        /// 对应MATLAB中的输出部分
        /// </summary>
        public void PrintResults()
        {
            Console.WriteLine("\n===== 每个权重组合下的最优方案 =====");
            for (int w = 0; w < bestSolutionPerWeight.Length; w++)
            {
                Console.WriteLine($"权重组合 {w + 1}: 最优方案 {bestSolutionPerWeight[w] + 1}, " +
                    $"评价值 {bestEvaluationValues[w].ToString("F4")}");
            }
        }

        /// <summary>
        /// 获取指定权重组合下的最优方案
        /// </summary>
        public (int solutionIndex, double evaluation, double[] precisionCost, double[] allocation)
            GetBestSolutionForWeight(int weightIndex)
        {
            if (weightIndex < 0 || weightIndex >= bestSolutionPerWeight.Length)
                throw new ArgumentOutOfRangeException(nameof(weightIndex),
                    $"权重索引必须介于0和{bestSolutionPerWeight.Length - 1}之间");

            int solIdx = bestSolutionPerWeight[weightIndex];
            double[] precisionCost = new double[3];
            double[] allocation = new double[paretoSet.GetLength(1)];

            for (int j = 0; j < 3; j++)
                precisionCost[j] = bestPrecisionCostPlan[weightIndex, j];

            for (int j = 0; j < paretoSet.GetLength(1); j++)
                allocation[j] = bestPrecisionAllocationPlan[weightIndex, j];

            return (solIdx, bestEvaluationValues[weightIndex], precisionCost, allocation);
        }

        /// <summary>
        /// 获取所有权重组合的最优方案
        /// </summary>
        public (int[] solutionIndices, double[] evaluations) GetAllBestSolutions()
        {
            return (bestSolutionPerWeight, bestEvaluationValues);
        }

        /// <summary>
        /// 获取权重组合矩阵
        /// </summary>
        public double[,] GetWeightMatrix()
        {
            return allWeightsMatrix;
        }

        /// <summary>
        /// 获取综合评价值矩阵
        /// </summary>
        public double[,] GetComprehensiveEvaluation()
        {
            return comprehensiveEvaluation;
        }

        // 辅助方法：获取矩阵行
        private double[] GetRow(double[,] matrix, int row)
        {
            int cols = matrix.GetLength(1);
            double[] result = new double[cols];
            for (int j = 0; j < cols; j++)
                result[j] = matrix[row, j];
            return result;
        }
    }
}