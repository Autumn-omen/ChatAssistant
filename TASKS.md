# TASKS — 活任务清单

> 接下来做什么。每轮施工前先在这里写 plan（做什么/怎么做/怎么算完成）→ 等确认 → 施工 → 更新 LOG。

## 已完成

- 第一轮：全局聊天拦截 spike ✅
- 第二轮：LLM 客户端（DeepSeek）+ 配置 ✅
- 第三轮：查询层（游戏实时状态）✅
- 第四轮：城镇 NPC 实体 + 对话框私聊通道 ✅
- 第五轮：会话管理（多轮上下文 + 判断接话）✅
- 第六轮：NPC 形象与人设（小鲸鱼）✅
- 第八轮：wiki 接入（Lv1 按需检索，[WIKI:] 令牌协议）✅（游戏内验证通过：中文 wiki 检索、闲聊不触发、开关生效）
- 第九轮：联机消息路由（对话框私聊定向回发）✅（联机验证通过：私聊定向/全房广播/会话独立/客户端免 key）
- 第十轮：好感度系统（全量版）✅（游戏内验证通过；含迭代：人设化提示/渔夫送礼按钮/雷暴大风台词/角色×世界分桶）
- 第十一轮：行走/坐下/跳跃动画接入 + 人设结合 ✅ 施工完成，待游戏内人眼验证
- 第十二轮：历史持久化 + 对话菜单（冒险指南）+ 白米饭委托 ✅（游戏内验证通过；含迭代：随机委托/4-7 天间隔/血肉墙里程碑/上限 300 档位均分/好感显示/蓝色文字/测试指令）
- 增量迭代：成长里程碑（16 个）+ 每个 boss 专属首杀台词 + 状态理解细化（装备进度吐槽）✅ 施工完成，待游戏内验证
- 动画重做接入（新透明底素材，26 帧）✅ 施工完成，待游戏内验证朝向

---

## 待做（后续）

1. **模组兼容**（进行中）——让小鲸鲸拥有其他已装模组的知识。
   - ✅ 前置「代码结构简洁化」已完成（2026-10-30）：文案集中 `PersonaTexts.cs`、ChatService 拆分去重、好感阈值统一、里程碑谓词表、名字统一「小鲸鲸→小鲸鱼」。
   - **架构**：统一「知识源适配层」，特性探测（`TryGetMod`）只做一次；每能力一个接口（`IBossProgressSource` / `IRecipeSource` / `ILootSource`），原生兜底 + 三方增强，不撒 `if(装了XX)` 补丁。
   - **软依赖（仅此一个）**：Boss Checklist——`Call("GetBossInfoDictionary", Mod, 版本)` → `downed`/`displayName`/`progression`/`loot`/`dropRateInfo`。
   - **参考实现（不依赖）**：Recipe Browser——配方读 `Main.recipe[]`，掉落读 `Main.ItemDropsDB.GetRulesForNPCID` + `IItemDropRule.ReportDroprates`。零依赖自己实现。
   - **名字解析层**：物品/NPC 多语言名（中文 `it.Name`、英文 `Lang` 查英文文化、内部名 `ModItem.Name`）→ 类型 ID 双向别名索引。只存内存不进 prompt；每次只注入命中项片段；一次最多查 N 个。汉化模组走 TML 本地化自动正确；译名与 LLM 记忆不一致靠英文/内部名 + 模糊匹配兜底。
   - **来源分工**：配方=内省（精确）、效果=内省 tooltip（精确）、掉落=内省（精确，`Main.ItemDropsDB`，boss 与普通怪通吃、含宝藏袋展开）、模组 boss 进度=Boss Checklist、攻略/背景文案=多 wiki（可配置 mod→wiki 表，来源暂搁置）+ LLM 兜底。
   - **施工顺序**：① 名字解析层 + 配方内省 + tooltip 效果内省 ✅（c3245a6）→ ② Boss Checklist 软依赖 ✅（b1e4408）→ ③ 掉落内省 ✅ 施工完成、待游戏内验证（2026-11-06）→ ④ 多 wiki 路由（可配置表）。

   **本轮 plan（第三块：掉落内省）—— ✅ 施工完成（2026-11-06），待游戏内验证**
   - 做什么：让小鲸鲸精确答「任意怪/boss 掉什么、掉率多少」——用 `Main.ItemDropsDB` 内省（原版模组通吃、boss 与普通怪通吃、自动展开 boss 宝藏袋内容）；boss 掉落统一改走这里，`[BOSS:]` 删掉落段只留 boss 元信息。
   - 怎么做（API 已用 BossChecklist BossTracker + ilspycmd 核对）：
     1. 新增 `NpcKnowledge.cs`（仿 ItemKnowledge）：NPC 名索引（惰性构建——`Lang.GetNPCNameValue(type)` 中文名 + `NPCLoader.GetNPC(type).Name` 内部名 + 所属 mod），精确+前缀模糊匹配。
     2. 掉落内省 `GetDrops(npcId)`：`Main.ItemDropsDB.GetRulesForNPCID(npcId, false)` 逐条 `rule.ReportDroprates(drops, new DropRateInfoChainFeed(1f))`；再把结果里的 boss 宝藏袋（`ItemID.Sets.BossBag[itemId]`）用 `GetRulesForItemID` 展开合并。渲染时跳过袋本身与硬币（`ItemID.Sets.CommonCoin`）。
     3. 掉率渲染 `dropRate×100%`、条件 `cond.GetConditionDescription()`、堆叠 `×min~max`——从 `BossKnowledge.RenderDrops` 迁到 `NpcKnowledge`（唯一掉落渲染处，不重复）。
     4. 令牌 `[DROP:怪物名]`：ChatService 加分发（仿 `[ITEM:]`/`[BOSS:]`），命中注入掉落卡。
     5. `[BOSS:]` 瘦身：`BossEntry` 删 `DropRateInfo/Loot/TreasureBag/Relic` 字段与解析，`BuildBossCard` 删掉落/宝藏袋/圣物段，只留名字/所属 mod/是否击败/进度/召唤条件。
     6. 指令重路由：`BossInstruction` 改为「boss 是否击败/进度/召唤 → [BOSS:]；boss 掉落 → [DROP:]」；新增 `DropInstruction`「怪/boss 掉落 → [DROP:怪物名]」；`WikiInstruction` 补「掉落用 [DROP:]」。
     7. 调试命令 `/drop <怪物名>` 查掉落卡、`/npcfind <子串>` 找 NPC 名。
   - 怎么算完成：问一个普通怪 + 一个 boss 的掉落能精确答出（boss 含宝藏袋内容）；`/drop` 出掉落卡；`[BOSS:]` 仍能答「打过没/怎么召唤」；`dotnet build` 0 错误 0 警告。

2. 深海秘密剧情（人设文档远期）
