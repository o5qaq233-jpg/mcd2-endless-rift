# 004 · 按中文需求查两代知识库

[项目入口](../README.md) · [任务看板](../TASKBOARD.md) · [参考资料](../KNOWLEDGE.md#知识库) · [开发约束](../ROADMAP.md#开发约束)

- 模块　A · 游戏研究与知识库
- Priority　P0
- Model　D1 / Workbuddy · DeepSeek-V4.1-Flash (1214)（High）
- 备选　C3 / Codex · GPT-6.2-Sol（Medium）
- 分配依据　适合规则明确的数据处理、批量生成与回归检查
- Status　done
- 负责人　Workbuddy · DeepSeek
- 验证　离线核查
- Blocked by　[002 一代 Tower 机制核查](002-tower-evidence.md)、[003 建立二代接口与资产索引](003-game-index.md)

## 交付目标

让新接手的 AI 从中文问题查到功能、证据与限制。

## 验收标准

- [x] 搜“掉落”“回城”“绕墙”可得到出处和版本，重名结果按游戏代际区分。
- [x] 每条结果标有定位方式、失败路线、验证状态与可复用案例。
- [x] 新增一条已核实记录后可重建索引，失效引用可被检测。

## 验证与交接

用可复现样例记录输入、结果与局限。不得因静态检查通过而宣称真实游戏行为已验证。

范围仅限本单交付。发现额外问题时记录关联编号，避免捎带修改其他功能。

- 复现入口与版本　`node tools/KnowledgeSearch/test-search.mjs`（Node.js v22.23.4；条目覆盖 MCD1 `1.12.0.0–1.17.0.0` / MCD2 `1.2.2.0` / Mod `0.4.6`），详见 [检索指南](../research/004-knowledge-search.md) 与 [验证证据](../evidence/004-knowledge-search.md)
- 变更和验证证据　新增 `tools/KnowledgeSearch/knowledge.mjs`（`build`/`search`/`show`/`check`）与 `test-search.mjs`，新增条目源 `catalog/knowledge-entries.json`（25 条：一代 9 / 二代 11 / Mod 5）与确定性索引 `catalog/knowledge-index.json`（207 词项，contentHash `e1289303…`）。`build`/`check` 通过，`test-search.mjs` 输出 `allAssertionsPassed: true`：搜「掉落」得一代+二代各 1 条、「回城」得一代+二代+Mod 各 1 条、「绕墙」得二代+Mod 各 1 条，每条均带定位方式、失败路线、验证状态、可复用案例、出处与版本；临时副本新增记录可重建并查到，索引过期与坏路径、越界行号、失效稳定标识、失效工单均被检测，`build` 在失效引用时拒绝写出索引。
- 玩家反馈、风险及知识库更新　本单仅离线检索与引用校验，未新增实机结论（2 条沿用 003 的 `实机已验证`，13 条 `离线核查·待实机`，1 条 `留空待证`）；条目为人工核实摘要，未覆盖主题需按指南补充，检索不做中文分词、别名需显式登记。已更新 `KNOWLEDGE.md` 并新增 `research/004-knowledge-search.md`、`evidence/004-knowledge-search.md`；顺带问题 `SpiceWood` 大小写归 064，008 掉落隔离仍待认领。
