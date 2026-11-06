using Terraria.ModLoader;

namespace ChatAssistant.Content
{
    // Boss 知识的数据来源挂载点：PostAddRecipes 是加载流程最后一步，
    // 此时所有模组（含 Boss Checklist 及独立汉化包）都已注册完毕，适合做 TryGetMod + Call。
    public class BossKnowledgeSystem : ModSystem
    {
        public override void PostAddRecipes() => BossKnowledge.Initialize();
    }
}
