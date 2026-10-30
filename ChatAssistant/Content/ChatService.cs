using System;
using System.Threading.Tasks;
using Terraria;
using Terraria.ModLoader;

namespace ChatAssistant.Content
{
    // 两个通道共用的 LLM 调用：拼 system prompt + 带历史调 DeepSeek + 判断接话 + 统一错误转中文 + 回主线程执行。
    // 文案（prompt/人设）集中在 PersonaTexts，这里只负责编排流程。
    internal static class ChatService
    {
        private static int GetFriendshipLevel(int playerId)
        {
            if (playerId < 0 || playerId >= Main.player.Length) return 0;
            Player p = Main.player[playerId];
            if (p == null || !p.active) return 0;
            return ModContent.GetInstance<FriendshipWorld>().GetData(p.name).Level; // 角色×世界分桶
        }

        public static async Task<string> GetGuideAsync(string name, string summary, int playerId)
        {
            var client = ChatAssistant.Client;
            if (client == null) return "[聊天助手错误] 客户端未初始化";

            string system = PersonaTexts.BasePrompt + "\n" + PersonaTexts.LevelPersona[GetFriendshipLevel(playerId)] + "\n" + summary + "\n" + PersonaTexts.GuideInstruction;
            string user = $"{name} 请你给点冒险建议";

            string reply;
            try
            {
                reply = await CallAsync(client, system, user, name);
            }
            catch (Exception ex)
            {
                return $"[聊天助手错误] {ex.Message}";
            }

            if (reply.StartsWith("[SKIP]", StringComparison.OrdinalIgnoreCase))
                return "";

            SessionManager.Add(name, user, reply);
            return reply;
        }

        public static async Task<string> GetReplyAsync(string sender, string text, string summary, int playerId, bool judge)
        {
            var client = ChatAssistant.Client;
            if (client == null) return "[聊天助手错误] 客户端未初始化";

            string system = PersonaTexts.BasePrompt + "\n" + PersonaTexts.LevelPersona[GetFriendshipLevel(playerId)] + "\n" + summary;
            if (judge) system += "\n" + PersonaTexts.JudgeInstruction;

            string userMessage = $"{sender} 说：{text}";

            string reply;
            try
            {
                // 第一轮：带 wiki 指令（LLM 需要查资料时输出 [WIKI:搜索词]）
                reply = await CallAsync(client, system + "\n" + PersonaTexts.WikiInstruction, userMessage, sender);

                // 检测到 wiki 令牌 → 检索 → 第二轮带资料（不再给 wiki 指令，防循环）
                if (TryParseWikiToken(reply, out string query))
                {
                    string? wikiText = ChatAssistant.Wiki != null
                        ? await ChatAssistant.Wiki.QueryAsync(query)
                        : null;
                    string wikiContext = wikiText != null
                        ? string.Format(PersonaTexts.WikiContextPrefix, query, wikiText)
                        : string.Format(PersonaTexts.WikiMissNote, query);
                    reply = await CallAsync(client, system + "\n" + wikiContext, userMessage, sender);

                    // 防御：第二轮仍输出令牌（极少见）→ 兜底话术，不让玩家看到令牌原文
                    if (TryParseWikiToken(reply, out _))
                        reply = "资料检索出问题啦，先按我记得的回答吧～";
                }
            }
            catch (Exception ex)
            {
                return $"[聊天助手错误] {ex.Message}"; // 出错不记历史
            }

            // 判断不接话：返回空串（调用方不广播），且不记历史
            if (reply.StartsWith("[SKIP]", StringComparison.OrdinalIgnoreCase))
                return "";

            SessionManager.Add(sender, userMessage, reply);
            return reply;
        }

        // 单轮 LLM 调用（不记历史、不判 SKIP）：拼历史 → 调 → trim。异常向上抛，由调用方统一转中文错误。
        private static async Task<string> CallAsync(DeepSeekClient client, string system, string user, string playerName)
        {
            var history = SessionManager.GetHistory(playerName);
            return (await client.SendChatAsync(system, user, history)).Trim();
        }

        // 解析 [WIKI:搜索词] 令牌（与 [SKIP] 同构）；无令牌或词为空返回 false
        private static bool TryParseWikiToken(string reply, out string query)
        {
            query = "";
            const string prefix = "[WIKI:";
            if (!reply.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return false;

            int start = prefix.Length;
            int end = reply.IndexOf(']', start);
            if (end < 0) end = reply.Length;

            query = reply.Substring(start, end - start).Trim();
            return query.Length > 0;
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
