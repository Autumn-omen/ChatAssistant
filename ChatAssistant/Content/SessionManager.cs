using System.Collections.Generic;

namespace ChatAssistant.Content
{
    // 按玩家维护的对话历史（内存，服务端），供 LLM 多轮上下文。
    // 简单起见不落盘，重启清空；需要持久化再补。
    public static class SessionManager
    {
        private const int MaxTurns = 10; // 最近 10 轮（每轮 user + assistant 两条）

        private static readonly Dictionary<int, List<(string role, string content)>> Sessions = new();

        public static List<(string role, string content)> GetHistory(int playerId)
        {
            if (!Sessions.TryGetValue(playerId, out var list)) return new();
            return new List<(string role, string content)>(list); // 拷贝，防外部误改
        }

        public static void Add(int playerId, string user, string assistant)
        {
            if (!Sessions.TryGetValue(playerId, out var list))
            {
                list = new();
                Sessions[playerId] = list;
            }

            list.Add(("user", user));
            list.Add(("assistant", assistant));

            int max = MaxTurns * 2;
            if (list.Count > max)
                list.RemoveRange(0, list.Count - max);
        }
    }
}
