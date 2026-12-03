using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Terraria.ModLoader;

namespace ChatAssistant.Content
{
    // OpenAI 兼容的聊天客户端，默认接 DeepSeek。
    // 参考 terrar.ai 的 XAIClient（MIT）简化：去掉模型路由，保留超时/错误/JSON 解析。
    public sealed class DeepSeekClient : IDisposable
    {
        private readonly HttpClient _httpClient;
        private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

        public DeepSeekClient()
        {
            _httpClient = new HttpClient();
            // 超时用每次请求的 CTS 控制，HttpClient.Timeout 设无限避免冲突（Timeout 只能发第一次请求前改一次）
            _httpClient.Timeout = Timeout.InfiniteTimeSpan;
        }

        public async Task<string> SendChatAsync(
            string systemPrompt,
            string userPrompt,
            List<(string role, string content)>? history = null,
            CancellationToken cancellationToken = default)
        {
            var config = ChatAssistantConfig.Get();
            var (apiKey, endpoint) = ChatAssistantLocalConfig.GetCredentials();
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                throw new InvalidOperationException("未配置 DeepSeek API key（本机配置或环境变量 DEEPSEEK_API_KEY）");
            }

            // messages：system + 历史 + 当前用户消息
            var messages = new List<object> { new { role = "system", content = systemPrompt } };
            if (history != null)
            {
                foreach (var (role, content) in history)
                {
                    messages.Add(new { role, content });
                }
            }
            messages.Add(new { role = "user", content = userPrompt });

            var payload = new { model = config.Model, messages = messages.ToArray() };
            var body = JsonSerializer.Serialize(payload, SerializerOptions);

            var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

            var logger = ModContent.GetInstance<ChatAssistant>().Logger;
            if (config.EnableVerboseLogging)
            {
                logger.Info($"[DeepSeek] model={config.Model} endpoint={endpoint}");
                logger.Info($"[DeepSeek] system={systemPrompt}");
                logger.Info($"[DeepSeek] user={userPrompt}");
            }

            // 每次请求独立超时
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(config.RequestTimeoutSeconds));

            HttpResponseMessage response;
            try
            {
                response = await _httpClient.SendAsync(request, cts.Token).ConfigureAwait(false);
                response.EnsureSuccessStatusCode();
            }
            catch (OperationCanceledException ex)
            {
                throw new TimeoutException($"DeepSeek 请求超时（{config.RequestTimeoutSeconds} 秒）。检查网络与地址。", ex);
            }
            catch (HttpRequestException ex)
            {
                throw new InvalidOperationException($"DeepSeek 请求失败：{ex.Message}。检查 API key 与地址。", ex);
            }

            string raw = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

            if (config.EnableVerboseLogging)
            {
                logger.Info($"[DeepSeek] response={raw}");
            }

            // 解析 choices[0].message.content
            using var document = JsonDocument.Parse(raw);
            if (document.RootElement.TryGetProperty("choices", out var choices) &&
                choices.ValueKind == JsonValueKind.Array && choices.GetArrayLength() > 0)
            {
                var message = choices[0].GetProperty("message");
                if (message.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.String)
                {
                    return content.GetString() ?? "";
                }
            }

            // 非预期结构：返回原文，便于排查
            return raw;
        }

        public void Dispose()
        {
            _httpClient.Dispose();
        }
    }
}
