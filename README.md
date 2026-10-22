# ChatAssistant（聊天助手）— 现状快照

> 项目现在是什么（验证有效后更新）。

## 现在是什么

一个 tModLoader mod（泰拉瑞亚 1.4.4.9 / net8.0 / C# 12）：开局自带一个**城镇 NPC**，玩家能跟它聊天、查游戏内信息。

**已实现**：
- 城镇 NPC：开局自动在出生点生成，原版 AI（游荡/坐下/回家/事件反应）
- **两条对话通道**：① 全局聊天框 → 全房广播回复；② 点 NPC 对话框 → 私密回复
- 异步调 DeepSeek（OpenAI 兼容接口），中文回复
- 查询层：玩家（坐标/群系/血魔/背包/装备/buff）、世界（时间/天气/月相/难度/boss/事件）、附近（NPC/怪物/掉落）
- 会话管理：按玩家存最近 10 轮历史（多轮上下文）；全局通道「判断接话」（不接话零输出，叫「小助手」强制回应）
- 配置（api key / 地址 / 模型 / 超时）

**未实现**（见 TASKS.md）：
- 联机消息路由打磨（第六轮）
- NPC 本地化名字（现显示类名 AssistantNPC）、正式精灵图
- 历史持久化、wiki 知识库

## 已验证

- 单机：两条通道都能对话、多轮上下文、判断接话 ✅
- 能答「我在哪/几点/打过哪些 boss/背包里有什么」等实时问题 ✅

## 如何构建

```bash
cd ChatAssistant
dotnet build
```

产物 → `Documents/My Games/Terraria/tModLoader/Mods/ChatAssistant.tmod`

## 文档导航

- [SPEC.md](SPEC.md) — 项目应该成为什么（宪法）
- [TASKS.md](TASKS.md) — 接下来做什么
- [LOG.md](LOG.md) — 怎么一步步变成现在
