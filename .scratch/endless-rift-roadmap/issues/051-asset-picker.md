# 051 · 中文方块选择器

[项目入口](../README.md) · [任务看板](../TASKBOARD.md) · [参考资料](../KNOWLEDGE.md#试玩和地图) · [开发约束](../ROADMAP.md#开发约束)

- 模块　H · 地图生产
- Priority　P1
- Model　A3 / Antigravity · Gemini 4 Helium（Medium）
- 备选　C2 / Codex · GPT-6.2-Sol（High）
- 分配依据　适合交互实现及边界清晰的玩法迭代
- Status　done
- 负责人　Antigravity
- 验证　独立试玩
- Blocked by　[048 积木式地图编辑](048-block-editor.md)、[050 按地貌编目二代场景资产](050-asset-catalog.md)

## 交付目标

通过分类、缩略图、中文别名、收藏与最近使用快速放置方块。

## 验收标准

- [x] 不输入英文即可从地貌分类找到并放置目标。
- [x] 别名搜索、无结果提示和缺图占位可用。
- [x] 收藏与最近使用重开保留，不可用资产不允许误放。

## 验证与交接

准备可重置的独立场景，告诉玩家当前状态、操作及预期，等待反馈后继续。标注哪些行为仍由模拟实现。

范围仅限本单交付。发现额外问题时记录关联编号，避免捎带修改其他功能。

- 复现入口与版本　打开 `tools/RiftLab/index.html` →「中文方块」页（由 `node tools/RiftLab/build-asset-palette.mjs` 从 050 编目生成 `asset-palette.js`）
- 变更和验证证据　接入 1.2.2.0 全部 2,477 条场景资产（森林 306 / 丛林 30 / 不可用 2），支持纯中文地貌与类型筛选、中文别名搜索、无结果提示、缺图占位、`localStorage` 持久化收藏与最近使用，以及选择器与编辑器双层强拦 2 个缺失主文件的 `不可用` 资产；离线 `lab-suite.mjs` 全通过，详见 [riftlab-engine-validation.md](../evidence/riftlab-engine-validation.md)
- 玩家反馈、风险及知识库更新　玩家实测确认独立研发引擎（RiftLab v2 独立试玩与 3D 积木编辑工具链）全部已测完，2026-12-27 归档结单；已记入 KNOWLEDGE.md
