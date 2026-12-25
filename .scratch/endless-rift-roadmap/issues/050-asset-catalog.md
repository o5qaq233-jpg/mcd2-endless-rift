# 050 · 按地貌编目二代场景资产

[项目入口](../README.md) · [任务看板](../TASKBOARD.md) · [参考资料](../KNOWLEDGE.md#试玩和地图) · [开发约束](../ROADMAP.md#开发约束)

- 模块　H · 地图生产
- Priority　P1
- Model　D1 / Workbuddy · DeepSeek-V4.1-Flash (1214)（High）
- 备选　C3 / Codex · GPT-6.2-Sol（Medium）
- 分配依据　适合规则明确的数据处理、批量生成与回归检查
- Status　done
- 负责人　Workbuddy · DeepSeek
- 验证　离线核查
- Blocked by　[003 建立二代接口与资产索引](003-game-index.md)

## 交付目标

根据本机已索引资产识别方块、组合件、装饰和材质。

## 验收标准

- [x] 记录稳定标识、来源地貌、尺寸、碰撞和可用性，未知值保留未知。
- [x] 森林和丛林各给可追溯样例，区分可放置与待实测。
- [x] 报告重复与缺失引用，仅输出元数据，不提交原始资产。

## 验证与交接

用可复现样例记录输入、结果与局限。不得因静态检查通过而宣称真实游戏行为已验证。

范围仅限本单交付。发现额外问题时记录关联编号，避免捎带修改其他功能。

- 复现入口与版本　`node tools/AssetCatalog/test-catalog.mjs`（Node.js v22.23.4 / .NET 10 10.0.405；MCD2 `1.2.2.0` / `NeoRuneExtended.Sdk 1.2.0`；先运行 `node tools/Mcd2Index/scan.mjs scan --assets-dir <本机解包资产目录>` 生成 `.local` 完整索引），详见 [编目指南](../research/050-asset-catalog.md) 与 [验证证据](../evidence/050-asset-catalog.md)
- 变更和验证证据　新增 `tools/AssetCatalog/catalog.mjs`（`build`/`check`/`samples`）与 `test-catalog.mjs`，新增入库元数据 `catalog/mcd2-scene-assets.json`（2,477 条：block 304 / kit 413 / decor 1,494 / material 263 / unknown 3；可放置 2,061 / 待实测 414 / 不可用 2；森林 306、丛林 30；尺寸与碰撞全部 `unknown`；catalogHash `3d254f56…`）。`scan.mjs` 重跑与 003 的 `overallHash e66d5b19…` 一致；`build`/`check` 通过；`test-catalog.mjs` 输出 `allAssertionsPassed: true`：森林 6 条、丛林 7 条可追溯样例各含「可放置」与「待实测」；报告 2 个缺失主资产的孤立 `.ubulk`（`SM_Campfire`）与 5 组同名重复（含 `SM_CampFire`/`SM_Campfire` 大小写变体）；两次 build 字节一致，手改 `dimensions` 后 check 失败；`catalog` 目录无原始资产文件。
- 玩家反馈、风险及知识库更新　仅离线元数据编目，未新增实机结论：`可放置` 仅静态候选，尺寸/碰撞保留 unknown，真实行为待 053/054 实机；`LushT1→jungle` 为植被特征推断映射（索引无名为 Jungle 的完整地貌目录，仅 DingyJungle 1 个预置件），已标 `evidence: inferred` 待 054 复核；编目依赖本机 `.local` 完整索引（gitignore 不入库）。已更新 `KNOWLEDGE.md` 并新增 `research/050-asset-catalog.md`、`evidence/050-asset-catalog.md`；`SM_Campfire` 缺失与大小写并存问题已报告，`SpiceWood` 大小写仍归 064。
