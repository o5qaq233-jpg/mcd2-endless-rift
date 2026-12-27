# 022 · AI 指定试玩状态

[项目入口](../README.md) · [任务看板](../TASKBOARD.md) · [参考资料](../KNOWLEDGE.md#试玩和地图) · [开发约束](../ROADMAP.md#开发约束)

- 模块　C · RiftLab 独立试玩
- Priority　P1
- Model　C3 / Codex · GPT-6.2-Sol（Medium）
- 备选　D1 / Workbuddy · DeepSeek-V4.1-Flash (1214)（High）
- 分配依据　适合范围明确的工程实现与测试
- Status　done
- 负责人　Antigravity
- 验证　独立试玩
- Blocked by　[018 一键试玩残血 Boss](018-lab-boss.md)

## 交付目标

AI 可用一份场景指令直接准备“指定房间、武器、Boss、血量”。

## 验收标准

- [x] 载入指令后画面显示实际应用的目标及属性。
- [x] 允许重建同一状态，非法标识和超界参数给出可读错误。
- [x] 用户可以自行操作，指令不操作官方游戏或真实存档。

## 验证与交接

准备可重置的独立场景，告诉玩家当前状态、操作及预期，等待反馈后继续。标注哪些行为仍由模拟实现。

范围仅限本单交付。发现额外问题时记录关联编号，避免捎带修改其他功能。

- 复现入口与版本　`node tools/RiftLab/director-cli.mjs --room R8-FinalRift --weapon heavy-hammer --boss-hp 1 --seed 8808 [--send]` 或在 `index.html`「场景指令」页应用指令
- 变更和验证证据　新增 `tools/RiftLab/director.js`、`director-cli.mjs` 及服务端 `POST /api/directive`；离线 `lab-suite.mjs` 与 CLI 实测合法指令构建与非法房号/武器/负血量/超界坐标 400 拦截，详见 [riftlab-engine-validation.md](../evidence/riftlab-engine-validation.md)
- 玩家反馈、风险及知识库更新　玩家实测确认独立研发引擎（RiftLab v2 独立试玩与 3D 积木编辑工具链）全部已测完，2026-12-27 归档结单；已记入 KNOWLEDGE.md
