using System;
using System.Collections.Generic;
using Terraria.ModLoader.IO;

namespace ChatAssistant.Content
{
    // 一个角色在一个世界里的数据（世界存档按角色名分桶，见 FriendshipWorld）：
    // 好感度 + 防刷标记 + 会话历史 + 白米饭委托进度。
    public class FriendshipData : TagSerializable
    {
        public static readonly Func<TagCompound, FriendshipData> DESERIALIZER = Load;

        public int friendship;                     // 0-100
        public int lastDailyChatDate;              // yyyyMMdd，每日聊天防刷
        public HashSet<int> bossRewarded = new();  // 已奖励的 boss type
        public HashSet<int> biomeRewarded = new(); // 已奖励的探索区域 id
        public int giftsToday;                     // 当日送礼次数
        public int lastGiftDate;                   // yyyyMMdd
        public List<(string role, string content)> history = new(); // 最近 10 轮对话
        public int questDate;                      // 委托日期 yyyyMMdd
        public int questType;                      // 委托类型：0=高级食物，1=任意食物
        public int questTarget;                    // 委托目标数量
        public int questProgress;                  // 已交付数量

        public int Level => friendship <= 19 ? 0 : friendship <= 49 ? 1 : friendship <= 79 ? 2 : 3;

        public TagCompound SerializeData()
        {
            var hist = new List<TagCompound>();
            foreach (var (role, content) in history)
                hist.Add(new TagCompound { ["r"] = role, ["c"] = content });

            return new TagCompound
            {
                ["friendship"] = friendship,
                ["lastDailyChatDate"] = lastDailyChatDate,
                ["bossRewarded"] = new List<int>(bossRewarded),
                ["biomeRewarded"] = new List<int>(biomeRewarded),
                ["giftsToday"] = giftsToday,
                ["lastGiftDate"] = lastGiftDate,
                ["history"] = hist,
                ["questDate"] = questDate,
                ["questType"] = questType,
                ["questTarget"] = questTarget,
                ["questProgress"] = questProgress,
            };
        }

        public static FriendshipData Load(TagCompound tag)
        {
            var d = new FriendshipData();
            d.friendship = tag.TryGet("friendship", out int f) ? f : 0;
            d.lastDailyChatDate = tag.TryGet("lastDailyChatDate", out int dc) ? dc : 0;
            d.bossRewarded = new HashSet<int>(tag.TryGet("bossRewarded", out List<int> b) ? b : new List<int>());
            d.biomeRewarded = new HashSet<int>(tag.TryGet("biomeRewarded", out List<int> m) ? m : new List<int>());
            d.giftsToday = tag.TryGet("giftsToday", out int g) ? g : 0;
            d.lastGiftDate = tag.TryGet("lastGiftDate", out int gd) ? gd : 0;
            d.questDate = tag.TryGet("questDate", out int qd) ? qd : 0;
            d.questType = tag.TryGet("questType", out int qt) ? qt : 0;
            d.questTarget = tag.TryGet("questTarget", out int qtarget) ? qtarget : 0;
            d.questProgress = tag.TryGet("questProgress", out int qp) ? qp : 0;
            if (tag.TryGet("history", out List<TagCompound> hist))
                foreach (var t in hist)
                    d.history.Add((t.GetString("r"), t.GetString("c")));
            return d;
        }
    }
}
