using System;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Chat;
using Terraria.Chat.Commands;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ChatAssistant.Content
{
    // 全局聊天通道（通道①）：拦截所有普通聊天 → 取实时状态 → 带历史调 DeepSeek → 判断接话 → 全房广播回复。
    internal sealed class ChatInterceptor : ILoadable
    {
        private Mod? _mod;

        public void Load(Mod mod)
        {
            _mod = mod;
            On_SayChatCommand.ProcessIncomingMessage += OnSayMessage;
        }

        public void Unload()
        {
            On_SayChatCommand.ProcessIncomingMessage -= OnSayMessage;
            _mod = null;
        }

        private void OnSayMessage(
            On_SayChatCommand.orig_ProcessIncomingMessage orig,
            SayChatCommand self,
            string text,
            byte clientId)
        {
            string sender = clientId < Main.player.Length ? Main.player[clientId].name : "?";

            // 放行原版逻辑（广播/发送）
            orig(self, text, clientId);

            // 纯客户端不回话，交给服务器（避免每个客户端各回一次）
            if (Main.netMode == NetmodeID.MultiplayerClient) return;

            // 主线程读取状态并打包，避免异步后续跨线程读 Player
            Player? player = clientId < Main.player.Length ? Main.player[clientId] : Main.LocalPlayer;

            // 正在跟我们的 NPC 对话时，交给对话框通道（通道②），全局通道不重复回
            if (player != null && ChatService.IsTalkingToOurNpc(player)) return;

            // 测试命令：/fp 数值 直接加好感（方便测试，不影响正常聊天）
            if (player != null && TryDebugFriendship(text, player)) return;

            string summary = player != null ? GameState.BuildSummary(player) : "";
            int playerId = player != null ? player.whoAmI : clientId;

            _ = ReplyAsync(sender, text, summary, playerId);
        }

        // 解析 /fp 数值 命令；命中则加好感并返回 true
        private static bool TryDebugFriendship(string text, Player player)
        {
            if (!text.StartsWith("/fp", StringComparison.OrdinalIgnoreCase)) return false;
            var parts = text.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2 || !int.TryParse(parts[1], out int amount)) return false;
            FriendshipSystem.DebugAddFriendship(player, amount);
            return true;
        }

        private async Task ReplyAsync(string sender, string text, string summary, int playerId)
        {
            string reply = await ChatService.GetReplyAsync(sender, text, summary, playerId, judge: true);

            // 判断不接话（空回复）→ 不广播
            if (string.IsNullOrWhiteSpace(reply)) return;

            // 全局聊天得到回应 → 记每日交谈（「每日首次交谈 +1」的触发点之一，服务器端执行）
            if (playerId >= 0 && playerId < Main.player.Length)
            {
                Player? speaker = Main.player[playerId];
                if (speaker != null && speaker.active) FriendshipSystem.TryDailyChat(speaker);
            }

            ChatService.QueueMainThread(() =>
            {
                string line = $"[小鲸鱼] {reply}";
                if (Main.netMode == NetmodeID.Server)
                {
                    ChatHelper.BroadcastChatMessage(NetworkText.FromLiteral(line), Color.SkyBlue);
                }
                else if (Main.netMode == NetmodeID.SinglePlayer)
                {
                    Main.NewText(line, Color.SkyBlue);
                }
            });
        }
    }
}
