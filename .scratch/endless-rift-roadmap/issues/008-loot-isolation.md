# 008 · 隔离原版怪物掉落

[项目入口](../README.md) · [任务看板](../TASKBOARD.md) · [参考资料](../KNOWLEDGE.md#角色与返回) · [开发约束](../ROADMAP.md#开发约束)

- 模块　B · 角色隔离与稳定性
- Priority　P0
- Model　A1 / Antigravity · Gemini 4 Neon（High）
- 备选　C1 / Codex · GPT-6.3-Astra（High）
- 分配依据　适合跨模块分析、运行环境设计与三维视觉验证
- Status　playtest
- 负责人　Antigravity
- 验证　二代实机
- Blocked by　None

## 交付目标

只在裂隙所属怪物范围内阻止原版装备与绿宝石进入主世界经济。

## 验收标准

- [ ] 普通怪、首领、召唤物各验一次，检查死亡点、自动拾取与背包变化。
- [ ] 无安全拦截能力时报告缺口，不能用全图清物品代替。
- [ ] 主世界对照怪物掉落保持原行为，裂隙碎片独立结算。

## 验证与交接

先做离线回归。仅在当前测试角色可安全操作时，请玩家按下方步骤短测。注明版本、实测结果与未覆盖项，模拟通过不能代替实机结果。

范围仅限本单交付。发现额外问题时记录关联编号，避免捎带修改其他功能。

- 复现入口与版本　`probes/RiftBossProbe-0.4.7/`（独立自 `0.4.6` 基线，未改动 `0.4.6`），对应本机游戏 `1.2.2.0` + `NeoRuneExtended.Sdk 1.2.0`；短测步骤见 [0.4.7 离线验证与实机短测清单](../evidence/047-loot-roster-boss.md#玩家二代实机最简短测清单仅在测试角色执行)。
- 变更和验证证据　新增 `RiftLootGuard.cs` 并接入 `ModActor.cs` / `RiftWaveDirector.cs` / `RiftFinalBoss.cs`：仅对裂隙 `ABaseCharacter`（普通/首领/召唤物）拆除 `ULootDropComponent` 并 `ClearAbility(UGA_DropItem)`；房内三维边界盒仅拦绿宝石与装备（保留灵魂球/箭矢/食物/药水/TNT，禁止全图清物）；输出唯一 `RGLOT047_*` 审计绿宝石、新 UID、`StackCount` 增长与缺口。已实测通过：`dotnet build probes/RiftBossProbe-0.4.7/RiftBossProbe.csproj -c Release`（0 错误）、`Auto046.ps1`（`AUTO_046_OK`）、`Auto047.ps1`（`AUTO_047_UNIT_OK`）、`Auto047Integration.ps1`（`AUTO_047_INTEGRATION_OK`），详单见 [047 证据报告](../evidence/047-loot-roster-boss.md)。
- 玩家反馈、风险及知识库更新　待实机短测（测试角色前后击杀主世界对照怪 + 跑通裂隙并核对 `RGLOT047_*`）。风险：若 1.2.2.0 存在绕过 `ULootDropComponent`/`UGA_DropItem`/地面拾取 Actor 的原生 C++ 直发绿宝石逻辑，`RGLOT047_*` 将显式报告 `emerald-leak`/`item-leak`/`stack-leak` 缺口。已同步登记至 [KNOWLEDGE.md](../KNOWLEDGE.md)。
