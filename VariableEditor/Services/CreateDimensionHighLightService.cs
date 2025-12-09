using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using VariableEditor.Models;

namespace VariableEditor.Services
{
    /// <summary>
    /// 窗口尺寸变量高亮
    /// </summary>
    class CreateDimensionHighLightService : ICreateDimensionHighLightService
    {

        public void CreateDimensionHighLight(VariableModel selectedVariable,ref SolidEdgeFrameworkSupport.Dimension lastSelectedDim)
        {
            OccurrenceModel occurrenceModel = selectedVariable.ParentNode.ParentNode as OccurrenceModel;
            if (occurrenceModel != null)
            {
                SolidEdgeAssembly.AssemblyDocument assemblyDocument = occurrenceModel.TopOccurrenceModel.Document;
                SolidEdgeFramework.HighlightSets highlightSets = assemblyDocument.HighlightSets;
                if (lastSelectedDim != null)
                {
                    lastSelectedDim.HidePMI = true;
                    lastSelectedDim = null;
                }
                while (highlightSets.Count > 0)
                {
                    highlightSets.Item(1).Delete();
                }
                SolidEdgeFrameworkSupport.Dimension dimension = selectedVariable.Variable;
                if (dimension.HidePMI)
                {
                    dimension.HidePMI = false;
                    lastSelectedDim = dimension;
                }
                SolidEdgeFramework.HighlightSet highlightSet = highlightSets.Add();
                highlightSet.AddItem(selectedVariable.Variable);
                highlightSet.Draw();
                if (!occurrenceModel.IsTopAssembly)
                {
                    Array transform = GetOccurrenceMatrix(occurrenceModel);
                    highlightSet.SetTransform(ref transform);
                    highlightSet.Draw();
                }
            }
            
        }

        public void ClearDimensionHighLight(SolidEdgeAssembly.AssemblyDocument assemblyDocument, SolidEdgeFrameworkSupport.Dimension lastSelectedDim)
        {
            try
            {
                if (assemblyDocument != null)
                {
                    SolidEdgeFramework.HighlightSets highlightSets = assemblyDocument.HighlightSets;
                    while (highlightSets.Count > 0)
                    {
                        highlightSets.Item(1).Delete();
                    }
                    if (lastSelectedDim != null)
                    {
                        lastSelectedDim.HidePMI = true;
                        lastSelectedDim = null;

                    }
                }
            }
            catch
            {

            }
            
        }

        /// <summary>
        /// 获取矩阵变化矩阵
        /// </summary>
        /// <param name="occurrenceModel">部件模型</param>
        /// <returns>变化矩阵</returns>
        private Array GetOccurrenceMatrix(OccurrenceModel occurrenceModel)
        {
            Array transform = Array.CreateInstance(typeof(double), 0);
            occurrenceModel.Occurrence.GetMatrix(ref transform);
            while(occurrenceModel.ParentNode!=null && (!((OccurrenceModel)occurrenceModel.ParentNode).IsTopAssembly))
            {
                occurrenceModel = (OccurrenceModel)occurrenceModel.ParentNode;
                Array parentTransform = Array.CreateInstance(typeof(double), 0);
                occurrenceModel.Occurrence.GetMatrix(ref parentTransform);
                transform= MultiplyMatrix(transform, parentTransform);
            }
            return transform;
        }

        /// <summary>
        /// 计算矩阵
        /// </summary>
        /// <param name="matrixA">矩阵A</param>
        /// <param name="matrixB">矩阵B</param>
        /// <returns></returns>
        private  Array MultiplyMatrix(Array matrixA, Array matrixB)
        {
            if (matrixA == null || matrixB == null || matrixA.Length != 16 || matrixB.Length != 16) return null;
            double[] a = new double[16];
            double[] b = new double[16];
            for (int i = 0; i < 16; i++)
            {
                a[i] = (double)matrixA.GetValue(i);
                b[i] = (double)matrixB.GetValue(i);
            }
            double[] c = new double[16];
            for (int r = 0; r < 4; r++)
            {
                int rowOffset = r * 4;
                for (int col = 0; col < 4; col++)
                {
                    double sum = 0.0;
                    for (int k = 0; k < 4; k++)
                    {
                        sum += a[rowOffset + k] * b[k * 4 + col];
                    }
                    c[rowOffset + col] = sum;
                }
            }
            Array result = Array.CreateInstance(typeof(double), 16);
            for (int i = 0; i < 16; i++) result.SetValue(c[i], i);
            return result;
        }


    }
}
