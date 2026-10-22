using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ChatAssistant.Content
{
    // 每玩家的好感度数据（0-100）与防刷标记，随玩家存档持久化。
    // 权威数据在服务器（联机时变化只在服务器执行）；客户端副本 clientFriendship 由服务器经包同步，供 GetChat 台词分级。
    public class FriendshipPlayer : ModPlayer
    {
        public int friendship;                     // 0-100
        public int lastDailyChatDate;              // yyyyMMdd，每日聊天防刷
        public HashSet<int> bossRewarded = new();  // 已奖励的 boss type
        public HashSet<int> biomeRewarded = new(); // 已奖励的探索区域 id（见 FriendshipSystem.Biome*）
        public int giftsToday;                     // 当日送礼次数
        public int lastGiftDate;                   // yyyyMMdd

        // 客户端副本（type 2 包同步）：仅 MultiplayerClient 端用于台词分级
        public int clientFriendship;

        public int Level => EffectiveFriendship <= 19 ? 0 : EffectiveFriendship <= 49 ? 1 : EffectiveFriendship <= 79 ? 2 : 3;
        public int EffectiveFriendship => Main.netMode == NetmodeID.MultiplayerClient ? clientFriendship : friendship;

        public override void SaveData(TagCompound tag)
        {
            tag["friendship"] = friendship;
            tag["lastDailyChatDate"] = lastDailyChatDate;
            tag["bossRewarded"] = new List<int>(bossRewarded);
            tag["biomeRewarded"] = new List<int>(biomeRewarded);
            tag["giftsToday"] = giftsToday;
            tag["lastGiftDate"] = lastGiftDate;
        }

        public override void LoadData(TagCompound tag)
        {
            friendship = tag.TryGet("friendship", out int f) ? f : 0;
            lastDailyChatDate = tag.TryGet("lastDailyChatDate", out int d) ? d : 0;
            bossRewarded = new HashSet<int>(tag.TryGet("bossRewarded", out List<int> b) ? b : new List<int>());
            biomeRewarded = new HashSet<int>(tag.TryGet("biomeRewarded", out List<int> m) ? m : new List<int>());
            giftsToday = tag.TryGet("giftsToday", out int g) ? g : 0;
            lastGiftDate = tag.TryGet("lastGiftDate", out int gd) ? gd : 0;
        }

        // 客户端进世界：向服务器请求当前好感度同步（本地副本默认 0，不请求则台词分级不准）
        public override void OnEnterWorld()
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                ChatAssistant.SendFriendshipEvent(FriendshipSystem.EventRequestSync, 0);
            }
        }

        // 探索区域检测：客户端本地 Zone 可靠；一次只检一个（按层级优先级），标记去重防重复发包。
        // 联机客户端本地先记标记防同会话每帧重复发包（服务器侧另有权威去重，冗余包无害）。
        public override void PostUpdate()
        {
            Player p = Main.LocalPlayer;
            if (p == null || !p.active) return; // 专用服务器无本地玩家

            int biome = DetectBiome(p);
            if (biome < 0) return;

            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                var fp = p.GetModPlayer<FriendshipPlayer>();
                if (fp.biomeRewarded.Contains(biome)) return;
                fp.biomeRewarded.Add(biome);
                ChatAssistant.SendFriendshipEvent(FriendshipSystem.EventBiome, biome);
            }
            else
            {
                FriendshipSystem.TryBiomeReward(p, biome);
            }
        }

        private static int DetectBiome(Player p)
        {
            if (p.ZoneSkyHeight) return FriendshipSystem.BiomeSky;
            if (p.ZoneUnderworldHeight) return FriendshipSystem.BiomeUnderworld;
            if (p.ZoneDungeon) return FriendshipSystem.BiomeDungeon;
            if (p.ZoneLihzhardTemple) return FriendshipSystem.BiomeTemple;
            if (p.ZoneJungle) return FriendshipSystem.BiomeJungle;
            if (p.ZoneSnow) return FriendshipSystem.BiomeSnow;
            if (p.ZoneDesert || p.ZoneUndergroundDesert) return FriendshipSystem.BiomeDesert;
            if (p.ZoneBeach) return FriendshipSystem.BiomeOcean;
            if (p.ZoneHallow) return FriendshipSystem.BiomeHallow;
            if (p.ZoneCorrupt || p.ZoneCrimson) return FriendshipSystem.BiomeEvil;
            return -1;
        }
    }
}
