# Stage G 一手源码调研：MCD2 (v1.2.2.0) 原生维度/裂隙切换、相机重置、KillZ 与边界坠落重生机制

- **调研日期**：2026-12-23
- **一手核验来源**：
  - NeoRune SDK 运行时反射库：`C:\Users\juro0\.nuget\packages\neoruneextended.sdk\1.2.0\tools\api\1.2.2.0.json.gz`
  - 游戏程序集与脚本缓存：`C:\Game\Minecraft underground 2\dixiacheng2\Minecraft Dungeons II v1.2.2.0\Dungeons\Binaries\WinGDK\Dungeons-WinGDK-Shipping.exe`、`Script\Binds.Cache`
  - 解包资产：`C:\Game\Minecraft underground 2\dixiacheng2\ziyuanwenjian\Dungeons\Content\Spicewood\...`

---

## 一、官方“维度/筛界(Sift)/裂隙”切换真相与可调用 API

1. **地图架构事实**：
   - 全游戏**没有独立的筛界 `.umap` 关卡**。仅存在 `Menu_Spicewood.umap`、`Overworld.umap` 和 `Maps/Procedural/*_Tiles.umap`。
   - 官方的筛界（Sift）、地牢（Dungeon）、裂隙（Rift）均是在 `Overworld.umap` 内通过程序化瓦片流送 + 传送门切换实现，**不调用 `OpenLevel`**。
2. **原生子系统反射边界**：
   - `UProceduralAreaMissionSubsystem`、`UWorldTeleportHandlerSubsystem`、`UTransitionScreenFunctionLibrary`、`UTeleportationBlueprintLibrary` 在 1.2.2.0 反射面中均无暴露函数；`UDoorTeleportationSubsystem` 仅暴露内部 Overlap 回调，无 `Teleport()` 入口。
3. **真正可调用的官方裂隙穿越视听特效（关键发现）**：
   - 原生裂隙门视觉基类 `BP_SpicewoodTeleportDoor_VisualAsset_RiftMaster` 配置的 GameplayCue 为 **`GameplayCue.SW.Ability.ContemplateTeleport`**。
   - 对应 Cue Actor 为 **`/Game/Spicewood/Cues/Abilities/GCN_StartTeleportEffect.GCN_StartTeleportEffect_C`**，内置完整原版裂隙过渡表现：
     - `UPostProcessComponent`（`Timeline_PPTransition`）
     - `NS_RiftTeleportScreenEffect`（裂隙屏幕粒子）
     - `SM_RiftTeleportShell` + `MI_RiftTransitionGlow`（裂隙辉光）
     - `sfx_prop_riftTeleport_play`（原版裂隙传送音效）
   - C# 可通过 `UGameplayCueFunctionLibrary.ExecuteGameplayCueOnActor` / `AddGameplayCueOnActor` 触发（并可对 `GCN_StartTeleportEffect_C` 做直接 Spawn 兜底）。

---

## 二、相机“从天而降”根因与原生修复

- **根因**：`APlayerCharacter.CameraSpringArm`（`ULovikaSpringArmComponent`）启用了 `bEnableCameraLag`。瞬移后 `PreviousDesiredLoc` 仍滞留在旧坐标，导致相机从高处缓慢插值下坠。
- **原生 3 步瞬切方案（均已核验可写/可调用）**：
  1. 传送前暂存并关闭 `springArm.bEnableCameraLag = false`、`springArm.bEnableCameraRotationLag = false`；
  2. 使用 `player.K2_TeleportTo(destLoc, destRot)` + `player.OnLocalPlayerTeleported()`，落地高度改为贴地胶囊偏移（约 `+92cm`，非 `+160cm`）；
  3. 立即调用 `springArm.Reinitialize()` + `PlayerCameraManager.SetGameCameraCutThisFrame()`，延迟约 `0.06s` 后恢复 `bEnableCameraLag` / `bEnableCameraRotationLag`。

---

## 三、`Z = -18000` 触发 `KillZ` 导致 256ms 暴毙的根因与修复

- `AWorldSettings.KillZ` 与 `bEnableWorldBoundsChecks` 均带 `CPF_BlueprintReadOnly`，C# 仅可读不可写。
- `Z = -18000` 低于世界 `KillZ`，所有刷出的敌人（含 1000 HP Boss）在 256ms 内被引擎 `FellOutOfWorld` 瞬杀。
- **修复**：UE `KillZ` 仅检测 `Z < KillZ`，无上限。将隔离维度坐标改为**远距正高空 `(-600000, -600000, +18000)`**（白盒兜底 `+8000`），既远离主世界无穿帮，又彻底脱离 `KillZ` 处死区。

---

## 四、官方“脱离地图边界 / 坠落重生”机制（无空气墙）

1. **原版 GAS 完整链路**：
   - 触发源：`AKillBlockVolume`（`/Script/Dungeons.KillBlockVolume`，内含 `UKillVolumeComponent KillVolume`）或 `UOuchWaterBlockTrigger` 触发事件 **`SW.Event.HandleKillzone`**。
   - 处理技能：`UGA_HandleKillzone` → 施加 `SW.State.Life.Killzoned` → 施加 `SW.GameplayEffect.Damage.Instant.Killzone`（扣少量血）→ 等待 `TeleportDelay` → 激活 **`UGA_TeleportToSafePoint`**。
   - 安全点记录：`APlayerCharacter.KnownSafePositions`（`TArray<FVector>`，UProperty 可读写）。
   - 演出与音效：`ABP_PlayerBase` 播放 `Player_Respawn_v1..v6`（附带 `sfx_player_respawnTown_fall_Play` / `sfx_player_respawnTown_foleyV1..V6`），配合 `sfx_player_hurt` / `sfx_player_teleport_finish`。
2. **迁移至《无尽裂隙》的方案**：
   - **移除 `RiftCage` 空气墙**与 `760cm` 水平强制拉回；
   - **进房时重置并写入 `APlayerCharacter.KnownSafePositions`** 为当前房间安全地面点，防止原版安全点传送把玩家送回主世界或上一关；
   - **双层原版触发**：在每个裂隙房间下方生成原生 `AKillBlockVolume`（`Z = floorZ - 450`，覆盖房间底部与外围），并在 `Tick` 中增加兜底——若 `playerLoc.Z < floorZ - 400` 且不处于 `Killzoned` 冷却中，直接调用 `USWAbilitySystemComponent.GetASC(hero).SendSimpleGameplayEvent(GameUI.Tag("SW.Event.HandleKillzone"))`。

---

## 五、普通野怪血量被钳制到 `8 / 12 / 20` 的根因

- `/Script/SpicewoodGAS.ATR_Health` 的上限属性名是 **`HealthMax`**（不是 `MaxHealth`）。
- 必须先 `SetNumericAttributeBase(asc, HealthMax, targetHp)`，再 `SetNumericAttributeBase(asc, Health, targetHp)`，否则会被 `PreAttributeBaseChange` 钳回原版小怪的默认 `HealthMax`。
