using ChatAssistant.Content;
using Terraria.ModLoader;

namespace ChatAssistant
{
    public class ChatAssistant : Mod
    {
        internal static DeepSeekClient? Client { get; private set; }

        public override void Load()
        {
            Client = new DeepSeekClient();
        }

        public override void Unload()
        {
            Client?.Dispose();
            Client = null;
        }
    }
}
