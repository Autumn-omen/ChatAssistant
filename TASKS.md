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
   - **来源分工**：配方=内省（精确）、效果=内省 tooltip（精确）、boss 掉落=本轮先走 Boss Checklist 的 loot/dropRateInfo、其余掉落=内省（精确，第③步）、模组 boss 进度=Boss Checklist、攻略/背景文案=多 wiki（可配置 mod→wiki 表，来源暂搁置）+ LLM 兜底。
   - **施工顺序**：① 名字解析层 + 配方内省 + tooltip 效果内省 ✅（commit c3245a6）→ ② Boss Checklist 软依赖 ✅ 施工完成、待游戏内验证（2026-11-06）→ ③ 掉落内省 → ④ 多 wiki 路由（可配置表）。

   **本轮 plan（第二块：Boss Checklist 软依赖）—— ✅ 施工完成（2026-11-06），待游戏内验证**
   - 做什么：让小鲸鲸拥有已装模组的 boss 知识——哪些 boss、打过没有、进度层级、掉什么/掉率、怎么召唤；原版 boss 的「已击败」列表也统一改走这一层（装了 Boss Checklist 用它的全量数据，没装则回退现有硬编码，行为不变）。
   - 怎么做（API 已用 BossChecklist 源码核对，细节见本轮 LOG）：
     1. 新增 `BossKnowledge.cs`（仿 ItemKnowledge）：boss 名索引 + 数据来源抽象。来源接口 `IBossSource` 两个实现——`NativeBossSource`（现有硬编码原版 downed，兜底）+ `BossChecklistSource`（软依赖增强）；特性探测 `TryGetMod("BossChecklist")` 只做一次。
     2. `BossChecklistSource`：在 `PostAddRecipes()` 里 `Call("GetBossInfoDictionary", Mod, "1.6")` → `Dictionary<string, Dictionary<string, object>>`；内层键 `key / modSource / displayName(LocalizedText) / progression(float) / downed(Func<bool>) / isBoss / isMiniboss / isEvent / npcIDs / spawnInfo(Func<LocalizedText>) / spawnItems / treasureBag(int) / relic(int) / dropRateInfo(List<DropRateInfo>) / loot(List<int>) / collectibles(List<int>)`。
     3. `DropRateInfo`（`Terraria.GameContent.ItemDropRules`）字段：`itemId / stackMin / stackMax / dropRate(float 0~1) / conditions(List<IItemDropRuleCondition>)`。掉率渲染 `dropRate×100%`；条件文案用 `cond.GetConditionDescription()`（不手写枚举白名单）。
     4. boss 名解析：别名 = `displayName.Value`（当前语言名）+ `key`（内部名），精确 + 前缀模糊匹配（复用 ItemKnowledge 的匹配策略，但对象是 boss）。
     5. 令牌 `[BOSS:名字]`：ChatService 加分发（仿 `[ITEM:]`），命中注入 boss 卡：名字 / 所属 mod / 是否击败 / 进度层级 / 掉落（物品名+掉率+条件，含 treasureBag/relic 标注）/ 召唤条件（spawnInfo）。
     6. `GameState`「已击败 boss」改走 `BossKnowledge`（BC 有则全量含模组 boss、名字带所属 mod；无则回退硬编码）。
     7. 调试命令 `/boss <名字>` 查单个 boss 卡、`/bossdown` 列已击败 boss。
   - 怎么算完成：在装了 Boss Checklist + 至少一个模组 boss 的档里，问「XX 掉什么 / 打过没」能精确答出；`/bossdown` 能列出模组 boss；不装 Boss Checklist 时原版 boss 列表行为不变；`dotnet build` 0 错误 0 警告。

2. 深海秘密剧情（人设文档远期）
