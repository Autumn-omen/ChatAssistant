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

        public int ClientLevel => clientFriendship < 75 ? 0 : clientFriendship < 150 ? 1 : clientFriendship < 225 ? 2 : 3;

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
            int? id = DetectMilestone(p);
            if (id == null) return;
            localMilestones.Add(id.Value);

            if (Main.netMode == NetmodeID.MultiplayerClient)
                ChatAssistant.SendFriendshipEvent(FriendshipSystem.EventMilestone, id.Value);
            else
                FriendshipSystem.TryMilestone(p, id.Value);
        }

        private int? DetectMilestone(Player p)
        {
            var done = localMilestones;
            if (p.statLifeMax >= 400 && !done.Contains(FriendshipSystem.Milestone400Hp)) return FriendshipSystem.Milestone400Hp;
            if (p.statLifeMax >= 500 && !done.Contains(FriendshipSystem.Milestone500Hp)) return FriendshipSystem.Milestone500Hp;
            if (p.statManaMax >= 200 && !done.Contains(FriendshipSystem.Milestone200Mana)) return FriendshipSystem.Milestone200Mana;
            if (p.wingsLogic > 0 && !done.Contains(FriendshipSystem.MilestoneWings)) return FriendshipSystem.MilestoneWings;
            if (HasMiscItem(p, 3) && !done.Contains(FriendshipSystem.MilestoneMount)) return FriendshipSystem.MilestoneMount;
            if (HasMiscItem(p, 4) && !done.Contains(FriendshipSystem.MilestoneHook)) return FriendshipSystem.MilestoneHook;
            if (HasMiscItem(p, 0) && !done.Contains(FriendshipSystem.MilestonePet)) return FriendshipSystem.MilestonePet;
            if (p.dead && !done.Contains(FriendshipSystem.MilestoneFirstDeath)) return FriendshipSystem.MilestoneFirstDeath;
            if (p.statLifeMax >= 405 && !done.Contains(FriendshipSystem.MilestoneLifeFruit)) return FriendshipSystem.MilestoneLifeFruit;
            if (p.inventory[53] != null && p.inventory[53].stack >= 1 && !done.Contains(FriendshipSystem.MilestonePlatinum)) return FriendshipSystem.MilestonePlatinum;
            if (HasItemType(p, ItemID.LifeCrystal) && !done.Contains(FriendshipSystem.MilestoneLifeCrystal)) return FriendshipSystem.MilestoneLifeCrystal;
            if (HasMagicBook(p) && !done.Contains(FriendshipSystem.MilestoneMagicBook)) return FriendshipSystem.MilestoneMagicBook;
            if (HasSeafood(p) && !done.Contains(FriendshipSystem.MilestoneSeafood)) return FriendshipSystem.MilestoneSeafood;
            if (p.ZoneSkyHeight && !done.Contains(FriendshipSystem.MilestoneSpace)) return FriendshipSystem.MilestoneSpace;
            if (HasItemType(p, ItemID.Zenith) && !done.Contains(FriendshipSystem.MilestoneZenith)) return FriendshipSystem.MilestoneZenith;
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
