# MCD2 1.2.2.0 原生关卡/任务切换线索与最小实验设计（task-7）

> **只读研究**。作者：`scene-transition-analyst`；日期：2026-12-20（Asia/Shanghai）。
> 本文件是本次唯一写入。**未部署探针、未启动/关闭游戏、未调用任何写接口、未修改游戏/模组/资源**。
> 所有“函数/枚举存在”与“实机可用”分开标注；本文的 G0/G1/G2 都是**待批准、未执行**的实验设计。

## 0. 给 lead 的一页结论

**没有找到可称为“安全一行调用”的 1.2.2.0 原生切关或重置关卡接口。**
- 引擎层的 `UGameplayStatics.OpenLevel` 确实存在且是 BlueprintCallable，但在 MCD2 1.2.2.0 上**从未运行**；它绕过游戏自己的任务/会话/存档/加载流程，跨图后的英雄、任务、加载器重挂、旧回调清理都未知，属于**高风险最后手段**。
- 游戏自定义的“下一关 / 进入副本 / 回营 / 重置任务”**没有暴露可直接调用的公开函数**：`ProceduralAreaMissionSubsystem`、`WorldTeleportHandlerSubsystem`、`TransitionScreenFunctionLibrary`、`TeleportationBlueprintLibrary`、`WorldAreaHelpers` 在 1.2.2.0 dump 中都没有任何 exposed function/property；门旅行靠 overlap/preload 内部驱动，没有 mod 可调的 enter/travel 函数。
- `QuestRunner.ActivateQuest/AbandonQuest` 等是写接口，且当前测试英雄很可能是 `CA00` 活动任务、带正式进度/奖励；**不应**为了“重置关卡”去调用。`GA_TryFixQuestSoftLock.DoTryFixQuestSoftLock`、`GA_TeleportToLastCheckpoint.TeleportToLastCheckpoint` 只是“名字像重置”的静态 helper，**没有行为证据**。
- 原生系统菜单确实有 `RestartQuest` / `ResetToCheckpoint` 按钮与可见性状态（`AS_SystemMenu` / `AS_SystemState`），但后端实现未暴露；它更像“原生 UI 行为实验”的候选，而不是 mod API。

**建议（与 `stageF-plan-gap.md` 的 No-Go 一致）：**

| 动作 | 建议 | 理由 |
|---|---|---|
| StageF F1–F3 做换图/切场景/读任务/重置关卡 | **不做** | 无安全可调接口；StageF 的 F1d 同实例内存重置已能覆盖“再来一局” |
| **G0：只读场景探针**（当前 `World.LevelName`、QuestRunner 状态、已加载 `ATeleportActor` 的门类型/目标 `Level`/active/locked） | **值得做，优先级最高** | 成本低、几乎零写风险；直接回答“当前是否在 Overworld、附近有没有可走的原生门、门指向哪个 level”；也是任何 G1/G2 的前置数据 |
| G0b：运行已编译但从未运行的 `QuestReadOnlyProbe` | **值得做** | 无需新代码；确认实际 QuestId/状态，回答“重置任务是否绕不开正式进度” |
| G1：走原生门切换（仅在 G0 找到 active+unlocked 的 Dungeon/Rift 门时） | **条件性 / 暂缓** | 由游戏原生流程切图，成功价值高；但门位、是否锁定、是否写任务/探索进度、加载器重挂均未验证；只在可丢弃离线英雄 + 备份 + 明确批准下做 |
| G2：`OpenLevel` 重开当前 `Overworld`（只重开当前图，不猜别的地图） | **暂缓 / 需明确批准** | 高风险、绕过游戏流程；须先有 G0 数据、备份、专用一次性探针、失败即停 |
| G3：用真实 UI 看/点原生 `Restart Quest` / `Reset to Checkpoint` | **可作为独立人工/窗口短测** | 走游戏支持的用户路径，不是写 API；但仍可能重置任务/检查点，需备份与批准；文案/是否可见未知 |
| 调用 `ActivateQuest` / `AbandonQuest` / `DoActivateQuest` / `DoTryFixQuestSoftLock` / `TeleportToLastCheckpoint` / `ResetToState` / `ActivateQuestArena` | **现在不做** | 写状态或语义不明；不能把“函数存在”当可用 |

**对“World.OpenLevel”的纠正：** 1.2.2.0 dump 中 **`/Script/Engine.World` 没有 `OpenLevel`**（`UWorld` 只有 `K2_GetWorldSettings`、`HandleTimelineScrubbed`、`GetDataLayerManager` 三个函数）。旧 `world_adapter.lua` 的候选实际对应静态函数 `UGameplayStatics.OpenLevel(WorldContextObject, LevelName, bAbsolute, Options)`（第一参是 WorldContextObject，可传 `this`）。这一点已在 `decrypted-flow-report.md:35` 记为“从未实机确认”。

---

## 1. 已确认的现场状态与既有探针边界

### 1.1 当前场景是 `Overworld`（实机 UI 证据，但不是通过 API 读取的）

- `evidence/20261219-stageC040-user-completed-button-ignored.png`（SHA256 `700C6E7C…2480CA`）中 Stage-A「远征测试」弹窗显示：`构建 ER-P0-02-UE · v0.2.1 / 当前场景：Overworld / 实例 ModActor_C_2147474265`。`STAGE-C2-REPORT.md:19-22` 记录了这一画面。
- Stage-A 生成该文本的源码：`C:\Users\juro0\Documents\Codex\2026-12-19\new-chat-2\work\NativeBP\Dungeons\Plugins\RiftGraph\Source\RiftGraph\Private\RiftGraphCommandlet.cpp:152` 调用 `UGameplayStatics.GetCurrentLevelName(self, true)`，把返回值拼到“当前场景：”后。**即运行时该调用实际返回 `Overworld`（短名）**。
- 同一证据链也说明 `NeoRune.World.LevelName(this)`（其实现就是 `UGameplayStatics.GetCurrentLevelName(context, true)`，`takeover/research/nextlevel/.nuget/neoruneextended.sdk/1.2.0/src/World.cs:16`）在当前图会返回 `Overworld`；但 NeoRune 探针本身从未把该值成功读到截图/可读日志中（WinGDK 日志不可读），所以只能借 Stage-A 的 UI 文本作为**等价引擎调用**的实机证据。

### 1.2 当前任务状态：外部数据与画面吻合，但 QuestRunner 运行时未验证

- `nextlevel/README.md:71-73` 的外部 mcfun 快照：`CA00`（Escape from Camp, Squid Coast）初始 `Active`、无前置；`CA01` 初始 `Locked`、前置 `CA00`；`CA02_B_BR`（Witch - Boss Replay）初始 `Locked`、前置 `CA02_B`、`is_replayable=true`、带正式奖励。
- 本次只读查看的 StageE 实机截图 `evidence/20261220-stageE060-auto4-r1-fighting.png` 中，HUD 任务追踪为“逃离鱿鱼海岸 / 清理通往码头的路”，与 `CA00` 吻合。**这支持“测试英雄正在 CA00”，但不等于运行时 `QuestRunner` 已核实**——`QuestReadOnlyProbe` 从未部署/运行（`nextlevel/README.md:111-126`）。

### 1.3 既有探针的边界：没有任何一次真实的场景切换

- `takeover/probes/EndlessRiftStageE/ModActor.cs` 是当前唯一部署的可玩候选；源码中没有 `OpenLevel` / `ClientTravel*` / `RestartLevel` / `ResetLevel` / `ActivateQuest` / `AbandonQuest` / `TeleportToLastCheckpoint` / `ResetToState` 等调用。
- StageE 的 `ReceiveEndPlay`（`ModActor.cs:1243-1263`）与 `OnDisabled`（`ModActor.cs:533-537`）写有跨关清理逻辑，但 **StageE 报告把“OnDisabled / 换关 / 退出时清理”明确列为未测**（`STAGE-E-REPORT.md:161`）；成功局与死亡局都不是场景切换。也就是说：**“换关后旧 ModActor 会怎样”在 1.2.2.0 上没有实机证据**。
- 现有 `QuestReadOnlyProbe`（`takeover/research/nextlevel/QuestReadOnlyProbe/ModActor.cs`）已离线编译并反汇编核对只读调用，但**未部署、未运行**；报告明确“运行时行为/真实任务列表均未验证”（`nextlevel/README.md:118-126`）。

---

## 2. 方法与证据等级

**主要只读来源：**

1. `takeover/research/NeoRuneExtended/bindings/api/1.2.2.0.json.gz`：gameVersion `1.2.2.0`，`dumpedAt 2026-12-02T17:40:32Z`，18,290 个类型（8,105 class / 7,350 struct / 2,323 enum / 512 delegate）。用本地只读 Python 检索（按类型/函数/属性）。
2. `takeover/research/nextlevel/.nuget/neoruneextended.sdk/1.2.0/ref/NeoRune.Game.dll`：用已有 `takeover/research/nextlevel/ReflectBindings/bin/Release/net10.0/ReflectBindings.exe` 反射，核对“生成绑定里到底有没有这个方法/属性”。这只是反射 DLL，不调用游戏。
3. `takeover/research/nextlevel/README.md`、`decrypted-flow-report.md`、`stageF-plan-gap.md`、`STAGE-C2-REPORT.md`、`STAGE-E-REPORT.md`、`STATUS.md`、既有探针源码。
4. 解密资源树只读列目录/大小/字符串：`C:\Game\Minecraft underground 2\dixiacheng2\ziyuanwenjian\Dungeons\Content\Spicewood\Maps`；并扫描 6 个 gameplay 目录（5,025 个文件、46.5MB）找 `RESTART_QUEST` / `ResetToCheckpoint` / `DoTryFixQuestSoftLock` / `TeleportToLastCheckpoint` / `DoActivateQuest` / `OpenLevel` 等字面量（结果：仅输入/制作人员素材命中 `SystemMenu`，**没有命中**上述任务/切换符号）。
5. ModLab alpha.2 的 `modlab_strings.txt`（1.1.2.0 的编译蓝图名表）与 ModLab 文档；仅作旁证，**不是 1.2.2.0 实机证据**。本次仍尝试 `neorunex disasm` 解包后的 ModLab uasset，得到 `File signature mismatch`，与既往结论一致，所以 ModLab 侧只有字符串级证据。

**证据等级图例：**

| 代码 | 含义 |
|---|---|
| **[R]** | 既往阶段/本机实机已证（有截图/报告记录）；本次未启动游戏 |
| **[B]** | 已离线编译/反汇编，但从未运行（仅 `QuestReadOnlyProbe`） |
| **[C]** | 在 1.2.2.0 dump 中存在，且已生成到 NeoRuneExtended 1.2.0 C# 绑定（`NeoRune.Game.dll` 反射可见）；**运行时未验证**，只是“编译期可调用” |
| **[D]** | 只在 dump 中存在/可见，但不在 Blueprint 设计面内，或只是字段/枚举/UI 回调名；**不代表可用** |
| **[E]** | 仅解密资源/外部资料/旧版本 ModLab 字符串等间接证据 |

**关于 flags 的重要说明：** 下表的 `flags=0x…` 来自 dump。`0x4000000` 对应 BlueprintCallable、`0x2000` 对应 Static、`0x200` 对应 Exec（UE 常规位义，与前序报告把 `GetQuestRunner`/`ActivateQuest` 归入 Blueprint 面的依据一致）。**另须注意：NeoRuneExtended 的绑定生成器会把所有非 delegate 的反射函数都生成 C# stub**（`src/NeoRuneExtended.Bindings/BindingsGenerator.cs:603-609`：只过滤 `0x100000` 的 delegate 签名），所以“C# 绑定里能写出来”不等于“BlueprintCallable/官方设计可用”，更不等于运行时安全。非 BP 的函数在 C# 里可能是经反射 UFunction 调用，行为/权限/Exec 路径都未验证。

---

## 3. 候选接口盘点（精确签名 + 证据 + 判断）

### 3.1 引擎层：地图切换 / 重开 / 流式加载

| 接口（1.2.2.0 dump，C# 绑定） | 关键 flags | 证据/绑定 | 判断 |
|---|---|---|---|
| `UGameplayStatics.OpenLevel(UObject WorldContextObject, FName LevelName, bool bAbsolute, string Options) -> void` | `0x4022403`（含 BP callable/static） | **[C]** dump + C# 绑定 `UGameplayStatics.OpenLevel` 可见 | **最直接的 BP 可调用“整图打开”候选**；1.2.2.0 未运行。必须知道 `LevelName`（短名 `Overworld` 已由 `GetCurrentLevelName` 实机印证），Options/URL、GameMode、会话、英雄恢复未知 |
| `UGameplayStatics.OpenLevelBySoftObjectPtr(UObject, TSoftObjectPtr<UWorld>, bool bAbsolute, string Options)` | `0x4022403` | **[C]** | 与上同类；需要构造 `TSoftObjectPtr<UWorld>`，本项目从未用过；不优先 |
| `APlayerController.ClientTravel(string URL, ETravelType TravelType, bool bSeamless, FGuid MapPackageGuid)` | `0x820403`（**无** `0x4000000`，非 BP callable） | **[C]** 绑定可见（`NeoRune.Game.dll` 反射到） | 引擎 RPC/原生面；要构造 URL 与 Guid；在离线客户端上是否生效未知；不要先用它 |
| `APlayerController.ClientTravelInternal(...)`、`LocalTravel(string URL)`、`SwitchLevel(string URL)`、`RestartLevel()` | 分别 `0x1820CC2`、`0x20602`、`0x20602`、`0x20602`（Exec/原生；非 BP callable） | **[C]** 绑定可见 | Exec/原生路径；依赖 Shipping 构建的 console/Exec 行为未知；`RestartLevel` 只是“名字最像重开当前关”，没有 1.2.2.0 证据 |
| `APlayerControllerBase.ClientTravelScript(string URL, ETravelType TravelType, bool bSeamless, FGuid MapPackageGuid)` | `0x4820401`（含 BP callable） | **[C]** 绑定可见 | 游戏自己的 BlueprintCallable 包装，但仍要正确 URL/流程；它并不等于“下一关”入口；绝不能用猜的 URL 试 |
| `AGameModeBase.ResetLevel()` | `0x4020402`（BP callable，实例） | **[C]** 绑定可见 | 按 UE 语义是“重置关卡内 Actor/关卡脚本”的引擎逻辑，**不是重新加载地图**；可能只做部分重置、留下不一致状态；不建议 |
| `AGameMode.RestartGame()` / `AGameModeBase.RestartPlayer*(...)` | `0x4020402` | **[C]** 绑定可见 | 按 UE 语义，`RestartGame` 是引擎级整局重启，绕过 MCD2 的 GameFlow；`RestartPlayer*` 只重生玩家、不重置关卡。不建议用来“换关/重置” |
| `UGameplayStatics.LoadStreamLevel(...)` / `UnloadStreamLevel(...)`、`ULevelStreamingDynamic.LoadLevelInstance(...)` / `LoadLevelInstanceBySoftObjectPtr(...)` | `0x4022403` / `0x4C22403` | **[C]** 绑定可见 | 流式子关/关卡实例加载，不是完整切关；不负责 GameMode/任务/英雄重建；`LoadStreamLevel` 还需要目标已在 `StreamingLevels` 中；不应作为第一实验 |
| `UKismetSystemLibrary.ExecuteConsoleCommand(UObject WorldContextObject, string Command, APlayerController SpecificPlayer)` / `APlayerController.SendToConsole(string)` | `0x4022403` / `0x20602` | **[C]** 绑定可见 | 期望执行 `RestartLevel`/`Open ...` 之类 console 命令；Shipping 下 console/Exec 是否可用未知；**比 OpenLevel 多一层不确定** |
| `UGameplayStatics.GetCurrentLevelName(UObject, bool bRemovePrefixString) -> string` | `0x4022403`（BP callable/static） | **[R] 等价调用已由 Stage-A 实机显示 `Overworld`**；`World.LevelName` 封装在其上（`src/World.cs:16`） | **只读诊断可用**；G0 使用 |
| `Dungeons.MissionQuery.GetLevelName(UObject WorldContextObject) -> string` | `0x14022401`（BP pure/static） | **[C]** 绑定 `UE.Dungeons.UMissionQuery.GetLevelName` | 只读；可与 `World.LevelName` 交叉核对（这两个是否同值未验证） |

**结论：** `OpenLevel` 存在且 C# 可写，但既没有“MCD2 游戏内效果”的运行时证据，也没有“切到另一张可战斗关卡”的已验证目标地图；它不是安全重置方案。1.2.2.0 dump 里也**没有** `World.OpenLevel`；`UWorld`/`UGameInstance` 的 `ServerTravel` 同样未出现在反射函数中。

**关于“另一张可战斗关卡”的资源现实（[E]）：**

- `Dungeons\Content\Spicewood\Maps\Overworld\Overworld.umap` 大小 **22,685,482 bytes**；其下 `_Generated_` 有 1,487 个 `.umap`，加 `Overworld.umap` 共 1,488 个 Overworld 系 map；`Maps\Menu\Menu_Spicewood.umap` 是菜单图。
- `Maps\Procedural` 根目录的 tile map 很小：`Meadow_Pool_1_Tiles.umap` 154,414 bytes、`Meadow_Anchor_001_Tiles.umap` 19,947 bytes、`ForestA1_SpiderCaves_Tiles.umap` 10,804 bytes、`Desert_Towers_Pool_Tiles.umap` 7,700 bytes；`Spicewood\Maps` 下总计 2,156 个 `.umap`。
- 这些小 map 的名称/体量强烈提示它们是**程序化区域的 tile/streaming 块**（需要原生 `ProceduralArea` 生成/World Partition 流送与 Arena/任务流程一起工作），不是把 `OpenLevel("Meadow_Pool_1_Tiles")` 单独打开就能得到“有玩家出生点 + 可战斗”的关卡。**文件存在 ≠ 可玩；没有实机证据，不应拿一个 `.umap` 名直接喂给 `OpenLevel`。**
- 当前 `Overworld` 场景中的另一块可战斗区域（如 CA01 区域）属于同一个 Overworld 流送世界；走过去不是“切图”，也不能替代独立关卡；而且另开任务/区域还会碰任务进度。本报告不把它列为切关方案。

**旁证（不是 MCD2 证据）：** 一代 `Minecraft-Dungeons-Source` 的 `Source/Dungeons/game/util/DungeonsTravelUtil.cpp:18-25` 使用 `UGameplayStatics::OpenLevel(world, FName(*levelSettings.getUnrealMapName()), true, "listen")`，`ServerTravelToGameMap` 还会拼 URL 选项。这说明“OpenLevel 需要的 Options/URL/LevelSettings 是游戏流程的一部分”，**不能直接照搬到 MCD2 1.2.2.0**。

### 3.2 游戏自定义“下一关 / 回营 / 进入程序化区域”的公开函数：未发现

以下类型在 1.2.2.0 dump 中均**没有任何 exposed function/property**（C# 绑定相应也只有类型、无方法/属性可调）：

- `/Script/ProceduralAreaMissions.ProceduralAreaMissionSubsystem`（`WorldSubsystem`）
- `/Script/WorldTeleportation.WorldTeleportHandlerSubsystem`（`WorldSubsystem`）
- `/Script/SWCoreTransitionScreen.TransitionScreenFunctionLibrary`（`BlueprintFunctionLibrary`）
- `/Script/WorldTiles.TeleportationBlueprintLibrary`（`BlueprintFunctionLibrary`）
- `/Script/WorldTiles.WorldAreaHelpers`（`UObject`）
- `/Script/SWCoreLevel.ProceduralAreaInit`（`EngineSubsystem`）
- `/Script/WorldTiles.ServerWorldReadySubsystem`（`TickableWorldSubsystem`）

这意味着：**“加载下一地区 / 传送到程序化区域 / 过场后进入下一关”的游戏内部入口不在反射可调用面上**；不能从 Blueprint/C# 直接“调到”；它们只作为类型名/内部 C++ 流程存在。这也是不把 `ProceduralAreaMissionSubsystem` 当“下一关 API”的依据。

可读但不可控的相关数据（仅作 G0 诊断，不作为写入口）：

- `/Script/SWCoreLevel.ProceduralArea` struct：`AreaTag`、`Type`（`AreaLink/Dungeon/Grotto/Interior/Rift/WeeklyTrial_*`）、`LevelName: name`、`Biome`、`Size`、`LoadingRange`、`UseFixedSeeds` 等；`ProceduralAreaRow` 是 TableRow。**这些是数据结构，不是调用入口。**
- `/Script/WorldTeleportation.TeleportPointRow`：`Name`、`AreaTag`、`IdTag`、`Type`（`Area/Tile/Respawn/Debug`）、`Location`、`Level: name`、`TeleportAudio`。这是下面门诊断的关键只读数据。
- `/Script/SWCoreLevel.LevelSettings`：`LevelName`、`AreaTag`、`UnrealMapName`、`LevelFilename` 等；**没有暴露任何以它作为参数的函数**，所以无法从 mod 里“按 AreaTag 查 UnrealMapName”。
- `/Script/WorldTiles.UWorldPartitionRuntimeTileStreamer`：有属性 `StateObject`、`mProceduralAreas: TArray<UProceduralAreaImpl>`，可经 `GetWorldSubsystem` 只读尝试；`UProceduralAreaImpl` 只有 `GenerateAreaMapBounds()`（非 const，**不要调**）与 `GetTextureForArea`。这是“读内部状态”的线索，不是“切换”的入口。

### 3.3 原生 UI 的 `Restart Quest` / `Reset to Checkpoint`：按钮存在，后端未暴露

dump 中确实存在：

- `/Script/Angelscript.AS_SystemMenu`（`AS_StateChildUserWidget`）属性：`RestartQuest: AS_SpicewoodButtonSingleAction`、`ResetToCheckpoint: AS_SpicewoodButtonSingleAction`、`ExitToMenu`、`ExitToDesktop` 等；函数：`OnRestartQuestClicked(Button)`、`OnResetToCheckpointClicked(Button)`、`OnExitToMenuClicked(Button)`（flags `0x10`，Angelscript UI 回调）。
- `/Script/Angelscript.AS_SystemState`：`RestartQuestVisible: bool`、`ResetToCheckpointVisible: bool`、`IsExitToMenuVisible: bool`、`HasNetworkConnectivity: bool`。
- `/Script/Angelscript.AS_SystemReducer`：`RESTART_QUEST(...)`、`RESET_TO_CHECKPOINT(...)`、`EXIT_TO_MAIN_MENU(...)`（flags `0x44000010`，UI reducer 回调）。

这说明：**游戏原生系统菜单有“重新开始任务 / 回到检查点”的用户路径**（是否在 `CA00`/当前状态可见未知）。但本次**没有找到**任何对应的服务器 RPC、`QuestRunner` 方法或 Gameplay 静态入口能直接做“重启任务”。`RESTART_QUEST`/`RESET_TO_CHECKPOINT` 只是 UI reducer 名字，不是可调用的游戏动作函数；实际的“重置任务/传送”后端未在反射面出现。就此，**不能**把 `AS_SystemReducer.RESTART_QUEST` 当作“重置关卡 API”。

与它们“名字相近”的两个静态 helper（均 **[C]**，无行为证据）：

- `/Script/SpicewoodGAS.GA_TryFixQuestSoftLock.DoTryFixQuestSoftLock(AActor Instigator)` flags `0x22401`（Static、非 BP callable；C# 绑定存在）。“TryFixQuestSoftLock” 听起来可能是系统菜单/软锁修复的后端，但**没有证据证明与 `RestartQuest` 相连，也不知道它会重置什么、是否清任务/奖励/传送**；属于写/语义不明候选，**不在 G0 调用**。
- `/Script/SpicewoodGAS.GA_TeleportToLastCheckpoint.TeleportToLastCheckpoint(APawn Instigator)` flags `0x22401`（Static；C# 绑定存在）。名字对应“传送到最近检查点”，**只可能移动英雄，不重置关卡/任务**；需要有效 Instigator/检查点；未验证。

**G3（可选，非 mod API）：** 直接用真实界面 Esc → 系统菜单查看是否有“重新开始任务 / 重置到检查点”的可点项；如果可见，在备份过的离线测试英雄上点一次，观察它到底是“重载当前关”还是“只重置任务/只传送”。它可能写任务/检查点进度，所以仍是写行为测试，需批准；但它是**游戏原生支持的路径**，比直接调未知内部函数更值得先理解。**本次未做任何 UI 操作。**

### 3.4 QuestRunner / 任务写接口（有风险，不能用于“重置关卡”）

| 接口 | flags / 绑定 | 证据 | 判断 |
|---|---|---|---|
| `UQuestRunner.ActivateQuest(APlayerController PlayerController, string QuestId) -> bool` | `0x4020401`；BP callable；C# `ActivateQuest` 可见 | **[C]**（`nextlevel/README.md:44-54` 也记录） | **写任务状态**；可能触发正式进度/奖励/任务事件；当前 `CA00` 已 Active、`CA01` Locked、`CA02_B_BR` Locked+带奖励。不知道重复激活/前置校验/失败返回。**不调用** |
| `UQuestRunner.AbandonQuest(string ID, bool recordPermanentProgress)` | `0x4020401`；BP callable | **[C]** | **写**；`recordPermanentProgress=false` 是否就无永久影响未知；可能把任务置 Failed/从日志移除，再 Activate 可能因前置/重放规则失败。**不调用** |
| `UQuestRunner.SetFocusedQuestById(string)` / `SetFocusedQuest(ULiveQuest)` | `0x4020401` | **[C]** | 只影响聚焦/追踪，不是重置；不解决场景切换 |
| `UQuestRunner.ProcessTrigger(FQuestEventParams) -> bool` / `PushEvent(FQuestEventParams)` | `0x4420401` | **[C]** | 推进任务事件；`QuestEventParams` 是复杂结构，乱构造可能触发完成/失败/奖励；**不调用** |
| `SpicewoodGAS.GA_ActivateQuest.DoActivateQuest(AActor Instigator, string QuestId)` | `0x22401`（Static，非 BP callable）；C# 可见 | **[C]**（`quest_api_exact.txt:291`） | 名字就是“做激活”，很可能是 `ActivateQuest` 流程的 helper；**同样有写风险，不因名字更底层就更安全**。不调用 |
| `SpicewoodGAS.GA_TryFixQuestSoftLock.DoTryFixQuestSoftLock(AActor Instigator)` | `0x22401`（Static）；C# 可见 | **[C]** | 语义未明、可能是写/传送；仅候选，不调用 |
| `SpicewoodGAS.GA_ArenaFightSetup.ActivateQuestArena(FGameplayTag arenaTypeTag)` | `0x440401`（BP callable，实例方法） | **[C]**（`nextlevel/README.md:99-101`） | 需要**真实 ability 实例**和有效 `arenaTypeTag`；当前不知道如何取得/构造；且它偏“启动 Arena”不是“切关/重置整关”；不调用 |

**结论：** `QuestRunner` 的写接口不是“安全重置当前关卡”的替代品。即使要做任务实验，前提也应是先用 `QuestReadOnlyProbe` 看到真实任务状态、在可丢弃离线英雄、备份并准备回滚；本轮权限下**不调用**。

### 3.5 门 / 矿车 / 城镇传送 / 检查点 / 地图旅行

**门（`WorldTiles`）：**

- `/Script/WorldTiles.ATeleportActor`（`AActor`；子类 `ATeleportDoor`、`ASpicewoodTeleportDoorActor`、`ATeleportDoor_StaticMesh` 等）：属性 `Destination: FDestinationPreload`、`TeleportDoorVisualType: ETeleportDoorVisualType`、`DoorwayClusterGameplayTag`、`Doorways`、`TeleportPointActorTag`、`bIgnoreDefaultLockState`、`ClosesProceduralArea`、`DefaultBiome/Size`、`InteractCollision`、`StreamingTrigger` 等；函数只有 `PostTeleporterInteractionAudio`、`OnRep_DestinationPreloadUpdate`、`OnDiscoverSphereOverlap`、`DoorStateChanged`（都是事件/回调，**没有** `Enter`/`Teleport`/`Open` 可调用函数）。
- `/Script/WorldTiles.FDestinationPreload`（C# 绑定为 struct）：`Point: FTeleportPointRow`、`SourceDoorway`、`DebugDoorwayTag`、`IsActive`、`IsLocked`、`IsWeeklyTrialsLocked`。
- `/Script/WorldTeleportation.FTeleportPointRow`：`Level: name` 是目标 level 名（另有 `AreaTag`、`IdTag`、`Type`、`Location`、`Rotation` 等）。
- `/Script/WorldTiles.DoorTeleportationSubsystem`（`TickableWorldSubsystem`）：只有 `OnLeaveDoorPreloadRange`、`OnApproachDoorPreloadRange` 两个 overlap 回调；`CurrentPreload`/`Candidates`/`TeleportCompleteTriggerRadius` 等表明它由**靠近→预加载→触发半径**的原生流程驱动。**没有供 mod 调用的 `Travel`/`EnterDoor` 函数**。
- `ATeleportActor` 的 `Destination.Point.Level` / `Destination.IsActive` / `IsLocked` 均在生成 C# 绑定中可用（`ReflectBindings` 反射到了 `Destination` 属性与 `FDestinationPreload` 字段、`FTeleportPointRow.Level` 字段）——因此 G0 可以**只读地**枚举当前已加载的门、门类型、目标 level 名、是否 active/locked。**这是本次找到的最有价值的新只读线索**：若 G0 能发现一个 active+unlocked 的 Dungeon/Rift 门，则可以研究“走到门前让原生流程切图”（G1）；否则只能放弃门路线。
- 重要限制：`World.FindAll`/`GetAllActorsOfClass` 只能拿到**当前已加载/流送**的 actor；在 `Overworld` 里离玩家很远的门可能尚未加载。G0 看到 0 个门不能证明整张图没有门；看到门的 `Point.Level` 也可能在预加载前为空（`Destination` 有 `OnRep_DestinationPreloadUpdate`）。因此 G0 的输出只能按“当前已加载状态”解读，必要时要靠近/等待后再读。
- 门是自动触发还是需要交互（E/点击）未知（`InteractCollision` 存在，`AS_InWorldPromptTeleportDoorComponent` 也存在）；G1 要现场截图判断。

**矿车 / 城镇传送 / 快速旅行：**

- `/Script/MinecartStations.MinecartStationSubsystem` 只有只读 getter：`GetMinecartStationEntitlementTag`、`GetMinecartStationDetailsFromTag`、`GetListOfUnlockedStations`、`GetClosestMinecartStation`。**没有 travel 函数**。
- `/Script/MinecartStations.GA_TeleportToMinecartStation.TeleportToMinecartStation(APawn Instigator, FGameplayTag Destination)` flags `0x4422401`（Static，BP callable；C# 可见）**[C]**：唯一像“旅行”的静态 helper；需要有效的 Destination tag，且大概率是**当前世界内**传送到矿车站，不是切图；未验证、会改位置/可能触发旅行状态，**不放在 G0**。
- `/Script/SpicewoodGAS.GA_TownTeleport`：`CanActivateTownPortal(AActor)` / `IsAvailable` / `IsUnlocked` / `ResetPortal` 是静态 helper；`GA_TownTeleport_Charge.ChargeTownTeleport(APawn, float)`、`RemoteSpawnPortalWithoutTeleport(FVector, AActor)` 也存在 **[C]**。都是技能/portal 逻辑，**不是关卡切换 API**；无证据能切图。
- `/Script/Angelscript.AS_MapReducer` / `AS_FastTravelReducer` 的 `OnWorldMapFastTravelToLocation` / `OnTravelToLocation` / `OnTravelToFocusLocation` 等是 **UI reducer 回调**（flags `0x44000010`），不是 Gameplay 函数；没有对应可直接调用的 `TravelTo` 函数。`MapSystems.ClientMapsSubsystem` 只有地图显示/查询 getter（`SetWorldMapDisplayRegion` 等是 UI 显示，不是旅行）。**未找到“按地图旅行”的公开写接口。**
- ModLab alpha.2（1.1.2.0）的 QoL `MapTravelAbility` 字符串图（`modlab_strings.txt:3130`）显示它自建 `SWGameplayAbility`，使用 `K2_ActivateAbility`、`AT_TeleportationGuard`、`OnReadyToTeleport`、`GameplayTaskReadyForActivation`、`World_FindAll`、`GetAllActorsOfClass`、`K2_TeleportTo`；`ModActor` 侧有 `StartMapTravel`、`AttachTravelAbility`、`BeginTravel`、`CompleteTravel`、`TryTravelLanding`、`CheckTravelTimeout`、`FailTravel`、`TravelMessage` 等（`modlab_strings.txt:3499`），并有 `TeleportDestination{Name,AreaTag,X,Y,Z}`（`modlab_strings.txt:3241`）。README 的表述是“M-map travel to Dungeon/Rift entrances, minecarts and active generators”（`ModLab-src/README.md:237`），且“Direct travel to the final Dungeon/Rift ambush is unavailable”（`ModLab-alpha2-files/README.md:49-51`，目标 1.1.2.0）。**这套社区“地图旅行”实际是当前世界内 `K2_TeleportTo`（传送到入口/矿车/发生器旁），没有 `OpenLevel` / `LoadLevel` / 切图调用；它并不提供“进入另一张关卡”的 API。** 该 mod 运行验证还记录过 1.1.2.0 下“Real Rift travel and return pass”（`ModLab-src/docs/RUNTIME-VALIDATION.md:13`），说明**原生 Rift 切图后 mod actor 能在新旧世界出现**，但这不是 mod 触发切图的证据，也不是 1.2.2.0 证据。

**检查点：**

- `/Script/PlayerWorldState.WorldCheckpointSubsystem`：`GetCurrentCheckpoint() -> AActor`（flags `0x4020401`，非 const，但语义是 getter）、`DeclareNewCheckpoint(AActor)`、`AddCheckpoint(int PlayerId, FVector Position)`；dump 里还有 `TryGetLastCheckpoint(int) -> optional`，但 **C# 绑定里反射不到**（未生成）。`AddCheckpoint`/`DeclareNewCheckpoint` 是检查点数据写接口；**不是**关卡重置。`GA_TeleportToLastCheckpoint.TeleportToLastCheckpoint(pawn)` 是技能 helper，可能只是传送；未验证。
- 注意：只读 `GetCurrentCheckpoint()` 的 flags 不是 const，若把它放进 G0 应视为“非 const getter”；更保守的 G0 可以先不放它。

### 3.6 容易误认成“重置关卡”的东西

| 候选 | 真实含义（由 dump 字段/枚举判定） | 为什么不是重置 |
|---|---|---|
| `WorldStateSystem.WorldStateSubsystem.ResetToState(EWorldState NewState)`、`RequestExitState`、`ExitCurrentState` | `EWorldState` 只有 `InGame / InCutscene / Invalid`；`WorldStateMessage{WorldState}` | “WorldState”是**演出/过场状态**，不是关卡/地图状态；调它不等于重开地图 |
| `UWorldCheckpointSubsystem.AddCheckpoint / DeclareNewCheckpoint` | 检查点位置数据 | 只改检查点，不重置敌人/任务/关卡 |
| `AGameModeBase.ShouldReset(AActor)` | 判断 Actor 是否属于 `ResetLevel` 重置范围（按 UE 语义） | 辅助判定，非重开 |
| `BaseCharacter.WorldState: ECharacterWorldState`、`WorldExploration.WorldStateObject` | 角色在世界中/死亡状态、探索数据（矿车/门发现等） | 与关卡切换无关 |
| `UWorldStateSubsystem.StateHistory` / `OnStateEntered` | 过场状态历史 | 同上 |
| `SWCoreGameplay.SWTypeSystemHelperUtils.GetNextLevelTag` | 类型/标签层级里的“上一级/下一级 tag”（`IsTagLevelUnique`、`GetTagLevel` 同族） | **不是地图/关卡**；别被 `NextLevel` 名字误导 |
| `AS_SystemReducer.RESTART_QUEST` / `AS_SystemMenu.OnRestartQuestClicked` | Angelscript UI reducer / 按钮回调 | 不是可从 mod 调用的游戏动作；后端未暴露 |

---

## 4. 已证实 / 未证实一览

**已证实（[R]，均有前序报告/截图；本次未重跑）：**

- 当前测试英雄在 `Overworld` 场景（Stage-A UI 文本 `当前场景：Overworld`；`STAGE-C2-REPORT.md:21`；`evidence/20261219-stageC040-user-completed-button-ignored.png`）；`GetCurrentLevelName(self,true)` 返回短名 `Overworld`（Stage-A 源码 `RiftGraphCommandlet.cpp:152`）。
- 既有可玩的战斗循环只在**同一关卡实例内**：`RequestSpawnActorBP + Instigator=null + DeprecatedActorSetup`、原生 Zombie 真击杀、StageE 六逻辑层/8 杀/临时 GE/死亡清理/完成锁定（`STAGE-E-REPORT.md`、`STATUS.md:5-10`）。**这不能外推为跨图/重置可用。**
- `CA00` 外部快照为 Active、`CA01`/`CA02_B_BR` Locked（外部 mcfun 数据，非本地运行时）；HUD 任务追踪“逃离鱿鱼海岸”与 CA00 吻合（截图，[E]/[R] 边界：不是 QuestRunner 读取）。
- 没有任何已部署探针调用过场景切换/任务写接口；`OpenLevel`/`ActivateQuest` 等从未在 MCD2 1.2.2.0 运行过。
- 解密资源存在 `Overworld.umap`（22.7MB）和大量 Programmatic tile `.umap`（小文件）、`Menu_Spicewood.umap`；地图文件名存在不等于可 OpenLevel。

**未证实 / 未知（必须保留）：**

- `UGameplayStatics.OpenLevel` 在 1.2.2.0 离线测试英雄上的任何行为：是否真正切图；`LevelName` 短名是否被接受；`Options=""` 是否够；是否需 `?listen`/会话参数；切图后 `DungeonsGameInstance`/`GameMode`/英雄/任务/背包/检查点是否重建；旧 `ModActor` 是否 `ReceiveEndPlay`、新世界是否由 BlueprintLoader 重新创建 `ModActor`；加载屏是否卡死/崩溃。
- 目前附近是否有可走的门；`ATeleportActor` 的 `Destination.Point.Level` 在运行时是否已填、填的是 level 名还是空；门是自动触发还是需要交互；`Dungeon/Rift` 门在 `CA00` 起始区域是否 active/unlocked。
- `World.LevelName(this)` vs `UMissionQuery.GetLevelName(this)` 是否一致（都未在 NeoRune 探针里实机读出）。
- `QuestReadOnlyProbe` 的运行时输出：`GetQuestRunner(this,false)` 是否返回非空、active/all 计数、各 QuestId 的真实状态；`CA00` 是否确实 active。
- 原生系统菜单 `RestartQuest` / `ResetToCheckpoint` 在当前状态是否可见、点了以后重载关卡还是只改任务/只传送；与 `GA_TryFixQuestSoftLock` / `GA_TeleportToLastCheckpoint` 是否有任何关联（纯猜测）。
- 任何 Quest 写接口的返回值、副作用、回滚能力。
- 原生门切换（G1）后的任务/探索/检查点写盘，以及能否回到 `Overworld`；`ModLab` 的 1.1.2.0 Rift 旅行验证不能外推 1.2.2.0。

---

## 5. 为什么现在判“高风险 / 暂缓”（具体证据）

1. **没有游戏级切关入口，只有引擎级绕过路径。** 游戏自己的程序化区域/传送/过场子系统在反射面为空（§3.2）；唯一 BP-callable 整图入口 `UGameplayStatics.OpenLevel` 是通用引擎函数，绕过 MCD2 的 `DungeonsGameInstance`/GameMode/任务/会话流程。MCD1 的 `DungeonsTravelUtil` 还要传 `"listen"` 并拼 URL（`DungeonsTravelUtil.cpp:18-25`），说明 Options/流程不能忽略。
2. **可用目标地图没有经过验证。** 运行时证实名字的是 `Overworld`；它是 22.7MB 的流送世界（1,488 个 Overworld 系 `.umap`），不是“另一张关卡”。程序化 `.umap` 只有 7.7KB–154KB，像 tile/streaming cell，不保证有玩家起点/敌人/任务；在没有 G0/G1 证据前，拿它们试 `OpenLevel` 基本是盲试未知地图。
3. **任务写风险直接命中正式进度。** `CA00` 是活动任务、`CA01` 有前置、`CA02_B_BR` 带正式奖励与永久进度（`nextlevel/README.md:8-9, 71-73`）。`ActivateQuest/AbandonQuest/DoActivateQuest` 没有返回值/幂等/回滚证据；调用可能把测试英雄推进到正式进度/奖励或锁死任务链，而 **StageF 的验收明确要求“源码不写任务/奖励”**（`stageF-plan-gap.md:75, 85`）。
4. **跨图后的生命周期完全未知。** `ReceiveEndPlay`/`OnDisabled` 清理在 StageE 是“未测”（`STAGE-E-REPORT.md:161`）；新世界是否重新加载 BlueprintLoader 的 ModActor 未知。若旧实例的 GP/GE/回调没有清理或新实例未创建，可能遗留 HUD/祝福/敌人或双实例，而 WinGDK 日志不可读，排错只能靠截图。唯一旁证是 ModLab 1.1.2.0 的 Rift 往返（不同版本、不同加载器/不同 mod），不足以支持 1.2.2.0。
5. **代价与收益不成比例。** StageF 的 F1d「同实例再来一局」可以在已实机原语内满足“重复游玩/重开一局”（`stageF-plan-gap.md:216-222`），不依赖切图；把换图塞进 F1–F3 只会让可玩性增量变成不可验证的切图大实验（`stageF-plan-gap.md:85, 96` 已将其列为 No-Go / 独立 StageG）。
6. **恢复路径尚未设计。** 一旦 OpenLevel/门切换卡加载屏、崩溃、丢英雄或重置任务，需要的恢复是“关闭游戏→回滚探针→检查/恢复测试存档→重装 StageE→重新验证”；本次没有做任何备份/恢复演练，也没有用户当次“可启动游戏/可写测试档”的明确授权。

**因此：当前只值得做只读 G0（以及 G0b 的 QuestReadOnlyProbe）；G1 取决于 G0；G2 仅在 G0/G1 之后、且用户明确批准与备份到位时再做。**

---

## 6. 最小实验设计（均未执行）

> 以下蓝图/C# 片段是**设计稿**，不是已编译/已运行代码。不要把它合并进 `takeover/probes/EndlessRiftStageE/` 或 StageF 候选；任何新探针都应是独立目录、独立 `~mods\` 安装器、可回滚（沿用 StageE 的发布/安装器模式），且游戏保持当前已关闭状态直到 lead/用户批准。

### G0（推荐，优先级最高）：只读场景探针 `SceneReadOnlyProbe`

**目标：** 不写任何状态，回答 4 个问题：
1. 当前 `World.LevelName`/`MissionQuery.GetLevelName` 是什么（预期 `Overworld`）；
2. `UQuestRunner` 是否可用、`CA00/CA01/CA02_B/CA02_B_BR` 真实状态；
3. 当前已加载的 `ATeleportActor` 有多少、类型（Door/Dungeon/Rift/…）、`Destination.Point.Level/AreaTag/IdTag` 是什么、`IsActive/IsLocked`；
4. 当前 `WorldStateSubsystem.GetCurrentState()` 是否 `InGame`（用于排查是否在过场/异常态）。

**允许调用（全部只读/枚举）：**

- `World.LevelName(this)`（内部 `GetCurrentLevelName`）、`UMissionQuery.GetLevelName(this)`
- `World.Player(this)`、`World.PlayerController(this)`、`UKismetSystemLibrary.GetObjectName(...)`、`UKismetSystemLibrary.IsValid(...)`、`World.RealTime(this)`
- `UQuestUtil.GetQuestRunner(this, false)`；`GetAllQuests/GetActiveQuests/GetAvailableQuests/GetCompletedQuests/GetLockedQuests`；`GetQuestState(id)`、`GetActiveQuest(id)`、`GetQuest(id)`；`ULiveQuest.ID/GetState/GetUILabel`（这些就是 `QuestReadOnlyProbe` 已编译过的调用）
- `USubsystemBlueprintLibrary.GetWorldSubsystem(this, Unreal.ClassOf<UWorldStateSubsystem>())` → `GetCurrentState()` / `GetPreviousState()` / `IsInState(...)`（`UE.WorldStateSystem.UWorldStateSubsystem`）
- `World.FindAll(this, Unreal.ClassOf<ATeleportActor>())` → 对每个 `as ATeleportActor`：`K2_GetActorLocation()`、`TeleportDoorVisualType`、`Destination.IsActive`、`Destination.IsLocked`、`Destination.IsWeeklyTrialsLocked`、`Destination.SourceDoorway`、`Destination.DebugDoorwayTag`、`Destination.Point.Level`、`Destination.Point.AreaTag`、`Destination.Point.IdTag`、`Destination.Point.Type`、`DoorwayClusterGameplayTag`、`TeleportPointActorTag`、`ClosesProceduralArea`、`bIgnoreDefaultLockState`
- 可选：`World.FindAll(this, Unreal.ClassOf<ATeleportPointActor>())`（`IdTag/AreaTag/Type/PrevName/K2_GetActorLocation`）；`World.FindAll(this, Unreal.ClassOf<AMinecartStation>())` 数量；`GetWorldSubsystem(..., UWorldPartitionRuntimeTileStreamer)` 的 `mProceduralAreas.Count`（只读；若为 null/空就记录）
- `GameUI.Toast` / 一个 `ScreenWidget` 多行 HUD（用于在 WinGDK 日志不可读时留截图证据）；`Log.Write` 仅作尽力而为

**禁止调用（G0 的反汇编/清单检查必须无这些）：**

`UGameplayStatics.OpenLevel`、`OpenLevelBySoftObjectPtr`、`LoadStreamLevel*`、`UnloadStreamLevel*`、`ULevelStreamingDynamic.LoadLevelInstance*`、`APlayerController.ClientTravel*`、`LocalTravel`、`SwitchLevel`、`RestartLevel`、`APlayerControllerBase.ClientTravelScript`、`AGameModeBase.ResetLevel`、`RestartPlayer*`、`ReturnToMainMenuHost`、`AGameMode.RestartGame`、`UKismetSystemLibrary.ExecuteConsoleCommand`、`APlayerController.SendToConsole`、`UWorldStateSubsystem.ResetToState/RequestExitState/ExitCurrentState`、`UWorldCheckpointSubsystem.AddCheckpoint/DeclareNewCheckpoint`、`UQuestRunner.ActivateQuest/AbandonQuest/SetFocusedQuest*/PushEvent/ProcessTrigger`、`GA_ActivateQuest.DoActivateQuest`、`GA_TryFixQuestSoftLock.DoTryFixQuestSoftLock`、`GA_TeleportToLastCheckpoint.TeleportToLastCheckpoint`、`GA_ArenaFightSetup.ActivateQuestArena`、`GA_TeleportToMinecartStation.TeleportToMinecartStation`、`GA_TownTeleport*`、`K2_TeleportTo`、`ApplyDoorState`、`SetWorldMapDisplayRegion`、`UserManagerSubsystem.ExitToMainMenu`、任何 Save/GE/Inventory/Currency 调用。

**C# 设计片段（仅供实现者参考；类型/成员已由 dump/绑定核对）：**

```csharp
// 仅设计，未编译、未运行；G0 只读探针。
using System.Collections.Generic;
using NeoRune;
using UE.CoreUObject;
using UE.Dungeons;
using UE.Engine;
using UE.QuestsFeature;
using UE.QuestTypes;
using UE.SWCoreTypes;
using UE.WorldStateSystem;
using UE.WorldTiles;
using UE.WorldTeleportation;
using UE.GameplayTags;

// 在 F9（或 ModSetting 单按钮）触发一次：
string lvlA = World.LevelName(this);                    // UGameplayStatics.GetCurrentLevelName(..., true)
string lvlB = UMissionQuery.GetLevelName(this);         // 只读辅助
var hero = World.Player(this);
var pc = World.PlayerController(this);

var qr = UQuestUtil.GetQuestRunner(this, false);
int all = qr != null ? qr.GetAllQuests().Count : -1;
int active = qr != null ? qr.GetActiveQuests().Count : -1;
int avail = qr != null ? qr.GetAvailableQuests().Count : -1;
// 对 active/available 取 ID/GetState()/GetUILabel()（同 QuestReadOnlyProbe），
// 对 CA00/CA01/CA02_B/CA02_B_BR 调 GetQuestState。

var ws = USubsystemBlueprintLibrary.GetWorldSubsystem(
             this, Unreal.ClassOf<UWorldStateSubsystem>()) as UWorldStateSubsystem;
EWorldState st = ws != null ? ws.GetCurrentState() : EWorldState.Invalid;

List<AActor> raw = World.FindAll(this, Unreal.ClassOf<ATeleportActor>());
// 注意：只遍历当前已加载的 actor；逐项 null/IsValid 保护；最多显示前 6-8 个避免 HUD 溢出。
// 每项取：对象名、K2_GetActorLocation()、TeleportDoorVisualType、
//   Destination.IsActive / IsLocked / IsWeeklyTrialsLocked / SourceDoorway、
//   Destination.Point.Level / AreaTag / IdTag / Type / DoorwayClusterGameplayTag。
// FGameplayTag -> string: UKismetStringLibrary.Conv_NameToString(tag.TagName)
// FName -> string: UKismetStringLibrary.Conv_NameToString(name)
// FVector -> string: UKismetStringLibrary.Conv_VectorToString(vec)
```

**输出布局建议：** 顶部 HUD（`ScreenWidget`）常驻显示 8–12 行；同时用 2–3 条 Toast 报“F9 已采样/计数”。每次 F9 重新采样；重复按 F9 不应改变任何状态。截图保存到 `takeover/evidence/`（由执行者命名）。

**验收矩阵（建议）：**

| ID | 项目 | 通过判据 |
|---|---|---|
| G0-00 | 构建/静态 | 独立工程离线编译 0 errors；反汇编/清单核对只含上述 getter/枚举，无任何“禁止调用”项；不改 StageE/StageA/游戏资源 |
| G0-01 | 游戏内只读采样 | F9（或 ModSetting 按钮）后 HUD 出现 `LevelName`（预期 `Overworld`）、QuestRunner 计数、`WorldState`、`doors=N`；无崩溃/卡死；再按一次仍正常 |
| G0-02 | 数据完整 | 每个已加载 `ATeleportActor` 的类型与 `Destination.Point.Level/AreaTag/IdTag`、`IsActive/IsLocked` 可读；若 `Level=None` 或 0 个门，如实记录“loaded-only/可能未预加载”，不推断全图 |
| G0-03 | 任务状态记录 | 至少记录 `GetActiveQuests` 的 ID/state/label 与 `GetQuestState` 对 4 个候选的结果；若 runner=null 也记录 |
| G0-04 | 清理/回滚 | 结束只卸载该只读探针；StageE/StageA Verify 仍通过；不写任何任务/存档（源码可静态证明；SDK 自带 Mark/Trail 的诊断写盘边界照旧说明） |

**G0 决策树：**

- 若 `LevelName != "Overworld"` 或 `MissionQuery` 值异常、或 `WorldState != InGame` → 记录并停；不做写实验。
- 若已加载门下存在 `TeleportDoorVisualType ∈ {Dungeon, Rift, DungeonRiftStartExit, DungeonRiftEndExit}` 且 `Destination.IsActive == true`、`IsLocked == false`、`Point.Level != None` → 门路线有现实可能，进入 G1a 评估（仍需批准）。
- 若只有 `Door` 类型或全部 `IsLocked`/`IsActive=false` 或 0 个门 → **原生门路径在 `CA00` 当前起点不可用/未发现**；不做 G1；也不自动升级到 G2。向 lead 建议：回到 StageF 同实例路线。
- 若 `QuestRunner` 显示 `CA00` Active 且 `CA01` Locked → 进一步印证不能用 `ActivateQuest`/`AbandonQuest` 做重置。

**成本/风险/回滚：** 约 0.5–1 小时构建+一次短测；风险低（只读/枚举）；无游戏状态写入预期；卸载探针即可回滚。

### G0b（可与 G0 一起/顺带）：运行现有 `QuestReadOnlyProbe`

- 已有工程/产物：`takeover/research/nextlevel/QuestReadOnlyProbe/`，离线编译成功，反汇编只含只读 getters；**从未部署/运行**。
- 用同一会话部署它为独立只读探针；在离线测试英雄关卡内按 F9；截图读取 `QuestRunner=OK/null`、`counts all/active/available`、候选 `CA00/CA01/CA02_B/CA02_B_BR` 的真实状态。
- 风险同 G0；不需要写任何新逻辑。它也是 G0 的“任务状态”部分，但 G0 若新建则建议把 Quest 读取直接并入，避免两次部署。

### G1（条件性；只有 G0 命中 active+unlocked Dungeon/Rift 门才考虑）：走原生门切换

**前置：** G0 结果满足上述条件；用户/lead 明确批准；离线测试英雄存档目录已备份（复制到独立目录并校验哈希，游戏关闭时操作）；游戏关闭时安装独立探针（只负责记录/武装，不调任何 travel API）；StageE/StageA 可回滚；预留重启游戏恢复的窗口。

**目标：** 让**游戏原生 `DoorTeleportationSubsystem`** 完成一次 A→B（`Overworld` → `Destination.Point.Level` 指向的 area/dungeon），观察：
- 是否出现 loading/转场；新世界 `World.LevelName` 是否变为 `L`；
- 旧 `ModActor` 是否 `ReceiveEndPlay`（旧 HUD 是否消失/旧 GE 是否清）；新世界是否重新创建 `ModActor` 并 `ReceiveBeginPlay`；
- 英雄是否被正确传送/可操作；`QuestRunner` 状态是否变化（尤其 `CA00` 是否被推进/重置/写进度）；
- 返回门是否存在、能否回 `Overworld`（G1b）；无残留、可重复（G1c 先 3 次，再评估 20 次）。

**做法：**
1. 先用 G0 同款只读面板记录门 D 的位置、类型、`L`、`IsActive/IsLocked` 与当前任务状态，截图。
2. 用**正常移动输入**（CUA 键盘/鼠标或手柄映射，沿用 StageE 自动化）把英雄走到 D 附近；不要调用 `ApplyDoorState`、`SetWorldMapDisplayRegion`、`bIgnoreDefaultLockState` 等去强行开门。
3. 观察并截图：门交互提示、loading 画面、新场景 HUD/`World.LevelName`、新 ModActor 的 `ReceiveBeginPlay` 标记（建议新探针 HUD 显示“实例创建时间/World.RealTime/LevelName”，以区分旧/新实例）。
4. 到 B 后只读采样任务状态与英雄状态；找返回门/出口，按同样方式回 `Overworld`；重复。
5. 任何崩溃/卡死/旧 HUD 残留/任务异常 → **立即停**；正常关闭或按既定方式终止游戏；重新启动确认存档状态；卸载探针；必要时恢复备份并告知 lead。

**风险：** 中高。原生门通常与任务/区域解锁写状态相关；进 Dungeon/Rift 可能会生成敌人、奖励、推进探索/任务；可能无法从当前 `CA00` 早期进度进入；返回可能不走同一门；`K2_TeleportTo` 捷径（社区 ModLab 做法）在本项目未验证，若使用需先单独做“同图原地小幅传送”微测，不混入 G1。

**通过判据（最低）：** 单次 A→B 成功加载且英雄可操作、新 ModActor 出现、旧实例清理、无崩溃；任务状态变化被记录且可接受（不是正式角色）；之后 B→A 成功并可重复 3 次；20 次属后续稳定性门槛，不在第一轮就承诺。

### G2（暂缓；需单独明确批准）：`OpenLevel` 重开当前 `Overworld`（不是切到别的地图）

**前置：** G0 已完成（知道当前 level 名与任务状态）；最好 G1 已完成（知道加载器重挂/清理是否可能）；用户明确批准“可尝试引擎级重开当前关卡”并要求存档备份；游戏关闭时安装**独立一次性探针**；不并入 StageF/StageE。

**最小调用：** 仅在 `World.LevelName(this) == "Overworld"`（或 G0 实际记录的值）时，由按钮/F9 武装，等 1 秒截图后执行一次：

```csharp
// 仅设计，未编译/未运行；不要现在执行。
string cur = World.LevelName(this);
// 仅允许 cur 等于 G0 证实过的当前 level 名；不要猜其他 map、不要用 .umap 文件名。
UGameplayStatics.OpenLevel(this, UKismetStringLibrary.Conv_StringToName(cur), true, "");
```

**设计约束（降低不可控）：**
- **只重开当前图，不切到别的地图**；这是“重置当前关卡/验证 OpenLevel+加载器重挂”的最小实验，不是“下一关”。
- 一次性：`armed` 只在当前 `ModActor` 内存；新实例默认不武装；不循环、不自动重试。
- 只允许 `OpenLevel(this, currentName, true, "")` 这一种调用；不叠加 `RestartLevel`/`ExecuteConsoleCommand`/`ClientTravel`；不要 `bAbsolute=false`（那是相对子关）；`Options=""` 若无效也不换猜的 Options。
- 武装时先 Toast/截图“即将 OpenLevel(current=...)”；新实例 `ReceiveBeginPlay` 用 HUD/Toast 显示 “NEW INSTANCE level=<...>” 作为加载器重挂证据。
- 证据：调用前/中/后截图；新场景是否加载、`World.LevelName` 是否相同、新 ModActor 是否出现、英雄是否可操作、`QuestRunner` 状态、StageE HUD/GE 是否残留、菜单是否可用、退出是否正常。
- 失败/异常：卡加载、崩溃、无新实例、英雄丢失、任务/存档异常 → 停止；按备份/重启/卸载流程恢复；在报告写“OpenLevel 高风险管理失败，不建议再用”。

**不做：** 不要用 `OpenLevel` 去打开 `Meadow_Pool_1_Tiles`、`ForestA1_SpiderCaves_Tiles` 等未经证实的 tile map；不要用 `OpenLevelBySoftObjectPtr`/`LoadStreamLevel`/`LoadLevelInstance` 作为第一实验；不要调 `RestartGame`/`ResetLevel`/`ExecuteConsoleCommand`。

**G2 通过后的意义：** 最多只说明“当前 `Overworld` 可通过 OpenLevel 重载，加载器/英雄/任务有/没有按预期重建”；仍**不等于**可切到另一张可战斗关卡。切到另一张图需要 G0/G1 证实 `Destination.Point.Level` 是完整可玩 map，并另外批准（G2b），当前无证据。

### G3（可选，非 mod API，人工/AI 窗口短测）：原生系统菜单 `Restart Quest` / `Reset to Checkpoint`

- 目的：用游戏自己的用户路径理解“重置当前关/任务”的真实语义，避免先写未知内部接口。
- 做法：离线测试英雄（备份后）Esc → 系统菜单；截图记录是否有 `Restart Quest`（中文可能是“重新开始任务”等）与 `Reset to Checkpoint`（“重置到检查点”等），是否可见；分别只点一次，记录：
  - 是重载当前关卡（loading/LevelName 不变但世界/敌人重置）还是只重置任务目标/只把英雄传回检查点；
  - `CA00` 任务状态/完成进度/奖励是否变化；`QuestRunner` 只读查询（若同时部署只读探针）前后对比；
  - 是否出现新 `ModActor`/旧 HUD 残留/祝福 GE 残留。
- 风险：中（写任务/检查点/进度）；必须备份 + 明确批准；不要在正式角色/在线做；若 `RestartQuestVisible=false` 或点击无效，如实记录“当前状态未提供该入口”。
- 不把 `GA_TryFixQuestSoftLock`/`GA_TeleportToLastCheckpoint` 当已确认后端；它们只是“如果 G3 行为清楚，未来可检查是否可从静态 helper 复现”的候选（仍需独立实验）。

---

## 7. 对 StageF / StageG 的具体建议

1. **StageF（F1–F3）：保持 `stageF-plan-gap.md` 的 No-Go。** 不引入任何场景切换/任务读取/重置关卡调用；F1d「同实例再来一局」就是“重开一局”的交付方式；若 F1d 被裁，就保持“重进关卡”的文字说明。StageF 报告不要声称“换图/下一关/原生任务流”已实现。
2. **StageG 的顺序：** 先 G0（只读，含 Quest 状态 + 门的只读枚举） → 依据 G0 决策：
   - 无 active+unlocked Dungeon/Rift 门 → **结束**，不改用其它猜测路径；向 lead 汇报“当前 CA00/Overworld 无门路线，保留 StageE 同场景方案”。
   - 有 → 先 G3 或 G1a 单次切图（需批准 + 备份），成功后再谈返回/重复/20 轮。
   - G2（OpenLevel 重开当前图）只有在 G0/G1 完成后仍想要“关卡级重置”且用户明确批准时才做；不把它当 StageG 的第一步。
3. **时间和预期管理：** G0 约 0.5–1 小时可完成（构建+1 次短测，假设有当次实机窗口）；G1 一次成功也不等于稳定；G2 有可能直接导致崩溃/卡死/需回档。**在拿到 G0 数据之前，不要写任何声称“可切关/可重置”的 StageF/G 交付文案。**
4. **产品侧替代：** 如果产品确实需要“场景变化”的体验而不换图，保持 StageE/F 的做法：同一真实 `Overworld` 场景内用层表/压力层/祝福门制造“推进感”，并明确“不是原版下一关/换图”。这已被 StageE 实机证明可玩；切图属于独立的、未承诺的后续研究。

---

## 8. 尚未解决的问题（供 lead 决定是否继续）

1. `CA00` 起始区域附近（已加载）到底有没有可用的 Dungeon/Rift 门？门 `Destination.Point.Level` 是什么？——只能靠 G0。
2. 测试英雄的 `CA00` 是否真的 Active、`CA01` 是否 Locked？——只能靠 G0b/QuestReadOnlyProbe。
3. 原生系统菜单的 `RestartQuest`/`ResetToCheckpoint` 在 `CA00` 是否可见、点后到底做什么？——G3（需批准/备份）。
4. 是否有游戏内“安全回营/重进当前任务”的玩家路径（例如退出到菜单再进）可以代替 mod API？——需要 UI 操作验证，不在只读结论范围；若只是“退出到主菜单再进”，可在人工测试中确认，但不是 mod 场景切换。
5. 是否存在未反射（Blueprint 不可见）的 C++ `OpenLevel/ServerTravel` 内部流程，能通过 Console/Cheat 调用？——API dump 不暴露；Shipping console 未验证；不建议猜。

---

## 9. 证据索引

**API/绑定**

- API dump：`takeover/research/NeoRuneExtended/bindings/api/1.2.2.0.json.gz`（gameVersion 1.2.2.0；类型 18,290）。本文所有 `[C]/[D]` 的类型、函数、flags 来自该文件（只读查询）。
- C# 绑定反射：`takeover/research/nextlevel/.nuget/neoruneextended.sdk/1.2.0/ref/NeoRune.Game.dll`，用 `takeover/research/nextlevel/ReflectBindings/bin/Release/net10.0/ReflectBindings.exe` 反射（只读）；如 `UGameplayStatics.OpenLevel`、`UMissionQuery.GetLevelName`、`ATeleportActor.Destination`/`FDestinationPreload`/`FTeleportPointRow.Level`、`UWorldStateSubsystem`、`UWorldCheckpointSubsystem`、`UGA_*`、`UQuestRunner` 均可见。
- SDK helper：`takeover/research/nextlevel/.nuget/neoruneextended.sdk/1.2.0/src/World.cs:16`（`LevelName`）、`:22-26`（`FindAll`）。
- 绑定生成器“全部非 delegate 函数都生成 stub”：`takeover/research/NeoRuneExtended/src/NeoRuneExtended.Bindings/BindingsGenerator.cs:603-609`。

**前序研究/报告**

- `takeover/research/nextlevel/README.md:5-10`（结论）、`:12-54`（QuestRunner 精确签名/写接口）、`:56-83`（QuestId/资产/风险）、`:85-109`（Arena/Wave）、`:111-133`（只读探针/下一步）。
- `takeover/research/decrypted-flow-report.md:23-35`（Arena/Quest/OpenLevel/ProceduralAreaMissionSubsystem）、`:71-76`（要验证真正下一关时的顺序）。
- `takeover/research/stageF-plan-gap.md:75, 85-86, 91-96, 216-222`（StageF 不引入未验证引擎接口；换图不进 F1–F3；task-7 结论只作未来独立探针；F1d 重开清单）。
- `takeover/STAGE-C2-REPORT.md:16-22`（当前场景 Overworld 截图记录）。
- `takeover/STATUS.md:5-10`（当前部署/已测/未测）、`:60`（Overworld 背景）。
- `takeover/STAGE-E-REPORT.md:143-162`（验收矩阵；OnDisabled/换关/退出清理未测）、`:171-177`（后续增量）。
- `takeover/research/nextlevel/QuestReadOnlyProbe/ModActor.cs:17-145`（只读探针：仅 getter；F9；`GetQuestRunner(this,false)` 在 L66；候选 `GetQuestState` 在 L136-141）；`takeover/research/nextlevel/quest-probe-compile.log`（离线构建）。
- `takeover/probes/EndlessRiftStageE/ModActor.cs:533-537`（`OnDisabled`）、`:1153-1263`（tick / 终态 / `ReceiveEndPlay` 清理）。
- 既有证据截图：`takeover/evidence/20261219-stageC040-user-completed-button-ignored.png`（Stage-A 弹窗 `当前场景：Overworld`）；`takeover/evidence/20261220-stageE060-auto4-r1-fighting.png`（HUD“逃离鱿鱼海岸/清理通往码头的路”）。

**实机/解密资源（只读列举）**

- 当前场景等价调用：`C:\Users\juro0\Documents\Codex\2026-12-19\new-chat-2\work\NativeBP\Dungeons\Plugins\RiftGraph\Source\RiftGraph\Private\RiftGraphCommandlet.cpp:152`（`GetCurrentLevelName(self,true)` 拼接“当前场景：”）。
- 地图：`C:\Game\Minecraft underground 2\dixiacheng2\ziyuanwenjian\Dungeons\Content\Spicewood\Maps\Overworld\Overworld.umap`（22,685,482 bytes）；`...\Overworld\_Generated_\*.umap`（1,487 个）；`...\Maps\Procedural\Meadow_Pool_1_Tiles.umap`（154,414）、`Meadow_Anchor_001_Tiles.umap`（19,947）、`ForestA1_SpiderCaves_Tiles.umap`（10,804）、`Desert_Towers_Pool_Tiles.umap`（7,700）；`...\Maps\Menu\Menu_Spicewood.umap`。
- 字符串扫描：扫描 `Spicewood\{GameplayLogic,Quests,UI,Core,Actors,Cues}` 共 5,025 个文件/46.5MB，查找 `RESTART_QUEST/RESET_TO_CHECKPOINT/RestartQuest/ResetToCheckpoint/DoTryFixQuestSoftLock/TryFixQuestSoftLock/TeleportToLastCheckpoint/GA_TeleportToLastCheckpoint/DoActivateQuest/GA_ActivateQuest/ActivateQuestArena/OpenLevel/WorldStateSubsystem/SystemMenu/SystemReducer/TravelToMinecartStation/ChargeTownTeleport/OnRestartQuest/OnResetToCheckpoint/RestartLevel/ClientTravel`：仅 `SystemMenu` 命中输入/制作人员文件；**无 gameplay 资源命中**。该扫描不能证明未反射的 AngelScript/C++ 后端不存在。

**ModLab（仅 1.1.2.0 旁证，非 1.2.2.0 证据）**

- `takeover/research/modlab_strings.txt:3130`（`MapTravelAbility_C` 的图名：`K2_ActivateAbility`、`AT_TeleportationGuard`、`OnReadyToTeleport`、`GameplayTaskReadyForActivation`、`World_FindAll`、`GetAllActorsOfClass`、`K2_TeleportTo` 等；无 OpenLevel/LoadLevel 调用）；`:3499`（ModActor `StartMapTravel`/`AttachTravelAbility`/`BeginTravel`/`CompleteTravel`/`TryTravelLanding`/`CheckTravelTimeout`/`FailTravel` 等）；`:3241`（`TeleportDestination{Name,AreaTag,X,Y,Z}`）。
- `takeover/research/ModLab-src/README.md:237`（M-map travel to Dungeon/Rift entrances, minecarts and active generators）；`takeover/research/ModLab-alpha2-files/README.md:47-51`（目标 Steam build 25754144 / 1.1.2.0；最终 ambush 直传不可用）；`takeover/research/ModLab-src/docs/RUNTIME-VALIDATION.md:13`（1.1.2.0 原生 Rift travel & return pass）。
- 本次用 `neorunex disasm` 尝试解包后的 `MapTravelAbility.uasset` 得到 `File signature mismatch`（与既有结论一致，因此 ModLab 结论仅为字符串级）。

**一代源码类比（非 MCD2 证据）**

- `takeover/research/upstream/Minecraft-Dungeons-Source/Source/Dungeons/game/util/DungeonsTravelUtil.cpp:18-25`、`:36-54`（`OpenLevel(world, FName(*levelSettings.getUnrealMapName()), true, "listen")`、`ServerTravelToGameMap`、`ClientTravel`）。
- `takeover/research/upstream/MCD-PE/_re/systems/ui/source/ui/MissionProgressHandler.cpp:213-229`（一代 `ServerTravelToLobby/ServerTravelToGameMap` 流程）。这些是旧版/另一代源码，**不可直接当 1.2.2.0 实现依据**。
