# 048 · 积木式地图编辑

[项目入口](../README.md) · [任务看板](../TASKBOARD.md) · [参考资料](../KNOWLEDGE.md#试玩和地图) · [开发约束](../ROADMAP.md#开发约束)

- 模块　H · 地图生产
- Priority　P1
- Model　A1 / Antigravity · Gemini 4 Neon（High）
- 备选　C1 / Codex · GPT-6.3-Astra（High）
- 分配依据　适合跨模块分析、运行环境设计与三维视觉验证
- Status　done
- 负责人　Antigravity
- 验证　独立试玩
- Blocked by　[017 独立窗口走动与碰撞](017-lab-room.md)

## 交付目标

在轻量三维场景中按网格放置、删除和旋转积木。

## 验收标准

- [x] 左键放置、右键删除，滚轮缩放，悬停预览当前格子。
- [x] 撤销与重做可还原位置和旋转，操作不误删相邻层。
- [x] 保存重开布局一致，能直接切到试玩视角。

## 验证与交接

准备可重置的独立场景，告诉玩家当前状态、操作及预期，等待反馈后继续。标注哪些行为仍由模拟实现。

范围仅限本单交付。发现额外问题时记录关联编号，避免捎带修改其他功能。

- 复现入口与版本　打开 `tools/RiftLab/index.html` → 顶部「3D 积木编辑」（配合「积木锁定」页与 2.5D 立体视角）
- 变更和验证证据　新增 `tools/RiftLab/map-roundtrip.js` 与 `index.html` 分层积木交互（左键放置、右键仅删当前层、Q/E 90° 旋转、滚轮缩放、悬停预览、Ctrl+Z/Y 撤销重做、本地与服务端保存重开、一键切回试玩同步碰撞）；离线 `lab-suite.mjs` 全通过，详见 [riftlab-engine-validation.md](../evidence/riftlab-engine-validation.md)
- 玩家反馈、风险及知识库更新　玩家实测确认独立研发引擎（RiftLab v2 独立试玩与 3D 积木编辑工具链）全部已测完，2026-12-27 归档结单；已记入 KNOWLEDGE.md
