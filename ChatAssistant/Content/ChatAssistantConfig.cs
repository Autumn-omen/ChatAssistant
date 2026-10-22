using System;
using System.ComponentModel;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace ChatAssistant.Content
{
    // 服务端配置：host 配一次，全房共用（对应「LLM 服务端集中调用」）。
    // 在游戏里：设置 → Mod 配置 → 聊天助手 里改。
    public class ChatAssistantConfig : ModConfig
    {
        public override ConfigScope Mode => ConfigScope.ServerSide;

        public static ChatAssistantConfig Get()
            => ModContent.GetInstance<ChatAssistantConfig>();

        [DefaultValue("https://api.deepseek.com/v1/chat/completions")]
        public string BaseEndpoint = "https://api.deepseek.com/v1/chat/completions";

        [DefaultValue("")]
        public string ApiKey = "";

        [DefaultValue("deepseek-chat")]
        public string Model = "deepseek-chat";

        [Range(5, 300)]
        [DefaultValue(60)]
        public int RequestTimeoutSeconds = 60;

        [DefaultValue(false)]
        public bool EnableVerboseLogging = false;

        [DefaultValue(true)]
        public bool EnableWiki = true;

        [DefaultValue("https://terraria.wiki.gg/zh/api.php")]
        public string WikiBaseUrl = "https://terraria.wiki.gg/zh/api.php";

        public string GetEffectiveApiKey()
        {
            if (!string.IsNullOrWhiteSpace(ApiKey)) return ApiKey.Trim();
            return Environment.GetEnvironmentVariable("DEEPSEEK_API_KEY")?.Trim() ?? "";
        }
    }
}
