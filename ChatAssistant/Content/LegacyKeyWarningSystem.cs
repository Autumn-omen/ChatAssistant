using System.IO;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace ChatAssistant.Content
{
    // 旧版把 ApiKey 放在 ServerSide 配置（会联机同步）。升级后检测旧配置并提示轮换。
    // 只检测「是否存在非空 ApiKey」，绝不读取、显示或记录旧值。
    internal class LegacyKeyWarningSystem : ModSystem
    {
        internal static bool LegacyKeyDetected { get; private set; }
        internal static bool Warned;

        public override void Load()
        {
            LegacyKeyDetected = DetectLegacyApiKey();
        }

        private static bool DetectLegacyApiKey()
        {
            try
            {
                string path = Path.Combine(ConfigManager.ModConfigPath, "ChatAssistant_ChatAssistantConfig.json");
                if (!File.Exists(path)) return false;
                using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(path));
                if (doc.RootElement.TryGetProperty("ApiKey", out JsonElement key) &&
                    key.ValueKind == JsonValueKind.String &&
                    !string.IsNullOrWhiteSpace(key.GetString()))
                {
                    return true;
                }
            }
            catch
            {
                // 读取失败视为无旧密钥，不阻塞加载
            }
            return false;
        }
    }

    // 在客户端（含房主界面）进入世界时提示，保证本机开房的房主能看到。
    internal class LegacyKeyWarningPlayer : ModPlayer
    {
        public override void OnEnterWorld()
        {
            if (!LegacyKeyWarningSystem.LegacyKeyDetected || LegacyKeyWarningSystem.Warned) return;
            LegacyKeyWarningSystem.Warned = true;
            Main.NewText("【哦，鲸鲸】检测到旧版「聊天助手」联机共享配置里存过 API 密钥（现已停用）。为安全起见请到密钥服务商轮换该密钥，并在「设置 → Mod 配置 → 聊天助手（本机）」重新填写。", new Color(255, 180, 60));
        }
    }
}
