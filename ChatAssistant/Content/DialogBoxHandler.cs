using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ChatAssistant.Content
{
    // 通道②：点 NPC → 对话框打字 → 私密回复（只改对话者的 npcChatText，天然私密）。
    // 参考 TerrariaLLMChat：drawingPlayerChat 下降沿 + talkNPC 判断提交。
    public class DialogBoxHandler : ModSystem
    {
        private bool _prevChatOpen;
        private string _lastChatText = "";

        public override void UpdateUI(GameTime gameTime)
        {
            var p = Main.LocalPlayer;
            if (p == null || !p.active)
            {
                _lastChatText = Main.chatText;
                _prevChatOpen = Main.drawingPlayerChat;
                return;
            }

            bool inNpcDialog = p.talkNPC != -1;
            bool chatOpen = Main.drawingPlayerChat;

            // 下降沿：对话框里的聊天刚提交（关框），且正在跟我们的 NPC 对话
            if (inNpcDialog && _prevChatOpen && !chatOpen)
            {
                string submitted = (_lastChatText ?? "").Trim();
                if (submitted.Length > 0 && ChatService.IsTalkingToOurNpc(p))
                {
                    string summary = GameState.BuildSummary(p);
                    _ = ReplyAsync(p, submitted, summary);
                }
            }

            _lastChatText = Main.chatText;
            _prevChatOpen = Main.drawingPlayerChat;
        }

        private static async System.Threading.Tasks.Task ReplyAsync(Player p, string text, string summary)
        {
            // 联机客户端：提问发服务器集中调 LLM（服务端一份 key、按服务器 whoAmI 会话），回复定向回发（见 ChatAssistant.HandlePacket）
            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                ChatAssistant.SendQuestion(text);
                return;
            }

            // 单机 / host&play：本地直调（就在服务器进程内），对话框点名即回，不做「判断接话」
            string reply = await ChatService.GetReplyAsync(p.name, text, summary, p.whoAmI, judge: false);

            ChatService.QueueMainThread(() =>
            {
                // 仍在该 NPC 对话框里才写入（私密，只对话者可见）
                if (ChatService.IsTalkingToOurNpc(p))
                {
                    Main.npcChatText = reply;
                }
            });
        }
    }
}
