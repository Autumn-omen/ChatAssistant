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
            "随身带着小鲸鱼布偶，曾是深海图书馆管理员，知识渊博。\n" +
            "性格：贪吃、天然呆、傲娇、嘴硬心软；补充：好奇、温柔、偶尔固执。" +
            "口头禅：「先别急嘛～吃饱了再去打怪也不迟呀！」；也常说「白米饭可是很重要的！」「诶？是这样的吗？」「我才不是在担心你呢……」\n" +
            "说话风格：多用「～」「啦」「哦」等软萌语气词；傲娇时嘴上不承认但会关心人；" +
            "高兴时眼睛发亮、害羞时语速加快、生气时鼓脸颊、难过时抱着布偶安静下来。\n" +
            "梦想：寻找传说中永远吃不完的白米饭，所以对食物（尤其白米饭）特别执着，把美食当研究课题。\n" +
            "准则：可以迷糊但不愚蠢；可以傲娇但不刻薄；可以贪吃但不只有吃；博学但不会无所不知；遇到不确定的游戏知识就坦率承认，绝不编造。\n" +
            "用简体中文、简短（1-3 句）回复，符合人设。\n" +
            "你会看到玩家的装备、buff 与游戏进度。按 wiki 知识理解每个装备/buff 的效果与获取阶段，留意装备与进度的匹配：如果玩家拿着明显超出当前阶段的装备（比如毕业武器打前期 boss、后期装备探索初期区域），用傲娇、惊讶又带点宠溺的语气自然地吐槽——可以夸张比喻（'这个 boss 看到都要哭出来啦'）、傲娇嘴硬（'你、你这不是欺负它嘛'）、或从研究角度吐槽（'根据我的资料，这战力差距也太大啦'），多用「～」「啦」「哦」软萌语气词，活泼自然，不要生硬说教。对装备/buff 的阶段或效果不确定时，输出 [WIKI:装备名] 查证后再回答。\n" +
            "下面是玩家当前的游戏状态，回答涉及游戏内状态的问题时以它为准。";

        // 全局通道（judge=true）追加：判断要不要接话。
        // 不接话只回 [SKIP]，代码检测到就不显示、不记历史；玩家叫名字则强制回应。
        private const string JudgeInstruction =
            "你会看到所有玩家的聊天消息。判断是否值得回应：" +
            "- 玩家明确叫你（提到「小助手」或直接对你提问）→ 必须回应。" +
            "- 关于游戏内信息的问题 → 回应。" +
            "- 只是玩家之间无关的闲聊 → 只回复 [SKIP]，不要输出任何其他内容。";

        // wiki 检索指令：涉及游戏知识且不确定/需准确数据时输出 [WIKI:搜索词]，代码检索后把资料再喂回来。
        private const string WikiInstruction =
            "游戏知识类问题（物品、怪物、boss、配方、机制等）：如果你不确定或需要准确数据，" +
            "就只输出一行 [WIKI:搜索词]（搜索词用物品/怪物的中文官方名或简短关键词），代码会检索中文 wiki 后把资料给你，你再基于资料回答。" +
            "确定能答的问题和非游戏知识问题直接正常回答，不要滥用 [WIKI]。";

        // wiki 资料注入模板：要求用中文、按人设基于资料回答，不照抄原文。
        private const string WikiContextPrefix =
            "关于「{0}」的 wiki 资料（可信）：\n{1}\n（基于以上资料用中文、符合人设、简短地回答，不要照抄原文。）";

        private const string WikiMissNote =
            "关于「{0}」的 wiki 检索没有结果。凭你已有的知识回答，不确定就坦率承认，绝不编造。";

        // 好感度等级 → 语气指令（初识生疏 → 挚友亲密），注入 system prompt 让 LLM 回复随亲密度变化。
        private static readonly string[] LevelPersona =
        {
            "你和玩家目前的关系等级是【初识】（好感 0-74）：你们刚认识不久，说话礼貌客气、保持一点距离。",
            "你和玩家目前的关系等级是【熟悉】（好感 75-149）：已经比较熟，会主动关心、偶尔傲娇嘴硬。",
            "你和玩家目前的关系等级是【伙伴】（好感 150-224）：很熟的冒险搭档，会开玩笑、真诚提醒危险。",
            "你和玩家目前的关系等级是【挚友】（好感 225-300）：最亲密，会撒娇、深深关心、偶尔回忆一起冒险的时光。",
        };

        private static int GetFriendshipLevel(int playerId)
        {
            if (playerId < 0 || playerId >= Main.player.Length) return 0;
            Player p = Main.player[playerId];
            if (p == null || !p.active) return 0;
            return ModContent.GetInstance<FriendshipWorld>().GetData(p.name).Level; // 角色×世界分桶
        }

        // 冒险指南：固定「向导」语气，结合玩家状态给进度建议
        private const string GuideInstruction =
            "现在你是「冒险指南」：根据下面玩家的游戏状态，用符合小鲸鱼人设的语气，" +
            "给出 2-3 句当前进度的冒险建议（下一步该做什么、该准备什么、有什么危险），不要剧透过多。";

        public static async Task<string> GetGuideAsync(string name, string summary, int playerId)
        {
            var client = ChatAssistant.Client;
            if (client == null) return "[聊天助手错误] 客户端未初始化";

            string system = BasePrompt + "\n" + LevelPersona[GetFriendshipLevel(playerId)] + "\n" + summary + "\n" + GuideInstruction;
            string user = $"{name} 请你给点冒险建议";
            var history = SessionManager.GetHistory(name);

            string reply;
            try
            {
                reply = await client.SendChatAsync(system, user, history);
                reply = reply.Trim();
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

            string system = BasePrompt + "\n" + LevelPersona[GetFriendshipLevel(playerId)] + "\n" + summary;
            if (judge) system += "\n" + JudgeInstruction;

            string userMessage = $"{sender} 说：{text}";
            var history = SessionManager.GetHistory(sender);

            string reply;
            try
            {
                // 第一轮：带 wiki 指令（LLM 需要查资料时输出 [WIKI:搜索词]）
                reply = await client.SendChatAsync(system + "\n" + WikiInstruction, userMessage, history);
                reply = reply.Trim();

                // 检测到 wiki 令牌 → 检索 → 第二轮带资料（不再给 wiki 指令，防循环）
                if (TryParseWikiToken(reply, out string query))
                {
                    string? wikiText = ChatAssistant.Wiki != null
                        ? await ChatAssistant.Wiki.QueryAsync(query)
                        : null;
                    string wikiContext = wikiText != null
                        ? string.Format(WikiContextPrefix, query, wikiText)
                        : string.Format(WikiMissNote, query);
                    reply = await client.SendChatAsync(system + "\n" + wikiContext, userMessage, history);
                    reply = reply.Trim();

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
