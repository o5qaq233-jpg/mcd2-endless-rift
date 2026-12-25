# 003 · 二代 1.2.2.0 接口与资产索引离线验证

[工单 003](../issues/003-game-index.md) · [索引指南](../research/003-mcd2-index.md) · [1.2.2.0 清单](../catalog/mcd2-1.2.2.0-manifest.json) · [三域样例](../catalog/mcd2-1.2.2.0-examples.json) · [版本差异](../catalog/mcd2-diff-1.1.2.0-to-1.2.2.0.json)

## 扫描对象与工具版本

- 目标游戏版本：`MCD2 1.2.2.0`（对照历史版本：`1.1.2.0`）
- SDK 与绑定：`NeoRuneExtended.Sdk 1.2.0`（`1.2.2.0.json.gz`、`NeoRune.Game.dll`、`NeoRune.Abstractions.dll`、`src/*.cs`）及历史对照 `NeoRune.Sdk 1.0.0`（`25754144.json.gz`）
- 本机解包资产：相邻目录 `ziyuanwenjian/`（不入库，仅生成脱敏元数据）
- 工具入口：`tools/Mcd2Index/ReflectBindings`（.NET 10 Release 构建 0 警告 0 错误）与 `tools/Mcd2Index/scan.mjs`、`tools/Mcd2Index/test-index.mjs`（Node.js v24.11.0）
- 约束遵守：全程离线扫描，未启动游戏，未读写真实存档，入库文件不含本机用户名、绝对用户路径、原始资产或二进制。

## 实测验证结果

1. **全量扫描与诊断计数（1.2.2.0）**：
   - 反射类型：成功 `18,290`（`class` 8,105 / `struct` 7,350 / `enum` 2,323 / `delegate` 512），缺失路径 `0`，未识别类型 `0`。
   - C# 绑定对齐：导出 `18,432` 类，全部 `18,290` 个反射类型 100% 匹配，另有 `142` 个嵌套委托绑定类与 `0` 个畸形特性；SDK 辅助层扫描 `25` 个 `.cs` 文件 + `Abstractions` 共 `87` 类 / `688` 成员。
   - 成员三级分层：函数 `17,968`（`live_verified` 4 / `binding_callable` 16,685 / `name_only` 1,279）；属性 `48,947`（`live_verified` 0 / `binding_callable` 48,166 / `name_only` 781）。
   - 解包资产：扫描 `61,708` 个文件 → 成功索引 `50,367` 个主资产（`.uasset` 47,754 + `.umap` 2,613）与 `11,337` 个 `.ubulk` 伴生文件；检出 **2 个缺失主 `.uasset` 的孤立 `.ubulk`**（`ForestA1` 与 `Generic` 下的 `SM_Campfire`）及 **4 个未识别扩展名文件**（`.ushaderbytecode`）；未识别挂载点 `0`，重复资产 ID `0`。
2. **重复扫描确定性（`verify-repeatability`）**：
   - 同一输入独立执行两轮，`repeatabilityPassed: true`：
     - `overallHash` 两次一致：`e66d5b192ba03bbcec045381afa1b957d4468431959185dc04b535ef31c71834`
     - 全量 `.json.gz` 与 `manifest.json` 两次 SHA-256 均字节级一致。
3. **三域端到端定位（刷怪 / 背包 / 光照）**：
   - 全部目标类型、绑定方法/属性、SDK 辅助接口与资产均在 `mcd2-1.2.2.0-examples.json` 零缺失命中，且严格区分 `name_only`（如 `OnActorSpawned`、`GetEnchantmentEffect`、`OnInventoryChanged`、`BP_BabyZombie`）、`binding_callable`（如 `RequestSpawnActorGroupBP`、`EquipItem`、`TrySalvageItems`、`ABlendableLightingVolume`）与 `live_verified`（如 `RequestSpawnActorBP`、`GetEquippedItems`、`SpawnAndEquipItem`、`BP_Witch`、`/Engine/BasicShapes/Cube`）。
4. **跨版本差异与自动化断言（`node tools/Mcd2Index/test-index.mjs`）**：
   - 真实跨版本 `1.1.2.0 → 1.2.2.0` 产出 `+369 / -797 / ~547` 类型变更、`+718 / -506 / ~167` 成员变更与 `+3 / -1 / ~2` SDK 辅助类变更；旧版缺少解包资产时诚实标记 `skipped_one_side_missing_assets`。
   - 模拟双版资产目录断言验证资产级 `addedCount=1 / removedCount=1`、孤立伴生文件 `missingPrimaryForCompanion=1`、未识别扩展名 `unrecognizedFiles=1`。
   - 隐私脱敏断言通过：全部入库 JSON 不含本机用户名或绝对用户目录路径。

## 局限与后续关联

- 本验证属于离线索引与静态/元数据校验，不替代实机行为验收；覆写表 `mcd2-evidence-overlay.json` 仅对仓库既有实机证据明确支撑的符号授予 `live_verified`。
- 扫描过程中顺带发现 `probes/RiftBossProbe-0.4.6/ModActor.cs` 对刷怪音效路径写成 `SpiceWood`（磁盘规范路径为小写 `Spicewood`），本单不改业务代码，交由 [064](../issues/064-combat-feedback.md) 核查。
- 003 已就绪，可解锁 [050 按地貌编目二代场景资产](../issues/050-asset-catalog.md)；待 002 完成后一同解锁 [004 按中文需求查两代知识库](../issues/004-knowledge-search.md)。
