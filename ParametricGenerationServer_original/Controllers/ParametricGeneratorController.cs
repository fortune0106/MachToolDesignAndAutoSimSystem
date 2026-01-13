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
                        string savePath = _configSettingService.LoadSavePath($"{requestModel.Type}_{requestModel.Spec}");
                        string standardAssemblyPath = _configSettingService.LoadStandardAssemblyPath();
                        if (!Directory.Exists(standardAssemblyPath)|| !Directory.Exists(savePath))
                        {
                            _logger.LogError ($"{requestModel.Type}_{requestModel.Spec}标准模型放置路径不存在或总装文件保存路径不合法存在");
                            return Ok(new ResponseModel
                            {
                                Status = "error",
                                Result = "标准模型放置路径不存在或总装文件保存路径不合法存在。",
                                Occurrences = null
                            });
                        }
                        _logger.LogInformation($"开始生成{requestModel.Type}_{requestModel.Spec}模型");
                        int result = _createAssemblyService.CreateAssemblyModel(requestModel.Occurrences,Path.Combine (standardAssemblyPath, requestModel.StandardAssemblyPath), savePath, out resultInfo);
                        ResponseModel responseModel = new ResponseModel() { Occurrences = requestModel.Occurrences, Result = resultInfo, Status = result == 0 ? "success" : "error" };
                        return Ok(responseModel);
                    }
                    else
                    {
                        _logger.LogError($"{requestModel.Type}_{requestModel.Spec}请求对象格式错误");
                        return Ok(new ResponseModel
                        {
                            Status = "error",
                            Result = "请求对象格式错误。",
                            Occurrences = null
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
                        Occurrences = null
                    });
                }
            }
          
        }

        /// <summary>
        /// 获取日志内容
        /// </summary>
        [HttpGet("logs")]
        public IActionResult GetLogs([FromQuery] string requestId, [FromQuery] long offset = 0)
        {
            try
            {
                // 获取当前日期的日志文件
                string logFileName = $"parametricGenerationServerLog{DateTime.Now:yyyyMMdd}.txt";
                string logFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, logFileName);

                if (!System.IO.File.Exists(logFilePath))
                {
                    return Ok(new { logs = "", offset = 0 });
                }

                // 读取日志文件从指定偏移量开始的内容
                using (var fileStream = new FileStream(logFilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    fileStream.Seek(offset, SeekOrigin.Begin);
                    using (var reader = new StreamReader(fileStream))
                    {
                        string newContent = reader.ReadToEnd();
                        long newOffset = fileStream.Position;
                        
                        return Ok(new { logs = newContent, offset = newOffset });
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"读取日志文件失败: {ex.Message}");
                return Ok(new { logs = "", offset = offset });
            }
        }
      
    }
}
