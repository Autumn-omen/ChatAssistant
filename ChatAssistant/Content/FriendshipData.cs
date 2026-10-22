using System;
using System.Collections.Generic;
using Terraria.ModLoader.IO;

namespace ChatAssistant.Content
{
    // 一个角色在一个世界里的好感度数据（世界存档里按角色名分桶存储，见 FriendshipWorld）。
    public class FriendshipData : TagSerializable
    {
        public static readonly Func<TagCompound, FriendshipData> DESERIALIZER = Load;

        public int friendship;                     // 0-100
        public int lastDailyChatDate;              // yyyyMMdd，每日聊天防刷
        public HashSet<int> bossRewarded = new();  // 已奖励的 boss type
        public HashSet<int> biomeRewarded = new(); // 已奖励的探索区域 id
        public int giftsToday;                     // 当日送礼次数
        public int lastGiftDate;                   // yyyyMMdd

        public int Level => friendship <= 19 ? 0 : friendship <= 49 ? 1 : friendship <= 79 ? 2 : 3;

        public TagCompound SerializeData()
        {
            return new TagCompound
            {
                ["friendship"] = friendship,
                ["lastDailyChatDate"] = lastDailyChatDate,
                ["bossRewarded"] = new List<int>(bossRewarded),
                ["biomeRewarded"] = new List<int>(biomeRewarded),
                ["giftsToday"] = giftsToday,
                ["lastGiftDate"] = lastGiftDate,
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
            return d;
        }
    }
}
