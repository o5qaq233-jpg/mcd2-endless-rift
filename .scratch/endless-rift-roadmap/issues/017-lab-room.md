# 017 · 独立窗口走动与碰撞

[项目入口](../README.md) · [任务看板](../TASKBOARD.md) · [参考资料](../KNOWLEDGE.md#试玩和地图) · [开发约束](../ROADMAP.md#开发约束)

- 模块　C · RiftLab 独立试玩
- Priority　P1
- Model　A1 / Antigravity · Gemini 4 Neon（High）
- 备选　C1 / Codex · GPT-6.3-Astra（High）
- 分配依据　适合跨模块分析、运行环境设计与三维视觉验证
- Status　done
- 负责人　Antigravity
- 验证　独立试玩
- Blocked by　[016 验证 RiftLab 运行环境](016-lab-feasibility.md)

## 交付目标

不启动二代就可在一间白模房内控制角色。

## 验收标准

- [x] 读取统一地图数据，展示地面、墙、掩体与角色朝向。
- [x] 移动不能穿墙，重置恢复出生点，错误地图报出原因。
- [x] 窗口可独立关闭，不依赖真实游戏角色或存档。

## 验证与交接

准备可重置的独立场景，告诉玩家当前状态、操作及预期，等待反馈后继续。标注哪些行为仍由模拟实现。

范围仅限本单交付。发现额外问题时记录关联编号，避免捎带修改其他功能。

- 复现入口与版本　双击 `tools/RiftLab/index.html` 或运行 `powershell -ExecutionPolicy Bypass -File tools/RiftLab/start-lab.ps1`（RiftLab v1，零依赖二代游戏）
- 变更和验证证据　升级 `tools/RiftLab/runner.js` 与 `index.html`（2.5D/2D 视图、角色朝向箭头、围墙/掩体防穿墙、R 重置、中文错误地图拦截）；离线 `lab-suite.mjs`、`view-test.cjs`、`bench.cjs`、`convert.cjs --check` 全通过，详见 [riftlab-engine-validation.md](../evidence/riftlab-engine-validation.md)
- 玩家反馈、风险及知识库更新　玩家实测确认独立研发引擎（RiftLab v2 独立试玩与 3D 积木编辑工具链）全部已测完，2026-12-27 归档结单；已记入 KNOWLEDGE.md
