using System;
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
        private float _walkDistance; // 累计行走距离，用于换帧
        private int _sitTimer;       // 坐姿手势计时

        public override void SetStaticDefaults()
        {
            // 26 帧：16 行走（帧 0-15）+ 8 坐姿手势（帧 16-23）+ 1 站立（帧 24）+ 1 跳跃（帧 25）
            Main.npcFrameCount[Type] = 26;
        }

        // 完全接管帧逻辑（NPCLoader.FindFrame 先跑原版、再跑本方法，这里覆盖为最终帧）：
        // 跳跃（离地）→ 帧 25；行走 → 帧 0-15 循环；坐下 → 帧 16-23 手势循环；站立 → 帧 24。
        public override void FindFrame(int frameHeight)
        {
            // 朝向跟随移动方向：贴图朝右；实测 spriteDirection=1 时渲染翻转朝左，故向右取 -1、向左取 1
            if (NPC.velocity.X > 0f) NPC.spriteDirection = -1;
            else if (NPC.velocity.X < 0f) NPC.spriteDirection = 1;

            if (NPC.velocity.Y != 0f && !NPC.noGravity)
            {
                NPC.frame.Y = 25 * frameHeight; // 跳跃帧
                return;
            }

            if (NPC.velocity.X != 0f)
            {
                _walkDistance += Math.Abs(NPC.velocity.X);
                int frame = (int)(_walkDistance / 2f) % 16; // 每走 ~2px 换一帧，16 帧循环
                NPC.frame.Y = frame * frameHeight;
                return;
            }

            if (NPC.ai[0] == 5f) // 坐下（townNPC 的 ai[0]==5 表示坐姿状态），手势缓慢循环
            {
                _sitTimer++;
                NPC.frame.Y = (16 + (_sitTimer / 24) % 8) * frameHeight;
                return;
            }

            NPC.frame.Y = 24 * frameHeight; // 站立帧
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

        // 开场台词池（ChatByLevel / 天气池）已集中到 PersonaTexts

        public override string GetChat()
        {
            Player p = Main.LocalPlayer;
            if (p == null || !p.active) return "";

            // 每日首次交谈 +1 的触发点之一（另一处是全局聊天回应，见 ChatInterceptor）。
            // 送礼改走对话框「送礼」按钮（渔夫任务按钮同款），见 SetChatButtons/OnChatButtonClicked。
            // 点开对话框时显示当前好感度（常驻查看入口）。
            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                ChatAssistant.SendFriendshipEvent(FriendshipSystem.EventDailyChat, 0);
                ChatAssistant.SendFriendshipEvent(FriendshipSystem.EventShowFriendship, 0);
            }
            else
            {
                FriendshipSystem.TryDailyChat(p);
                FriendshipSystem.ShowFriendship(p);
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

            return pool[Main.rand.Next(pool.Length)];
        }

        // 当前角色在当前世界的好感等级：联机客户端读同步副本，单机/host 读世界分桶数据
        private static int GetCurrentLevel(Player p)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
                return p.GetModPlayer<FriendshipPlayer>().ClientLevel;
            return ModContent.GetInstance<FriendshipWorld>().GetData(p.name).Level;
        }

        // 两个按钮：「冒险指南」（firstButton）、「送礼」（!firstButton，含委托交付）
        public override void SetChatButtons(ref string button, ref string button2)
        {
            button = "冒险指南";
            button2 = "送礼";
        }

        public override void OnChatButtonClicked(bool firstButton, ref string shopName)
        {
            Player p = Main.LocalPlayer;
            if (p == null || !p.active) return;

            if (firstButton)
            {
                // 冒险指南：调 LLM 生成当前进度建议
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
