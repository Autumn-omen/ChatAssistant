using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ChatAssistant.Content
{
    // Boss 首杀好感奖励：服务器端 boss 死亡时，给所有未领取该 boss 奖励的在线玩家 +8（每人每 boss 一次）。
    public class FriendshipEvents : GlobalNPC
    {
        public override void OnKill(NPC npc)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient) return;
            if (!npc.boss) return;

            for (int i = 0; i < Main.maxPlayers; i++)
            {
                Player p = Main.player[i];
                if (p == null || !p.active) continue;
                FriendshipSystem.TryBossReward(p, npc.type);

                // 里程碑（只触发专属台词）：世纪之花 / 月亮领主
                if (npc.type == NPCID.Plantera)
                    FriendshipSystem.TryMilestone(p, FriendshipSystem.MilestonePlantera);
                else if (npc.type == NPCID.MoonLordCore)
                    FriendshipSystem.TryMilestone(p, FriendshipSystem.MilestoneMoonLord);
            }
        }
    }
}
