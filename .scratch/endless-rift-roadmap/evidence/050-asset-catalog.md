# 050 · 二代场景资产按地貌编目离线验证

[工单 050](../issues/050-asset-catalog.md) · [编目指南](../research/050-asset-catalog.md) · [编目元数据](../catalog/mcd2-scene-assets.json) · [003 索引验证](003-game-index.md)

## 复现入口与版本

- 目标版本：`MCD2 1.2.2.0` / `NeoRuneExtended.Sdk 1.2.0`；Node.js v22.23.4；.NET 10 SDK `10.0.405`（`tools/Mcd2Index/scan.mjs` 自动探测）；本机解包资产目录（不入库，仅用于本地离线扫描）。
- 复现入口：
  1. `node tools/Mcd2Index/scan.mjs scan --assets-dir <本机解包资产目录>` → `.scratch/endless-rift-roadmap/catalog/.local/mcd2-1.2.2.0-full.json.gz`
  2. `node tools/AssetCatalog/catalog.mjs build` → `catalog/mcd2-scene-assets.json`
  3. `node tools/AssetCatalog/catalog.mjs check` 与 `node tools/AssetCatalog/test-catalog.mjs`
- 约束遵守：全程离线，未启动游戏，未读写真实存档；编目只含元数据，不含 `.uasset/.umap/.ubulk` 等原始资产，不含本机用户名与绝对用户路径。

## 实测验证结果

1. **全量索引重跑与 003 一致**：`scan.mjs scan --assets-dir <本机解包资产目录>` 输出 `overallHash: e66d5b192ba03bbcec045381afa1b957d4468431959185dc04b535ef31c71834`、`assetsOk: 50,367`、`assetsMissingPrimary: 2`、`assetsUnrecognized: 4`、`missingSources: []`，与 003 入库清单一致。
2. **编目构建**：`catalog.mjs build` 输出 `ok: true`、`entriesTotal: 2,477`、`byKind: {block: 304, kit: 413, decor: 1,494, material: 263, unknown: 3}`、`byPlacement: {可放置: 2,061, 待实测: 414, 不可用: 2}`、`byBiome: {forest: 306, jungle: 30}`、`duplicateNameGroups: 5`、`missingReferences: 2`、`catalogHash: 3d254f5611d0653433f123bfa99d5f8e04d64f967b21dcf90a3012baa561f1f9`；输出文件 `catalog/mcd2-scene-assets.json` 约 0.7MB（仅元数据）。
3. **字段口径校验**：`catalog.mjs check` 输出 `ok: true`、`errorCount: 0`。2,477 条全部满足：`id` 为 `mcd2:asset:/Game/...` 稳定标识；`biome` 非空；`dimensions` 与 `collision` 全部为 `unknown`（未知值保留未知）；`availability` ∈ `indexed`（2,475）/ `missing_primary`（2）；`placement` ∈ `可放置`（2,061）/ `待实测`（414）/ `不可用`（2），且 `可放置` 恰等于 block+decor+material 之和。
4. **森林与丛林样例（可追溯、区分可放置与待实测）**：
   - 森林 6 条：可放置 `SM_ForestA1_EntranceBridge`（block）、`SM_ForestHouse_01`（block）、`SM_Tree_Spruce_1x1_Var1`（decor）、`MI_Grass_Forest`（material）；待实测 `BP_ForestHouse_01`（kit）、`BP_ForestA1_Woodcutter_Bridge`（kit）。
   - 丛林 7 条：可放置 `SM_LushCaves_LargeDripLeaf`、`SM_LushCaves_DripVine_Body`、`SM_LushCaves_LilyPad`（decor）、`SM_Lush_Boulder`（block）、`MI_LushCaves_Foliage`（material）；待实测 `BP_LushCaves_DripVines`（kit）、`Decor/Prefabs/DingyJungle/Jungle_DesignAssets/BlockCurve`（unknown）。
   - 每条样例均带 `kind / biome / placement / availability / why`，且 `test-catalog.mjs` 断言样例 id 全部存在于 `entries`、地貌一致、每个地貌同时含「可放置」与「待实测」；`jungle` 在 `biomes` 中标注 `evidence: "inferred"` 并说明 LushT1 推断依据与 DingyJungle 目录名依据。
5. **重复与缺失引用报告**：
   - 缺失主资产 2 项：`ForestA1/Props/CampFire/SM_Campfire` 与 `Generic/Props/CampFire/SM_Campfire`（仅有孤立 `.ubulk`，同目录已有大小写不同的 `SM_CampFire.uasset`），列入 `diagnostics.missingReferences`，并在 `entries` 中记为 `availability: missing_primary`、`placement: 不可用`，供 051 选择器拦截。
   - 同名跨目录重复 5 组 10 条：`SM_CampFire`×2、`SM_Campfire`×2、`SM_Fence_Corner`×2、`SM_Fence_End`×2、`SM_Fence_Straight`×2；`duplicateAssetIds: 0`。
   - 未识别文件 4 项 `.ushaderbytecode` 原样保留在 `diagnostics.unrecognizedFiles`，不纳入编目。
6. **自动化套件**：`node tools/AssetCatalog/test-catalog.mjs` 输出 `allAssertionsPassed: true`（`entriesTotal: 2477`、`forestEntries: 306`、`jungleEntries: 30`、`forestSamples: 6`、`jungleSamples: 7`、`duplicateNameGroups: 5`、`missingReferences: 2`）。其中：两次 `build` 到临时文件字节一致（确定性）；把一条 `dimensions` 手改为 `100x100x100` 后 `check` 返回退出码 1，报出「尺寸应保留 unknown」与「与重建结果不同步」；`catalog` 目录无任何原始资产扩展名文件；编目文本不含 `c:\users\` / `c:/users/` 与本机用户名。

## 局限与后续关联

- 本验证属于离线元数据编目与静态校验，不替代实机行为验收：`可放置` 仅为索引确认存在的静态网格/材质候选，尺寸与碰撞保留 `unknown`，实际碰撞、渲染、导航影响待 053/054 实机确认。
- `LushT1 → jungle` 为按植被特征的推断映射（索引无名为 Jungle 的完整地貌目录），需下游 054 或美术/实机复核；`kind` 的 block/decor 区分基于路径段规则，非官方分类。
- 编目依赖本机 `.local` 完整索引（gitignore 不入库），换机需先按 003 指南重跑 `scan.mjs scan`；本轮未改动 003 的入库清单/样例/差异文件。
- 关联问题：`SM_Campfire` 与 `SM_CampFire` 大小写并存导致的孤立 `.ubulk` 已在本单报告；`SpiceWood` 路径大小写问题仍归 [064](../issues/064-combat-feedback.md)；[051 中文方块选择器](../issues/051-asset-picker.md) 可按本编目的 `biome/kind/placement` 直接消费。
