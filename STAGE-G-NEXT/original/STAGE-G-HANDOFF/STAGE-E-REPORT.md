# 「无限裂隙 · 塔式远征原型」StageE 0.6.0 实机验收报告

日期：2026-12-20（Asia/Shanghai）

> **后续更正（2026-12-20 02:20，由 StageF 逐图复核发现）**：StageE 的 R4 三选一**卡面标签有缺陷**。单菜单 `RiftChoiceMenu` 读取可变的 C# static `PendingGroup` 时，生成的菜单实际仍显示第一组「余烬」文案（+0.20/0.30/0.20），但 `ChooseOffered` 用楼层 gate 正确调用 `ApplyBoon(1,0)`，所以点击首项实际施加的是 `FURY-II / MeleeDamageMultiplier +0.25`，HUD/Toast 的 FURY-II、1.2→1.45 读回均真实。也就是说：**StageE 的数值/属性/流程/清理实机结论保留；R4 卡面显示与真实效果不一致，此前报告把它描述为正确显示“超频”是不准确的**。StageF 0.7.0 已改为每道门独立的 `ModMenu` 子类，实机截图证明 R2=补给I、R4=补给II、R6=首领赐福、R7=岔口抉择及所有卡面数值均正确，见 `STAGE-F-REPORT.md` §4。StageE 0.6.0 作为历史回滚包不再改包。

## 一、结论

本轮把 StageD 的“固定五波同场 Zombie”推进成一个**单场景内、显式六层表驱动、带两次真实临时属性三选一**的原创塔式远征原型：

`R0 余烬门厅（启封） → R1 斜风栈道（2 只原生 Zombie） → R2 拾光驿（三选一临时祝福） → R3 锈钟回廊（3 只） → R4 逆潮铸台（再选一项） → R5 裂隙之核（3 只，首领压力占位，结算）`

在用户“接下来无法操作电脑，独自运行几个小时”的授权下，AI 通过窗口定向键鼠完成并取证：

- **整局通关**：R1 的 2/2、R3 的 3/3、R5 的 3/3 均由真实左键攻击击杀，累计 **8/8**；终局 HUD 显示 `VICTORY`。
- **真三选一**：R2、R4 均实际弹出由 `ModMenu` 构造的三选一界面；鼠标点击卡片后关闭并应用了所选祝福。
- **真实属性成长**：R2 选「余烬·狂怒」后 GAS 回读 `DMG 1.0 → 1.2`；R4 点首项（卡面误示「余烬·狂怒」，按门表实际施加 `超频·狂怒`）后 `1.2 → 1.45`；终局清除后回读回到 `DMG 1.0 / MOVE 1.0 / ...`。卡面 bug 与修正见顶部后续更正。
- **死亡中断 + 清场 + 清祝福**：另一次运行选过「余烬·疾风」并进入 R3 后被原生 Zombie 击倒，HUD/Toast 实际显示 `INTERRUPTED - player-died-game-message`、`owned-cleanup-issued=3`，回读恢复 `MOVE 1.0`；复活后现场无残留敌人。
- **完成后锁定**：VICTORY 后再点「开始塔式远征」，实际 Toast 为 `StageE: button ignored (state=Completed, kills=8/8)`，退出菜单后 HUD 仍为 VICTORY。

这仍**不是完整肉鸽，也不是一代 Tower 的移植**：是同一张真实 MCD2 关卡场景内的六层逻辑表；没有真实 Boss 实体、真实物品/附魔/装备选择、商人 NPC/库存/货币、真实奖励、永久存档、换图、多人。R2/R4 是“临时祝福补给门”，不是原版商人；R5 是 `BOSS-PROTOTYPE`，明确由 3 只原生 Zombie 充当压力占位。

一张按时间顺序汇总 HUD 回读的验收板：`evidence/STAGE-E060-ACCEPTANCE-BOARD.png`；原始整屏截图见第五节。

## 二、版本、部署与编译证据

| 项目 | 结果 |
|---|---|
| 游戏 | Minecraft Dungeons II，WinGDK `1.2.2.0`，离线存档测试英雄 |
| Loader | Blueprint Loader 2.8；NeoRuneExtended SDK 1.2.0，绑定 gameVersion 1.2.2.0 |
| 当前部署 | BlueprintLoader + 既有 Stage-A + **EndlessRiftStageE 0.6.0**（`~mods\EndlessRiftStageE`） |
| 原 StageD 0.5.1 | 已从 `~mods` 卸载，原发布目录与 SHA 仍保留，可回滚；RiftBlessingProbe 0.1.0/0.1.1 已卸载 |
| StageE 工程 | `takeover/probes/EndlessRiftStageE/`；`EndlessRiftStageE.csproj` + `ModActor.cs` + `NuGet.Config` |
| 编译 | .NET 10.0.405；`dotnet build -c Release` **0 errors / 36 warnings**（SDK 可空性/委托签名警告）；日志 `evidence/stageE060-build.log` |
| 发布 | `takeover/release/EndlessRiftStageE-0.6.0/`（payload 三件套 + `Install.ps1` + `SHA256SUMS.txt`） |
| 部署校验 | StageE Installer `Verify` 通过；既有 Stage-A Installer `Verify` 通过；见最终收尾记录 |
| 产物解包 | `retoc unpack` 得 13 个 UAsset，含 `ModActor`、`StageERunHud`、`RiftChoiceMenu`、`RiftSpawnTicket`、`RiftBoonEffect`、`RiftBoonEffectTier2`；清单 `evidence/stageE060-unpack.log` |
| 元数据字符串 | 解包后在 `ModInfo.uasset` 命中「无限裂隙 · 塔式远征原型」「开始塔式远征」「六层原创演示」；`ModActor.uasset` 含 `StageEStart`、`BOSS-PROTOTYPE`、`key-F6/F7/F8`；`RiftChoiceMenu.uasset` 含三张卡的文案。见 `evidence/stageE060-top-strings.txt`、`stageE060-ui-strings.txt` |

### 三件套 SHA-256

| 文件 | SHA-256 |
|---|---|
| `EndlessRiftStageE_P.pak` | `720dd7d85141754549f9f110543ce4d5166a3511060febd97d688bd5043c0b01` |
| `EndlessRiftStageE_P.ucas` | `f6edb770a1f9d9bf091d6c0b65c37b8803151d1b2d5b9670be1bad03da48111a` |
| `EndlessRiftStageE_P.utoc` | `127c3a575494de229223d5c45de243993fbd21323ec01e1b074526d8ae407fe0` |

源码 `ModActor.cs` 的 SHA-256 为 `c215d7d82c873c252b422ac7e1e6c6d91ed7f5181b344b12b7f8a5e4e1328632`。完整清单见 `evidence/STAGE-E060-EVIDENCE-SHA256.txt`。

完整发布目录另打成 `takeover/release/EndlessRiftStageE-0.6.0.zip`，SHA-256 `bd281324a8d9e83992fb3df1a06dad2dd70e60239f6612573ea1713b14d8dedf`。

### 收尾状态

成功运行的最后游戏进程 `Dungeons-WinGDK-Shipping`（PID 47868 / launcher 68504）由 `CloseMainWindow` 正常关闭于 2026-12-20 01:01:56 +08:00；随后 `Get-Process` 无 Dungeons 进程；StageE 0.6.0 与 Stage-A 的 Verify 均通过。未留下游戏窗口。

收尾后又在**不启动游戏**的前提下跑了完整安装器往返（日志 `evidence/stageE060-rollback-roundtrip.log`）：卸载 StageE → 安装并 Verify StageD 0.5.1 → 卸载 StageD → 重装并 Verify StageE 0.6.0 → Verify 既有 Stage-A。全部 exit 0；最终 `~mods` 仅 BlueprintLoader、EndlessRift（Stage-A）、EndlessRiftStageE（0.6.0）。这证明上轮可玩基线的安装器仍能实际回滚，不是只保留目录。

## 三、实现结构

源码入口：`takeover/probes/EndlessRiftStageE/ModActor.cs`。

| 组成 | 类 / 函数（均为本模组原创命名） | 职责 |
|---|---|---|
| 层表 | `FloorId/FloorName/FloorKind/FloorEnemyCount/FloorOfferGroup` | 六行显式原创模板；在 C# 中静态编码，未读取外部游戏配置。R0 无战斗、R1=2、R3=3、R5=3（合计 8）；R2 提供 group0、R4 提供 group1 |
| 运行态 | `state/floorIndex/completed/waveSize/spawnedCount/aliveCount/waveKilled/activeBoonCount/boonPickedText` | 进入 `Entry/SpawnRequest/Fighting/Advance/Offering` 等状态；结束后进入 `Completed/Failed/Interrupted`，同一关卡实例不可重开 |
| 原生生成 | `RiftSpawnTicket : UActorSpawnResponseObjectDelegates`；`BeginCombat`；`HandleConstructed/HandleSpawned/HandleFailedSpawn` | 继续使用 StageC/D 已实机验证的 `RequestSpawnActorBP`、`Instigator=null`、每票独立回调、`DeprecatedActorSetup(actor, SW.Mob.Zombie)`；每层一个 battle 组，同 tick 发起全部请求 |
| 结束判定 | `ReceiveTick` 的 `Fighting` 分支、`MarkDefeated`、`CompleteFloorIfEmpty` | 仍仅对 `members` 中本模组 ticket 的回调 actor 判 `IsValid / WorldState / health`；清层后 1.5 s 进下一层，R5 清完结算 |
| 祝福 | `RiftBoonEffect : UGameplayEffect`、`RiftBoonEffectTier2 : UGameplayEffect`、`ApplyBoon`、`ClearActiveBoons` | 模组自定义两个空白 GE 类；每道补给门用独立类，避免同类叠加语义不确定。运行时构造 GE、`MakeSpecHandle`、`SetDuration(600s)`、`BP_ApplyGameplayEffectSpecToSelf` 得句柄；记录 `boonEffects[]/boonHandles[]`；`RemoveActiveGameplayEffect` 精确移除，再用 `RemoveActiveGameplayEffectBySourceEffect` 对本模组两个类兜底；不写游戏 GE 资产/CDO、背包、任务或货币 |
| 三选一 | `RiftChoiceMenu : ModMenu`、`BeginSupply`、`ChooseOffered` | 用 SDK 示例路线 `GameUI.Open(this, GameLayers.InGameMenu, ClassOf<RiftChoiceMenu>())` 打开真实 UI 层菜单；用 `Ui.Column/Text/Button/Panel/Center` 构造 3 张卡片；按钮经 `OnClicked` 调用和 F6/F7/F8 同一个 `ChooseOffered`；`GameUI.Close` 关闭 |
| 输入 | `EnsureChoiceKeys/StopChoiceKeys`，`Input.OnKey(this,"F6"/"F7"/"F8")` | 作为模态已关闭但尚未选择的键位备选；本轮未实际用按键完成选择 |
| HUD | `StageERunHud : ScreenWidget`、`HudText` | `UnderGameUI` 顶部常驻；显示 层数/R 编号/原创层名、总击杀、生成/存活/已击败、临时祝福列表、五项属性回读和 HP、状态；状态改变/生命变化/操作节点时刷新 |
| 清理 | `CleanupOwnedActors`、`UnbindMembers`、`StopDeathListener`、`StopChoiceKeys`、`CloseChoiceMenu`、`ReceiveEndPlay` | 保留 StageD 的归属 actor teardown→IsValid→destroy；新增关闭菜单、销毁键监听和清当前祝福；死亡消息、Alive 标签、WorldState/Health、非暂停 pawn 缺失沿用既有路径 |

### 祝福表（只在本局、每个补给门一次）

| 门 | 按钮（三选一） | 属性 | 模组内倍率 | 实测 |
|---|---|---|---|---|
| R2 | 余烬·狂怒 `[F6]` | `MeleeDamageMultiplier` | `Additive +0.20` | **已实机**：`1.0 → 1.2` |
| R2 | 余烬·坚壁 `[F7]` | `ArmorMultiplier` | `Additive +0.30` | 未实机选择 |
| R2 | 余烬·疾风 `[F8]` | `MovementSpeedMultiplier` | `Additive +0.20` | **已实机**：选择后回读 `1.0 → 1.2`；随后死亡清理回 `1.0` |
| R4 | 超频·狂怒 `[F6]`（**实际施加值**；StageE 卡面误示成余烬组，StageF 修复） | `MeleeDamageMultiplier` | `Additive +0.25` | **已实机**：与上一门 `FURY` 叠加，`1.2 → 1.45`；以 Toast/HUD 的 FURY-II 回读为准 |
| R4 | 超频·迅击 `[F7]` | `MeleeAttackSpeed` | `Additive +0.15` | 未实机选择 |
| R4 | 超频·回春 `[F8]` | `PassiveHealingPercentage` | `Additive +0.05` | 未实机选择 |

这些数值是原创原型数值，不是一代 Tower 或 MCD2 官方数值。回读是 GAS 属性读数与真实战斗使用该属性的证据，**不是**对伤害/DPS/减伤的受控 A/B 数值测量。本轮没有把“护甲 +0.30 就减伤 30%”之类写成已验证。

## 四、局内祝福的前置实验：一个真实的修正

StageD 之后的 `RiftBlessingProbe` 只是离线编译产物，本轮第一次部署运行并发现了重要问题：

1. **0.1.0（MultiplyAdditive 路线）**  
   选「狂怒（伤害 +20%）」后 HUD 回读 `DMG 0.2`（基线 `1.0`），不是预期 1.2；未选时清空/到期后回读 1.0。  
   选「疾风（移速 +20%）」同样 `MOVE 0.2`（基线 1.0）。  
   证据：`evidence/20261220-blessing-probe-fury-hud-in-game.png`、`...-fury-hud-zoom.png`、`...-fleet-hud.png`、`...-fleet-hud-zoom.png`、`...-baseline-after-clear-v2.png`。  
   结论限定：**在这条运行时 SpawnObject 空 GE + Modifiers 的构造里**，`ModifierOp=MultiplyAdditive`、`Magnitude=0.2` 的结果不是 1.2；不能把这套探针直接当产品祝福。是否是该属性/运行时 GE 聚合的特殊行为未继续归因，不推广成整个游戏所有 MultiplyAdditive 的规则。
2. **0.1.1（Additive 路线）**  
   只把 `OpFor` 改为 `EGameplayModOp.Additive` 并升版本重编译/部署。选狂怒后回读 `DMG 1.2`，其他读数不变。  
   证据：`evidence/20261220-blessing-probe-011-fury-hud.png`、`...-fury-hud-zoom.png`、`evidence/blessing-probe-011-build.log`。
3. StageE 据此把所有祝福改为 `Additive`；本轮又在真实局内分别验证 `DMG 1.0→1.2→1.45` 与 `MOVE 1.0→1.2`，结算/死亡后回读归基线。

## 五、整局验证：成功运行（连续自动操作）

为避免模型思考间隔让角色在补给后站着挨打，整局由**一个连续 CUA 程序**驱动：打开 Mods→StageE 详情→开始→返回游戏；然后以固定的八个方向围绕角色做短挥砍（移动+按住左键约0.25s）、约每1.6s按一次键盘药水 **E**；在战斗间隙只用截图像素分类判断三选一菜单是否出现，出现即停止攻击并用鼠标选第一张卡（R2 显示余烬·狂怒；R4 当时误显示余烬组，首项实际施加 FURY-II，见顶部更正）。这是对游戏原生输入的自动操作，**没有脚本伤害、清场、改游戏内存或写背包**。

像素分类器（`tools`下的临时 `ui_probe.py`）仅用于自动化时机判断，不是验收证据；在 R5 终局深蓝色背景上曾误报一次 `modal`，但当时 HUD 已是 `VICTORY`，程序随后只截屏并结束，没有误选第三道祝福。

| 阶段 | 时间（2026-12-20） | 截图 | 画面实际内容 |
|---|---:|---|---|
| R1 | 01:00:37 | `evidence/20261220-stageE060-run-a4-01-r1-fighting.png` | `FLOOR 2/6 R1 COMBAT - 斜风栈道`；`TOTAL KILLS 0/8`，`SPAWNED 2 ALIVE 2 DEFEATED 0`，`STATUS: FIGHTING`；无祝福，回读基线 `DMG 1.0 ASPD 1.0 MOVE 1.0 ... HP 100.0` |
| R2 打开 | 01:00:43 | `...-run-a4-02-r2-supply-open.png` | 击杀 Toast：`slot1/2 killed … total kills1/8`、`slot2/2 killed … total kills2/8`、`R1 cleared (2/2,total2/8) - next floor in1.5s`；HUD `FLOOR 3/6 R2 SUPPLY - 拾光驿`、`TOTAL KILLS 2/8`、`STATUS: CHOICE OPEN`；屏幕中央出现「无尽裂隙 · 补给抉择」三张卡 |
| 选第一项 | 01:00:44 | `...-run-a4-03-fury1-picked.png` | Toast `APPLIED FURY / MeleeDamageMultiplier +0.2 Additive; run-only`、`CHOSE FURY via menu - R2 supply cleared; next floor soon`；HUD `BOONS: FURY`、回读 `DMG 1.2`、其余 1.0/HP100，`STATUS: FLOOR CLEARED - next floor in 1.2s` |
| R3 完成 | 01:00:50 | `...-run-a4-04-r4-supply-open-fury1.png` | Toast：`R3 ALL 3 enemies spawned and set up - FIGHTING`，随后 `slot1/3 killed … total3/8`、`slot2/3 …4/8`、`slot3/3 …5/8`、`R3 cleared (3/3,total5/8)`；HUD `FLOOR 5/6 R4 SUPPLY - 逆潮铸台`、`TOTAL KILLS 5/8`、`BOONS: FURY`、回读 `DMG 1.2`、`HP 83.029297`、`STATUS: CHOICE OPEN`；第二张补给三选一界面可见 |
| 选第二项 | 01:00:51 | `...-run-a4-05-fury2-picked.png` | Toast `APPLIED FURY-II / MeleeDamageMultiplier +0.25 Additive; run-only`、`CHOSE FURY-II via menu - R4 supply cleared; next floor soon`；HUD `BOONS: FURY + FURY-II`、回读 **`DMG 1.45`**、`HP 83.029297`、其余基线，`STATUS: FLOOR CLEARED` |
| R5 通关 | 01:00:58 | `...-auto4-r5-fighting.png`（内容已是 VICTORY） | Toast：`R5 ALL 3 enemies spawned and set up - FIGHTING` → `slot2/3 killed … total6/8` → `slot3/3 …7/8` → `slot1/3 …8/8` → `VICTORY - 6 floors, 8 native Zombies cleared; total kills 8/8; run-only boons removed; NO item rewards; button locked`；HUD `FLOOR 6/6 R5 BOSS-PROTOTYPE - 裂隙之核`、`TOTAL KILLS 8/8`、`SPAWNED 3 ALIVE 0 DEFEATED 3`、`BOONS: FURY + FURY-II (cleared)`、回读 `DMG 1.0 ASPD 1.0 MOVE 1.0 ARMOR 0.997508 REGEN 0.0 HP 70.665014`、`STATUS: VICTORY - 6 floors, 8 native Zombies; boons removed; NO item rewards` |
| 稍后稳定 | 01:01:02 | `...-run-a4-06-victory.png` | 仍是同一 VICTORY，无新波次；其余地图原生敌人不属于本模组，HUD 的 `ALIVE 0` 只统计本模组拥有的 3 只 R5 敌人 |
| 完成后拒绝 | 约 01:01:40 | `...-completed-button-ignored.png` | 再从 Mods→StageE 详情点「开始塔式远征」，Toast 实际为 `StageE: button ignored (state=Completed, kills=8/8)` |
| 拒绝后仍胜利 | 约 01:01:50 | `...-victory-hud-after-ignored-click.png` | 返回游戏仍 `VICTORY`、`TOTAL KILLS 8/8`、`STATUS: VICTORY...`，无新敌人，无重启 |

连续自动程序原始日志（JSON，含检测器读数与时间）：

```text
modal R1 elapsed 5647 ms (darkblue 0.613)
pick1 elapsed 7692 ms
modal R3 elapsed 5421 ms after start of that fight (darkblue 0.645)
pick2 elapsed 14894 ms from run start
event "modal" R5 elapsed 9675 ms -> false positive on dark-blue terrain; screenshot already VICTORY
total automation elapsed 24899 ms
```

这条日志说明：R1 进入补给约在开始后 5.6 s，R3 用时约 5.4 s；第二门选择后约 9.7 s 已到 VICTORY。所有状态判断最终以截图可读文字为准，不以像素分类器为逻辑证据。

## 六、死亡中断 + 已选祝福清理（另一局）

第二次完整流程中从 R2 鼠标选择「余烬·疾风」并进入 R3：

- 选择后截图 `evidence/20261220-stageE060-r2-fleet-picked.png`：Toast `APPLIED FLEET / MovementSpeedMultiplier +0.2 Additive; run-only`、`CHOSE FLEET via menu`；HUD 回读 `MOVE 1.2`、`BOONS: FLEET`。
- 进入 R3 后截图 `evidence/20261220-stageE060-r3-spawn3-fleet.png`：`FLOOR 4/6 R3 COMBAT - 锈钟回廊`、`TOTAL KILLS 2/8 SPAWNED 3 ALIVE 3 DEFEATED 0`、`BOONS: FLEET`、回读 `MOVE 1.2`。
- 被原生 Zombie 击倒后截图 `evidence/20261220-stageE060-r3-after-melee.png`（放大：`...-r3-death-interrupt-zoom.png`）：  
  `BOONS: FLEET`（记录本局选过）、回读已回到 **`MOVE 1.0`**（以及 `DMG 1.0 ... HP 0.0`）；  
  `STATUS: INTERRUPTED - player-died-game-message / owned-cleanup-issued=3`；Toast `run-only boons cleared (player-died-game-message); attribute effects removed` 与 `INTERRUPTED... owned cleanup issued=3`。
- 复活后截图 `evidence/20261220-stageE060-r3-after-respawn-no-residual.png`：满血、现场无本模组 Zombie，HUD 持续 `INTERRUPTED`，属性回读为基线。

这个死亡场景同时覆盖了“中断后不再请求/不重启”和“本局两个清理面”：既有 StageD 的归属 actor 清场，也有本版新增的活动 GE 句柄清理。

## 七、验收矩阵（截至 2026-12-20 01:02）

| 项目 | 状态 | 证据 / 边界 |
|---|---|---|
| Mods 列表标题、详情、按钮、版本 | **实机通过** | `evidence/20261220-stageE060-mods-detail.png`；Version 0.6.0，标题「无限裂隙 · 塔式远征原型」；开始按钮「开始塔式远征」 |
| R0→R5 推进与 HUD 楼层类型 | **实机通过** | 成功局 HUD 实际出现 `FLOOR 2/6 R1 COMBAT`、`3/6 R2 SUPPLY`、`5/6 R4 SUPPLY`、`6/6 R5 BOSS-PROTOTYPE`；R0 仅在启动 Toast/状态中出现（`in-memory armed run consumed - R0 ENTRY...`），未单独截到 R0 1.5s 的 HUD 帧 |
| R1 =2 只原生 Zombie 与真实击杀 | **实机通过** | 成功局 01:00:37 HUD及 01:00:43 Toast 2/2、total 2/8 |
| R3 =3 只原生 Zombie 与真实击杀 | **实机通过** | 成功局 01:00:50 Toast 1/3、2/3、3/3，total 3/8→5/8；失败局另有 3 只同屏及清理，但那次未击杀 |
| R5 =3 只（首领压力占位）与通关 | **实机通过** | 01:00:58 Toast 3 只均生成、逐个 total6/8→7/8→8/8、VICTORY；HUD `SPAWNED3 ALIVE0 DEFEATED3` |
| 三选一菜单可见、可点击选择、选择后关闭 | **实机通过（R4 卡面文案有误，见顶部更正）** | R2、R4 全屏截图；R2选第一张、R4选第一张；首轮尝试中第三张「疾风」也可点选；R4 卡面标签未随门更新（StageF 已修）；未把 Esc 关闭菜单、F6/F7/F8 备选路径当通过 |
| 真 GAS 临时属性（Additive）及跨层保留 | **部分属性实机通过** | DMG 1.0→1.2→1.45；MOVE 1.0→1.2；R3 战斗期 Blessing 保留（成功局）；其余 4 个可选属性与按键备选仅编译，没有实际选中 |
| 胜利后清除效果 + 回读归基线 | **实机通过** | 01:00:58 HUD `BOONS: FURY + FURY-II (cleared)`，DMG/ASPD/MOVE/ARMOR/REGEN 回基线；HP 保持70.665014 |
| 死亡消息中断 + 清活动 GE + 清理3只归属敌人 | **实机通过** | 第五节死亡场景：HP0/readback MOVE1.0；owned-cleanup-issued=3；复活无残留/无二次击倒 |
| Completed 后按钮拒绝、不重开 | **实机通过** | `...-completed-button-ignored.png` Toast；`...-victory-hud-after-ignored-click.png` HUD仍VICTORY |
| 超时/native spawn failure 的 Fail 分支 | 未触发 | 代码继承 StageD 的 Fail/清理模式并清祝福，但本轮所有8只全部正常生成；不能写“已实机通过” |
| 600秒到期自动清 | 未在本版观察到 | 成功局约24.9秒结束并显式清；初版探针 HasDuration 60s 到期曾清过一次，但不等于 StageE 600s 路径已测 |
| F6/F7/F8 备选选择 | 未触发 | 仅注册并编译；实际两次选择均由鼠标点击卡片完成 |
| Esc 关闭模态再继续选择 | 未测 | 本轮没有走此操作路径 |
| OnDisabled / 换关/退出时清理 | 未测 | `ReceiveEndPlay` 和 `OnDisabled` 写有清理；无法关闭离线运行的验证边界仍未获得直接证据 |
| 实际 Boss 实体、真实商人/库存、奖励、换场景、多人、永久进度 | **未实现/未验证** | 仍为单场景六逻辑层、8只原生Zombie、临时祝福；不能称完整肉鸽/原版Tower |

## 八、数据/持久化边界

- 源码没有主动 `SaveGameToSlot`/`LoadGameFromSlot`、`ModSave`、`ModSettings.Get/Set`、库存、任务、货币或永久奖励调用；HUD/Toast 只读运行态。
- NeoRune 自动注入的 Mark/Trail 诊断辅助仍出现在编译清单（`SaveGameToSlot` 等符号来自 SDK，不是本模组的游戏存档写入）。先前 StageD 已验证这些辅助会在自己的 `NeoRune_<Mod>_Trail.sav` 尝试写入；WinGDK 存储下未读到日志。本报告不据此宣称“全系统绝对零写盘”，只宣称**没有本模组显式游戏进度/背包写入**。
- 所有祝福是运行时 `SpawnObject` 的空 GE 类实例，持续时间 600 秒，显式移除/中断后释放引用；模组自带两个空白 GE UAsset，不修改任何游戏 GE 或英雄资产。
- 既有 Stage-A 动态入口未改，Verify 通过。StageE 未覆盖原 StageD 发布目录。

## 九、接下来最值得做的增量

1. **真实 Boss/敌人多样性**：先在独立小探针验证可用原生 tag（如 MCD2 自己的 Ember 数据/Quest 的敌人池），再替换 R5 的 3×Zombie 占位；不把一代 Boss 名/hash 搬到 MCD2。在此之前 HUD 保持 `BOSS-PROTOTYPE`。
2. **资源/装备奖励的事务边界**：当前明确不写真实库存。如果要做真实奖励，需要另立 rollback/事务评审、测试存档与失败恢复；近期可先做“本局金币/材料”的纯内存统计和结算页，不改游戏余额。
3. **难度成长**：可用原生敌人 tag 更强/更多、修改生成数量或给归属敌人加受控 GE；不能把一代 `floorDifficultyIncrease` 的 -1…-5 当 MCD2 数值。任何敌人数值改动必须先证明可清理、可回滚。
4. **长程稳定性**：补 OnDisabled、提前离层/切图、600s到期、生成失败/超时分支的专项实机；当前成功局只覆盖正常通关 + 死亡中断。
5. **模板数据外置/种子**：目前六层表是源码内静态原创表；若要“同 seed 同结果/轮换”，可做我们自己的研究 JSON/数据对象（带 templateId/version/seed），绝不读/改游戏原生存档。外置 JSON 只影响我们自己，仍需重新编译或加载器读取。

## 十、研究交付索引

- 一代 Tower 相关源码/数据逐项核查与本轮架构图：`takeover/TOWER-SYSTEM-RESEARCH.md`
- MCD-PE Tower 逐行证据审计：`takeover/research/mcd-pe-tower-audit.md`
- Tower Guides 数据验证与原创层表：`takeover/research/tower-guides-audit.md`、`takeover/research/derived/tower-guides-stats.json`
- 另外四仓与原版源码声明边界：`takeover/research/other-repos-audit.md`
- 六仓之外的公开检索（含 1.15/1.17 配置样例）：`takeover/research/public-tower-search.md`
- 六章可复制证据清单：`takeover/evidence/STAGE-E060-EVIDENCE-SHA256.txt`
