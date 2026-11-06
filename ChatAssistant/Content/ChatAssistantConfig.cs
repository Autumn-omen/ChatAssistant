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

        [DefaultValue(false)]
        public bool EnableWiki = false;

        [DefaultValue("https://terraria.wiki.gg/zh/api.php")]
        public string WikiBaseUrl = "https://terraria.wiki.gg/zh/api.php";

        // 多 wiki 路由表：一条「内部mod名=wiki api.php 地址」，多条用 ; 分隔。例：CalamityMod=https://calamitymod.wiki.gg/api.php
        [DefaultValue("")]
        public string ModWikiMap = "";

        public string GetEffectiveApiKey()
        {
            if (!string.IsNullOrWhiteSpace(ApiKey)) return ApiKey.Trim();
            return Environment.GetEnvironmentVariable("DEEPSEEK_API_KEY")?.Trim() ?? "";
        }

        // 解析 ModWikiMap：按内部 mod 名（OrdinalIgnoreCase）找对应 wiki 地址，没配返回 null
        public string? GetModWikiUrl(string modName)
        {
            if (string.IsNullOrWhiteSpace(ModWikiMap)) return null;
            foreach (var entry in ModWikiMap.Split(new[] { ';', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int eq = entry.IndexOf('=');
                if (eq <= 0 || eq >= entry.Length - 1) continue;
                string key = entry[..eq].Trim();
                string url = entry[(eq + 1)..].Trim();
                if (string.Equals(key, modName, StringComparison.OrdinalIgnoreCase))
                    return url;
            }
            return null;
        }
    }
}
