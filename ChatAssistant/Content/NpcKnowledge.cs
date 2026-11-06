using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace ChatAssistant.Content
{
    // NPC 知识内省：NPC 名索引（惰性构建）+ 掉落内省（ItemDropsDB，boss 宝藏袋展开）。
    // 掉落是唯一掉落渲染处——[BOSS:] 的掉落段已删，所有「掉什么」统一走这里（boss 与普通怪通吃）。
    public static class NpcKnowledge
    {
        private static readonly Dictionary<string, List<int>> NameToTypes = new(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<int, string> TypeToMod = new();
        private static bool _built;
        private static readonly object BuildLock = new();

        private static void EnsureBuilt()
        {
            if (_built) return;
            lock (BuildLock)
            {
                if (_built) return;
                Build();
                _built = true;
            }
        }

        public static void Build()
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            NameToTypes.Clear();
            TypeToMod.Clear();

            // 名字 + 所属 mod（独立汉化包在 PostSetupContent 后才生效，故惰性构建，首次查询时中文名已就位）
            for (int type = 0; type < NPCLoader.NPCCount; type++)
            {
                var modNpc = NPCLoader.GetNPC(type);
                if (modNpc != null)
                {
                    TypeToMod[type] = modNpc.Mod.Name;
                    AddName(modNpc.Name, type); // 内部名（英文标识符）
                }
                string name = Lang.GetNPCNameValue(type);
                if (!string.IsNullOrWhiteSpace(name))
                    AddName(name, type); // 当前语言名
            }

            sw.Stop();
            ModContent.GetInstance<ChatAssistant>().Logger.Info($"[NpcKnowledge] 索引构建完成：{NPCLoader.NPCCount} NPC、名字条目 {NameToTypes.Count}，耗时 {sw.ElapsedMilliseconds}ms");
        }

        private static void AddName(string name, int type)
        {
            if (string.IsNullOrWhiteSpace(name)) return;
            if (!NameToTypes.TryGetValue(name, out var list))
                NameToTypes[name] = list = new List<int>();
            if (!list.Contains(type))
                list.Add(type);
        }

        // 名字 → 类型 ID（精确 + 前缀模糊，复用 ItemKnowledge 的匹配策略）
        public static List<int> ResolveAll(string name)
        {
            EnsureBuilt();
            var result = new List<int>();
            if (string.IsNullOrWhiteSpace(name)) return result;
            string key = name.Trim();

            if (NameToTypes.TryGetValue(key, out var list))
                result.AddRange(list);

            if (result.Count == 0)
            {
                foreach (var kv in NameToTypes)
                {
                    if (kv.Key.Length >= 2 && key.StartsWith(kv.Key, StringComparison.OrdinalIgnoreCase))
                        result.AddRange(kv.Value);
                }
                if (result.Count > 0)
                    ModContent.GetInstance<ChatAssistant>().Logger.Info($"[NpcKnowledge] 前缀匹配「{key}」→ {result.Count} 个类型");
            }

            if (result.Count == 0)
            {
                var candidates = NameToTypes.Keys.Where(k => key.Length > 0 && k.Contains(key[0])).Take(20);
                ModContent.GetInstance<ChatAssistant>().Logger.Info($"[NpcKnowledge] 未找到「{key}」，候选：{string.Join("、", candidates)}");
            }

            return result.Distinct().ToList();
        }

        // 类型 ID → 所属 mod 名（原版返回 null）
        public static string? GetModName(int type)
        {
            EnsureBuilt();
            return TypeToMod.TryGetValue(type, out string? mod) ? mod : null;
        }

        // 调试：查找名字含子串的条目
        public static List<string> FindNames(string substring, int max = 30)
        {
            EnsureBuilt();
            return NameToTypes.Keys.Where(k => k.Contains(substring)).Take(max).ToList();
        }

        public static string Stats()
        {
            EnsureBuilt();
            return $"NPC {NPCLoader.NPCCount}、名字条目 {NameToTypes.Count}";
        }

        // ---------- 掉落内省 ----------

        // 取 NPC 掉落：直接掉落 + boss 宝藏袋内容展开（袋本身是直接掉落，内容从袋的掉落表取）
        public static List<DropRateInfo> GetDrops(int npcId)
        {
            var drops = new List<DropRateInfo>();
            try
            {
                foreach (var rule in Main.ItemDropsDB.GetRulesForNPCID(npcId, false))
                    rule.ReportDroprates(drops, new DropRateInfoChainFeed(1f));

                var bagIds = drops
                    .Where(d => d.itemId > 0 && IsBossBag(d.itemId))
                    .Select(d => d.itemId)
                    .Distinct()
                    .ToList();
                foreach (int bagId in bagIds)
                {
                    foreach (var rule in Main.ItemDropsDB.GetRulesForItemID(bagId))
                        rule.ReportDroprates(drops, new DropRateInfoChainFeed(1f));
                }
            }
            catch (Exception ex)
            {
                ModContent.GetInstance<ChatAssistant>().Logger.Warn($"[NpcKnowledge] 取 NPC {npcId} 掉落失败：{ex.Message}");
            }
            return drops;
        }

        // 掉落卡：同名多 NPC 逐一列出供消歧
        public static string? BuildDropCard(List<int> types)
        {
            if (types.Count == 0) return null;
            var sb = new StringBuilder();
            if (types.Count > 1)
                sb.AppendLine($"（注意：游戏里有 {types.Count} 个同名 NPC，分属不同模组，按玩家问的对应模组回答；分不清就问玩家是哪个 mod 的）");

            const int max = 6;
            int count = Math.Min(types.Count, max);
            for (int i = 0; i < count; i++)
            {
                int type = types[i];
                if (types.Count > 1) sb.AppendLine($"【{i + 1}】");
                string name = Lang.GetNPCNameValue(type);
                string? mod = GetModName(type);
                sb.AppendLine($"名字：{name}（{mod ?? "原版"}）");

                string? drops = RenderDrops(GetDrops(type));
                sb.AppendLine(drops != null ? "掉落：\n" + drops : "掉落：无掉落记录");
            }
            if (types.Count > max)
                sb.AppendLine($"（还有 {types.Count - max} 个同名 NPC 未列出）");

            return sb.ToString().Trim();
        }

        // 掉落渲染：物品名 ×堆叠（掉率%，条件）；跳过宝藏袋本身与硬币（袋内容已展开）
        private static string? RenderDrops(List<DropRateInfo> drops)
        {
            var lines = new List<string>();
            foreach (var drop in drops)
            {
                if (drop.itemId <= 0 || IsBossBag(drop.itemId) || IsCommonCoin(drop.itemId)) continue;
                string itemName = Lang.GetItemNameValue(drop.itemId);
                if (string.IsNullOrWhiteSpace(itemName)) continue;

                string stack = drop.stackMin <= 1 && drop.stackMax <= 1
                    ? ""
                    : drop.stackMin == drop.stackMax ? $"×{drop.stackMin}" : $"×{drop.stackMin}~{drop.stackMax}";
                string cond = drop.conditions is { Count: > 0 }
                    ? "，" + string.Join("、", drop.conditions.Where(c => c != null).Select(c => SafeConditionDesc(c!)))
                    : "";
                lines.Add($"{itemName}{stack}（{drop.dropRate * 100:0.##}%{cond}）");
            }
            if (lines.Count == 0) return null;

            const int maxDrops = 30;
            string joined = string.Join("\n", lines.Take(maxDrops));
            return lines.Count > maxDrops ? joined + $"\n（还有 {lines.Count - maxDrops} 种掉落未列出）" : joined;
        }

        private static bool IsBossBag(int itemId) =>
            itemId >= 0 && itemId < ItemID.Sets.BossBag.Length && ItemID.Sets.BossBag[itemId];

        private static bool IsCommonCoin(int itemId) =>
            itemId >= 0 && itemId < ItemID.Sets.CommonCoin.Length && ItemID.Sets.CommonCoin[itemId];

        private static string SafeConditionDesc(IItemDropRuleCondition cond)
        {
            try { return cond.GetConditionDescription() ?? ""; } catch { return ""; }
        }
    }
}
