using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.Events;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ChatAssistant.Content
{
    // 查询层：把游戏实时状态打包成文本，喂给 LLM。
    // 只读、无副作用。参考 TerrariaLLMChat 的 GameState（思路）+ terrar.ai 的 WorldContext（扫描/距离模式，MIT）。
    public static class GameState
    {
        private const int NearbyRadius = 50; // 瓦片

        public static string BuildSummary(Player p)
        {
            var sb = new StringBuilder();
            sb.AppendLine("== 玩家 ==");
            sb.AppendLine(GetPlayerSummary(p));
            sb.AppendLine("== 世界 ==");
            sb.AppendLine(GetWorldSummary());
            sb.AppendLine("== 附近 ==");
            sb.AppendLine(GetNearbySummary(p));
            return sb.ToString();
        }

        // 物品名 + 所属 mod 标注（模组物品如「村正（CalamityMod）」，原版不加）
        private static string ItemName(Item it)
        {
            string name = it.Name;
            string? mod = ItemKnowledge.GetModName(it.type);
            return mod != null ? $"{name}（{mod}）" : name;
        }

        // NPC 名 + 所属 mod 标注
        private static string NpcName(NPC n)
        {
            string name = Lang.GetNPCNameValue(n.type);
            string? mod = NPCLoader.GetNPC(n.type)?.Mod?.Name;
            return mod != null ? $"{name}（{mod}）" : name;
        }

        // ---------- 玩家 ----------

        private static string GetPlayerSummary(Player p)
        {
            int tx = (int)(p.Center.X / 16f);
            int ty = (int)(p.Center.Y / 16f);
            return $"名字={p.name} 坐标=({tx},{ty}) 生物群系={GetBiomeName(p)}\n" +
                   $"血量={p.statLife}/{p.statLifeMax2} 魔力={p.statMana}/{p.statManaMax2} 防御={p.statDefense}\n" +
                   $"背包: {GetInventorySummary(p)}\n" +
                   $"装备: {GetArmorSummary(p)}\n" +
                   $"buff: {GetBuffSummary(p)}";
        }

        private static string GetBiomeName(Player p)
        {
            var parts = new List<string>();

            // 特殊结构
            if (p.ZoneDungeon) parts.Add("地牢");
            if (p.ZoneLihzhardTemple) parts.Add("神庙");

            // 深度层
            if (p.ZoneSkyHeight) parts.Add("太空");
            else if (p.ZoneUnderworldHeight) parts.Add("地狱");
            else if (p.ZoneRockLayerHeight) parts.Add("洞穴层");
            else if (p.ZoneDirtLayerHeight) parts.Add("地下");
            else parts.Add("地表");

            // 邪恶/神圣覆盖
            if (p.ZoneHallow) parts.Add("神圣");
            else if (p.ZoneCorrupt) parts.Add("腐化");
            else if (p.ZoneCrimson) parts.Add("猩红");

            // 基础群系
            if (p.ZoneGlowshroom) parts.Add("蘑菇地");
            else if (p.ZoneSnow) parts.Add("雪原");
            else if (p.ZoneJungle) parts.Add("丛林");
            else if (p.ZoneDesert || p.ZoneUndergroundDesert) parts.Add("沙漠");
            else if (p.ZoneBeach) parts.Add("海洋");
            else if (p.ZonePurity) parts.Add("森林");

            // 洞穴微型群系
            if (p.ZoneGranite) parts.Add("花岗岩洞");
            if (p.ZoneMarble) parts.Add("大理石洞");
            if (p.ZoneMeteor) parts.Add("陨石区");
            if (p.ZoneHive) parts.Add("蜂巢");
            if (p.ZoneGemCave) parts.Add("宝石洞");

            return parts.Count > 0 ? string.Join("", parts) : "未知";
        }

        private static string GetInventorySummary(Player p)
        {
            var items = new List<string>();
            for (int i = 0; i < 50; i++) // 主背包 0-49，跳过钱(50-53)与弹药(54-57)
            {
                var it = p.inventory[i];
                if (it == null || it.IsAir) continue;
                items.Add(it.stack > 1 ? $"{ItemName(it)}×{it.stack}" : ItemName(it));
            }
            if (items.Count == 0) return "空";
            if (items.Count > 20)
                return string.Join("、", items.Take(20)) + $" 等共{items.Count}种";
            return string.Join("、", items);
        }

        private static string GetArmorSummary(Player p)
        {
            var parts = new List<string>();
            if (p.HeldItem != null && !p.HeldItem.IsAir)
            {
                // 附伤害，给 LLM 客观强度信号（判断装备是否远超当前进度）
                parts.Add(p.HeldItem.damage > 0 ? $"手持:{ItemName(p.HeldItem)}（伤害{p.HeldItem.damage}）" : $"手持:{ItemName(p.HeldItem)}");
            }

            string[] slots = { "头", "身", "腿" };
            for (int i = 0; i < 3 && i < p.armor.Length; i++)
                if (p.armor[i] != null && !p.armor[i].IsAir)
                    parts.Add($"{slots[i]}:{ItemName(p.armor[i])}");

            var acc = new List<string>();
            for (int i = 3; i < 10 && i < p.armor.Length; i++)
                if (p.armor[i] != null && !p.armor[i].IsAir)
                    acc.Add(ItemName(p.armor[i]));
            if (acc.Count > 0) parts.Add($"饰品:{string.Join("、", acc)}");

            return parts.Count > 0 ? string.Join(" ", parts) : "无";
        }

        private static string GetBuffSummary(Player p)
        {
            var buffs = new List<string>();
            for (int i = 0; i < p.buffType.Length; i++)
            {
                if (p.buffTime[i] <= 0 || p.buffType[i] <= 0) continue;
                buffs.Add(Lang.GetBuffName(p.buffType[i]));
            }
            return buffs.Count > 0 ? string.Join("、", buffs) : "无";
        }

        // ---------- 世界 ----------

        private static string GetWorldSummary()
        {
            return $"时间={GetGameTime()} 天气={GetWeather()} 月相={GetMoonPhase()} 难度={GetDifficulty()}\n" +
                   $"已击败boss: {GetBossesDowned()}\n" +
                   $"进行中事件: {GetActiveEvents()}";
        }

        private static string GetGameTime()
        {
            // 一天 = 54000(白天) + 32400(夜晚) = 86400 tick；Terraria 的 0 点对应 4:30
            double t = Main.time;
            if (!Main.dayTime) t += 54000.0;
            double hoursF = ((t / 86400.0) * 24.0 + 4.5) % 24.0;
            int h = (int)hoursF;
            int m = (int)Math.Round((hoursF - h) * 60.0);
            if (m == 60) { m = 0; h = (h + 1) % 24; }
            return $"{h:00}:{m:00}（{(Main.dayTime ? "白天" : "夜晚")}）";
        }

        private static string GetWeather()
        {
            if (Main.raining) return "下雨";
            return "晴";
        }

        private static string GetMoonPhase()
        {
            string[] phases = { "满月", "亏凸月", "下弦月", "残月", "新月", "娥眉月", "上弦月", "盈凸月" };
            int idx = Main.moonPhase % phases.Length;
            return phases[idx];
        }

        private static string GetDifficulty()
        {
            if (Main.masterMode) return "大师";
            if (Main.expertMode) return "专家";
            if (Main.GameMode == 3) return "旅行"; // 3 = 旅行/创造模式
            return "普通";
        }

        private static string GetBossesDowned()
        {
            var downed = new List<string>();
            void Add(bool flag, string name) { if (flag) downed.Add(name); }

            Add(NPC.downedSlimeKing, "史莱姆王");
            Add(NPC.downedBoss1, "克苏鲁之眼");
            Add(NPC.downedBoss2, "世界吞噬者/克苏鲁之脑");
            Add(NPC.downedBoss3, "骷髅王");
            Add(NPC.downedQueenBee, "蜂后");
            Add(NPC.downedDeerclops, "独眼巨鹿");
            Add(NPC.downedQueenSlime, "史莱姆皇后");
            Add(NPC.downedMechBoss1, "毁灭者");
            Add(NPC.downedMechBoss2, "双子魔眼");
            Add(NPC.downedMechBoss3, "机械骷髅王");
            Add(NPC.downedPlantBoss, "世纪之花");
            Add(NPC.downedGolemBoss, "石巨人");
            Add(NPC.downedFishron, "猪龙鱼公爵");
            Add(NPC.downedEmpressOfLight, "光之女皇");
            Add(NPC.downedAncientCultist, "拜月教邪教徒");
            Add(NPC.downedMoonlord, "月亮领主");

            return downed.Count > 0 ? string.Join("、", downed) : "暂无";
        }

        private static string GetActiveEvents()
        {
            var evts = new List<string>();
            if (Main.bloodMoon) evts.Add("血月");
            if (Main.eclipse) evts.Add("日食");
            if (Main.pumpkinMoon) evts.Add("南瓜月");
            if (Main.snowMoon) evts.Add("霜月");
            if (Main.slimeRain) evts.Add("史莱姆雨");

            if (Main.invasionType != 0 && Main.invasionSize > 0)
            {
                evts.Add(Main.invasionType switch
                {
                    1 => "哥布林军队",
                    2 => "霜月军团",
                    3 => "海盗入侵",
                    4 => "火星暴乱",
                    _ => "未知入侵"
                });
            }

            if (DD2Event.Ongoing) evts.Add("撒旦军队");
            if (Sandstorm.Happening) evts.Add("沙暴");

            return evts.Count > 0 ? string.Join("、", evts) : "无";
        }

        // ---------- 附近 ----------

        private static string GetNearbySummary(Player p)
        {
            var npcs = new List<string>();
            var enemies = new List<string>();

            for (int i = 0; i < Main.maxNPCs; i++)
            {
                var n = Main.npc[i];
                if (n == null || !n.active) continue;
                if (Vector2.Distance(p.Center, n.Center) > NearbyRadius * 16f) continue;

                string name = NpcName(n);
                if (n.friendly) npcs.Add(name);
                else if (n.damage > 0) enemies.Add(name);
            }

            var items = GetNearbyItems(p);

            var sb = new StringBuilder();
            sb.Append("NPC: ").AppendLine(npcs.Count > 0 ? string.Join("、", npcs.Take(5)) : "无");
            sb.Append("怪物: ").AppendLine(enemies.Count > 0 ? string.Join("、", enemies.Take(5)) : "无");
            sb.Append("地上掉落: ").Append(items.Count > 0 ? string.Join("、", items.Take(8)) : "无");
            return sb.ToString();
        }

        private static List<string> GetNearbyItems(Player p)
        {
            var result = new List<string>();
            for (int i = 0; i < Main.maxItems; i++)
            {
                var it = Main.item[i];
                if (it == null || !it.active || it.IsAir) continue;
                if (Vector2.Distance(p.Center, it.Center) > NearbyRadius * 16f) continue;
                result.Add(it.stack > 1 ? $"{ItemName(it)}×{it.stack}" : ItemName(it));
            }
            return result;
        }
    }
}
