using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Terraria.ModLoader;

namespace ChatAssistant.Content
{
    // MediaWiki API 客户端（默认 terraria.wiki.gg/zh 中文 wiki）：按需检索游戏知识。
    // 与 DeepSeekClient 同构：HttpClient.Timeout 无限 + 每次请求独立 CTS 超时。
    // 失败/无结果统一返回 null（记日志），不抛异常——调用方按「没查到资料」兜底。
    public sealed class WikiClient : IDisposable
    {
        // wiki 是静态 API，正常 1 秒内响应；独立短超时，挂了快速失败进入兜底（不等 LLM 的 60 秒）
        private const int TimeoutSeconds = 15;

        private readonly HttpClient _httpClient;
        private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

        public WikiClient()
        {
            _httpClient = new HttpClient();
            _httpClient.Timeout = Timeout.InfiniteTimeSpan;
            _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("ChatAssistant-mod/1.0 (Terraria tModLoader mod)");
        }

        // 一步检索：搜索 top1 → 取引言摘要（纯文本）。返回 null 表示没查到/失败/开关关闭。
        // baseUrl 为 null 时用配置里的默认 vanilla wiki；多 wiki 路由时传具体 wiki 的 api.php 地址。
        public async Task<string?> QueryAsync(string query, string? baseUrl = null, CancellationToken cancellationToken = default)
        {
            if (!ChatAssistantConfig.Get().EnableWiki) return null;
            string url = baseUrl ?? ChatAssistantConfig.Get().WikiBaseUrl;

            var logger = ModContent.GetInstance<ChatAssistant>().Logger;
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(TimeoutSeconds));

            try
            {
                string? title = await SearchTopTitleAsync(query, url, cts.Token).ConfigureAwait(false);
                if (title == null)
                {
                    logger.Info($"[Wiki] 搜索无结果: {query}");
                    return null;
                }

                string? extract = await GetExtractAsync(title, url, cts.Token).ConfigureAwait(false);
                if (extract != null)
                {
                    logger.Info($"[Wiki] 命中: {title}");
                    return extract;
                }

                logger.Info($"[Wiki] {title} 无引言摘要");
                return null;
            }
            catch (Exception ex)
            {
                logger.Warn($"[Wiki] 检索失败（{query}）：{ex.Message}");
                return null;
            }
        }

        // 搜索 top1 标题；无结果返回 null
        private async Task<string?> SearchTopTitleAsync(string query, string baseUrl, CancellationToken ct)
        {
            string url = $"{baseUrl}?action=query&list=search" +
                         $"&srsearch={Uri.EscapeDataString(query)}&srlimit=3&format=json";
            string raw = await GetStringAsync(url, ct).ConfigureAwait(false);

            using var document = JsonDocument.Parse(raw);
            if (document.RootElement.TryGetProperty("query", out var q) &&
                q.TryGetProperty("search", out var search) &&
                search.ValueKind == JsonValueKind.Array && search.GetArrayLength() > 0)
            {
                return search[0].GetProperty("title").GetString();
            }
            return null;
        }

        // 引言摘要（exintro + explaintext，已验证可返回纯文本）；无引言返回 null
        private async Task<string?> GetExtractAsync(string title, string baseUrl, CancellationToken ct)
        {
            string url = $"{baseUrl}?action=query&prop=extracts&exintro=1" +
                         $"&explaintext=1&redirects=1&titles={Uri.EscapeDataString(title)}&format=json";
            string raw = await GetStringAsync(url, ct).ConfigureAwait(false);

            using var document = JsonDocument.Parse(raw);
            if (document.RootElement.TryGetProperty("query", out var q) &&
                q.TryGetProperty("pages", out var pages) &&
                pages.ValueKind == JsonValueKind.Object)
            {
                foreach (var page in pages.EnumerateObject())
                {
                    if (page.Value.TryGetProperty("extract", out var extract) &&
                        extract.ValueKind == JsonValueKind.String)
                    {
                        string text = extract.GetString() ?? "";
                        if (text.Length > 0) return text;
                    }
                }
            }
            return null;
        }

        private async Task<string> GetStringAsync(string url, CancellationToken ct)
        {
            using var response = await _httpClient.GetAsync(url, ct).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        }

        public void Dispose()
        {
            _httpClient.Dispose();
        }
    }
}
