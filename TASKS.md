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
   - **施工顺序**：① 名字解析层 + 配方内省 + tooltip 效果内省 ✅（c3245a6）→ ② Boss Checklist 软依赖 ✅（b1e4408）→ ③ 掉落内省 ✅（70d65b6）→ ④ 多 wiki 路由 ✅ 施工完成、待游戏内验证（2026-11-06）。

   **本轮 plan（第四块：多 wiki 路由）—— ✅ 施工完成（2026-11-06），待游戏内验证**
   - 做什么：让 `[WIKI:]` 检索按「搜索词属于哪个 mod」路由到对应 wiki（如 Calamity 物品/boss → Calamity wiki），没配到/歧义/原版 → 回退 vanilla 中文 wiki（当前行为）+ LLM 兜底。
   - 怎么做：
     1. 配置 `ChatAssistantConfig` 加 `ModWikiMap`（string，默认空）：格式 `内部mod名=wiki_api.php地址`，多条用 `;` 分隔；`GetModWikiUrl(modName)` 解析（OrdinalIgnoreCase）。
     2. `WikiClient.QueryAsync` 改为接受 `baseUrl` 参数（默认 `WikiBaseUrl`），原搜索/摘要逻辑不变。
     3. 新增 `WikiRouting.ResolveWikiUrl(query)`：用 Item/Npc/Boss 名字解析检测「唯一非原版 mod」——命中且表里配了该 mod → 该 mod 的 URL；否则 → vanilla URL。
     4. ChatService 的 wiki 分支：`TryParseWikiToken` 后先 `ResolveWikiUrl(query)` 再 `QueryAsync(query, url)`。
     5. 调试命令 `/wiki <搜索词>`：显示检测到的 mod + 路由到的 URL（便于核对内部 mod 名与路由，无需真实 wiki 即可验证检测）。
   - 怎么算完成：配一条 `CalamityMod=https://...` 后，问 Calamity 物品/boss 攻略命中 Calamity wiki；不配/歧义/原版仍查 vanilla；`/wiki <名字>` 正确显示 mod 与 URL；`dotnet build` 0 错误 0 警告。

2. 深海秘密剧情（人设文档远期）
