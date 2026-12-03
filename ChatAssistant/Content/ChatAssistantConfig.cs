using System;
using System.ComponentModel;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace ChatAssistant.Content
{
    // 服务端配置：非敏感的共享设置（模型/超时/日志/wiki 等）。
    // 密钥与接口地址已移到本机配置 ChatAssistantLocalConfig（不随联机同步）。
    public class ChatAssistantConfig : ModConfig
    {
        public override ConfigScope Mode => ConfigScope.ServerSide;

        public static ChatAssistantConfig Get()
            => ModContent.GetInstance<ChatAssistantConfig>();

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
