# 023 · 对比试玩与二代实机

[项目入口](../README.md) · [任务看板](../TASKBOARD.md) · [参考资料](../KNOWLEDGE.md#试玩和地图) · [开发约束](../ROADMAP.md#开发约束)

- 模块　C · RiftLab 独立试玩
- Priority　P1
- Model　A2 / Antigravity · Gemini 4 Carbon（High）
- 备选　C1 / Codex · GPT-6.3-Astra（High）
- 分配依据　适合独立核查实测证据与边界条件
- Status　playtest
- 负责人　Antigravity
- 验证　二代实机
- Blocked by　[018 一键试玩残血 Boss](018-lab-boss.md)、[021 打通地图与首条共享规则](021-shared-rules.md)

## 交付目标

建立按版本复用的行为对照报告，逐步提高独立试玩可信度。

## 验收标准

- [ ] 同一场景比较命中、扣血、死亡次数和墙体碰撞。
- [ ] 区分共用逻辑、校准模拟、存在偏差、缺少证据，标明容差。
- [ ] 故意改动一项数值能查出差异，未测原版 AI 不标为一致。

## 验证与交接

先做离线回归。仅在当前测试角色可安全操作时，请玩家按下方步骤短测。注明版本、实测结果与未覆盖项，模拟通过不能代替实机结果。

范围仅限本单交付。发现额外问题时记录关联编号，避免捎带修改其他功能。

- 复现入口与版本　`node tools/RiftLab/parity-check.mjs --write-browser-data`；或在 `tools/RiftLab/index.html` 切换「引擎对照」页查看 023 实时矩阵（对照 `0.4.9` 源码与 RiftLab v2）
- 变更和验证证据　新增 `tools/RiftLab/parity-check.mjs` 与 `parity-report-data.js`，并落盘可复用对照报告 [023-parity-report.md](../evidence/023-parity-report.md)；覆盖 11 项维度（共用逻辑 3 / 校准模拟 3 / 存在偏差 2 / 缺少证据 3），明确检出 `cards.json` 与 `0.4.9/RiftCardPool.cs` 的版本分叉，且 4 项故意变异自检（石柱偏移/碎片篡改/首领扣血归零/掩体移除）4/4 全部捕获，`PARITY_CHECK_OK`
- 玩家反馈、风险及知识库更新　原版怪物 AI、GAS 技能帧判定及角色存档零污染均严格标为「缺少证据」，不标为一致；待玩家用测试角色在二代 1.2.2.0 实机复核 P04/P05/P09/P10 并回填偏差数据
