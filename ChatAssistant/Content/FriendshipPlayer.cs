using System;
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
        public HashSet<int> localMilestones = new(); // 会话内已上报的里程碑，防每帧重复发包
        public int clientFriendship;

        // 日记客户端镜像（联机时从服务器同步；权威数据在 FriendshipWorld，见 DiarySystem）
        public bool clientDiaryUnlocked;
        public HashSet<int> clientDiaryRevealed = new();
        public HashSet<int> clientDiaryRead = new();
        public int clientDiaryLastEntry = -1;
        public Dictionary<int, float> clientDiaryScroll = new();

        public int ClientLevel => FriendshipSystem.LevelOf(clientFriendship);

        public override void OnEnterWorld()
        {
            localBiomeSent.Clear();
            localMilestones.Clear();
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

            // 探索检测
            int biome = DetectBiome(p);
            if (biome >= 0)
            {
                if (Main.netMode == NetmodeID.MultiplayerClient)
                {
                    if (!localBiomeSent.Contains(biome))
                    {
                        localBiomeSent.Add(biome);
                        ChatAssistant.SendFriendshipEvent(FriendshipSystem.EventBiome, biome);
                    }
                }
                else
                {
                    FriendshipSystem.TryBiomeReward(p, biome);
                }
            }

            // 成长里程碑检测
            CheckMilestones(p);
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

        // 成长里程碑：检测首个达成项 → 联机发包 / 单机直接触发（服务器 milestones 权威去重）
        private void CheckMilestones(Player p)
        {
            if (!AssistantNPC.IsArrivedInTown()) return; // 未到达城镇（无房）不触发里程碑
            int? id = DetectMilestone(p);
            if (id == null) return;
            localMilestones.Add(id.Value);

            if (Main.netMode == NetmodeID.MultiplayerClient)
                ChatAssistant.SendFriendshipEvent(FriendshipSystem.EventMilestone, id.Value);
            else
                FriendshipSystem.TryMilestone(p, id.Value);
        }

        // 里程碑判定表（顺序即优先级）：首次满足且未触发 → 返回该里程碑 id。加新里程碑只加一行，不再堆 if。
        private static readonly (Func<Player, bool> test, int id)[] MilestoneChecks =
        {
            (p => p.statLifeMax >= 400, FriendshipSystem.Milestone400Hp),
            (p => p.statLifeMax >= 500, FriendshipSystem.Milestone500Hp),
            (p => p.statManaMax >= 200, FriendshipSystem.Milestone200Mana),
            (p => p.wingsLogic > 0, FriendshipSystem.MilestoneWings),
            (p => HasMiscItem(p, 3), FriendshipSystem.MilestoneMount),
            (p => HasMiscItem(p, 4), FriendshipSystem.MilestoneHook),
            (p => HasMiscItem(p, 0), FriendshipSystem.MilestonePet),
            (p => p.dead, FriendshipSystem.MilestoneFirstDeath),
            (p => p.statLifeMax >= 405, FriendshipSystem.MilestoneLifeFruit),
            (p => p.inventory[50] != null && p.inventory[50].stack >= 1, FriendshipSystem.MilestonePlatinum), // 50=铂金币槽（53 是铜币槽）
            (p => HasItemType(p, ItemID.LifeCrystal), FriendshipSystem.MilestoneLifeCrystal),
            (p => HasMagicBook(p), FriendshipSystem.MilestoneMagicBook),
            (p => HasSeafood(p), FriendshipSystem.MilestoneSeafood),
            (p => p.ZoneSkyHeight, FriendshipSystem.MilestoneSpace),
            (p => HasItemType(p, ItemID.Zenith), FriendshipSystem.MilestoneZenith),
        };

        private int? DetectMilestone(Player p)
        {
            foreach (var (test, id) in MilestoneChecks)
                if (!localMilestones.Contains(id) && test(p))
                    return id;
            return null;
        }

        // 主背包是否含指定物品类型
        private static bool HasItemType(Player p, int itemType)
        {
            for (int i = 0; i < 50; i++)
                if (p.inventory[i] != null && !p.inventory[i].IsAir && p.inventory[i].type == itemType)
                    return true;
            return false;
        }

        private static readonly int[] MagicBooks =
        {
            ItemID.WaterBolt, ItemID.BookofSkulls, ItemID.CrystalStorm, ItemID.GoldenShower,
            ItemID.RazorbladeTyphoon, ItemID.LunarFlareBook, ItemID.MagnetSphere,
        };

        private static bool HasMagicBook(Player p)
        {
            for (int i = 0; i < 50; i++)
            {
                var it = p.inventory[i];
                if (it != null && !it.IsAir && Array.IndexOf(MagicBooks, it.type) >= 0)
                    return true;
            }
            return false;
        }

        private static readonly int[] Seafood =
        {
            ItemID.Shrimp, ItemID.LobsterTail,
        };

        private static bool HasSeafood(Player p)
        {
            for (int i = 0; i < 50; i++)
            {
                var it = p.inventory[i];
                if (it != null && !it.IsAir && Array.IndexOf(Seafood, it.type) >= 0)
                    return true;
            }
            return false;
        }

        // miscEquips 槽位是否有物品（0=宠物、3=坐骑、4=钩爪）
        private static bool HasMiscItem(Player p, int slot)
            => p.miscEquips[slot] != null && !p.miscEquips[slot].IsAir;

        // 首次钓到鱼（TML 本地客户端 hook）
        public override void ModifyCaughtFish(Item fish)
        {
            if (!AssistantNPC.IsArrivedInTown()) return; // 未到达城镇（无房）不触发钓鱼里程碑
            if (localMilestones.Contains(FriendshipSystem.MilestoneFish)) return;
            localMilestones.Add(FriendshipSystem.MilestoneFish);

            Player p = Main.LocalPlayer;
            if (p == null || !p.active) return;
            if (Main.netMode == NetmodeID.MultiplayerClient)
                ChatAssistant.SendFriendshipEvent(FriendshipSystem.EventMilestone, FriendshipSystem.MilestoneFish);
            else
                FriendshipSystem.TryMilestone(p, FriendshipSystem.MilestoneFish);
        }
    }
}
