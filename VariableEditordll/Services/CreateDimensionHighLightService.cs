using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using VariableEditordll.Models;

namespace VariableEditordll.Services
{
    /// <summary>
    /// 窗口尺寸变量高亮
    /// </summary>
    class CreateDimensionHighLightService : ICreateDimensionHighLightService
    {

        public void CreateDimensionHighLight(VariableModel selectedVariable, ref SolidEdgeFrameworkSupport.Dimension lastSelectedDim)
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
                SolidEdgeFrameworkSupport.Dimension dimension = selectedVariable.Variable as SolidEdgeFrameworkSupport.Dimension;
                if (dimension == null) return;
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
                CreateFeatureSelect(assemblyDocument, occurrenceModel, dimension);
            }

        }
        /// <summary>
        /// 创建尺寸链接特征选择
        /// </summary>
        /// <param name="assemblyDocument">总装文档</param>
        /// <param name="occurrenceModel">尺寸所在部件模型对象</param>
        /// <param name="dimension">尺寸对象</param>
        private void CreateFeatureSelect(SolidEdgeAssembly.AssemblyDocument assemblyDocument, OccurrenceModel occurrenceModel, SolidEdgeFrameworkSupport.Dimension dimension)
        {
            try
            {
                assemblyDocument.SelectSet.RemoveAll();
                SolidEdgeFramework.SolidEdgeDocument document = null;
                if (occurrenceModel.IsTopAssembly)
                    document = occurrenceModel.Document;
                else
                    document = occurrenceModel.Occurrence.OccurrenceDocument;
                if (document == null) return;
                dynamic linkedFeature = GetDimensionLinkedFeature(dimension, document);
                if (linkedFeature == null) return;

                try
                {
                    OccurrenceModel currentModel = occurrenceModel;
                    while (currentModel.ParentNode != null)
                    {
                        OccurrenceModel parentOccurrenceModel = currentModel.ParentNode as OccurrenceModel;

                        SolidEdgeAssembly.AssemblyDocument parentDocument = null;
                        if (parentOccurrenceModel.IsTopAssembly)
                            parentDocument = assemblyDocument;
                        else
                            parentDocument = parentOccurrenceModel.Occurrence.OccurrenceDocument;
                        linkedFeature = parentDocument.CreateReference2(currentModel.Occurrence, linkedFeature);
                        currentModel = parentOccurrenceModel;
                    }
                    assemblyDocument.SelectSet.Add(linkedFeature);
                }
                catch
                {
                    CreateAllFaceReferences(assemblyDocument, occurrenceModel, dimension, document);
                }
            }
            catch
            {

            }

        }
        /// <summary>
        /// 创建特征所有面的引用显示
        /// </summary>
        /// <param name="assemblyDocument">总装文档</param>
        /// <param name="occurrenceModel">选中部件模型</param>
        /// <param name="dimension">尺寸对象</param>
        /// <param name="document">部件文档</param>
        private void CreateAllFaceReferences(SolidEdgeAssembly.AssemblyDocument assemblyDocument, OccurrenceModel occurrenceModel, SolidEdgeFrameworkSupport.Dimension dimension, SolidEdgeFramework.SolidEdgeDocument document)
        {
            dynamic linkedFeature = GetDimensionLinkedFeature(dimension, document);
            SolidEdgeGeometry.Faces faces = ((dynamic)linkedFeature).Faces[SolidEdgeGeometry.FeatureTopologyQueryTypeConstants.igQueryAll];
            List<object> faceReferences = new List<object>();
            foreach (var face in faces)
            {
                faceReferences.Add(face);
            }
            OccurrenceModel currentModel = occurrenceModel;
            while (currentModel.ParentNode != null)
            {
                OccurrenceModel parentOccurrenceModel = currentModel.ParentNode as OccurrenceModel;

                SolidEdgeAssembly.AssemblyDocument parentDocument = null;
                if (parentOccurrenceModel.IsTopAssembly)
                    parentDocument = assemblyDocument;
                else
                    parentDocument = parentOccurrenceModel.Occurrence.OccurrenceDocument;
                for (int i = 0; i < faceReferences.Count; i++)
                {
                    faceReferences[i] = parentDocument.CreateReference2(currentModel.Occurrence, faceReferences[i]);
                }

                currentModel = parentOccurrenceModel;
            }
            foreach (var faceReference in faceReferences)
            {
                assemblyDocument.SelectSet.Add(faceReference);
            }
        }

        /// <summary>
        /// 获取尺寸链接特征对象
        /// </summary>
        /// <param name="dimension">尺寸对象</param>
        /// <param name="document">尺寸所在部件文档</param>
        /// <returns></returns>
        private object GetDimensionLinkedFeature(SolidEdgeFrameworkSupport.Dimension dimension, dynamic document)
        {
            object linkedFeature = null;
            try
            {
                if (document is SolidEdgeAssembly.AssemblyDocument)
                {
                    SolidEdgePart.Model model = document.AssemblyModel;
                    linkedFeature = GetModelLinkedFeature(model, dimension);
                }
                else if (document is SolidEdgePart.PartDocument || document is SolidEdgePart.SheetMetalDocument)
                {
                    foreach (SolidEdgePart.Model model in document.Models)
                    {
                        linkedFeature = GetModelLinkedFeature(model, dimension);
                        if (linkedFeature != null)
                            break;
                    }
                }
            }
            catch
            {

            }

            return linkedFeature;
        }
        /// <summary>
        /// 获取部件model所链接的Feature
        /// </summary>
        /// <param name="model">实体模型</param>
        /// <param name="dimension">尺寸对象</param>
        /// <returns></returns>
        private object GetModelLinkedFeature(SolidEdgePart.Model model, SolidEdgeFrameworkSupport.Dimension dimension)
        {
            object linkedFeature = null;
            try
            {
                SolidEdgePart.Features features = model.Features;
                foreach (dynamic feature in features)
                {
                    linkedFeature = GetLinkedFeature(feature, dimension);
                    if (linkedFeature != null) break;
                }
            }
            catch
            {

            }
            return linkedFeature;
        }
        /// <summary>
        /// 获取链接的特征
        /// </summary>
        /// <param name="feature">特征</param>
        /// <param name="dimension">尺寸对象</param>
        /// <returns>尺寸链接的特征</returns>
        private object GetLinkedFeature(dynamic feature, SolidEdgeFrameworkSupport.Dimension dimension)
        {
            object linkedFeature = null;
            try
            {
                try
                {
                    Array dimensions = Array.CreateInstance(typeof(SolidEdgeFrameworkSupport.Dimension), 0);
                    int count;
                    feature.GetDimensions(out count, ref dimensions); //获取特征的所有尺寸对象
                    foreach (var dim in dimensions)
                    {
                        if (dim == dimension)
                        {
                            linkedFeature = feature;
                            break;
                        }
                    }
                }
                catch
                {

                }
                SolidEdgePart.Profile profile = feature.Profile;
                var dims = profile.Dimensions;
                foreach (var dim in dims)     //获取特征轮廓的所有尺寸对象
                {
                    if (dim == dimension)
                    {
                        linkedFeature = feature;
                        break;
                    }
                }

            }
            catch
            {

            }
            try
            {
                if (feature is SolidEdgePart.UserDefinedPattern userDefinedPattern) //特征为自定义阵列部件
                {
                    var inputFeatures = Array.CreateInstance(typeof(object), 0);
                    userDefinedPattern.GetInputFeatures(ref inputFeatures);

                    foreach (dynamic inputFeature in inputFeatures)
                    {
                        linkedFeature = GetLinkedFeature(inputFeature, dimension);
                        if (linkedFeature != null) break;
                    }
                }
            }
            catch
            {

            }
            return linkedFeature;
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
                    assemblyDocument.SelectSet.RemoveAll();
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
            while (occurrenceModel.ParentNode != null && (!((OccurrenceModel)occurrenceModel.ParentNode).IsTopAssembly))
            {
                occurrenceModel = (OccurrenceModel)occurrenceModel.ParentNode;
                Array parentTransform = Array.CreateInstance(typeof(double), 0);
                occurrenceModel.Occurrence.GetMatrix(ref parentTransform);
                transform = MultiplyMatrix(transform, parentTransform);
            }
            return transform;
        }

        /// <summary>
        /// 计算矩阵
        /// </summary>
        /// <param name="matrixA">矩阵A</param>
        /// <param name="matrixB">矩阵B</param>
        /// <returns></returns>
        private Array MultiplyMatrix(Array matrixA, Array matrixB)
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
