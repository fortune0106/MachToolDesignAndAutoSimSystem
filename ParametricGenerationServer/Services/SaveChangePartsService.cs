using Newtonsoft.Json;
using ParametricGenerationServer.Models;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace ParametricGenerationServer.Services
{
    /// <summary>
    /// Step格式保存
    /// </summary>
    public class SaveChangePartsService : ISaveChangePartsService
    {
        private ILogger<SaveChangePartsService> _logger;
        public SaveChangePartsService(ILogger<SaveChangePartsService> logger)
        {
            _logger = logger;
        }

        public int SaveChangeParts(SolidEdgeAssembly.AssemblyDocument topAssemblyDocument, string savePath, List<SuppressModel> suppressModels, out string resultInfo)
        {
            resultInfo = "";
            try
            {
                string fileName = Path.GetFileNameWithoutExtension(savePath);
                string filePath = Directory.CreateDirectory(Path.Combine(Path.GetDirectoryName(savePath), "save")).FullName;

                if (topAssemblyDocument != null)
                {
                    string stpName = fileName + ".stp";
                    string modifyStpName = $"{fileName}_Modify.stp";
                    string stpPath = Path.Combine(filePath, stpName);
                    string modifyStpPath = Path.Combine(filePath, modifyStpName);
                    topAssemblyDocument.SaveAs(stpPath);
                    _logger.LogInformation($"总装{stpPath}模型Stp文件生成完成");
                    if (suppressModels?.Count > 0)
                    {
                        foreach (var suppressModel in suppressModels)
                        {
                            try
                            {
                                SolidEdgeAssembly.SuppressComponent suppressComponent;
                                SolidEdgeAssembly.AssemblyDocument assemblyDocument = suppressModel.ParentDocument as SolidEdgeAssembly.AssemblyDocument;
                                if (suppressModel.suppressOccurrence.IsCopy)
                                    continue;
                                else if (suppressModel.suppressOccurrence.IsPatternItem)
                                {
                                    SuppressPatternItemOccurrence(assemblyDocument, suppressModel.suppressOccurrence);
                                }
                                else
                                    assemblyDocument.SetSuppressComponent(suppressModel.suppressOccurrence, out suppressComponent);
                            }
                            catch (Exception ex)
                            {
                                _logger.LogInformation($"模型{suppressModel.suppressOccurrence.Name}抑制错误，{ex.Message}");
                            }

                        }

                    }
                    topAssemblyDocument.SaveAs(modifyStpPath);
                    _logger.LogInformation($"修改模型{modifyStpPath}模型Stp文件生成完成");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"另存Step文件错误,{ex.Message}");
                resultInfo = $"另存Step文件错误,{ex.Message}";
                return -1;
            }
            return 0;
        }
        /// <summary>
        /// 保存修改模型JSon
        /// </summary>
        /// <param name="changeParts">改变的部件集合</param>
        /// <param name="filePath">保存路径</param>
        public int SaveChangePartsJson(List<string> changeParts, string savePath, out string resultInfo)
        {
            resultInfo = "";
            try
            {
                string fileName = Path.GetFileNameWithoutExtension(savePath);
                string filePath = Directory.CreateDirectory(Path.Combine(Path.GetDirectoryName(savePath), "save")).FullName;
                var obj = new { ChangePart = changeParts };
                string jsonName = $"{fileName}_ChangePart.json";
                string jsonPath = Path.Combine(filePath, jsonName);
                string json = JsonConvert.SerializeObject(obj, Formatting.Indented);
                File.WriteAllText(jsonPath, json);
                _logger.LogInformation($"修改模型{jsonPath}模型Json文件生成完成");
            }
            catch (Exception ex)
            {
                _logger.LogError($"另存Json文件错误,{ex.Message}");
                resultInfo = $"另存Json文件错误,{ex.Message}";
                return -1;
            }
            return 0;

        }


        /// <summary>
        /// 抑制阵列部件
        /// </summary>
        /// <param name="assemblyDocument">抑制的装配文档</param>
        /// <param name="suppressOccurrence">抑制的部件</param>
        private void SuppressPatternItemOccurrence(SolidEdgeAssembly.AssemblyDocument assemblyDocument, SolidEdgeAssembly.Occurrence suppressOccurrence)
        {
            SolidEdgeAssembly.AssemblyPatternOccurrence suppressPatternOccurrence = null;
            if (assemblyDocument != null)
            {
                SolidEdgeAssembly.AssemblyPatterns patterns = assemblyDocument.AssemblyPatterns;
                bool existSamePattern = false;

                if (patterns != null && patterns.Count > 0)
                {
                    foreach (SolidEdgeAssembly.AssemblyPattern pattern in patterns)
                    {
                        if (existSamePattern) break;
                        if (pattern.Count > 0)
                        {
                            foreach (SolidEdgeAssembly.AssemblyPatternOccurrence patternOccurrence in pattern)
                            {
                                if (existSamePattern) break;
                                Array occurrences = Array.CreateInstance(typeof(SolidEdgeAssembly.Occurrence), 0);
                                patternOccurrence.GetOccurrences(ref occurrences);
                                for (int i = 0; i < occurrences.Length; i++)
                                {
                                    if (suppressOccurrence.OccurrenceID == ((SolidEdgeAssembly.Occurrence)occurrences.GetValue(i)).OccurrenceID)
                                    {
                                        existSamePattern = true;
                                        suppressPatternOccurrence = patternOccurrence;
                                        break;
                                    }
                                }
                            }
                        }
                    }
                }
            }
            if (suppressPatternOccurrence != null)
                suppressPatternOccurrence.Suppress = true;
        }


    }
}
