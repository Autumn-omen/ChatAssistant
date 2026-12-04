using System.Collections.Generic;
using System.IO;
using ChatAssistant.Content;
using Terraria;
using Terraria.ModLoader;

namespace ChatAssistant
{
    public class ChatAssistant : Mod
    {
        internal static DeepSeekClient? Client { get; private set; }
        internal static WikiClient? Wiki { get; private set; }
        internal static ModKeybind? OpenDiaryKey { get; private set; }

        // 包类型：0=提问（客户端→服务器），1=回复（服务器→提问者），2=好感同步（服务器→客户端），3=好感事件（客户端→服务器）
        // 4=日记同步（服务器→客户端），5=日记事件（客户端→服务器）
        private const byte PacketQuestion = 0;
        private const byte PacketReply = 1;
        private const byte PacketFriendshipSync = 2;
        private const byte PacketFriendshipEvent = 3;
        private const byte PacketDiarySync = 4;
        private const byte PacketDiaryEvent = 5;

        public override void Load()
        {
            OpenDiaryKey = KeybindLoader.RegisterKeybind(this, "OpenDiary", "J");
            Client = new DeepSeekClient();
            Wiki = new WikiClient();
        }

        public override void Unload()
        {
            Client?.Dispose();
            Client = null;
            Wiki?.Dispose();
            Wiki = null;
        }

        // 客户端：把对话框提问发给服务器（LLM 服务端集中调用，一份 key）
        internal static void SendQuestion(string text)
        {
            var packet = ModContent.GetInstance<ChatAssistant>().GetPacket();
            packet.Write(PacketQuestion);
            packet.Write(text);
            packet.Send(); // 默认发服务器
        }

        // 服务器：把回复定向回发给提问客户端
        internal static void SendReply(int toClient, string reply)
        {
            var packet = ModContent.GetInstance<ChatAssistant>().GetPacket();
            packet.Write(PacketReply);
            packet.Write(reply);
            packet.Send(toClient);
        }

        // 服务器：好感度同步给指定客户端（数值 + 提示文本，note 空串则不提示）
        internal static void SendFriendshipSync(int toClient, int friendship, string note)
        {
            var packet = ModContent.GetInstance<ChatAssistant>().GetPacket();
            packet.Write(PacketFriendshipSync);
            packet.Write(friendship);
            packet.Write(note);
            packet.Send(toClient);
        }

        // 客户端：好感事件请求（每日聊天/探索/送礼/请求同步，见 FriendshipSystem.Event*）
        internal static void SendFriendshipEvent(byte eventType, int arg)
        {
            var packet = ModContent.GetInstance<ChatAssistant>().GetPacket();
            packet.Write(PacketFriendshipEvent);
            packet.Write(eventType);
            packet.Write(arg);
            packet.Send();
        }

        // 服务器：日记状态同步给指定客户端（已解锁/已公开/已读/上次位置/篇内滚动）
        internal static void SendDiarySync(int toClient)
        {
            var data = ModContent.GetInstance<FriendshipWorld>().GetData(Main.player[toClient].name);
            var packet = ModContent.GetInstance<ChatAssistant>().GetPacket();
            packet.Write(PacketDiarySync);
            packet.Write(data.diaryUnlocked);
            packet.Write(data.diaryRevealed.Count);
            foreach (int id in data.diaryRevealed) packet.Write(id);
            packet.Write(data.diaryRead.Count);
            foreach (int id in data.diaryRead) packet.Write(id);
            packet.Write(data.diaryLastEntry);
            packet.Write(data.diaryScroll.Count);
            foreach (var (id, fraction) in data.diaryScroll)
            {
                packet.Write(id);
                packet.Write(fraction);
            }
            packet.Send(toClient);
        }

        // 客户端：日记事件（打开/选中某篇）
        internal static void SendDiaryEvent(byte eventType, int arg)
        {
            var packet = ModContent.GetInstance<ChatAssistant>().GetPacket();
            packet.Write(PacketDiaryEvent);
            packet.Write(eventType);
            packet.Write(arg);
            packet.Send();
        }

        // 客户端：上报某篇篇内滚动位置（entryId + fraction）
        internal static void SendDiaryScroll(int entryId, float fraction)
        {
            var packet = ModContent.GetInstance<ChatAssistant>().GetPacket();
            packet.Write(PacketDiaryEvent);
            packet.Write(DiarySystem.EventScroll);
            packet.Write(entryId);
            packet.Write(fraction);
            packet.Send();
        }

        public override void HandlePacket(BinaryReader reader, int whoAmI)
        {
            byte type = reader.ReadByte();
            if (type == PacketQuestion)
            {
                HandleQuestion(whoAmI, reader.ReadString());
            }
            else if (type == PacketReply)
            {
                HandleReply(reader.ReadString());
            }
            else if (type == PacketFriendshipSync)
            {
                HandleFriendshipSync(reader.ReadInt32(), reader.ReadString());
            }
            else if (type == PacketFriendshipEvent)
            {
                HandleFriendshipEvent(whoAmI, reader.ReadByte(), reader.ReadInt32());
            }
            else if (type == PacketDiarySync)
            {
                HandleDiarySync(reader);
            }
            else if (type == PacketDiaryEvent)
            {
                byte eventType = reader.ReadByte();
                int arg = reader.ReadInt32();
                if (eventType == DiarySystem.EventScroll)
                {
                    float fraction = reader.ReadSingle();
                    HandleDiaryScroll(whoAmI, arg, fraction);
                }
                else
                {
                    HandleDiaryEvent(whoAmI, eventType, arg);
                }
            }
        }

        // 客户端收日记同步 → 更新镜像
        private static void HandleDiarySync(BinaryReader reader)
        {
            bool unlocked = reader.ReadBoolean();
            int revealedCount = reader.ReadInt32();
            var revealed = new List<int>(revealedCount);
            for (int i = 0; i < revealedCount; i++) revealed.Add(reader.ReadInt32());
            int readCount = reader.ReadInt32();
            var read = new List<int>(readCount);
            for (int i = 0; i < readCount; i++) read.Add(reader.ReadInt32());
            int lastEntry = reader.ReadInt32();
            int scrollCount = reader.ReadInt32();
            var scroll = new Dictionary<int, float>(scrollCount);
            for (int i = 0; i < scrollCount; i++)
                scroll[reader.ReadInt32()] = reader.ReadSingle();

            ChatService.QueueMainThread(() =>
            {
                Player p = Main.LocalPlayer;
                if (p != null && p.active)
                    DiarySystem.ApplyClientMirror(p, unlocked, revealed, read, lastEntry, scroll);
            });
        }

        // 服务器收日记事件 → 权威处理 → 回同步。EventOpen 的 arg：1=意图经 NPC 对话入口，服务器再核实交互资格后授予。
        private static void HandleDiaryEvent(int whoAmI, byte eventType, int arg)
        {
            if (whoAmI < 0 || whoAmI >= Main.player.Length) return;
            Player player = Main.player[whoAmI];
            if (player == null || !player.active) return;

            switch (eventType)
            {
                case DiarySystem.EventOpen:
                    DiarySystem.RefreshReveals(player, fromNpc: arg == 1 && DiarySystem.IsInteractingWithNpc(player));
                    break;
                case DiarySystem.EventSelect:
                    DiarySystem.MarkRead(player, arg);
                    break;
            }
            SendDiarySync(whoAmI);
        }

        // 服务器收篇内滚动上报 → 权威保存 → 回同步
        private static void HandleDiaryScroll(int whoAmI, int entryId, float fraction)
        {
            if (whoAmI < 0 || whoAmI >= Main.player.Length) return;
            Player player = Main.player[whoAmI];
            if (player == null || !player.active) return;

            DiarySystem.SetScroll(player, entryId, fraction);
            SendDiarySync(whoAmI);
        }

        // 服务器收提问 → 取该玩家实时状态 → 调 LLM → 定向回发（whoAmI 即服务器视角会话键）
        private static async void HandleQuestion(int whoAmI, string text)
        {
            if (whoAmI < 0 || whoAmI >= Main.player.Length) return;
            Player player = Main.player[whoAmI];
            if (player == null || !player.active) return;

            string summary = GameState.BuildSummary(player);
            string reply = await ChatService.GetReplyAsync(player.name, text, summary, whoAmI, judge: false);
            if (string.IsNullOrWhiteSpace(reply)) return;

            SendReply(whoAmI, reply);
        }

        // 客户端收回复 → 回主线程 → 仍在跟小鲸鱼对话才写对话框
        private static void HandleReply(string reply)
        {
            ChatService.QueueMainThread(() =>
            {
                Player p = Main.LocalPlayer;
                if (p != null && p.active && ChatService.IsTalkingToOurNpc(p))
                {
                    Main.npcChatText = reply;
                }
            });
        }

        // 客户端收好感同步 → 更新本地副本（供 GetChat 台词分级）+ 显示数值提示
        private static void HandleFriendshipSync(int friendship, string note)
        {
            ChatService.QueueMainThread(() =>
            {
                Player p = Main.LocalPlayer;
                if (p == null || !p.active) return;
                p.GetModPlayer<FriendshipPlayer>().clientFriendship = friendship;
                if (!string.IsNullOrEmpty(note)) Main.NewText(note, Microsoft.Xna.Framework.Color.SkyBlue);
            });
        }

        // 服务器收好感事件 → 校验后发奖励（变化只在服务器执行，权威）
        private static void HandleFriendshipEvent(int whoAmI, byte eventType, int arg)
        {
            if (whoAmI < 0 || whoAmI >= Main.player.Length) return;
            Player player = Main.player[whoAmI];
            if (player == null || !player.active) return;

            switch (eventType)
            {
                case FriendshipSystem.EventDailyChat:
                    FriendshipSystem.TryDailyChat(player);
                    break;
                case FriendshipSystem.EventBiome:
                    FriendshipSystem.TryBiomeReward(player, arg);
                    break;
                case FriendshipSystem.EventGift:
                    string? line = FriendshipSystem.TryGift(player);
                    if (line != null) SendReply(whoAmI, line);
                    break;
                case FriendshipSystem.EventGuide:
                    _ = HandleGuideAsync(player, whoAmI);
                    break;
                case FriendshipSystem.EventMilestone:
                    FriendshipSystem.TryMilestone(player, arg);
                    break;
                case FriendshipSystem.EventRequestSync:
                    SendFriendshipSync(whoAmI, ModContent.GetInstance<FriendshipWorld>().GetData(player.name).friendship, "");
                    SendDiarySync(whoAmI); // 进世界时同步日记状态（解锁/公开/已读/上次位置），重进世界不丢
                    break;
            }
        }

        // 冒险指南：服务器调 LLM 生成进度建议，定向回发提问者
        private static async System.Threading.Tasks.Task HandleGuideAsync(Player player, int whoAmI)
        {
            string guide = await ChatService.GetGuideAsync(player.name, GameState.BuildSummary(player), whoAmI);
            if (!string.IsNullOrWhiteSpace(guide)) SendReply(whoAmI, guide);
        }
    }
}
