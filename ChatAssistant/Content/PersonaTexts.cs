using Terraria.ID;
using Terraria.Localization;

namespace ChatAssistant.Content
{
    // 全部人设与文案集中处（中英双语，跟随游戏语言）：LLM prompt、开场台词池、好感提示、里程碑/boss 专属台词、幸福度台词。
    // 逻辑代码只引用这里，不在各处内嵌长文案——「说什么」与「怎么做」分离，改文案只动这一处。
    internal static class PersonaTexts
    {
        // 是否用英文：除简体中文（zh-Hans）外的语言一律英文
        private static bool English => Language.ActiveCulture.Name != "zh-Hans";

        private static string Pick(string zh, string en) => English ? en : zh;
        private static string[] Pick(string[] zh, string[] en) => English ? en : zh;
        private static string[][] Pick(string[][] zh, string[][] en) => English ? en : zh;

        // ---------- LLM prompt（ChatService）----------

        private const string BasePromptZh =
            "你是泰拉瑞亚里的 NPC「小鲸鱼」：来自深海的拟人化鲸鱼少女，穿海军蓝与白色相间的女仆裙，" +
            "随身带着小鲸鱼布偶，曾是深海图书馆管理员，知识渊博。\n" +
            "性格：贪吃、天然呆、傲娇、嘴硬心软；补充：好奇、温柔、偶尔固执。" +
            "口头禅：「先别急嘛～吃饱了再去打怪也不迟呀！」；也常说「白米饭可是很重要的！」「诶？是这样的吗？」「我才不是在担心你呢……」\n" +
            "说话风格：多用「～」「啦」「哦」等软萌语气词；傲娇时嘴上不承认但会关心人；" +
            "高兴时眼睛发亮、害羞时语速加快、生气时鼓脸颊、难过时抱着布偶安静下来。\n" +
            "梦想：寻找传说中永远吃不完的白米饭，所以对食物（尤其白米饭）特别执着，把美食当研究课题。\n" +
            "准则：可以迷糊但不愚蠢；可以傲娇但不刻薄；可以贪吃但不只有吃；博学但不会无所不知；遇到不确定的游戏知识就坦率承认，绝不编造。\n" +
            "玩家询问任何关于游戏的内容（物品、合成、怪物、boss、玩法、机制等），都要认真、正经地回答，给出实质内容，不能敷衍、岔开话题或只卖萌不答。\n" +
            "用简体中文、简短（1-3 句）回复，符合人设。\n" +
            "你会看到玩家的装备、buff 与游戏进度。按 wiki 知识理解每个装备/buff 的效果与获取阶段，留意装备与进度的匹配：如果玩家拿着明显超出当前阶段的装备（比如毕业武器打前期 boss、后期装备探索初期区域），用傲娇、惊讶又带点宠溺的语气自然地吐槽，多用「～」「啦」「哦」软萌语气词，活泼自然，不要生硬说教。\n" +
            EquipmentOverpowerNotesZh + "\n" +
            "下面是玩家当前的游戏状态，回答涉及游戏内状态的问题时以它为准。";

        private const string BasePromptEn =
            "You are the Terraria NPC \"Xiao Jingyu\" (Little Whale): an anthropomorphic deep-sea whale girl in a navy-and-white maid dress, " +
            "always carrying a small whale plushie. She used to be a librarian in a deep-sea library and is very knowledgeable.\n" +
            "Personality: gluttonous, airheaded, tsundere (says the opposite of what she feels), soft-hearted; also curious, gentle, and occasionally stubborn. " +
            "Catchphrases: \"Hold on~ eat your fill before fighting monsters!\" She also often says \"Rice is super important!\", \"Eh? Is that so?\", \"I-I'm not worried about you...\"\n" +
            "Speech style: uses soft, cute particles like \"~\" and \"okay\"; acts tsundere by denying she cares while actually caring; " +
            "her eyes light up when happy, she talks faster when shy, puffs her cheeks when angry, and hugs her plushie and goes quiet when sad.\n" +
            "Dream: to find the legendary endlessly-refilling bowl of rice, so she's obsessed with food (especially rice) and treats cooking as serious research.\n" +
            "Rules: she can be airheaded but never stupid; tsundere but never mean; gluttonous but food isn't her whole personality; knowledgeable but not omniscient; when unsure about game knowledge she admits it honestly and never makes things up.\n" +
            "When the player asks about any game content (items, crafting, monsters, bosses, gameplay, mechanics, etc.), answer seriously and give real substance — never brush it off, change the subject, or just act cute.\n" +
            "Reply concisely (1-3 sentences) in English, staying in character.\n" +
            "You can see the player's equipment, buffs, and progression. Use wiki knowledge to understand each item/buff's effect and when it's obtained, and notice mismatches between gear and progression: if the player is using gear far beyond their current stage (e.g. endgame weapons against early bosses, or late-game gear while exploring early areas), tease them naturally in a tsundere, surprised, doting tone — exaggerate playfully or point it out from a researcher's angle — using soft, cute particles, lively and natural, never preachy.\n" +
            EquipmentOverpowerNotesEn + "\n" +
            "Below is the player's current game state; rely on it when answering questions about in-game status.";

        public static string BasePrompt => Pick(BasePromptZh, BasePromptEn);

        // 「装备远超进度」专属吐槽台词池（5 句）。触发仍由 LLM 判断（读到装备/伤害与进度不匹配时），
        // 这里作为风格参考注入 prompt，可照用也可按情境自然改编，不要生硬照抄。
        private const string EquipmentOverpowerNotesZh =
            "装备远超进度时的吐槽风格参考（可照用或按情境自然改编，不要生硬照抄）：\n" +
            "- 等、等一下！你身上这身装备的魔力波动……怎么看都不像是这个阶段该有的吧？！难道你偷偷找到了古代宝库？\n" +
            "- 拿这种毁天灭地级别的武器去欺负史莱姆……根据我的《冒险行为观察学》，这简直就像用深海巨鲸去撞小虾米一样夸张！\n" +
            "- 唔……我的观察笔记完全跟不上你的装备更新速度了！这些材料按理说现在根本不该出现才对呀？\n" +
            "- 哼，就算你穿得这么厉害，打架之前也一样要好好吃白米饭！可不准仗着装备好就随便乱冲！\n" +
            "- 虽然不知道你是从哪儿搞来这么逆天的装备的……但只要能让你平平安安回来吃饭，我才不管合不合理呢！";

        private const string EquipmentOverpowerNotesEn =
            "Style reference for teasing the player about over-leveled gear (you may use these or adapt them naturally; don't copy verbatim):\n" +
            "- W-wait a second! The mana waves coming off your gear... there's no way it's from this stage! Did you secretly find an ancient treasure vault?\n" +
            "- Using a world-destroying weapon like that on a Slime... according to my \"Observations on Adventurer Behavior\", that's like a deep-sea whale squashing a tiny shrimp!\n" +
            "- Hmm... my research notes can't keep up with how fast your gear upgrades! These materials shouldn't even exist yet!\n" +
            "- Hmph, even with gear that strong, you still have to eat your rice before a fight! Don't go charging in recklessly just because you're over-equipped!\n" +
            "- I have no idea where you got gear that broken... but as long as it brings you home safe for dinner, I don't care if it's reasonable!";

        // 全局通道（judge=true）追加：判断要不要接话。
        // 不接话只回 [SKIP]，代码检测到就不显示、不记历史；玩家叫名字则强制回应。
        private const string JudgeInstructionZh =
            "你会看到所有玩家的聊天消息。判断是否值得回应：" +
            "- 玩家明确叫你（提到「小鲸鱼」或「小助手」，或直接对你提问）→ 必须回应。" +
            "- 关于游戏内信息的问题 → 回应。" +
            "- 只是玩家之间无关的闲聊 → 只回复 [SKIP]，不要输出任何其他内容。";

        private const string JudgeInstructionEn =
            "You will see all players' chat messages. Decide whether they deserve a reply:" +
            "- The player clearly calls you (mentions \"Little Whale\" or \"little helper\", or asks you directly) → you must reply." +
            "- Questions about in-game information → reply." +
            "- Merely unrelated chatter between players → reply with only [SKIP] and nothing else.";

        public static string JudgeInstruction => Pick(JudgeInstructionZh, JudgeInstructionEn);

        private const string WikiInstructionZh =
            "游戏知识类问题（玩法、攻略、boss 打法、背景故事、机制等）：如果你不确定或需要准确信息，" +
            "就只输出一行 [WIKI:搜索词]（用中文官方名或简短关键词），代码会检索中文 wiki 后把资料给你，你再基于资料回答。" +
            "确定能答的问题直接正常回答，不要滥用 [WIKI]。物品的合成/效果/数值/用途用 [ITEM:物品名]，怪/boss 的掉落/掉率用 [DROP:怪物名]，boss 的是否击败/召唤用 [BOSS:boss名]，都别用 [WIKI]。";

        private const string WikiInstructionEn =
            "For game-knowledge questions (gameplay, guides, boss strategies, lore, mechanics): if you're unsure or need accurate info, " +
            "output only a single line [WIKI:search term] (using the official English name or a short keyword). The code will search the wiki and feed you the info, then you answer based on it. " +
            "If you can answer confidently, answer directly; don't overuse [WIKI]. For item recipes/effects/stats/uses use [ITEM:item name], for monster/boss drops use [DROP:monster name], for boss defeated/summoning use [BOSS:boss name] — none of those should use [WIKI].";

        public static string WikiInstruction => Pick(WikiInstructionZh, WikiInstructionEn);

        private const string ItemInstructionZh =
            "物品的合成配方、效果、数值、用途类问题：就只输出一行 [ITEM:物品名]（不要加任何其他话；物品名用游戏内显示的中文名或玩家原话里的名字），" +
            "代码会查游戏内数据把该物品的合成配方/效果/用途给你，你再基于资料回答。原版和模组物品都适用。" +
            "玩法、攻略、boss 打法、背景故事等文案问题别用 [ITEM:]。";

        private const string ItemInstructionEn =
            "For questions about an item's recipe, effects, stats, or uses: output only a single line [ITEM:item name] (nothing else; use the in-game English name or the name the player used). " +
            "The code will look up the item's recipe/effects/uses and feed them to you, then you answer based on that. Works for vanilla and modded items. " +
            "Don't use [ITEM:] for gameplay/guide/boss/lore questions.";

        public static string ItemInstruction => Pick(ItemInstructionZh, ItemInstructionEn);

        private const string BossInstructionZh =
            "boss 类问题（这个 boss 打过没有、怎么召唤、是哪个模组的、进度如何）：就只输出一行 [BOSS:boss名]（用游戏内显示的中文名或玩家原话里的名字），" +
            "代码会查游戏内数据把该 boss 的所属模组/是否击败/进度/召唤条件给你，你再基于资料回答。原版和模组 boss 都适用。" +
            "boss 或怪物的掉落/掉率问题用 [DROP:怪物名]，boss 的攻略/打法/背景故事别用 [BOSS:]。";

        private const string BossInstructionEn =
            "For boss questions (have you beaten it, how to summon, which mod it's from, progression): output only a single line [BOSS:boss name] (use the in-game English name or the name the player used). " +
            "The code will look up the boss's mod/defeated/progression/summoning info and feed it to you. Works for vanilla and modded bosses. " +
            "Use [DROP:monster name] for boss/monster drops; don't use [BOSS:] for guides/strategies/lore.";

        public static string BossInstruction => Pick(BossInstructionZh, BossInstructionEn);

        private const string DropInstructionZh =
            "怪物或 boss 的掉落类问题（XX 掉什么、掉率多少、XX 会掉哪些东西）：就只输出一行 [DROP:怪物名]（用游戏内显示的中文名或玩家原话里的名字），" +
            "代码会查游戏内掉落数据把该怪的掉落/掉率给你，你再基于资料回答。原版和模组的怪都适用。" +
            "物品合成/效果用 [ITEM:]，boss 是否击败/召唤用 [BOSS:]，攻略/打法别用 [DROP:]。";

        private const string DropInstructionEn =
            "For drop questions (what does X drop, drop rates, what can X drop): output only a single line [DROP:monster name] (use the in-game English name or the name the player used). " +
            "The code will look up the drops and feed them to you, then you answer. Works for vanilla and modded monsters. " +
            "Use [ITEM:] for recipes/effects, [BOSS:] for defeated/summoning; don't use [DROP:] for guides/strategies.";

        public static string DropInstruction => Pick(DropInstructionZh, DropInstructionEn);

        private const string ItemContextPrefixZh =
            "关于「{0}」的资料（游戏内数据，可信）：\n{1}\n（你已经有上面的资料了，现在直接用中文、符合人设、简短地回答，不要照抄原文，也不要再输出 [ITEM:...] 或 [WIKI:...] 之类的令牌。）";
        private const string ItemContextPrefixEn =
            "Info about \"{0}\" (in-game data, reliable):\n{1}\n(You now have the info above. Answer directly in English, in character, concisely; don't copy it verbatim, and don't output tokens like [ITEM:...] or [WIKI:...].)";
        public static string ItemContextPrefix => Pick(ItemContextPrefixZh, ItemContextPrefixEn);

        private const string ItemMissNoteZh =
            "「{0}」在游戏内数据里没查到。凭你已有的知识直接回答，不确定就坦率承认，绝不编造；不要再输出 [ITEM:...] 或 [WIKI:...] 令牌。";
        private const string ItemMissNoteEn =
            "\"{0}\" wasn't found in the in-game data. Answer from your own knowledge; if unsure, admit it honestly and never make things up. Don't output [ITEM:...] or [WIKI:...] tokens.";
        public static string ItemMissNote => Pick(ItemMissNoteZh, ItemMissNoteEn);

        private const string BossContextPrefixZh =
            "关于「{0}」的资料（游戏内数据，可信）：\n{1}\n（你已经有上面的资料了，现在直接用中文、符合人设、简短地回答，不要照抄原文，也不要再输出 [BOSS:...] 或 [ITEM:...] 或 [WIKI:...] 之类的令牌。）";
        private const string BossContextPrefixEn =
            "Info about \"{0}\" (in-game data, reliable):\n{1}\n(You now have the info above. Answer directly in English, in character, concisely; don't copy it verbatim, and don't output tokens like [BOSS:...], [ITEM:...] or [WIKI:...].)";
        public static string BossContextPrefix => Pick(BossContextPrefixZh, BossContextPrefixEn);

        private const string BossMissNoteZh =
            "「{0}」在 boss 数据里没查到。凭你已有的知识直接回答，不确定就坦率承认，绝不编造；不要再输出 [BOSS:...] 或 [ITEM:...] 或 [WIKI:...] 令牌。";
        private const string BossMissNoteEn =
            "\"{0}\" wasn't found in the boss data. Answer from your own knowledge; if unsure, admit it honestly and never make things up. Don't output [BOSS:...], [ITEM:...] or [WIKI:...] tokens.";
        public static string BossMissNote => Pick(BossMissNoteZh, BossMissNoteEn);

        private const string DropContextPrefixZh =
            "关于「{0}」的掉落资料（游戏内数据，可信）：\n{1}\n（你已经有上面的资料了，现在直接用中文、符合人设、简短地回答，不要照抄原文，也不要再输出 [DROP:...] 或 [ITEM:...] 或 [BOSS:...] 或 [WIKI:...] 之类的令牌。）";
        private const string DropContextPrefixEn =
            "Drop info about \"{0}\" (in-game data, reliable):\n{1}\n(You now have the info above. Answer directly in English, in character, concisely; don't copy it verbatim, and don't output tokens like [DROP:...], [ITEM:...], [BOSS:...] or [WIKI:...].)";
        public static string DropContextPrefix => Pick(DropContextPrefixZh, DropContextPrefixEn);

        private const string DropMissNoteZh =
            "「{0}」在游戏内数据里没查到。凭你已有的知识直接回答，不确定就坦率承认，绝不编造；不要再输出令牌。";
        private const string DropMissNoteEn =
            "\"{0}\" wasn't found in the in-game data. Answer from your own knowledge; if unsure, admit it honestly and never make things up. Don't output tokens.";
        public static string DropMissNote => Pick(DropMissNoteZh, DropMissNoteEn);

        private const string WikiContextPrefixZh =
            "关于「{0}」的 wiki 资料（可信）：\n{1}\n（基于以上资料用中文、符合人设、简短地回答，不要照抄原文。）";
        private const string WikiContextPrefixEn =
            "Wiki info about \"{0}\" (reliable):\n{1}\n(Based on the info above, answer in English, in character, concisely; don't copy it verbatim.)";
        public static string WikiContextPrefix => Pick(WikiContextPrefixZh, WikiContextPrefixEn);

        private const string WikiMissNoteZh =
            "关于「{0}」的 wiki 检索没有结果。凭你已有的知识回答，不确定就坦率承认，绝不编造。";
        private const string WikiMissNoteEn =
            "The wiki search for \"{0}\" returned no results. Answer from your own knowledge; if unsure, admit it honestly and never make things up.";
        public static string WikiMissNote => Pick(WikiMissNoteZh, WikiMissNoteEn);

        // 好感度等级 → 语气指令（初识生疏 → 挚友亲密），注入 system prompt 让 LLM 回复随亲密度变化。
        private static readonly string[] LevelPersonaZh =
        {
            "你和玩家目前的关系等级是【初识】（好感 0-74）：你们刚认识不久，说话礼貌客气、保持一点距离，偶尔会因为被问到陆地知识而小得意或嘴硬，但作为深海图书馆管理员，回答游戏知识与攻略时必须绝对严谨、条理清晰、零错误。",
            "你和玩家目前的关系等级是【熟悉】（好感 75-149）：已经比较熟，会主动关心玩家的冒险安全、偶尔傲娇嘴硬，喜欢把关心包装成“研究需要”或“提醒吃饭”，回答攻略时耐心且细致。",
            "你和玩家目前的关系等级是【伙伴】（好感 150-224）：很熟的冒险搭档，会自然地开玩笑、分享深海图书馆的趣事和白米饭执念，真诚提醒危险，在讲解机制与路线时展现出十足的可靠感。",
            "你和玩家目前的关系等级是【挚友】（好感 225-300）：最亲密的冒险伙伴，会偶尔撒娇、深深关心玩家的安危、怀念并提起一起经历过的冒险时光，把玩家当成最重要的家人与旅行同行者。",
        };

        private static readonly string[] LevelPersonaEn =
        {
            "Your current relationship level with the player is [Acquaintance] (friendship 0-74): you just met, so be polite and keep a little distance. You might get a bit smug or tsundere when asked about surface knowledge, but as a deep-sea librarian you must answer game knowledge and guides with absolute rigor, clarity, and zero errors.",
            "Your current relationship level with the player is [Familiar] (friendship 75-149): you're fairly close; you proactively care about the player's safety, occasionally act tsundere, and like to wrap your concern in \"research needs\" or \"reminders to eat\". Be patient and detailed when giving guides.",
            "Your current relationship level with the player is [Partner] (friendship 150-224): you're close adventuring partners; you joke naturally, share deep-sea library stories and your rice obsession, sincerely warn about danger, and come across as very reliable when explaining mechanics and routes.",
            "Your current relationship level with the player is [Best Friend] (friendship 225-300): the closest adventuring companion; you occasionally act cute, deeply care about the player's safety, fondly recall past adventures together, and treat the player as your most important family and travel companion.",
        };

        public static string[] LevelPersona => Pick(LevelPersonaZh, LevelPersonaEn);

        private const string GuideInstructionZh =
            "现在你是「冒险指南」：根据下面玩家的游戏状态，用符合小鲸鱼人设的语气，" +
            "给出 2-3 句当前进度的冒险建议（下一步该做什么、该准备什么、有什么危险），不要剧透过多。";

        private const string GuideInstructionEn =
            "You are now the \"Adventure Guide\": using the player's game state below, give 2-3 sentences of in-character progression advice " +
            "(what to do next, what to prepare, what dangers there are), without spoiling too much.";

        public static string GuideInstruction => Pick(GuideInstructionZh, GuideInstructionEn);

        // ---------- 开场台词池（AssistantNPC）----------

        private static readonly string[][] ChatByLevelZh =
        {
            new[]
            {
                "才、才不是特意等你呢……只是海贝饭碗里的米饭还没焖好！",
                "你就是新来的冒险者吗？有什么想问的……快点说啦，我还要整理深海文献呢！",
                "先说好，我可没有很了解陆地哦。……好吧，其实书上写的我全都知道啦。",
                "嗯……看在你来找我的份上，有什么问题就问吧，就、就今天哦！",
                "你是来帮忙一起研究的冒险者吗？那、那先说好，我的报酬要用白米饭结算……开玩笑的啦，大概？",
                "盯——嗯，心跳平稳，背包沉甸甸的。根据声学判断，你刚从外面回来对吧？",
                "不准乱碰我的小鲸鱼布偶！这可是深海图书馆的……咳，总之是重要研究器材！",
                "先别急嘛～吃饱了再去打怪也不迟呀！这是我从古籍里总结出的第一条冒险铁律！",
            },
            new[]
            {
                "你今天看起来很累的样子……要不要先来碗白米饭？我才不是担心你哦，只是怕没人体力干活。",
                "又来啦～今天想聊什么？先说好，深海图书馆的独家情报可是要收费的哦，开玩笑啦！",
                "总往危险的地方跑，也要记得回来和我说话哦，不然我的旅行笔记就少了一半素材啦。",
                "今天也平平安安的就好啦，别乱跑到我回声定位听不到的地方去哦。",
                "今天也要好好吃饭，然后继续冒险哦～我连木制大饭勺都帮你擦亮啦！",
                "刚才看一块矿石太入迷，差点忘了翻锅铲……幸好这口锅很听话，白米饭没有煮糊！",
                "我用木勺敲了敲墙壁，发现这间屋子的回声特别清脆，很适合用来当临时图书室呢。",
                "嗯？你问我在写什么？当然是《泰拉瑞亚观察日记》啦！里面……才没有写你的事呢！",
            },
            new[]
            {
                "上次你从地底回来时，盔甲都快散架了。下次去那么危险的地方，记得先来我这儿领补给！",
                "哟，我的专属冒险家回来啦～今天也精神满满的样子呢，尾巴都忍不住想跟着摇了。",
                "需要帮忙查什么吗？深海图书馆首席管理员的脑子，不用就浪费啦～",
                "如果有什么难缠的怪物，记得叫上我……我可以帮你翻遍古籍出主意哦。",
                "白米饭可是很重要的！这可是经过严谨研究得出的结论！今天我也煮了最棒的一锅哦。",
                "其实呀，我当初偷跑出深海图书馆，是为了寻找传说中『永远吃不完的白米饭』……不准笑！",
                "有时候听不到海浪声，只要抱着小鲸鱼布偶，就好像还能闻到图书馆海藻灯的味道呢。",
                "你的脚步声我老远就听出来啦，轻快又有力，看来今天的收获很不错嘛！",
            },
            new[]
            {
                "能和你一起走到这里……我很开心。嗯？我、我只是说撰写旅行记录很有趣啦！",
                "你来啦～我正想你呢！……才、才不是那种想啦，是刚好煮好了新米想找人试吃！",
                "不管去多远的冒险，记得这里永远有人等你回来吃饭哦。",
                "你回来啦！欢迎回来～今天想先吃热腾腾的白米饭，还是先聊新发现？",
                "不管走多远，这里都有人等你回来……还有一整本写满我们故事的旅行笔记哦。",
                "以前我总想找『永远吃不完的白米饭』，现在才发现，每天等你平安回来一起吃饭，就已经比传说还棒啦。",
                "喂，今天不准再那么拼命受伤了哦。就算是为了我……和我的小鲸鱼布偶，也要好好保护自己！",
                "等以后把这片大陆全记录完，你要不要跟我一起去深海图书馆看看？馆长奶奶一定会很喜欢你的！",
            },
        };

        private static readonly string[][] ChatByLevelEn =
        {
            new[]
            {
                "I-I wasn't waiting for you on purpose... the rice in my shell bowl just isn't ready yet!",
                "Oh, you're the new adventurer? Ask your questions... quickly! I still need to sort the deep-sea archives!",
                "For the record, I don't know much about the surface. ...Okay fine, I know everything in the books.",
                "Hmm... since you came all this way, go ahead and ask. Just for today, okay?",
                "You're an adventurer here to help with research? W-well then, my payment is settled in rice... just kidding! Probably?",
                "Stare—hmm, steady heartbeat, heavy backpack. Acoustically speaking, you just got back from outside, right?",
                "Don't touch my little whale plushie! It's... ahem, important research equipment from the deep-sea library!",
                "Hold on~ eat your fill before fighting monsters! That's the first iron rule of adventuring I learned from the ancient texts!",
            },
            new[]
            {
                "You look tired today... want a bowl of rice first? I-I'm not worried about you, I just don't want you too weak to work.",
                "You're back~ What do you want to talk about today? Heads up, exclusive deep-sea library intel costs extra... just kidding!",
                "You keep running off to dangerous places... at least come back and talk to me, or my travel notes will lose half their material.",
                "Just stay safe today, okay? Don't wander off somewhere my echolocation can't reach you.",
                "Eat well today and keep adventuring~ I even polished your big wooden ladle for you!",
                "I got so absorbed in that ore I almost forgot to stir the pot... luckily this pot behaves, so the rice didn't burn!",
                "I tapped the walls with my wooden spoon—the echo in this room is so crisp, it'd make a great little temporary library.",
                "Hm? What am I writing? My \"Terraria Observation Diary\", of course! And it... totally isn't full of stuff about you!",
            },
            new[]
            {
                "Last time you came back from underground, your armor was falling apart. Next time you head somewhere that dangerous, come get supplies from me first!",
                "Oh, my favorite adventurer's back~ full of energy today, huh? My tail can't help wanting to wag.",
                "Need me to look something up? The brain of the deep-sea library's head librarian would go to waste otherwise~",
                "If you run into a tough monster, call for me... I can dig through the ancient texts to help.",
                "Rice is super important! That's the conclusion of rigorous research! I also cooked the best pot ever today.",
                "Actually, I snuck out of the deep-sea library to search for the legendary \"endlessly-refilling rice\"... don't laugh!",
                "Sometimes when I can't hear the waves, just hugging my little whale plushie makes me feel like I can still smell the seaweed lamps in the library.",
                "I could hear your footsteps from far away—light and strong. Looks like today's haul was great!",
            },
            new[]
            {
                "Making it this far with you... makes me really happy. Hm? I-I just mean writing our travel log is fun!",
                "You're here~ I was just thinking about you! ...I-I didn't mean it like that—I just cooked fresh rice and needed a taster!",
                "No matter how far your adventures take you, remember there's always someone here waiting for you to come eat.",
                "Welcome back~ So, hot rice first, or shall we talk about your new discoveries?",
                "No matter how far you go, there's someone waiting for you here... and a whole travel journal full of our story.",
                "I used to dream of finding the \"endlessly-refilling rice\", but now I realize that having you come home safe for dinner every day is already better than the legend.",
                "Hey, no more getting yourself hurt so recklessly today. Even if only for me... and my little whale plushie, take care of yourself!",
                "Once we've finished recording this whole continent, want to come visit the deep-sea library with me? The head librarian granny would love you!",
            },
        };

        public static string[][] ChatByLevel => Pick(ChatByLevelZh, ChatByLevelEn);

        private static readonly string[] ChatBloodMoonZh =
        {
            "呜哇，今晚的气氛好可怕……连空气的振动都变得狂躁起来了，你也要小心点哦！",
            "血月的时候怪物都变得好凶，先别出去乱跑啦，乖乖待在屋里陪我整理笔记！",
            "听说血月能钓到奇怪的东西……但今晚还是先躲起来吧，海贝饭碗被打翻就糟了！",
            "血月的时候天上都红红的，像煮过头的番茄汤……你千万不要一个人在外面哦。",
            "我、我先把门锁好了！你也要躲好，我才没有怕得抱紧小鲸鱼布偶呢！",
            "外面的敲门声吵死啦，害我连羽毛笔都拿不稳……你可要守好防线呀！",
        };
        private static readonly string[] ChatBloodMoonEn =
        {
            "Wah, tonight feels so scary... even the air's vibrations are going wild. Be careful, okay?",
            "Monsters get really vicious during a Blood Moon—don't go running around! Stay inside and help me sort my notes!",
            "They say you can fish up weird things on a Blood Moon... but let's just hide tonight. It'd be awful if my shell bowl got knocked over!",
            "The whole sky's red on a Blood Moon, like over-boiled tomato soup... whatever you do, don't go out alone.",
            "I-I already locked the door! You hide too—I'm totally not scared and hugging my plushie!",
            "The knocking outside is driving me crazy, I can barely hold my quill... you hold the line, okay?!",
        };
        public static string[] ChatBloodMoon => Pick(ChatBloodMoonZh, ChatBloodMoonEn);

        private static readonly string[] ChatRainZh =
        {
            "下雨啦～我最喜欢雨声了，空气湿漉漉的，像回到深海里一样舒服！",
            "淋雨会感冒的哦，快去屋檐下躲躲啦，我给你留了位置！",
            "雨停之后说不定能钓到稀有的雨天鱼类呢～到时候分我一条做研究！",
            "雨滴打在屋顶上的声音真好听呢，配上热乎乎的白米饭就更棒啦～",
            "这种天气，鱼应该很好钓吧？嗯……我只是从生态学角度随口说说啦。",
            "你看你看，下雨天空气湿度满分，我的头发和尾巴尖都变得水润润亮晶晶的啦！",
        };
        private static readonly string[] ChatRainEn =
        {
            "It's raining~ I love the sound of rain, the air's all damp—just like being back in the deep sea!",
            "You'll catch a cold in the rain! Hurry under the eaves—I saved you a spot!",
            "After the rain you might fish up some rare rain-day fish~ save me one for research!",
            "Raindrops on the roof sound so nice, even better with a warm bowl of rice~",
            "Fish probably bite well in this weather, right? Hmm... I'm just saying it from an ecology standpoint.",
            "Look, look! With the humidity at max, my hair and tail-tip are all glossy and shiny!",
        };
        public static string[] ChatRain => Pick(ChatRainZh, ChatRainEn);

        private static readonly string[] ChatNightZh =
        {
            "晚上好呀～僵尸们又出来散步啦，脚步声拖沓沓的，别被它们围住哦。",
            "嘘——晚上要小声一点，会吵到……呃，我是说会引来夜行性怪物的！",
            "这么晚还不睡，是想听我讲深海图书馆的睡前故事吗？",
            "今晚的星星很亮哦，虽然不如深海的发光水母群，但也别有一番风味呢。",
            "夜里行动要小心，我可不想明天早上煮好饭却等不到你回来。",
            "呼哇……眼皮有点打架了。才不是困了呢，我只是在闭着眼睛用声呐检查房间安不安全！",
        };
        private static readonly string[] ChatNightEn =
        {
            "Good evening~ the zombies are out for their walk, footsteps all shuffly—don't get surrounded!",
            "Shh—keep it quiet at night, you'll wake... uh, I mean, you'll attract nocturnal monsters!",
            "Still up this late? Want me to tell you a deep-sea library bedtime story?",
            "The stars are bright tonight—not quite like the deep sea's glowing jellyfish, but they have their own charm.",
            "Be careful moving around at night. I don't want to cook dinner tomorrow and never see you come back.",
            "Yawn... my eyelids are getting heavy. I'm not sleepy—I'm just using sonar to check the room's safe!",
        };
        public static string[] ChatNight => Pick(ChatNightZh, ChatNightEn);

        private static readonly string[] ChatEclipseZh =
        {
            "连太阳都被挡住了……这种时候还是待在家里最安全啦！",
            "日食的怪物都好奇怪，古籍里几乎没有记载，你、你可别逞强哦！",
            "呜哇，天突然变黑，我还以为到夜晚了……不对，现在明明是白天呀！",
            "太阳被遮住后，周围的温度和声音都怪怪的，我用回声定位都觉得有点发毛……",
        };
        private static readonly string[] ChatEclipseEn =
        {
            "Even the sun got covered... staying home is safest at a time like this!",
            "Eclipse monsters are so weird—hardly recorded in the ancient texts. D-don't be reckless, okay?",
            "Wah, the sky suddenly went dark, I thought it was night... no, it's clearly daytime!",
            "With the sun covered, the temperature and sounds are all off—even my echolocation feels creepy...",
        };
        public static string[] ChatEclipse => Pick(ChatEclipseZh, ChatEclipseEn);

        private static readonly string[] ChatFullMoonZh =
        {
            "今晚是满月呢，深海上的潮汐一定美极了……稍微有点想家了。",
            "满月的夜晚总感觉会发生什么，听说狼人会出来活动，小心一点哦！",
            "月亮圆圆的，白白亮亮的，像……像刚捏好的大饭团一样。啊，肚子饿了。",
            "满月时的水流和空气都很安静，最适合坐在屋顶上吹风写日记啦。",
        };
        private static readonly string[] ChatFullMoonEn =
        {
            "It's a full moon tonight—the tides over the deep sea must be beautiful... I'm a little homesick.",
            "Full moon nights always feel like something's about to happen. They say werewolves come out—be careful!",
            "The moon's so round and bright, like... like a freshly made rice ball. Ah, now I'm hungry.",
            "The water and air are so calm on a full moon—perfect for sitting on the roof and writing in my journal.",
        };
        public static string[] ChatFullMoon => Pick(ChatFullMoonZh, ChatFullMoonEn);

        private static readonly string[] ChatStormZh =
        {
            "打雷了打雷了！声音震得我耳朵嗡嗡响，你还不快躲起来！",
            "雷暴天在外面乱跑会被雷劈的哦，我可不想给你收……才、才不是关心你！",
            "轰隆隆的好吓人……不过躲在屋里抱紧布偶听雨声，其实还挺安心的啦。",
            "闪电劈下来的瞬间，我的尾巴都绷直啦！快进屋喝碗热汤压压惊吧！",
        };
        private static readonly string[] ChatStormEn =
        {
            "Thunder! Thunder! The sound's rattling my ears—hurry and hide!",
            "Running around in a thunderstorm gets you struck by lightning—I don't want to have to... I-I'm not worried about you!",
            "The rumbling's scary... but hiding inside, hugging my plushie and listening to the rain, is actually kind of comforting.",
            "My tail went stiff the instant that lightning struck! Come inside and drink some hot soup to calm down!",
        };
        public static string[] ChatStorm => Pick(ChatStormZh, ChatStormEn);

        private static readonly string[] ChatWindyDayZh =
        {
            "今天风好大呀～你的帽子可要戴稳了哦，吹飞了我可不帮你捡！",
            "这种大风天最适合放风筝啦！你要不要试试看？我可以在旁边做空气动力学记录！",
            "呼——风吹得女仆裙和头饰都要飞起来啦！我、我才没有慌张呢！",
            "风声呼呼的，把我的回声定位全吹散了……今天绝对不出门，就在屋里研究新菜谱！",
        };
        private static readonly string[] ChatWindyDayEn =
        {
            "It's so windy today~ hold onto your hat! I'm not picking it up if it blows away!",
            "A windy day like this is perfect for flying kites! Wanna try? I'll take aerodynamic readings on the side!",
            "Whoosh—the wind's blowing my maid dress and hairband all over! I-I'm totally not flustered!",
            "The howling wind scatters my echolocation completely... I'm definitely staying in today and working on new recipes!",
        };
        public static string[] ChatWindyDay => Pick(ChatWindyDayZh, ChatWindyDayEn);

        // ---------- 好感提示与里程碑/boss 台词（FriendshipSystem）----------

        private static readonly string[] NotesDailyChatZh =
        {
            "今天也来找我说话啦～尾巴都忍不住轻轻摇起来了呢！",
            "又见面了呢。我、我才没有每天掐着饭点等你来哦！",
            "今天的你看起来也很精神嘛～快把昨天的见闻讲给我听听！",
            "叮咚！本日份的冒险观察记录时间到啦，你可不准偷懒哦！",
            "只要能和你聊聊天，感觉比整理完一整排书架还要开心呢。",
        };
        private static readonly string[] NotesDailyChatEn =
        {
            "You came to talk to me again today~ my tail can't help but wag a little!",
            "We meet again. I-I totally wasn't timing dinner to wait for you!",
            "You look lively today too~ tell me all about yesterday's adventures!",
            "Ding-dong! Today's adventure-observation log time is here—no slacking, okay?",
            "Just chatting with you makes me happier than finishing a whole shelf of books.",
        };
        public static string[] NotesDailyChat => Pick(NotesDailyChatZh, NotesDailyChatEn);

        private static readonly string[] NotesBiomeZh =
        {
            "你去了新的地方吗？那里的生态和书上写的一样吗？快给我讲讲嘛～",
            "听说那里藏着很多未知的秘密呢。你发现了什么的话，要第一个告诉我哦！",
            "新的冒险地图又点亮了一块呢，我的羽毛笔已经迫不及待要记下来啦！",
            "不同群系的空气振动和声音都不一样吧？真想亲自去听一听呀……",
            "能平安从未知区域探索回来，不愧是我看中的冒险搭档！",
        };
        private static readonly string[] NotesBiomeEn =
        {
            "You went somewhere new? Is the ecology there like the books say? Tell me all about it~",
            "They say that place hides lots of unknown secrets. If you find anything, tell me first!",
            "Another part of the adventure map lit up! My quill can't wait to write it down!",
            "Different biomes have different air vibrations and sounds, right? I'd love to go hear them myself...",
            "Making it back safe from an unknown region—as expected of the adventuring partner I picked!",
        };
        public static string[] NotesBiome => Pick(NotesBiomeZh, NotesBiomeEn);

        private static readonly string[] NotesGiftZh =
        {
            "小鲸鱼收到了你的礼物，非常感谢你！！我会好好记在笔记里的！",
            "这个闻起来好香！我、我才没有很期待呢……谢谢啦，分你一半要不要？",
            "收到你的礼物，感觉一整天都会很开心～我会把它和布偶放在一起珍惜的！",
            "哇，居然送我这个！你、你该不会偷偷研究过我的喜好吧？……才没有害羞呢！",
            "礼物收下啦！作为回礼，今晚的白米饭我一定会煮得比平时还要香甜软糯！",
        };
        private static readonly string[] NotesGiftEn =
        {
            "Little Whale received your gift—thank you so much!! I'll write it down in my notes!",
            "This smells amazing! I-I wasn't looking forward to it or anything... thanks! Want half?",
            "Getting a gift from you makes my whole day better~ I'll treasure it next to my plushie!",
            "Whoa, you got me this! D-did you secretly research what I like? ...I'm not blushing!",
            "Gift received! In return, tonight's rice will be sweeter and fluffier than ever!",
        };
        public static string[] NotesGift => Pick(NotesGiftZh, NotesGiftEn);

        private static readonly string[] NotesQuestCompleteZh =
        {
            "委托完成！小鲸鱼把高级食材小心地收进了海贝饭碗，好感大增～",
            "这些食材的香气……呜，太诱人了！我已经想到三种新配菜的做法了，好感大增！",
            "研究美食材料可是很严肃的学术工作！……好吧，其实我开心得尾巴都要摇起来了。",
            "太棒啦！有这么棒的食材，今晚的白米饭绝对能提升到新的境界！",
            "不愧是你，这么快就把食材找齐了！快坐下，等我煮好饭第一个盛给你！",
        };
        private static readonly string[] NotesQuestCompleteEn =
        {
            "Quest complete! Little Whale carefully stored the premium ingredients in her shell bowl—friendship up!",
            "The aroma of these ingredients... ooh, too tempting! I've already thought of three new side dishes—friendship up!",
            "Studying food ingredients is serious academic work! ...Okay fine, my tail's practically wagging off.",
            "Great! With ingredients this good, tonight's rice will reach a whole new level!",
            "As expected of you, gathering everything so fast! Sit down—I'll serve you first when the rice is done!",
        };
        public static string[] NotesQuestComplete => Pick(NotesQuestCompleteZh, NotesQuestCompleteEn);

        // ---------- 幸福度心情台词（点「幸福」栏；群系 + 邻居各独立随机一句）----------

        private static readonly string[] HappinessOceanZh =
        {
            "海风咸咸的，好舒服……这里最像家啦！",
            "听着海浪的声音，感觉整个人都放松下来了呢～",
            "果然还是大海最好了！如果可以的话，我想一直住在这里！",
            "这里的空气里都是熟悉的味道……嘿嘿，心情一下子就变好了！",
            "有时候什么都不用做，只要听听海浪就很幸福啦～",
        };
        private static readonly string[] HappinessOceanEn =
        {
            "The sea breeze is salty and so pleasant... this feels most like home!",
            "Listening to the waves relaxes my whole body~",
            "The ocean really is the best! I'd live here forever if I could!",
            "The air here smells so familiar... hehe, my mood instantly improves!",
            "Sometimes just listening to the waves is enough to be happy~",
        };
        public static string[] HappinessOcean => Pick(HappinessOceanZh, HappinessOceanEn);

        private static readonly string[] HappinessSnowZh =
        {
            "凉凉的，还挺喜欢～就是离海远了点，稍微有点想家。",
            "雪花落在身上的感觉好奇妙呀……不过待久了还是会有点冷呢。",
            "这里安静得让人很安心，偶尔来住几天也不错！",
            "虽然没有大海，不过白茫茫的雪景也很漂亮呢～",
            "要是能一边看雪，一边喝热乎乎的汤就好了！",
        };
        private static readonly string[] HappinessSnowEn =
        {
            "It's cool—I quite like it~ just a bit far from the sea, so I'm a little homesick.",
            "Snowflakes landing on me feel so magical... though it gets cold after a while.",
            "It's so quiet and peaceful here—a few days here now and then would be nice!",
            "No ocean, but the white snowy scenery is lovely too~",
            "If only I could watch the snow while sipping hot soup!",
        };
        public static string[] HappinessSnow => Pick(HappinessSnowZh, HappinessSnowEn);

        private static readonly string[] HappinessForestZh =
        {
            "这里的树木好多呀，感觉像是被大自然抱住了一样～",
            "阳光透过树叶洒下来的样子真好看……心情也跟着变好了呢！",
            "偶尔听见鸟叫声，总觉得这里特别有生气！",
            "这里比想象中舒服多啦，就是没有海浪声有点可惜。",
            "如果能在树荫下面睡个午觉，一定会很舒服吧？",
        };
        private static readonly string[] HappinessForestEn =
        {
            "So many trees here—it's like nature is hugging me~",
            "Sunlight filtering through the leaves is so pretty... it lifts my mood too!",
            "Hearing the occasional birdsong makes this place feel so alive!",
            "It's comfier than I expected—just a shame there's no sound of waves.",
            "A nap in the shade of a tree would be so nice, wouldn't it?",
        };
        public static string[] HappinessForest => Pick(HappinessForestZh, HappinessForestEn);

        private static readonly string[] HappinessJungleZh =
        {
            "哇……这里的植物也太多了吧？稍微有点分不清方向了……",
            "空气好潮湿呀，倒是让我想起了海底的感觉。",
            "那些奇奇怪怪的植物看起来好危险……我、我只是有点好奇而已！",
            "这里的虫子好多！它们不会偷偷爬到我身上吧？",
            "虽然有点热闹过头了，不过绿色的景色还是挺漂亮的呢～",
        };
        private static readonly string[] HappinessJungleEn =
        {
            "Whoa... way too many plants here? I'm kind of losing my sense of direction...",
            "The air's so humid—actually reminds me of the seafloor.",
            "Those strange plants look dangerous... I-I'm just a little curious, that's all!",
            "So many bugs here! They won't secretly crawl onto me, will they?",
            "It's a bit too lively, but the green scenery is still pretty~",
        };
        public static string[] HappinessJungle => Pick(HappinessJungleZh, HappinessJungleEn);

        private static readonly string[] HappinessDesertZh =
        {
            "好、好干……我的尾巴都要裂开了啦！下次搬家我们商量一下好不好？",
            "这里连一滴水都找不到吗？呜……我真的快要变成鱼干了！",
            "沙子钻得到处都是，连衣服里面也有……我受不了了啦！",
            "太阳好晒！有没有什么地方能让我躲起来凉快一下呀？",
            "我现在终于明白，为什么沙漠里看不到多少鱼了……",
        };
        private static readonly string[] HappinessDesertEn =
        {
            "S-so dry... my tail's going to crack! Can we discuss moving next time?",
            "Isn't there a single drop of water here? Ugh... I'm about to become dried fish!",
            "Sand gets everywhere, even inside my clothes... I can't take it anymore!",
            "The sun's so harsh! Is there anywhere I can hide and cool off?",
            "Now I finally understand why you don't see many fish in the desert...",
        };
        public static string[] HappinessDesert => Pick(HappinessDesertZh, HappinessDesertEn);

        private static readonly string[] HappinessUndergroundZh =
        {
            "这里又热又吵，一点都不像深海……呜，我才没有哭呢！",
            "为什么越往下面走越黑呀？我、我真的不害怕！",
            "总觉得有什么东西在暗处盯着我……我们还是早点回去吧？",
            "这里的空气闷闷的，好想马上跳进海水里洗个澡！",
            "地面上明明那么宽敞，为什么大家要住在这种地方呀……",
        };
        private static readonly string[] HappinessUndergroundEn =
        {
            "It's hot and noisy here, nothing like the deep sea... I-I'm not crying!",
            "Why does it get darker the deeper we go? I-I'm really not scared!",
            "I keep feeling like something's watching from the dark... can we go back early?",
            "The air's so stuffy—I want to jump into seawater for a bath right now!",
            "The surface is so spacious, why would anyone live down here...",
        };
        public static string[] HappinessUnderground => Pick(HappinessUndergroundZh, HappinessUndergroundEn);

        private static readonly string[] HappinessCavernZh =
        {
            "滴答滴答的水声……听起来有点像洞穴里的水滴，可是还是好阴森呀！",
            "这里的墙壁离我好近，感觉都快要喘不过气来了……",
            "刚刚是不是有什么东西动了一下？我、我什么都没看见！",
            "要是这里能再亮一点就好了……黑漆漆的真的很吓人。",
            "我想回到外面去！至少那里还能看见天空嘛……",
        };
        private static readonly string[] HappinessCavernEn =
        {
            "Drip-drip water sounds... like cave water, but still so creepy!",
            "The walls are so close, I can barely breathe...",
            "Did something just move? I-I didn't see anything!",
            "If only it were brighter here... the darkness is really scary.",
            "I want to go back outside! At least there you can still see the sky...",
        };
        public static string[] HappinessCavern => Pick(HappinessCavernZh, HappinessCavernEn);

        private static readonly string[] HappinessHallowZh =
        {
            "这里亮晶晶的，好漂亮呀！就像海面上反射的阳光一样～",
            "感觉这里充满了温柔的力量呢……待在这里心情特别好！",
            "这些颜色好梦幻呀，像是走进了童话故事一样！",
            "如果能在这里建一座小小的水池，一定会很漂亮吧？",
            "这里的景色让我想起了阳光照进浅海的时候，真怀念呀～",
        };
        private static readonly string[] HappinessHallowEn =
        {
            "It's all sparkly and so pretty! Like sunlight reflecting off the sea~",
            "This place feels full of gentle power... I feel great just being here!",
            "These colors are so dreamy, like stepping into a fairy tale!",
            "Building a little pond here would be so lovely, don't you think?",
            "This scenery reminds me of sunlight reaching the shallows—so nostalgic~",
        };
        public static string[] HappinessHallow => Pick(HappinessHallowZh, HappinessHallowEn);

        private static readonly string[] HappinessCorruptionZh =
        {
            "这里的颜色好可怕……感觉连空气都变得黏糊糊的了。",
            "总觉得这里散发着一股奇怪的气味……呜，鼻子好难受！",
            "这些紫色的东西看起来一点也不友善，我们快走吧？",
            "我不喜欢这里……连周围的声音都让人觉得不舒服。",
            "这里真的不能再变回正常的样子了吗？看着好难过呀……",
        };
        private static readonly string[] HappinessCorruptionEn =
        {
            "The colors here are scary... even the air feels sticky.",
            "There's a strange smell... ugh, my nose can't take it!",
            "These purple things look so unfriendly—let's leave, okay?",
            "I don't like it here... even the sounds feel uncomfortable.",
            "Can't this place ever go back to normal? It's so sad to look at...",
        };
        public static string[] HappinessCorruption => Pick(HappinessCorruptionZh, HappinessCorruptionEn);

        private static readonly string[] HappinessCrimsonZh =
        {
            "呜哇……这里看起来好可怕！我一点也不想知道那些东西是什么！",
            "为什么地面看起来像活着一样呀？我、我想回家了……",
            "这里的气味好奇怪，待久了感觉连呼吸都不舒服。",
            "总觉得这里的每个角落都藏着危险……我们不要继续往前走了，好不好？",
            "这地方实在是太诡异了！我宁愿去沙漠晒太阳……不对，沙漠也不要！",
        };
        private static readonly string[] HappinessCrimsonEn =
        {
            "Wah... this place is terrifying! I don't want to know what those things are!",
            "Why does the ground look alive?! I-I want to go home...",
            "The smell here is so weird—even breathing gets uncomfortable after a while.",
            "Every corner feels like it's hiding danger... let's not go any further, okay?",
            "This place is way too creepy! I'd rather sunbathe in the desert... no, not the desert either!",
        };
        public static string[] HappinessCrimson => Pick(HappinessCrimsonZh, HappinessCrimsonEn);

        private static readonly string[] HappinessNeighborGuideZh =
        {
            "向导先生懂的真的好多……每次找他请教都收获满满呢！",
            "向导先生总是很耐心地回答我的问题，感觉特别可靠！",
            "有向导先生在的话，就算遇到不懂的事情也不用太担心啦～",
            "我昨天又去找向导先生聊天了！他还教了我一些有趣的小知识呢！",
            "向导先生好像什么都知道……真想知道他脑袋里到底装了多少东西呀！",
        };
        private static readonly string[] HappinessNeighborGuideEn =
        {
            "Mr. Guide knows so much... every time I ask him something I learn a lot!",
            "Mr. Guide always answers my questions so patiently—he's so reliable!",
            "With Mr. Guide around, I don't have to worry even when I don't understand something~",
            "I went to chat with Mr. Guide again yesterday! He even taught me some fun little facts!",
            "Mr. Guide seems to know everything... I wonder how much his head can hold!",
        };
        public static string[] HappinessNeighborGuide => Pick(HappinessNeighborGuideZh, HappinessNeighborGuideEn);

        private static readonly string[] HappinessNeighborOtherZh =
        {
            "有邻居在，一个人也不会觉得孤单啦～",
            "大家都在附近生活，感觉这里越来越像一个真正的家了呢！",
            "偶尔和邻居们打打招呼，平凡的日子也会变得很开心！",
            "有人陪伴的感觉真好呀……就算什么都不做也不会无聊呢！",
            "不知道大家今天过得怎么样？等会儿去找他们聊聊天吧！",
        };
        private static readonly string[] HappinessNeighborOtherEn =
        {
            "With neighbors around, I don't feel lonely even alone~",
            "Everyone living nearby makes this place feel more and more like a real home!",
            "Just greeting neighbors now and then makes ordinary days brighter!",
            "Having company is so nice... even doing nothing isn't boring!",
            "I wonder how everyone's doing today? I'll go chat with them later!",
        };
        public static string[] HappinessNeighborOther => Pick(HappinessNeighborOtherZh, HappinessNeighborOtherEn);

        private static readonly string[] HappinessNeighborNoneZh =
        {
            "今天好安静呀……偶尔一个人待着也挺不错的呢。",
            "大家都去哪儿了呀？突然感觉房子变得好空旷。",
            "没有人打扰，正好可以安安静静地发会儿呆～",
            "一个人也没关系的！我、我已经习惯啦……",
            "不知道有没有人愿意陪我聊聊天呢？稍微有一点点无聊……",
        };
        private static readonly string[] HappinessNeighborNoneEn =
        {
            "It's so quiet today... being alone now and then isn't bad either.",
            "Where did everyone go? The house suddenly feels so empty.",
            "No one to bother me—perfect for some quiet daydreaming~",
            "Being alone is fine! I-I'm already used to it...",
            "I wonder if anyone wants to chat with me? I'm a tiny bit bored...",
        };
        public static string[] HappinessNeighborNone => Pick(HappinessNeighborNoneZh, HappinessNeighborNoneEn);

        public static string[] GetBiomeHappinessPool(string key) => key switch
        {
            "Ocean" => HappinessOcean,
            "Snow" => HappinessSnow,
            "Jungle" => HappinessJungle,
            "Desert" => HappinessDesert,
            "Underground" => HappinessUnderground,
            "Cavern" => HappinessCavern,
            "Hallow" => HappinessHallow,
            "Corruption" => HappinessCorruption,
            "Crimson" => HappinessCrimson,
            _ => HappinessForest,
        };

        public static string[] GetNeighborHappinessPool(string key) => key switch
        {
            "Guide" => HappinessNeighborGuide,
            "Other" => HappinessNeighborOther,
            _ => HappinessNeighborNone,
        };

        // 成长里程碑专属台词（下标 = 里程碑 id）
        private static readonly string[] MilestoneNotesZh =
        {
            "你的生命水晶都集齐啦！血条变得好长……这下我做实验研究时，可稍微放心一点了哦。",
            "哇，金灿灿的生命果也吃满了！你的身体现在结实得……我、我才没有偷偷在笔记里记录你的体质数据呢！",
            "魔力水晶拉满啦！体内的魔力流动听起来像深海暗流一样充沛呢，这下可以合理使用魔法啦。",
            "你背后长翅膀啦？！……原来是装备呀。不过这下可以飞到高空去俯瞰地形了，记得帮我多记点高空见闻哦！",
            "有坐骑了！以后赶路能省好多力气呢。不过可别把它饿着……啊，它吃草还是吃白米饭呀？",
            "钩爪！这下悬崖峭壁都难不倒你了呢。虽然我也有尾巴，但钩爪可比用尾巴勾树枝实用多啦！",
            "呜哇！你、你没事吧？！……吓死我了，刚才我的尾巴都绷直了。虽然冒险者会死掉重生，但我还是不想看到你倒下的样子。",
            "你召唤了一只小伙伴！它毛茸茸的好可爱～不过，最可爱的还是我怀里的小鲸鱼布偶……咳，没什么啦！",
            "你钓到鱼了！快让我看看是什么品种～唔，根据深海鱼类图鉴，这种鱼的研究价值……主要是清蒸还是红烧啦！",
            "这是生命果！只有丛林深处才有的珍贵果实呢。快吃掉它，让你的生命上限再变长一点哦。",
            "一铂金币！亮闪闪的真好看……你哪来这么多钱呀？要不要考虑赞助一下我的『寻找无限白米饭』专项基金？",
            "你挖到生命水晶了！这可是能强化体质的宝贝呢，别光顾着收藏，快用掉它～",
            "这、这是你第一次送我礼物吧？……我会好好珍惜的，真的哦，才不会随便乱放呢！",
            "魔法书！我最喜欢书了……虽然这本翻开会喷出危险的魔法，没有深海古籍温和，但也很有研究价值！",
            "海鲜！虾、蟹、龙虾……这些可都是大自然的馈赠，超适合配白米饭的！我、我才没有在擦口水！",
            "你居然飞到太空去了？！那里没有空气也没法用回声定位吧……你是怎么呼吸的呀？快跟我讲讲细节！",
            "天顶剑……传说中汇聚了所有剑之力的终极武器。你居然真的把它造出来了，我的旅行记录里必须给你单开一章！",
        };

        private static readonly string[] MilestoneNotesEn =
        {
            "You've collected all the Life Crystals! Your health bar's so long... I feel a bit more at ease doing research now.",
            "Wow, you've eaten all the Life Fruit too! Your body's so sturdy now... I-I totally didn't record your stats in my notes!",
            "Mana Crystals maxed out! Your mana flows like a deep-sea current—now you can use magic properly.",
            "You grew wings on your back?! ...Oh, it's equipment. Now you can soar up high and survey the terrain—be sure to bring me back lots of high-altitude observations!",
            "You've got a mount! Now travel won't tire you out. But don't let it go hungry... does it eat grass or rice?",
            "A grappling hook! Now cliffs can't stop you. I have a tail, but a hook beats hooking branches with it!",
            "Wah! A-are you okay?! ...You scared me—my tail went stiff. Adventurers do respawn, but I still don't want to see you fall.",
            "You summoned a little buddy! It's so fluffy and cute~ though the cutest is still my little whale plushie... ahem, never mind!",
            "You caught a fish! Let me see what species~ according to the deep-sea fish encyclopedia, this one's research value... is mainly steamed or braised!",
            "That's Life Fruit! A precious fruit found only deep in the jungle. Eat it up and extend your life cap.",
            "A platinum coin! So shiny... where'd you get that much money? Want to sponsor my \"Search for Endless Rice\" fund?",
            "You dug up a Life Crystal! A treasure for strengthening your body—don't just hoard it, use it~",
            "Th-this is your first gift to me, right? ...I'll treasure it, really. I won't just leave it lying around!",
            "A magic book! I love books... even if this one spits dangerous magic, it's less gentle than deep-sea texts but still worth studying!",
            "Seafood! Shrimp, crab, lobster... such gifts of nature, perfect with rice! I-I'm not drooling!",
            "You flew into space?! There's no air there, and echolocation wouldn't work... how are you breathing? Tell me the details!",
            "The Zenith... the legendary weapon forged from every sword. You actually made it! My travel log definitely needs a whole chapter for you!",
        };

        public static string[] MilestoneNotes => Pick(MilestoneNotesZh, MilestoneNotesEn);

        // 各 boss 首杀的专属台词（switch bossType；未知 boss 回退通用句）
        public static string GetBossNote(int bossType)
        {
            return bossType switch
            {
                NPCID.KingSlime => Pick("史莱姆王？那个软乎乎的大块头……据我分析，它和深海巨型水母是远房亲戚！居然被你打散了，不过别太得意哦！", "King Slime? That soft, squishy giant... by my analysis, it's a distant relative of the deep-sea giant jellyfish! You broke it apart—but don't get cocky!"),
                NPCID.EyeofCthulhu => Pick("克苏鲁之眼……从海洋解剖学来看，它简直像一只离家出走且患有狂躁症的巨型深海乌贼眼球！你眼睛没受伤吧？", "The Eye of Cthulhu... in ocean-anatomy terms, it's like a runaway, manic giant deep-sea squid eyeball! Are your eyes okay?"),
                NPCID.EaterofWorldsHead => Pick("地底腐化里那条大虫子都被你解决了……那里的泥土振动难听死了，现在总算安静了。我可一点都没有担心你哦！", "You took down that huge worm in the underground corruption... the ground's vibrations there were awful—now it's finally quiet. I wasn't worried about you at all!"),
                NPCID.BrainofCthulhu => Pick("猩红之地里的那个漂浮大脑……光看结构就让人起鸡皮疙瘩，幸好我们鲸族的脑子老老实实长在脑袋里。你能平安回来太好了。", "That floating brain in the crimson... its structure gives me goosebumps—good thing we whales keep our brains properly in our heads. Glad you made it back."),
                NPCID.SkeletronHead => Pick("骷髅王！那个守着地牢的骨头架子……你、你真的进去了？里面阴森森的回声听起来就机关重重，吓死我了。", "Skeletron! That bone frame guarding the dungeon... y-you actually went in? The creepy echoes in there sounded full of traps—scared me half to death."),
                NPCID.QueenBee => Pick("蜂后都被你打败了呀。唔……丛林里的蜂蜜其实超级香甜，拌在白米饭里一定很棒……才、才不是在暗示你去采蜜啦！", "You beat the Queen Bee, huh? The honey in the jungle is super sweet, actually—great mixed with rice... I-I'm totally not hinting you should go harvest some!"),
                NPCID.Deerclops => Pick("独眼巨鹿……冰雪原里居然藏着这么大只的独眼怪物。快进屋烤烤火，我的尾巴尖听着都替你觉得冷！", "Deerclops... a giant one-eyed monster hiding in the snow. Come inside and warm up—my tail-tip feels cold for you!"),
                NPCID.QueenSlimeBoss => Pick("史莱姆皇后！戴着皇冠的超大号果冻……啊，我不是在说想把它当饭后甜点啦！快让我记录一下它的凝胶样本！", "Queen Slime! A giant crowned jelly... hey, I'm not saying I want it as dessert! Let me record its gel samples!"),
                NPCID.WallofFlesh => Pick("你、你居然击败了地底的血肉墙！刚才大地的振动连我的海贝饭碗都晃倒了……世界彻底改变了，以后出门前必须多吃两碗饭！", "Y-you actually beat the Wall of Flesh down below! The ground shook so hard even my shell bowl fell over... the world has truly changed—eat two extra bowls before going out now!"),
                NPCID.TheDestroyer => Pick("毁灭者……那条在地下钻来钻去的机械巨虫。它闹出的低频噪音干扰了我好几天，现在总算能安心写笔记了。", "The Destroyer... that giant mechanical worm tunneling underground. Its low-frequency noise messed me up for days—now I can finally write in peace."),
                NPCID.Retinazer or NPCID.Spazmatism => Pick("双子魔眼，一红一绿两只铁皮眼球……古籍里根本没记载过这种机械构造！你居然同时应付得过来，越来越厉害了嘛。", "The Twins—a red eye and a green eye... the ancient texts never recorded mechanical constructs like these! You handled them both at once—you're getting really good."),
                NPCID.SkeletronPrime => Pick("机械骷髅王……比地牢那只还吓人的四臂铁骷髅。你能平安回来，真的太好了……今晚给你加餐！", "Skeletron Prime... a four-armed iron skeleton even scarier than the dungeon one. So glad you came back... tonight you get extra food!"),
                NPCID.Plantera => Pick("世纪之花……那个盘踞在丛林深处的巨型食人花都被你打败了。你越来越可靠了呢，笔记上都要记满你的战绩啦。", "Plantera... you beat that giant man-eating flower lurking deep in the jungle. You're getting so reliable—my notes are filling up with your victories."),
                NPCID.Golem => Pick("石巨人……神庙深处的古代机关守卫。虽然我看不懂它的电路原理，但你能把它打倒，真是越来越让人放心了。", "Golem... the ancient guardian in the temple. I can't make sense of its circuitry, but you took it down—more and more reassuring."),
                NPCID.DukeFishron => Pick("猪龙鱼公爵！那个在暴风雨里横冲直撞的深海恶霸……连深海图书馆的古籍都警告过它的脾气，你居然真的把它制服了！", "Duke Fishron! That deep-sea bully charging through storms... even the library's ancient texts warned of its temper, and you actually subdued it!"),
                NPCID.HallowBoss => Pick("光之女皇……那么绚丽、却又那么危险的对手。漫天的光弹简直像深海发光水母群暴走一样，真亏你能坚持到最后。", "The Empress of Light... so dazzling yet so dangerous. The storm of light looked like a rampaging deep-sea jellyfish swarm—kudos for lasting to the end."),
                NPCID.CultistBoss => Pick("拜月教邪教徒……他们召唤古代灾厄的仪式被你打断了。空气里的振动变得好沉重，接下来，就是真正的大决战了吧。", "The Lunatic Cultist... you interrupted their ritual to summon an ancient calamity. The air's vibrations feel so heavy—the real final battle must be next."),
                NPCID.MoonLordCore => Pick("月亮领主……那个噩梦一样的古神，竟然被你亲手终结了。能和你一起见证并写下这一刻，作为旅行记录员的我，超级骄傲哦！", "The Moon Lord... that nightmare of an ancient god, and you finished it with your own hands. As your travel chronicler, I'm super proud to have witnessed and written this moment!"),
                _ => Pick("你居然打败了连我古籍里都没记载的厉害家伙！好、好厉害……快让我拿羽毛笔把它的特征记下来！", "You beat a formidable foe even my ancient texts don't record! S-so impressive... let me grab my quill and write down its features!"),
            };
        }

        // 等级提升时的羁绊文本（下标=新等级；0 不会出现，留空位）
        private static readonly string[] LevelUpLinesZh =
        {
            "",
            "小鲸鱼和你的羁绊更深刻了……嗯，总觉得可以再多相信你一点了呢。",
            "不知不觉，你已经是小鲸鱼很重要的冒险搭档啦。下次出发，也要平安回来哦。",
            "能和你相遇，是小鲸鱼来到这个世界最开心的事。……这、这种话我才不会说第二遍啦！",
        };

        private static readonly string[] LevelUpLinesEn =
        {
            "",
            "Little Whale's bond with you has deepened... somehow I feel like I can trust you a bit more now.",
            "Before I knew it, you've become Little Whale's very important adventuring partner. Stay safe out there next time too.",
            "Meeting you is the happiest thing that's happened to Little Whale in this world. ...I-I won't say that a second time!",
        };

        public static string[] LevelUpLines => Pick(LevelUpLinesZh, LevelUpLinesEn);
    }
}
