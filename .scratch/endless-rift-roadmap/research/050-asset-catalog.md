# 050 · 二代 1.2.2.0 场景资产按地貌编目指南

[工单 050](../issues/050-asset-catalog.md) · [验证证据](../evidence/050-asset-catalog.md) · [编目元数据](../catalog/mcd2-scene-assets.json) · [知识库入口](../KNOWLEDGE.md) · [003 索引指南](003-mcd2-index.md)

## 一、数据流与复现前提

本单只输出元数据，不提交任何原始资产（`.uasset` / `.umap` / `.ubulk` 等）。输入为本机扫描产物：

```
本机解包资产目录（不入库）
  └─ node tools/Mcd2Index/scan.mjs scan --assets-dir <解包目录>
        └─ catalog/.local/mcd2-1.2.2.0-full.json.gz（gitignore，50,367 主资产）
              └─ node tools/AssetCatalog/catalog.mjs build
                    └─ catalog/mcd2-scene-assets.json（入库元数据，约 0.7MB，2,477 条）
```

本机复现命令（2026-12-26，Node.js v22.23.4，.NET 10 10.0.405，NeoRuneExtended.Sdk 1.2.0）：

```sh
# 1. 重新扫描本机解包资产生成完整索引（本机 assets-dir 示例，路径不入库）
node tools/Mcd2Index/scan.mjs scan --assets-dir "C:/Game/Minecraft underground 2/dixiacheng2/ziyuanwenjian"

# 2. 生成场景资产编目（先校验，再写文件；校验失败不写）
node tools/AssetCatalog/catalog.mjs build

# 3. 只读校验（schema、unknown 口径、样例、与完整索引重建结果逐字节同步）
node tools/AssetCatalog/catalog.mjs check

# 4. 查看森林/丛林可追溯样例
node tools/AssetCatalog/catalog.mjs samples forest
node tools/AssetCatalog/catalog.mjs samples jungle

# 5. 自动化验证（字段口径、样例、重复与缺失引用、仅元数据、确定性、篡改检测）
node tools/AssetCatalog/test-catalog.mjs
```

`scan.mjs` 本轮重跑输出与 003 入库清单完全一致：`overallHash e66d5b192ba03bbcec045381afa1b957d4468431959185dc04b535ef31c71834`、`assetsOk 50,367`、`assetsMissingPrimary 2`、`assetsUnrecognized 4`。

## 二、编目范围与字段口径

**范围**：`/Game/Spicewood/Art/Environment/**`（21 个地貌目录，4,206 项）与 `/Game/Decor/Prefabs/DingyJungle/**`（1 项 `BlockCurve`），共 4,207 项索引资产。只纳入四类场景资产（`static_mesh` / `blueprint` / `material`，以及 1 个 Jungle 预置件与 2 个缺失主资产的孤立 `.ubulk`），共 **2,477 条**；未纳入的 1,732 项（`other_uasset` 982、`texture` 659、`niagara_fx` 28、`animation` 16、`skeletal_mesh` 47）计入 `summary.outOfScopeCategories`，不臆测其场景用途。

| 字段 | 口径 | 取值 |
|---|---|---|
| `id` | 稳定标识，沿用 003 | `mcd2:asset:<UnrealPath>`，如 `mcd2:asset:/Game/Spicewood/Art/Environment/ForestA1/Architecture/SM_ForestHouse_01` |
| `kind` | 资产类型（按索引类别与路径段规则推断） | `block`=静态网格且路径含 Architecture/Structures/Blockers/TerrainPatch/PathRibs/Remnants/Carapaces/ChunkedNacre/FallingBlock/Shellglass/Interactable(s)/LevelGimmicks/Gimmicks/OutpostGate；`kit`=蓝图组合件 `BP_*`；`decor`=其余静态网格（Props/Nature/Lighting/Meshfades/FX 等）；`material`=材质；`unknown`=缺失主资产或类别不明 |
| `biome` | 来源地貌（按解包目录映射） | `forest`=ForestA1 / ForestA2 / ForestA2_WoodlandMansion；`jungle`=LushT1（**推断**）+ DingyJungle（目录名直含 Jungle）；`generic`=Generic / Interactables / MinecartStations；其余见 `biomes`（carapace / deepdark / desert / fungus / meadows / menu / peaks / plains / ravines / camp / town / wellspring） |
| `dimensions` | 几何尺寸 | **全部 `unknown`**：索引只记录路径、扩展名、分类、证据级别，不含包围盒；不得臆测 |
| `collision` | 碰撞 | **全部 `unknown`**：索引不含碰撞组件/通道数据；待实机或资产解析确认 |
| `availability` | 可用性 | `indexed`=索引确认主资产存在（2,475）；`missing_primary`=仅有孤立 `.ubulk` 缺主 `.uasset`，不可引用（2） |
| `placement` | 放置区分 | `可放置`=索引确认存在的静态网格/材质候选（2,061，**仅静态层，不代表实机验证**）；`待实测`=蓝图组合件或类别不明需运行时/实机确认（414）；`不可用`=缺失主资产（2） |
| `level` | 证据级别（沿用 003） | 环境资产在覆写表中未授予 `live_verified` / `binding_callable`，全部为 `name_only` |

> **不得越级**：`可放置` 只表示「索引存在且为静态网格/材质，可作为编辑器/数据层放置候选」；碰撞、尺寸、渲染、导航影响均未验证，真实游戏行为必须由后续实机（053/054）确认。

### 丛林（jungle）来源的诚实说明

索引中**没有**名为 Jungle 的完整地貌目录：唯一路径直含 Jungle 的是 `Decor/Prefabs/DingyJungle/Jungle_DesignAssets/BlockCurve`（索引类别 `other_uasset`，仅 1 件）。本编目按植被特征把 `LushT1`（藤蔓 DripVines、滴水叶 DripLeaves、睡莲/粉花 Foliage、孢子花 SporeBlossoms、阻挡巨石）**推断**为丛林候选来源，并在 `biomes[].evidence = "inferred"` 与 `note` 中显式标注；`DingyJungle` 条目按目录名归入 jungle 且 `placement=待实测`。下游 054 若在实机/美术确认前发现更合适的丛林地貌目录，只需改 `tools/AssetCatalog/catalog.mjs` 的 `BIOME_MAP` 后重跑 `build`。

## 三、统计摘要（`catalog/mcd2-scene-assets.json`）

- 总计 2,477 条：`block` 304、`kit` 413、`decor` 1,494、`material` 263、`unknown` 3。
- 放置：`可放置` 2,061、`待实测` 414、`不可用` 2。
- 主要地貌：generic 406、desert 362、forest 306、deepdark 300、plains 296、wellspring 213、meadows 138、town 134、camp 96、carapace 64、fungus 44、jungle 30、peaks 30、ravines 30、menu 28。
- `catalogHash`：`3d254f5611d0653433f123bfa99d5f8e04d64f967b21dcf90a3012baa561f1f9`（由 `biomes/summary/samples/diagnostics/entries` 的稳定 JSON 计算）。

## 四、森林与丛林可追溯样例

完整样例见编目 `samples` 字段与 `node tools/AssetCatalog/catalog.mjs samples <forest|jungle>`。

### 森林（forest，306 条编目）

| 放置 | 稳定标识 | kind | 说明 |
|---|---|---|---|
| 可放置 | `mcd2:asset:/Game/Spicewood/Art/Environment/ForestA1/Architecture/Bridges/SM_ForestA1_EntranceBridge` | block | 森林入口木桥（Architecture 静态网格） |
| 可放置 | `mcd2:asset:/Game/Spicewood/Art/Environment/ForestA1/Architecture/SM_ForestHouse_01` | block | 森林房屋主体 |
| 可放置 | `mcd2:asset:/Game/Spicewood/Art/Environment/ForestA1/Nature/Meshes/Trees/SM_Tree_Spruce_1x1_Var1` | decor | 云杉 1x1 植被 |
| 可放置 | `mcd2:asset:/Game/Spicewood/Art/Environment/ForestA1/Nature/Foliage/Forest_Grass/MI_Grass_Forest` | material | 森林草地材质 |
| 待实测 | `mcd2:asset:/Game/Spicewood/Art/Environment/ForestA1/Architecture/BP_ForestHouse_01` | kit | 森林房屋蓝图组合件 |
| 待实测 | `mcd2:asset:/Game/Spicewood/Art/Environment/ForestA1/Architecture/Bridges/BP_ForestA1_Woodcutter_Bridge` | kit | 伐木工桥蓝图组合件 |

### 丛林（jungle，30 条编目，LushT1 推断 + DingyJungle）

| 放置 | 稳定标识 | kind | 说明 |
|---|---|---|---|
| 可放置 | `mcd2:asset:/Game/Spicewood/Art/Environment/LushT1/Nature/DripLeaves/SM_LushCaves_LargeDripLeaf` | decor | 丛林滴水大叶 |
| 可放置 | `mcd2:asset:/Game/Spicewood/Art/Environment/LushT1/Nature/DripVines/SM_LushCaves_DripVine_Body` | decor | 丛林垂藤主体 |
| 可放置 | `mcd2:asset:/Game/Spicewood/Art/Environment/LushT1/Nature/Foliage/SM_LushCaves_LilyPad` | decor | 睡莲叶 |
| 可放置 | `mcd2:asset:/Game/Spicewood/Art/Environment/LushT1/Interactable/Blocker/SM_Lush_Boulder` | block | 丛林阻挡巨石（Blocker） |
| 可放置 | `mcd2:asset:/Game/Spicewood/Art/Environment/LushT1/Nature/Foliage/MI_LushCaves_Foliage` | material | 丛林植被材质 |
| 待实测 | `mcd2:asset:/Game/Spicewood/Art/Environment/LushT1/Nature/DripVines/BP_LushCaves_DripVines` | kit | 丛林垂藤蓝图组合件 |
| 待实测 | `mcd2:asset:/Game/Decor/Prefabs/DingyJungle/Jungle_DesignAssets/BlockCurve` | unknown | 唯一路径直含 Jungle 的预置件（`other_uasset`） |

## 五、重复与缺失引用报告（`diagnostics`）

1. **缺失主资产（2 项，列为 `不可用` 条目）**：
   - `/Game/Spicewood/Art/Environment/ForestA1/Props/CampFire/SM_Campfire`（仅 `SM_Campfire.ubulk`，同目录已有 `SM_CampFire.uasset` 主资产）
   - `/Game/Spicewood/Art/Environment/Generic/Props/CampFire/SM_Campfire`（仅 `SM_Campfire.ubulk`，同目录已有 `SM_CampFire.uasset` 主资产）
   - 原因：大小写不同的 `SM_CampFire`（主 `.uasset`）与 `SM_Campfire`（仅 `.ubulk`）并存；按大小写敏感的索引口径记为孤立伴生文件，引用时须统一用 `SM_CampFire`，`SM_Campfire` 不可引用。
2. **同名跨目录重复（5 组 10 条）**：`SM_CampFire`×2、`SM_Campfire`×2（均为缺失项）、`SM_Fence_Corner`×2、`SM_Fence_End`×2、`SM_Fence_Straight`×2（Generic 与 PlainsA1 各一份）。完整列表见 `diagnostics.duplicateNames.samples`（上限 25 组）。
3. **稳定标识重复**：`duplicateAssetIds = 0`（索引级无重复 ID）。
4. **未识别文件（4 项）**：`Dungeons/Content/ShaderArchive-*.ushaderbytecode`（着色器缓存，非 UE 逻辑资产），不纳入编目。

## 六、局限与后续

- 本单为离线元数据编目，不替代实机验收；`可放置` 只是静态候选，尺寸与碰撞全部保留 `unknown`，真实游戏行为待 053/054 实机确认。
- `LushT1 → jungle` 为推断映射（见第二节说明），需下游 054 或美术/实机复核；`kind` 的 block/decor 区分基于路径段规则，不是官方分类。
- 编目依赖本机 `.local/mcd2-1.2.2.0-full.json.gz`（gitignore，不入库）：换机复现需先按 003 指南运行 `scan.mjs scan --assets-dir <本机解包资产目录>`，再运行 `node tools/AssetCatalog/catalog.mjs build`。
- 关联后续：051 中文方块选择器（按 `biome/kind/placement` 过滤、拦截 `不可用` 条目、`unknown` 尺寸/碰撞显示为待实测）、053 森林主题房、054 丛林主题房；`SpiceWood` 大小写问题仍归 064。
