using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ChatAssistant.Content
{
    // 物品知识内省模块：名字解析（别名索引）+ 配方双向索引 + tooltip 效果。
    // 惰性构建：第一次查询时才建索引，此时独立汉化包（如 CalamityCN）的中文名已生效——
    // 若在 PostSetupContent 提前建，会拿到汉化前的英文名，导致中文名查不到。
    // 数据只存内存、不进 prompt。英文名没有单独的多文化 API，故别名只收「当前语言名 + 内部名」。
    public static class ItemKnowledge
    {
        private static readonly Dictionary<string, List<int>> NameToTypes = new(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<int, string> TypeToMod = new();
        private static readonly Dictionary<int, List<Recipe>> CreateRecipes = new();
        private static readonly Dictionary<int, List<Recipe>> UseRecipes = new();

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
            CreateRecipes.Clear();
            UseRecipes.Clear();

            // 物品名 + 所属 mod
            for (int type = 0; type < ItemLoader.ItemCount; type++)
            {
                var modItem = ItemLoader.GetItem(type);
                if (modItem != null)
                {
                    TypeToMod[type] = modItem.Mod.Name;
                    AddName(modItem.Name, type); // 内部名（英文标识符，如 Murasama）
                }
                string name = Lang.GetItemNameValue(type);
                if (!string.IsNullOrWhiteSpace(name))
                    AddName(name, type); // 当前语言名（中文环境即中文名；未汉化的模组回落到英文名）
            }

            // 配方双向索引
            for (int i = 0; i < Recipe.numRecipes; i++)
            {
                var recipe = Main.recipe[i];
                if (recipe.createItem == null || recipe.createItem.type == ItemID.None) continue;

                int resultType = recipe.createItem.type;
                if (!CreateRecipes.TryGetValue(resultType, out var createList))
                    CreateRecipes[resultType] = createList = new List<Recipe>();
                createList.Add(recipe);

                foreach (var ing in recipe.requiredItem)
                {
                    int ingType = ing.type;
                    if (ingType == ItemID.None) continue;
                    if (!UseRecipes.TryGetValue(ingType, out var useList))
                        UseRecipes[ingType] = useList = new List<Recipe>();
                    useList.Add(recipe);
                }
            }

            sw.Stop();
            ModContent.GetInstance<ChatAssistant>().Logger.Info($"[ItemKnowledge] 索引构建完成：{ItemLoader.ItemCount} 物品、{Recipe.numRecipes} 配方，耗时 {sw.ElapsedMilliseconds}ms");
            ModContent.GetInstance<ChatAssistant>().Logger.Info($"[ItemKnowledge] 诊断 Zenith(4956) 当前语言名 = 「{Lang.GetItemNameValue(ItemID.Zenith)}」");
        }

        // 名字 → 类型 ID（同名冲突时追加、不覆盖，全部保留供消歧）
        private static void AddName(string name, int type)
        {
            if (!NameToTypes.TryGetValue(name, out var list))
                NameToTypes[name] = list = new List<int>();
            if (!list.Contains(type))
                list.Add(type);
        }

        // 名字 → 所有匹配的类型 ID（同名不同 mod 的物品都列出）；无匹配返回空列表。
        // 支持前缀模糊匹配：查询词以某个索引名为前缀时也命中（如玩家说「天顶剑」、游戏里叫「天顶」）。
        public static List<int> ResolveAll(string name)
        {
            EnsureBuilt();
            var result = new List<int>();
            if (string.IsNullOrWhiteSpace(name)) return result;
            string key = name.Trim();

            // 1. 精确匹配
            if (NameToTypes.TryGetValue(key, out var list))
                result.AddRange(list);

            // 2. 前缀模糊匹配：索引名是查询词的前缀
            if (result.Count == 0)
            {
                foreach (var kv in NameToTypes)
                {
                    if (kv.Key.Length >= 2 && key.StartsWith(kv.Key, StringComparison.OrdinalIgnoreCase))
                        result.AddRange(kv.Value);
                }
                if (result.Count > 0)
                    ModContent.GetInstance<ChatAssistant>().Logger.Info($"[ItemKnowledge] 前缀匹配「{key}」→ {result.Count} 个类型");
            }

            // 3. 仍未命中：记录候选，排查「名字对不上」
            if (result.Count == 0)
            {
                var candidates = NameToTypes.Keys.Where(k => k.Contains(key[0])).Take(20);
                ModContent.GetInstance<ChatAssistant>().Logger.Info($"[ItemKnowledge] 未找到「{key}」，候选：{string.Join("、", candidates)}");
            }

            return result.Distinct().ToList();
        }

        // 调试：索引统计
        public static string Stats()
        {
            EnsureBuilt();
            return $"物品 {ItemLoader.ItemCount}、配方 {Recipe.numRecipes}、名字条目 {NameToTypes.Count}";
        }

        // 调试：查找名字包含子串的条目（前 max 个）
        public static List<string> FindNames(string substring, int max = 30)
        {
            EnsureBuilt();
            return NameToTypes.Keys.Where(k => k.Contains(substring)).Take(max).ToList();
        }

        // 类型 ID → 所属 mod 名（原版返回 null）
        public static string? GetModName(int type)
        {
            EnsureBuilt();
            return TypeToMod.TryGetValue(type, out string? mod) ? mod : null;
        }

        // 类型 → 合成配方文本；无配方返回 null
        public static string? GetRecipe(int type)
        {
            EnsureBuilt();
            if (!CreateRecipes.TryGetValue(type, out var list) || list.Count == 0) return null;
            var sb = new StringBuilder();
            foreach (var r in list)
                sb.AppendLine(FormatRecipe(r));
            return sb.ToString().Trim();
        }

        // 类型 → 用途文本（能参与合成什么）；无用途返回 null
        public static string? GetUses(int type)
        {
            EnsureBuilt();
            if (!UseRecipes.TryGetValue(type, out var list) || list.Count == 0) return null;
            var names = new List<string>();
            foreach (var r in list)
            {
                string resultName = Lang.GetItemNameValue(r.createItem.type);
                if (!string.IsNullOrWhiteSpace(resultName)) names.Add(resultName);
            }
            if (names.Count == 0) return null;
            const int max = 8;
            string joined = string.Join("、", names.Take(max));
            return names.Count > max ? $"{joined} 等共 {names.Count} 种" : joined;
        }

        // 类型 → tooltip 效果原文；取不到返回 null
        public static string? GetDescription(int type)
        {
            EnsureBuilt();
            try
            {
                var tooltip = Lang.GetTooltip(type);
                if (tooltip == null || tooltip.Lines <= 0) return null;
                var sb = new StringBuilder();
                for (int i = 0; i < tooltip.Lines; i++)
                {
                    string line = tooltip.GetLine(i);
                    if (!string.IsNullOrWhiteSpace(line)) sb.AppendLine(line);
                }
                string text = sb.ToString().Trim();
                return text.Length > 0 ? text : null;
            }
            catch
            {
                return null;
            }
        }

        // 单条配方渲染：材料×数量 + 工作站 → 产物×数量（个数始终显示）
        private static string FormatRecipe(Recipe r)
        {
            var materials = new List<string>();
            foreach (var ing in r.requiredItem)
            {
                if (ing == null || ing.type == ItemID.None) continue;
                materials.Add($"{ing.Name}×{ing.stack}");
            }
            foreach (int groupId in r.acceptedGroups)
            {
                if (RecipeGroup.recipeGroups.TryGetValue(groupId, out var group))
                    materials.Add(group.GetText());
            }
            string materialText = materials.Count > 0 ? string.Join(" + ", materials) : "（无材料）";

            var stations = new List<string>();
            foreach (int tileId in r.requiredTile)
            {
                string tileName = Lang.GetMapObjectName(tileId);
                if (!string.IsNullOrWhiteSpace(tileName)) stations.Add(tileName);
            }
            string stationText = stations.Count > 0 ? $" @ {string.Join("/", stations)}" : "";

            return $"{materialText}{stationText} → {r.createItem.Name}×{r.createItem.stack}";
        }
    }
}
