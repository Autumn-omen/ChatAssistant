using System;
using Terraria;
using Terraria.GameContent.Personalities;
using Terraria.ID;
using Terraria.ModLoader;

namespace ChatAssistant.Content
{
    // 城镇 NPC（开局自带）。工作名「小助手」。
    // 参考官方 ExamplePerson：townNPC + AutoloadHead 两者缺一不可。
    [AutoloadHead]
    public class AssistantNPC : ModNPC
    {
        private float _walkDistance; // 累计行走距离，用于换帧

        public override void SetStaticDefaults()
        {
            // 10 帧：8 行走（帧 0-7）+ 1 坐姿（帧 8）+ 1 站立（帧 9）
            Main.npcFrameCount[Type] = 10;

            // 幸福度偏好：群系（海洋爱 / 雪原喜 / 沙漠厌）+ 邻居（爱向导 / 喜欢其他所有城镇 NPC）。
            // 原版幸福度没有「地狱」群系类别，故「地狱最厌」暂无法表达（见 TASKS）。
            NPC.Happiness
                .SetBiomeAffection<OceanBiome>(AffectionLevel.Love)
                .SetBiomeAffection<SnowBiome>(AffectionLevel.Like)
                .SetBiomeAffection<DesertBiome>(AffectionLevel.Dislike)
                .SetNPCAffection(NPCID.Guide, AffectionLevel.Love);
            for (int i = 0; i < NPCLoader.NPCCount; i++)
            {
                if (i == Type || i == NPCID.Guide) continue;
                if (!NPCID.Sets.ActsLikeTownNPC[i]) continue;
                NPC.Happiness.SetNPCAffection(i, AffectionLevel.Like);
            }
        }

        // 完全接管帧逻辑（NPCLoader.FindFrame 先跑原版、再跑本方法，这里覆盖为最终帧）：
        // 行走 → 帧 0-7 循环；坐下 → 帧 8（静态）；站立 → 帧 9（跳跃也用它）。
        public override void FindFrame(int frameHeight)
        {
            // 朝向跟随移动方向：贴图朝右；实测 spriteDirection=1 时渲染翻转朝左，故向右取 -1、向左取 1
            if (NPC.velocity.X > 0f) NPC.spriteDirection = -1;
            else if (NPC.velocity.X < 0f) NPC.spriteDirection = 1;

            if (NPC.velocity.X != 0f)
            {
                _walkDistance += Math.Abs(NPC.velocity.X);
                int frame = (int)(_walkDistance / 2f) % 8; // 每走 ~2px 换一帧，8 帧循环
                NPC.frame.Y = frame * frameHeight;
                return;
            }

            if (NPC.ai[0] == 5f) // 坐下（townNPC 的 ai[0]==5 表示坐姿状态），静态无手势循环
            {
                NPC.frame.Y = 8 * frameHeight;
                return;
            }

            NPC.frame.Y = 9 * frameHeight; // 站立帧（跳跃也用它）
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

        // 完全原版入住：任何玩家只要有一间空房即可入住（无额外条件），死亡后由原版自动复活
        public override bool CanTownNPCSpawn(int numTownNPCs) => true;

        // 小鲸鱼是否已「到达城镇」：存在一个非 homeless（有住房）的小鲸鱼 NPC。
        // 所有功能（好感/委托/里程碑/奖励/幸福度）都以此为门槛。
        public static bool IsArrivedInTown()
        {
            for (int i = 0; i < Main.npc.Length; i++)
            {
                var npc = Main.npc[i];
                if (npc.active && npc.type == ModContent.NPCType<AssistantNPC>() && !npc.homeless)
                    return true;
            }
            return false;
        }

        // 找小鲸鱼的家（homeTile），找不到返回 (-1,-1)
        private static (int x, int y) FindHomeTile()
        {
            for (int i = 0; i < Main.npc.Length; i++)
            {
                var npc = Main.npc[i];
                if (npc.active && npc.type == ModContent.NPCType<AssistantNPC>() && !npc.homeless)
                    return (npc.homeTileX, npc.homeTileY);
            }
            return (-1, -1);
        }

        // 群系 → 台词池键：用玩家 Zone 标志（与原版幸福度一致，按玩家当前位置判定）
        private static string DetectBiomeByZone(Player p)
        {
            if (p.ZoneUnderworldHeight) return "Cavern"; // 地狱并入洞穴（文档无地狱池）
            if (p.ZoneBeach) return "Ocean";
            if (p.ZoneJungle) return "Jungle";
            if (p.ZoneSnow) return "Snow";
            if (p.ZoneDesert || p.ZoneUndergroundDesert) return "Desert";
            if (p.ZoneHallow) return "Hallow";
            if (p.ZoneCorrupt) return "Corruption";
            if (p.ZoneCrimson) return "Crimson";

            float tileY = p.position.Y / 16f;
            if (tileY > Main.rockLayer) return "Cavern"; // 洞穴
            if (tileY > Main.worldSurface) return "Underground"; // 地下
            return "Forest";
        }

        // 25 格内邻居 → 台词池键（向导 / 其他 / 无）
        private static string DetectNeighbor(int homeX, int homeY)
        {
            bool guide = false, other = false;
            for (int i = 0; i < Main.npc.Length; i++)
            {
                var npc = Main.npc[i];
                if (!npc.active || !npc.townNPC || npc.homeless) continue;
                if (npc.type == ModContent.NPCType<AssistantNPC>()) continue;

                int dx = npc.homeTileX - homeX;
                int dy = npc.homeTileY - homeY;
                if (dx * dx + dy * dy > 25 * 25) continue;

                if (npc.type == NPCID.Guide) guide = true;
                else other = true;
            }
            if (guide) return "Guide";
            if (other) return "Other";
            return "None";
        }

        // 幸福度报告：每次随机展示一种——群系台词（玩家 Zone）或 邻居台词（家 25 格内）
        private static string ComposeHappinessNote(Player p)
        {
            var (hx, hy) = FindHomeTile();

            if (Main.rand.Next(2) == 0)
            {
                var biomePool = PersonaTexts.GetBiomeHappinessPool(DetectBiomeByZone(p));
                return biomePool[Main.rand.Next(biomePool.Length)];
            }

            string neighborKey = hx >= 0 ? DetectNeighbor(hx, hy) : "None";
            var neighborPool = PersonaTexts.GetNeighborHappinessPool(neighborKey);
            return neighborPool[Main.rand.Next(neighborPool.Length)];
        }

        // 开场台词池（ChatByLevel / 天气池）已集中到 PersonaTexts

        public override string GetChat()
        {
            Player p = Main.LocalPlayer;
            if (p == null || !p.active) return "";

            // 每日首次交谈 +1 的触发点之一（另一处是全局聊天回应，见 ChatInterceptor）。
            // 送礼改走对话框「送礼」按钮（渔夫任务按钮同款），见 SetChatButtons/OnChatButtonClicked。
            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                ChatAssistant.SendFriendshipEvent(FriendshipSystem.EventDailyChat, 0);
            }
            else
            {
                FriendshipSystem.TryDailyChat(p);
            }

            string[] pool;
            if (Main.bloodMoon) pool = PersonaTexts.ChatBloodMoon;
            else if (Main.eclipse) pool = PersonaTexts.ChatEclipse;
            else if (Main.IsItStorming) pool = PersonaTexts.ChatStorm;
            else if (!Main.dayTime && Main.moonPhase == 0) pool = PersonaTexts.ChatFullMoon;
            else if (Main.IsItAHappyWindyDay) pool = PersonaTexts.ChatWindyDay;
            else if (Main.raining) pool = PersonaTexts.ChatRain;
            else if (!Main.dayTime) pool = PersonaTexts.ChatNight;
            else pool = PersonaTexts.ChatByLevel[GetCurrentLevel(p)];

            // 幸福度：已到达城镇（有房）时，覆盖原版报告为「群系台词 + 邻居台词」各随机一句
            if (IsArrivedInTown())
                p.currentShoppingSettings.HappinessReport = ComposeHappinessNote(p);

            return pool[Main.rand.Next(pool.Length)];
        }

        // 当前角色在当前世界的好感等级：联机客户端读同步副本，单机/host 读世界分桶数据
        private static int GetCurrentLevel(Player p)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
                return p.GetModPlayer<FriendshipPlayer>().ClientLevel;
            return ModContent.GetInstance<FriendshipWorld>().GetData(p.name).Level;
        }

        // 两个按钮：「日记」（firstButton，打开含日记/冒险指南的小菜单）、「送礼」（!firstButton，含委托交付）。
        // TML NPC 对话框只有两个自定义按钮，故冒险指南并入首按钮的小菜单；/guide 仍作快捷入口。
        public override void SetChatButtons(ref string button, ref string button2)
        {
            button = DiaryStrings.ButtonDiary;
            button2 = "送礼";
        }

        public override void OnChatButtonClicked(bool firstButton, ref string shopName)
        {
            Player p = Main.LocalPlayer;
            if (p == null || !p.active) return;

            if (!IsArrivedInTown())
            {
                Main.npcChatText = "（小鲸鱼还没安顿好呢……等她有了家再来找她吧～）";
                return;
            }

            if (firstButton)
            {
                DiaryUISystem.OpenMenu();
            }
            else
            {
                // 送礼（含委托交付）
                if (Main.netMode == NetmodeID.MultiplayerClient)
                {
                    ChatAssistant.SendFriendshipEvent(FriendshipSystem.EventGift, 0);
                    Main.npcChatText = "（把食物递了过去……）";
                }
                else
                {
                    string? line = FriendshipSystem.TryGift(p);
                    Main.npcChatText = line ?? "你好像没有带吃的来哦……下次记得带点嘛～";
                }
            }
        }

        // 冒险指南（原按钮功能，迁到 /guide 调试命令）：按当前进度让 LLM 给建议
        public static void RequestGuide(Player p)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                ChatAssistant.SendFriendshipEvent(FriendshipSystem.EventGuide, 0);
                Main.npcChatText = "（正在翻阅冒险笔记……）";
            }
            else
            {
                _ = GuideAsync(p);
            }
        }

        private static async System.Threading.Tasks.Task GuideAsync(Player p)
        {
            string summary = GameState.BuildSummary(p);
            string reply = await ChatService.GetGuideAsync(p.name, summary, p.whoAmI);

            ChatService.QueueMainThread(() =>
            {
                if (ChatService.IsTalkingToOurNpc(p))
                {
                    Main.npcChatText = reply;
                }
            });
        }
    }
}
