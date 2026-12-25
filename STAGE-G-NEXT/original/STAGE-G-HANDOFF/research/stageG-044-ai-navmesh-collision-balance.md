# Stage G 一手源码与资产调研（0.4.4）：动态竞技场 NavMesh 绕障、原版怪物 AI 仇恨/走位、投射物/防跳墙碰撞与原版血量/伤害基准

- **调研日期**：2026-12-25
- **目标版本**：Minecraft Dungeons II v1.2.2.0（Project Spicewood / `NeoRuneExtended.Sdk 1.2.0`）
- **一手核验来源**：`1.2.2.0.json.gz`、`NeoRune.Game.dll`、`global.ucas`、`Overworld.umap`、`MW_FIGHT_003.umap`、`BP_Projectile.uasset`、`BP_SpiderWebProj.uasset`、`BP_PlayerCharacter.uasset`、`ST_Archetype_Melee/Ranged.uasset`、`ST_Spider/Creeper/Witch.uasset`、`CT_GlobalDifficultySettings.uasset`。

## 一、NavMesh 与绕障寻路根因
1. 解码 `Overworld.umap` 全部 39 个 `ANavMeshBoundsVolume`，唯一覆盖原点 `(0,0)` 的 `NavMeshBoundsVolume_UAID_84A938E2410EEAB101` 世界范围为 **`X ∈ [-5980, +44020], Y ∈ [-25150, +94850], Z ∈ [-2900, +11100]`**。
2. `0.4.3` 将房间放在 `Z = +18000` 超出导航体顶面 `+6900 cm`，导致 `K2_ProjectPointToNavigation` 恒假，触发 `TickEnemyAiMovement` 每 `0.55s` 调用 `MoveToActor(..., bUsePathfinding: false)` 直线撞墙并打断 StateTree。
3. **修复**：将 `RiftDimZ` 移至 `+9500f`（落入原点导航体内部且高出地面 95m、远高于 `KillZ=-6400`）；对 `ARecastNavMesh` 设 `RuntimeGeneration = Dynamic` + `bRebuildAtRuntime = true`；方块设 `bCanEverAffectNavigation = true` + `UDungeonsNavMeshUtil.UpdateSceneComponentNavMesh`；掩体挂 `UDungeonsNavModifierComponent(UNavArea_Null)` 挖空障碍区域；建房后调用 `OnNavigationBoundsUpdated`。

## 二、原版怪物 AI 仇恨、索敌与自然走位路线
1. MCD2 怪物运行 **StateTree + GAS**（`ASWAIController` + `USWAIPerceptionComponent` + `UAIStateComponent`），以 `SW.State.AI.Aggro.Aggressive` 门控战斗状态。
2. 感知参数由 GAS 属性集 `ATR_AIBehavior` 控制（`SightPerceptionRadius`、`AggroEventRadius`、`LineOfSightDirectionalCone`、`PerceptionDelayUntilAggressive`、`PerceptionBuildUpTime`、`PerceptionDelayUntilIdle`）。
3. 原版走位（近战 `GA_EngageTargetMovement` / `GA_Flank` 包抄绕侧 / `GA_Roam` 游荡，远程 `GA_Retreat` 后撤横移，蜘蛛吐网+近战拉扯）全部由 StateTree 自动执行。
4. **修复**：通过 `ATR_AIBehavior` 拉大至 5000cm / 360° 全房索敌，并配置 `UAISenseConfig_Sight` + `AdditionalHostiles` + `ReportNoiseEvent` 唤醒原版仇恨；**当 `navMeshReady == true` 时彻底把移动控制权交还给原版 StateTree**，仅在 NavMesh 缺失时启用 2D 障碍物绕角寻路兜底。

## 三、掩体阻挡箭矢/蛛网与防跳上掩体
1. `BP_Projectile`（含骷髅箭）和 `BP_SpiderWebProj`（蜘蛛网）的 `ObjectType = ECC_GameTraceChannel9 (22)`，对 `WorldStatic` 走 **`ECR_Overlap`**（蜘蛛网对 `WorldDynamic` 更是 **`ECR_Ignore`**），命中地形靠 `BaseProjectile::OnOverlapBegin`。而 `AStaticMeshActor` 默认 `bGenerateOverlapEvents = false`，导致全部穿墙。
2. `BP_PlayerCharacter` 的 `JumpZVelocity = 1440 cm/s`、`MaxStepHeight = 110 cm`，玩家可登顶 `370~420 cm`。
3. **修复**：掩体与地板全部设为 `ECC_WorldStatic` + 全通道 `ECR_Block`（含 `ECC_GameTraceChannel9`）+ **`SetGenerateOverlapEvents(true)`**；掩体高度升至 `420 cm` + `CanCharacterStepUpOn = ECB_No` + `WalkableSlope_Unwalkable`。

## 四、二代原版怪物基础血量与威胁等级缩放曲线
1. 原版基础 `ATR_Health.HealthMax`：Skeleton `7`、Zombie `8`、Spider `15`、Creeper `17`、Pillager `20`、Vindicator `25`、Witch(Type2) `460`、Witch.Type3 `1000~1200`；玩家基础血量 `100 HP`。
2. `CT_GlobalDifficultySettings.uasset` 解码：TL1=`1.00×`、TL3=`1.10×`、TL4=`1.20×`、TL6=`1.41×`、TL8=`1.59×`、TL10=`1.79×`、TL12=`2.00×`、TL15=`2.33×`、TL20=`2.78×`。
3. **修复**：取消将所有小怪写死为 `120 HP` 的逻辑，改为读取各怪原版 `HealthMax` 并按 R1=`1.00×` → R7=`2.25×` 平滑递增；同时对标一代 Tower 将开局装备降回基础 3 件白装 + `1.0×` 攻击倍率，通过局内选卡与铁匠逐步成长。
