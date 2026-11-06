using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI.Chat;

namespace ChatAssistant.Content
{
    // Boss 知识内省：数据来源抽象 + boss 名索引 + boss 卡渲染。
    // 来源 IBossSource 两实现：NativeBossSource（原版硬编码 downed，兜底）+ BossChecklistSource（软依赖增强）。
    // 特性探测 TryGetMod 只做一次（BossKnowledgeSystem.PostAddRecipes 调 Initialize）。
    // 名字索引惰性构建（首次查询）：届时独立汉化包已生效，displayName.Value 才取到中文；
    // Downed 是 Func<bool>，每次查询读实时世界状态，不缓存。
    // 数据只存内存、不进 prompt。

    // 单个 boss 条目：无论来源，统一归一成此结构（native 来源掉落/进度/召唤为空）。
    public sealed class BossEntry
    {
        public string Key = "";                 // 内部标识名（英文 key）
        public string ModSource = "";           // 所属 mod 名；原版为空
        public string Name = "";                // 硬编码中文名（native 用）
        public LocalizedText? DisplayName;      // BC 惰性显示名
        public float Progression;
        public Func<bool> Downed = () => false;
        public bool IsBoss = true;
        public bool IsMiniboss;
        public bool IsEvent;
        public Func<LocalizedText>? SpawnInfo;  // BC 惰性召唤条件
        public int TreasureBag;
        public int Relic;
        public List<DropRateInfo> DropRateInfo = new();
        public List<int> Loot = new();

        // 显示名：BC 惰性取 LocalizedText.Value，否则硬编码名；统一去聊天颜色标签
        public string GetName()
        {
            string raw = DisplayName?.Value ?? Name;
            return string.IsNullOrWhiteSpace(raw) ? Key : BossKnowledge.StripTags(raw);
        }
    }

    // 数据来源接口：每能力一个来源，原生兜底 + 三方增强，不撒 if(装了XX)
    public interface IBossSource
    {
        IReadOnlyList<BossEntry> GetBosses();
    }

    // 兜底来源：原版 16 个 boss 的 downed（与旧 GameState.GetBossesDowned 一致）
    internal sealed class NativeBossSource : IBossSource
    {
        private static BossEntry E(string key, string name, Func<bool> downed) =>
            new() { Key = key, Name = name, Downed = downed };

        private static readonly IReadOnlyList<BossEntry> Entries = new List<BossEntry>
        {
            E("KingSlime", "史莱姆王", () => NPC.downedSlimeKing),
            E("EyeofCthulhu", "克苏鲁之眼", () => NPC.downedBoss1),
            E("EaterofWorldsOrBrain", "世界吞噬者/克苏鲁之脑", () => NPC.downedBoss2),
            E("Skeletron", "骷髅王", () => NPC.downedBoss3),
            E("QueenBee", "蜂后", () => NPC.downedQueenBee),
            E("Deerclops", "独眼巨鹿", () => NPC.downedDeerclops),
            E("QueenSlime", "史莱姆皇后", () => NPC.downedQueenSlime),
            E("TheDestroyer", "毁灭者", () => NPC.downedMechBoss1),
            E("TheTwins", "双子魔眼", () => NPC.downedMechBoss2),
            E("SkeletronPrime", "机械骷髅王", () => NPC.downedMechBoss3),
            E("Plantera", "世纪之花", () => NPC.downedPlantBoss),
            E("Golem", "石巨人", () => NPC.downedGolemBoss),
            E("DukeFishron", "猪龙鱼公爵", () => NPC.downedFishron),
            E("EmpressOfLight", "光之女皇", () => NPC.downedEmpressOfLight),
            E("LunaticCultist", "拜月教邪教徒", () => NPC.downedAncientCultist),
            E("MoonLord", "月亮领主", () => NPC.downedMoonlord),
        };

        public IReadOnlyList<BossEntry> GetBosses() => Entries;
    }

    // 三方增强来源：Boss Checklist 软依赖（TryGetMod + Call，只做一次）
    internal sealed class BossChecklistSource : IBossSource
    {
        private static readonly Version ApiVersion = new(1, 6);
        private readonly List<BossEntry> _entries = new();

        public bool Available { get; }

        public BossChecklistSource()
        {
            if (!ModLoader.TryGetMod("BossChecklist", out Mod bc) || bc.Version < ApiVersion)
                return;

            object? resp = bc.Call("GetBossInfoDictionary", ModContent.GetInstance<ChatAssistant>(), ApiVersion.ToString());
            if (resp is not Dictionary<string, Dictionary<string, object>> dict)
                return;

            foreach (var (key, inner) in dict)
            {
                _entries.Add(new BossEntry
                {
                    Key = GetString(inner, "key") ?? key,
                    ModSource = GetString(inner, "modSource") ?? "",
                    DisplayName = Get<LocalizedText>(inner, "displayName"),
                    Progression = GetFloat(inner, "progression"),
                    Downed = Get<Func<bool>>(inner, "downed") ?? (() => false),
                    IsBoss = GetBool(inner, "isBoss"),
                    IsMiniboss = GetBool(inner, "isMiniboss"),
                    IsEvent = GetBool(inner, "isEvent"),
                    SpawnInfo = Get<Func<LocalizedText>>(inner, "spawnInfo"),
                    TreasureBag = GetInt(inner, "treasureBag"),
                    Relic = GetInt(inner, "relic"),
                    DropRateInfo = Get<List<DropRateInfo>>(inner, "dropRateInfo") ?? new(),
                    Loot = Get<List<int>>(inner, "loot") ?? new(),
                });
            }
            Available = _entries.Count > 0;
        }

        public IReadOnlyList<BossEntry> GetBosses() => _entries;

        private static T? Get<T>(Dictionary<string, object> d, string key) where T : class =>
            d.TryGetValue(key, out var v) && v is T t ? t : null;

        private static string? GetString(Dictionary<string, object> d, string key) =>
            d.TryGetValue(key, out var v) && v is string s ? s : null;

        private static float GetFloat(Dictionary<string, object> d, string key) =>
            d.TryGetValue(key, out var v) ? Convert.ToSingle(v) : 0f;

        private static bool GetBool(Dictionary<string, object> d, string key) =>
            d.TryGetValue(key, out var v) ? Convert.ToBoolean(v) : false;

        private static int GetInt(Dictionary<string, object> d, string key) =>
            d.TryGetValue(key, out var v) ? Convert.ToInt32(v) : 0;
    }

    // 对外门面：来源选定一次 + 名字索引（惰性）+ boss 卡渲染 + 已击败列表。
    public static class BossKnowledge
    {
        private static IBossSource _source = new NativeBossSource();
        private static bool _initialized;
        private static readonly Dictionary<string, List<BossEntry>> NameIndex = new(StringComparer.OrdinalIgnoreCase);
        private static bool _indexBuilt;
        private static readonly object Lock = new();

        // 在 PostAddRecipes 调用（主线程）：特性探测一次，选定来源
        public static void Initialize()
        {
            lock (Lock)
            {
                if (_initialized) return;
                _initialized = true;
                var bc = new BossChecklistSource();
                _source = bc.Available ? bc : new NativeBossSource();
                ModContent.GetInstance<ChatAssistant>().Logger.Info(
                    $"[BossKnowledge] 来源={_source.GetType().Name}，boss 数={_source.GetBosses().Count}");
            }
        }

        private static void EnsureIndex()
        {
            if (_indexBuilt) return;
            lock (Lock)
            {
                if (_indexBuilt) return;
                NameIndex.Clear();
                foreach (var e in _source.GetBosses())
                {
                    AddAlias(e.GetName(), e);
                    if (!string.IsNullOrWhiteSpace(e.Key) &&
                        !string.Equals(e.Key, e.GetName(), StringComparison.OrdinalIgnoreCase))
                        AddAlias(e.Key, e);
                }
                _indexBuilt = true;
            }
        }

        private static void AddAlias(string alias, BossEntry entry)
        {
            if (string.IsNullOrWhiteSpace(alias)) return;
            if (!NameIndex.TryGetValue(alias, out var list))
                NameIndex[alias] = list = new List<BossEntry>();
            if (!list.Contains(entry))
                list.Add(entry);
        }

        // 已击败 boss 名列表（只列 isBoss，跳过小boss/事件）
        public static IReadOnlyList<string> GetDownedBosses()
        {
            EnsureIndex();
            var names = new List<string>();
            foreach (var e in _source.GetBosses())
            {
                if (!e.IsBoss) continue;
                bool downed = TryDowned(e);
                if (downed) names.Add(e.GetName());
            }
            return names;
        }

        // 名字 → boss 条目（精确 + 前缀模糊，复用 ItemKnowledge 的匹配策略）
        public static List<BossEntry> ResolveBoss(string name)
        {
            EnsureIndex();
            var result = new List<BossEntry>();
            if (string.IsNullOrWhiteSpace(name)) return result;
            string key = name.Trim();

            if (NameIndex.TryGetValue(key, out var list))
                result.AddRange(list);

            if (result.Count == 0)
            {
                foreach (var kv in NameIndex)
                {
                    if (kv.Key.Length >= 2 && key.StartsWith(kv.Key, StringComparison.OrdinalIgnoreCase))
                        result.AddRange(kv.Value);
                }
                if (result.Count > 0)
                    ModContent.GetInstance<ChatAssistant>().Logger.Info($"[BossKnowledge] 前缀匹配「{key}」→ {result.Count} 条");
            }

            if (result.Count == 0)
            {
                var candidates = NameIndex.Keys.Where(k => key.Length > 0 && k.Contains(key[0])).Take(20);
                ModContent.GetInstance<ChatAssistant>().Logger.Info($"[BossKnowledge] 未找到「{key}」，候选：{string.Join("、", candidates)}");
            }

            return result.Distinct().ToList();
        }

        // boss 卡文本：同名多条目逐一列出供消歧
        public static string? BuildBossCard(List<BossEntry> entries)
        {
            if (entries.Count == 0) return null;
            var sb = new StringBuilder();
            if (entries.Count > 1)
                sb.AppendLine($"（注意：游戏里有 {entries.Count} 个同名 boss，分属不同模组，按玩家问的对应模组回答；分不清就问玩家是哪个 mod 的）");

            const int max = 6;
            int count = Math.Min(entries.Count, max);
            for (int i = 0; i < count; i++)
            {
                var e = entries[i];
                if (entries.Count > 1) sb.AppendLine($"【{i + 1}】");

                string type = e.IsEvent ? "事件" : e.IsMiniboss ? "小boss" : "boss";
                string mod = string.IsNullOrEmpty(e.ModSource) ? "原版" : e.ModSource;
                sb.AppendLine($"名字：{e.GetName()}（{mod}，{type}）");
                sb.AppendLine($"已击败：{(TryDowned(e) ? "是" : "否")}");
                if (e.Progression > 0) sb.AppendLine($"进度层级：{e.Progression:F1}");

                string? drops = RenderDrops(e);
                if (drops != null) sb.AppendLine("掉落：\n" + drops);

                if (e.TreasureBag > 0)
                {
                    string bagName = Lang.GetItemNameValue(e.TreasureBag);
                    if (!string.IsNullOrWhiteSpace(bagName)) sb.AppendLine($"宝藏袋：{bagName}");
                }
                if (e.Relic > 0)
                {
                    string relicName = Lang.GetItemNameValue(e.Relic);
                    if (!string.IsNullOrWhiteSpace(relicName)) sb.AppendLine($"圣物：{relicName}");
                }

                string? spawn = null;
                try { spawn = e.SpawnInfo?.Invoke()?.Value; } catch { spawn = null; }
                if (!string.IsNullOrWhiteSpace(spawn))
                    sb.AppendLine($"召唤条件：{StripTags(spawn)}");
            }
            if (entries.Count > max)
                sb.AppendLine($"（还有 {entries.Count - max} 个同名 boss 未列出）");

            return sb.ToString().Trim();
        }

        // 掉落渲染：优先 dropRateInfo（带掉率/条件），否则 loot 只列名
        private static string? RenderDrops(BossEntry e)
        {
            var lines = new List<string>();
            if (e.DropRateInfo is { Count: > 0 })
            {
                foreach (var drop in e.DropRateInfo)
                {
                    if (drop.itemId <= 0 || drop.itemId == e.TreasureBag) continue;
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
            }
            else if (e.Loot is { Count: > 0 })
            {
                foreach (int itemId in e.Loot)
                {
                    if (itemId <= 0 || itemId == e.TreasureBag) continue;
                    string itemName = Lang.GetItemNameValue(itemId);
                    if (!string.IsNullOrWhiteSpace(itemName)) lines.Add(itemName);
                }
            }
            if (lines.Count == 0) return null;

            const int maxDrops = 30;
            string joined = string.Join("\n", lines.Take(maxDrops));
            return lines.Count > maxDrops ? joined + $"\n（还有 {lines.Count - maxDrops} 种掉落未列出）" : joined;
        }

        private static bool TryDowned(BossEntry e)
        {
            try { return e.Downed(); } catch { return false; }
        }

        private static string SafeConditionDesc(IItemDropRuleCondition cond)
        {
            try { return cond.GetConditionDescription() ?? ""; } catch { return ""; }
        }

        // 去除聊天颜色/格式标签（[c/xxx:...] 等），与 BossChecklist.RemoveChatTags 同法
        internal static string StripTags(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            try
            {
                return string.Concat(ChatManager.ParseMessage(text, Color.White)
                    .Where(x => x.GetType() == typeof(TextSnippet))
                    .Select(x => x.Text));
            }
            catch
            {
                return text;
            }
        }

        public static string Stats()
        {
            EnsureIndex();
            return $"来源={_source.GetType().Name}，boss {_source.GetBosses().Count}、名字条目 {NameIndex.Count}";
        }
    }
}
