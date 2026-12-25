# 003 · 《我的世界：地下城 II》1.2.2.0 接口与资产离线索引指南

[工单 003](../issues/003-game-index.md) · [验证证据](../evidence/003-game-index.md) · [清单元数据](../catalog/mcd2-1.2.2.0-manifest.json) · [三域定位样例](../catalog/mcd2-1.2.2.0-examples.json) · [1.1.2.0→1.2.2.0 差异](../catalog/mcd2-diff-1.1.2.0-to-1.2.2.0.json) · [知识库入口](../KNOWLEDGE.md)

## 一、扫描架构与稳定标识规范

本地扫描器位于 `tools/Mcd2Index/`，由两部分组成（零第三方运行依赖，离线执行，不启动游戏，不导出原游戏二进制与资产）：

- `tools/Mcd2Index/ReflectBindings/`（.NET 10，内置 `System.Reflection.Metadata.PEReader`）：离线解析 `NeoRune.Game.dll` 与 `NeoRune.Abstractions.dll` 元数据，提取全部公共类型、方法签名、属性与字段，并通过 `NeoRune.UClassAttribute` / `UStructAttribute` / `UEnumAttribute` / `UDelegateAttribute` 精确回溯对应 Unreal 路径。
- `tools/Mcd2Index/scan.mjs`（Node.js 18+ ESM）：聚合四层数据源并输出确定性索引与诊断报告：
  1. **反射表层**：`neoruneextended.sdk/1.2.0/tools/api/1.2.2.0.json.gz`（及历史版本 `25754144.json.gz` 等）
  2. **C# 绑定层**：`NeoRune.Game.dll` + `NeoRune.Abstractions.dll` + `NeoRune.Game.json`
  3. **SDK 源码辅助层**：`neoruneextended.sdk/1.2.0/src/*.cs`
  4. **本机解包资产层**：`ziyuanwenjian/` 下的 `Dungeons/Content`、`Engine/Content` 与 `Plugins/*/Content`

### 1.1 确定性稳定标识（Stable ID）

所有标识仅由规范路径与成员名决定，不包含随机值、本机路径或时间戳；同一输入多次运行生成字节级一致产物：

| 层级 | 稳定标识格式 | 示例 |
|---|---|---|
| 反射/绑定类型 | `mcd2:type:<UnrealPath>` | `mcd2:type:/Script/SWCoreGameplay.ActorSpawnSubsystem` |
| 反射/绑定函数 | `mcd2:func:<UnrealPath>#<FuncName>` | `mcd2:func:/Script/SWCoreGameplay.ActorSpawnSubsystem#RequestSpawnActorBP` |
| 反射/绑定属性 | `mcd2:prop:<UnrealPath>#<PropName>` | `mcd2:prop:/Script/WorldLightRig.BlendableLightingVolume#AreaPreset` |
| SDK 辅助类/成员 | `mcd2:sdk:<FullName>[#<Member>]` | `mcd2:sdk:NeoRune.World#Spawn` |
| 解包资产 | `mcd2:asset:<CanonicalMountPath>` | `mcd2:asset:/Game/Spicewood/FX/Mob/NS_GenericMobSpawn` |

> **挂载点规范**：`Dungeons/Content/...` → `/Game/...`；`Engine/Content/...` → `/Engine/...`；`Dungeons|Engine/Plugins/.../<PluginName>/Content/...` 严格按首个 `/Content/` 映射为 `/<PluginName>/...`（避免插件内部再含 `Content` 子目录时拆出错误挂载点）。

### 1.2 三级证据分级规则

全部条目在扫描产物中显式区分三档，严格遵循 [开发约束](../ROADMAP.md#开发约束)——**不得把编译通过或离线仿真当成实机验证**：

| 级别标识 | 中文含义 | 判定依据 |
|---|---|---|
| `name_only` | **仅有名称** | 仅存在于 `1.2.2.0.json.gz` 反射元数据（如多播委托属性或未绑定的 `UFunction`）或解包磁盘目录中，尚未在 C# 绑定库暴露为可调用公共成员，或尚未在 Mod 代码中调用验证 |
| `binding_callable` | **接口可调用** | 在 `NeoRune.Game.dll` / `NeoRune.Abstractions.dll` / SDK `src/*.cs` 暴露为公共可调用方法/属性/类型（或资产已被 Mod 代码引用并通过离线构建/仿真），但缺少完整真机闭环证据 |
| `live_verified` | **实机验证** | 仅由受控覆写表 [mcd2-evidence-overlay.json](../catalog/mcd2-evidence-overlay.json) 人工审计授予，必须附带仓内实机报告/日志证据引用与明确适用边界 |

---

## 二、1.2.2.0 本机全量扫描统计（摘要）

完整机器可读统计见 [mcd2-1.2.2.0-manifest.json](../catalog/mcd2-1.2.2.0-manifest.json)，确定性总哈希：`e66d5b192ba03bbcec045381afa1b957d4468431959185dc04b535ef31c71834`。

| 扫描层 | 成功（OK） | 缺失 / 未匹配 | 未识别 | 备注 |
|---|---:|---:|---:|---|
| 反射类型（`1.2.2.0.json.gz`） | 18,290（class 8,105 / struct 7,350 / enum 2,323 / delegate 512） | `missingPath`: 0 | `unrecognizedKind`: 0 | 100% 命中 C# 绑定 |
| C# 绑定程序集（`NeoRune.Game.dll`） | 18,432 导出类型（18,290 匹配反射） | 反射未匹配绑定: 0；绑定独有类型: 142（均为嵌套 `__DelegateSignature`） | 畸形自定义特性: 0 | 另有 `Abstractions` 37 类、SDK `src` 25 文件 / 87 类 / 688 成员 |
| 反射函数（UFunction） | 总计 17,968（`binding_callable`: 16,685，`live_verified`: 4） | — | — | `name_only`: **1,279**（未生成 C# 公共方法） |
| 反射属性（UProperty） | 总计 48,947（`binding_callable`: 48,166，`live_verified`: 0） | — | — | `name_only`: **781**（主要为多播委托/内部属性） |
| 解包资产（`ziyuanwenjian`） | 50,367 主资产（`.uasset` 47,754 + `.umap` 2,613）+ 11,337 `.ubulk` 伴生 | **2** 个孤立 `.ubulk` 缺失主 `.uasset` | **4** 个 `.ushaderbytecode` 非资产文件；未识别挂载点: 0；重复 ID: 0 | 覆盖 `/Game`（42,097）、`/Engine`（3,317）、`/R3`（2,583）、`/OreUI`（998）、`/SpicewoodUI`（875）等 40 个挂载点 |

### 检出的真实缺失与异常项

1. **缺失主资产的孤立 `.ubulk`（2 项）**：
   - `Dungeons/Content/Spicewood/Art/Environment/ForestA1/Props/CampFire/SM_Campfire.ubulk`
   - `Dungeons/Content/Spicewood/Art/Environment/Generic/Props/CampFire/SM_Campfire.ubulk`
   （后续 050 编目森林/通用地貌资产时须跳过或标为缺失，不可直接引用。）
2. **未识别扩展名文件（4 项）**：
   - `Dungeons/Content/ShaderArchive-Dungeons-PCD3D_SM5/SM6.ushaderbytecode` 与 `ShaderArchive-Global-PCD3D_SM5/SM6.ushaderbytecode`（着色器缓存，非 UE 逻辑资产）。
3. **顺带发现的代码路径大小写风险（归属 064 核查，本单不改业务代码）**：
   - `probes/RiftBossProbe-0.4.6/ModActor.cs` 第 2013–2014 行引用了 `/Game/Spicewood/Audio/Wwise/Events/SpiceWood/...`（大写 `W`），而磁盘规范路径为小写 `Spicewood`（`/Game/Spicewood/Audio/Wwise/Events/Spicewood/Mobs/Mob_spawn/Spawn/sfx_mob_spawn_medium_Play`）。Windows 文件系统虽通常大小写不敏感，但 UE 对象路径在打包/跨层查表时应统一以规范大小写为准，已记入关联工单 [064](../issues/064-combat-feedback.md)。

---

## 三、三域端到端定位范例（刷怪 / 背包 / 光照）

以下条目均由扫描器直接从 1.2.2.0 数据提取，完整 JSON 见 [mcd2-1.2.2.0-examples.json](../catalog/mcd2-1.2.2.0-examples.json)。

### 3.1 刷怪（Spawn）

| 维度 | 稳定标识 | C# 绑定 / 规范路径 | 证据级别 | 说明与局限 |
|---|---|---|---|---|
| 核心子系统 | `mcd2:type:/Script/SWCoreGameplay.ActorSpawnSubsystem` | `UE.SWCoreGameplay.UActorSpawnSubsystem` | `live_verified` | 通过 `USubsystemBlueprintLibrary.GetWorldSubsystem` 获取；StageF 0.7.0、BossProbe 0.1.1、0.4.4 均已实机生成敌人 |
| 核心生成接口 | `mcd2:func:/Script/SWCoreGameplay.ActorSpawnSubsystem#RequestSpawnActorBP` | `void RequestSpawnActorBP(FGameplayTag TypeTag, FTransform Transform, EActorSpawnPriority SpawnPriority, AActor Owner, APawn Instigator, ESpawnActorCollisionHandlingMethod CollisionHandlingOverride, UObject ResponseInterfaceObject, UObject IndividualActorConstructObject)` | `live_verified` | 已实机验证原生 `SW.Mob.Zombie`、`SW.Mob.Witch.Type3` 等；失败回调不暴露详细错误码（见 028） |
| 备选生成接口 | `mcd2:func:/Script/SWCoreGameplay.ActorSpawnSubsystem#RequestSpawnActorGroupBP` | `void RequestSpawnActorGroupBP(UActorGroupSpawn, EActorSpawnPriority, UObject)` | `binding_callable` | C# 可调用，尚未在裂隙项目实机验证 |
| 仅有名称成员 | `mcd2:prop:/Script/SWCoreGameplay.ActorSpawnSubsystem#OnActorSpawned` / `#OnConstructedActorSpawnFailed` | 反射为 `ActorSpawnFuncCall__DelegateSignature`，C# 未暴露属性 | `name_only` | C# 不可直接订阅，需通过 `ResponseInterfaceObject` + 超时兜底 |
| 视听特效接口 | `mcd2:func:/Script/GameplayAbilities.GameplayCueFunctionLibrary#ExecuteGameplayCueOnActor`、`NiagaraFunctionLibrary#SpawnSystemAtLocation`、`MSAudioStatics#PostEventAtLocation` | 对应 `UGameplayCueFunctionLibrary` / `UNiagaraFunctionLibrary` / `UMSAudioStatics` | `binding_callable` | 0.4.2–0.4.6 离线编译与审计通过，实机特效/音效专项验收待 064 |
| 相关资产 | `mcd2:asset:/Game/Spicewood/Art/Characters/Enemies/Witch/BP_Witch`（`live_verified`）<br>`mcd2:asset:/Game/Spicewood/FX/Mob/NS_GenericMobSpawn`（`binding_callable`）<br>`mcd2:asset:/Game/Spicewood/Audio/Wwise/Events/Spicewood/Mobs/Mob_spawn/Spawn/sfx_mob_spawn_medium_Play`（`binding_callable`）<br>`mcd2:asset:/Game/Spicewood/Art/Characters/Enemies/BabyZombie/BP_BabyZombie`（`name_only`） | 解包全库敌人/刷怪相关资产共 2,293 项 | 见左列分级 | 明确区分实机已见蓝图、代码已引 VFX/SFX 与仅磁盘存在的敌人资产 |

### 3.2 背包与装备槽（Inventory）

| 维度 | 稳定标识 | C# 绑定 / 规范路径 | 证据级别 | 说明与局限 |
|---|---|---|---|---|
| 背包管理器 | `mcd2:type:/Script/InventorySystem.InventoryManagerComponent` | `UE.InventorySystem.UInventoryManagerComponent`（47 函数 / 5 属性） | `live_verified` | 0.4.3/0.4.4 实机已成功获取组件并读取入房原装快照；**完整离场还原与零污染闭环待 006/007/015 实机确认** |
| 读取快照接口 | `mcd2:func:/Script/InventorySystem.InventoryManagerComponent#GetEquippedItems` / `#GetAllItems` | `List<FInventoryEntry> GetEquippedItems()` / `GetAllItems()` | `live_verified` | 0.4.3 `RGAR043` 与 0.4.4 实机已采集；跨真实重启 `SessionUID` 稳定性待实机核查（见 `evidence/046-validation.md`） |
| 临时发装接口 | `mcd2:func:/Script/Dungeons.ActorUtil#SpawnAndEquipItem` | `void SpawnAndEquipItem(AActor Character, FGameplayTag ItemTag, List<FGameplayTag> AdditionalTags)` | `live_verified` | 0.4.3 实机已生成临时装备，但对宠物护符曾未自动绑定 `Talisman.Slot1..3`，需辅以 `EquipItem` |
| 换装与清理接口 | `#EquipItem`、`#UnequipItemFromSlot`、`#SetItemStackCount`、`#UpgradeItemPower`、`UInventoryHelperLibrary#TrySalvageItems`、`#CanSalvageItem` | 均在 `NeoRune.Game.dll` 暴露完整公共签名 | `binding_callable` | 0.4.4–0.4.6 离线仿真通过；`TrySalvageItems` 会附带产出绿宝石，需配合 007/015 实机核验零净变化 |
| 仅有名称成员 | `mcd2:func:/Script/InventorySystem.InventoryManagerComponent#GetEnchantmentEffect`<br>`mcd2:prop:/Script/InventorySystem.InventoryManagerComponent#OnInventoryChanged` | 仅存在于 `1.2.2.0.json.gz`，`NeoRune.Game.dll` 未生成公共成员 | `name_only` | C# Mod 不可直接调用或订阅 |
| 相关资产 | `mcd2:asset:/Game/Spicewood/Art/Characters/Player/Equipment/Artifacts/LightningRod/BP_LightningRod`<br>`mcd2:asset:/Game/Cues/Items/BP_PickupEmeraldNotifyStatic`<br>`mcd2:asset:/Game/Spicewood/Audio/Wwise/Events/Spicewood/UI/UI_Inventory/sfx_item_swordPlace_Play` | 解包全库装备/背包相关资产共 2,737 项 | `name_only` | 磁盘资产存在，尚未做独立蓝图加载实机校验 |

### 3.3 维度光照与深渊背景（Lighting）

| 维度 | 稳定标识 | C# 绑定 / 规范路径 | 证据级别 | 说明与局限 |
|---|---|---|---|---|
| 维度光照体 | `mcd2:type:/Script/WorldLightRig.BlendableLightingVolume` | `UE.WorldLightRig.ABlendableLightingVolume`（0 函数 / 6 可读写属性：`bUnbound`, `Priority`, `BlendWeight`, `BlendRadius`, `AreaPreset`, `bEnabled`） | `binding_callable` | 0.4.4 实机 10 房均录得 `light1` 采样，但 [001 复盘](../evidence/001-session-044.md) 明确指出单次采样不能证明全程光照与回城复原正确，故不越级标为 `live_verified`，待 011/055 实机验收 |
| 光照预设数据类 | `mcd2:type:/Script/WorldLightRig.AreaLightPresets` | `UE.WorldLightRig.UAreaLightPresets`（`LightingTag`, `LightPresets`, `LightFunctionMaterial`, `SkyboxMaterial`） | `binding_callable` | C# 绑定已暴露，当前 Mod 未直接读取 |
| 后处理暗角 | `mcd2:type:/Script/Engine.PostProcessVolume` | `UE.Engine.APostProcessVolume`（`bUnbound`, `Priority`, `BlendWeight`, `bEnabled`, `Settings`） | `binding_callable` | 0.4.4+ 用于裂隙边缘暗角，全程观感与退出清理待 055 |
| 仅有名称委托 | `mcd2:func:/Script/WorldLightRig.OnLightingPropertyChanged__DelegateSignature#OnLightingPropertyChanged__DelegateSignature` | 仅在反射表，无 C# 公共调用方法 | `name_only` | 不可直接调用 |
| 辅助生成接口 | `mcd2:sdk:NeoRune.World#Spawn`、`mcd2:sdk:NeoRune.GameUI#Tag` | `sdk/src/World.cs`、`sdk/src/GameUI.cs` | `live_verified` | 实机已验证用于生成基础 Actor 与构造 `SW.Lighting.*` 标签 |
| 相关资产 | `mcd2:asset:/Engine/BasicShapes/Cube`（`live_verified`）<br>`mcd2:asset:/Game/Spicewood/Materials/Master/M_SolidColour_Unlit`（`binding_callable`）<br>`mcd2:asset:/Game/Spicewood/Art/Blueprints/Rift/Materials/MI_RiftPortal`（`binding_callable`）<br>`mcd2:asset:/Game/Spicewood/Art/Blueprints/Rift/Materials/MI_RiftFog`（`binding_callable`）<br>`mcd2:asset:/Game/Spicewood/Core/Teleporters/TeleportDoorVisualAssets/Rifts/DestinationMaterials/T_RiftPortalView_DeepDark`（`name_only`） | 解包全库裂隙/光照相关资产共 142 项 | 见左列分级 | `Cube` 已实机验证可站立构建白模；3 层深渊材质在 0.4.4 已录得 `void7`，全程防穿帮与光照观感待 055 实机确认 |

---

## 四、跨版本差异比对能力（1.1.2.0 → 1.2.2.0 实测）

使用本机既有历史 SDK（`neorune.sdk/1.0.0`，目标游戏 `1.1.2.0` / `25754144.json.gz`）与当前 SDK（`neoruneextended.sdk/1.2.0`，目标游戏 `1.2.2.0` / `1.2.2.0.json.gz`）实跑 `diff`，完整结果见 [mcd2-diff-1.1.2.0-to-1.2.2.0.json](../catalog/mcd2-diff-1.1.2.0-to-1.2.2.0.json)：

| 维度 | `1.1.2.0` (`neorune.sdk/1.0.0`) | `1.2.2.0` (`neoruneextended.sdk/1.2.0`) | 变更统计 |
|---|---:|---:|---|
| 反射与绑定类型 | 18,718 | 18,290 | 新增 **369** / 移除 **797** / 变更 **547** |
| 成员（函数+属性） | 69,772 | 66,915 | 新增 **718** / 移除 **506** / 变更 **167** |
| SDK 辅助类 | 85 | 87 | 新增 **3**（`AssetAttribute`、`SideEndAttribute`、`TranslationAttribute`）/ 移除 **1**（`HttpSender`）/ 变更 **2** |
| 重点模块（`SWCoreGameplay`/`InventorySystem`/`WorldLightRig`/`Dungeons`） | — | — | 新增 **39** 类 / 移除 **6** 类 / 变更 **40** 类（如 `BaseCharacter` 属性 +1、`DungeonsGameMode` 函数签名变更等） |
| 资产集合比对 | 未提供 1.1.2.0 解包资产 | 50,367 主资产 | 如实输出 `skipped_one_side_missing_assets`（并在 `test-index.mjs` 中以模拟双版目录实测通过资产级增删 diff） |

---

## 五、可重复复现命令（供 004 与 050 直接调用）

在仓库根目录执行（需 Node.js 18+ 与 .NET 10；`scan.mjs` 会自动探测本机 `.NET 10`、SDK 与相邻 `ziyuanwenjian`，也支持参数显式覆盖）：

```sh
# 1. 全量扫描 1.2.2.0（全量压缩索引写入 gitignore 的 .local/，共享清单写入 catalog/）
node tools/Mcd2Index/scan.mjs scan \
  --out-manifest .scratch/endless-rift-roadmap/catalog/mcd2-1.2.2.0-manifest.json \
  --out-examples .scratch/endless-rift-roadmap/catalog/mcd2-1.2.2.0-examples.json

# 2. 校验重复扫描确定性（两次独立扫描校验 overallHash、gzip 与 manifest SHA-256 完全一致）
node tools/Mcd2Index/scan.mjs verify-repeatability

# 3. 检索本地全量索引（供 004 / 050 查类型、成员或资产）
node tools/Mcd2Index/scan.mjs query .scratch/endless-rift-roadmap/catalog/.local/mcd2-1.2.2.0-full.json.gz --q "ForestA1" --kind asset --limit 30

# 4. 跨版本差异比对（未来升级 1.2.3.0+ 时只需对比新旧 full.json.gz）
node tools/Mcd2Index/scan.mjs diff <old-full.json.gz> <new-full.json.gz> --out <diff.json>

# 5. 一键离线自检（涵盖 1.2.2.0 扫描、重复性、1.1.2.0→1.2.2.0 真实 diff、模拟资产增删/孤立/未识别与隐私脱敏）
node tools/Mcd2Index/test-index.mjs
```
