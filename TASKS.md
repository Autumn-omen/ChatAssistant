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

1. **模组兼容**（设计已定，待开工指令）——让小鲸鱼拥有其他已装模组的知识。
   - **⚠️ 开工前先做「代码结构简洁化」**：① 文案分离（散落三处的 ChatService prompt / AssistantNPC 台词池 / FriendshipSystem Notes 抽成文案模块或读 `人设/` 数据文件）；② ChatService 职责拆分 + GetReplyAsync/GetGuideAsync 去重；③ 小债——好感四档阈值重复两处、ChatInterceptor._mod 死字段、FriendshipData.friendship 注释「0-100」改 300、DetectMilestone 16 连 if 改谓词表。
   - **架构**：统一「知识源适配层」，特性探测（`TryGetMod`）只做一次；每能力一个接口（`IBossProgressSource` / `IRecipeSource` / `ILootSource`），原生兜底 + 三方增强，不撒 `if(装了XX)` 补丁。
   - **软依赖（仅此一个）**：Boss Checklist——`Call("GetBossInfoDictionary", Mod, 版本)` → `downed`/`displayName`/`progression`/`loot`/`dropRateInfo`（参考其 `BossChecklistIntegrationExample.cs`）。
   - **参考实现（不依赖）**：Recipe Browser——它的 `Mod.Call` 是输入型（只有 AddItemCategory/AddItemFilter，无查询接口）；配方读 `Main.recipe[]`，掉落读 `Main.ItemDropsDB.GetRulesForNPCID` + `IItemDropRule.ReportDroprates`（见其 LootCache.cs）。我们零依赖自己实现。
   - **名字解析层**：物品/NPC 多语言名（中文 `it.Name`、英文 `Lang` 查英文文化、内部名 `ModItem.Name`）→ 类型 ID 的双向别名索引。**索引只存内存、不进 prompt**；每次只注入命中项片段（token 与 wiki 同级）；一次最多查 N 个（截断）。汉化模组走 TML 本地化、`it.Name` 自动正确；坑：索引晚建/惰性建，译名与 LLM 记忆不一致时靠英文/内部名兜底 + 模糊匹配。
   - **来源分工**：配方=内省（精确）、掉落=内省（精确）、模组 boss 进度=Boss Checklist、攻略/商店/宝箱/钓鱼=多 wiki + LLM 兜底。
   - **施工顺序**：① Boss Checklist 软依赖 → ② 配方内省 → ③ 掉落内省（单独一轮）→ ④ 多 wiki 路由。
2. 深海秘密剧情（人设文档远期）
