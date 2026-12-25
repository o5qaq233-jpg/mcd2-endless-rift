# Stage G 一手源码调研（0.4.2）：AI 寻路/NavMesh、无损临时换装与二代原生刷怪特效

- **调研日期**：2026-12-24
- **一手来源**：`1.2.2.0.json.gz`、`NeoRune.Game.dll`、`ziyuanwenjian\Dungeons\Content\Spicewood`、`stageG017\Whitebox\make_8rooms.py`

---

## 一、怪物不会走路的根因与 `RiftCircuit8` 寻路方案

1. **AI 链路**：MCD2 怪物使用 `SWAIController` + `SWStateTreeComponent`（StateTree，非 BehaviorTree）+ GAS `GA_Chase`/`AT_Movement` → `SWAIPathFollowingComponent` → `UNavigationSystemV1`（`LovikaRecastNavMesh`）。`DeprecatedActorSetup` 已完整启动 AI，无需额外启动 BehaviorTree。
2. **站桩根因**：
   - `RiftCircuit8.umap` 烘焙产物不含预存 `RecastNavMesh`；MCD2 依赖运行时围绕 `NavigationInvoker` 在已注册 `ANavMeshBoundsVolume` 内动态生成 NavMesh。
   - 此前流送坐标 `(-600000, -600000, +18000)` 距原点 848,528 UU，超出 `Overworld` 的导航边界与 `InvokersMaximumDistanceFromSeed` 限制。
3. **双保险修复**：
   - 将 `RiftCircuit8` 流送坐标改为 **`(0, 0, +18000)`**（主世界原点正上方 180m，严格高于 `KillZ=-6400` 且处于世界导航 XY 域内）；流送后调用 `UNavigationSystemV1.OnNavigationBoundsUpdated(RiftNavigation)`、`RegisterNavigationInvoker(hero, 6000f, 8000f)` 与 `UDungeonsNavMeshUtil.UpdateSceneComponentNavMesh(...)`，并用 `K2_ProjectPointToNavigation` 实时探测；
   - **平地直驱兜底**：若 `K2_ProjectPointToNavigation` 为 `false`（静态 NavMesh 拒绝动态生成），自动通过 `UAIBlueprintHelperLibrary.GetAIController(mob).MoveToActor(hero, acceptanceRadius, true, false, true, null, true)`（`bUsePathfinding=false`）按近战追击 / 远程保持射程驱动移动，确保 100% 怪物会走会追。

---

## 二、临时实体换装（制式套）API 与安全边界

1. **可用接口**：
   - 快照与还原（均 `FUNC_BlueprintCallable`）：`UInventoryManagerComponent.GetComponent(hero)` → `GetEquippedItems()`、`EquipItem(SlotTag, OriginalUID)`、`UnequipItemFromSlot(SlotTag)`；
   - 生成并穿戴（`NeoRune.Game.dll` 已生成，`FUNC_Native`）：`UActorUtil.SpawnAndEquipItem(hero, ItemTag, emptyTags)`；
   - 清理临时物品（`FUNC_Native`）：`UInventoryHelperLibrary.TrySalvageItems(hero, tempUIDs)`（无静默 `RemoveItem`）。
2. **4 套已验证 `SW.Item.*` 标签**（规避可能不可分解的 `Talisman` 槽）：
   - **破阵者**：`SW.Item.GreatAxe` + `SW.Item.Shortbow` + `StalwartHelmet/Chest/Leggings/Boots` + `DeathcapMushroom/IronHideLute/Powershaker`
   - **巡林客**：`SW.Item.Dagger` + `SW.Item.Longbow` + `ScavengerHelmet/Chest/Leggings/Boots` + `LightningQuiver/FireworkQuiver/RallyingHorn`
   - **引雷师**：`SW.Item.Battlestaff` + `SW.Item.Bow` + `EvocationHelmet/Chest/Leggings/Boots` + `LightningRod/BlizzardStaff/CorruptedBeacon`
   - **兽群守望者**：`SW.Item.Glaive` + `SW.Item.Bow` + `WolfclutchHelmet/Chest/Leggings/Boots` + `CarapaceOcarina/Honeypot/TotemOfRegeneration`
3. **崩溃防污染机制**：
   - 将 `(OriginalSlotUIDs, TempSpawnedUIDs)` 写入独立 `ModSave`（`RiftGearRecovery`），正常退出或异常崩溃重进后自动恢复原装备并分解清理临时物品（实测需容忍 `TrySalvageItems` 产生的少量绿宝石）。

---

## 三、二代原生刷怪特效与音效

- **脚底预警光圈 Cue**：`UGameplayCueFunctionLibrary.ExecuteGameplayCueOnActor(mob, GameUI.Tag("GameplayCue.SW.HandleOnSpawnEffects"), new FGameplayCueParameters())`（触发常驻 `GCN_Generic_OnSpawn` → `NS_Pre_Spawn_Circle`）。
- **通用爆发粒子**：`UNiagaraFunctionLibrary.SpawnSystemAtLocation(..., Unreal.ObjectAt<UNiagaraSystem>("/Game/Spicewood/FX/Mob/NS_GenericMobSpawn.NS_GenericMobSpawn"), spawnLoc, ...)`。
- **原版 Wwise 音效**：`UMSAudioStatics.PostEventAtLocation(..., Unreal.ObjectAt<UAkAudioEvent>(isBoss ? ".../sfx_mob_spawn_large_Play.sfx_mob_spawn_large_Play" : ".../sfx_mob_spawn_medium_Play.sfx_mob_spawn_medium_Play"), GameUI.Tag("SW.Audio.Category.Mob.Hostile.Type1.Spawn"), spawnLoc, new FRotator())`。
