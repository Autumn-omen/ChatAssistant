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
            // 单帧静态。行走动画素材比例不一致，暂回退，待拿到一致素材再接入。
            Main.npcFrameCount[Type] = 1;
        }

        public override void SetDefaults()
        {
            NPC.townNPC = true;   // 城镇 NPC：住房/日夜/事件行为走原版
            NPC.friendly = true;  // 不攻击玩家
            NPC.width = 20;
            NPC.height = 40;
            NPC.aiStyle = NPCAIStyleID.Passive; // 原版城镇 NPC AI（游荡/坐下/回家）
            NPC.damage = 0;
            NPC.defense = 10;
            NPC.lifeMax = 250;
            NPC.HitSound = SoundID.NPCHit1;
            NPC.DeathSound = SoundID.NPCDeath1;
            NPC.knockBackResist = 0.5f;
        }

        // 点开对话框时的开场台词（原版 GetChat 机制，不覆写则点开无话）：
        // 按世界状态分池随机一句，语气走小鲸鱼人设（贪吃/天然呆/傲娇）。
        private static readonly string[] ChatDefault =
        {
            "先别急嘛～吃饱了再去打怪也不迟呀！",
            "你来啦～有什么想问的都可以问哦，我好歹当过海底图书馆管理员呢！",
            "哼，才、才不是特意在这里等你啦～",
            "要不要听听海里的故事？虽然你多半没兴趣啦～",
            "饿了吗？我看看围裙口袋里……啊，好像没有吃的啦。",
        };

        private static readonly string[] ChatBloodMoon =
        {
            "呜哇，今晚的气氛好可怕……你、你也要小心点哦！",
            "血月的时候怪物都变得好凶，先别出去乱跑啦！",
            "听说血月能钓到奇怪的东西……但今晚还是先躲起来吧！",
        };

        private static readonly string[] ChatRain =
        {
            "下雨啦～我最喜欢雨声了，像回到海里一样。",
            "淋雨会感冒的哦，快去屋檐下躲躲啦！",
            "雨停之后说不定能钓到好东西呢～",
        };

        private static readonly string[] ChatNight =
        {
            "晚上好呀～僵尸们又出来散步啦，别被围住哦。",
            "嘘——晚上要小声一点，会吵到……呃，没事啦！",
            "这么晚还不睡，是想听我讲睡前故事吗？",
        };

        public override string GetChat()
        {
            string[] pool;
            if (Main.bloodMoon) pool = ChatBloodMoon;
            else if (Main.raining) pool = ChatRain;
            else if (!Main.dayTime) pool = ChatNight;
            else pool = ChatDefault;

            return pool[Main.rand.Next(pool.Length)];
        }
    }
}
