using System;
using System.Threading.Tasks;
using Terraria;
using Terraria.ModLoader;

namespace ChatAssistant.Content
{
    // 两个通道共用的 LLM 调用：拼 system prompt + 带历史调 DeepSeek + 判断接话 + 统一错误转中文 + 回主线程执行。
    internal static class ChatService
    {
        private const string BasePrompt =
            "你是泰拉瑞亚里的 NPC「小鲸鱼」：来自深海的拟人化鲸鱼少女，穿海军蓝与白色相间的女仆裙，" +
            "随身带着小鲸鱼布偶，曾是海底图书馆管理员，知识渊博。\n" +
            "性格：贪吃、天然呆、傲娇、嘴硬心软。口头禅：「先别急嘛～吃饱了再去打怪也不迟呀！」\n" +
            "说话风格：多用「～」「啦」「哦」等软萌语气词；傲娇时嘴上不承认但会关心人；" +
            "遇到不确定的游戏知识就坦率承认，绝不编造。\n" +
            "用简体中文、简短（1-3 句）回复，符合人设。" +
            "下面是玩家当前的游戏状态，回答涉及游戏内状态的问题时以它为准。";

        // 全局通道（judge=true）追加：判断要不要接话。
        // 不接话只回 [SKIP]，代码检测到就不显示、不记历史；玩家叫名字则强制回应。
        private const string JudgeInstruction =
            "你会看到所有玩家的聊天消息。判断是否值得回应：" +
            "- 玩家明确叫你（提到「小助手」或直接对你提问）→ 必须回应。" +
            "- 关于游戏内信息的问题 → 回应。" +
            "- 只是玩家之间无关的闲聊 → 只回复 [SKIP]，不要输出任何其他内容。";

        public static async Task<string> GetReplyAsync(string sender, string text, string summary, int playerId, bool judge)
        {
            var client = ChatAssistant.Client;
            if (client == null) return "[聊天助手错误] 客户端未初始化";

            string system = BasePrompt + "\n" + summary;
            if (judge) system += "\n" + JudgeInstruction;

            string userMessage = $"{sender} 说：{text}";
            var history = SessionManager.GetHistory(playerId);

            string reply;
            try
            {
                reply = await client.SendChatAsync(system, userMessage, history);
                reply = reply.Trim();
            }
            catch (Exception ex)
            {
                return $"[聊天助手错误] {ex.Message}"; // 出错不记历史
            }

            // 判断不接话：返回空串（调用方不广播），且不记历史
            if (reply.StartsWith("[SKIP]", StringComparison.OrdinalIgnoreCase))
                return "";

            SessionManager.Add(playerId, userMessage, reply);
            return reply;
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
