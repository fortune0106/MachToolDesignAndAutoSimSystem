using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MainPage.Models;
using Newtonsoft.Json;

namespace MainPage.Services
{
    /// <summary>
    /// 尺寸修改服务：将建议的尺寸修改应用到 MTresult.json 并触发后续流程
    /// </summary>
    public static class SizeModificationService
    {
        /// <summary>
        /// 应用尺寸修改并发送到服务器
        /// </summary>
        /// <param name="sizeModifications">Key=DisplayName, Value=新值</param>
        /// <returns>成功/失败及消息</returns>
        public static async System.Threading.Tasks.Task<(bool Success, string Message)> ApplyAndSendAsync(Dictionary<string, string> sizeModifications)
        {
            if (sizeModifications == null || sizeModifications.Count == 0)
                return (false, "没有尺寸修改数据");

            // 1. 应用修改到 MTresult.json
            int updatedCount = ApplyToMTResult(sizeModifications);
            if (updatedCount == 0)
                return (false, "未找到匹配的 DisplayName，无法应用尺寸修改");

            // 2. 转换为发送格式
            MTresultConversionService.ConvertToSendFormat();

            // 3. 发送到服务器
            return await MTresultConversionService.SendToServerAsync();
        }

        /// <summary>
        /// 遍历 MTresult.json 所有零件的 VariablesJson_modify，按 DisplayName 匹配修改 Value
        /// </summary>
        private static int ApplyToMTResult(Dictionary<string, string> sizeModifications)
        {
            string mtResultPath = PathConfig.MTResultJson;
            if (!File.Exists(mtResultPath))
                throw new FileNotFoundException("MTresult.json 文件不存在");

            string jsonContent = File.ReadAllText(mtResultPath);
            var mtResult = JsonConvert.DeserializeObject<dynamic>(jsonContent);
            if (mtResult?.Parts == null)
                throw new InvalidOperationException("MTresult.json 格式错误");

            int updatedCount = 0;

            foreach (var part in mtResult.Parts)
            {
                // 优先使用 VariablesJson_modify，没有则用 VariablesJson
                string varJson = part.VariablesJson_modify?.ToString()
                              ?? part.VariablesJson?.ToString();
                if (string.IsNullOrEmpty(varJson)) continue;

                var variables = JsonConvert.DeserializeObject<List<Dictionary<string, object>>>(varJson);
                if (variables == null) continue;

                bool modified = false;
                foreach (var variable in variables)
                {
                    if (variable.TryGetValue("DisplayName", out var dnObj))
                    {
                        string displayName = dnObj?.ToString();
                        if (!string.IsNullOrEmpty(displayName) && sizeModifications.TryGetValue(displayName, out string newValue))
                        {
                            variable["Value"] = newValue;
                            modified = true;
                            updatedCount++;
                        }
                    }
                }

                if (modified)
                {
                    part.VariablesJson_modify = JsonConvert.SerializeObject(variables);
                }
            }

            // 保存回文件
            string updatedJson = JsonConvert.SerializeObject(mtResult, Formatting.Indented);
            File.WriteAllText(mtResultPath, updatedJson);

            return updatedCount;
        }
    }
}
