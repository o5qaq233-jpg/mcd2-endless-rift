# 018 · 一键试玩残血 Boss

[项目入口](../README.md) · [任务看板](../TASKBOARD.md) · [参考资料](../KNOWLEDGE.md#试玩和地图) · [开发约束](../ROADMAP.md#开发约束)

- 模块　C · RiftLab 独立试玩
- Priority　P1
- Model　C2 / Codex · GPT-6.2-Sol（High）
- 备选　A1 / Antigravity · Gemini 4 Neon（High）
- 分配依据　适合需要串联多处调用与验证的核心逻辑
- Status　done
- 负责人　Antigravity
- 验证　独立试玩
- Blocked by　[017 独立窗口走动与碰撞](017-lab-room.md)

## 交付目标

进入窗口后角色已持指定武器，面前是剩 1 点生命的 Boss。

## 验收标准

- [x] 玩家能实际移动、挥砍，挥空不扣血，命中触发一次死亡。
- [x] 连续攻击不重复结算，重置后可以立刻再打一次。
- [x] 显示模拟范围，提供直接启动该场景的入口并邀请玩家试最后一击。

## 验证与交接

准备可重置的独立场景，告诉玩家当前状态、操作及预期，等待反馈后继续。标注哪些行为仍由模拟实现。

范围仅限本单交付。发现额外问题时记录关联编号，避免捎带修改其他功能。

- 复现入口与版本　`tools/RiftLab/start-lab.ps1`（默认直达 `?scenario=boss-last-hit`）或打开 `tools/RiftLab/index.html` 点「一键 1 HP 残血首领」
- 变更和验证证据　新增 `tools/RiftLab/combat-rules.js`、`scenarios.json`（`boss-last-hit`）与 `runner.js` 单次死亡结算锁；离线 `lab-suite.mjs` 与 `view-test.cjs` 验证背对挥空 0 伤、正面一击唯一结算、连按防重结算与 R 重置再打，详见 [riftlab-engine-validation.md](../evidence/riftlab-engine-validation.md)
- 玩家反馈、风险及知识库更新　玩家实测确认独立研发引擎（RiftLab v2 独立试玩与 3D 积木编辑工具链）全部已测完，2026-12-27 归档结单；已记入 KNOWLEDGE.md
