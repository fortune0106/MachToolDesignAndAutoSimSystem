using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace MainPage.Services
{
    /// <summary>
    /// DeepSeek API 服务
    /// 对应原始 Python: ui/knowledge_base/clips_engine/deepseek_api.py
    /// </summary>
    public class DeepSeekApiService : IDisposable
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiKey;
        private const string BaseUrl = "https://api.deepseek.com/v1/chat/completions";

        public DeepSeekApiService(string apiKey)
        {
            _apiKey = apiKey ?? throw new ArgumentNullException(nameof(apiKey));
            _httpClient = new HttpClient
            {
                Timeout = TimeSpan.FromMinutes(2) // AI 响应可能较慢
            };
            _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {_apiKey}");
        }

        /// <summary>
        /// 发送聊天完成请求
        /// </summary>
        /// <param name="systemPrompt">系统提示词</param>
        /// <param name="userMessage">用户消息</param>
        /// <param name="model">模型名称</param>
        /// <param name="temperature">温度参数</param>
        /// <returns>AI 响应文本</returns>
        public async Task<string> ChatCompletionAsync(
            string systemPrompt,
            string userMessage,
            string model = "deepseek-chat",
            double temperature = 0.7)
        {
            if (string.IsNullOrEmpty(_apiKey))
            {
                throw new InvalidOperationException("API Key 未配置");
            }

            var requestBody = new ChatCompletionRequest
            {
                Model = model,
                Messages = new[]
                {
                    new ChatMessage { Role = "system", Content = systemPrompt },
                    new ChatMessage { Role = "user", Content = userMessage }
                },
                Temperature = temperature
            };

            var jsonContent = JsonConvert.SerializeObject(requestBody, new JsonSerializerSettings
            {
                ContractResolver = new Newtonsoft.Json.Serialization.CamelCasePropertyNamesContractResolver()
            });

            var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

            try
            {
                var response = await _httpClient.PostAsync(BaseUrl, content);
                response.EnsureSuccessStatusCode();

                var responseJson = await response.Content.ReadAsStringAsync();
                var result = JsonConvert.DeserializeObject<ChatCompletionResponse>(responseJson);

                if (result?.Choices != null && result.Choices.Length > 0)
                {
                    return result.Choices[0].Message?.Content ?? string.Empty;
                }

                return string.Empty;
            }
            catch (HttpRequestException ex)
            {
                throw new Exception($"API 请求失败: {ex.Message}", ex);
            }
            catch (TaskCanceledException)
            {
                throw new Exception("API 请求超时，请检查网络连接");
            }
            catch (JsonException ex)
            {
                throw new Exception($"API 响应解析失败: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 发送聊天完成请求（使用消息数组）
        /// </summary>
        public async Task<string> ChatCompletionAsync(
            ChatMessage[] messages,
            string model = "deepseek-chat",
            double temperature = 0.7)
        {
            if (string.IsNullOrEmpty(_apiKey))
            {
                throw new InvalidOperationException("API Key 未配置");
            }

            var requestBody = new ChatCompletionRequest
            {
                Model = model,
                Messages = messages,
                Temperature = temperature
            };

            var jsonContent = JsonConvert.SerializeObject(requestBody, new JsonSerializerSettings
            {
                ContractResolver = new Newtonsoft.Json.Serialization.CamelCasePropertyNamesContractResolver()
            });

            var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

            try
            {
                var response = await _httpClient.PostAsync(BaseUrl, content);
                response.EnsureSuccessStatusCode();

                var responseJson = await response.Content.ReadAsStringAsync();
                var result = JsonConvert.DeserializeObject<ChatCompletionResponse>(responseJson);

                if (result?.Choices != null && result.Choices.Length > 0)
                {
                    return result.Choices[0].Message?.Content ?? string.Empty;
                }

                return string.Empty;
            }
            catch (HttpRequestException ex)
            {
                throw new Exception($"API 请求失败: {ex.Message}", ex);
            }
            catch (TaskCanceledException)
            {
                throw new Exception("API 请求超时，请检查网络连接");
            }
            catch (JsonException ex)
            {
                throw new Exception($"API 响应解析失败: {ex.Message}", ex);
            }
        }

        public void Dispose()
        {
            _httpClient?.Dispose();
        }
    }

    #region API 数据模型

    /// <summary>
    /// 聊天消息
    /// </summary>
    public class ChatMessage
    {
        [JsonProperty("role")]
        public string Role { get; set; } = string.Empty;

        [JsonProperty("content")]
        public string Content { get; set; } = string.Empty;
    }

    /// <summary>
    /// 聊天完成请求
    /// </summary>
    public class ChatCompletionRequest
    {
        [JsonProperty("model")]
        public string Model { get; set; } = string.Empty;

        [JsonProperty("messages")]
        public ChatMessage[] Messages { get; set; } = new ChatMessage[0];

        [JsonProperty("temperature")]
        public double Temperature { get; set; }

        [JsonProperty("max_tokens", NullValueHandling = NullValueHandling.Ignore)]
        public int? MaxTokens { get; set; }
    }

    /// <summary>
    /// 聊天完成响应
    /// </summary>
    public class ChatCompletionResponse
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("object")]
        public string Object { get; set; } = string.Empty;

        [JsonProperty("created")]
        public long Created { get; set; }

        [JsonProperty("model")]
        public string Model { get; set; } = string.Empty;

        [JsonProperty("choices")]
        public Choice[] Choices { get; set; }

        [JsonProperty("usage")]
        public Usage Usage { get; set; }
    }

    /// <summary>
    /// 响应选项
    /// </summary>
    public class Choice
    {
        [JsonProperty("index")]
        public int Index { get; set; }

        [JsonProperty("message")]
        public ChatMessage Message { get; set; }

        [JsonProperty("finish_reason")]
        public string FinishReason { get; set; } = string.Empty;
    }

    /// <summary>
    /// Token 使用情况
    /// </summary>
    public class Usage
    {
        [JsonProperty("prompt_tokens")]
        public int PromptTokens { get; set; }

        [JsonProperty("completion_tokens")]
        public int CompletionTokens { get; set; }

        [JsonProperty("total_tokens")]
        public int TotalTokens { get; set; }
    }

    #endregion
}
