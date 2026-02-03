using AdvancedWpfTreeGrid;
using SqlHelper.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using VariableEditordll.Models;

namespace VariableEditordll.Services
{
    class ReplaceOccurrenceService : IReplaceOccurrenceService
    {
        /// <summary>
        /// 加载变量接口
        /// </summary>
        ILoadVariableListService _loadVariableListService;
        IAllOccurrencesLoadService _allOccurrencesLoadService;

        public ReplaceOccurrenceService(ILoadVariableListService loadVariableListService, IAllOccurrencesLoadService allOccurrencesLoadService)
        {
            _loadVariableListService = loadVariableListService;
            _allOccurrencesLoadService = allOccurrencesLoadService;
        }

        public bool ReplaceNewOccurrence(string replacePath, OccurrenceModel oldOccurrence)
        {
            bool isSuccess = false;
            try
            {
                List<string> allAddedOccurrencePaths = new List<string>();
                allAddedOccurrencePaths.Add(oldOccurrence.TopOccurrenceModel.Document.FullName);
                GetAddedOccurrencePaths(oldOccurrence, oldOccurrence.TopOccurrenceModel.ChildNodes, allAddedOccurrencePaths);
                if (oldOccurrence.Occurrence.Subassembly) //被替换部件为子装配时，去除子装配子部件中的所有变量名称、
                {
                    UpdateAllVaribaleNames(oldOccurrence.ChildNodes, oldOccurrence.TopOccurrenceModel.AllVariableNames);
                }
                OccurrenceModel treeGridElement = oldOccurrence.ParentNode as OccurrenceModel;
                if (treeGridElement == null) return false;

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
                //删除旧部件的变量名称
                UpdateVariables(oldOccurrence, oldOccurrence.TopOccurrenceModel.AllVariableNames, false);

                if (allAddedOccurrencePaths.Contains(newOccurrence.Occurrence.OccurrenceFileName)) //替换的模型部件已经存在,删除原有部件，并更新原有部件的副部件与总装部件的变量信息
                {
                    treeGridElement.SqlModel.Children.Remove(oldOccurrence.SqlModel);
                    treeGridElement.ChildNodes.RemoveAt(oldIndex);
                    if (!treeGridElement.Equals(newOccurrence.TopOccurrenceModel))
                    {
                        UpdateVariables(treeGridElement, oldOccurrence.TopOccurrenceModel.AllVariableNames, true);
                    }
                    UpdateVariables(oldOccurrence.TopOccurrenceModel, oldOccurrence.TopOccurrenceModel.AllVariableNames, true);
                    int id = 1;
                    UpdateOccurrenceIdAndParentID(newOccurrence.TopOccurrenceModel.ChildNodes, 1, ref id);
                }
                else
                {
                    _loadVariableListService.LoadVariables(newOccurrence);
                    treeGridElement.ChildNodes[oldIndex] = newOccurrence;
                    if (!treeGridElement.Equals(newOccurrence.TopOccurrenceModel))
                    {
                        UpdateVariables((OccurrenceModel)newOccurrence.ParentNode, oldOccurrence.TopOccurrenceModel.AllVariableNames, true);
                    }
                    UpdateVariables(oldOccurrence.TopOccurrenceModel, oldOccurrence.TopOccurrenceModel.AllVariableNames, true);
                    if (newOccurrence.Occurrence.Subassembly)
                    {
                        newOccurrence.SqlModel.Children.Clear();
                        int id = (int)newOccurrence.SqlModel.ID;
                        _allOccurrencesLoadService.LoadOccurrences(newOccurrence.Occurrence.OccurrenceDocument.Occurrences, newOccurrence.TopOccurrenceModel,
                            newOccurrence, allAddedOccurrencePaths, newOccurrence.SqlModel, newOccurrence.CopyLinkedVariableFromClipboard, (int)newOccurrence.SqlModel.ID, ref id);
                        id = 1;
                        UpdateOccurrenceIdAndParentID(newOccurrence.TopOccurrenceModel.ChildNodes, 1, ref id);
                    }
                }
                var variableModles = Tools.GetAllVariables(oldOccurrence.TopOccurrenceModel.ChildNodes);
                _loadVariableListService.LoadKeyVariables(variableModles);
                isSuccess = true;
            }
            catch (Exception ex)
            {

            }
            return isSuccess;

        }
        /// <summary>
        /// 获取当前总装所有已经添加的部件路径集合
        /// </summary>
        /// <param name="oldOccurrence">替换部件</param>
        /// <param name="childNodes">子部件集合</param>
        /// <param name="allAddedOccurrencePaths">已经添加的部件路径集合</param>
        private void GetAddedOccurrencePaths(OccurrenceModel oldOccurrence, ObservableCollection<TreeGridNode> childNodes, List<string> allAddedOccurrencePaths)
        {
            if (childNodes?.Count < 1)
                return;
            foreach (var childNode in childNodes)
            {
                OccurrenceModel occurrenceModel = childNode as OccurrenceModel;
                if (occurrenceModel != null && occurrenceModel != oldOccurrence)
                {
                    if (!allAddedOccurrencePaths.Contains(occurrenceModel.Occurrence.OccurrenceFileName))
                        allAddedOccurrencePaths.Add(occurrenceModel.Occurrence.OccurrenceFileName);

                    if (occurrenceModel.Occurrence.Subassembly)
                    {
                        GetAddedOccurrencePaths(oldOccurrence, occurrenceModel.ChildNodes, allAddedOccurrencePaths);
                    }
                }

            }
        }
        /// <summary>
        /// 更新当前部件id和父id
        /// </summary>
        /// <param name="childNodes">子部件集合</param>
        /// <param name="parentId">父id</param>
        /// <param name="id">部件id</param>
        private void UpdateOccurrenceIdAndParentID(ObservableCollection<TreeGridNode> childNodes, int parentId, ref int id)
        {
            if (childNodes?.Count < 1)
                return;
            foreach (var childNode in childNodes)
            {
                OccurrenceModel occurrenceModel = childNode as OccurrenceModel;
                if (occurrenceModel != null)
                {
                    id++;
                    occurrenceModel.SqlModel.ParentID = parentId;
                    occurrenceModel.SqlModel.ID = id;
                    if (occurrenceModel.Occurrence.Subassembly)
                    {
                        UpdateOccurrenceIdAndParentID(occurrenceModel.ChildNodes, id, ref id);
                    }
                }
            }
        }
        /// <summary>
        /// 更新所有变量名称集合
        /// </summary>
        /// <param name="childNodes">子节点集合</param>
        /// <param name="allVariableNames">所有变量名称集合</param>
        private void UpdateAllVaribaleNames(ObservableCollection<TreeGridNode> childNodes, List<string> allVariableNames)
        {
            if (childNodes?.Count < 1)
                return;
            foreach (var childNode in childNodes)
            {
                OccurrenceModel occurrenceModel = childNode as OccurrenceModel;
                if (occurrenceModel != null)
                {
                    foreach (TreeGridNode treeGridElement in occurrenceModel.ChildNodes)
                    {
                        if (treeGridElement is VariableTypeModel variableType)
                        {
                            if (variableType.ChildNodes?.Count > 0)
                            {
                                foreach (var variable in variableType.ChildNodes)
                                {
                                    VariableModel variableModel = variable as VariableModel;
                                    if (variableModel != null && variableType.Name != "物理属性" && variableType.Name != "材料变量" && variableType.Name != "仿真变量"
                                && variableModel.VariableName != "PhysicalProperties_Density" && variableModel.VariableName != "PhysicalProperties_Accuracy")
                                    {
                                        if (allVariableNames.Contains(variableModel.DisplayName))
                                            allVariableNames.Remove(variableModel.DisplayName);
                                    }
                                }
                            }


                        }
                    }
                    if (occurrenceModel.Occurrence.Subassembly)
                    {
                        UpdateAllVaribaleNames(occurrenceModel.ChildNodes, allVariableNames);
                    }
                }
            }
        }



        /// <summary>
        /// 更新部件变量信息
        /// </summary>
        /// <param name="uppdateOccurrence">更新部件</param>
        /// <param name="allVariableNames">所有变量名称集合</param>
        /// <param name="removeVariableTypeModel">是否删除变量类型</param>
        private void UpdateVariables(OccurrenceModel uppdateOccurrence, List<string> allVariableNames, bool removeVariableTypeModel)
        {
            List<VariableTypeModel> variableTypeModels = new List<VariableTypeModel>();
            if (uppdateOccurrence?.ChildNodes?.Count > 0)
            {
                foreach (TreeGridNode treeGridElement in uppdateOccurrence.ChildNodes)
                {
                    if (treeGridElement is VariableTypeModel variableType)
                    {
                        if (variableType.ChildNodes?.Count > 0)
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
