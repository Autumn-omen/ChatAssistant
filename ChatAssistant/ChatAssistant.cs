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

        // 包类型：0=提问（客户端→服务器），1=回复（服务器→提问者），2=好感同步（服务器→客户端），3=好感事件（客户端→服务器）
        private const byte PacketQuestion = 0;
        private const byte PacketReply = 1;
        private const byte PacketFriendshipSync = 2;
        private const byte PacketFriendshipEvent = 3;

        public override void Load()
        {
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
                case FriendshipSystem.EventShowFriendship:
                    FriendshipSystem.ShowFriendship(player);
                    break;
                case FriendshipSystem.EventMilestone:
                    FriendshipSystem.TryMilestone(player, arg);
                    break;
                case FriendshipSystem.EventRequestSync:
                    SendFriendshipSync(whoAmI, ModContent.GetInstance<FriendshipWorld>().GetData(player.name).friendship, "");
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
