using ReLogic.Content;
using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace ChatAssistant.Content
{
    // 日记窗口 + NPC 小菜单：独立覆盖式窗口。入口：NPC「日记 / 冒险指南」菜单、快捷键 J、/diary。
    public sealed class DiaryUISystem : ModSystem
    {
        internal static UserInterface? DiaryInterface;
        internal static bool IsOpen { get; private set; }

        public override void Load() => DiaryInterface = new UserInterface();

        public override void Unload()
        {
            DiaryInterface = null;
            IsOpen = false;
        }

        // 经 NPC 对话打开日记（解锁海边初遇篇）
        public static void OpenFromNpc() => OpenDiary(fromNpc: true);

        // 快捷键 / /diary：已打开时关闭，未打开时打开（须已通过 NPC 解锁）
        public static void Toggle()
        {
            if (IsOpen) Close();
            else OpenDiary(fromNpc: false);
        }

        // NPC 首按钮：打开「日记 / 冒险指南」小菜单。不关 NPC 对话，冒险指南的回复仍走对话框。
        public static void OpenMenu()
        {
            var p = Main.LocalPlayer;
            if (p == null || !p.active) return;
            var state = new NpcMenuState();
            DiaryInterface?.SetState(state);
            state.Prepare();
            IsOpen = true;
            SoundEngine.PlaySound(SoundID.MenuOpen);
        }

        private static void OpenDiary(bool fromNpc)
        {
            var p = Main.LocalPlayer;
            if (p == null || !p.active) return;

            // 首次必须经 NPC 对话打开（J / /diary 在解锁前只提示，不公开海边初遇）
            if (!fromNpc && !DiarySystem.IsUnlocked(p))
            {
                Main.NewText(DiaryStrings.MustTalkToNpc, new Color(255, 220, 130));
                return;
            }

            // 先请求权威侧补公开（此时仍在与 NPC 对话，服务端可核实交互资格），再关对话成为独立窗口
            DiarySystem.Open(p, fromNpc);
            Main.CloseNPCChatOrSign();

            var state = new DiaryUIState();
            DiaryInterface?.SetState(state);
            state.Prepare();
            IsOpen = true;
            SoundEngine.PlaySound(SoundID.MenuOpen);
        }

        public static void Close()
        {
            // 关闭前保存当前篇内滚动位置
            if (DiaryInterface?.CurrentState is DiaryUIState diary)
                diary.SaveScroll();

            Main.blockInput = false; // 恢复游戏输入
            DiaryInterface?.SetState(null);
            IsOpen = false;
        }

        public override void UpdateUI(GameTime gameTime)
        {
            var p = Main.LocalPlayer;
            if (p == null || !p.active)
            {
                if (IsOpen) Close();
                DiaryInterface?.Update(gameTime);
                return;
            }

            if (ChatAssistant.OpenDiaryKey != null && ChatAssistant.OpenDiaryKey.JustPressed)
                Toggle();

            if (IsOpen && Main.keyState.IsKeyDown(Keys.Escape) && !Main.oldKeyState.IsKeyDown(Keys.Escape))
                Close();

            DiaryInterface?.Update(gameTime);

            if (IsOpen)
            {
                // 隔离阅读输入：blockInput 阻断移动/物品/背包切换，但保留重力与击退（不清速度）；
                // mouseInterface 阻断世界鼠标；LockVanillaMouseScroll 阻断世界滚轮（UIList 同款）。
                Main.blockInput = true;
                p.mouseInterface = true;
                PlayerInput.LockVanillaMouseScroll("ChatAssistant:Diary");
            }
        }

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            int mouseTextIndex = layers.FindIndex(layer => layer.Name.Equals("Vanilla: Mouse Text"));
            if (mouseTextIndex != -1)
            {
                layers.Insert(mouseTextIndex, new LegacyGameInterfaceLayer(
                    "ChatAssistant: Diary",
                    delegate
                    {
                        if (IsOpen)
                            DiaryInterface?.Draw(Main.spriteBatch, new GameTime());
                        return true;
                    },
                    InterfaceScaleType.UI));
            }
        }

        // 有效 UI 视口（按 UI 比例缩放后的可用空间），窗口布局与签名都以此为准
        internal static Vector2 EffectiveViewport() => PlayerInput.OriginalScreenSize / Main.UIScale;
    }

    // NPC 首按钮弹的小菜单：日记 / 冒险指南 / 关闭
    internal sealed class NpcMenuState : UIState
    {
        public void Prepare() => Build();

        private void Build()
        {
            RemoveAllChildren();
            Vector2 view = DiaryUISystem.EffectiveViewport();
            int panelW = Math.Min(320, (int)view.X - 60);
            const int panelH = 150;

            var panel = new UIPanel();
            panel.Width.Set(panelW, 0f);
            panel.Height.Set(panelH, 0f);
            panel.HAlign = 0.5f;
            panel.VAlign = 0.5f;
            panel.SetPadding(0f);
            panel.BackgroundColor = new Color(34, 42, 60) * 0.94f;
            panel.BorderColor = new Color(90, 110, 150);
            Append(panel);

            var title = new UIText(DiaryStrings.MenuTitle, 1.0f);
            title.Left.Set(16f, 0f);
            title.Top.Set(12f, 0f);
            title.TextOriginX = 0f;
            panel.Append(title);

            var diaryBtn = new UITextPanel<string>(DiaryStrings.ButtonDiary, 0.9f);
            diaryBtn.Left.Set(16f, 0f);
            diaryBtn.Top.Set(56f, 0f);
            diaryBtn.Width.Set(120f, 0f);
            diaryBtn.Height.Set(36f, 0f);
            diaryBtn.SetPadding(4f);
            diaryBtn.OnLeftClick += (_, _) => { DiaryUISystem.Close(); DiaryUISystem.OpenFromNpc(); };
            panel.Append(diaryBtn);

            var guideBtn = new UITextPanel<string>(DiaryStrings.MenuGuide, 0.9f);
            guideBtn.Left.Set(panelW - 136f, 0f);
            guideBtn.Top.Set(56f, 0f);
            guideBtn.Width.Set(120f, 0f);
            guideBtn.Height.Set(36f, 0f);
            guideBtn.SetPadding(4f);
            guideBtn.OnLeftClick += (_, _) => { DiaryUISystem.Close(); AssistantNPC.RequestGuide(Main.LocalPlayer); };
            panel.Append(guideBtn);

            var closeBtn = new UITextPanel<string>(DiaryStrings.Close, 0.9f);
            closeBtn.Left.Set(panelW - 76f, 0f);
            closeBtn.Top.Set(104f, 0f);
            closeBtn.Width.Set(64f, 0f);
            closeBtn.Height.Set(28f, 0f);
            closeBtn.SetPadding(4f);
            closeBtn.OnLeftClick += (_, _) => DiaryUISystem.Close();
            panel.Append(closeBtn);
        }
    }

    // 目录里的单条篇目（标题 + 未读「新」标记 + 选中高亮）
    internal sealed class DiaryEntryElement : UIElement
    {
        private readonly int _id;
        private readonly string _title;
        private readonly bool _unread;
        private readonly bool _selected;
        private readonly Action<int> _onSelect;

        public DiaryEntryElement(int id, string title, bool unread, bool selected, Action<int> onSelect)
        {
            _id = id;
            _title = title;
            _unread = unread;
            _selected = selected;
            _onSelect = onSelect;
            Width.Set(0f, 1f);
            Height.Set(34f, 0f);
        }

        public override void LeftClick(UIMouseEvent evt) => _onSelect(_id);

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            Rectangle dims = GetDimensions().ToRectangle();
            Color bg = _selected
                ? new Color(120, 150, 200)
                : (IsMouseHovering ? new Color(90, 120, 170) : new Color(64, 82, 116));
            spriteBatch.Draw(TextureAssets.MagicPixel.Value, dims, bg);

            Utils.DrawBorderString(spriteBatch, _title, new Vector2(dims.X + 10f, dims.Y + 7f), Color.White);

            if (_unread)
                Utils.DrawBorderString(spriteBatch, DiaryStrings.NewMark, new Vector2(dims.X + dims.Width - 34f, dims.Y + 7f), new Color(255, 220, 130));
        }
    }

    // 日记正文里的配图：按给定宽度等比缩放，随正文 UIList 一起滚动。
    internal sealed class DiaryImageElement : UIElement
    {
        private readonly Texture2D _texture;

        public DiaryImageElement(Texture2D texture, float width)
        {
            _texture = texture;
            float aspect = texture.Height / (float)texture.Width;
            Width.Set(width, 0f);
            Height.Set(width * aspect, 0f);
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            spriteBatch.Draw(_texture, GetDimensions().ToRectangle(), Color.White);
        }
    }

    internal sealed class DiaryUIState : UIState
    {
        private int _selectedId = -1;
        private bool _narrow;            // 小窗口：目录 / 正文两屏切换
        private bool _showDirectory = false; // 仅窄屏模式生效（默认显示正文，可「返回目录」）
        private string _lastSignature = "";
        private UIList? _bodyList;       // 当前正文列表（读取/恢复滚动）
        private UIScrollbar? _bodyScroll;
        private int _bodyEntryId = -1;   // 当前正文列表实际展示的篇目 id（SaveScroll 按它保存，避免写到别的篇）
        private float _pendingScroll = -1f; // 待恢复的篇内滚动比例（-1 = 无）

        public void Prepare() => Rebuild();

        public override void Update(GameTime gameTime)
        {
            string sig = Signature();
            if (sig != _lastSignature)
                Rebuild();
            base.Update(gameTime);
        }

        private string Signature()
        {
            var p = Main.LocalPlayer;
            if (p == null || !p.active) return "";
            Vector2 view = DiaryUISystem.EffectiveViewport();
            var sb = new StringBuilder();
            sb.Append((int)view.X).Append('x').Append((int)view.Y).Append('|'); // 视口变化（缩放/改窗）触发重建
            sb.Append(_showDirectory ? 'd' : 'b').Append('|');
            sb.Append(_selectedId).Append('|');
            foreach (var e in DiaryContent.Entries)
            {
                if (DiarySystem.IsRevealed(p, e.Id))
                    sb.Append(e.Id).Append(DiarySystem.IsRead(p, e.Id) ? 'r' : 'u');
            }
            sb.Append("|last").Append(DiarySystem.LastEntry(p));
            return sb.ToString();
        }

        private void EnsureSelection(Player p)
        {
            if (_selectedId >= 0) return;
            int last = DiarySystem.LastEntry(p);
            if (last >= 0 && DiarySystem.IsRevealed(p, last))
            {
                _selectedId = last;
            }
            else
            {
                var revealed = DiarySystem.RevealedEntries(p);
                if (revealed.Count > 0) _selectedId = revealed[0].Id;
            }
            if (_selectedId >= 0)
                DiarySystem.Select(p, _selectedId); // 标已读 + 记上次位置
        }

        private void Rebuild()
        {
            SaveScroll(); // 替换正文前捕获当前篇目与阅读位置（视口缩放/窄屏切目录等触发重建时不丢）
            _bodyList = null;
            _bodyScroll = null;
            _pendingScroll = -1f;
            RemoveAllChildren();

            var p = Main.LocalPlayer;
            if (p == null || !p.active) return;
            EnsureSelection(p);

            Vector2 view = DiaryUISystem.EffectiveViewport();
            int viewW = (int)view.X, viewH = (int)view.Y;
            _narrow = viewW < 1000;
            int panelW = _narrow ? Math.Min(560, viewW - 40) : Math.Min(860, viewW - 80);
            int panelH = _narrow ? Math.Min(480, viewH - 40) : Math.Min(560, viewH - 80);
            const int titleH = 44;
            const int navH = 44;

            var panel = new UIPanel();
            panel.Width.Set(panelW, 0f);
            panel.Height.Set(panelH, 0f);
            panel.HAlign = 0.5f;
            panel.VAlign = 0.5f;
            panel.SetPadding(0f);
            panel.BackgroundColor = new Color(34, 42, 60) * 0.94f;
            panel.BorderColor = new Color(90, 110, 150);
            Append(panel);

            // 标题栏
            var titleBar = new UIPanel();
            titleBar.Width.Set(panelW, 0f);
            titleBar.Height.Set(titleH, 0f);
            titleBar.SetPadding(0f);
            titleBar.BackgroundColor = new Color(52, 64, 90);
            titleBar.BorderColor = Color.Transparent;
            panel.Append(titleBar);

            var title = new UIText(DiaryStrings.PanelTitle, 1.05f);
            title.Left.Set(16f, 0f);
            title.Top.Set(10f, 0f);
            title.TextOriginX = 0f;
            titleBar.Append(title);

            var closeBtn = new UITextPanel<string>(DiaryStrings.Close, 0.9f);
            closeBtn.Width.Set(64f, 0f);
            closeBtn.Height.Set(30f, 0f);
            closeBtn.Left.Set(panelW - 76f, 0f);
            closeBtn.Top.Set(7f, 0f);
            closeBtn.SetPadding(4f);
            closeBtn.OnLeftClick += (_, _) => DiaryUISystem.Close();
            titleBar.Append(closeBtn);

            // 内容区（标题栏下方；宽屏或窄屏正文时再预留导航栏高度）
            int contentTop = titleH;
            bool hasNav = !_narrow || !_showDirectory;
            int contentH = panelH - titleH - (hasNav ? navH : 0);
            const int dirW = 250;

            if (!_narrow)
            {
                // 宽屏：左目录 + 右正文
                BuildDirectory(panel, 0f, contentTop, dirW, contentH, p);
                BuildBody(panel, dirW + 8f, contentTop, panelW - dirW - 8f, contentH, p);
                BuildNav(panel, false, 0f, panelH - navH, panelW, navH, p);
            }
            else if (_showDirectory)
            {
                BuildDirectory(panel, 0f, contentTop, panelW, contentH, p);
            }
            else
            {
                BuildBody(panel, 0f, contentTop, panelW, contentH, p);
                BuildNav(panel, true, 0f, panelH - navH, panelW, navH, p);
            }

            Recalculate();        // 二次布局：修复 UIText 折行的一帧滞后 + 计算正文滚动范围
            ApplyPendingScroll(); // 恢复篇内滚动位置
            _lastSignature = Signature();
        }

        private void BuildDirectory(UIPanel parent, float left, float top, float width, float height, Player p)
        {
            var dirPanel = new UIPanel();
            dirPanel.Left.Set(left, 0f);
            dirPanel.Top.Set(top, 0f);
            dirPanel.Width.Set(width, 0f);
            dirPanel.Height.Set(height, 0f);
            dirPanel.SetPadding(6f);
            dirPanel.BackgroundColor = new Color(40, 50, 74);
            dirPanel.BorderColor = new Color(70, 88, 122);
            parent.Append(dirPanel);

            var list = new UIList { ListPadding = 4f };
            list.Width.Set(-18f, 1f);
            list.Height.Set(0f, 1f);
            var scroll = new UIScrollbar { HAlign = 1f };
            scroll.Width.Set(16f, 0f);
            scroll.Height.Set(0f, 1f);
            list.SetScrollbar(scroll);
            dirPanel.Append(list);
            dirPanel.Append(scroll);

            var revealed = DiarySystem.RevealedEntries(p);
            foreach (var e in revealed)
            {
                bool unread = !DiarySystem.IsRead(p, e.Id);
                bool selected = e.Id == _selectedId;
                list.Add(new DiaryEntryElement(e.Id, e.Title, unread, selected, SelectEntry));
            }
            list.ViewPosition = 0f;
        }

        private void BuildBody(UIPanel parent, float left, float top, float width, float height, Player p)
        {
            var bodyPanel = new UIPanel();
            bodyPanel.Left.Set(left, 0f);
            bodyPanel.Top.Set(top, 0f);
            bodyPanel.Width.Set(width, 0f);
            bodyPanel.Height.Set(height, 0f);
            bodyPanel.SetPadding(14f);
            bodyPanel.BackgroundColor = new Color(244, 238, 218); // 纸色
            bodyPanel.BorderColor = new Color(120, 104, 78);
            parent.Append(bodyPanel);

            var list = new UIList { ListPadding = 12f };
            list.Width.Set(-18f, 1f);
            list.Height.Set(0f, 1f);
            var scroll = new UIScrollbar { HAlign = 1f };
            scroll.Width.Set(16f, 0f);
            scroll.Height.Set(0f, 1f);
            list.SetScrollbar(scroll);
            bodyPanel.Append(list);
            bodyPanel.Append(scroll);
            _bodyList = list;
            _bodyScroll = scroll;
            _bodyEntryId = _selectedId;

            DiaryEntry? entry = FindEntry(_selectedId);
            if (entry == null)
            {
                list.Add(new UIText(DiaryStrings.Locked, 0.9f) { TextColor = new Color(64, 60, 56), ShadowColor = Color.Transparent, TextOriginX = 0f });
                _pendingScroll = -1f;
                return;
            }

            // 纸页文字单层绘字：去掉 UIText 默认的黑色阴影描边（DrawColorCodedStringShadow 1.5 间距是重边来源），
            // 只保留一层清晰字形。标题深棕、正文深灰、补记棕灰。
            var heading = new UIText(entry.Heading, 1.05f) { TextColor = new Color(90, 60, 30), ShadowColor = Color.Transparent, TextOriginX = 0f };
            heading.Width.Set(0f, 1f);
            heading.IsWrapped = true;
            list.Add(heading);

            float contentW = width - 46f; // 正文/配图可用宽度（bodyPanel 内边距 14×2 + 滚动条预留 18）

            for (int i = 0; i < entry.Blocks.Length; i++)
            {
                var block = entry.Blocks[i];
                var t = new UIText(block.Text, 0.9f)
                {
                    TextColor = block.IsNote ? new Color(112, 88, 62) : new Color(64, 60, 56),
                    ShadowColor = Color.Transparent,
                    TextOriginX = 0f,
                };
                t.Width.Set(0f, 1f);
                t.IsWrapped = true;
                list.Add(t);

                // 紧接本块的配图：按纸页宽度等比缩放，随正文一起滚动
                foreach (var img in entry.Images)
                {
                    if (img.AfterBlock != i) continue;
                    list.Add(new DiaryImageElement(ModContent.Request<Texture2D>(img.Asset, AssetRequestMode.ImmediateLoad).Value, contentW));
                }
            }
            _pendingScroll = DiarySystem.GetScroll(p, _selectedId); // 恢复该篇上次滚动位置（Rebuild 末尾统一应用）
        }

        private void BuildNav(UIPanel parent, bool showBack, float left, float top, float width, float height, Player p)
        {
            var nav = new UIPanel();
            nav.Left.Set(left, 0f);
            nav.Top.Set(top, 0f);
            nav.Width.Set(width, 0f);
            nav.Height.Set(height, 0f);
            nav.SetPadding(6f);
            nav.BackgroundColor = new Color(46, 56, 82);
            nav.BorderColor = Color.Transparent;
            parent.Append(nav);

            float x = 10f;
            if (showBack)
            {
                var back = MakeNavButton(DiaryStrings.BackToDirectory, x, () => { _showDirectory = true; });
                nav.Append(back);
                x += 96f;
            }
            var prev = MakeNavButton(DiaryStrings.Prev, x, () => Step(p, -1));
            nav.Append(prev);
            x += 76f;
            var next = MakeNavButton(DiaryStrings.Next, x, () => Step(p, 1));
            nav.Append(next);
        }

        private UITextPanel<string> MakeNavButton(string text, float left, Action onClick)
        {
            var b = new UITextPanel<string>(text, 0.9f);
            b.Left.Set(left, 0f);
            b.Top.Set(6f, 0f);
            b.Width.Set(66f, 0f);
            b.Height.Set(30f, 0f);
            b.SetPadding(4f);
            b.OnLeftClick += (_, _) => onClick();
            return b;
        }

        private void Step(Player p, int dir)
        {
            var revealed = DiarySystem.RevealedEntries(p);
            int idx = revealed.FindIndex(e => e.Id == _selectedId);
            if (idx < 0) return;
            int ni = idx + dir;
            if (ni < 0 || ni >= revealed.Count) return;
            SelectEntry(revealed[ni].Id);
        }

        private void SelectEntry(int id)
        {
            var p = Main.LocalPlayer;
            if (p == null || !p.active) return;
            if (id == _selectedId)
            {
                if (_narrow) _showDirectory = false; // 窄屏：点中当前篇切到正文
                return;
            }
            SaveScroll(); // 切换前保存当前篇的篇内滚动位置
            _selectedId = id;
            _showDirectory = false;
            DiarySystem.Select(p, id); // 标已读 + 记上次位置（联机发包）
        }

        // 把当前正文的滚动位置折算成 0..1 比例保存（按角色×世界，联机经服务器）。
        // 按 _bodyEntryId（正文实际展示的篇目）保存，避免切篇后把旧列表位置写到新篇。
        internal void SaveScroll()
        {
            var p = Main.LocalPlayer;
            if (p == null || !p.active || _bodyEntryId < 0) return;
            if (_bodyList == null || _bodyScroll == null) return;

            float maxScroll = _bodyScroll.MaxViewSize - _bodyScroll.ViewSize;
            float fraction = maxScroll > 1f ? Math.Clamp(_bodyList.ViewPosition / maxScroll, 0f, 1f) : 0f;
            DiarySystem.SetScroll(p, _bodyEntryId, fraction);
        }

        // 布局稳定后恢复篇内滚动位置（Rebuild 末尾调用）
        private void ApplyPendingScroll()
        {
            if (_pendingScroll < 0f || _bodyList == null || _bodyScroll == null) return;
            float maxScroll = _bodyScroll.MaxViewSize - _bodyScroll.ViewSize;
            _bodyList.ViewPosition = maxScroll > 1f ? Math.Clamp(_pendingScroll, 0f, 1f) * maxScroll : 0f;
            _pendingScroll = -1f;
        }

        private static DiaryEntry? FindEntry(int id)
        {
            foreach (var e in DiaryContent.Entries)
                if (e.Id == id) return e;
            return null;
        }
    }
}
