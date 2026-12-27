# 049 · 保护人工精修并合并 AI 更新

[项目入口](../README.md) · [任务看板](../TASKBOARD.md) · [参考资料](../KNOWLEDGE.md#试玩和地图) · [开发约束](../ROADMAP.md#开发约束)

- 模块　H · 地图生产
- Priority　P1
- Model　C2 / Codex · GPT-6.2-Sol（High）
- 备选　A1 / Antigravity · Gemini 4 Neon（High）
- 分配依据　适合需要串联多处调用与验证的核心逻辑
- Status　done
- 负责人　Antigravity
- 验证　独立试玩
- Blocked by　[048 积木式地图编辑](048-block-editor.md)

## 交付目标

AI 生成地图后可手工改动，局部再生成时保留锁定区域。

## 验收标准

- [x] 地块有稳定标识，人工修改可被识别和锁定。
- [x] 预览新增、删除与冲突，取消无副作用，应用可撤销。
- [x] 手工桥梁锁定后重生成周边森林，保存重开桥梁仍一致。

## 验证与交接

准备可重置的独立场景，告诉玩家当前状态、操作及预期，等待反馈后继续。标注哪些行为仍由模拟实现。

范围仅限本单交付。发现额外问题时记录关联编号，避免捎带修改其他功能。

- 复现入口与版本　打开 `tools/RiftLab/index.html` →「积木锁定」页 →「加载手工桥梁示范」→「AI 局部重生成周边森林（预览差异）」
- 变更和验证证据　在 `tools/RiftLab/map-roundtrip.js` 实现稳定 `blockId`、人工来源识别与锁定、AI 更新差异预览（新增/删除/冲突高亮）、取消严格零副作用（预览不自增全局序号）、应用保护全部锁定块并压入撤销栈；离线 `lab-suite.mjs` 已验证 5 块锁定木桥在重生成与保存重开后 100% 一致，详见 [riftlab-engine-validation.md](../evidence/riftlab-engine-validation.md)
- 玩家反馈、风险及知识库更新　玩家实测确认独立研发引擎（RiftLab v2 独立试玩与 3D 积木编辑工具链）全部已测完，2026-12-27 归档结单；已记入 KNOWLEDGE.md
