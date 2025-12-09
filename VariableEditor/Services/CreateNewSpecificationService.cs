using SqlHelper.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using VariableEditor.Models;
using AdvancedWpfTreeGrid;

namespace VariableEditor.Services
{

    /// <summary>
    /// 新建规格服务
    /// </summary>
    class CreateNewSpecificationService : ICreateNewSpecificationService
    {
        /// <summary>
        /// 加载变量接口
        /// </summary>
        ILoadVariableListService _loadVariableListService;
        public CreateNewSpecificationService(ILoadVariableListService loadVariableListService)
        {
            _loadVariableListService = loadVariableListService;
        }

        public bool CreateNewSpectification(string replacePath, OccurrenceModel oldOccurrence, string specificationName, string specificationPath,
            string specificationFormula)
        {
            bool isSuccess = false;
            try
            {
                string newSpecificationFullname = Path.Combine(specificationPath, specificationName);
                TreeGridNode treeGridElement = oldOccurrence.ParentNode;
                oldOccurrence.Occurrence.Replace(replacePath, true);
                int oldIndex = treeGridElement.ChildNodes.IndexOf(oldOccurrence);
                oldOccurrence.SqlModel.OccurrenceName = Path.GetFileName(replacePath);
                oldOccurrence.SqlModel.ImageExtension = Path.GetExtension(replacePath);
                OccurrenceModel newOccurrence = new OccurrenceModel()
                {
                    Name = Path.GetFileName(replacePath),
                    ImageExtension = Path.GetExtension(replacePath),
                    Document = oldOccurrence.Occurrence.OccurrenceDocument,
                    HasChildNodes = true,
                    Occurrence = oldOccurrence.Occurrence,
                    CopyLinkedVariableFromClipboard = oldOccurrence.CopyLinkedVariableFromClipboard,
                    TopOccurrenceModel = oldOccurrence.TopOccurrenceModel,
                    SqlModel = oldOccurrence.SqlModel
                };

                //删除旧部件的变量表名称
                UpdateVariables(oldOccurrence, oldOccurrence.TopOccurrenceModel.AllVariableNames, false);
                _loadVariableListService.LoadVariables(newOccurrence);
                treeGridElement.ChildNodes[oldIndex] = newOccurrence;
                newOccurrence.TopOccurrenceModel.Document.SaveAs(newSpecificationFullname);
                newOccurrence.TopOccurrenceModel.ExistTable = false;
                newOccurrence.TopOccurrenceModel.Name = newOccurrence.TopOccurrenceModel.Document.Name;
                newOccurrence.TopOccurrenceModel.SqlModel.OccurrenceName = newOccurrence.TopOccurrenceModel.Name;
                if (!newOccurrence.ParentNode.Equals(newOccurrence.TopOccurrenceModel))
                {
                    UpdateVariables((OccurrenceModel)newOccurrence.ParentNode, oldOccurrence.TopOccurrenceModel.AllVariableNames, true);
                }
                UpdateVariables(oldOccurrence.TopOccurrenceModel, oldOccurrence.TopOccurrenceModel.AllVariableNames, true);
                var variableModles = Tools.GetAllVariables(oldOccurrence.TopOccurrenceModel.ChildNodes);
                _loadVariableListService.LoadKeyVariables(variableModles);
                newOccurrence.TopOccurrenceModel.SpecificationRule=specificationFormula;
                isSuccess = true;
            }
            catch
            {

            }
            return isSuccess;

        }

        /// <summary>
        /// 更新变量
        /// </summary>
        /// <param name="uppdateOccurrence"></param>
        /// <param name="allVariableNames"></param>
        private void UpdateVariables(OccurrenceModel uppdateOccurrence, List<string> allVariableNames, bool removeVariableTypeModel)
        {
            List<VariableTypeModel> variableTypeModels = new List<VariableTypeModel>();
            if (uppdateOccurrence?.ChildNodes?.Count > 0)
            {
                foreach (TreeGridNode treeGridElement in uppdateOccurrence.ChildNodes)
                {
                    if (treeGridElement is VariableTypeModel variableType)
                    {
                        if(variableType.ChildNodes?.Count > 0)
                        {
                            foreach (var variable in variableType.ChildNodes)
                            {
                                VariableModel variableModel = variable as VariableModel;
                                if (variableModel != null && variableType.Name != "物理属性" && variableType.Name != "材料变量" && variableType.Name != "仿真变量"
                            && variableModel.VariableName != "PhysicalProperties_Density" && variableModel.VariableName != "PhysicalProperties_Accuracy")
                                {
                                    if (allVariableNames.Contains(variableModel.DisplayName))
                                        allVariableNames.Remove(variableModel.DisplayName);
                                    OccurrenceSqlModel occurrenceSqlModel = uppdateOccurrence.SqlModel;
                                    if (occurrenceSqlModel != null)
                                    {
                                        if (occurrenceSqlModel.Variables.Contains(variableModel))
                                            occurrenceSqlModel.Variables.Remove(variableModel);
                                    }
                                }
                            }
                        }
                        if (removeVariableTypeModel) //删除原有分类
                            variableTypeModels.Add(variableType);

                    }
                }
                if (removeVariableTypeModel)
                {
                    foreach (var item in variableTypeModels)
                    {
                        uppdateOccurrence.ChildNodes.Remove(item);
                    }
                    _loadVariableListService.LoadVariables(uppdateOccurrence);
                }
            }
        }


    }
}
