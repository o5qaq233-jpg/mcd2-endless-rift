# 024 · 一键复现常用场景

[项目入口](../README.md) · [任务看板](../TASKBOARD.md) · [参考资料](../KNOWLEDGE.md#试玩和地图) · [开发约束](../ROADMAP.md#开发约束)

- 模块　C · RiftLab 独立试玩
- Priority　P1
- Model　D1 / Workbuddy · DeepSeek-V4.1-Flash (1214)（High）
- 备选　C3 / Codex · GPT-6.2-Sol（Medium）
- 分配依据　适合规则明确的数据处理、批量生成与回归检查
- Status　done
- 负责人　Antigravity
- 验证　独立试玩
- Blocked by　[018 一键试玩残血 Boss](018-lab-boss.md)

## 交付目标

从场景列表直接进入并反复重置测试。

## 验收标准

- [x] 至少收录最后一击、贴墙移动、武器伤害对比三个场景。
- [x] 每项显示前置状态、操作和预期，连续重置保持一致。
- [x] 损坏场景可单独跳过，其他场景可用。

## 验证与交接

准备可重置的独立场景，告诉玩家当前状态、操作及预期，等待反馈后继续。标注哪些行为仍由模拟实现。

范围仅限本单交付。发现额外问题时记录关联编号，避免捎带修改其他功能。

- 复现入口与版本　打开 `tools/RiftLab/index.html` → 右侧「场景指令」页选择预设场景（数据文件 `tools/RiftLab/scenarios.json`）
- 变更和验证证据　内置最后一击、贴墙移动、武器伤害对比与一号房标准起点 4 套场景（每项含前置/操作/预期）；`director.js#loadScenarios` 经 `lab-suite.mjs` 实测单条跳过损坏场景且其余场景正常可用，详见 [riftlab-engine-validation.md](../evidence/riftlab-engine-validation.md)
- 玩家反馈、风险及知识库更新　玩家实测确认独立研发引擎（RiftLab v2 独立试玩与 3D 积木编辑工具链）全部已测完，2026-12-27 归档结单；已记入 KNOWLEDGE.md
