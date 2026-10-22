using ChatAssistant.Content;
using Terraria.ModLoader;

namespace ChatAssistant
{
    public class ChatAssistant : Mod
    {
        internal static DeepSeekClient? Client { get; private set; }
        internal static WikiClient? Wiki { get; private set; }

        public override void Load()
        {
            Client = new DeepSeekClient();
            Wiki = new WikiClient();
        }

        public override void Unload()
        {
            Client?.Dispose();
            Client = null;
            Wiki?.Dispose();
            Wiki = null;
        }
    }
}
