using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ChatAssistant.Content
{
    // 日记逻辑：公开条件、标记已读/上次位置、按 netMode 分支读写权威/镜像状态。
    // 权威数据在 FriendshipWorld（角色×世界分桶）；联机客户端读 FriendshipPlayer 镜像。
    internal static class DiarySystem
    {
        public const byte EventOpen = 0;   // 客户端→服务器：打开日记（服务器补公开并回同步）
        public const byte EventSelect = 1; // 客户端→服务器：选中某篇（服务器标已读+上次位置并回同步）
        public const byte EventScroll = 2; // 客户端→服务器：更新某篇篇内滚动位置（entryId + fraction）

        // 当前玩家按顺序可读的篇目（未公开不返回）
        public static List<DiaryEntry> RevealedEntries(Player p)
        {
            var list = new List<DiaryEntry>();
            foreach (var e in DiaryContent.Entries)
                if (IsRevealed(p, e.Id)) list.Add(e);
            return list;
        }

        public static bool IsRevealed(Player p, int id)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
                return p.GetModPlayer<FriendshipPlayer>().clientDiaryRevealed.Contains(id);
            return ModContent.GetInstance<FriendshipWorld>().GetData(p.name).diaryRevealed.Contains(id);
        }

        public static bool IsRead(Player p, int id)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
                return p.GetModPlayer<FriendshipPlayer>().clientDiaryRead.Contains(id);
            return ModContent.GetInstance<FriendshipWorld>().GetData(p.name).diaryRead.Contains(id);
        }

        public static int LastEntry(Player p)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
                return p.GetModPlayer<FriendshipPlayer>().clientDiaryLastEntry;
            return ModContent.GetInstance<FriendshipWorld>().GetData(p.name).diaryLastEntry;
        }

        private static bool MeetsUnlock(FriendshipData data, DiaryEntry e)
        {
            if (e.Id == 0) return data.diaryUnlocked; // 海边初遇：须先经 NPC 对话打开过日记（见 RefreshReveals 的 fromNpc）
            if (e.NeedsQuestDone) return data.questCompletedEver;
            if (e.NeedsQuest) return data.questActive || data.questCompletedEver;
            return data.friendship >= e.FriendshipGate;
        }

        // 权威侧：按当前好感/委托进度补公开。fromNpc=true 时把「已通过 NPC 对话打开」持久化（海边初遇篇门槛）。
        // 老存档首次读取按已有证据补开（好感门槛 + questCompletedEver 迁移）；海边初遇只在真正经 NPC 入口打开后公开。
        public static void RefreshReveals(Player p, bool fromNpc)
        {
            var data = ModContent.GetInstance<FriendshipWorld>().GetData(p.name);
            if (fromNpc) data.diaryUnlocked = true;
            foreach (var e in DiaryContent.Entries)
                if (MeetsUnlock(data, e))
                    data.diaryRevealed.Add(e.Id);
        }

        // 权威侧：标记已读并记录上次阅读位置
        public static void MarkRead(Player p, int id)
        {
            var data = ModContent.GetInstance<FriendshipWorld>().GetData(p.name);
            if (!data.diaryRevealed.Contains(id)) return;
            data.diaryRead.Add(id);
            data.diaryLastEntry = id;
        }

        // 当前玩家是否已通过 NPC 对话打开过日记（J/日记命令重读的前提）
        public static bool IsUnlocked(Player p)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
                return p.GetModPlayer<FriendshipPlayer>().clientDiaryUnlocked;
            return ModContent.GetInstance<FriendshipWorld>().GetData(p.name).diaryUnlocked;
        }

        // 权威侧核实玩家是否确实在与有效小鲸鱼交互：
        // ① 正在对话（talkNPC 已同步/本地设置）；② 兜底：vanilla 交互范围（tileRange 矩形）内有已入住小鲸鱼。
        // 用于联机防客户端伪造来源标记，也兜底 talkNPC 同步时序（客户端先关对话再发包时仍能通过）。
        public static bool IsInteractingWithNpc(Player p)
        {
            if (p.talkNPC >= 0 && p.talkNPC < Main.npc.Length)
            {
                var talking = Main.npc[p.talkNPC];
                if (talking.active && talking.type == ModContent.NPCType<AssistantNPC>() && !talking.homeless)
                    return true;
            }

            var reach = new Rectangle(
                (int)(p.position.X + p.width / 2f - Player.tileRangeX * 16),
                (int)(p.position.Y + p.height / 2f - Player.tileRangeY * 16),
                Player.tileRangeX * 16 * 2,
                Player.tileRangeY * 16 * 2);
            for (int i = 0; i < Main.npc.Length; i++)
            {
                var npc = Main.npc[i];
                if (!npc.active || npc.type != ModContent.NPCType<AssistantNPC>() || npc.homeless) continue;
                if (reach.Intersects(new Rectangle((int)npc.position.X, (int)npc.position.Y, npc.width, npc.height)))
                    return true;
            }
            return false;
        }

        // 某篇的篇内滚动位置（0..1 比例），netMode 分支读写
        public static float GetScroll(Player p, int id)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
                return p.GetModPlayer<FriendshipPlayer>().clientDiaryScroll.TryGetValue(id, out float f) ? f : 0f;
            return ModContent.GetInstance<FriendshipWorld>().GetData(p.name).diaryScroll.TryGetValue(id, out float ff) ? ff : 0f;
        }

        public static void SetScroll(Player p, int id, float fraction)
        {
            fraction = Math.Clamp(fraction, 0f, 1f);
            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                p.GetModPlayer<FriendshipPlayer>().clientDiaryScroll[id] = fraction; // 乐观更新，服务器随后同步
                ChatAssistant.SendDiaryScroll(id, fraction);
            }
            else
            {
                ModContent.GetInstance<FriendshipWorld>().GetData(p.name).diaryScroll[id] = fraction;
            }
        }

        // 客户端镜像侧：联机收包后应用
        public static void ApplyClientMirror(Player p, bool unlocked, List<int> revealed, List<int> read, int lastEntry, Dictionary<int, float> scroll)
        {
            var mp = p.GetModPlayer<FriendshipPlayer>();
            mp.clientDiaryUnlocked = unlocked;
            mp.clientDiaryRevealed = new HashSet<int>(revealed);
            mp.clientDiaryRead = new HashSet<int>(read);
            mp.clientDiaryLastEntry = lastEntry;
            mp.clientDiaryScroll = new Dictionary<int, float>(scroll);
        }

        // 当前玩家打开 / 选中某篇（netMode 分支：联机客户端发包，其余本地直改）。fromNpc=是否经 NPC 对话入口。
        // 单机/host 在本地核实交互资格后授予；联机由服务器在 HandleDiaryEvent 里核实。
        public static void Open(Player p, bool fromNpc)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
                ChatAssistant.SendDiaryEvent(EventOpen, fromNpc ? 1 : 0);
            else
                RefreshReveals(p, fromNpc && IsInteractingWithNpc(p));
        }

        public static void Select(Player p, int id)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                var mp = p.GetModPlayer<FriendshipPlayer>();
                if (mp.clientDiaryRevealed.Contains(id))
                {
                    mp.clientDiaryRead.Add(id); // 乐观更新，服务器随后同步
                    mp.clientDiaryLastEntry = id;
                }
                ChatAssistant.SendDiaryEvent(EventSelect, id);
            }
            else
            {
                MarkRead(p, id);
            }
        }
    }
}
