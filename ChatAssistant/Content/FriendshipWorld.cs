using System.Collections.Generic;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ChatAssistant.Content
{
    // 世界级好感度存储：按角色名分桶，实现「角色×世界」组合独立。
    // 存世界存档（.twld）——换世界各角色从 0 起；同世界换角色各读各的桶。
    // 权威数据只在服务器/单机；联机客户端的 ByCharacter 为空，台词分级用 FriendshipPlayer.clientFriendship 副本。
    public class FriendshipWorld : ModSystem
    {
        public Dictionary<string, FriendshipData> ByCharacter = new();

        public FriendshipData GetData(string characterName)
        {
            if (!ByCharacter.TryGetValue(characterName, out var data))
            {
                data = new FriendshipData();
                ByCharacter[characterName] = data;
            }
            return data;
        }

        public override void SaveWorldData(TagCompound tag)
        {
            var list = new List<TagCompound>();
            foreach (var (name, data) in ByCharacter)
            {
                var t = data.SerializeData();
                t["name"] = name;
                list.Add(t);
            }
            tag["friendships"] = list;
        }

        public override void LoadWorldData(TagCompound tag)
        {
            ByCharacter.Clear();
            if (tag.TryGet("friendships", out List<TagCompound> list))
            {
                foreach (var t in list)
                {
                    string name = t.GetString("name");
                    ByCharacter[name] = FriendshipData.Load(t);
                }
            }
        }
    }
}
