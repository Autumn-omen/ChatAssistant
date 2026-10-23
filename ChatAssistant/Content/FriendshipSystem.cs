using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ChatAssistant.Content
{
    // 好感度统一入口：加分、防刷、等级、提示。所有变化只在服务器/单机执行（联机客户端经包请求，见 ChatAssistant）。
    public static class FriendshipSystem
    {
        public const int Max = 300;
        public const int DailyChatAmount = 1;
        public const int BossKillAmount = 8;
        public const int WallOfFleshAmount = 30; // 血肉墙（进入困难模式的重大转折）
        public const int BiomeAmount = 3;
        public const int MaxGiftsPerDay = 3;

        public const int QuestTypePremium = 0; // 委托：高级食物（WellFed2/3）
        public const int QuestTypeAny = 1;     // 委托：任意食物

        // 成长里程碑 id（只触发专属台词，不加好感数值；boss 首杀走 GetBossNote 专属台词）
        public const int Milestone400Hp = 0;
        public const int Milestone500Hp = 1;
        public const int Milestone200Mana = 2;
        public const int MilestoneWings = 3;
        public const int MilestoneMount = 4;
        public const int MilestoneHook = 5;
        public const int MilestoneFirstDeath = 6;
        public const int MilestonePet = 7;
        public const int MilestoneFish = 8;
        public const int MilestoneLifeFruit = 9;
        public const int MilestonePlatinum = 10;    // 1 铂金币
        public const int MilestoneLifeCrystal = 11; // 第一颗生命水晶
        public const int MilestoneFirstGift = 12;   // 第一次送礼
        public const int MilestoneMagicBook = 13;   // 魔法书武器
        public const int MilestoneSeafood = 14;     // 海鲜食材
        public const int MilestoneSpace = 15;       // 太空
        public const int MilestoneZenith = 16;      // 天顶剑

        // 包事件类型（对应 ChatAssistant 的 type 3 包）
        public const byte EventDailyChat = 0;
        public const byte EventBiome = 1;
        public const byte EventGift = 2;
        public const byte EventRequestSync = 3;
        public const byte EventGuide = 4;           // 冒险指南请求
        public const byte EventShowFriendship = 5;  // 显示当前好感度
        public const byte EventMilestone = 6;       // 成长里程碑触发

        // 探索区域 id
        public const int BiomeSky = 0;        // 太空
        public const int BiomeSnow = 1;       // 雪原
        public const int BiomeDesert = 2;     // 沙漠
        public const int BiomeJungle = 3;     // 丛林
        public const int BiomeDungeon = 4;    // 地牢
        public const int BiomeOcean = 5;      // 海洋
        public const int BiomeUnderworld = 6; // 地狱
        public const int BiomeEvil = 7;       // 邪恶（腐化或猩红）
        public const int BiomeHallow = 8;     // 神圣
        public const int BiomeTemple = 9;     // 神庙

        public static string GetLevelName(int level) => level switch
        {
            0 => "初识",
            1 => "熟悉",
            2 => "伙伴",
            _ => "挚友",
        };

        // 各事件源的提示文本池（按小鲸鱼人设自由发挥，随机一句；数值部分由 AddFriendship 统一拼接）
        private static readonly string[] NotesDailyChat =
        {
            "今天也来找我说话啦～很开心哦！",
            "又见面了呢。我、我才没有每天等你来哦！",
            "今天的你看起来也不错嘛～",
        };

        private static readonly string[] NotesBiome =
        {
            "你去了新的地方吗？回来的时候给我讲讲嘛～",
            "听说那里藏着很多秘密呢。你发现了什么的话，要第一个告诉我哦！",
            "新的冒险地图又点亮了一块呢，真让人期待～",
        };

        private static readonly string[] NotesGift =
        {
            "小鲸鱼收到了你的礼物，非常感谢你！！",
            "这个闻起来好香！我、我才没有很期待呢……谢谢啦！",
            "收到你的礼物，感觉一整天都会很开心～我会好好珍惜的！",
        };

        private static readonly string[] NotesQuestComplete =
        {
            "委托完成！小鲸鱼把高级食材小心地收好了，好感大增～",
            "这些食材的香气……呜，太诱人了！小鲸鱼好感大增！",
            "研究食材可是很严肃的事情！……好吧，其实我开心得尾巴都要摇起来了。",
        };

        // 成长里程碑专属台词（下标 = 里程碑 id）
        private static readonly string[] MilestoneNotes =
        {
            "你的生命水晶都集齐啦！血条变得好长……这下我可稍微放心一点了哦。",
            "哇，生命果也吃满了！你的身体现在结实得……我才没有偷偷数呢！",
            "魔力水晶拉满啦！这下魔法可以尽情……我是说，合理使用啦。",
            "你长翅膀啦？！……原来是装备呀。不过这下可以飞到很多以前去不了的地方了哦！",
            "有坐骑了！以后赶路能省好多力气呢。不过可别把它饿着……啊，它吃草还是吃矿石呀？",
            "钩爪！这下悬崖峭壁都难不倒你了呢。记得多带绳子……啊，有钩爪就不用绳子了啦。",
            "呜哇！你、你没事吧？！……吓死我了。虽然大家都说冒险者会死掉重生，但我还是不想看到你倒下的样子。",
            "你召唤了一只小伙伴！它好可爱～不过，最可爱的还是……咳，没什么啦！",
            "你钓到鱼了！快让我看看是什么品种～唔，这种鱼的研究价值……主要是好不好吃啦！",
            "这是生命果！只有丛林深处才有的珍贵果实呢。你的生命上限又变长了一点哦。",
            "一铂金币！你、你哪来这么多钱呀……要不要考虑赞助一下我的美食研究？",
            "你挖到生命水晶了！这可是提升生命上限的宝贝呢，快用掉它～",
            "这、这是你第一次送我礼物吧？……我会好好珍惜的，真的哦。",
            "魔法书！我最喜欢书了……虽然这本会喷出危险的魔法，但也很有研究价值！",
            "海鲜！虾、蟹、龙虾……这些都超适合做料理的，我、我才没有流口水！",
            "你到太空去了？！那里没有空气吧……你是怎么呼吸的呀？快跟我讲讲！",
            "天顶剑……传说中汇聚了所有剑之力的武器。你居然把它造出来了，真是太了不起了！",
        };

        // 各 boss 首杀的专属台词（switch bossType；未知 boss 回退通用句）
        private static string GetBossNote(int bossType)
        {
            return bossType switch
            {
                NPCID.KingSlime => "史莱姆王？那个软软的大块头……居然被你打散了。不过它本来就是果冻一样的东西啦，别太得意哦！",
                NPCID.EyeofCthulhu => "克苏鲁之眼……光是名字就够吓人的了。你居然真的把它打下来了，眼睛没受伤吧？",
                NPCID.EaterofWorldsHead => "地底腐化里那条大虫子都被你解决了……我可一点都没有担心哦，只是确认一下你有没有被咬到。",
                NPCID.BrainofCthulhu => "猩红之地里的那个大脑……想想就起鸡皮疙瘩。你能平安回来真的太好了。",
                NPCID.SkeletronHead => "骷髅王！那个守着地牢的骨头架子……你、你真的进去了？里面那么多机关，吓死我了。",
                NPCID.QueenBee => "蜂后都被你打败了呀。唔……丛林里的蜂蜜其实挺好吃的，下次顺路帮我带一点？……才不是重点啦！",
                NPCID.Deerclops => "独眼巨鹿……这种冰雪里的怪物你都打赢了。你的冒险范围越来越广了呢。",
                NPCID.QueenSlimeBoss => "史莱姆皇后！比史莱姆王还大的果冻……啊，我不是在说吃的啦！",
                NPCID.WallofFlesh => "你、你居然击败了血肉墙！世界都因此改变了……你的冒险进入了一个全新的阶段呢。",
                NPCID.TheDestroyer => "毁灭者……那条钻地的机械巨虫。地下的动静原来就是它，现在总算安静了。",
                NPCID.Retinazer or NPCID.Spazmatism => "双子魔眼，一红一绿两只眼睛……你居然同时应付得过来，越来越厉害了嘛。",
                NPCID.SkeletronPrime => "机械骷髅王……比地牢那只还吓人的铁骷髅。你能平安回来，真的太好了。",
                NPCID.Plantera => "世纪之花……那个盘踞在丛林深处的大家伙都被你打败了。你越来越可靠了呢。",
                NPCID.Golem => "石巨人……神庙深处的古代守卫。连这种家伙都能打倒，你真是越来越让人放心了。",
                NPCID.DukeFishron => "猪龙鱼公爵！那个在暴风雨里横冲直撞的家伙……你居然把它从海里揪出来了！",
                NPCID.HallowBoss => "光之女皇……那么美丽的、却又那么危险的对手。真亏你能坚持到最后。",
                NPCID.CultistBoss => "拜月教邪教徒……他们召唤的那个仪式被你打断了。接下来，才是真正的大决战吧。",
                NPCID.MoonLordCore => "月亮领主……那个噩梦一样的古神，竟然被你亲手终结了。能和你一起见证这一刻，我很骄傲哦。",
                _ => "你居然打败了那么厉害的家伙！好、好厉害……我是说，这种程度对冒险者来说也算正常啦！",
            };
        }

        // 等级提升时的羁绊文本（下标=新等级；0 不会出现，留空位）
        private static readonly string[] LevelUpLines =
        {
            "",
            "小鲸鱼和你的羁绊更深刻了……嗯，总觉得可以再多相信你一点了呢。",
            "不知不觉，你已经是小鲸鱼很重要的冒险搭档啦。下次出发，也要平安回来哦。",
            "能和你相遇，是小鲸鱼来到这个世界最开心的事。……这、这种话我才不会说第二遍啦！",
        };

        // 加分统一入口：截断 0-100、按事件源发人设提示、进阶发羁绊文本、联机同步副本。
        // 数据落点：FriendshipWorld 按角色名分桶（角色×世界组合独立）。
        public static void AddFriendship(Player player, int amount, string[] notes)
        {
            var data = ModContent.GetInstance<FriendshipWorld>().GetData(player.name);
            int before = data.friendship;
            int oldLevel = data.Level;
            data.friendship = Math.Min(Max, data.friendship + amount);
            int delta = data.friendship - before;
            if (delta <= 0) return;

            string note = $"{notes[Main.rand.Next(notes.Length)]} 小鲸鱼好感 +{delta}（{data.friendship}/{Max}，{GetLevelName(data.Level)}）";

            // 进阶：等级提升时追加羁绊文本
            if (data.Level > oldLevel)
                note += $"\n{LevelUpLines[data.Level]}";

            if (Main.netMode == NetmodeID.Server)
            {
                if (player == Main.LocalPlayer)
                {
                    Main.NewText(note, Color.SkyBlue); // host&play：本地直接显示，不依赖网络回环
                }
                else
                {
                    ChatAssistant.SendFriendshipSync(player.whoAmI, data.friendship, note);
                }
            }
            else // 单机
            {
                Main.NewText(note, Color.SkyBlue);
            }
        }

        // 每日首次交谈 +1（点开对话框 / 全局聊天得到回应，任一触发，按游戏日去重）
        public static void TryDailyChat(Player player)
        {
            var world = ModContent.GetInstance<FriendshipWorld>();
            var data = world.GetData(player.name);
            int day = world.worldDay;
            if (data.lastDailyChatDate != day)
            {
                data.lastDailyChatDate = day;
                AddFriendship(player, DailyChatAmount, NotesDailyChat);
            }
            EnsureQuest(player); // 委托刷新（到间隔日生成并提醒）
        }

        // Boss 首杀：普通 boss +8、血肉墙 +30，各配专属台词（GetBossNote）。
        // FriendshipEvents.OnKill 对每个在线玩家调用，bossRewarded 集合去重。
        public static void TryBossReward(Player player, int bossType)
        {
            var data = ModContent.GetInstance<FriendshipWorld>().GetData(player.name);
            // 双子魔眼两只归一为一个（只奖励/台词一次）
            if (bossType == NPCID.Spazmatism) bossType = NPCID.Retinazer;
            if (!data.bossRewarded.Add(bossType)) return;

            bool isWallOfFlesh = bossType == NPCID.WallofFlesh;
            AddFriendship(player, isWallOfFlesh ? WallOfFleshAmount : BossKillAmount,
                new[] { GetBossNote(bossType) });
        }

        // 首次探索区域 +3：biomeRewarded 集合去重
        public static void TryBiomeReward(Player player, int biomeId)
        {
            var data = ModContent.GetInstance<FriendshipWorld>().GetData(player.name);
            if (!data.biomeRewarded.Add(biomeId)) return;
            AddFriendship(player, BiomeAmount, NotesBiome);
        }

        // 送礼（渔夫同款机制）：点「送礼」按钮收下背包/手持中的食物。
        // 委托优先：按当天委托类型收对应食物；否则普通送礼（按 buff 档位 +1/+2/+3，每日上限）。
        // 返回台词；没有食物返回 null。服务器端对远端玩家调用时由调用方 SendReply。
        public static string? TryGift(Player player)
        {
            var world = ModContent.GetInstance<FriendshipWorld>();
            var data = world.GetData(player.name);
            int day = world.worldDay;
            if (data.lastGiftDate != day)
            {
                data.giftsToday = 0;
                data.lastGiftDate = day;
            }
            EnsureQuest(player); // 委托刷新（到间隔日生成并提醒）

            // 委托优先：按委托类型收对应食物
            Item? questFood = null;
            if (data.questActive)
                questFood = data.questType == QuestTypePremium ? FindPremiumFood(player) : FindFood(player);

            if (questFood != null && data.questProgress < data.questTarget)
            {
                questFood.stack--;
                if (questFood.stack <= 0) questFood.TurnToAir();
                data.questProgress++;
                TryMilestone(player, MilestoneFirstGift); // 第一次送礼

                if (data.questProgress >= data.questTarget)
                {
                    data.questActive = false;
                    // 下次委托在 4-7 个游戏日之后
                    data.questNextDay = ModContent.GetInstance<FriendshipWorld>().worldDay + Main.rand.Next(4, 8);
                    AddFriendship(player, 10, NotesQuestComplete);
                    return "委托完成啦！这些食材够我研究好一阵子了，谢谢你～";
                }
                return $"委托进度 {data.questProgress}/{data.questTarget}，还差一点点哦～";
            }

            Item? food = FindFood(player);
            if (food == null) return null;

            if (data.giftsToday >= MaxGiftsPerDay)
                return "今天已经吃得饱饱的啦～再送也不收啦！";

            int amount = food.buffType switch
            {
                BuffID.WellFed3 => 3, // 高级食物（酒足饭饱）
                BuffID.WellFed2 => 2, // 中级食物（很满意）
                _ => 1,               // 初级食物（吃得好）及其他（含饮品）
            };

            food.stack--;
            if (food.stack <= 0) food.TurnToAir();

            data.giftsToday++;
            TryMilestone(player, MilestoneFirstGift); // 第一次送礼
            AddFriendship(player, amount, NotesGift);
            return "哇，是吃的！谢谢啦～";
        }

        // 委托：无进行中委托且到达下次委托日（间隔 4-7 游戏日）→ 随机生成并提醒
        public static void EnsureQuest(Player player)
        {
            var world = ModContent.GetInstance<FriendshipWorld>();
            var data = world.GetData(player.name);

            if (!data.questActive && world.worldDay >= data.questNextDay)
            {
                data.questActive = true;
                data.questProgress = 0;
                data.questType = Main.rand.Next(2);
                data.questTarget = data.questType == QuestTypePremium ? Main.rand.Next(2, 4) : Main.rand.Next(3, 6);
                SendNote(player, DescribeQuest(data));
            }
        }

        public static string DescribeQuest(FriendshipData data)
        {
            string item = data.questType == QuestTypePremium ? "高级食物" : "食物";
            return $"小鲸鱼今天的委托：带来 {data.questTarget} 个{item}（进度 {data.questProgress}/{data.questTarget}）";
        }

        public static string DescribeFriendship(FriendshipData data)
            => $"小鲸鱼当前好感：{data.friendship}/{Max}（{GetLevelName(data.Level)}）";

        // 向玩家显示当前好感度（点开对话框时调用）
        public static void ShowFriendship(Player player)
        {
            var data = ModContent.GetInstance<FriendshipWorld>().GetData(player.name);
            SendNote(player, DescribeFriendship(data));
        }

        // 成长里程碑：首次达成发专属台词（不加数值），milestones 集合去重
        public static void TryMilestone(Player player, int id)
        {
            var data = ModContent.GetInstance<FriendshipWorld>().GetData(player.name);
            if (!data.milestones.Add(id)) return;
            SendNote(player, MilestoneNotes[id]);
        }

        // 测试用：聊天输入 /fp 数值 直接增减好感（正数加、负数减，截断 0-Max，提示+同步）
        public static void DebugAddFriendship(Player player, int amount)
        {
            var data = ModContent.GetInstance<FriendshipWorld>().GetData(player.name);
            int before = data.friendship;
            data.friendship = Math.Max(0, Math.Min(Max, data.friendship + amount));
            int delta = data.friendship - before;
            if (delta == 0) return;

            string note = $"小鲸鱼好感 {(delta > 0 ? "+" : "")}{delta}（{data.friendship}/{Max}，{GetLevelName(data.Level)}）";
            SendNote(player, note);
        }

        // 向该玩家发聊天栏消息（单机直接显示；联机经 SendFriendshipSync 通道同步）
        private static void SendNote(Player player, string note)
        {
            var data = ModContent.GetInstance<FriendshipWorld>().GetData(player.name);
            if (Main.netMode == NetmodeID.Server)
            {
                if (player == Main.LocalPlayer)
                    Main.NewText(note, Color.SkyBlue);
                else
                    ChatAssistant.SendFriendshipSync(player.whoAmI, data.friendship, note);
            }
            else
            {
                Main.NewText(note, Color.SkyBlue);
            }
        }

        // 手持优先，其次主背包第一格食物（渔夫收任务鱼：背包任意位置都算）
        private static Item? FindFood(Player player)
        {
            var held = player.HeldItem;
            if (held != null && !held.IsAir && ItemID.Sets.IsFood[held.type]) return held;

            for (int i = 0; i < 50; i++)
            {
                var it = player.inventory[i];
                if (it != null && !it.IsAir && ItemID.Sets.IsFood[it.type]) return it;
            }
            return null;
        }

        // 高级食物（WellFed2 很满意 / WellFed3 酒足饭饱）：手持优先，其次背包第一格
        private static Item? FindPremiumFood(Player player)
        {
            var held = player.HeldItem;
            if (held != null && !held.IsAir && IsPremiumFood(held)) return held;

            for (int i = 0; i < 50; i++)
            {
                var it = player.inventory[i];
                if (it != null && !it.IsAir && IsPremiumFood(it)) return it;
            }
            return null;
        }

        private static bool IsPremiumFood(Item item)
            => ItemID.Sets.IsFood[item.type] && (item.buffType == BuffID.WellFed2 || item.buffType == BuffID.WellFed3);
    }
}
