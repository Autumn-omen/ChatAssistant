using System;
using System.Collections.Generic;
using System.Text;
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
                // 第一轮：带内省指令（LLM 按问题类型输出对应令牌）。wiki 指令仅在开关打开时注入（默认关）
                string instruction = PersonaTexts.ItemInstruction + "\n" + PersonaTexts.BossInstruction + "\n" + PersonaTexts.DropInstruction;
                if (ChatAssistantConfig.Get().EnableWiki)
                    instruction = PersonaTexts.WikiInstruction + "\n" + instruction;
                reply = await CallAsync(client, system + "\n" + instruction, userMessage, sender);

                // 检测到物品令牌 → 内省 → 第二轮带物品卡
                if (TryParseItemToken(reply, out string itemName))
                {
                    reply = await ResolveItemAsync(client, system, userMessage, sender, itemName);
                }
                // 检测到 boss 令牌 → 内省 → 第二轮带 boss 卡
                else if (TryParseBossToken(reply, out string bossName))
                {
                    reply = await ResolveBossAsync(client, system, userMessage, sender, bossName);
                }
                // 检测到掉落令牌 → 内省 → 第二轮带掉落卡
                else if (TryParseDropToken(reply, out string dropName))
                {
                    reply = await ResolveDropAsync(client, system, userMessage, sender, dropName);
                }
                // 检测到 wiki 令牌 → 路由到对应 wiki → 检索 → 第二轮带资料（不再给指令，防循环）
                else if (TryParseWikiToken(reply, out string query))
                {
                    string wikiUrl = WikiRouting.ResolveWikiUrl(query);
                    string? wikiText = ChatAssistant.Wiki != null
                        ? await ChatAssistant.Wiki.QueryAsync(query, wikiUrl)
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
            var sw = System.Diagnostics.Stopwatch.StartNew();
            string reply = (await client.SendChatAsync(system, user, history)).Trim();
            sw.Stop();
            if (ChatAssistantConfig.Get().EnableVerboseLogging)
                ModContent.GetInstance<ChatAssistant>().Logger.Info($"[ChatService] 一轮 LLM 调用耗时 {sw.ElapsedMilliseconds}ms");
            return reply;
        }

        // 解析 [WIKI:搜索词] 令牌；无令牌或词为空返回 false。不要求行首——LLM 常把人设台词和令牌混在一段话里。
        private static bool TryParseWikiToken(string reply, out string query)
            => TryParseToken(reply, "[WIKI:", out query);

        // 解析 [ITEM:物品名] 令牌；同上
        private static bool TryParseItemToken(string reply, out string query)
            => TryParseToken(reply, "[ITEM:", out query);

        // 解析 [BOSS:boss名] 令牌；同上
        private static bool TryParseBossToken(string reply, out string query)
            => TryParseToken(reply, "[BOSS:", out query);

        // 解析 [DROP:怪物名] 令牌；同上
        private static bool TryParseDropToken(string reply, out string query)
            => TryParseToken(reply, "[DROP:", out query);

        // 在回复任意位置找 [前缀:内容] 令牌并取出内容
        private static bool TryParseToken(string reply, string prefix, out string query)
        {
            query = "";
            int start = reply.IndexOf(prefix, StringComparison.OrdinalIgnoreCase);
            if (start < 0) return false;

            int valueStart = start + prefix.Length;
            int end = reply.IndexOf(']', valueStart);
            if (end < 0) end = reply.Length;

            query = reply.Substring(valueStart, end - valueStart).Trim();
            return query.Length > 0;
        }

        // 物品内省第二轮：查游戏内数据 → 拼物品卡 → 再问 LLM
        private static async Task<string> ResolveItemAsync(DeepSeekClient client, string system, string user, string playerName, string itemName)
        {
            var types = ItemKnowledge.ResolveAll(itemName);
            string context = types.Count == 0
                ? string.Format(PersonaTexts.ItemMissNote, itemName)
                : string.Format(PersonaTexts.ItemContextPrefix, itemName, BuildItemCard(types));

            string reply = await CallAsync(client, system + "\n" + context, user, playerName);

            // 防御：第二轮仍输出令牌（极少见）→ 兜底话术
            if (TryParseItemToken(reply, out _) || TryParseBossToken(reply, out _) || TryParseDropToken(reply, out _) || TryParseWikiToken(reply, out _))
                reply = "资料检索出问题啦，先按我记得的回答吧～";
            return reply;
        }

        // boss 内省第二轮：查游戏内 boss 数据 → 拼 boss 卡 → 再问 LLM
        private static async Task<string> ResolveBossAsync(DeepSeekClient client, string system, string user, string playerName, string bossName)
        {
            var entries = BossKnowledge.ResolveBoss(bossName);
            string context = entries.Count == 0
                ? string.Format(PersonaTexts.BossMissNote, bossName)
                : string.Format(PersonaTexts.BossContextPrefix, bossName, BossKnowledge.BuildBossCard(entries));

            string reply = await CallAsync(client, system + "\n" + context, user, playerName);

            // 防御：第二轮仍输出令牌（极少见）→ 兜底话术
            if (TryParseItemToken(reply, out _) || TryParseBossToken(reply, out _) || TryParseDropToken(reply, out _) || TryParseWikiToken(reply, out _))
                reply = "资料检索出问题啦，先按我记得的回答吧～";
            return reply;
        }

        // 掉落内省第二轮：查游戏内 NPC 掉落 → 拼掉落卡 → 再问 LLM
        private static async Task<string> ResolveDropAsync(DeepSeekClient client, string system, string user, string playerName, string npcName)
        {
            var types = NpcKnowledge.ResolveAll(npcName);
            string context = types.Count == 0
                ? string.Format(PersonaTexts.DropMissNote, npcName)
                : string.Format(PersonaTexts.DropContextPrefix, npcName, NpcKnowledge.BuildDropCard(types));

            string reply = await CallAsync(client, system + "\n" + context, user, playerName);

            // 防御：第二轮仍输出令牌（极少见）→ 兜底话术
            if (TryParseItemToken(reply, out _) || TryParseBossToken(reply, out _) || TryParseDropToken(reply, out _) || TryParseWikiToken(reply, out _))
                reply = "资料检索出问题啦，先按我记得的回答吧～";
            return reply;
        }

        // 拼物品卡：所属 mod + 效果 + 合成配方 + 用途；同名冲突时逐一列出供消歧
        private static string BuildItemCard(List<int> types)
        {
            var sb = new StringBuilder();
            if (types.Count > 1)
                sb.AppendLine($"（注意：游戏里有 {types.Count} 个同名物品，分属不同模组，按玩家问的那个对应模组回答；分不清就问玩家是哪个 mod 的）");

            const int maxMatches = 6;
            int count = Math.Min(types.Count, maxMatches);
            for (int i = 0; i < count; i++)
            {
                int type = types[i];
                if (types.Count > 1)
                    sb.AppendLine($"【{i + 1}】");

                string? mod = ItemKnowledge.GetModName(type);
                sb.AppendLine(mod != null ? $"所属模组：{mod}" : "所属：原版");

                string? desc = ItemKnowledge.GetDescription(type);
                if (desc != null) sb.AppendLine("效果：\n" + desc);

                string? recipe = ItemKnowledge.GetRecipe(type);
                if (recipe != null) sb.AppendLine("合成配方：\n" + recipe);

                string? uses = ItemKnowledge.GetUses(type);
                if (uses != null) sb.AppendLine("用途（可参与合成）：\n" + uses);
            }
            if (types.Count > maxMatches)
                sb.AppendLine($"（还有 {types.Count - maxMatches} 个同名物品未列出）");

            return sb.ToString().Trim();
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
