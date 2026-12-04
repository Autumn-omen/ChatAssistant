using System;
using System.Collections.Generic;
using Terraria.ModLoader.IO;

namespace ChatAssistant.Content
{
    // 一个角色在一个世界里的数据（世界存档按角色名分桶，见 FriendshipWorld）：
    // 好感度 + 防刷标记 + 会话历史 + 白米饭委托进度。
    public class FriendshipData : TagSerializable
    {
        public static readonly Func<TagCompound, FriendshipData> DESERIALIZER = Load;

        public int friendship;                     // 0-300
        public int lastDailyChatDate;              // 上次每日聊天奖励的游戏日（worldDay）
        public HashSet<int> bossRewarded = new();  // 已奖励的 boss type
        public HashSet<int> biomeRewarded = new(); // 已奖励的探索区域 id
        public int giftsToday;                     // 当日送礼次数
        public int lastGiftDate;                   // 上次送礼的游戏日（worldDay）
        public List<(string role, string content)> history = new(); // 最近 10 轮对话
        public int questNextDay;                   // 下次委托出现的游戏日（worldDay 值）
        public bool questActive;                   // 当前是否有进行中委托
        public int questType;                      // 委托类型：0=高级食物，1=任意食物
        public int questTarget;                    // 委托目标数量
        public int questProgress;                  // 已交付数量
        public bool questCompletedEver;            // 是否曾完成过白米饭委托（日记「委托完成」篇门槛）
        public HashSet<int> milestones = new();    // 已触发的成长里程碑 id
        public bool diaryUnlocked;                 // 是否已通过 NPC 对话打开过日记（海边初遇篇门槛；J/日记命令重读的前提）
        public HashSet<int> diaryRevealed = new(); // 日记已公开篇目 id（一经公开不再收回）
        public HashSet<int> diaryRead = new();     // 日记已读篇目 id
        public int diaryLastEntry = -1;            // 上次阅读篇目 id（-1 = 尚未读过）
        public Dictionary<int, float> diaryScroll = new(); // 各篇篇内滚动位置（0..1 比例）

        public int Level => FriendshipSystem.LevelOf(friendship); // 四档均分 0-300

        private List<TagCompound> SerializeScroll()
        {
            var list = new List<TagCompound>();
            foreach (var (id, fraction) in diaryScroll)
                list.Add(new TagCompound { ["id"] = id, ["f"] = fraction });
            return list;
        }

        private static Dictionary<int, float> LoadScroll(TagCompound tag, bool unlocked, HashSet<int> revealed)
        {
            var dict = new Dictionary<int, float>();
            if (tag.TryGet("diaryScroll", out List<TagCompound> list))
                foreach (var t in list)
                {
                    int id = t.GetInt("id");
                    float f = t.GetFloat("f");
                    // 与 SetScroll 同一套规则：已解锁 + 编号有效 + 已公开 + 比例有限且在 [0,1]，否则过滤
                    if (!unlocked) continue;
                    if (id < 0 || id >= DiaryContent.Entries.Length) continue;
                    if (!revealed.Contains(id)) continue;
                    if (!float.IsFinite(f) || f < 0f || f > 1f) continue;
                    dict[id] = f;
                }
            return dict;
        }

        public TagCompound SerializeData()
        {
            var hist = new List<TagCompound>();
            foreach (var (role, content) in history)
                hist.Add(new TagCompound { ["r"] = role, ["c"] = content });

            return new TagCompound
            {
                ["friendship"] = friendship,
                ["lastDailyChatDate"] = lastDailyChatDate,
                ["bossRewarded"] = new List<int>(bossRewarded),
                ["biomeRewarded"] = new List<int>(biomeRewarded),
                ["giftsToday"] = giftsToday,
                ["lastGiftDate"] = lastGiftDate,
                ["history"] = hist,
                ["questNextDay"] = questNextDay,
                ["questActive"] = questActive,
                ["questType"] = questType,
                ["questTarget"] = questTarget,
                ["questProgress"] = questProgress,
                ["questCompletedEver"] = questCompletedEver,
                ["milestones"] = new List<int>(milestones),
                ["diaryUnlocked"] = diaryUnlocked,
                ["diaryRevealed"] = new List<int>(diaryRevealed),
                ["diaryRead"] = new List<int>(diaryRead),
                ["diaryLastEntry"] = diaryLastEntry,
                ["diaryScroll"] = SerializeScroll(),
            };
        }

        public static FriendshipData Load(TagCompound tag)
        {
            var d = new FriendshipData();
            d.friendship = tag.TryGet("friendship", out int f) ? f : 0;
            d.lastDailyChatDate = tag.TryGet("lastDailyChatDate", out int dc) ? dc : 0;
            d.bossRewarded = new HashSet<int>(tag.TryGet("bossRewarded", out List<int> b) ? b : new List<int>());
            d.biomeRewarded = new HashSet<int>(tag.TryGet("biomeRewarded", out List<int> m) ? m : new List<int>());
            d.giftsToday = tag.TryGet("giftsToday", out int g) ? g : 0;
            d.lastGiftDate = tag.TryGet("lastGiftDate", out int gd) ? gd : 0;
            d.questNextDay = tag.TryGet("questNextDay", out int qnd) ? qnd : 0;
            d.questActive = tag.TryGet("questActive", out bool qa) ? qa : false;
            d.questType = tag.TryGet("questType", out int qt) ? qt : 0;
            d.questTarget = tag.TryGet("questTarget", out int qtarget) ? qtarget : 0;
            d.questProgress = tag.TryGet("questProgress", out int qp) ? qp : 0;
            // 旧档迁移：questCompletedEver 是 1.0.2 新增字段。老档无此键时，用「完成分支才会写正的 questNextDay」补开——
            // questNextDay 只在 TryGift 完成分支写入 worldDay+rand(4,8)（恒 >0），故 >0 即证明至少完成过一次委托。
            if (tag.TryGet("questCompletedEver", out bool qce))
                d.questCompletedEver = qce;
            else
                d.questCompletedEver = d.questNextDay > 0;
            d.milestones = new HashSet<int>(tag.TryGet("milestones", out List<int> ms) ? ms : new List<int>());
            d.diaryUnlocked = tag.TryGet("diaryUnlocked", out bool du) ? du : false;
            d.diaryRevealed = new HashSet<int>(tag.TryGet("diaryRevealed", out List<int> dr) ? dr : new List<int>());
            d.diaryRead = new HashSet<int>(tag.TryGet("diaryRead", out List<int> dd) ? dd : new List<int>());
            d.diaryLastEntry = tag.TryGet("diaryLastEntry", out int dle) ? dle : -1;
            // 先载入解锁状态与已公开篇目，再据此校验书签（同一套规则）
            d.diaryScroll = LoadScroll(tag, d.diaryUnlocked, d.diaryRevealed);
            if (tag.TryGet("history", out List<TagCompound> hist))
                foreach (var t in hist)
                    d.history.Add((t.GetString("r"), t.GetString("c")));
            return d;
        }
    }
}
