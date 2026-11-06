using System.Collections.Generic;
using System.Linq;

namespace ChatAssistant.Content
{
    // 多 wiki 路由：按「搜索词属于哪个 mod」选 wiki。
    // 检测用 Item/Npc/Boss 名字解析（精确+前缀模糊），只有解析到「唯一非原版 mod」才路由到该 mod 的 wiki；
    // 没命中/多 mod 歧义/原版 → 回退配置里的 vanilla wiki。真实 mod→wiki 地址在配置 ModWikiMap（默认空）。
    public static class WikiRouting
    {
        public static string ResolveWikiUrl(string query)
        {
            string? mod = DetectMod(query);
            if (mod == null) return ChatAssistantConfig.Get().WikiBaseUrl;
            return ChatAssistantConfig.Get().GetModWikiUrl(mod) ?? ChatAssistantConfig.Get().WikiBaseUrl;
        }

        // 检测搜索词属于哪个 mod（唯一非原版 mod 才算命中，否则 null）
        public static string? DetectMod(string query)
        {
            var mods = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            foreach (int type in ItemKnowledge.ResolveAll(query))
            {
                string? mod = ItemKnowledge.GetModName(type);
                if (mod != null) mods.Add(mod);
            }
            foreach (int type in NpcKnowledge.ResolveAll(query))
            {
                string? mod = NpcKnowledge.GetModName(type);
                if (mod != null) mods.Add(mod);
            }
            foreach (var e in BossKnowledge.ResolveBoss(query))
            {
                if (!string.IsNullOrEmpty(e.ModSource)) mods.Add(e.ModSource);
            }
            return mods.Count == 1 ? mods.First() : null;
        }
    }
}
