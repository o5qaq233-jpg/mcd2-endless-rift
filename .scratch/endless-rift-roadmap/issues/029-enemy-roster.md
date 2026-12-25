# 029 · 首批差异化敌群

[项目入口](../README.md) · [任务看板](../TASKBOARD.md) · [参考资料](../KNOWLEDGE.md#战斗) · [开发约束](../ROADMAP.md#开发约束)

- 模块　D · 战斗与寻路
- Priority　P1
- Model　A3 / Antigravity · Gemini 4 Helium（Medium）
- 备选　C2 / Codex · GPT-6.2-Sol（High）
- 分配依据　适合交互实现及边界清晰的玩法迭代
- Status　playtest
- 负责人　Antigravity
- 验证　二代实机
- Blocked by　[028 独立刷怪与逐个核对结果](028-wave-director.md)

## 交付目标

让不同房间实际出现近战、远程和区域威胁的不同组合。

## 验收标准

- [ ] 复核已配置但玩家未见的怪物，区分无效标签与生成失败。
- [ ] 普通与风险路线各演示至少两种可识别组合。
- [ ] 出生不重叠、不贴脸或卡墙，清场能进入下一步。

## 验证与交接

先做离线回归。仅在当前测试角色可安全操作时，请玩家按下方步骤短测。注明版本、实测结果与未覆盖项，模拟通过不能代替实机结果。

范围仅限本单交付。发现额外问题时记录关联编号，避免捎带修改其他功能。

- 复现入口与版本　`probes/RiftBossProbe-0.4.7/`（基于 `1.2.2.0` 实证 `SW_Mob_*.uasset` 清单）；短测步骤见 [0.4.7 离线验证与实机短测清单](../evidence/047-loot-roster-boss.md#玩家二代实机最简短测清单仅在测试角色执行)。
- 变更和验证证据　复核 0.4.6 全部 13 个怪物标签在 1.2.2.0 均存在真实 `SW_Mob_*.uasset`（0.4.4 玩家未见 R5–R8 源于 R3/R7 提前结束，且 0.4.6 未按路线分编）。新增 `RiftEnemyRoster.cs` 并接入 `RiftWaveDirector.cs` / `ModActor.cs`：普通路线 3 套（`normal-skirmish`/`normal-illager`/`normal-ambush`）与风险路线 2 套（`risk-siege`/`risk-hazard`）全用已核实 13 怪池且同房差异明显；实时将无效标签拦截为 `invalid-tag`（与原生 `failed`/`timeout` 分流并在 `invalid-mob-tag` 安全退场）；出生点校验满足距玩家 >=320cm、敌间距 >=180cm、离墙 >=180cm 且避开掩体 AABB，输出 `RGROS047_*`。已实测通过：`dotnet build` Release（0 错误）、`Auto046.ps1`、`Auto047.ps1`、`Auto047Integration.ps1`，详单见 [047 证据报告](../evidence/047-loot-roster-boss.md)。
- 玩家反馈、风险及知识库更新　待实机短测（测试角色至少各走 2 次普通门与风险门，核对同房组合差异、无卡墙/贴脸/重叠与 `RGROS047_*_ov0_fc0_wc0`）。风险：实机碰撞胶囊、地形高度差或个别高阶怪（如 `Husk`/`SkeletonStray`）实机生成耗时需实机验证。已同步登记至 [KNOWLEDGE.md](../KNOWLEDGE.md)。
