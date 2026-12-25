# 004 · 两代知识库中文需求检索离线验证

[工单 004](../issues/004-knowledge-search.md) · [检索指南](../research/004-knowledge-search.md) · [条目源](../catalog/knowledge-entries.json) · [检索索引](../catalog/knowledge-index.json)

## 复现入口与版本

- 复现入口：`node tools/KnowledgeSearch/test-search.mjs`（另有 `node tools/KnowledgeSearch/knowledge.mjs build|search|check`），Node.js v22.23.4，零第三方依赖。
- 核对版本：一代 Tower `1.12.0.0–1.17.0.0`（002 文献核查）；二代 `1.2.2.0` / `NeoRuneExtended.Sdk 1.2.0`（003 索引）；Mod `RiftBossProbe-0.4.6` 源码（当前测试版 0.4.5，`evidence/045-arena.md`、`evidence/046-validation.md`）。
- 约束遵守：全程离线，未启动游戏，未读写真实存档；入库文件不含本机用户名、绝对用户路径、原始资产或二进制。

## 实测验证结果

1. **条目源与索引构建**：`build` 输出 `ok: true`、`entryCount: 25`、`terms: 207`、`contentHash: e1289303ca95d7f97c32d7326f03b6935f80180cc7819a350742efd2034a6831`。条目分布：一代 `mcd1` 9 条、二代 `mcd2` 11 条、Mod `mod` 5 条；验证状态分布：`实机已验证` 2、`离线核查·已证实` 9、`离线核查·待实机` 13、`留空待证` 1。`check` 输出 `ok: true`、`indexStatus: "ok"`、`errorCount: 0`，25 条全部通过 schema、出处行号、工单编号与稳定标识校验。
2. **验收样例一：搜「掉落」**：命中 2 条并按代际分组——一代 `mcd1.tower.mob-drops`（高塔怪物掉落：常规怪不掉装备与绿宝石、保留消耗品与灵魂；`1.12.0.0–1.17.0.0`；定位方式=文献核查 002 §2.4；失败路线含 Piggy Bank 文档冲突与 3 项留空；验证状态=离线核查·已证实）与二代 `mcd2.loot.native-drops-isolation`（原版怪物掉落隔离：仅裂隙归属怪物阻止装备/绿宝石进入主世界经济；`1.2.2.0 / Mod 0.4.6`；定位方式=文献核查 008 + 046；失败路线含「不得用全图清物品代替」「XPYieldMultiplier 未证实」；验证状态=离线核查·待实机）。两条均带出处 `sources` 与可复用案例（008/015、007/010 等）。
3. **验收样例二：搜「回城」**：命中 3 条，一代 / 二代 / Mod 三个代际分组齐全——`mcd1.tower.exit-suspend`（退塔挂起与扣命规则，`1.12.0.0–1.17.0.0`）、`mcd2.dimension.killzone-return`（KillBlockVolume → GA_HandleKillzone → KnownSafePositions 安全点与相机瞬切，`1.2.2.0`）、`mod.return.blank-world`（0.4.6 TryReturn 锚点+落点双重校验、RGRT046 六项分项、5 次自动重试后退出重试，`0.4.6`）。每条均显示定位方式、失败路线、验证状态、可复用案例、出处与版本。
4. **验收样例三：搜「绕墙」**：命中 2 条，二代 `mcd2.nav.navmesh-bounds`（Z=+18000 超出导航体顶面 +6900cm 导致 K2_ProjectPointToNavigation 恒假与每 0.55s 直线撞墙；修复为 Z=+9500 + Dynamic RecastNavMesh + navMeshReady 交还原版 StateTree）与 Mod `mod.nav.pathfinding`（0.4.6 TickEnemyAiMovement / TryComputeDetourWaypoint 兜底，RGNAV046 每房计数）。一代无此概念，不虚报分组。
5. **新增记录重建索引**：在临时副本追加 `mod.tmp.added`（demand=`临时测试词`）后，`build --entries tmp --out tmp-index` 输出 `ok: true`、`entryCount: 26`；`search 临时测试词 --index tmp-index --json` 命中 `mod.tmp.added`；对新副本 `check` 通过（`ok: true`）。不重建索引直接用旧索引 `check` 时返回 `ok: false`、`indexStatus: "stale"`，报「索引与条目源不同步」。
6. **失效引用检测**：临时坏条目 `mod.tmp.broken` 写入坏路径 `docs/not-exist.md#L1-L3`、越界行号 `probes/RiftBossProbe-0.4.6/ModActor.cs#L99999-L100000`、不存在稳定标识 `mcd2:func:/Script/No.Such#Missing`、不存在工单 `999`。`check` 返回退出码 1、`ok: false`，逐条报出 `路径不存在`、`行号超出范围`、失效 `stableId`、失效 `ticket`；`build` 同样返回退出码 1 且**不写出**索引文件。
7. **自动化套件**：`node tools/KnowledgeSearch/test-search.mjs` 输出 `allAssertionsPassed: true`，汇总 `entryCount: 25`、`dropGroups: ["mcd1:1","mcd2:1"]`、`returnGroups: ["mcd1:1","mcd2:1","mod:1"]`、`wallGroups: ["mcd2:1","mod:1"]`；隐私脱敏断言通过（`knowledge-entries.json` 与 `knowledge-index.json` 不含 `c:\users\` / `c:/users/` 与本机用户名）。

## 局限与后续关联

- 本验证属于离线检索与静态引用校验，不替代实机行为验收；条目中的「实机已验证」仅沿用 003 覆写表（刷怪子系统、背包快照），其余为离线核查或待实机，未新增任何实机结论。
- 条目为人工核实摘要，共 25 条，未覆盖主题需按 `research/004-knowledge-search.md` 第三节格式补充后重建；检索为子串匹配，不做中文分词或同义词自动扩展，别名需显式登记。
- 关联问题：`ModActor.cs` 刷怪音效路径 `SpiceWood` 与磁盘规范 `Spicewood` 大小写不一致（交 [064](../issues/064-combat-feedback.md)）；[008 隔离原版怪物掉落](../issues/008-loot-isolation.md) 仍待认领与实机；[050 按地貌编目二代场景资产](../issues/050-asset-catalog.md) 仍需本机解包资产目录，本单未改动其数据源。
