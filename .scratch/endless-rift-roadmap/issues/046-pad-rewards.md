# 046 · 奖励和装备比较手柄操作

[项目入口](../README.md) · [任务看板](../TASKBOARD.md) · [参考资料](../KNOWLEDGE.md#界面) · [开发约束](../ROADMAP.md#开发约束)

- 模块　G · 手柄
- Priority　P1
- Model　C3 / Codex · GPT-6.2-Sol（Medium）
- 备选　D1 / Workbuddy · DeepSeek-V4.1-Flash (1214)（High）
- 分配依据　适合范围明确的工程实现与测试
- Status　playtest
- 负责人　Antigravity
- 验证　二代实机
- Blocked by　[045 开局选装手柄导航](045-pad-loadout.md)

## 交付目标

用手柄完成选卡、重抽、装备比较与确认。

## 验收标准

- [ ] 三张卡与可操作按钮都可达，禁用项不能误触。
- [ ] 重抽、关闭比较和返回后焦点合理，长按不重复领取。
- [ ] 纯手柄连续完成两次选择，角色控制恢复。

## 验证与交接

先做离线回归。仅在当前测试角色可安全操作时，请玩家按下方步骤短测。注明版本、实测结果与未覆盖项，模拟通过不能代替实机结果。

范围仅限本单交付。发现额外问题时记录关联编号，避免捎带修改其他功能。

- 复现入口与版本　`probes/RiftBossProbe-0.4.9/` + `release/RiftBossProbe-0.4.9/`，详见 [0.4.9 手柄验证记录](../evidence/049-gamepad-ui.md)
- 变更和验证证据　`RiftRewardMenu` 全量接入 `RiftPadNav` 四行二维网格导航，碎片不足/满血/已重抽/达上限按钮自动 `SetIsEnabled(false)` 且移出焦点环；新增可纯手柄浏览的「装备对比」二级弹窗（支持切换卡 1/2/3 与当前局内装备对比，关闭返回原按钮）；重抽后自动回落卡 1、选卡后落到门 1、原地包扎/升阶状态变化实时重连并安全回退焦点；`InputEvent_IsRepeat` + 提交锁防长按重复领取；菜单期间屏蔽 Boss 地面掉落手柄 A 键误拾，选门后调用 `RestoreGameplayControl()` 恢复角色控制；`.NET 10` Release 编译打包 0 错误，`Auto049Gamepad`（57 项）与 `Auto049Unified` 全通过。
- 玩家反馈、风险及知识库更新　待玩家在测试角色二代实机纯手柄连续完成两关选卡、对比、重抽与进门验收（037 完整局内装备替换 UI 上线后可复用同一对比弹窗框架）；已登记至 `KNOWLEDGE.md`。
