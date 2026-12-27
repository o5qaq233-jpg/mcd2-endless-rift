# 技术资料与资产索引

[项目入口](README.md) · [当前决策](ROADMAP.md) · [工单](TASKBOARD.md)

## 版本与可用性

[0.4.6 开发验证](evidence/046-validation.md) · [0.4.7 掉落隔离/差异敌群/第八房首领离线验证](evidence/047-loot-roster-boss.md) · [0.4.7 视觉/HUD/反馈离线验证](evidence/047-visual-hud-feedback.md) · [0.4.9 手柄 UI 全套离线验证](evidence/049-gamepad-ui.md) · [RiftLab 独立引擎与积木编辑验证](evidence/riftlab-engine-validation.md) · [023 试玩与二代实机行为对照](evidence/023-parity-report.md) · [053/054 森林与丛林主题房验证](evidence/053-054-theme-rooms.md) · [UE 与轻量环境实测](evidence/016-runtime.md) · [共享数据](../../tools/RiftLab/scene.json) · [卡池](../../tools/RiftLab/cards.json)

[0.4.4 脱敏时间线](evidence/001-session-044.md) · [0.4.5 离线验证与实机缺口](evidence/045-arena.md)

0.4.5 用房间实际尺寸判断矩形边界，FindLanding 选择附近避开掩体的位置。RGBD045 标记记录异常坠落或水平越界。普通战斗不使用旧观察期限，生成等待仍有时限。

|来源|归档范围|开发前检查|
|---|---|---|
|Git 基线 099cef8|0.4.0 及历史资料、旧白模工程|查看当前提交，核对对应版本，不以工单编号猜测游戏版本|
|[0.4.4 归档](../../ARCHIVE-044.md)|0.4.1–0.4.4 源码、测试、发布脚本及三篇补充研究|本地构建产物与完整日志未入库，运行前核对版本与依赖|
|本机游戏 1.2.2.0|SDK 反射库、C# 绑定、已提取资产和实机遥测|这些材料没有证明持有完整官方可编译工程。实测记录和敏感信息留本地|

本机 0.4.4 对应 probes/RiftBossProbe-0.4.4、release/RiftBossProbe-0.4.4、tests 下的 Auto044、Reader044、Deploy044、SaveIsolation044。工程报告的本机增量在 STAGE-G-REPORT-018.md 第 80–81 节。以上源码、报告和脚本均已入库。

## 知识库

- [一代 Tower 机制核查报告（002）](research/002-tower-mechanics.md) · [002 核查摘要](evidence/002-tower-evidence.md) · [一代 Tower 前期研究与仓库核查](../../STAGE-G-NEXT/original/STAGE-G-HANDOFF/research/TOWER-SYSTEM-RESEARCH.md) · [原设计总览](../../STAGE-G-NEXT/original/STAGE-G-HANDOFF/handoff/original-plan-v1.1/00-START.md) · [奖励与行业参考](../../STAGE-G-NEXT/original/STAGE-G-HANDOFF/handoff/original-plan-v1.1/03-奖励商店与地图推进.md)
- [二代 1.2.2.0 接口与资产索引指南（003）](research/003-mcd2-index.md) · [003 索引验证](evidence/003-game-index.md) · [1.2.2.0 扫描清单](catalog/mcd2-1.2.2.0-manifest.json) · [三域定位样例](catalog/mcd2-1.2.2.0-examples.json) · [1.1.2.0→1.2.2.0 差异](catalog/mcd2-diff-1.1.2.0-to-1.2.2.0.json) · [证据分层表](catalog/mcd2-evidence-overlay.json)
- [两代知识库中文需求检索指南（004）](research/004-knowledge-search.md) · [004 检索验证](evidence/004-knowledge-search.md) · [条目源](catalog/knowledge-entries.json) · [检索索引](catalog/knowledge-index.json) · 命令行 `node tools/KnowledgeSearch/knowledge.mjs search <中文词>`：25 条按代际（一代 9 / 二代 11 / Mod 5）区分，每条带定位方式、失败路线、验证状态与可复用案例；新增条目后 `build` 重建、`check` 检测失效引用。
- 一代资料包含官方补丁说明、社区规范词条与逆向审计线索，002 已按版本与可信度逐项分级并标注 7 处证据空白（攻略推荐不能证明内部实现）。
- 二代 1.2.2.0 已通过 `tools/Mcd2Index/scan.mjs` 建立可重复离线扫描、三级证据标注与跨版本差异链路；002 与 003 已就绪，004（中文检索）已完成，可解锁 050（按地貌编目场景资产）。

## 角色与返回

[维度切换与坠落机制](../../STAGE-G-NEXT/original/STAGE-G-HANDOFF/research/stageG-native-dimension-and-killzone.md) · [历史需求差异](../../STAGE-G-NEXT/original/STAGE-G-HANDOFF/research/stageF-plan-gap.md)

[研究目录](../../STAGE-G-NEXT/original/STAGE-G-HANDOFF/research/)补充文档 stageG-042-navmesh-gear-spawnvfx.md。可查 RiftArmory 的入场快照、清理、异常恢复，以及 ModActor 的返回锚点和光照撤销。重点检查物品身份、三个护符槽、分解收益、印记和远程属性恢复。旧版模拟存档检查不能证明实际角色无变化。

## 战斗

[怪物候选](../../STAGE-G-NEXT/original/STAGE-G-HANDOFF/research/stageF-mob-candidates.md) · [历史切换实验](../../STAGE-G-NEXT/original/STAGE-G-HANDOFF/research/stageF-scene-transition-options.md)

本机文档 stageG-044-ai-navmesh-collision-balance.md。普通房半宽 1800，而旧回拉半径为 1750。进入房间时 nav0 只说明当时采样未就绪。第七房超时与后续结束标记需结合状态机确认。区分请求生成的标签与真正进入战斗的敌人。

## 试玩和地图

[UE 5.6.1 原生运行原版游戏与 Mod 可行性实测](research/ue5-native-host-feasibility.md) · [UE 5.6 白模工程](../../stageG017/Whitebox/RiftLab.uproject) · [八房数据](../../stageG017/Whitebox/rift_circuit_8rooms.json) · [生成及通路检查脚本](../../stageG017/Whitebox/generate_8room_whitebox.py)

旧白模可作数据样本。运行前检查脚本写入目标，避免覆盖人工地图。AI 生成和用户精修使用同一版本的数据，保留稳定标识、锁定和冲突预览。与实机比较时记录同一场景、种子、血量、攻击、碰撞和死亡事件。

[二代场景资产按地貌编目（050）](research/050-asset-catalog.md) · [050 编目验证](evidence/050-asset-catalog.md) · [场景资产元数据](catalog/mcd2-scene-assets.json) · 工具 `tools/AssetCatalog/catalog.mjs`：2,477 条（block 304 / kit 413 / decor 1,494 / material 263 / unknown 3；森林 306、丛林 30；可放置 2,061 / 待实测 414 / 不可用 2；尺寸与碰撞保留 unknown）。编目依赖本机 `.local` 完整索引，换机先重跑 `scan.mjs scan`；LushT1→jungle 为推断映射。

## 玩法

[规则样本](../../STAGE-G-NEXT/original/STAGE-G-HANDOFF/handoff/original-plan-v1.1/rules.json) · [离线参考实现](../../STAGE-G-NEXT/original/STAGE-G-HANDOFF/handoff/original-plan-v1.1/reference.mjs) · [规则验证](../../STAGE-G-NEXT/original/STAGE-G-HANDOFF/handoff/original-plan-v1.1/verify.mjs) · [奖励与商店](../../STAGE-G-NEXT/original/STAGE-G-HANDOFF/handoff/original-plan-v1.1/03-奖励商店与地图推进.md)

旧稿用于追溯思路。请先读[本轮决定](ROADMAP.md)，特别是第 4 和第 8 房、路线可见性、零带回及图腾试验。

## 界面

[节奏与界面设计](../../STAGE-G-NEXT/original/STAGE-G-HANDOFF/handoff/original-plan-v1.1/04-节奏与界面交付.md) · [离线界面原型](../../STAGE-G-NEXT/original/STAGE-G-HANDOFF/handoff/original-plan-v1.1/UI.html)

本机 0.4.4 的 RiftMenus 对应选装、奖励和分支。背景与光照分析见[研究目录](../../STAGE-G-NEXT/original/STAGE-G-HANDOFF/research/)的 stageG-044-dimension-isolation.md。验证默认焦点、返回路径、输入设备切换以及离场恢复。

## 验证

区分静态检查、模拟回归、独立试玩与真实游戏。提交结论时注明版本、最短复现、预期、实际结果、剩余风险和脱敏证据。只在测试角色验证；禁止借故操作其他角色。

## 新资料如何入库

在本目录下按需新建 research/ 记录分析结论、catalog/ 记录可共享资产元数据、evidence/ 存放脱敏验证摘要，并在这里补相对链接。原始游戏资产、二进制、第三方源码包、存档与未脱敏日志保留本地。可共享索引按下表登记。

|中文功能及别名|游戏与版本|类型或资源标识|来源与定位|证据级别|限制与失败案例|关联工单|
|---|---|---|---|---|---|---|
|怪物回中、越界|Mod 0.4.4|TickArenaContainment|本机 ModActor|源码检查|固定半径误判，修复待实测|[013](issues/013-enemy-bounds.md)|
|首领奖励、印记|Mod 0.4.4|SealBossPayout|本机 ModActor|源码检查|现阶段应隔离永久收益|[010](issues/010-progress-isolation.md)|
|地图、白模|RiftLab 旧工程|rift_circuit_8rooms|上方八房数据|离线样本|与当前运行时尚需对齐|[021](issues/021-shared-rules.md)|
|一代高塔、起手、选装、商人、掉落、绿宝石、结算|MCD1 1.12.0.0–1.17.0.0|The Tower / Powersmith / Uniquesmith / Gildsmith / towerInfo|[002 核查报告](research/002-tower-mechanics.md)|官方 + 社区 + 逆向派生（按条分级）|常规零绿宝石、仅终局带出 1 件；7 项底层公式/词条/Piggy Bank 冲突留空待证；曾出 `MCD-6961`/`MCD-7178` 隔离事故|[002](issues/002-tower-evidence.md)、[004](issues/004-knowledge-search.md)、[008](issues/008-loot-isolation.md)|
|刷怪、怪物生成、出生特效|MCD2 1.2.2.0|`mcd2:type:/Script/SWCoreGameplay.ActorSpawnSubsystem` / `#RequestSpawnActorBP` / `NS_GenericMobSpawn` / `BP_Witch`|[003 索引指南](research/003-mcd2-index.md) · [三域样例](catalog/mcd2-1.2.2.0-examples.json)|`RequestSpawnActorBP`/`BP_Witch` 已实机验证；`OnActorSpawned` 仅名称；VFX/SFX 接口可调用|失败回调无详细错误码；0.4.6 `ModActor.cs` 刷怪音效路径 `SpiceWood` 与磁盘规范 `Spicewood` 大小写不一致（交 064）|[003](issues/003-game-index.md)、[028](issues/028-wave-director.md)、[064](issues/064-combat-feedback.md)|
|背包、装备槽、护符槽、分解、绿宝石|MCD2 1.2.2.0|`mcd2:type:/Script/InventorySystem.InventoryManagerComponent` / `UActorUtil#SpawnAndEquipItem` / `TrySalvageItems` / `SetItemStackCount`|[003 索引指南](research/003-mcd2-index.md) · [三域样例](catalog/mcd2-1.2.2.0-examples.json)|入房读快照与 `SpawnAndEquipItem` 已实机；清理/复原接口可调用；`GetEnchantmentEffect`/`OnInventoryChanged` 仅名称|`TrySalvageItems` 会产绿宝石；宠物护符需显式 `EquipItem` 与 `SetItemStackCount(0)`；退图零污染待 006/007/015 实机|[003](issues/003-game-index.md)、[006](issues/006-gear-restore.md)、[007](issues/007-emerald-balance.md)|
|维度光照、天空盒、深渊包围盒|MCD2 1.2.2.0|`mcd2:type:/Script/WorldLightRig.BlendableLightingVolume` / `#AreaPreset` / `MI_RiftPortal` / `MI_RiftFog` / `M_SolidColour_Unlit`|[003 索引指南](research/003-mcd2-index.md) · [三域样例](catalog/mcd2-1.2.2.0-examples.json)|`World.Spawn`/`Cube` 已实机；光照体与深渊材质标接口可调用（0.4.4 仅录得 `light1`/`void7` 采样）|单次入房采样不能证明全程观感与回城光照复原，待 011/055 实机验收|[003](issues/003-game-index.md)、[011](issues/011-return-world.md)、[055](issues/055-rift-sky.md)|
|二代全量扫描与版本差异|MCD2 1.1.2.0→1.2.2.0|`tools/Mcd2Index/scan.mjs` / `ReflectBindings`|[1.2.2.0 清单](catalog/mcd2-1.2.2.0-manifest.json) · [版本差异](catalog/mcd2-diff-1.1.2.0-to-1.2.2.0.json)|离线可重复验证（SHA-256 一致）|检出 2 个缺失主 `.uasset` 的孤立 `SM_Campfire.ubulk` 与 4 个 `.ushaderbytecode`；不提交原始资产与二进制|[003](issues/003-game-index.md)、[004](issues/004-knowledge-search.md)、[050](issues/050-asset-catalog.md)|
|中文需求检索、别名查询、掉落/回城/绕墙|一代 1.12.0.0–1.17.0.0 / 二代 1.2.2.0 / Mod 0.4.x|`tools/KnowledgeSearch/knowledge.mjs` / `knowledge-entries.json`|[004 检索指南](research/004-knowledge-search.md) · [004 检索验证](evidence/004-knowledge-search.md)|离线可重复验证（`build`/`check`/`test-search`）|25 条人工核实摘要，未覆盖主题需按格式补充；仅子串匹配不做中文分词，别名需显式登记|[004](issues/004-knowledge-search.md)、[008](issues/008-loot-isolation.md)、[011](issues/011-return-world.md)、[026](issues/026-pathfinding.md)|
|场景资产、方块、组合件、装饰、材质、森林、丛林|MCD2 1.2.2.0|`tools/AssetCatalog/catalog.mjs` / `mcd2-scene-assets.json`|[050 编目指南](research/050-asset-catalog.md) · [050 编目验证](evidence/050-asset-catalog.md)|离线可重复验证（`build`/`check`/`test-catalog`，依赖本机 `.local` 完整索引）|仅元数据不含原始资产；LushT1→jungle 为推断；尺寸/碰撞保留 unknown；`SM_Campfire` 孤立 `.ubulk` 不可引用|[050](issues/050-asset-catalog.md)、[051](issues/051-asset-picker.md)、[053](issues/053-forest.md)、[054](issues/054-jungle.md)|
|裂隙掉落隔离、死亡点拾取、缺口审计|MCD2 1.2.2.0 / Mod 0.4.7|`ULootDropComponent#TearDownComponent` / `UGA_DropItem` / `UWalkPickupComponent` / `RiftLootGuard` (`RGLOT047`)|[047 证据报告](evidence/047-loot-roster-boss.md) · `probes/RiftBossProbe-0.4.7/RiftLootGuard.cs`|接口可调用 + 离线 8 房仿真通过（待实机）|严禁全图清物；保留灵魂与战斗消耗品；若存在绕过地面拾取的 C++ 绿宝石直发，实机由 `RGLOT047` 显式报错|[008](issues/008-loot-isolation.md)|
|差异化敌群编组、标签核验与出生安全校验|MCD2 1.2.2.0 / Mod 0.4.7|`SW_Mob_*.uasset`（13 核实怪池）/ `RiftEnemyRoster` (`RGROS047`)|[047 证据报告](evidence/047-loot-roster-boss.md) · `probes/RiftBossProbe-0.4.7/RiftEnemyRoster.cs`|资产存在核实 + 离线 8 房仿真通过（待实机）|无效标签在刷怪入口拦为 `invalid-tag`；0.4.4 玩家未见 R5–R8 系 R3/R7 提前结束所致，非标签缺失；实机碰撞待验|[029](issues/029-enemy-roster.md)|
|第八房独立首领、技能核验、宠物保护与单次结算|MCD2 1.2.2.0 / Mod 0.4.7|`SW.Mob.SupremeEvoker` (`BP_Illager_SupremeEvoker_C`) / `RiftFinalBoss` (`RGBOSS047`)|[047 证据报告](evidence/047-loot-roster-boss.md) · `probes/RiftBossProbe-0.4.7/RiftFinalBoss.cs`|资产存在核实 + 离线 8 房仿真通过（待实机）|失败或 8s 超时安全降级 `SW.Mob.Witch.Type3` 且锁定 `tpass0`；排除走位 GAS 能力；显式保护玩家狼/铁傀儡宠物|[030](issues/030-final-boss.md)|
|UE5 原生运行原版游戏与 Mod 可行性|MCD2 1.2.2.0 / UE 5.6.1|`Dungeons-WinGDK-Shipping.exe` / `1.2.2.0.json.gz` / `PrecompiledScript.Cache`|[UE5 可行性实测](research/ue5-native-host-feasibility.md)|本机实测核查（离线可复现）|无原版 C++ 模块源码与 AngelScript VM 且 `.ucas` 加密，UE 5.6.1 不能直接运行原版游戏或 Mod；明确 RiftLab 独立引擎 + UE 仅作静态预览/Cook + 二代实机三轨分工|[016](issues/016-lab-feasibility.md)、[017](issues/017-lab-room.md)|
|RiftLab 独立试玩引擎与三维积木编辑器|RiftLab v1（零外部依赖）|`tools/RiftLab/`（`runner.js` / `combat-rules.js` / `server.mjs` / `director.js` / `map-roundtrip.js` / `asset-palette.js`）|[RiftLab 离线验证](evidence/riftlab-engine-validation.md) · `tools/RiftLab/lab-suite.mjs`|离线 10 项全量回归 + 视图测试通过（待独立试玩）|仅模拟几何碰撞/朝向挥砍/单次结算/热重载/锁定合并与 2,477 条中文资产检索；不代替二代真实 GAS/AI/存档验收|[017](issues/017-lab-room.md)、[018](issues/018-lab-boss.md)、[019](issues/019-lab-live-data.md)、[020](issues/020-lab-reload.md)、[022](issues/022-test-director.md)、[024](issues/024-scenario-library.md)、[048](issues/048-block-editor.md)、[049](issues/049-map-roundtrip.md)、[051](issues/051-asset-picker.md)|
|6 面深渊包围盒、HUD 信息层级与四类视听反馈|MCD2 1.2.2.0 / Mod 0.4.7|`RiftAtmosphereGuard` (`RGATM047`) / `RiftHudFormatter` / `RiftFeedbackDirector` (`RGFB047`)|[047 视觉/HUD/反馈验证](evidence/047-visual-hud-feedback.md) · `tests/Auto047VisualHudFeedback.ps1`|.NET 10 Release 编译 0 错误 + 离线单测/8 房集成通过（待实机）|已修 `SpiceWood`→`Spicewood` 规范路径、增顶盖防天空穿帮、普通房藏无关倒计时与并发限流；观感与声画同步待二代实机验收|[055](issues/055-rift-sky.md)、[057](issues/057-hud.md)、[064](issues/064-combat-feedback.md)|
|手柄选装、选卡、装备对比、动态选门与弹窗返回栈|MCD2 1.2.2.0 / Mod 0.4.9|`RiftPadNav` / `RiftLoadoutMenu` / `RiftRewardMenu` / `BP_GetDesiredFocusTarget` / `BP_OnHandleBackAction` / `RestoreGameplayControl`|[049 手柄验证](evidence/049-gamepad-ui.md) · `tests/Auto049Gamepad.ps1`|.NET 10 Release 编译打包 0 错误 + 57 项手柄回归 + 8 房统一集成通过（待实机）|需用 `ResolveRecoverKey` 优先保留记忆键避免失焦跳回首项；弹窗关闭需吸收同帧返回防穿透；摇杆手感与键鼠混用待测试角色二代实机验收|[045](issues/045-pad-loadout.md)、[046](issues/046-pad-rewards.md)、[047](issues/047-pad-routes.md)|
|RiftLab 底层战斗寻路引擎 v2 与 023 跨端对照|RiftLab v2 / Mod 0.4.9|`tools/RiftLab/sim-engine.js` / `parity-check.mjs` / `parity-report-data.js`|[023 对照报告](evidence/023-parity-report.md) · `sim-engine-test.mjs`|离线 8 项引擎回归 + 11 项对照矩阵 + 4/4 故意变异捕获通过（待实机）|100cm A* 绕障、远程后撤、弹道掩体拦截、首领技能清理与构筑原型均为离线模拟；原生 AI/GAS 与存档隔离严格标为「缺少证据」|[023](issues/023-parity-check.md)、[026](issues/026-pathfinding.md)、[027](issues/027-cover.md)|
|森林主题房、丛林主题房、双路遗迹与通路校验|RiftLab v2 / MCD2 1.2.2.0 资产|`tools/RiftLab/theme-rooms.js` / `theme-rooms-check.mjs`（`T53-ForestGlade`、`T54-JungleRuins`）|[053/054 主题房报告](evidence/053-054-theme-rooms.md)|39 项 1.2.2.0 实证资产核验 + 双路独立 A* 通路 + 视线与锁定保护通过（待实机）|森林中庭空地 100% 无遮挡，丛林南北双通道独立可达且中线受阻；实机遮挡观感与帧率须二代 1.2.2.0 实测确认|[053](issues/053-forest.md)、[054](issues/054-jungle.md)|
