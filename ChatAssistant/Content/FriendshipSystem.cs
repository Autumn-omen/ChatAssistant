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

        // 好感数值 → 等级（四档均分 0-300）。FriendshipData.Level / FriendshipPlayer.ClientLevel 共用，避免阈值漂移。
        public static int LevelOf(int friendship) => friendship < 75 ? 0 : friendship < 150 ? 1 : friendship < 225 ? 2 : 3;

        // 好感提示/里程碑/boss 专属台词已集中到 PersonaTexts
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
                note += $"\n{PersonaTexts.LevelUpLines[data.Level]}";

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
                AddFriendship(player, DailyChatAmount, PersonaTexts.NotesDailyChat);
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
                new[] { PersonaTexts.GetBossNote(bossType) });
        }

        // 首次探索区域 +3：biomeRewarded 集合去重
        public static void TryBiomeReward(Player player, int biomeId)
        {
            var data = ModContent.GetInstance<FriendshipWorld>().GetData(player.name);
            if (!data.biomeRewarded.Add(biomeId)) return;
            AddFriendship(player, BiomeAmount, PersonaTexts.NotesBiome);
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
                    AddFriendship(player, 10, PersonaTexts.NotesQuestComplete);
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
            AddFriendship(player, amount, PersonaTexts.NotesGift);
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
            SendNote(player, PersonaTexts.MilestoneNotes[id]);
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
