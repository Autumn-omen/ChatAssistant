using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.ModLoader.Config.UI;
using Terraria.UI;

namespace ChatAssistant.Content
{
    // 本机配置文本输入基类：统一的焦点 / 输入处理（参考 tModLoader 的 UIFocusInputTextField，但用公开 API 自建）。
    // 点击不向上传播事件，避免干扰配置页其他输入框。
    internal abstract class LocalConfigTextElement : ConfigElement<string>
    {
        protected bool Focused;
        protected string _draft = "";
        protected bool _selectAll;
        private int _blinker;
        private int _blinkerState;

        // 点击聚焦时是否全选现有内容（接口地址为 true，密钥为 false）
        protected virtual bool SelectAllOnFocus => false;

        public override void OnBind()
        {
            base.OnBind();
            _draft = Value ?? "";
        }

        public override void LeftClick(UIMouseEvent evt)
        {
            bool wasFocused = Focused;
            Main.clrInput();
            Focused = true;
            if (!wasFocused && SelectAllOnFocus && _draft.Length > 0)
                _selectAll = true;
        }

        public override void RightClick(UIMouseEvent evt)
        {
            _draft = "";
            Value = "";
            Focused = false;
            _selectAll = false;
            Main.clrInput();
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);
            if (!Focused) return;
            if (!ContainsPoint(new Vector2(Main.mouseX, Main.mouseY)) && Main.mouseLeft)
            {
                Focused = false;
                _selectAll = false;
                Main.clrInput();
            }
        }

        protected abstract string BuildDisplay();

        private static bool JustPressed(Keys key)
        {
            return Main.inputText.IsKeyDown(key) && !Main.oldInputText.IsKeyDown(key);
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);

            if (Focused)
            {
                PlayerInput.WritingText = true;
                Main.instance.HandleIME();

                if (_selectAll)
                {
                    // 全选状态：新输入/粘贴替换整个选区，退格清空；只点击不输入则保持原值
                    string input = Main.GetInputText("");
                    if (Main.inputTextEscape)
                    {
                        Main.inputTextEscape = false;
                        Focused = false;
                        _selectAll = false;
                    }
                    else if (JustPressed(Keys.Back))
                    {
                        _draft = "";
                        _selectAll = false;
                        Value = "";
                        Main.clrInput();
                    }
                    else if (!string.IsNullOrEmpty(input))
                    {
                        _draft = input;
                        _selectAll = false;
                        Value = _draft;
                    }
                }
                else
                {
                    string input = Main.GetInputText(_draft);
                    if (Main.inputTextEscape)
                    {
                        Main.inputTextEscape = false;
                        Focused = false;
                        Main.clrInput();
                    }
                    else if (input != _draft)
                    {
                        _draft = input;
                        Value = _draft;
                    }
                }

                if (++_blinker >= 20)
                {
                    _blinker = 0;
                    _blinkerState = (_blinkerState + 1) % 2;
                }
            }

            string display = BuildDisplay();
            if (Focused && _blinkerState == 1) display += "|";

            CalculatedStyle dims = GetDimensions();
            var pos = new Vector2(dims.X + dims.Width - 180f, dims.Y + 6f);

            // 全选高亮：给选中内容画半透明蓝底
            if (_selectAll && _draft.Length > 0)
            {
                Vector2 textSize = FontAssets.ItemStack.Value.MeasureString(_draft);
                var highlight = new Rectangle((int)pos.X - 3, (int)pos.Y - 3, (int)textSize.X + 6, (int)textSize.Y + 6);
                spriteBatch.Draw(TextureAssets.MagicPixel.Value, highlight, new Color(70, 140, 255, 180));
            }

            Utils.DrawBorderString(spriteBatch, display, pos, Focused ? Color.White : Color.Gray);
        }
    }

    // 接口地址：明文显示，点击全选，便于直接粘贴替换
    internal class EndpointElement : LocalConfigTextElement
    {
        protected override bool SelectAllOnFocus => true;

        protected override string BuildDisplay()
        {
            if (_draft.Length == 0)
                return Focused ? "输入接口地址" : "未配置（点按输入）";
            return _draft;
        }
    }

    // 密钥：编辑态用 • 遮挡，非编辑态只显示状态
    internal class ApiKeyElement : LocalConfigTextElement
    {
        protected override string BuildDisplay()
        {
            if (Focused)
                return _draft.Length == 0 ? "输入新密钥" : new string('•', _draft.Length);
            return _draft.Length == 0 ? "未配置（点按输入）" : "已配置（点按更换，右键清除）";
        }
    }
}
