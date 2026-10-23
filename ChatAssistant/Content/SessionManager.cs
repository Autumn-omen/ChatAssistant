using System.Collections.Generic;
using Terraria.ModLoader;

namespace ChatAssistant.Content
{
    // 按角色维护的对话历史（角色×世界分桶持久化，见 FriendshipWorld/FriendshipData）。
    // 供 LLM 多轮上下文，重启游戏/重进世界后保留。
    public static class SessionManager
    {
        private const int MaxTurns = 10; // 最近 10 轮（每轮 user + assistant 两条）

        public static List<(string role, string content)> GetHistory(string playerName)
        {
            var data = ModContent.GetInstance<FriendshipWorld>().GetData(playerName);
            return new List<(string role, string content)>(data.history);
        }

        public static void Add(string playerName, string user, string assistant)
        {
            var data = ModContent.GetInstance<FriendshipWorld>().GetData(playerName);
            data.history.Add(("user", user));
            data.history.Add(("assistant", assistant));

            int max = MaxTurns * 2;
            if (data.history.Count > max)
                data.history.RemoveRange(0, data.history.Count - max);
        }
    }
}
