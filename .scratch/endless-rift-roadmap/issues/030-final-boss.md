# 030 · 第八房独立首领

[项目入口](../README.md) · [任务看板](../TASKBOARD.md) · [参考资料](../KNOWLEDGE.md#战斗) · [开发约束](../ROADMAP.md#开发约束)

- 模块　D · 战斗与寻路
- Priority　P1
- Model　A1 / Antigravity · Gemini 4 Neon（High）
- 备选　C1 / Codex · GPT-6.3-Astra（High）
- 分配依据　适合跨模块分析、运行环境设计与三维视觉验证
- Status　playtest
- 负责人　Antigravity
- 验证　二代实机
- Blocked by　[028 独立刷怪与逐个核对结果](028-wave-director.md)

## 交付目标

最终房与中段女巫有明显区别，首领有可识别的技能和可靠结算。

## 验收标准

- [ ] 验证目标首领实际生成及至少一次技能释放，记录真实类型。
- [ ] 失败可降级并明确标注，替代女巫不能计为目标首领通过。
- [ ] 死亡只结算一次，清理召唤物与未结束的攻击。

## 验证与交接

先做离线回归。仅在当前测试角色可安全操作时，请玩家按下方步骤短测。注明版本、实测结果与未覆盖项，模拟通过不能代替实机结果。

范围仅限本单交付。发现额外问题时记录关联编号，避免捎带修改其他功能。

- 复现入口与版本　`probes/RiftBossProbe-0.4.7/`（第八房目标 `SW.Mob.SupremeEvoker` / `BP_Illager_SupremeEvoker_C`，降级替代 `SW.Mob.Witch.Type3`）；短测步骤见 [0.4.7 离线验证与实机短测清单](../evidence/047-loot-roster-boss.md#玩家二代实机最简短测清单仅在测试角色执行)。
- 变更和验证证据　新增 `RiftFinalBoss.cs` 并接入 `ModActor.cs` / `RiftWaveDirector.cs`：记录真实类名与 `USWTypeComponent` 标签；过滤走位类 GAS 能力（`GA_Flank`/`GA_Roam` 等），要求目标为 `SupremeEvoker`、非降级且 `SkillCastCount>=1` 才计 `TargetBossPassed`；按宠物标签与 `!IsHostileTowards` 显式保护玩家 `SW.Mob.Wolf`/`SW.Mob.IronGolem` 等友方单位；支持生成失败与 8s 超时双路径降级至 `SW.Mob.Witch.Type3` 并锁定 `fb1_tpass0`/`boss-fallback`/`rift-run-complete-r8-fallback`；死亡幂等单次结算（`SettlementCount==1`），清理召唤物与护盾/尖牙/弹幕并取消激活技能、复位 `EncounterActive`，输出 `RGBOSS047_*`。已实测通过：`dotnet build` Release（0 错误）、`Auto046.ps1`、`Auto047.ps1`、`Auto047Integration.ps1`（覆盖真实首领、生成失败降级、8s 超时降级与宠物存活），详单见 [047 证据报告](../evidence/047-loot-roster-boss.md)。
- 玩家反馈、风险及知识库更新　待实机短测（测试角色推进至第 8 房，确认 `SupremeEvoker` 真实生成、至少 1 次技能释放、死亡清理与单次结算，并核对 `RGBOSS047_*`）。风险：1.2.2.0 `SW.Mob.SupremeEvoker` 尚未经实机生成验证，若原生蓝图缺失依赖触发降级，系统会按设计安全切 `Witch.Type3` 且拒记 `TargetBossPassed`，需据实机结果再评估替代独立首领。已同步登记至 [KNOWLEDGE.md](../KNOWLEDGE.md)。
