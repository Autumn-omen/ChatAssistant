# LOG — 施工记录

> 怎么一步步变成现在。每轮施工后追加，不动历史。

## 2026-10-22 · 第一轮：全局聊天拦截 spike —— ✅ 通过

### 做了什么
- 搭最小 mod 骨架：`csproj`(net8.0) + `build.txt` + `description.txt` + 入口 `ChatAssistant` + 钩子 `Content/ChatInterceptor.cs`
- 钩子：`On_SayChatCommand.ProcessIncomingMessage`（参考 TCR-TerrariaChatRelay 的成熟写法）
- 行为：拦截所有普通聊天 → 日志记 `[SPIKE]` → 回一条 `[测试回话]`

### 关键决策与踩坑
- **mod 名来自文件夹名**：`mod/` 根 → 打包成 `mod.tmod`，改 `mod/ChatAssistant/` 子文件夹后得到 `ChatAssistant.tmod`
- **`IsCommand()` 不是 tModLoader API**：是 AlienBloxChat 自写扩展，改走 `On_SayChatCommand` 钩子
- 构建：`dotnet build`，csproj `import ModSources/tModLoader.targets`（shim → `tMLMod.targets`）

### 验证
- 单机聊天框打字 → `[测试回话]` 出现 ✅

---

## 2026-10-22 · 第二轮：LLM 客户端（DeepSeek）+ 配置 —— ✅ 通过

### 做了什么
- `ChatAssistantConfig.cs`：ServerSide ModConfig（BaseEndpoint/ApiKey/Model/超时/verbose），key 支持环境变量兜底
- `DeepSeekClient.cs`：OpenAI 兼容 HTTP 客户端，参考 terrar.ai `XAIClient`（MIT）
- `ChatInterceptor` 接入：聊天 → 异步调 DeepSeek → 绿色 `[小助手] …` 回显
- key 写入 `ModConfigs/ChatAssistant_ChatAssistantConfig.json`（不在 git 仓库）

### 关键决策与踩坑
- `[Tooltip]` 已废弃 → 去掉
- `[Header("DeepSeek 接口")]` 带空格 → 运行期异常致 mod 被禁用 → 去掉 Header
- DeepSeek 把 `deepseek-chat` 路由到 `deepseek-flash`，不影响解析

### 验证
- API 冒烟测试 + 游戏内回复 ✅

---

## 2026-10-22 · 第三轮：查询层（游戏实时状态）—— ✅ 通过

### 做了什么
- `GameState.cs`（只读查询层）：玩家（坐标/群系/血魔/防御/背包/装备/buff）、世界（时间/天气/月相/难度/boss/事件）、附近（NPC/怪物/掉落）
- `ChatInterceptor`：调 LLM 前现取状态注入 system prompt

### 关键决策与踩坑
- **`HttpClient.Timeout` 只能发第一次请求前改一次** → 第二问报错；改用每次请求独立 CTS 超时
- `DD2Event`/`Sandstorm` 需 `using Terraria.GameContent.Events`；`GameModeID` 无 `Journey`（数值=3）
- 群系判断从"一票否决"改为"深度层+邪恶/神圣+基础群系+微群系"组合（修"雪原地下"答不准）
- 「第几天」字段没确认，本轮暂缺

### 验证
- 连续多问正常回复 ✅

---

## 2026-10-22 · 第四轮：城镇 NPC 实体 + 对话框通道② —— ✅ 通过

### 做了什么
- `AssistantNPC.cs`（城镇 NPC，`townNPC=true` + `[AutoloadHead]`）、`AssistantNPCSpawner.cs`（开局自动生成）
- `ChatService.cs`（两通道共用 LLM 调用 + QueueMainThread）、`DialogBoxHandler.cs`（对话框私聊）
- PIL 生成占位精灵图

### 关键决策与踩坑
- 开局自带 = 出生点自动生成；单帧静态精灵
- **双回复**：对话框打字同时触发全局通道 → `IsTalkingToOurNpc` 跳过全局通道
- 线程安全：`Main.QueueMainThreadAction` 回主线程改 UI

### 验证
- NPC 开局出现、对话框私密回复 ✅

---

## 2026-10-22 · 第五轮：会话管理（多轮上下文 + 判断接话）—— ✅ 通过

### 做了什么
- `SessionManager.cs`：按玩家存最近 10 轮历史（内存）
- `ChatService.GetReplyAsync` 带历史调 LLM；全局通道追加"判断接话"提示
- 全局通道：LLM 不接话回 `[SKIP]` 令牌 → 代码检测到不广播、不显示、不记历史
- NPC 名字写进提示词，玩家叫「小助手」强制回应（漏回可叫回来）
- 对话框通道：点名即回，同样带历史

### 关键决策与踩坑
- **"让 LLM 输出空"不可靠**（常回占位符）→ 改用 `[SKIP]` 令牌 + 代码检测
- 历史按 playerId（whoAmI）键，内存存储，重启清空（持久化待补）

### 验证
- 多轮上下文能接上 ✅
- 无关闲聊静默、叫名字能叫回 ✅

### 遗留
- 历史不落盘（重启清空）；NPC 本地化名字、正式精灵图待做
