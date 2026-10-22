using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ChatAssistant.Content
{
    // 开局自动在出生点生成 NPC（单机 / 服务器端各生成一次）
    public class AssistantNPCSpawner : ModSystem
    {
        private bool _spawned;

        public override void OnWorldLoad()
        {
            _spawned = false;
        }

        public override void PostUpdateWorld()
        {
            if (_spawned) return;
            if (Main.netMode == NetmodeID.MultiplayerClient) return; // 纯客户端不生成，交给服务器
            _spawned = true;

            // 已存在（存档里有）就不重复生成
            if (NPC.AnyNPCs(ModContent.NPCType<AssistantNPC>())) return;

            int x = Main.spawnTileX * 16;
            int y = Main.spawnTileY * 16;
            NPC.NewNPC(null, x, y, ModContent.NPCType<AssistantNPC>());
        }
    }
}
