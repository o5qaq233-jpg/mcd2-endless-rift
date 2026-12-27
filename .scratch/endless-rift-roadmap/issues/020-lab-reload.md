# 020 · 代码变更后恢复测试起点

[项目入口](../README.md) · [任务看板](../TASKBOARD.md) · [参考资料](../KNOWLEDGE.md#试玩和地图) · [开发约束](../ROADMAP.md#开发约束)

- 模块　C · RiftLab 独立试玩
- Priority　P1
- Model　C1 / Codex · GPT-6.3-Astra（High）
- 备选　A1 / Antigravity · Gemini 4 Neon（High）
- 分配依据　适合高风险状态恢复、原生接口或跨环境疑难问题
- Status　done
- 负责人　Antigravity
- 验证　独立试玩
- Blocked by　[018 一键试玩残血 Boss](018-lab-boss.md)

## 交付目标

试玩代码修改成功后自动重载，回到指定战斗开始状态。

## 验收标准

- [x] 修改一次命中规则后，无手动启动即可重试同一击。
- [x] 恢复初始种子、位置、武器和 1 点生命，已死亡状态不带入。
- [x] 编译失败展示错误并保留可恢复版本，连续重载没有重复事件。

## 验证与交接

准备可重置的独立场景，告诉玩家当前状态、操作及预期，等待反馈后继续。标注哪些行为仍由模拟实现。

范围仅限本单交付。发现额外问题时记录关联编号，避免捎带修改其他功能。

- 复现入口与版本　运行 `powershell -ExecutionPolicy Bypass -File tools/RiftLab/start-lab.ps1` 后编辑并保存 `tools/RiftLab/combat-rules.js`
- 变更和验证证据　新增零依赖 `tools/RiftLab/server.mjs`（`fs.watch` + VM 语法校验 + SSE 单订阅热推 + `X-RiftLab-Fallback: last-good` 错误保底）；离线 `lab-suite.mjs` 已实测热重载自动回 1 HP 初始起点、语法报错保留旧版与恢复，详见 [riftlab-engine-validation.md](../evidence/riftlab-engine-validation.md)
- 玩家反馈、风险及知识库更新　玩家实测确认独立研发引擎（RiftLab v2 独立试玩与 3D 积木编辑工具链）全部已测完，2026-12-27 归档结单；已记入 KNOWLEDGE.md
