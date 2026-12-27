# 053 · 完整森林主题房

[项目入口](../README.md) · [任务看板](../TASKBOARD.md) · [参考资料](../KNOWLEDGE.md#试玩和地图) · [开发约束](../ROADMAP.md#开发约束)

- 模块　H · 地图生产
- Priority　P2
- Model　A1 / Antigravity · Gemini 4 Neon（High）
- 备选　C1 / Codex · GPT-6.3-Astra（High）
- 分配依据　适合跨模块分析、运行环境设计与三维视觉验证
- Status　playtest
- 负责人　Antigravity
- 验证　二代实机
- Blocked by　[049 保护人工精修并合并 AI 更新](049-map-roundtrip.md)、[051 中文方块选择器](051-asset-picker.md)、[052 大小房与通路检查](052-map-scale.md)

## 交付目标

用自有布局组合林地、地标与战斗空地，完成一次生成和人工精修。

## 验收标准

- [ ] 入口到出口有视觉引导，边缘与背景衔接自然。
- [ ] 树木掩体不遮挡关键战斗区域，校验出生点与通路。
- [ ] 实机完成一场战斗和离场，记录性能及与预览差异。

## 验证与交接

先做离线回归。仅在当前测试角色可安全操作时，请玩家按下方步骤短测。注明版本、实测结果与未覆盖项，模拟通过不能代替实机结果。

范围仅限本单交付。发现额外问题时记录关联编号，避免捎带修改其他功能。

- 复现入口与版本　打开 `tools/RiftLab/index.html` →「引擎对照」页点击「053 森林主题房」（或在「场景指令」选择 `053 森林主题房 · 古道林间空地`），可切「实战引擎 v2」试打或「3D 积木编辑」人工精修；离线校验：`node tools/RiftLab/theme-rooms-check.mjs`
- 变更和验证证据　新增 `tools/RiftLab/theme-rooms.js`（`T53-ForestGlade`，4200×3200，20 块全部取自 050 编目 1.2.2.0 可放置森林资产）、`theme-rooms-check.mjs` 与报告 [053-054-theme-rooms.md](../evidence/053-054-theme-rooms.md)；离线验证入口木桥至东侧哨站大门视觉引导、中央空地 100% 无遮挡、100cm/65cm A* 通路可达、人工锁定地标在 AI 周边重生成中完整保留及模拟战斗波次无越界（`THEME_ROOMS_CHECK_OK`）
- 玩家反馈、风险及知识库更新　待玩家在 RiftLab 试玩并人工微调，后续在二代 1.2.2.0 实机完成一场森林房战斗与离场以记录实机性能及与预览差异
