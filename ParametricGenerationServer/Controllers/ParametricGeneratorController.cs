using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using ParametricGenerationServer.Models;
using ParametricGenerationServer.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace ParametricGenerationServer.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ParametricGeneratorController : ControllerBase
    {
        /// <summary>
        /// 服务接口
        /// </summary>
        private IConfigSettingService _configSettingService;
        private ICreateAssemblyService _createAssemblyService;
        private ILogger<ParametricGeneratorController> _logger;
        /// <summary>
        /// 锁
        /// </summary>
        private static readonly object _lockObj = new object();

        public ParametricGeneratorController(IConfigSettingService configSettingService,ICreateAssemblyService createAssemblyService,
            ILogger<ParametricGeneratorController> logger)
        {
            _logger = logger;
            _configSettingService = configSettingService;
            _createAssemblyService = createAssemblyService;
        }


        [HttpPost]
        public IActionResult CreateParametricAssemblyModel([FromBody] object requestData)
        {
            lock (_lockObj)
            {
                try
                {
                    var requestModel = JsonConvert.DeserializeObject<RequestModel>(requestData.ToString());
                    if (requestModel != null)
                    {
                        _logger.LogInformation($"接收到{requestModel.Type}_{requestModel.Spec}模型生成请求");
                        string resultInfo;
                        int result;
                        
                        if (string.IsNullOrEmpty(requestModel.StandardAssemblyPath))
                        {
                            // 使用配置路径
                            string savePath = _configSettingService.LoadSavePath($"{requestModel.Type}_{requestModel.Spec}", requestModel.form);
                            string standardAssemblyPath = _configSettingService.LoadStandardAssemblyPath();
                            string standardModelFolder = Path.Combine(standardAssemblyPath, $"{requestModel.Type}_{requestModel.Spec}");
                            
                            if (!Directory.Exists(standardModelFolder))
                            {
                                _logger.LogError($"标准模型文件夹不存在: {standardModelFolder}");
                                return Ok(new ResponseModel
                                {
                                    Status = "error",
                                    Result = "标准模型文件夹不存在",
                                    Occurrences = null,
                                    TopAssemblyPath = null
                                });
                            }
                            
                            string[] asmFiles = Directory.GetFiles(standardModelFolder, "*.asm")
                                .Where(f => !Path.GetFileName(f).Equals("new.asm", StringComparison.OrdinalIgnoreCase))
                                .ToArray();
                            string standardModelPath = asmFiles[0];
                            (standardModelPath, savePath) = ConvertToSimplePathsIfNeeded(standardModelPath, savePath, requestModel.form); // 简化模型
                            _logger.LogInformation($"开始生成{requestModel.Type}_{requestModel.Spec}模型，使用标准文件: {standardModelPath}");
                            result = _createAssemblyService.CreateAssemblyModel(requestModel.Occurrences, standardModelPath, savePath, out resultInfo, out string topAssemblyPath1, requestModel.StandardAssemblyPath, requestModel.SizeChangeParts);
                            
                            ResponseModel responseModel1 = new ResponseModel() 
                            { 
                                Occurrences = requestModel.Occurrences, 
                                Result = resultInfo, 
                                Status = result == 0 ? "success" : "error",
                                TopAssemblyPath = topAssemblyPath1
                            };
                            return Ok(responseModel1);
                        }
                        else
                        {
                            // 使用完整路径
                            _logger.LogInformation($"开始生成{requestModel.Type}_{requestModel.Spec}模型");
                            string fileDirectory = Path.GetDirectoryName(requestModel.StandardAssemblyPath);
                            result = _createAssemblyService.CreateAssemblyModel(requestModel.Occurrences, requestModel.StandardAssemblyPath, fileDirectory, out resultInfo, out string topAssemblyPath2, requestModel.StandardAssemblyPath, requestModel.SizeChangeParts);
                            
                            ResponseModel responseModel2 = new ResponseModel() 
                            { 
                                Occurrences = requestModel.Occurrences, 
                                Result = resultInfo, 
                                Status = result == 0 ? "success" : "error",
                                TopAssemblyPath = topAssemblyPath2
                            };
                            return Ok(responseModel2);
                        }
                    }
                    else
                    {
                        _logger.LogError($"{requestModel.Type}_{requestModel.Spec}请求对象格式错误");
                        return Ok(new ResponseModel
                        {
                            Status = "error",
                            Result = "请求对象格式错误。",
                            Occurrences = null,
                            TopAssemblyPath = null
                        });
                    }

                }
                catch (Exception ex)
                {
                    _logger.LogError($"{ex.Message}");
                    return Ok(new ResponseModel
                    {
                        Status = "error",
                        Result = ex.Message,
                        Occurrences = null,
                        TopAssemblyPath = null
                    });
                }
            }
          
        }

        private static (string StandardModelPath, string SavePath) ConvertToSimplePathsIfNeeded(string standardModelPath, string savePath, string requestType)
        {
            if (!string.Equals(requestType, "Simple", StringComparison.OrdinalIgnoreCase))
            {
                return (standardModelPath, savePath);
            }

            return (ConvertIfNeeded(standardModelPath, ConvertModelPathToSimple), ConvertIfNeeded(savePath, ConvertSavePathToSimple));
        }

        private static string ConvertIfNeeded(string path, Func<string, string> converter)
        {
            if (string.IsNullOrWhiteSpace(path) || path.IndexOf("Simple", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return path;
            }

            return converter(path);
        }

        private static string ConvertModelPathToSimple(string standardModelPath)
        {
            if (string.IsNullOrWhiteSpace(standardModelPath)) return standardModelPath;

            const string fromSegment = "\\models\\";
            const string toSegment = "\\Simple\\";
            int index = standardModelPath.IndexOf(fromSegment, StringComparison.OrdinalIgnoreCase);
            if (index < 0) return standardModelPath;

            return standardModelPath.Substring(0, index) + toSegment + standardModelPath.Substring(index + fromSegment.Length);
        }

        private static string ConvertSavePathToSimple(string savePath)
        {
            if (string.IsNullOrWhiteSpace(savePath)) return savePath;

            string leaf = Path.GetFileName(savePath.TrimEnd('\\'));
            string parent = Path.GetDirectoryName(savePath.TrimEnd('\\'));
            if (string.IsNullOrEmpty(leaf) || string.IsNullOrEmpty(parent)) return savePath;

            return Path.Combine(parent, "Simple", leaf);
        }

    }
}
