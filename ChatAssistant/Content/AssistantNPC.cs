using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ChatAssistant.Content
{
    // 城镇 NPC（开局自带）。工作名「小助手」。
    // 参考官方 ExamplePerson：townNPC + AutoloadHead 两者缺一不可。
    [AutoloadHead]
    public class AssistantNPC : ModNPC
    {
        public override void SetStaticDefaults()
        {
            // 单帧占位，先不做行走动画（精灵图后续再补）
            Main.npcFrameCount[Type] = 1;
        }

        public override void SetDefaults()
        {
            NPC.townNPC = true;   // 城镇 NPC：住房/日夜/事件行为走原版
            NPC.friendly = true;  // 不攻击玩家
            NPC.width = 18;
            NPC.height = 40;
            NPC.aiStyle = NPCAIStyleID.Passive; // 原版城镇 NPC AI（游荡/坐下/回家）
            NPC.damage = 0;
            NPC.defense = 10;
            NPC.lifeMax = 250;
            NPC.HitSound = SoundID.NPCHit1;
            NPC.DeathSound = SoundID.NPCDeath1;
            NPC.knockBackResist = 0.5f;
        }
    }
}
