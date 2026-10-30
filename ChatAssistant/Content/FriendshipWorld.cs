using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ChatAssistant.Content
{
    // 世界级好感度存储：按角色名分桶，实现「角色×世界」组合独立。
    // 存世界存档（.twld）——换世界各角色从 0 起；同世界换角色各读各的桶。
    // 权威数据只在服务器/单机；联机客户端的 ByCharacter 为空，台词分级用 FriendshipPlayer.clientFriendship 副本。
    // 另维护 worldDay（游戏天数，天亮切换累计），供委托间隔判断。
    public class FriendshipWorld : ModSystem
    {
        public Dictionary<string, FriendshipData> ByCharacter = new();

        public int worldDay; // 游戏天数（mod 加载后累计）
        private bool _prevDayTime;

        public FriendshipData GetData(string characterName)
        {
            if (!ByCharacter.TryGetValue(characterName, out var data))
            {
                data = new FriendshipData();
                ByCharacter[characterName] = data;
            }
            return data;
        }

        // 清空本世界所有角色的数据（聊天记录 + 好感/里程碑/委托等状态）
        public void ClearAll()
        {
            ByCharacter.Clear();
        }

        // 天亮（夜晚→白天）即新的一天，累计游戏天数
        public override void PostUpdateWorld()
        {
            if (Main.dayTime && !_prevDayTime)
                worldDay++;
            _prevDayTime = Main.dayTime;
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
            tag["worldDay"] = worldDay;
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
            worldDay = tag.TryGet("worldDay", out int wd) ? wd : 0;
            _prevDayTime = Main.dayTime;
        }
    }
}
