# 055 · 裂隙背景与光照修整

[项目入口](../README.md) · [任务看板](../TASKBOARD.md) · [参考资料](../KNOWLEDGE.md#界面) · [开发约束](../ROADMAP.md#开发约束)

- 模块　I · 视觉与结算
- Priority　P2
- Model　A1 / Antigravity · Gemini 4 Neon（High）
- 备选　C1 / Codex · GPT-6.3-Astra（High）
- 分配依据　适合跨模块分析、运行环境设计与三维视觉验证
- Status　playtest
- 负责人　Antigravity
- 验证　二代实机
- Blocked by　None

## 交付目标

让平台边缘、俯视及切房过程保持一致的裂隙背景。

## 验收标准

- [ ] 从四边和高低视角检查主世界穿帮、接缝和闪烁。
- [ ] 背景不参与碰撞，亮度不掩盖敌人预警。
- [ ] 退出后恢复原光照与相机，连续进出无残留。

## 验证与交接

先做离线回归。仅在当前测试角色可安全操作时，请玩家按下方步骤短测。注明版本、实测结果与未覆盖项，模拟通过不能代替实机结果。

范围仅限本单交付。发现额外问题时记录关联编号，避免捎带修改其他功能。

- 复现入口与版本　`probes/RiftBossProbe-0.4.7/`（`RiftAtmosphereGuard.cs`、`RiftArenaBuilder.cs`、`ModActor.cs`）
- 变更和验证证据　升级 6 面无缝重叠深渊包围盒（含顶部封盖防天空穿帮与 `>=150cm` 错层防闪烁）、严格 `NoCollision` 审计、限制暗角 `<=0.36` 护敌人预警可读性，并以列表追踪全量光照/后处理体积确保退图清零（遥测 `RGATM047_*`）；`.NET 10 Release` 编译 0 错误，`Auto047VisualHudFeedback`、`Auto047`、`Auto047Integration`、`Auto046` 全通过，详见 [047-visual-hud-feedback.md](../evidence/047-visual-hud-feedback.md)
- 玩家反馈、风险及知识库更新　待玩家在测试角色二代实机沿四边/高低视角、切房及连续进出验证无穿帮无闪烁与光照复原；已登记至 `KNOWLEDGE.md`
