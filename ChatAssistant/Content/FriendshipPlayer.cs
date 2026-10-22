using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ChatAssistant.Content
{
    // 客户端本地辅助（无存档数据；权威数据在服务器/单机的 FriendshipWorld）：
    // - localBiomeSent：会话内探索已上报标记，防每帧重复发包（服务器字典去重兜底，冗余包无害）
    // - clientFriendship：联机客户端从服务器同步的当前角色数值副本（type 2 包），供 GetChat 台词分级
    public class FriendshipPlayer : ModPlayer
    {
        public HashSet<int> localBiomeSent = new();
        public int clientFriendship;

        public int ClientLevel => clientFriendship <= 19 ? 0 : clientFriendship <= 49 ? 1 : clientFriendship <= 79 ? 2 : 3;

        public override void OnEnterWorld()
        {
            localBiomeSent.Clear();
            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                ChatAssistant.SendFriendshipEvent(FriendshipSystem.EventRequestSync, 0);
            }
        }

        // 探索区域检测：客户端本地 Zone 可靠；一次只检一个（按层级优先级）。
        public override void PostUpdate()
        {
            Player p = Main.LocalPlayer;
            if (p == null || !p.active) return; // 专用服务器无本地玩家

            int biome = DetectBiome(p);
            if (biome < 0) return;

            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                if (localBiomeSent.Contains(biome)) return;
                localBiomeSent.Add(biome);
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
