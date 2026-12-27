# 064 · 刷怪、击杀、强化和传送反馈

[项目入口](../README.md) · [任务看板](../TASKBOARD.md) · [参考资料](../KNOWLEDGE.md#验证) · [开发约束](../ROADMAP.md#开发约束)

- 模块　J · 验收与扩展
- Priority　P2
- Model　A3 / Antigravity · Gemini 4 Helium（Medium）
- 备选　C2 / Codex · GPT-6.2-Sol（High）
- 分配依据　适合交互实现及边界清晰的玩法迭代
- Status　playtest
- 负责人　Antigravity
- 验证　二代实机
- Blocked by　[028 独立刷怪与逐个核对结果](028-wave-director.md)

## 交付目标

让四类关键事件有清楚且可区分的视听提示。

## 验收标准

- [ ] 每个事件只触发一次，多怪同屏时控制并发与音量。
- [ ] 预警不遮挡攻击范围，静音时保留视觉信息。
- [ ] 切房或退出后特效与声音停止，资源缺失可降级。

## 验证与交接

先做离线回归。仅在当前测试角色可安全操作时，请玩家按下方步骤短测。注明版本、实测结果与未覆盖项，模拟通过不能代替实机结果。

范围仅限本单交付。发现额外问题时记录关联编号，避免捎带修改其他功能。

- 复现入口与版本　`probes/RiftBossProbe-0.4.7/`（`RiftFeedbackDirector.cs`、`ModActor.cs`，含设置按钮 `ToggleFeedbackMute`）
- 变更和验证证据　实现刷怪/击杀/强化/传送四类反馈唯一键去重、多怪并发上限（VFX≤3 / 音频≤3）与最小间隔节流、低缩放预警（`<=0.92`）、修复 `003` 发现的 `SpiceWood`→`Spicewood` 规范小写音频路径、静音保留视觉提示、资源缺失自动降级计数及切房/离场 `StopAllFeedback`（含 `StopPlayingID`）导出 `RGFB047_*`；`.NET 10 Release` 编译 0 错误，`Auto047VisualHudFeedback` 与 `Auto047Integration` 全通过，详见 [047-visual-hud-feedback.md](../evidence/047-visual-hud-feedback.md)
- 玩家反馈、风险及知识库更新　待玩家在测试角色二代实机验证四类声画辨识度、多怪同屏防爆音、静音视觉提示与切房退图停净；已登记至 `KNOWLEDGE.md`
