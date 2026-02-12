using SqlHelper.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AdvancedWpfTreeGrid;
using VariableEditordll.Models;

namespace VariableEditordll.Services
{
    /// <summary>
    /// 加载变量表服务
    /// </summary>
    class LoadVariableListService : ILoadVariableListService
    {
        /// <summary>
        /// 变量表顺序索引
        /// </summary>
        private int index;
        /// <summary>
        /// 数据库接口
        /// </summary>
        private IDatabase _database;

        public LoadVariableListService(IDatabase database)
        {
            _database = database;
        }
        public void LoadVariables(OccurrenceModel occurrenceModel)
        {
            try
            {
                SolidEdgeFramework.SolidEdgeDocument solidEdgeDocument = occurrenceModel.Document as SolidEdgeFramework.SolidEdgeDocument;
                SolidEdgeFramework.Variables vars = solidEdgeDocument.Variables;
                occurrenceModel.Variables = vars;
                List<string> materialVariables = new List<string>();
                index = 0;
                LoadVariableList(vars, occurrenceModel, solidEdgeDocument, SolidEdgeConstants.VariableVarType.SeVariableVarMaterialProperties, "材料变量", null);
                LoadVariableList(vars, occurrenceModel, solidEdgeDocument, SolidEdgeConstants.VariableVarType.SeVariableVarPhysicalProperties, "物理属性", materialVariables);
                LoadVariableList(vars, occurrenceModel, solidEdgeDocument, SolidEdgeConstants.VariableVarType.SeVariableVarSimulationVariable, "仿真变量", null);
                LoadVariableList(vars, occurrenceModel, solidEdgeDocument, SolidEdgeConstants.VariableVarType.SeVariableVarTypeVariable, "用户变量", materialVariables);
                LoadVariableList(vars, occurrenceModel, solidEdgeDocument, SolidEdgeConstants.VariableVarType.SeVariableVarTypePMIDimension, "PMI变量", null);
                LoadVariableList(vars, occurrenceModel, solidEdgeDocument, SolidEdgeConstants.VariableVarType.SeVariableVarTypeDimension, "尺寸变量", null);
            }
            catch
            {
                throw new Exception("变量表加载错误");
            }
            
        }


        /// <summary>
        /// 加载变量表
        /// </summary>
        /// <param name="vars">模型变量集合</param>
        /// <param name="occurrenceModel">模型对象</param>
        /// <param name="solidEdgeDocument">模型文档</param>
        /// <param name="varType">变量类型</param>
        /// <param name="varTypeName">变量类型名称</param>
        /// <param name="materialVariables">材料表变量集合</param>
        private void LoadVariableList(SolidEdgeFramework.Variables vars, OccurrenceModel occurrenceModel,
            SolidEdgeFramework.SolidEdgeDocument solidEdgeDocument, SolidEdgeConstants.VariableVarType varType, string varTypeName, List<string> materialVariables)
        {
            string pFindCriterium = "*";
            object namedBy = SolidEdgeConstants.VariableNameBy.seVariableNameByBoth;
            object caseInsensitive = false;
            VariableTypeModel variableTypeModel = new VariableTypeModel() { HasChildNodes = true, Name = varTypeName };
            occurrenceModel.ChildNodes.Insert(index, variableTypeModel);
            index++;
            SolidEdgeFramework.VariableList variableList = (SolidEdgeFramework.VariableList)vars.Query(pFindCriterium, namedBy, varType, caseInsensitive);
            List<VariableModel> variableModels = new List<VariableModel>();
            for (int i = 1; i <= variableList.Count; i++)
            {
                var item = variableList.Item(i);
                var itemType = item.GetType();
                var objectType = (SolidEdgeFramework.ObjectType)itemType.InvokeMember("Type", System.Reflection.BindingFlags.GetProperty, null, item, null);
                SolidEdgeFramework.UnitsOfMeasure unitsOfMeasure = occurrenceModel.Document.UnitsOfMeasure;
                switch (objectType)
                {
                    case SolidEdgeFramework.ObjectType.igDimension:
                        var dimension = (SolidEdgeFrameworkSupport.Dimension)item;
                        VariableModel dimModel = new VariableModel()
                        {
                            Type = "Dim",
                            Variable = dimension,
                            UnitsOfMeasure = unitsOfMeasure,
                            CopyLinkedVariableFromClipboard = occurrenceModel.CopyLinkedVariableFromClipboard,
                            Document = solidEdgeDocument,
                            VariableType = variableTypeModel.Name,
                            IsEdited = false,
                            IsLoading = true
                        };
                        LoadVariable(dimModel);
                        variableModels.Add(dimModel);
                        dimModel.IsLoading = false;

                        break;
                    case SolidEdgeFramework.ObjectType.igVariable:
                        var variable = (SolidEdgeFramework.variable)item;
                        if (variable.IsSuppressVariable)
                            continue;
                        if (GetLinkedVariable(variable))
                        {
                            if (!occurrenceModel.LinkedVariables.Contains(variable.DisplayName))
                                occurrenceModel.LinkedVariables.Add(variable.DisplayName);
                            continue;
                        }
                        VariableModel variableModel = new VariableModel()
                        {
                            Type = "Var",
                            Variable = variable,
                            UnitsOfMeasure = unitsOfMeasure,
                            CopyLinkedVariableFromClipboard = occurrenceModel.CopyLinkedVariableFromClipboard,
                            Document = solidEdgeDocument,
                            VariableType = variableTypeModel.Name,
                            IsEdited = false,
                            IsLoading = true
                        };
                        LoadVariable(variableModel);
                        variableModels.Add(variableModel);
                        variableModel.IsLoading = false;

                        break;
                }
            }
            var models = variableModels.OrderBy((v) => v.VariableName); //根据变量名称进行排序
            foreach (var model in models)
            {
                //去除用户变量中重复的物理属性变量
                if (materialVariables != null && varTypeName == "物理属性")
                    materialVariables.Add(model.VariableName);
                else if (materialVariables != null && varTypeName == "用户变量")
                {
                    if (materialVariables.Contains(model.VariableName))
                        continue;
                }
                variableTypeModel.ChildNodes.Add(model);
            }
        }

        /// <summary>
        /// 加载关键变量
        /// </summary>
        public void LoadKeyVariables(IEnumerable<VariableModel> variableModels)
        {
            if (variableModels == null) return;

            // 预计算所有变量的提议显示名称，用于重名检测
            var nameMap = variableModels.ToDictionary(m => m, m => BuildDisplayName(m));
            var nameGroups = variableModels.GroupBy(m => nameMap[m]).ToDictionary(g => g.Key, g => g.ToList());

            foreach (var model in variableModels)
            {
                OccurrenceModel occurrenceModel = model.ParentNode.ParentNode as OccurrenceModel;
                string proposedName = nameMap[model];
                int sameCount = nameGroups[proposedName].Count;

                if (sameCount == 1
                    || model.VariableType == "物理属性" || model.VariableType == "材料变量" || model.VariableType == "仿真变量"
                   || model.VariableName == "PhysicalProperties_Density" || model.VariableName == "PhysicalProperties_Accuracy")
                {
                    // 同时添加原始SE变量名和新格式名，确保公式校验和重名检测都能正常工作
                    if (!occurrenceModel.TopOccurrenceModel.AllVariableNames.Contains(model.VariableName))
                        occurrenceModel.TopOccurrenceModel.AllVariableNames.Add(model.VariableName);
                    if (proposedName != model.VariableName && !occurrenceModel.TopOccurrenceModel.AllVariableNames.Contains(proposedName))
                        occurrenceModel.TopOccurrenceModel.AllVariableNames.Add(proposedName);
                    // IsLoading 防止 setter 写入 SE COM 对象
                    model.IsLoading = true;
                    model.DisplayName = proposedName;
                    model.IsLoading = false;
                    model.VariableDisplayNameValid = true;
                    if (occurrenceModel.TopOccurrenceModel.ExistTable)
                    {
                        if (!model.IsReadOnly)
                            model.IsKeyVariable = _database.CheckIsKeyVariable(occurrenceModel.TopOccurrenceModel.TableName,
                                Path.Combine(occurrenceModel.TopOccurrenceModel.TableName, occurrenceModel.SqlModel.OccurrenceName), model.DisplayName);
                    }
                    var vars = occurrenceModel.SqlModel.Variables.Where((v) => ((dynamic)v).VariableName == model.VariableName).ToList();
                    if (model.IsKeyVariable)
                    {
                        if (vars.Count() < 1)
                            occurrenceModel.SqlModel.Variables.Add(model);
                    }
                    else
                    {
                        if (vars.Count() == 1)
                            occurrenceModel.SqlModel.Variables.Remove(model);
                    }
                }
                else if (sameCount > 1)  //存在重名变量
                {
                    if (occurrenceModel.TopOccurrenceModel.AllVariableNames.Contains(proposedName))
                        occurrenceModel.TopOccurrenceModel.AllVariableNames.Remove(proposedName);
                    if (occurrenceModel.TopOccurrenceModel.AllVariableNames.Contains(model.VariableName))
                        occurrenceModel.TopOccurrenceModel.AllVariableNames.Remove(model.VariableName);
                    foreach (VariableModel sameVariableModel in nameGroups[proposedName])
                    {
                        sameVariableModel.IsLoading = true;
                        sameVariableModel.DisplayName = "";
                        sameVariableModel.VariableDisplayNameValid = false;
                        sameVariableModel.IsKeyVariable = false;
                        OccurrenceModel sameOccurrence = sameVariableModel.ParentNode.ParentNode as OccurrenceModel;
                        if (sameOccurrence.SqlModel.Variables.Contains(sameVariableModel))
                            sameOccurrence.SqlModel.Variables.Remove(sameVariableModel);
                        sameVariableModel.IsLoading = false;
                    }
                }
            }
        }

        /// <summary>
        /// 构建显示名称：一级子部件名（去后缀）_变量表名称
        /// </summary>
        private static string BuildDisplayName(VariableModel model)
        {
            string prefix = GetFirstLevelOccurrenceName(model);
            return string.IsNullOrEmpty(prefix)
                ? model.VariableName
                : $"{prefix}_{model.VariableName}";
        }

        /// <summary>
        /// 获取变量所属的一级子部件名称（总装的直接子节点），去掉文件后缀并清洗非法字符
        /// </summary>
        private static string GetFirstLevelOccurrenceName(VariableModel model)
        {
            OccurrenceModel occ = model.ParentNode?.ParentNode as OccurrenceModel;
            if (occ == null) return null;

            // 如果变量属于顶层总装本身，无前缀
            if (occ.IsTopAssembly) return null;

            // 往上找，直到父节点是顶层总装 → 当前节点即为一级子部件
            while (occ.ParentNode is OccurrenceModel parent && !parent.IsTopAssembly)
                occ = parent;

            return SanitizeName(Path.GetFileNameWithoutExtension(occ.Name));
        }

        /// <summary>
        /// 清洗名称：非字母/汉字/数字/下划线的字符替换为_，合并连续下划线
        /// </summary>
        private static string SanitizeName(string name)
        {
            if (string.IsNullOrEmpty(name)) return name;
            // 非合法字符替换为 _
            string result = System.Text.RegularExpressions.Regex.Replace(name, @"[^a-zA-Z\u4e00-\u9fa5\d_]", "_");
            // 合并连续下划线
            result = System.Text.RegularExpressions.Regex.Replace(result, @"_{2,}", "_");
            return result.Trim('_');
        }
        /// <summary>
        /// 获取所有的变量表对象
        /// </summary>
        /// <param name="collection"></param>
        /// <returns></returns>
        private IEnumerable<VariableModel> GetAllVariables(IEnumerable<TreeGridNode> collection)
        {
            return collection.SelectMany(item =>
            {
                if (item is VariableModel varItem) return new[] { varItem };
                else if (item is OccurrenceModel occItem) return GetAllVariables(occItem.ChildNodes);
                else
                {
                    VariableTypeModel varTypeItem = item as VariableTypeModel;
                    return GetAllVariables(varTypeItem.ChildNodes);
                }
            });
        }

        /// <summary>
        /// 加载变量表
        /// </summary>
        /// <param name="variableModel">变量表对象</param>
        private void LoadVariable(VariableModel variableModel)
        {
            variableModel.VariableName = variableModel.Variable.DisplayName;
            variableModel.Formula = variableModel.Variable.Formula;
            variableModel.IsReadOnly = variableModel.Variable.IsReadOnly;
            variableModel.Comment = variableModel.Variable.GetComment();
            GetUnitValue(variableModel);
            GetValueRangeLimit(variableModel);
            variableModel.FormalAndRangeReadOnly = variableModel.IsReadOnly;
            if (!string.IsNullOrEmpty(variableModel.Formula) || !string.IsNullOrEmpty(variableModel.Range))
                variableModel.FormalAndRangeReadOnly = false;
        }


        /// <summary>
        /// 获取变量带单位的值
        /// </summary>
        private void GetUnitValue(VariableModel variableModel)
        {
            double value = 0;
            if (!double.IsNaN(variableModel.Variable.Value))
                value = variableModel.Variable.Value;
            string unitValue = variableModel.UnitsOfMeasure.FormatUnit((int)variableModel.Variable.UnitsType, value);
            string[] valueInfos = unitValue.Split(' ');
            if (valueInfos.Length > 0)
            {
                if (!double.IsNaN(variableModel.Variable.Value))
                    variableModel.Value = valueInfos[0];
            }
            if (valueInfos.Length > 1)
                variableModel.Unit = valueInfos[1];
        }
        /// <summary>
        /// 获取值范围限制
        /// </summary>
        private void GetValueRangeLimit(VariableModel variableModel)
        {
            Array outputDiscreteValues = Array.CreateInstance(typeof(double), 0);
            int discreteValueNum;
            if (variableModel.Variable is SolidEdgeFramework.variable)
                variableModel.Variable.GetDiscreteValues(out outputDiscreteValues);
            else
                variableModel.Variable.GetDiscreteValues(out discreteValueNum, out outputDiscreteValues);
            if (outputDiscreteValues?.Length > 0)   //离散值限制
            {
                variableModel.LimitType = RangeLimitType.Discrete;
                variableModel.Range = "{";
                for (int i = 0; i < outputDiscreteValues.Length; i++)
                {
                    if (i != 0)
                        variableModel.Range += ";";
                    string unitValue = variableModel.UnitsOfMeasure.FormatUnit((int)variableModel.Variable.UnitsType, (double)outputDiscreteValues.GetValue(i));
                    variableModel.Range += unitValue;
                }
                variableModel.Range += "}";
            }
            else  //范围限制
            {
                variableModel.LimitType = RangeLimitType.Range;
                double highValue = 0;
                double lowValue = 0;
                int condition = 0;
                variableModel.Variable.GetValueRangeValues(out lowValue, out condition, out highValue);
                string high = variableModel.UnitsOfMeasure.FormatUnit((int)variableModel.Variable.UnitsType, highValue);
                string low = variableModel.UnitsOfMeasure.FormatUnit((int)variableModel.Variable.UnitsType, lowValue);
                switch (condition)
                {
                    case 7:
                    case 39:
                    case 71:
                    case 103:
                        variableModel.Range = $"[{low};{high})";
                        break;
                    case 15:
                    case 47:
                    case 79:
                    case 111:
                        variableModel.Range = $"[{low};{high}]";
                        break;
                    case 3:
                    case 35:
                        variableModel.Range = $"[{low};)";
                        break;
                    case 1:
                    case 33:
                        variableModel.Range = $"({low};)";
                        break;
                    case 5:
                    case 37:
                    case 69:
                    case 101:
                        variableModel.Range = $"({low};{high})";
                        break;
                    case 13:
                    case 45:
                    case 77:
                    case 109:
                        variableModel.Range = $"({low};{high}]";
                        break;
                    case 12:
                    case 108:
                        variableModel.Range = $"(;{high}]";
                        break;
                    case 4:
                    case 100:
                        variableModel.Range = $"(;{high})";
                        break;
                }

            }
        }

        /// <summary>
        /// 判断是否为链接的变量
        /// </summary>
        /// <param name="variable">变量对象</param>
        /// <returns></returns>
        private bool GetLinkedVariable(SolidEdgeFramework.variable variable)
        {
            try
            {
                if (variable != null)
                {
                    SolidEdgeFramework.AttributeSets attributeSets = variable.AttributeSets;
                    if (variable.IsAttributeSetPresent["LinkVariableInfo"])
                        return true;
                    else
                        return false;
                }
                else
                    return false;
            }
            catch
            {
                return false;
            }
        }


    }
}
