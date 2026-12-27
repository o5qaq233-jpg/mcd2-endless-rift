# 019 · 地图和数值即时生效

[项目入口](../README.md) · [任务看板](../TASKBOARD.md) · [参考资料](../KNOWLEDGE.md#试玩和地图) · [开发约束](../ROADMAP.md#开发约束)

- 模块　C · RiftLab 独立试玩
- Priority　P1
- Model　C2 / Codex · GPT-6.2-Sol（High）
- 备选　A1 / Antigravity · Gemini 4 Neon（High）
- 分配依据　适合需要串联多处调用与验证的核心逻辑
- Status　done
- 负责人　Antigravity
- 验证　独立试玩
- Blocked by　[018 一键试玩残血 Boss](018-lab-boss.md)

## 交付目标

试玩窗口保持运行，移动墙体、改变 Boss 血量或武器伤害立即可见。

## 验收标准

- [x] 视觉和碰撞同步更新，不重开窗口，不重置无关状态。
- [x] 修改血量或伤害后下一次攻击按新值计算，显示已应用版本。
- [x] 无效输入保留上个有效状态，角色被新墙覆盖时有安全处理。

## 验证与交接

准备可重置的独立场景，告诉玩家当前状态、操作及预期，等待反馈后继续。标注哪些行为仍由模拟实现。

范围仅限本单交付。发现额外问题时记录关联编号，避免捎带修改其他功能。

- 复现入口与版本　打开 `tools/RiftLab/index.html` → 右侧「试玩热调」面板（拖动掩体滑杆、改目标生命/武器/伤害）
- 变更和验证证据　在 `runner.js` 实现 `updateCover`/`updateTargetHp`/`updateWeapon`/`updateDamage` 与角色被新墙覆盖自动安全挤出、非法输入回退与 `appliedVersion` 递增；离线 `lab-suite.mjs` 全通过，详见 [riftlab-engine-validation.md](../evidence/riftlab-engine-validation.md)
- 玩家反馈、风险及知识库更新　玩家实测确认独立研发引擎（RiftLab v2 独立试玩与 3D 积木编辑工具链）全部已测完，2026-12-27 归档结单；已记入 KNOWLEDGE.md
