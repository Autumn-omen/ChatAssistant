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

        // 包类型：0=提问（客户端→服务器），1=回复（服务器→提问者）
        private const byte PacketQuestion = 0;
        private const byte PacketReply = 1;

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
    }
}
