using ParametricGenerationServer.Models;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace ParametricGenerationServer.Services
{
    /// <summary>
    /// 创建装配模型服务
    /// </summary>
    public class CreateAssemblyService : ICreateAssemblyService
    {
        /// <summary>
        /// 保存修改部件服务
        /// </summary>
        private ISaveChangePartsService _saveChangePartsService;
        private ILogger<CreateAssemblyService> _logger;

        public CreateAssemblyService(ISaveChangePartsService saveChangePartsService, ILogger<CreateAssemblyService> logger)
        {
            _saveChangePartsService = saveChangePartsService;
            _logger = logger;
        }

        public int CreateAssemblyModel(List<OccurrenceModel> occurrenceModels, string standardAssemblyPath, string savePath, out string resultInfo, out string topAssemblyPath, string existmodify = null, List<string> sizeChangeParts = null)
        {
            resultInfo = "";
            topAssemblyPath = "";
            
            // 判断是直接打开还是需要打包
            if (!string.IsNullOrEmpty(existmodify) && File.Exists(existmodify))
            {
                topAssemblyPath = existmodify;
                _logger.LogInformation($"使用完整路径模式，直接打开文件: {topAssemblyPath}");
            }
            else
            {
                // 配置路径模式：每次都重新打包标准模型
                topAssemblyPath = ExportStandardAssemblyModel(standardAssemblyPath, savePath, out resultInfo);
                if (File.Exists(topAssemblyPath))
                {
                    _logger.LogInformation($"{topAssemblyPath}模型文件生成完成");
                }
            }
            
            if (File.Exists(topAssemblyPath))
            {
                _logger.LogInformation($"3D软件启动");
                Type type = Type.GetTypeFromProgID("SolidEdge.Application");
                SolidEdgeFramework.Application application = (SolidEdgeFramework.Application)Activator.CreateInstance(type);
                if (application != null)
                {
                    try
                    {
                        application.DisplayAlerts = false;
                        application.Visible = false;
                        _logger.LogInformation($"{topAssemblyPath}模型文件打开");
                        SolidEdgeAssembly.AssemblyDocument topAssemblyDocument = application.Documents.Open(topAssemblyPath);//从topAssemblyPath文件路径打开装配体
                        List<SuppressModel> suppressModels = new List<SuppressModel>();
                        List<string> changeParts = new List<string>();
                        List<OccurrenceEditInfoModel> addedOccurrenceInfoModels = new List<OccurrenceEditInfoModel>();
                        if (topAssemblyDocument != null)
                        {
                            _logger.LogInformation($"{topAssemblyPath}模型文件打开完成,获取所有部件原有位置信息");
                            List<OccurrenceEditInfoModel> allOccurrenceInfos = new List<OccurrenceEditInfoModel>();
                            bool existEdit;
                            GetEditedOccurrenceInfos(topAssemblyDocument, topAssemblyDocument.Occurrences, null, allOccurrenceInfos, true, suppressModels, changeParts, out existEdit);
                            
                            // 加载或创建V0基线
                            List<OccurrenceBaselineModel> v0Baseline = LoadOrCreateV0Baseline(topAssemblyPath, allOccurrenceInfos);
                            ApplyV0BaselineToOccurrenceInfos(allOccurrenceInfos, v0Baseline); // 将 V0 baseline 应用到 allOccurrenceInfos（设置 OldMatrix 为 V0 的值）

                            _logger.LogInformation($"开始修改变量信息");
                            bool existEditVariable;
                            EditVariable(topAssemblyDocument, occurrenceModels, savePath, true, out existEditVariable);
                            bool existEditedOccurrence;
                            EditOccurrenceVariables(topAssemblyDocument.Occurrences, occurrenceModels, savePath, topAssemblyDocument, out existEditedOccurrence, allOccurrenceInfos, addedOccurrenceInfoModels);
                            _logger.LogInformation($"修改变量信息完成");
                            topAssemblyDocument.UpdateAll();
                            
                            // 清空并使用原来的 GetEditedOccurrenceInfos 对比 V0
                            suppressModels.Clear();
                            changeParts.Clear();
                            _logger.LogInformation("对比V0基线");
                            GetEditedOccurrenceInfos(topAssemblyDocument, topAssemblyDocument.Occurrences, null, allOccurrenceInfos, false, suppressModels, changeParts, out existEdit);
                            
                            // 合并尺寸变化零件
                            MergeSizeChangeParts(changeParts, sizeChangeParts);
                            // 从 suppressModels 中移除已变化的部件
                            RemoveChangedPartsFromSuppress(suppressModels, changeParts);

                            //topAssemblyDocument.UpdateAll();
                            topAssemblyDocument.Save();
                            _logger.LogInformation($"模型保存完成");

                            string saveInfo;
                            _logger.LogInformation($"开始保存修改部件Step文件");
                            _saveChangePartsService.SaveChangeParts(topAssemblyDocument, topAssemblyPath, suppressModels, out saveInfo);
                            if (!string.IsNullOrEmpty(saveInfo))
                                resultInfo += saveInfo;
                            _logger.LogInformation($"开始保存修改部件json文件");
                            _saveChangePartsService.SaveChangePartsJson(changeParts, topAssemblyPath, out saveInfo);
                            NormalizeChangePartPrefix(topAssemblyPath);
                            if (!string.IsNullOrEmpty(saveInfo))
                            {
                                if (!string.IsNullOrEmpty(resultInfo))
                                    resultInfo += "," + saveInfo;
                            }
                            try
                            {
                                topAssemblyDocument.Close(false);
                            }
                            catch
                            {

                            }
                            if (!string.IsNullOrEmpty(resultInfo))
                                return -1;
                        }
                        else
                        {
                            _logger.LogError($"{topAssemblyPath}模型文件打开失败");
                            resultInfo = $"修改标准模型编辑错误，模型文件打开失败。";
                            return -1;

                        }
                    }
                    catch (Exception ex)
                    {
                        resultInfo = $"修改标准模型编辑错误，{ex.Message}。";
                        return -1;
                    }
                    finally
                    {
                        if (application != null)
                        {
                            application.Quit();
                        }
                        _logger.LogInformation($"3D软件退出");
                    }
                }
                else
                {
                    _logger.LogError($"3D软件启动失败");
                    resultInfo = "服务器3D软件启动失败";
                    return -1;
                }
            }
            else
            {
                _logger.LogError($"{topAssemblyPath}模型文件未能生成");
                resultInfo = $"标准模型打包错误，{resultInfo}";
                return -1;
            }
            _logger.LogInformation($"生成成功");
            resultInfo = "生成成功";
            return 0;
        }

        /// <summary>
        /// 获取编辑的部件信息集合
        /// </summary>
        /// <param name="parentDocument">父文档</param>
        /// <param name="occurrences">部件集合</param>
        /// <param name="occurrenceInfoModels">总装所有部件集合</param>
        /// <param name="addOldMatrix">是否是添加旧位置矩阵</param>
        /// <param name="suppressModels">抑制部件集合</param>
        /// <param name="changeParts">存在部件修改的部件名称集合</param>
        /// <param name="isExistEdit">是否存在修改</param>
        private void GetEditedOccurrenceInfos(dynamic parentDocument, SolidEdgeAssembly.Occurrences occurrences, Array parentMatrix, List<OccurrenceEditInfoModel> occurrenceInfoModels, bool addOldMatrix, List<SuppressModel> suppressModels
            , List<string> changeParts, out bool isExistEdit)
        {
            isExistEdit = false;
            if (occurrences?.Count > 0)
            {

                foreach (SolidEdgeAssembly.Occurrence occ in occurrences)
                {
                    try
                    {
                        var sameOccurrence = occurrenceInfoModels.Where(o => o.Occurrence.OccurrenceFileName == occ.OccurrenceFileName && o.Occurrence.Name == occ.Name
                     && o.Occurrence.OccurrenceID == occ.OccurrenceID).FirstOrDefault();
                        if (sameOccurrence != null && !addOldMatrix)
                        {
                            Array transform = Array.CreateInstance(typeof(double), 0);
                            occ.GetMatrix(ref transform);
                            if (parentMatrix != null)
                                transform = MultiplyLeft(transform, parentMatrix);
                            sameOccurrence.NewMatrix = transform;
                            bool existPositionChange = !IsMatrixEqual(transform, sameOccurrence.OldMatrix, 1e-6);
                            bool currenceOccExistEdit = false;
                            if (sameOccurrence.IsExistEdit || existPositionChange)
                            {
                                currenceOccExistEdit = true;
                                isExistEdit = true;
                            }
                            if (occ.Subassembly) //子装配
                            {
                                SolidEdgeAssembly.Occurrences subOccurrences = occ.OccurrenceDocument.Occurrences;

                                bool subExistEdit;
                                GetEditedOccurrenceInfos(occ.OccurrenceDocument, subOccurrences, transform, occurrenceInfoModels, addOldMatrix, suppressModels, changeParts, out subExistEdit);
                                if (!currenceOccExistEdit && !subExistEdit)  //当前部件不存在修改，子部件集合也不存在修改
                                {
                                    SuppressModel suppressModel = new SuppressModel() { ParentDocument = parentDocument };
                                    suppressModel.suppressOccurrence = occ;
                                    suppressModels.Add(suppressModel);
                                }
                                else
                                {
                                    string fileName = Path.GetFileName(sameOccurrence.Occurrence.OccurrenceFileName);
                                    if (!changeParts.Contains(fileName))
                                        changeParts.Add(fileName);
                                    isExistEdit = true;
                                }
                            }
                            else
                            {
                                if (!currenceOccExistEdit)
                                {
                                    SuppressModel suppressModel = new SuppressModel() { ParentDocument = parentDocument };
                                    suppressModel.suppressOccurrence = occ;
                                    suppressModels.Add(suppressModel);
                                }
                                else
                                {
                                    string fileName = Path.GetFileName(sameOccurrence.Occurrence.OccurrenceFileName);
                                    if (!changeParts.Contains(fileName))
                                        changeParts.Add(fileName);
                                }
                            }
                        }
                        else if (addOldMatrix)//增加旧位置矩阵
                        {
                            OccurrenceEditInfoModel occurrenceInfoModel = new OccurrenceEditInfoModel() { Occurrence = occ };

                            Array transform = Array.CreateInstance(typeof(double), 0);
                            occ.GetMatrix(ref transform);
                            if (parentMatrix != null)
                                transform = MultiplyLeft(transform, parentMatrix);
                            occurrenceInfoModel.OldMatrix = transform;
                            occurrenceInfoModels.Add(occurrenceInfoModel);
                            if (occ.Subassembly)
                            {
                                SolidEdgeAssembly.Occurrences subOccurrences = occ.OccurrenceDocument.Occurrences;
                                bool subExistEdit;
                                GetEditedOccurrenceInfos(occ.OccurrenceDocument, subOccurrences, transform, occurrenceInfoModels, addOldMatrix, suppressModels, changeParts, out subExistEdit);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        if (addOldMatrix)
                            _logger.LogError($"{occ.Name}第一次模型信息获取错误，{ex.Message}");
                        else
                            _logger.LogError($"{occ.Name}第二次模型信息获取错误，{ex.Message}");

                    }
                }
            }
        }

        /// <summary>
        /// 将OccurrenceEditInfoModel转换为OccurrenceBaselineModel
        /// </summary>
        private List<OccurrenceBaselineModel> ConvertToBaseline(List<OccurrenceEditInfoModel> occurrenceInfos)
        {
            var baseline = new List<OccurrenceBaselineModel>();
            foreach (var info in occurrenceInfos)
            {
                baseline.Add(new OccurrenceBaselineModel
                {
                    OccurrenceFileName = info.Occurrence.OccurrenceFileName,
                    Name = info.Occurrence.Name,
                    OccurrenceID = info.Occurrence.OccurrenceID,
                    IsSubassembly = info.Occurrence.Subassembly,
                    OldMatrix = info.OldMatrix.Cast<double>().ToArray()
                });
            }
            return baseline;
        }

        /// <summary>
        /// 合并尺寸变化零件到changeParts（去重，保留带标签版本）
        /// </summary>
        private void MergeSizeChangeParts(List<string> changeParts, List<string> sizeChangeParts)
        {
            if (sizeChangeParts == null || sizeChangeParts.Count == 0) return;
            
            foreach (var part in sizeChangeParts)
            {
                if (string.IsNullOrEmpty(part)) continue;
                
                string baseName = part.Split('(')[0];
                // 去掉前缀
                baseName = baseName.Contains(':') ? baseName.Split(':')[1] : baseName;
                
                // 移除相同基础名称的其他版本
                changeParts.RemoveAll(p => 
                {
                    string pBaseName = p.Split('(')[0];
                    pBaseName = pBaseName.Contains(':') ? pBaseName.Split(':')[1] : pBaseName;
                    return pBaseName == baseName;
                });
                // 添加当前版本
                changeParts.Add(part);
            }
        }

        /// <summary>
        /// 从 suppressModels 中移除 changeParts 中的部件
        /// </summary>
        private void RemoveChangedPartsFromSuppress(List<SuppressModel> suppressModels, List<string> changeParts)
        {
            if (changeParts == null || changeParts.Count == 0) return;
            
            suppressModels.RemoveAll(s =>
            {
                string fileName = s.suppressOccurrence.Name.Split(':')[0];
                return changeParts.Any(part => 
                {
                    string partBaseName = part.Split('(')[0];
                    partBaseName = partBaseName.Contains(':') ? partBaseName.Split(':')[1] : partBaseName;
                    return partBaseName == fileName;
                });
            });
        }

        private class ChangePartOutput
        {
            public List<string> ChangePart { get; set; }
        }

        /// <summary>
        /// 仅给“无前缀且无后缀”的条目补前缀。
        /// 前缀来源为首个“有前缀且无后缀”的条目（例如：YS7232_TEST:xxx.par）。
        /// </summary>
        private void NormalizeChangePartPrefix(string topAssemblyPath)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(topAssemblyPath) || !File.Exists(topAssemblyPath)) return;

                string fileName = Path.GetFileNameWithoutExtension(topAssemblyPath);
                string saveDir = Path.Combine(Path.GetDirectoryName(topAssemblyPath), "save");
                string jsonPath = Path.Combine(saveDir, $"{fileName}_ChangePart.json");
                _logger.LogInformation($"[NormalizeChangePartPrefix] topAssemblyPath={topAssemblyPath}");
                _logger.LogInformation($"[NormalizeChangePartPrefix] jsonPath={jsonPath}");
                _logger.LogInformation($"[NormalizeChangePartPrefix] 文件存在={File.Exists(jsonPath)}");
                if (!File.Exists(jsonPath)) return;

                var output = JsonSerializer.Deserialize<ChangePartOutput>(File.ReadAllText(jsonPath));
                if (output?.ChangePart == null || output.ChangePart.Count == 0) return;

                string prefix = output.ChangePart
                    .FirstOrDefault(p => !string.IsNullOrWhiteSpace(p) && p.Contains(":") && !HasSuffixTag(p))
                    ?.Split(':')[0];

                _logger.LogInformation($"[NormalizeChangePartPrefix] 提取前缀={prefix}");
                if (string.IsNullOrWhiteSpace(prefix)) return;

                bool changed = false;
                for (int i = 0; i < output.ChangePart.Count; i++)
                {
                    string item = output.ChangePart[i];
                    if (string.IsNullOrWhiteSpace(item)) continue;

                    // 只处理：没有前缀、也没有后缀标签的条目
                    if (!item.Contains(":") && !HasSuffixTag(item))
                    {
                        _logger.LogInformation($"[NormalizeChangePartPrefix] 补前缀: {item} → {output.ChangePart[i]}");
                        output.ChangePart[i] = $"{prefix}:{item}";
                        changed = true;
                    }
                _logger.LogInformation($"[NormalizeChangePartPrefix] 是否修改={changed}");
                }

                if (changed)
                {
                    string normalized = JsonSerializer.Serialize(output, new JsonSerializerOptions { WriteIndented = true });
                    File.WriteAllText(jsonPath, normalized);
                    _logger.LogInformation($"ChangePart 前缀补全完成: {jsonPath}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"ChangePart 前缀补全失败: {ex.Message}");
            }
        }

        private static bool HasSuffixTag(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return false;
            return Regex.IsMatch(value, @"[\(（](remove|replace)[\)）]\s*$", RegexOptions.IgnoreCase);
        }

        /// <summary>
        /// 将 V0 baseline 应用到 OccurrenceEditInfoModel 列表（设置 OldMatrix 为 V0 的值）
        /// </summary>
        private void ApplyV0BaselineToOccurrenceInfos(List<OccurrenceEditInfoModel> allOccurrenceInfos, List<OccurrenceBaselineModel> v0Baseline)
        {
            foreach (var info in allOccurrenceInfos)
            {
                string currentFileName = Path.GetFileName(info.Occurrence.OccurrenceFileName);
                var baselineItem = v0Baseline.FirstOrDefault(b =>
                    Path.GetFileName(b.OccurrenceFileName) == currentFileName &&
                    b.Name == info.Occurrence.Name &&
                    b.OccurrenceID == info.Occurrence.OccurrenceID);
                
                if (baselineItem != null)
                {
                    // 将 V0 的矩阵设置为 OldMatrix
                    info.OldMatrix = baselineItem.OldMatrix.Cast<object>().ToArray();
                }
            }
        }

        /// <summary>
        /// 加载或创建V0基线
        /// </summary>
        private List<OccurrenceBaselineModel> LoadOrCreateV0Baseline(string topAssemblyPath, List<OccurrenceEditInfoModel> allOccurrenceInfos)
        {
            string jsonPath = Path.Combine(Path.GetDirectoryName(topAssemblyPath), "V0_Baseline.json");
            
            try
            {
                if (File.Exists(jsonPath))
                {
                    var baseline = JsonSerializer.Deserialize<List<OccurrenceBaselineModel>>(File.ReadAllText(jsonPath));
                    _logger.LogInformation($"V0基线已加载({baseline.Count}个部件)");
                    return baseline;
                }
                else
                {
                    var baseline = ConvertToBaseline(allOccurrenceInfos);
                    File.WriteAllText(jsonPath, JsonSerializer.Serialize(baseline, new JsonSerializerOptions { WriteIndented = true }));
                    _logger.LogInformation($"V0基线已创建({baseline.Count}个部件)");
                    return baseline;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"V0基线处理失败: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// 打包出标准模型
        /// </summary>
        /// <param name="standardAssemblyPath">标准模型路径</param>
        /// <param name="savePath">保存路径</param>
        /// <param name="resultStr">打包结果返回值</param>
        /// <returns>新路径</returns>

        private string ExportStandardAssemblyModel(string standardAssemblyPath, string savePath, out string resultStr)
        {
            string topAssemblyPath = "";
            resultStr = "";
            DesignManager.Application application = null;
            if (File.Exists(standardAssemblyPath))
            {
                try
                {
                    _logger.LogInformation($"设计管理器启动");
                    Type type = Type.GetTypeFromProgID("DesignManager.Application");
                    application = new DesignManager.Application(); //(DesignManager.Application)Activator.CreateInstance(type);
                    application.DisplayAlerts = 0;
                    application.Visible = 0;
                    _logger.LogInformation($"设计管理器打开{standardAssemblyPath}标准模型");
                    DesignManager.Document document = application.OpenFileInDesignManager(standardAssemblyPath);
                    application.SetActionForAllFiles(DesignManager.DesignManagerAction.SaveAsAllAction, savePath);
                    _logger.LogInformation($"设计管理器执行打包命令");
                    if (application.PerformAction() == 0)
                    {
                        topAssemblyPath = Path.Combine(savePath, Path.GetFileName(standardAssemblyPath));
                        _logger.LogInformation($"设计管理器打包成功");
                    }
                    else
                        _logger.LogError($"设计管理器打包失败");
                }
                catch (Exception ex)
                {
                    _logger.LogError($"设计管理器错误{ex.Message}");
                    resultStr = ex.Message;
                }
                finally
                {
                    if (application != null)
                        application.Quit();
                    _logger.LogInformation($"设计管理器关闭");
                }

            }
            else
            {
                _logger.LogError($"标准模型文件不存在");
                resultStr = "标准模型文件不存在";
            }
            return topAssemblyPath;
        }

        /// <summary>
        /// 修改部件变量
        /// </summary>
        /// <param name="occurrences">部件集合</param>
        /// <param name="occurrenceModels">存在修改的部件对象集合</param>
        /// <param name="addedOccurrences">已经编辑过的部件名称集合</param>
        /// <param name="savePath">保存路径</param>
        /// <param name="parentDocument">父文档</param>
        /// <param name="existEditedOccurrence">当前部件集合是否存在变量修改部件</param>
        /// <param name="allOccurrenceInfos">总装所有部件信息集合</param>
        /// <param name="addedOccurrenceInfoModels">已经添加的部件信息集合</param>
        private void EditOccurrenceVariables(SolidEdgeAssembly.Occurrences occurrences, List<OccurrenceModel> occurrenceModels,
            string savePath, dynamic parentDocument, out bool existEditedOccurrence, List<OccurrenceEditInfoModel> allOccurrenceInfos, List<OccurrenceEditInfoModel> addedOccurrenceInfoModels)
        {
            existEditedOccurrence = false;
            foreach (SolidEdgeAssembly.Occurrence occurrence in occurrences)
            {
                try
                {
                    var sameOcc = allOccurrenceInfos.Where(o => o.Occurrence.OccurrenceID == occurrence.OccurrenceID && o.Occurrence.Name == occurrence.Name).FirstOrDefault();
                    if (sameOcc == null)
                        continue;
                    var addedOccurrenceInfo = addedOccurrenceInfoModels.Where(o => o.Occurrence.OccurrenceID == occurrence.OccurrenceID && o.Occurrence.Name == occurrence.Name).FirstOrDefault();
                    if (addedOccurrenceInfo != null)  //该部件的变量编辑已经添加
                    {
                        sameOcc.IsExistEdit = addedOccurrenceInfo.IsExistEdit;
                        continue;
                    }
                    else
                    {
                        addedOccurrenceInfoModels.Add(sameOcc);
                    }

                    bool isWritable = true;
                    try
                    {
                        occurrence.MakeWritable(); //设置模型可以编辑
                    }
                    catch
                    {
                        isWritable = false;
                    }
                    bool existEditVariable;
                    EditVariable(occurrence.OccurrenceDocument, occurrenceModels, savePath, isWritable, out existEditVariable);
                    if (existEditVariable)
                        sameOcc.IsExistEdit = true;
                    string partName = Path.GetFileNameWithoutExtension(occurrence.OccurrenceFileName);
                    if (occurrence.Subassembly)  //子部件
                    {
                        SolidEdgeAssembly.Occurrences subOccurrences = occurrence.OccurrenceDocument.Occurrences;
                        bool subExistEditedOccurrence;
                        EditOccurrenceVariables(subOccurrences, occurrenceModels, savePath, occurrence.OccurrenceDocument,
                            out subExistEditedOccurrence, allOccurrenceInfos, addedOccurrenceInfoModels);
                        if (subExistEditedOccurrence) //子部件存在修改
                        {
                            existEditedOccurrence = true;
                        }
                    }
                }
                catch (Exception ex)
                {
                    string fullPath = occurrence.OccurrenceFileName;
                    var sameOccurrenceModel = occurrenceModels?.Where((o) => Path.GetFileName(o.Path) == Path.GetFileName(occurrence.OccurrenceFileName)).FirstOrDefault();
                    if (sameOccurrenceModel?.Variables != null)
                    {
                        foreach (var editedVariable in sameOccurrenceModel.Variables)
                        {
                            editedVariable.EditResult = $"修改失败:{ex.Message}";
                        }
                    }
                }

            }
        }

        /// <summary>
        /// 编辑部件变量
        /// </summary>
        /// <param name="document">当前文档</param>
        /// <param name="occurrenceModels">存在变量修改的部件集合</param>
        /// <param name="savePath">保存路径</param>
        /// <param name="isWritable">是否只读</param>
        /// <param name="existEditVariable">是否存在变量修改</param>
        private void EditVariable(dynamic document, List<OccurrenceModel> occurrenceModels, string savePath, bool isWritable, out bool existEditVariable)
        {
            existEditVariable = false;
            string fullPath = document.FullName;
            List<VariableModel> variableModels = new List<VariableModel>();
            //var sameOccurrenceModel = occurrenceModels?.Where((o) => Path.Combine(savePath, Path.GetFileName(o.Path)) == fullPath).FirstOrDefault();
            var sameOccurrenceModel = occurrenceModels?.FirstOrDefault(o => Path.Combine(savePath, o.Path.Substring(o.Path.IndexOfAny(new[] { '\\', '/' }) + 1)) == fullPath);
            if (sameOccurrenceModel != null)
                variableModels = sameOccurrenceModel.Variables;
            if (variableModels?.Count > 0)
            {
                _logger.LogInformation($"修改模型{fullPath}变量");
                if (!isWritable) //无法修改模型
                {
                    _logger.LogError($"该文件为只读,修改失败");
                    foreach (var editedVariable in variableModels)
                    {
                        editedVariable.EditResult = "该文件为只读,修改失败";
                    }
                    return;
                }
                try
                {

                    SolidEdgeFramework.Variables variables = (SolidEdgeFramework.Variables)document.Variables;
                    SolidEdgeFramework.UnitsOfMeasure unitsOfMeasure = document.UnitsOfMeasure;
                    string pFindCriterium = "*";
                    object namedBy = SolidEdgeConstants.VariableNameBy.seVariableNameByBoth;
                    object varType = SolidEdgeConstants.VariableVarType.SeVariableVarTypeBoth;
                    object caseInsensitive = false;
                    SolidEdgeFramework.VariableList variableList = (SolidEdgeFramework.VariableList)variables.Query(pFindCriterium, namedBy, varType, caseInsensitive);
                    foreach (var editedVariable in variableModels)
                    {

                        try
                        {
                            var variable = variableList.Item(editedVariable.VariableName);
                            if (!string.IsNullOrEmpty(editedVariable.VariableValue))
                            {
                                double value;
                                if (double.TryParse(editedVariable.VariableValue, out value))
                                {
                                    dynamic oldValue = variable.Value;
                                    dynamic unitValue = unitsOfMeasure.ParseUnit((int)variable.UnitsType, editedVariable.VariableValue);
                                    variable.Value = unitValue;
                                    if ((double)variable.Value == unitValue)
                                    {
                                        _logger.LogInformation($"修改变量{editedVariable.VariableName}成功");
                                        editedVariable.EditResult = "修改成功";
                                    }
                                    else
                                    {
                                        _logger.LogInformation($"修改变量{editedVariable.VariableName}失败");
                                        editedVariable.EditResult = "修改失败";
                                    }
                                }
                                else
                                {
                                    _logger.LogInformation($"修改变量{editedVariable.VariableName}失败，不是正确的数字格式");
                                    editedVariable.EditResult = "修改失败，不是正确的数字格式";
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogInformation($"修改变量{editedVariable.VariableName}失败，{ex.Message}");
                            editedVariable.EditResult = $"修改失败:{ex.Message}";
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogInformation($"修改模型{fullPath}变量失败，{ex.Message}");
                    foreach (var editedVariable in variableModels)
                    {
                        editedVariable.EditResult = $"修改失败:{ex.Message}";
                    }
                }
            }
        }


        /// <summary>
        /// 4×4矩阵乘法（左乘：a × b）
        /// </summary>
        /// <param name="a">左矩阵（4×4，长度16的Array）</param>
        /// <param name="b">右矩阵（4×4，长度16的Array）</param>
        /// <returns>乘积矩阵（4×4，长度16的Array）</returns>
        private Array MultiplyLeft(Array a, Array b)
        {
            if (a.Length != 16 || b.Length != 16)
                throw new ArgumentException("矩阵必须是4×4（长度16）");

            Array result = Array.CreateInstance(typeof(double), 16);
            for (int row = 0; row < 4; row++)
            {
                for (int col = 0; col < 4; col++)
                {
                    double sum = 0;
                    for (int k = 0; k < 4; k++)
                    {
                        sum += (double)a.GetValue(row * 4 + k) * (double)b.GetValue(k * 4 + col);
                    }
                    result.SetValue(sum, row * 4 + col);
                }
            }

            return result;
        }

        /// <summary>
        /// 比较两个矩阵是否相等（带容差）
        /// </summary>
        private bool IsMatrixEqual(Array a, Array b, double tolerance = 1e-6)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
            {
                if (Math.Abs((double)a.GetValue(i) - (double)b.GetValue(i)) > tolerance)
                    return false;
            }
            return true;
        }
    }
}
