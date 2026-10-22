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

        // 开场台词按好感度等级分池（文档设计的四等级示例 + 补充），语气走小鲸鱼人设（贪吃/天然呆/傲娇）。
        private static readonly string[][] ChatByLevel =
        {
            // 初识：礼貌客气、保持距离
            new[]
            {
                "才、才不是特意等你呢……只是饭还没煮好！",
                "你就是新来的冒险者吗？有什么想问的……快点说啦！",
                "先说好，我可没有很了解这里哦。……好吧，其实我很了解啦。",
            },
            // 熟悉：主动关心、傲娇嘴硬
            new[]
            {
                "你今天看起来很累的样子……要不要先吃点东西？我才不是担心你哦。",
                "又来啦～今天想聊什么？先说好，故事要收费的哦，开玩笑啦！",
                "总往危险的地方跑，也要记得回来和我说话哦。",
            },
            // 伙伴：开玩笑、真诚提醒
            new[]
            {
                "上次你从地底回来时，盔甲都快散架了。下次去那么危险的地方，记得先准备好药水！",
                "哟，我的冒险家回来啦～今天也精神满满的样子呢。",
                "需要帮忙查什么吗？海底图书馆管理员的脑子，不用就浪费啦～",
            },
            // 挚友：撒娇、深深关心
            new[]
            {
                "能和你一起走到这里……我很开心。嗯？我、我只是说冒险很有趣啦！",
                "你来啦～我正想你呢！……才、才不是那种想啦！",
                "不管去多远的冒险，记得这里永远有人等你回来吃饭哦。",
            },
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
            Player p = Main.LocalPlayer;
            if (p == null || !p.active) return "";

            // 每日首次交谈 +1 的触发点之一（另一处是全局聊天回应，见 ChatInterceptor）；
            // 手持食物则自动送礼（参考原版渔夫收任务鱼：点开对话框即交，无新 UI）。
            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                ChatAssistant.SendFriendshipEvent(FriendshipSystem.EventDailyChat, 0);
                if (IsHoldingFood(p))
                    ChatAssistant.SendFriendshipEvent(FriendshipSystem.EventGift, 0);
            }
            else
            {
                FriendshipSystem.TryDailyChat(p);
                if (IsHoldingFood(p))
                {
                    string? giftLine = FriendshipSystem.TryGift(p);
                    if (giftLine != null) return giftLine; // 送礼台词直接作为开场白
                }
            }

            string[] pool;
            if (Main.bloodMoon) pool = ChatBloodMoon;
            else if (Main.raining) pool = ChatRain;
            else if (!Main.dayTime) pool = ChatNight;
            else pool = ChatByLevel[p.GetModPlayer<FriendshipPlayer>().Level];

            return pool[Main.rand.Next(pool.Length)];
        }

        private static bool IsHoldingFood(Player p)
        {
            Item item = p.HeldItem;
            return item != null && !item.IsAir && ItemID.Sets.IsFood[item.type];
        }
    }
}
