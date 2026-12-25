# Stage G 一手源码调研（0.4.4）：MCD2 (v1.2.2.0) 原生维度/子空间视觉隔离、虚空深渊包围盒与安全光照切换方案

- **调研日期**：2026-12-25
- **解决目标**：根治 `0.4.3` 的 #4 视觉与架构缺陷——玩家传送至 `(0, 0, +18000)` 的白盒裂隙竞技场后，向下看能直接看见下方真实主世界（`Overworld`）地形，导致竞技场像“浮在主世界上空的空中平台”，失去独立维度/裂隙隔离感。
- **一手核验来源**：
  - NeoRune 运行时反射库：`%USERPROFILE%\.nuget\packages\neoruneextended.sdk\1.2.0\tools\api\1.2.2.0.json.gz`
  - NeoRune C# 绑定程序集：`%USERPROFILE%\.nuget\packages\neoruneextended.sdk\1.2.0\ref\NeoRune.Game.dll`
  - 游戏 Shipping 二进制：`Dungeons-WinGDK-Shipping.exe`
  - 解包资产库：`C:\Game\Minecraft underground 2\dixiacheng2\ziyuanwenjian\Dungeons\Content\Spicewood\...`

## 一、原版 MCD2 (v1.2.2.0) 隔离机制结论
1. **无独立关卡 `OpenLevel`**：MCD2 全游戏基于 `Overworld.umap`（World Partition）+ 程序化瓦片（置于 `Z = +102,400`），借助 `UVoidFillSubsystem` 实体遮挡 + `AWorldLightRig` / `ABlendableLightingVolume` 切换天空盒与雾效实现维度隔离。
2. **禁止项**：不可使用 `ULevelStreaming.SetShouldBeVisible(false)`（会被 `UWorldPartitionLevelStreamingPolicy` 每帧覆盖且拆毁主世界物理/任务 Actor）；不可将竞技场水平远移至 `400,000+`（会触发 World Partition 卸载主世界导致退图穿地，且超出 `ANavMeshBoundsVolume` 导致 NavMesh 失效）。
3. **官方可用原生 API 与资产**：
   - **硬遮挡材质**：`/Game/Spicewood/Materials/Master/M_SolidColour_Unlit.M_SolidColour_Unlit`（Opaque + Unlit，参数 `Colour`）。
   - **裂隙星海材质**：`/Game/Spicewood/Art/Blueprints/Rift/Materials/MI_RiftPortal.MI_RiftPortal`（Opaque 视差星空，备选 `/Game/Spicewood/Materials/Legacy/VoxelMat/VoxelMatVoid.VoxelMatVoid`）。
   - **深渊雾幔材质**：`/Game/Spicewood/Art/Blueprints/Rift/Materials/MI_RiftFog.MI_RiftFog`（Translucent，置于 `floorZ - 950`，严格低于 `AKillBlockVolume` 下沿 `floorZ - 780`）。
   - **原版维度光照切换**：`/Script/WorldLightRig.ABlendableLightingVolume`（`bUnbound`、`Priority`、`BlendWeight`、`bEnabled`、`AreaPreset` 全为 `BP_RW`），可用官方预设 `SW.Lighting.DeepDark.Amethyst`、`SW.Lighting.DeepDark`、`SW.Lighting.BurrowsT1`、`SW.Lighting.Wellspring.Interior`。退出时销毁即 100% 还原 `SW.Lighting.Overworld`。

## 二、0.4.4 落地架构
- 保留 `(0, 0, +18000)` 坐标，零 World Partition 回城穿地与 KillZ 回归风险。
- 在 `RiftArenaBuilder.BuildRoom` 内为每个房间生成 3 层零碰撞、无阴影、零距离剔除的裂隙深渊包围盒（5 面 `M_SolidColour_Unlit` 紫黑外盒 `50,000×50,000` 于 `floorZ - 1650` + `MI_RiftPortal` 裂隙星海层于 `floorZ - 1520` + `MI_RiftFog` 深渊雾幔层于 `floorZ - 950`）。
- 在 `ModActor` 进入裂隙时动态挂载 `ABlendableLightingVolume`（按房切换 `SW.Lighting.DeepDark.Amethyst` / `SW.Lighting.DeepDark` 等官方预设）并辅以轻量 `APostProcessVolume`（`VignetteIntensity` 暗角），退图时彻底销毁复原。
