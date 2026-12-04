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

---

## 2026-10-22 · 第六轮：NPC 形象与人设（小鲸鱼）—— ✅ 通过

### 做了什么
- 名字定「小鲸鱼」；人设注入 system prompt（深海鲸鱼少女女仆、贪吃/天然呆/傲娇、口头禅、说话风格、不编造）；回复前缀 `[小鲸鱼]`
- 身体精灵：用户全身照 → 泛洪抠图（只保留最大连通块，丢小字）→ 40×56（官方帧规格）
- 头像：用户「头像照（新版）」→ 22×22 带深色描边（原版风格）
- 本地化：NPC 显示名「小鲸鱼」+ 配置标签中文
- 人设文件（`人设/人设.txt` + 参考图）拷贝进工作区

### 关键决策与踩坑
- 名字三选一（哦鲸鲸 / 鲸吃白饭～ / 自定义）→ 用户定「小鲸鱼」
- 官方 NPC 精灵规格实测：身体 40×1400（25 帧竖排、每帧 40×56，16 行走 + 9 坐/聊）；头像官方 16×16（22×22 亦可用）
- 帧尺寸机制：`npc.frame` = 贴图宽 ×（贴图高 ÷ 帧数），单帧贴图全图即一帧
- **新版 tModLoader 本地化命名**：非英文本地化文件必须与英文模板同名格式（`zh-Hans_Mods.ChatAssistant.hjson`）；`zh-Hans.hjson` 会被改名 `.legacy` 不加载
- 盲裁头像多次偏差（本环境看不了图片）→ 最终用用户自制头像照

### 验证
- 身体精灵、带描边头像、名字、人设说话风格 ✅

### 遗留
- 行走动画 16 帧已就绪（2×8 帧 + 编号），未接入（需拼 25 帧表）
- 当前仍是单帧静态（无行走动画）

---

## 2026-10-22 · 第七轮：行走动画接入（尝试）—— ⏸ 回退

### 做了什么
- 尝试接入行走动画：自动提取 2×8 帧 → 逐帧适配 40×56 → 拼 25 帧精灵表 → `AnimationType=NPCID.Guide`
- 用户手动裁剪 16 帧后再试

### 结论：回退到静态站姿
- **素材比例不一致**：源图两行角色高度 163 vs 125；用户手动裁剪 16 帧缩放 279~363 不等
- 导致：走路忽大忽小、脚离地（鲸鱼尾巴在部分帧低于脚底）
- 本环境**看不了图片**，纯像素分析无法盲调对齐

### 遗留（待补充素材）
- 需一张**比例一致的 16 帧精灵表**（一张图、角色大小统一、脚底对齐），拿到后直接套用即可

---

## 2026-10-22 · 第八轮：wiki 接入（Lv1 按需检索）—— ✅ 通过

### 做了什么
- 触发方式定 **[WIKI:] 令牌协议**（用户拍板）：与 [SKIP] 同构——LLM 涉及游戏知识且不确定时输出 `[WIKI:搜索词]`
- `WikiClient.cs`：MediaWiki API 客户端（与 DeepSeekClient 同构），搜 top1 → 取引言摘要（extracts/exintro/explaintext），失败/无结果返回 null 并记日志；独立 15 秒超时快速失败
- `ChatService.GetReplyAsync` 编排：第一轮带 WikiInstruction → 检测令牌 → 检索 → 第二轮带 wiki 资料（不再给指令，防循环）→ 中间令牌不记历史 → 第二轮仍输出令牌则兜底话术
- 配置：EnableWiki（默认开）+ WikiBaseUrl（默认 terraria.wiki.gg/api.php），中英本地化标签
- SPEC 宪法更新：知识分工加 wiki 兜底；非目标改「不做本地 wiki 索引/预下载」；组件列表加「wiki 检索客户端」
- **DeepSeekClient 一行未动**（令牌是普通文本，无需 tools 改造——这正是选令牌协议的原因）

### 关键决策与踩坑
- 弃 function calling：deepseek-chat/deepseek-reasoner 已于 2026-07-24 弃用，V4 模型有 reasoning_content 迁移坑；令牌协议零兼容风险
- wiki API 实测：`prop=extracts&exintro=1&explaintext=1` 直接返回纯文本引言（如泰拉之刃的武器描述），无需解析 HTML
- wiki 挂/无结果 → 注入「没查到，凭已有知识回答，不编造」兜底提示，不打断对话

### 验证
- `dotnet build` 0 警告 0 错误 ✅
- 游戏内人眼验证通过（用户确认）：问「泰拉之刃怎么获得」先查中文 wiki 再答、闲聊/游戏状态问题不触发检索、关 EnableWiki 行为如旧 ✅

### 修正：检索源切中文 wiki（terraria.wiki.gg/zh）
- 用户指出中文 wiki 是 `terraria.wiki.gg/zh/` → 实测：zh 端点 + 中文搜索词命中「泰拉之刃」条目、extract 返回纯中文引言；英文端点搜中文词基本不可用（只命中粤语页面）
- 改：WikiBaseUrl 默认值 → `/zh/api.php`；WikiInstruction 搜索词改「中文官方名」；注入模板不再提「照抄英文原文」
- zh wiki 有重定向（「泰拉之刃」→「泰拉刃」正名），代码已带 `redirects=1` 自动跟上
- ⚠️ 若游戏里已保存过旧默认配置（ModConfigs 的 WikiBaseUrl 已落盘英文端点），需在游戏内手动改回中文端点，或删除 ModConfigs/ChatAssistant_ChatAssistantConfig.json 重置

---

## 2026-10-22 · 第九轮：联机消息路由（对话框私聊定向回发）—— ✅ 通过

### 做了什么
- 通道② 联机改造：客户端提问经 ModPacket 发服务器 → 服务器集中调 LLM → 回复定向回发提问者
- `ChatAssistant.HandlePacket` + 包协议（byte 类型：0=提问 C→S，1=回复 S→C）+ string 正文
- 服务器收提问：按包 whoAmI（服务器视角）取玩家 → `GameState.BuildSummary` → `GetReplyAsync(judge:false)` → `Send(toClient)` 定向回发
- 客户端收回复：回主线程 → 仍在跟小鲸鱼对话才写 npcChatText（防玩家已关框）
- `DialogBoxHandler`：MultiplayerClient 发提问包；单机/host&play 保持本地直调
- 通道①、SessionManager 未动（会话按服务器 whoAmI 键，已满足按玩家区分）

### 关键决策与踩坑
- 联机下 talkNPC 是客户端状态、服务器不可见——但对话框打字不走全局聊天管道、不会发服务器，所以通道① 在服务器端不会双触发，无需跳过逻辑
- 旧问题：客户端本地调 LLM → 每台机器都得直连 API、历史存本地（客户端 whoAmI 恒 0，易串）→ 统一收口服务器
- ModPacket 是 TML 标准机制：`Send()` 无参=发服务器；`Send(toClient)`=定向，未自造轮子

### 验证
- `dotnet build` 0 警告 0 错误 ✅
- 联机人眼验证通过（本机双开 host+client，用户确认）：对话框私聊只提问者可见、全局聊天全房广播、两玩家会话互不串、客户端免 key ✅
- 双开方式：Steam 启动实例 1；实例 2 绕过 Steam 直接跑 `start-tModLoader.bat`（安装目录里没有 exe，入口是 tModLoader.dll）

---

## 2026-10-22 · 小修正：NPC 开场台词（GetChat）

- 用户反馈：点开对话框时小鲸鱼无任何话语。原因：`AssistantNPC` 没覆写 `GetChat()`（原版城镇 NPC 点开对话框的开场台词机制）
- 修：覆写 `GetChat()`，按世界状态分池（血月/下雨/夜晚/默认）随机一句，语气走人设（贪吃/天然呆/傲娇），共 14 句
- 验证：build 通过，待游戏内确认点开对话框有随机开场白、血月/下雨/夜晚有对应状态台词

---

## 2026-10-22 · 第十轮：好感度系统（全量版）—— ✅ 通过

依据用户设计文档 `桌面\人设\鲸吃白饭_NPC好感度系统设计方案.txt`（NPC 名统一按项目定案「小鲸鱼」）。拍板：全量版（含送礼/Boss 首杀/探索全接）、每日+1 两通道任一都算、数值临时显示。

### 做了什么
- `FriendshipPlayer : ModPlayer`：好感度 0-100 + 每日日期标记 + boss 已奖励集合 + 探索已奖励集合 + 当日送礼次数；SaveData/LoadData 持久化（TagCompound，旧存档缺键容错）
- `FriendshipSystem`（静态统一入口）：AddFriendship（截断 0-100、发数值提示、联机同步副本）；TryDailyChat / TryBossReward / TryBiomeReward / TryGift（各带防刷）
- `FriendshipEvents : GlobalNPC`：服务器端 boss 死亡 → 所有未领取该 boss 的在线玩家 +8
- 接线：每日聊天=GetChat 点开 + 全局聊天回应（ChatInterceptor）两处，日期去重；探索=PostUpdate 客户端 Zone 检测（10 区域）；送礼=手持食物点开对话框自动收下（渔夫收任务鱼机制）
- 送礼规则：只收食物（ItemID.Sets.IsFood），按 buff 档位 WellFed3 +3 / WellFed2 +2 / 其他 +1，每日上限 3 次
- 等级联动：GetChat 开场白按四等级分池（12 句，文档例句入池）；LLM 语气经 LevelPersona 注入 system prompt（初识生疏→挚友撒娇）
- 包协议扩展：type 2 好感同步 S→C（数值+提示）、type 3 好感事件 C→S（每日聊天/探索/送礼/进世界请求同步）
- 数值提示：每次变化「小鲸鱼好感 +n（x/100，等级名）」（临时显示，验证后按需去掉）
- SPEC：非目标改「不做入住/自建住房 UI」，目标与组件各加好感度条目

### 关键决策与踩坑
- **送礼交互零新 UI**：点开对话框时若手持食物自动收下（原版渔夫收任务鱼同款机制）；泰拉瑞亚无米饭物品 → 用户定：任意食物、按 buff 档位分 1/2/3
- 联机权威策略：变化只在服务器执行；客户端副本经 type 2 同步供 GetChat 分级；进世界时主动请求同步（否则客户端副本为 0 台词分级不准）
- host&play 提示不依赖网络回环：player == Main.LocalPlayer 时本地直接显示
- 探索检测客户端本地（Zone 标志客户端可靠）；本地先记标记防每帧重复发包，服务器权威去重兜底
- 送礼台词作为 GetChat 返回值（单机/host），避免被开场白覆盖；联机走 type 1 回复包
- 编译期小错：ChatService 误用 EffectiveLevel → 属性名实际是 Level（内部已按 EffectiveFriendship 计算）

### 验证
- `dotnet build` 0 警告 0 错误 ✅
- 游戏内人眼验证通过（用户确认）：每日/首杀/探索/送礼各事件加分与提示、送礼按钮、进阶羁绊文本、角色×世界分桶隔离、重进世界数据保留、LLM 语气随等级变化 ✅

### 迭代（用户反馈 4 点）
1. **送礼改渔夫同款**：不再限手持——点开对话框时自动收下背包任意位置的食物（手持优先，其次主背包第一格）
2. **提示文本按事件源人设化**：每日聊天/Boss 首杀/探索/送礼各 3 句随机（如送礼「小鲸鱼收到了你的礼物，非常感谢你！！」），数值拼接在句尾
3. **进阶羁绊文本**：等级提升时提示追加第二行（如升熟悉「小鲸鱼和你的羁绊更深刻了……」、升伙伴/挚友各一句）
4. **天气/时间台词丰富**：血月/下雨/夜晚各 5 句，新增日食、满月池各 3 句，白天按等级每级 4 句；优先级：血月 > 日食 > 满月 > 下雨 > 夜晚 > 白天等级池

### 迭代 2（用户反馈）
1. **送礼改对话框按钮提交（渔夫任务按钮同款）**：`SetChatButtons` 加「送礼」按钮，点按钮才收（不再点开对话框自动收）；没食物时回「你好像没有带吃的来哦……」
2. **新增雷暴、大风天台词池**（各 3 句）。API 确认过程：WebFetch/镜像全不通 → 本地反编译 tModLoader.dll（装 ilspycmd 8.2，NuGet 直连）→ 确认 `Main.IsItStorming`（雷暴）与 `Main.IsItAHappyWindyDay`（大风天）；`Main.thunderDistance` 只是雷声音效距离，不可作雷暴判定。优先级：血月 > 日食 > 雷暴 > 满月 > 大风天 > 下雨 > 夜晚 > 白天等级池

### 迭代 3：好感度改为（角色×世界）组合独立
- 用户澄清需求：角色和角色独立、角色和世界也独立（不是全体共享的世界绑定）
- 数据从 `FriendshipPlayer`（角色存档 .plr）迁到 `FriendshipWorld : ModSystem`（世界存档 .twld）内**按角色名分桶**的字典：`Dictionary<角色名, FriendshipData>`——同世界换角色各读各的桶；同角色换世界从 0 起、回原世界数据还在
- 新增 `FriendshipData : TagSerializable`（数值+标记+序列化）；FriendshipPlayer 精简为客户端辅助（探索会话标记 + 数值同步副本），无存档字段
- 角色标识：player.name（TML 无现成角色唯一 ID——反射确认 CharacterFileID 不存在、FileMetadata 无 Id、RemoteClient 无角色文件信息；角色名全端同步可用）
- 触发点接线不变，只是数据落点变；SPEC「按玩家存档防刷」→「按（角色×世界）分桶存档防刷」
- 旧角色存档里的好感度作废（验证期数据，无损失）

---

## 2026-10-22 · 收尾小修正：mod 命名与图标

- mod 显示名「聊天助手」→「哦，鲸鲸」（build.txt displayName + 配置页标题同步），internal 名不变（ChatAssistant），存档与配置不受影响
- mod 图标：icon.png（80×80）+ icon_small.png（30×30），素材用 mod/人设/头像.png（旧版四角边框头像）
- 迭代过程（用户三次反馈）：① 初版用头像照（新版）→ ② 换旧版头像、像素分析定位底部"提示条"与四周白边 → ③ 阈值收紧裁掉浅灰描边残留白边 → ④ 最终版：深海蓝纹理背景（垂直渐变 + 水波纹 + 气泡光点）+ 头像主体居中贴上，用户确认 ✅
- 踩坑：Read 工具看不了图（[Unsupported Image]），全程用 PIL 像素分析（行/列密度图、角落颜色采样、ASCII 密度图）替代人眼
- 本日 LOG 里的小修正一并在此归档：GetChat 开场白（状态分池 14 句）、description.txt 更新、配置中文确认

---

## 2026-10-23 · 第十一轮：动画接入 + 人设结合 —— ⏳ 待游戏内验证

素材（`桌面\人设\素材\`）：行走 16 帧、坐下 8 帧、站立 1 帧、跳跃 1 帧（透明底，画布 158-167×200-253）。
人设原则（用户拍板）：名字仍「小鲸鱼」；旧设定为主体，renshe.txt 补充完善，冲突按旧。

### 任务 A：动画接入
- Python 生成 26 帧精灵表 `AssistantNPC.png`（40×1456）：帧 0-15 行走 1-16、帧 16-23 坐下 1-8、帧 24 坐下 1（用户指定补第 9 帧）、帧 25 跳跃
- 统一 scale（min(38/maxW, 54/maxH)）保证角色大小一致；每帧底部对齐贴 40×56 画布
- `npcFrameCount=26` + `override FindFrame(int frameHeight)`：离地（velocity.Y≠0 且非 noGravity）时覆盖为跳跃帧；其余交给原版 townNPC 帧逻辑（16 行走/9 坐姿）
- 站立.png 未用（原版 townNPC 静止用行走第 1 帧即可；如需单独站姿再接入）
- 关键技术点（反编译 tModLoader.dll 确认）：`NPCLoader.FindFrame` 先跑 `VanillaFindFrame`（原版）再跑 `ModNPC.FindFrame(frameHeight)`，故 override 可在原版之后覆盖跳跃帧

### 任务 B：人设结合（旧为主 + 新补充）
- 重写 `mod/人设/人设.txt` 结合版：旧核心（小鲸鱼/深海鲸鱼少女女仆/图书馆管理员/口头禅「先别急嘛～」/贪吃·天然呆·傲娇·嘴硬心软·博学）+ 新补充（好奇/温柔/固执、白米饭寻找动机、鲸鱼布偶秘密、成长主题、情绪表现、四阶段关系、性格准则 10 条）
- `BasePrompt` 扩充：注入补充性格、新口头禅（「白米饭可是很重要的！」「诶？是这样的吗？」等）、情绪表现、梦想与准则
- `GetChat` 白天等级池各加 1 句新人设风味台词（白米饭/鲸族口头禅）

### 验证
- `dotnet build` 0 警告 0 错误 ✅
- 游戏内人眼验证待做：走路 16 帧动画流畅无忽大忽小/脚离地；坐下有坐姿手势；被击飞显示跳跃帧；LLM 回复符合「旧主新辅」人设

---

## 2026-10-23 · 第十二轮：历史持久化 + 对话菜单 + 白米饭委托 —— ✅ 通过

### 任务 1：历史持久化
- `FriendshipData` 加 `history` 字段（List<(role, content)>，最多 20 条，存 List<TagCompound>），随世界存档持久化
- `SessionManager` 改为读写 `FriendshipWorld` 按角色分桶（去掉内存 Dictionary），键从 playerId 改 player.name
- 收益：重启游戏/重进世界后小鲸鱼记得之前的对话

### 任务 2：对话菜单（冒险指南）
- `SetChatButtons`：button=「冒险指南」、button2=「送礼」
- 点「冒险指南」→ 服务器调 LLM（GuideInstruction 固定向导语气 + 玩家状态）→ 进度建议写对话框
- 新增 `ChatService.GetGuideAsync` + 包事件 `EventGuide`（type 3 加 eventType=4，复用现有路由）

### 任务 3：白米饭主题委托
- 每日委托：交付 2 个高级食物（WellFed2 很满意 / WellFed3 酒足饭饱，判定 item.buffType）
- 点「送礼」按钮时委托优先：高级食物先交委托（每次 1 个，交满 2 个 → 好感 +10 + 专属台词）；否则普通送礼
- 委托进度/日期存 FriendshipData（questDate/questProgress），每日刷新

### 验证
- `dotnet build` 0 警告 0 错误 ✅
- 游戏内人眼验证待做：重启后对话记忆保留；「冒险指南」按钮出进度建议；交高级食物完成委托 +10、普通食物走送礼、每日刷新正常

### 迭代：委托随机刷新 + 聊天栏提醒
- 委托改随机：类型随机（高级食物 WellFed2/3 或 任意食物）+ 数量随机（高级 2-3 个 / 任意 3-5 个），每日刷新（EnsureQuest）
- 新委托生成时聊天栏提醒玩家（「小鲸鱼今天的委托：带来 N 个食物（进度 a/b）」），经 SendNote 单机/联机发送
- 委托数据：FriendshipData 加 questType/questTarget（原固定 QuestTarget 常量删除）

### 迭代 2：委托间隔 4-7 游戏日 + 好感上限 200
- 委托不再每日刷新，改 4-7 游戏日一次：FriendshipWorld 加 worldDay（天亮切换累计游戏天数），FriendshipData 改 questNextDay/questActive；完成委托后下次 = worldDay + rand(4,8)
- 好感度上限 Max 100 → 200（等级阈值不变，挚友档扩到 80-200）

### 迭代 3：档位均分到 200 + 送礼/每日聊天按游戏日刷新
- 四档均分 0-200：初识 0-49 / 熟悉 50-99 / 伙伴 100-149 / 挚友 150-200（Level/ClientLevel/LevelPersona 同步），好感增长更慢、跟随游戏流程
- 送礼每日上限、每日聊天 +1 的「每日」改用游戏日（worldDay）刷新，删除真实日期 Today()

### 迭代 4：血肉墙里程碑 + 上限 300 + 档位均分
- 上限 200→300；四档均分：初识 0-74 / 熟悉 75-149 / 伙伴 150-224 / 挚友 225-300
- 血肉墙首杀 +30（普通 boss +8 的约 4 倍，体现进入困难模式的重大转折），专属台词 NotesWallOfFlesh

---

## 2026-10-23 · 增量：状态理解细化 + 里程碑系统 + boss 专属台词 —— ⏳ 待游戏内验证

### 状态理解细化
- 手持武器附伤害值（GameState），给 LLM 客观强度信号
- BasePrompt 注入「装备-buff 阶段匹配」指引：识别装备远超进度 → 用人设语气吐槽（傲娇/夸张比喻/研究角度 + 软萌语气词），不确定时 [WIKI:] 查证；吐槽示例改为风格描述、不照抄用户原话

### 里程碑系统（成长里程碑，只出专属台词不加数值）
- 16 个成长里程碑：400血/500血/200魔、翅膀/坐骑/钩爪、首次死亡/宠物/钓鱼/生命果、1铂金币/第一颗生命水晶/第一次送礼/魔法书/海鲜/太空/天顶剑
- FriendshipData.milestones 持久化去重；检测分散：PostUpdate（状态/背包）、ModifyCaughtFish（钓鱼）、TryGift（第一次送礼）
- **17 个 boss 各一句专属首杀台词**（GetBossNote switch），双子魔眼归一化只触发一次；世纪之花/月总并入 boss 专属（原成长里程碑移除）
- 好感度常驻显示（点对话框显示当前值）、蓝色文字（SkyBlue）、/fp 测试指令（正负）

### 关键 API 确认（反射/反编译 tModLoader.dll）
- NPCID 真名：EaterofWorldsHead / SkeletronHead / Retinazer+Spazmatism / QueenSlimeBoss / HallowBoss / CultistBoss（原猜测名多不存在）
- ItemID 真名：Zenith=4956、LunarFlareBook、LobsterTail、Shrimp；无单独 Crab/Lobster 食材
- wingsLogic / miscEquips[0/3/4] / ModifyCaughtFish / statLifeMax(基础值) / IsItStorming / IsItAHappyWindyDay

---

## 2026-10-23 · 增量：动画重做接入（新透明底素材）—— ⏳ 待验证朝向

- 素材：行走 16 帧（192×286）+ 坐姿 8 帧（坐姿.png + cell_r1_c2~c8 手势）+ 站立 + 跳跃（192×237），透明底、尺寸统一
- 26 帧精灵表（40×1456），统一缩放 + 底部对齐；FindFrame 坐姿 8 帧手势缓慢循环（每 24 tick 换帧）
- 踩坑：素材面朝左（像素分析：尾巴在右侧）→ 水平翻转朝右；朝向两轮修正——spriteDirection 语义实测 spriteDirection=1 时渲染翻转朝左，故向右取 -1、向左取 1
- 旧素材的白边问题：本版透明底素材无白边

### 动画朝向修复（三连踩坑，最终已修好）
1. 素材面朝左（尾巴在右侧）→ 全部帧水平翻转成朝右（ImageOps.mirror）
2. 翻转后「一直朝右」→ 原版 townNPC 朝向逻辑不在 FindFrame，改为在 FindFrame 显式更新 spriteDirection
3. 「左右反向」→ 实测 TML 渲染 `spriteDirection=1` 时翻转朝左，与标准约定相反 → 交换赋值：向右 `spriteDirection=-1`、向左 `spriteDirection=1` ✅

---

## 2026-10-25 · 封包分享

### 封包分享（给朋友测试）
- 打包 `ChatAssistant.tmod`（author 改 Anonymous 重新 build）+ 安装说明 → `哦鲸鲸模组.zip`（工作区）
- 另复制到桌面「新建文件夹」（tmod + 模组介绍.txt）
- 隐私确认：API key 不在仓库/包内（实际 key 在游戏目录 ModConfigs，未打包）；封包产物作者已匿名，源码 author 已恢复「不诜」

---

## 2026-10-30 · 代码结构简洁化 + 名字统一 —— ✅ 通过（build 0 错误 0 警告）

### 做了什么
- 新建 `PersonaTexts.cs`：集中全部人设/文案（LLM prompt、开场台词池、好感提示、里程碑/boss 专属台词），逻辑文件不再内嵌长文案
- `ChatService.cs`：prompt 迁出，抽 `CallAsync` 消除 GetReplyAsync/GetGuideAsync 的重复调用；QueueMainThread/IsTalkingToOurNpc 保留
- `AssistantNPC.cs`/`FriendshipSystem.cs`：删内嵌文案块，改引用 PersonaTexts
- `FriendshipData.cs`/`FriendshipPlayer.cs`：好感四档阈值统一到 `FriendshipSystem.LevelOf`（消除两处重复，防漂移）
- `FriendshipPlayer.cs`：DetectMilestone 16 连 if → 谓词表（加新里程碑只加一行）
- `ChatInterceptor.cs`：删死字段 `_mod`
- 名字修正：5 处「小鲸鲸」→「小鲸鱼」（原代码遗留笔误，别处均用小鲸鱼）；JudgeInstruction 点名识别补「小鲸鱼」（旧名「小助手」保留兼容）

### 关键决策
- 文案集中为编译内嵌静态类，而非运行时读 `人设/` 文件——mod 打包成 .tmod 后读外部文件不现实
- 移动大量中文文案靠人工逐字转录，build 只保证编译对、不保证逐字对 → 已请用户 spot-check 确认

### 验证
- `dotnet build` 0 错误 0 警告
- 纯重构、行为不变；游戏内人眼验证待做（对话/好感/里程碑/开场台词/点名接话正常）

---

## 2026-10-30 · 模组兼容第一块：名字解析层 + 配方内省 + tooltip —— ✅ 游戏内验证通过

### 做了什么
- 新建 `ItemKnowledge.cs`：惰性构建的物品知识内省——别名索引（当前语言名+内部名→类型ID）、配方双向索引（怎么合成/有什么用）、tooltip 效果
- 令牌协议：新增 `[ITEM:物品名]`，与 `[WIKI:]` 并列；ChatService 加两轮内省流程（吐令牌→解析→注入物品卡→再答）
- `GameState`：背包/装备/附近物品/NPC 标注「所属 mod」（修多模组下识别不准）
- 配方渲染始终显示个数（材料×N → 产物×N）
- 新建 `DebugCommands.cs`：/fp /status /hist /clear /item /find /idx /rebuild /quest /milestone 全套调试命令
- 人设准则补一条：玩家问任何游戏内容都要认真回复，不能敷衍岔开话题

### 关键踩坑与修复（本轮反复迭代）
- **Recipe 字段**：TML 1.4.4 的 `createItem` 是 `Item`、`requiredItem` 是 `List<Item>`（材料名/数量直接 `.Name`/`.stack`）、`requiredTile` 是 `List<int>`（猜测的 int[] 不对）
- **`Lang.GetItemNameValue` 无多文化重载** → 英文名不单独做，别名只收「当前语言名+内部名」
- **tooltip**：`Lang.GetTooltip(type)` → `ItemTooltip`，用 `.Lines` + `.GetLine(i)` 取逐行
- **令牌解析只认行首 → 改成任意位置 `IndexOf`**：LLM 会把令牌裹在人设台词里（「好嘞～…[ITEM:超新星]」）
- **BasePrompt 里的「输出 [WIKI:]」指令会教唆第二轮继续吐令牌** → 把令牌指令从 BasePrompt 挪出，物品卡结尾明令「别再吐令牌」
- **索引过早构建拿不到汉化名**（CalamityCN 在 PostSetupContent 后才生效）→ 改成**惰性构建**（首次查询时构建）
- **同名物品冲突**（多个 mod 都有「超新星」）→ 索引同名不覆盖、全列出，物品卡带所属 mod 标签供消歧
- **社区名 vs 游戏名不一致**（Zenith 游戏里叫「天顶」、社区叫「天顶剑」）→ 加**前缀模糊匹配**（查询词以索引名为前缀时命中）

### 验证
- 模组物品「超新星」合成/效果 ✅、原版物品「天顶剑」合成 ✅（走前缀匹配到「天顶」）
- 配方个数显示 ✅；`dotnet build` 0 错误 0 警告
- 待验证：更多物品的稳定性、原版「玩法/攻略」走 [WIKI:] 的完整性

---

## 2026-11-06 · 替换动画素材（8帧行走 + 坐姿 + 站姿）—— ✅ 游戏内验证通过

### 做了什么
- 用桌面新素材（`人设\模组\行走\1-8.png` + `坐姿.png` + `站姿.png`）替换原 26 帧动画
- 行走 8 帧（原 16 帧）、坐姿静态 1 帧（原 8 帧手势循环）、站立 1 帧；去掉跳跃帧（用户确认）
- 新精灵表 40×560（10 帧）；行走帧放大 2 倍与坐/站统一后，整体缩到 40×56、按角色 bbox 底部对齐拼成
- 代码：`npcFrameCount` 26→10；行走 `%8`；坐姿静态帧 8；站立帧 9（跳跃也用它）；删 `_sitTimer`

### 关键决策
- 跳跃：新素材无跳跃帧，用户选「去掉跳跃」→ 跳跃时显示站立帧
- 行走帧是 265×315（坐/站的一半），先放大 2 倍再统一缩放
- 统一缩放目标 40×56（保持 NPC 现有大小）；角色实际约 36×49 居中贴底

### 验证
- `dotnet build` 0 错误 0 警告；游戏内人眼验证通过（行走/坐姿/站立正常）

---

## 2026-11-06 · 模组兼容第二块：Boss Checklist 软依赖 —— ✅ 施工完成，待游戏内验证

### 做了什么
- 新建 `BossKnowledge.cs`：boss 知识内省——数据来源抽象成 `IBossSource` 两实现（`NativeBossSource` 原版硬编码 downed 兜底 + `BossChecklistSource` 软依赖增强），特性探测 `TryGetMod` 只做一次；boss 名索引（惰性构建，displayName + 内部 key 双别名，精确+前缀模糊）；boss 卡渲染（名字/所属mod/是否击败/进度/掉落+掉率+条件/宝藏袋/圣物/召唤条件）
- 新建 `BossKnowledgeSystem.cs`：`PostAddRecipes` 挂载点调 `Initialize()`
- 令牌 `[BOSS:boss名]`：ChatService 加分发（仿 `[ITEM:]`），命中注入 boss 卡再问 LLM；PersonaTexts 加 BossInstruction/BossContextPrefix/BossMissNote，并让 WikiInstruction 把 boss 掉落类问题路由到 `[BOSS:]`
- `GameState`「已击败 boss」改走 `BossKnowledge`（装了 BC 含模组 boss，没装回退原版硬编码）
- 调试命令 `/boss <名字>`、`/bossdown`

### 关键踩坑与核对（本轮用 BossChecklist 源码 + ilspycmd 全部落地，避免重猜）
- **Boss Checklist API**（`BossChecklistIntegrationExample.cs` + `EntryInfo.cs`）：
  - `Call("GetBossInfoDictionary", Mod, "1.6")`，返回 `Dictionary<string, Dictionary<string, object>>`，须在 `PostAddRecipes()`（不是 PostSetupContent）；先查 `bc.Version >= new Version(1,6)`
  - 内层键：`key / modSource / displayName(LocalizedText) / progression(float) / downed(Func<bool>) / isBoss / isMiniboss / isEvent / npcIDs / spawnInfo(Func<LocalizedText>) / spawnItems / treasureBag(int) / relic(int) / dropRateInfo(List<DropRateInfo>) / loot(List<int>) / collectibles(List<int>)`
  - `displayName.Value` 惰性取当前语言名；`downed` 是 `Func<bool>` 每次调用读实时状态
- **`DropRateInfo` 是 `Terraria.GameContent.ItemDropRules` 结构体**（不是 `Terraria.ModLoader`）：`itemId / stackMin / stackMax / dropRate(float 0~1) / conditions(List<IItemDropRuleCondition>)`；掉率 = `dropRate×100%`（`CommonDrop.ReportDroprates` 里 `dropRate = chanceNumerator/chanceDenominator × parentDroprateChance`，是 0~1 分数）；条件文案 `cond.GetConditionDescription()`（在 `IProvideItemConditionDescription` 上，不手写白名单）
- **`Mod.PostAddRecipes()` 已 Obsolete**（`[Obsolete("Use ModSystem.PostAddRecipes", true)]`）→ 挂 ModSystem
- **boss 名可能带聊天颜色标签** → `StripTags` 用 `ChatManager.ParseMessage(...).Where(x => x.GetType()==typeof(TextSnippet))`（与 `BossChecklist.RemoveChatTags` 同法；只拆字符串不碰字体，线程安全）
- 名字索引惰性构建：与 ItemKnowledge 同理——独立汉化包（CalamityCN）在 PostSetupContent 后才生效，首次查询时 `displayName.Value` 才拿到中文

### 验证
- `dotnet build` 0 错误 0 警告；.tmod 已产出到 Mods 目录
- 待游戏内人眼验证：装 Boss Checklist + 至少一个模组 boss 的档里，问「XX 掉什么/打过没」精确答出；`/bossdown` 列模组 boss；`/boss 名字` 出 boss 卡；不装 BC 时原版 boss 列表行为不变

---

## 2026-11-06 · 模组兼容第三块：掉落内省（[DROP:] 令牌 + ItemDropsDB）—— ✅ 施工完成，待游戏内验证

### 做了什么
- 新建 `NpcKnowledge.cs`：NPC 名索引（惰性构建，中文名 `Lang.GetNPCNameValue` + 内部名 `ModNPC.Name` + 所属 mod）+ 掉落内省 `GetDrops(npcId)` + 掉落卡渲染
- 掉落内省：`Main.ItemDropsDB.GetRulesForNPCID(npcId, false)` 逐条 `ReportDroprates`，再展开 boss 宝藏袋（`ItemID.Sets.BossBag`）内容；渲染跳过袋本身与硬币（`ItemID.Sets.CommonCoin`）
- 令牌 `[DROP:怪物名]`：ChatService 加分发；掉落卡 = 物品名 ×堆叠（掉率%，条件）
- `[BOSS:]` 瘦身：`BossEntry` 删 DropRateInfo/Loot/TreasureBag/Relic 字段与解析，`BuildBossCard` 删掉落段，只留名字/所属mod/是否击败/进度/召唤；掉落统一走 `[DROP:]`（单一数据源）
- 指令重路由：`BossInstruction` 掉落→`[DROP:]`、新增 `DropInstruction`、`WikiInstruction` 补「掉落用 [DROP:]」
- 调试命令 `/drop <怪物名>`、`/npcfind <子串>`

### 关键 API（ilspycmd + BossChecklist BossTracker 核对）
- `Main.ItemDropsDB`（`Terraria.GameContent.ItemDropRules.ItemDropDatabase`）：`GetRulesForNPCID(int npcNetId, bool includeGlobalDrops=true)`、`GetRulesForItemID(int itemID)`
- `IItemDropRule.ReportDroprates(List<DropRateInfo> drops, DropRateInfoChainFeed ratesInfo)`，feed 用 `new DropRateInfoChainFeed(1f)`
- `NPCLoader.NPCCount`（NPC 总数）、`NPCLoader.GetNPC(type)` 返回 ModNPC（原版为 null）
- `ItemID.Sets.BossBag`（bool[] 宝藏袋集合）、`ItemID.Sets.CommonCoin`（bool[] 硬币集合）

### 验证
- `dotnet build` 0 错误 0 警告；.tmod 已产出
- 待游戏内人眼验证：问普通怪 + boss 掉落能精确答出（boss 含宝藏袋内容）；`/drop` 出掉落卡；`[BOSS:]` 仍答「打过没/怎么召唤」

---

## 2026-11-06 · 模组兼容第四块：多 wiki 路由 —— ✅ 施工完成，待游戏内验证

### 做了什么
- 新增 `WikiRouting.cs`：`[WIKI:搜索词]` 用 Item/Npc/Boss 名字解析检测「唯一非原版 mod」，命中则路由到该 mod 的 wiki，否则回退 vanilla
- 配置 `ChatAssistantConfig.ModWikiMap`（string，默认空）：`内部mod名=wiki api.php 地址`，多条 `;` 分隔；`GetModWikiUrl` 解析（OrdinalIgnoreCase）
- `WikiClient.QueryAsync` 改为接受 `baseUrl` 参数（默认 `WikiBaseUrl`）
- ChatService 的 wiki 分支先 `ResolveWikiUrl` 再 `QueryAsync(query, url)`
- 调试命令 `/wiki <搜索词>`：显示检测到的 mod + 路由 URL

### 关键决策
- 表「来源暂搁置」：默认只 vanilla，真实模组 wiki 地址由用户配置（不猜 URL）；检测只看「唯一非原版 mod」，多 mod 歧义/原版/未知都回退 vanilla
- 配置用 string（`;` 分隔）而非 Dictionary——tModLoader 配置 UI 对 string 友好，且 ServerSide 单行可编辑

### 验证
- `dotnet build` 0 错误 0 警告；.tmod 已产出
- 待游戏内人眼验证：`/wiki <模组物品/boss 名>` 显示检测到的 mod；配一条 `CalamityMod=...` 后问 Calamity 攻略命中 Calamity wiki；不配/原版仍查 vanilla

---

## 2026-11-06 · wiki 功能暂时隐藏 —— 默认关闭

### 做了什么
- `EnableWiki` 默认改 `false`（原 `true`）
- ChatService 只在 `EnableWiki` 开启时才注入 `WikiInstruction`
- Item/Boss/Drop 指令里的 `[WIKI:]` 交叉引用清掉（改为「别用 [X:]」），LLM 默认感知不到 wiki
- wiki 相关代码 / 配置（WikiBaseUrl、ModWikiMap）/ 调试命令 `/wiki` 全部保留，后续改动直接在现有基础上做

---

## 2026-11-06 · 关掉好感度常驻显示

### 做了什么
- 移除点开对话框时自动显示「小鲸鱼当前好感」的常驻查看入口（GetChat 不再触发 ShowFriendship）
- 删除随之无引用的 `ShowFriendship` / `DescribeFriendship` / `EventShowFriendship` 包常量与包处理分支
- 每日首次交谈 +1、好感度数值系统不受影响；好感仍可通过 `/status`、`/fp` 调试命令查看

---

## 2026-11-27 · 收尾归档（TASKS 模组兼容四块收尾 + 散落文件入库）

### 做了什么
- TASKS.md 归档收尾：「模组兼容四块」「wiki 功能暂时隐藏」「关掉好感度常驻显示」从「待做/进行中」移入「已完成」；待做只剩「深海秘密剧情」（鲸鱼布偶记录装置，待用户提供剧情导向）
- 工作区散落文件入库：`参考/`（官方 NPC 格式参考图）、`发布/哦鲸鲸模组.zip`（封包产物）、`双开Terraria.bat`（双开联机测试脚本）

---

## 2026-11-27 · 台词库扩充落实（开场白/天气/好感提示/里程碑/boss 全量换新 + 装备吐槽池）

### 做了什么
- 用户提供《小鲸鱼 · 扩充版台词与专属对话库.txt》（完整扩充版，277 行），据此重写 `PersonaTexts.cs` 全部固定台词
- 开场白四档 5→8 句；天气池扩容（血月/下雨/夜晚 6 句，日食/雷暴/满月/大风天 4 句）；好感提示四类（每日/群系/送礼/委托）3→5 句
- 成长里程碑 17 条、boss 首杀 18+1 条、好感语气指令 LevelPersona 4 档全部换新
- 新增「装备远超进度」吐槽台词池 `EquipmentOverpowerNotes`（5 句），注入 `BasePrompt` 作风格参考——触发仍由 LLM 判断（读装备/伤害/进度不匹配），**不新增游戏侧检测**
- 羁绊文本 `LevelUpLines` 不变（新文件与旧代码一致）
- 仓库 `人设/小鲸鱼 · 扩充版台词与专属对话库.txt` 同步替换为新版
- 文案主线：深海图书馆管理员、回声定位/环境振动、海贝饭碗、小鲸鱼布偶、白米饭执念、旅行观察日记

### 验证
- `dotnet build` 0 错误 0 警告
- 游戏内人眼验证：用户确认完成

---

## 2026-12-01 · NPC 幸福度 + 原版入住 + 到达城镇门槛 + 铂金币修复 —— ✅ 游戏内验证通过

### 做了什么
- 生成改「完全原版入住」：删 `AssistantNPCSpawner.cs`，`CanTownNPCSpawn` → true；有空房即入住、死后原版自动复活
- 幸福度：注册原版偏好（群系 海洋爱/雪原喜/沙漠厌；邻居 爱向导/喜欢其他所有城镇 NPC），点「幸福」栏显示自定义心情台词（`PersonaTexts.HappinessNotes`，当前 3 句占位，后续按用户文档替换）；**机制已搭好、文案待换**
- 到达城镇门槛（用户实测要求）：新增 `AssistantNPC.IsArrivedInTown()`（存在非 homeless 的小鲸鱼才算到达），所有功能加门槛——每日交谈/送礼/冒险指南/探索奖励/boss 首杀奖励/里程碑/钓鱼里程碑，未到达一律不触发
- 修复铂金币里程碑误触发：金币槽顺序 50=铂金/51=金/52=银/53=铜，原判定写 `inventory[53]`（铜）误触发，改 `inventory[50]`
- 原版幸福度无「地狱」群系类别，「地狱最厌」暂无法表达（代码注释说明，待后续自定义台词方案再补）

### 关键 API（ilspycmd 反编译核实）
- `ModNPC.CanTownNPCSpawn(int numTownNPCs)`：默认 false，覆写 true 即「有空房入住」
- `NPC.Happiness.SetBiomeAffection<T>(AffectionLevel)` / `.SetNPCAffection(int, AffectionLevel)`：`Terraria.ModLoader.NPCHappiness`；`AffectionLevel` 在 `Terraria.GameContent.Personalities`
- 原版「幸福」栏：`currentShoppingSettings.HappinessReport != ""` 时显示，点击设 `npcChatText = HappinessReport`；在 `GetChat()` 里覆盖该字段即可换文案
- 金币槽：`Player.inventory[50..53]` 从高到低（铂/金/银/铜）

### 验证
- `dotnet build` 0 错误 0 警告
- 游戏内验证通过（用户确认）

---

## 2026-12-01 · 幸福度心情台词落实（10 群系 + 3 邻居，随机展示一种）—— ✅ 游戏内验证通过

### 做了什么
- 用用户提供的《泰拉瑞亚NPC心情台词.txt》替换 `PersonaTexts.HappinessNotes` 占位：10 个群系池（海洋/雪原/森林/丛林/沙漠/地下/洞穴/神圣/腐化/猩红）×5 句 + 3 类邻居池（向导/其他/无）×5 句
- 群系判定改为**玩家 Zone 标志**（与原版幸福度一致）：`ZoneBeach/ZoneSnow/ZoneDesert/ZoneJungle/ZoneHallow/ZoneCorrupt/ZoneCrimson/ZoneUnderworldHeight` + 深度（地下/洞穴）
- 邻居判定：家 25 格内的城镇 NPC（向导优先，其余归「其他」，都没有归「无」）
- 显示：点「幸福」每次随机展示一种——群系台词 或 邻居台词（不叠加）
- 台词源文件复制进仓库 `人设/泰拉瑞亚NPC心情台词.txt`

### 关键点
- 原版幸福度群系判定是「玩家当前 Zone 标志」，不是扫 NPC 房子方块；之前扫 5×5 方块的土办法误判，已删
- TML 1.4.4 `Tile` API：`tile.HasTile`（替代 `active()`）、`tile.TileType`（替代 `type`）

### 验证
- `dotnet build` 0 错误 0 警告
- 游戏内验证通过（用户确认）

---

## 2026-12-01 · 中英双语（跟随游戏语言）—— ✅ 游戏内验证通过

### 做了什么
- `PersonaTexts.cs` 整体改造成双语：每句台词/每段 prompt 都有中英双版本，运行时按 `Language.ActiveCulture.Name != "zh-Hans"` 选英文（除简体中文外一律英文）
- 覆盖：开场白（4 档×8 + 7 天气池）、好感提示（4 类×5）、羁绊（3）、里程碑（17）、boss（19）、幸福度（10 群系+3 邻居）、装备吐槽（5）、全部 LLM prompt（BasePrompt/各类指令/LevelPersona/上下文模板）
- 对外接口不变：`PersonaTexts.X` 由字段改属性、访问方式相同，其余代码零改动
- 英文由 Claude 翻译，风格贴近小鲸鱼人设（tsundere/软萌语气）

### 关键点
- 语言判定 `Language.ActiveCulture`（Terraria.Localization）；简体中文 `zh-Hans`，其余语言一律英文
- 联机时 LLM 回复语言跟着主机游戏语言走（prompt 在服务器端拼）；固定台词（GetChat 等）在客户端按各自语言

### 验证
- `dotnet build` 0 错误 0 警告
- 游戏内验证通过（用户确认）

---

## 2026-12-03 · 本机 API 密钥配置（密钥/地址本机化 + 遮挡输入 + 同组解析）—— ✅ 游戏内验收通过

### 做了什么
- 密钥与 API 地址从 ServerSide 共享配置移出，改存本机 ClientSide 配置（新增 `ChatAssistantLocalConfig`），不再随联机同步给客户端
- 自定义输入控件：`LocalConfigTextElement`（基类）+ `ApiKeyElement`（密钥 • 遮挡、非编辑态只显示状态、右键清除）+ `EndpointElement`（地址点击全选 + 高亮 + 首次输入/粘贴替换选区）
- 凭据「同组解析」`GetCredentials()`：一次返回 (ApiKey, Endpoint) 一组——优先本机配置，本机未填 Key 回退环境变量（`DEEPSEEK_API_KEY` / `DEEPSEEK_API_ENDPOINT`），避免密钥发往另一来源的地址
- 旧版升级提示：检测旧 ServerSide 配置的非空 ApiKey，`ModPlayer.OnEnterWorld`（房主界面可见）提示轮换，不读取/显示旧值
- 独立服务器走环境变量入口；`ChatAssistant.csproj` 用可配置 `TMLInstallPath`（默认本机 Steam 路径，可 `-p:` 覆盖）
- 说明文档：`description.txt` 注明 wiki 默认关闭；工坊说明用本机配置页中文名、写清凭据读取顺序与「开房前保存」

### 关键点
- `ConfigScope.ClientSide` 不参与网络同步（只有 ServerSide 同步）；`ModContent.GetInstance<T>` 返回进程单例，服务端进程读到房主本机保存的配置
- `UIElement.LeftClick` 默认向上传播点击事件；原生输入框不传播——自定义控件勿调 `base.LeftClick`，否则干扰配置页焦点
- tModLoader 文本框 `UIFocusInputTextField`/`UIInputTextField` 是 internal，用公开 API（`Main.GetInputText`/`PlayerInput.WritingText`/`Main.instance.HandleIME`/`Main.clrInput`）自建
- `Main.dedServ` == `Main.netMode == NetmodeID.Server`（=2 专用服务器）；Host&Play 主机是 `MultiplayerClient`（=1）

### 验证
- `dotnet build` 0 错误 0 警告、`.tmod` 打包成功；默认路径 + 覆盖路径双验证
- 游戏内验收通过（用户确认）：房主开房前保存占位密钥/地址、访客留空，双方提问均收到测试回复且房主端两次鉴权匹配；访客界面看不到房主密钥；密钥遮挡/更换/清除；地址全选编辑保存；旧版升级提示；独服环境变量

---

## 2026-12-04 · 日记第一版（独立窗口 + 好感度/委托绑定公开）—— 施工完成，待游戏内验证

### 做了什么
- 新增独立覆盖式窗口「日记」（类似 Boss Checklist 的 boss 列表）：`DiaryUI.cs`（`DiaryUISystem : ModSystem` 管 UserInterface/快捷键/Esc/输入阻断 + `DiaryUIState` 窗口 + `DiaryEntryElement` 目录项）
- 窗口布局：标题栏（标题 + 关闭）+ 左「目录」（已公开篇目，未读带「新」标记）+ 右「纸色正文」（标题 + 段落/补记，可滚动）；窄屏（screenWidth<1000）切「正文/目录」两屏，保留 返回目录/上一篇/下一篇/关闭/Esc
- 入口：NPC 对话框 button1 改「日记」（button2「送礼」不动）；另加可配置快捷键（默认 J，`ModKeybind`，控制设置里可改）+ 调试命令 `/diary`
- 十篇正文：`DiaryContent.cs` 按《小鲸鱼的日记.txt》逐字录入，保留标题/补记/段落/顺序；正文仅中文（源头无英文版）
- 公开条件：海边初遇=打开即公开；城镇入住/初次指路/材料带回/渐渐熟悉/知心伙伴/亲密相伴/我们的家=好感 20/45/70/120/180/240/300；白米饭委托篇=已接取或已完成；白米饭委托完成篇=已完成（新增 `questCompletedEver` 标记）
- 持久化：`FriendshipData` 增 `diaryRevealed/diaryRead/diaryLastEntry`（角色×世界分桶）；联机经新包 4（同步）/5（事件）在服务器权威处理、客户端镜像 `FriendshipPlayer`
- 冒险指南因按钮只剩两个迁到调试命令 `/guide`（原 LLM 建议功能不变）

### 关键点
- **TML 1.4.4.9 NPC 对话框只有两个自定义按钮**（`SetChatButtons(ref button, ref button2)` 反编译确认；vanilla `DrawNPCChatButtons` 共 4 个焦点：Close/button1/button2/幸福栏，无第 5 个钩子）。日记占了 button1，冒险指南迁 `/guide`
- 自定义窗口用 `UserInterface`+`UIState`+`ModifyInterfaceLayers`（插到 Vanilla: Mouse Text 前）；`UIText.IsWrapped=true` + `UIList`+`UIScrollbar` 做可滚动正文（`CreateWrappedText` 对中文逐字折行）
- 模态阻断：打开时 `Main.LocalPlayer.mouseInterface=true`+`velocity=0`+`releaseUseItem`；Esc/关闭还原；`Main.CloseNPCChatOrSign()` 关掉对话成为独立窗口
- 快捷键 `KeybindLoader.RegisterKeybind`（默认 "J"），显示名走 hjson `Mods.ChatAssistant.Keybind.OpenDiary.DisplayName`（中英两版已补）
- 联机分支沿用现有约定：`MultiplayerClient` 发包→服务器权威处理→回同步；其余（单机/host/独服）本地直读 `FriendshipWorld`。打开时客户端镜像可能为空，用「签名变化即重建」懒等首包同步

### 验证
- `dotnet build` 0 错误 0 警告，`.tmod` 打包成功
- **游戏内待验**（本轮未做，需人眼/游戏内操作）：见 shared/mod 交接文件里的验收清单

---

## 2026-12-04 · 日记第一版修订（Codex 复核 5 项）—— 构建通过，待游戏内验证

### 做了什么（逐项回应 Codex 复核）
1. **旧档迁移**：`FriendshipData.Load` 里 `questCompletedEver` 缺键时按 `questNextDay > 0` 补开。核实 `questNextDay` 全部写入点：仅 `FriendshipSystem.TryGift` 完成分支写 `worldDay+rand(4,8)`（恒>0），故 >0 即证明至少完成过一次委托；未接（0）/进行中首次（0）/已完成待冷却（>0）三态正确。
2. **首次阅读绑定 NPC 入口**：新增持久化 `diaryUnlocked`（角色×世界）。海边初遇篇条件改为 `diaryUnlocked`；`RefreshReveals(p, fromNpc)` 仅 fromNpc=true 时置位；J//diary 走 `OpenDiary(fromNpc:false)`，未解锁只提示「先和小鲸鱼聊聊」。进世界经 `EventRequestSync` 回带 `SendDiarySync` 同步日记状态，重进不丢。联机服务器权威校验。
3. **UI 按有效视口布局**：新增 `DiaryUISystem.EffectiveViewport() = PlayerInput.OriginalScreenSize / Main.UIScale`（即 `UserInterface.GetDimensions()` 同款值），宽窄/面板尺寸都用它；签名加入视口尺寸，缩放或改窗即重建。
4. **输入与物理**：删 `p.velocity = Vector2.Zero`。改 `Main.blockInput=true`（阻断移动/物品/背包切换，不碰速度→保留重力与击退）+ `p.mouseInterface=true` + `PlayerInput.LockVanillaMouseScroll`；`Close()` 里 `Main.blockInput=false` 恢复。
5. **NPC 入口**：首按钮改开「日记/冒险指南」小菜单（`NpcMenuState`），保留第二按钮送礼；冒险指南恢复 NPC 内入口（不关对话，回复仍走对话框），`/guide` 保留。
- **快捷键本地化修正**：`Keybind`→`Keybinds`（TML 约定 `Mods.<Mod>.Keybinds.<Name>.DisplayName`，反编译 `ModKeybind` 确认）。
- **Properties/launchSettings.json**：非本功能交付范围（TML IDE 调试启动配置，误被 `git add -A` 卷入），已移出并 `.gitignore`。

### 关键点
- `Main.blockInput` 是专为 mod 阻断输入的公开标志（vanilla 不自设不自动复位）；它阻断 `Player.Update` 控制输入与 `DoUpdate_WhilePaused` 的背包/Esc 切换，但重力/击退照常。`ModSystem.UpdateUI` 在 `DoUpdate_WhilePaused` 里背包切换判定之后调用，故「开时置 true、关时置 false」能正确拦截 Esc 打开背包。
- 有效视口 = `PlayerInput.OriginalScreenSize / Main.UIScale`（`UserInterface.GetDimensions()` 同款），窗口缩放与 UI 比例变化都会改变它。

### 验证
- `dotnet build` 0 错误 0 警告、`.tmod` 打包成功
- **游戏内待验**（本轮未做）：旧档三态、三入口、窄屏/高 UI 比例/最长篇末行、跳跃坠落时开关、单机+联机指南回复可见，见 shared/mod 交接

---

## 2026-12-04 · 日记第一版二次修订（Codex 二轮复核 3 项）—— 构建通过（C# 编译），待游戏内验证

### 做了什么（逐项回应）
1. **联机首次解锁加服务端判定**：新增 `DiarySystem.IsInteractingWithNpc(Player)`——① `player.talkNPC` 已在与小鲸鱼对话（talkNPC 经 NetMessage 40 同步到服务器）；② 兜底 vanilla 交互范围（`Player.tileRangeX/Y` 矩形与 NPC 相交）。`EventOpen` 的 `fromNpc` 改为 `arg==1 && IsInteractingWithNpc(player)`，单机/host 同样本地核实；`OpenDiary` 改为「先 `DiarySystem.Open` 请求再 `CloseNPCChatOrSign`」协调先后顺序。
2. **恢复 J 键开关**：`Toggle()` = `IsOpen ? Close() : OpenDiary(false)`，不再重复建窗口。
3. **篇内阅读位置**：`FriendshipData` 增 `Dictionary<int,float> diaryScroll`（篇目 id→0..1 滚动比例，角色×世界持久化 + 联机同步，新事件 EventScroll）；切篇/关闭时 `SaveScroll()` 折算比例保存；`Rebuild` 末尾 `Recalculate()` 二次布局后 `ApplyPendingScroll()` 按比例恢复。
- **修正快捷键本地化键路径**：反编译确认 TML 把 hjson 文件前缀 `Mods.ChatAssistant` 自动补全，故正文应为 `Keybinds:{OpenDiary:{DisplayName}}`；上版多套了一层 `Mods.ChatAssistant`（会变 `Mods.ChatAssistant.Mods.ChatAssistant.Keybinds...`），已改。

### 关键点
- 服务端核实交互资格用 `player.talkNPC`（vanilla 会在玩家 talkNPC 变化时经 `NetMessage.SendData(40)` 同步到服务器）+ 交互范围兜底（防 talkNPC 同步时序 / 客户端伪造来源）。
- `UIElement.Recalculate()` 会递归 `RecalculateChildren()`；`UIText.IsWrapped` 在 `Recalculate` 里先用上一帧宽度折行、再算新宽度，故需一次额外 `Recalculate()` 修掉一帧滞后——滚动恢复也依赖这次布局后的 `MaxViewSize`。

### 验证
- `dotnet build`：C# 编译 0 错误 0 警告、DLL 已产出；`.tmod` 打包**被运行中的 tModLoader 锁文件阻断**（TML003），关游戏后可打包
- **游戏内待验**：双人独立授权、J 开关后输入恢复、三场景篇内位置恢复，见 shared/mod 交接

---

## 2026-12-04 · 日记第一版三次修订（Codex 三轮复核 2 项）—— 构建通过，待游戏内验证

### 做了什么
1. **首次阅读授权以对话状态为主依据**：`IsInteractingWithNpc` 改为仅 `player.talkNPC` 指向有效（已入住）小鲸鱼即通过，**去掉距离兜底单独授权**（vanilla 只在交互范围内才设 talkNPC，超距自动关对话，故对话态已隐含距离）。`RefreshReveals` 增加「尚未解锁且非经 NPC 对话 → 直接返回，不改任何篇目」。
2. **篇内书签**：`Rebuild` 开头先 `SaveScroll()` 捕获当前正文（按新增 `_bodyEntryId`——正文实际展示的篇目，避免切篇后把旧列表位置写到新篇），再 null 旧控件、重建、`Recalculate` 后按比例恢复。`SetScroll` 只接受已公开篇目 + 有限数值并 `Clamp(0,1)`；`LoadScroll` 过滤 id 越界/非有限项。

### 关键点
- 授权判定「对话状态 = 主依据、距离 = 隐含附加」：`talkNPC` 由 vanilla 经 `NetMessage.SendData(40)` 同步到服务器，且超距自动关闭对话，所以单独校验对话状态即可，无需再补距离 OR 兜底。
- 书签「先捕获后替换」：重建触发源可能是缩放/改窗/窄屏切目录（`_selectedId` 不变但旧列表被移除），也可能是切篇（`_selectedId` 已变）；用 `_bodyEntryId` 记录列表实际对应的篇目，`SaveScroll` 才能写到正确的篇。

### 验证
- `dotnet build` 0 错误 0 警告、`.tmod` 打包成功
- **游戏内待验**：双人同旁仅交谈者获授权、长文滚中段后缩放/进目录返回/切篇返回/关重开均接续，见 shared/mod 交接

---

## 2026-12-04 · 日记书签校验统一（Codex 四轮复核收尾）—— 构建通过，待游戏内验证

### 做了什么
- `SetScroll` 与 `LoadScroll` 统一为同一套规则：**已解锁日记 + 篇目编号有效（0..9）+ 该玩家已公开这一篇 + 滚动比例是 [0,1] 内的有限值**。
- `SetScroll` 遇无效值**直接忽略、保留已有书签**（不再 `Math.Clamp` 夹取覆盖）：传入 1.2 / 负数 / NaN 都不改写已有 0.5；合法端点 0、1 正常保存。
- `LoadScroll` 读档**先载入 diaryUnlocked + diaryRevealed 再校验书签**，过滤未解锁、未公开、编号越界、非有限/越界比例的记录。

### 关键点
- 「写入拒绝」而非「夹取」：夹取会把 1.2→1.0 覆盖已有书签，而要求是无效值保持原样。UI 侧 `SaveScroll` 仍做 `Math.Clamp`（从真实滚动位置算出的比例本就该在 0..1，夹取只挡浮点 1.0000001 之类边界），`SetScroll` 的拒绝是防恶意/异常入参的防线。

### 验证
- `dotnet build` 0 错误 0 警告、`.tmod` 打包成功
- 逻辑推演：已有 0.5 收到 1.2/负/NaN 保持 0.5；0/1 端点可存读；未解锁/未公开/无效编号不产生书签
- **游戏内待验**：双人同旁首次授权、J 开关回归、长文滚中段后缩放/目录往返/切篇/关重开接续

---

## 2026-12-04 · 日记纸页文字单层绘字（用户反馈可读性）—— 构建通过，视觉待用户复验

### 做了什么
- 定位重边来源：`UIText.DrawSelf` 默认先 `ChatManager.DrawColorCodedStringShadow(..., spread=1.5f)` 用 `ShadowColor=Color.Black` 画一层阴影，再 `DrawColorCodedString` 画字形——黑色阴影即截图中汉字周围的重边，1.5 间距把「搬」「镇」等密集笔画间隙填满。
- 纸页文字（`BuildBody` 的标题/正文/补记）全部 `ShadowColor = Color.Transparent`，只保留单层清晰字形。
- 颜色按需求：标题深棕 `(90,60,30)`、正文深灰 `(64,60,56)`、补记棕灰 `(112,88,62)`；纸面浅色 `(244,238,218)` 不变。
- 折行（`UIText.IsWrapped`）、段落布局（`UIList`）、滚动位置/书签恢复逻辑均未动。

### 关键点
- `UIText` 的阴影是「描边式阴影」（spread 1.5 向多方向偏移绘制），不是投影；中文笔画密时尤其糊。设 `ShadowColor = Color.Transparent` 让 `baseColor = _shadowColor * alpha` 变为全透明，阴影层不可见。
- 修订限于阅读纸页（`BuildBody`），目录列表/标题栏/按钮的描边不在范围。

### 验证
- `dotnet build` 0 错误 0 警告、`.tmod` 打包成功
- **视觉待用户复验**（本环境无法进游戏截图）：请用原截图同 UI 比例看《一起商量住处》，确认「搬」「镇」笔画分明、字腔可辨、无深色重影；再看带补记长文的换行/末行/书签

---

## 2026-12-04 · 日记空态提示补深色字色 —— 构建通过，视觉待用户复验

- `BuildBody` 的 `entry == null` 分支，`DiaryStrings.Locked` UIText 补 `TextColor=(64,60,56)`（与正文同深灰），保留 `ShadowColor=Transparent`。空态提示此前只用透明阴影、仍是默认白字，在浅纸上难辨。
- `dotnet build` 0 错误 0 警告、`.tmod` 打包成功；**视觉待用户复验**。

---

## 2026-12-04 · 日记第一版验收收尾 —— ✅ 验收通过（用户游戏内确认）

### 结论
日记第一版（含历次修订）已通过 Codex 静态复核与用户游戏内验收：十篇正文逐篇核对、好感/委托门槛、首次经 NPC 解锁、J/`/diary` 重读、双人独立授权、篇内书签（切篇/缩放/目录往返/关重开恢复）、纸页文字单层绘字均通过。本轮交付完成。

### 归档
- 日记原稿 `小鲸鱼的日记.txt`、`小鲸鱼的故事.txt` 从 shared/mod 归档到 `人设/`（随 git 走）。
- 临时交接补丁（618d11d/32ecabc/b7c5e8e/470e7e4/cb1bbfb/b2ec5dc/1e41055 等 .patch）已清理。
- 待办：深海秘密剧情后续（长期记忆/赠画/递画场景，见 TASKS）；GitHub 推送仍等用户明确指示。

---

## 2026-12-04 · 日记六张配图 —— 构建通过，游戏内未测

### 做了什么
- 六张配图按任务单接入日记正文，插在对应叙事位置（均为「某段正文之后」，块序号从 0 起）：
  - 《海边初遇》→ 第 1 篇，海边遇见玩家后（第 1 块之后）
  - 《向导的橡实》→ 第 2 篇，玩家展示发芽橡实后（第 0 块之后）
  - 《永远吃不完的白米饭》→ 白米饭委托篇，讲书里传说后（第 1 块之后）
  - 《第一口白米饭》→ 白米饭委托完成篇，第一次尝到饭后（第 0 块之后；沿用该篇「委托完成才公开」的解锁条件）
  - 《海边等候（重绘）》→ 成为知心伙伴篇，回忆旧友失约段落后（第 2 块之后）
  - 《通关礼物》→ 满好感篇，结尾赠画处（第 3 块之后）
- 图片按纸页内容宽度等比缩放（`width - 46`：bodyPanel 内边距 14×2 + 滚动条预留 18），随正文 `UIList` 一起滚动；沿用各篇现有解锁条件，不做额外分支。
- 素材从 `Desktop/人设/模组/绘画` 复制到 `Content/Diary/`，用 ASCII 命名（避开 `·`/`（）` 进构建路径）：BeachFirstMeeting / Acorn / EndlessRice / FirstBiteRice / SeasideWait / FinalGift。

### 实现
- `DiaryContent.cs`：新增 `DiaryImage` 结构（资产路径 + `AfterBlock` 块序号），`DiaryEntry` 增 `Images` 字段，六篇挂图、四篇传 `null` —— 数据驱动的统一机制，配图位置与正文解耦，非硬编码分支。
- `DiaryUI.cs`：新增 `DiaryImageElement`（按给定宽度 + 纹理宽高比设高度，`DrawSelf` 画到目标矩形）；`BuildBody` 正文循环按块序号插入配图。

### 验证
- `dotnet build` 0 错误 0 警告、`.tmod` 打包成功；六张图资产名均在 .tmod 内（字节流 grep 探测）。
- **游戏内未测**（本环境无法进游戏、无截图/操作通道）：六图实际位置与段落顺序、窄窗口/不同 UI 缩放下的图片完整与可读性、切篇返回后的书签恢复，均待用户/Codex 复验。

---

## 2026-12-04 · 日记配图 ImmediateLoad 修复 —— 构建通过，游戏内未测

### 背景
Codex 复核 `01da71f` 指出：`BuildBody` 用默认异步模式请求纹理并立即取 `.Value`，冷启动首次翻到未加载的图可能取到透明占位纹理；`DiaryImageElement` 按占位尺寸定高且持续绘制同一纹理，真实图片加载后本页无法自行更新。

### 修订
- `DiaryUI.BuildBody` 请求配图改 `ModContent.Request<Texture2D>(img.Asset, AssetRequestMode.ImmediateLoad)`（新增 `using ReLogic.Content;`），同步取真实纹理后再构造元素计算宽高，六张图共用这一处。
- 顺手修正 `DiaryContent` 里 `DiaryImage` 注释的「-1 = 标题后」说明（循环只处理非负块号、六图均非负），改为「块序号从 0 起」。

### 验证
- `dotnet build` 0 错误 0 警告、`.tmod` 打包成功。
- **游戏内未测**（本环境无法进游戏）：重启客户端后首次打开带图篇停留原页即见比例正确的插画、切篇返回后的书签恢复，均待用户实测。

---

## 2026-12-04 · 日记六图验收收尾 —— ✅ 验收通过（Codex 静态复核 + 用户游戏内确认）

### 结论
日记六图（feat `01da71f` + 修复 `717ec63`）通过 Codex 静态复核与用户游戏内验收。最终验收版本 `717ec63`：六图按任务单插入对应篇目、纸页宽度等比缩放随正文滚动、冷启动首次翻页即见比例正确的插画（`AssetRequestMode.ImmediateLoad` 同步加载）、切篇返回书签恢复，均通过。本轮交付完成。

### 归档
- 日记原稿 `小鲸鱼的日记.txt` / `小鲸鱼的故事.txt` 在 `人设/`，六图在 `Content/Diary/`，代码在 `DiaryContent.cs` / `DiaryUI.cs`，均随 git 走。
- 本轮两份公共区补丁与临时任务单已清理。
- 待办：深海秘密剧情后续（长期记忆/赠画/递画场景，见 TASKS）；GitHub 推送仍等用户明确指示。

---

## 2026-12-05 · 1.0.2 发布准备（本地包 + 工坊公告）—— 构建通过，待 Codex 复核

### 做了什么
- 版本号 `build.txt` 1.0.1 → **1.0.2**（上轮 commit `82b0b9f`）；changelog 新增 1.0.2 日记条目；工坊/游戏内简介补日记说明并修正旧名「小鲸鲸→小鲸鱼」。
- 新建 `发布说明/Steam工坊更新公告.txt`：合并 1.0.2 / 1.0.1 / 1.0.0 三版公告（从新到旧）。1.0.2 用任务单 Codex 提供的正文；1.0.1 保留 changelog 原文（密钥本机化等）；1.0.0 无原始公告，按首次发布（`v0.1.0` tag 后改 1.0.0）时的功能清单补写「首次发布」。
- 重新构建打包，成品 `ChatAssistant.tmod` 直接读取元数据核对：模组名 `ChatAssistant`、版本 `1.0.2`。

### 验证
- `dotnet build` 0 错误 0 警告。
- `.tmod` 元数据（长度前缀字符串）解析得 `name=ChatAssistant`（13 字节）、`version=1.0.2`（5 字节），偏移 297。
- 成品路径：`Documents/My Games/Terraria/tModLoader/Mods/ChatAssistant.tmod`；大小 25,197,162 字节、SHA-256 `098BC6F70C05EF340111D3FD96993E3159DA140103482119EF891916B7F1796B`（与 Codex 复核一致）。
- 游戏内未测（本环境无游戏通道）；十篇日记/六图/ImmediateLoad 修复均已在 2026-12-04 验收，本轮无代码改动，仅发布物料与文档。

### 修订（2026-12-05，Codex 复核后收尾）
- 成品大小 25,197,166 → **25,197,162**（前者为上一轮构建旧值；当前实测与 Codex 一致）。
- 1.0.1 公告两处标点恢复句号（「更换和清除。」「填入本机配置。」），与包内 `changelog.txt` 原文对齐；正式公告与 shared/mod 副本一致。

### 归档
- 本轮只做本地提交与打包，未推送、未线上发布（等用户确认）。
