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
        public const int Max = 100;
        public const int DailyChatAmount = 1;
        public const int BossKillAmount = 8;
        public const int BiomeAmount = 3;
        public const int MaxGiftsPerDay = 3;

        // 包事件类型（对应 ChatAssistant 的 type 3 包）
        public const byte EventDailyChat = 0;
        public const byte EventBiome = 1;
        public const byte EventGift = 2;
        public const byte EventRequestSync = 3;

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

        private static int Today() => DateTime.Now.Year * 10000 + DateTime.Now.Month * 100 + DateTime.Now.Day;

        public static string GetLevelName(int level) => level switch
        {
            0 => "初识",
            1 => "熟悉",
            2 => "伙伴",
            _ => "挚友",
        };

        // 加分统一入口：截断 0-100、发数值提示（临时显示，验证后按需去掉）、联机同步副本。
        public static void AddFriendship(Player player, int amount, string reason)
        {
            var fp = player.GetModPlayer<FriendshipPlayer>();
            int before = fp.friendship;
            fp.friendship = Math.Min(Max, fp.friendship + amount);
            int delta = fp.friendship - before;
            if (delta <= 0) return;

            string note = $"小鲸鱼好感 +{delta}（{fp.friendship}/{Max}，{GetLevelName(fp.Level)}）";

            if (Main.netMode == NetmodeID.Server)
            {
                if (player == Main.LocalPlayer)
                {
                    Main.NewText(note, Color.Orange); // host&play：本地直接显示，不依赖网络回环
                }
                else
                {
                    ChatAssistant.SendFriendshipSync(player.whoAmI, fp.friendship, note);
                }
            }
            else // 单机
            {
                Main.NewText(note, Color.Orange);
            }
        }

        // 每日首次交谈 +1（点开对话框 / 全局聊天得到回应，任一触发，日期去重）
        public static void TryDailyChat(Player player)
        {
            var fp = player.GetModPlayer<FriendshipPlayer>();
            int today = Today();
            if (fp.lastDailyChatDate == today) return;
            fp.lastDailyChatDate = today;
            AddFriendship(player, DailyChatAmount, "每日聊天");
        }

        // Boss 首杀 +8：FriendshipEvents.OnKill 对每个在线玩家调用，bossRewarded 集合去重
        public static void TryBossReward(Player player, int bossType)
        {
            var fp = player.GetModPlayer<FriendshipPlayer>();
            if (!fp.bossRewarded.Add(bossType)) return;
            AddFriendship(player, BossKillAmount, "首杀 boss");
        }

        // 首次探索区域 +3：biomeRewarded 集合去重
        public static void TryBiomeReward(Player player, int biomeId)
        {
            var fp = player.GetModPlayer<FriendshipPlayer>();
            if (!fp.biomeRewarded.Add(biomeId)) return;
            AddFriendship(player, BiomeAmount, "探索");
        }

        // 送礼：只收食物，按食物 buff 档位 +1/+2/+3，每日上限 MaxGiftsPerDay。
        // 返回送礼台词（成功/上限）；未送礼（非食物）返回 null。服务器端对远端玩家调用时由调用方 SendReply。
        public static string? TryGift(Player player)
        {
            var fp = player.GetModPlayer<FriendshipPlayer>();
            int today = Today();
            if (fp.lastGiftDate != today)
            {
                fp.giftsToday = 0;
                fp.lastGiftDate = today;
            }

            var item = player.inventory[player.selectedItem];
            if (item == null || item.IsAir || !ItemID.Sets.IsFood[item.type]) return null; // 非食物不触发

            if (fp.giftsToday >= MaxGiftsPerDay)
                return "今天已经吃得饱饱的啦～再送也不收啦！";

            int amount = item.buffType switch
            {
                BuffID.WellFed3 => 3, // 高级食物（酒足饭饱）
                BuffID.WellFed2 => 2, // 中级食物（很满意）
                _ => 1,               // 初级食物（吃得好）及其他（含饮品）
            };

            item.stack--;
            if (item.stack <= 0) item.TurnToAir();

            fp.giftsToday++;
            AddFriendship(player, amount, "送礼");
            return "哇，是吃的！谢谢你啦～";
        }
    }
}
