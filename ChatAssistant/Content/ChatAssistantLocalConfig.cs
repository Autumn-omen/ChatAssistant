using System;
using System.ComponentModel;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace ChatAssistant.Content
{
    // 本机配置：密钥与 API 地址只存本机（ClientSide 不会同步给其他客户端）。
    // 单人 / 主机开房并游玩：同一台机器上的服务端进程加载本机保存的配置；
    // 独立服务器：本机配置不可用或为空，回退环境变量。
    public class ChatAssistantLocalConfig : ModConfig
    {
        public override ConfigScope Mode => ConfigScope.ClientSide;

        public static ChatAssistantLocalConfig Get()
            => ModContent.GetInstance<ChatAssistantLocalConfig>();

        [DefaultValue("https://api.deepseek.com/v1/chat/completions")]
        [CustomModConfigItem(typeof(EndpointElement))]
        public string BaseEndpoint = "https://api.deepseek.com/v1/chat/completions";

        // 本机密钥：输入遮挡、保存后只显示状态，见 ApiKeyElement。
        [DefaultValue("")]
        [CustomModConfigItem(typeof(ApiKeyElement))]
        public string ApiKey = "";

        // 一组解析密钥和地址，保证两者来自同一来源（本机配置，或环境变量），避免凭据发往另一来源的地址。
        public static (string ApiKey, string Endpoint) GetCredentials()
        {
            const string defaultEndpoint = "https://api.deepseek.com/v1/chat/completions";

            // 1. 本机配置（房主界面填的一组：密钥 + 地址）
            try
            {
                ChatAssistantLocalConfig local = Get();
                if (!string.IsNullOrWhiteSpace(local.ApiKey))
                {
                    string endpoint = string.IsNullOrWhiteSpace(local.BaseEndpoint)
                        ? defaultEndpoint
                        : local.BaseEndpoint.Trim();
                    return (local.ApiKey.Trim(), endpoint);
                }
            }
            catch
            {
                // 本机配置不可用（如专用服务器未加载 ClientSide 配置），回退环境变量
            }

            // 2. 环境变量（专用服务器）
            string key = Environment.GetEnvironmentVariable("DEEPSEEK_API_KEY")?.Trim() ?? "";
            string envEndpoint = Environment.GetEnvironmentVariable("DEEPSEEK_API_ENDPOINT")?.Trim() ?? defaultEndpoint;
            return (key, envEndpoint);
        }
    }
}
