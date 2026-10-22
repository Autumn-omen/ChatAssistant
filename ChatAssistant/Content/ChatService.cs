using System;
using System.Threading.Tasks;
using Terraria;
using Terraria.ModLoader;

namespace ChatAssistant.Content
{
    // 两个通道共用的 LLM 调用：拼 system prompt + 调 DeepSeek + 统一错误转中文 + 回主线程执行。
    internal static class ChatService
    {
        private const string SystemPrompt =
            "你是泰拉瑞亚里的聊天助手 NPC。用简体中文、简短（1-3 句）回复玩家。" +
            "下面是玩家当前的游戏状态，回答涉及游戏内状态的问题时以它为准。";

        public static async Task<string> GetReplyAsync(string sender, string text, string summary)
        {
            var client = ChatAssistant.Client;
            if (client == null) return "[聊天助手错误] 客户端未初始化";

            try
            {
                string reply = await client.SendChatAsync($"{SystemPrompt}\n{summary}", $"{sender} 说：{text}");
                return reply.Trim();
            }
            catch (Exception ex)
            {
                return $"[聊天助手错误] {ex.Message}";
            }
        }

        // 玩家是否正在跟我们的 NPC 对话（用于避免通道①和通道②重复回复）
        public static bool IsTalkingToOurNpc(Player p)
        {
            int idx = p.talkNPC;
            return idx >= 0 && idx < Main.npc.Length && Main.npc[idx].active &&
                   Main.npc[idx].type == ModContent.NPCType<AssistantNPC>();
        }

        // LLM 回复在后台线程到达，改 UI（npcChatText/NewText/广播）必须回主线程
        public static void QueueMainThread(Action action)
        {
            if (action == null) return;
            try { Main.QueueMainThreadAction(action); }
            catch { action(); }
        }
    }
}
