# 045 · 开局选装手柄导航

[项目入口](../README.md) · [任务看板](../TASKBOARD.md) · [参考资料](../KNOWLEDGE.md#界面) · [开发约束](../ROADMAP.md#开发约束)

- 模块　G · 手柄
- Priority　P1
- Model　C2 / Codex · GPT-6.2-Sol（High）
- 备选　A1 / Antigravity · Gemini 4 Neon（High）
- 分配依据　适合需要串联多处调用与验证的核心逻辑
- Status　playtest
- 负责人　Antigravity
- 验证　二代实机
- Blocked by　None

## 交付目标

建立通用焦点规则，进入选装界面即可用手柄。

## 验收标准

- [ ] 默认有明确焦点，方向键或摇杆可以到达所有套装和直接进入。
- [ ] 确认、取消及键鼠切换不会丢焦点或重复触发。
- [ ] 打开菜单时不误触战斗，关闭后恢复角色操作。

## 验证与交接

先做离线回归。仅在当前测试角色可安全操作时，请玩家按下方步骤短测。注明版本、实测结果与未覆盖项，模拟通过不能代替实机结果。

范围仅限本单交付。发现额外问题时记录关联编号，避免捎带修改其他功能。

- 复现入口与版本　`probes/RiftBossProbe-0.4.9/` + `release/RiftBossProbe-0.4.9/`，详见 [0.4.9 手柄验证记录](../evidence/049-gamepad-ui.md)（早先 0.4.6 初版见 [046-validation.md](../evidence/046-validation.md)）
- 变更和验证证据　抽取通用 `RiftPadNav` 网格焦点导航；`RiftLoadoutMenu` 覆写 `BP_GetDesiredFocusTarget()`、`BP_OnHandleBackAction()` 与 `OnKeyDown()`，实现 5 套装横向循环、取消按钮记忆回弹、焦点高亮、鼠标悬停同步、失焦恢复优先记忆键、repeat/双击防重、手柄 B/Esc 正确取消退出 `LoadoutWait` 及关闭后 `RestoreGameplayControl()`（`SetInputMode_GameOnly(pc, true)` + `SetFocusToGameViewport()`）；`.NET 10` Release 编译打包 0 错误，`Auto049Gamepad`（57 项）与 `Auto049Unified` 全通过。
- 剩余风险　需玩家在测试角色二代实机确认摇杆手感、键鼠混用与取消/确认后战斗控制恢复；离线结果不代替真机表现。
