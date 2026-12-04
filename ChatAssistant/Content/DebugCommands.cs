using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ChatAssistant.Content
{
    // 开发者调试命令：查看/修改小鲸鱼的状态、对话历史、物品知识索引等。
    // 全部在聊天框输入，命中后不经过 LLM。命令清单见 TryHandle。
    internal static class DebugCommands
    {
        public static bool TryHandle(string text, Player player)
        {
            string[] parts = text.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return false;
            string cmd = parts[0].ToLowerInvariant();
            string arg(int i) => i < parts.Length ? parts[i] : "";

            switch (cmd)
            {
                case "/fp": return Fp(arg(1), player);
                case "/status": Status(player); return true;
                case "/hist": Hist(player); return true;
                case "/clear": Clear(); return true;
                case "/item": return Item(arg(1));
                case "/find": return Find(arg(1));
                case "/idx": Idx(); return true;
                case "/boss": return Boss(arg(1));
                case "/bossdown": BossDown(); return true;
                case "/drop": return Drop(arg(1));
                case "/npcfind": return NpcFind(arg(1));
                case "/wiki": return Wiki(arg(1));
                case "/rebuild": Rebuild(); return true;
                case "/quest": Quest(player); return true;
                case "/milestone": return Milestone(arg(1), player);
                case "/guide": Guide(player); return true;
                case "/diary": Diary(); return true;
                default: return false;
            }
        }

        private static void Echo(string msg) => Main.NewText($"[调试] {msg}", Color.Yellow);

        // /fp <数值>：加好感（正加负减）
        private static bool Fp(string arg, Player player)
        {
            if (!int.TryParse(arg, out int amount)) { Echo("用法：/fp <数值>，例如 /fp 50 或 /fp -30"); return true; }
            FriendshipSystem.DebugAddFriendship(player, amount);
            return true;
        }

        // /status：当前角色在本世界的完整状态
        private static void Status(Player player)
        {
            var data = ModContent.GetInstance<FriendshipWorld>().GetData(player.name);
            Echo($"角色「{player.name}」状态：");
            Echo($"  好感 {data.friendship}/{FriendshipSystem.Max}（{FriendshipSystem.GetLevelName(data.Level)}）");
            Echo($"  里程碑已触发 {data.milestones.Count} 个：{string.Join(",", data.milestones.OrderBy(x => x))}");
            Echo($"  boss 首杀已记录 {data.bossRewarded.Count} 个；探索区域 {data.biomeRewarded.Count} 个");
            Echo($"  委托：{(data.questActive ? FriendshipSystem.DescribeQuest(data) : "无进行中")}");
            Echo($"  今日送礼 {data.giftsToday}/{FriendshipSystem.MaxGiftsPerDay}；对话历史 {data.history.Count / 2} 轮");
        }

        // /hist：对话历史
        private static void Hist(Player player)
        {
            var data = ModContent.GetInstance<FriendshipWorld>().GetData(player.name);
            if (data.history.Count == 0) { Echo("无对话历史"); return; }
            foreach (var (role, content) in data.history)
                Echo($"[{role}] {content}");
        }

        // /clear：清空本世界所有角色的数据
        private static void Clear()
        {
            ModContent.GetInstance<FriendshipWorld>().ClearAll();
            Echo("已清空本世界所有角色的聊天记录与状态");
        }

        // /item <名字>：查询物品（名字解析 + 所属mod/效果/配方/用途）
        private static bool Item(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) { Echo("用法：/item <物品名>"); return true; }
            var types = ItemKnowledge.ResolveAll(name);
            if (types.Count == 0)
            {
                Echo($"未找到「{name}」");
                var candidates = ItemKnowledge.FindNames(name.Substring(0, 1));
                if (candidates.Count > 0) Echo($"含首字的候选：{string.Join("、", candidates)}");
                return true;
            }
            foreach (int type in types)
            {
                string mod = ItemKnowledge.GetModName(type) ?? "原版";
                Echo($"—— 类型 {type}（{mod}）——");
                string? desc = ItemKnowledge.GetDescription(type);
                if (desc != null) Echo($"效果：{desc.Replace("\n", " / ")}");
                string? recipe = ItemKnowledge.GetRecipe(type);
                if (recipe != null) Echo($"配方：{recipe.Replace("\n", "；")}");
                string? uses = ItemKnowledge.GetUses(type);
                if (uses != null) Echo($"用途：{uses}");
            }
            return true;
        }

        // /find <子串>：查找名字包含子串的物品
        private static bool Find(string sub)
        {
            if (string.IsNullOrWhiteSpace(sub)) { Echo("用法：/find <子串>"); return true; }
            var names = ItemKnowledge.FindNames(sub);
            Echo(names.Count > 0 ? $"含「{sub}」的名字（{names.Count}）：{string.Join("、", names)}" : $"没有名字含「{sub}」");
            return true;
        }

        // /idx：索引统计
        private static void Idx() => Echo(ItemKnowledge.Stats());

        // /rebuild：强制重建索引
        private static void Rebuild()
        {
            ItemKnowledge.Build();
            Echo("已重建索引：" + ItemKnowledge.Stats());
        }

        // /boss <名字>：查询单个 boss（名字解析 + boss 卡）
        private static bool Boss(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) { Echo("用法：/boss <boss名>"); return true; }
            var entries = BossKnowledge.ResolveBoss(name);
            if (entries.Count == 0) { Echo($"未找到 boss「{name}」"); return true; }
            string? card = BossKnowledge.BuildBossCard(entries);
            if (card != null) Echo(card.Replace("\n", " / "));
            return true;
        }

        // /bossdown：列已击败 boss
        private static void BossDown()
        {
            var downed = BossKnowledge.GetDownedBosses();
            Echo(downed.Count > 0 ? $"已击败 boss：{string.Join("、", downed)}" : "暂无已击败 boss");
        }

        // /drop <怪物名>：查询 NPC 掉落（名字解析 + 掉落卡）
        private static bool Drop(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) { Echo("用法：/drop <怪物名>"); return true; }
            var types = NpcKnowledge.ResolveAll(name);
            if (types.Count == 0) { Echo($"未找到怪物「{name}」"); return true; }
            string? card = NpcKnowledge.BuildDropCard(types);
            if (card != null) Echo(card.Replace("\n", " / "));
            return true;
        }

        // /npcfind <子串>：查找名字含子串的 NPC
        private static bool NpcFind(string sub)
        {
            if (string.IsNullOrWhiteSpace(sub)) { Echo("用法：/npcfind <子串>"); return true; }
            var names = NpcKnowledge.FindNames(sub);
            Echo(names.Count > 0 ? $"含「{sub}」的名字（{names.Count}）：{string.Join("、", names)}" : $"没有名字含「{sub}」");
            return true;
        }

        // /wiki <搜索词>：显示多 wiki 路由结果（检测到的 mod + 目标 URL）
        private static bool Wiki(string query)
        {
            if (string.IsNullOrWhiteSpace(query)) { Echo("用法：/wiki <搜索词>"); return true; }
            string? mod = WikiRouting.DetectMod(query);
            string url = WikiRouting.ResolveWikiUrl(query);
            Echo(mod != null ? $"「{query}」→ 检测到 mod「{mod}」" : $"「{query}」→ 未检测到唯一模组（原版/歧义）");
            Echo($"路由 URL：{url}");
            return true;
        }

        // /quest：显示当前委托
        private static void Quest(Player player)
        {
            var data = ModContent.GetInstance<FriendshipWorld>().GetData(player.name);
            Echo(data.questActive ? FriendshipSystem.DescribeQuest(data) : "无进行中委托");
        }

        // /milestone <id>：触发指定里程碑（0-16）
        private static bool Milestone(string arg, Player player)
        {
            if (!int.TryParse(arg, out int id)) { Echo("用法：/milestone <id>（0-16）"); return true; }
            FriendshipSystem.TryMilestone(player, id);
            Echo($"已尝试触发里程碑 {id}");
            return true;
        }

        // /guide：冒险指南（原 NPC 按钮功能，因按钮只有两个迁到这里）
        private static void Guide(Player player)
        {
            AssistantNPC.RequestGuide(player);
        }

        // /diary：打开/关闭日记窗口（调试用；正式入口是 NPC「日记」按钮或快捷键 J）
        private static void Diary()
        {
            DiaryUISystem.Toggle();
        }
    }
}
