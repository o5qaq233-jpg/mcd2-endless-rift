# 「无限裂隙 · 两章远征原型」StageF 0.7.0 实机验收报告

日期：2026-12-20（Asia/Shanghai）  
对象：Minecraft Dungeons II v1.2.2.0（`Dungeons-WinGDK-Shipping.exe`）  
当前发布：`takeover/release/EndlessRiftStageF-0.7.0/`（final 修正版）  
部署状态：BlueprintLoader + Stage-A + **EndlessRiftStageF 0.7.0**；游戏已正常关闭，无 Dungeons 进程；StageF Verify 与 Stage-A Verify 通过。  
一句话结论：**StageF 已在真实游戏内完成“第一章 8 只 → 首领压力占位/首领赐福 → 岔口抉择 → 继续第二章 18 只（含多波）→ 26/26 COMPLETED”的连续实机一局；并在同一最终版上实机通过 R7 撤离（8/26、内存 +5 印记）、Completed 后同实例新开一局、Interrupted 后同实例新开一局。** 仍是单场景原创原型：Boss 是 3 只原生 Zombie 占位，奖励/印记仅内存模拟，不是正式 P1/P2、不是真实 Tower 复刻。

---

## 1. 相对 StageE 的增量

StageE 0.6.0（已保留回滚、现已卸载）验证了六层/8只/两次三选一/属性真叠加/通关清除/死亡清理。StageF 在同一已验证战斗内核上增加：

- **14 行原创层表、两章 10 个编号层/11 波/26 只原生 Zombie**：第一章 8 只，R5 后首领压力占位结算，R7 继续或撤离；第二章 18 只，其中 R9/R11/R12 各 2 波×2、R13 为 2 波×3。
- **多波层**：清完一波若还有下一波，旧波 tickets 全部 Unbind、1.5s 后以同层下一波号重建 requests，HUD `WAVE w/W`。已实机通过 R9（2×2）、R11（2×2）、R12（2×2）、R13（2×3）。
- **4 个真实三选一补给门**：R2/R4/R6/R10，4 个独立运行时 GE 子类，共 12 个祝福定义（4×3）。最终实机一局每次都选首项，均为近战伤害倍率，走同一属性但四个独立 GE 类以验证叠层：`1.0 → 1.2 → 1.45 → 1.80 → 2.10`。
- **首领后分支**：R7 的真实两按钮 `RiftDecisionMenu`：「继续深入 · 进入第 2 章」→ R8→R9...；「带着模拟收据撤离」→ `ExtractRun` 立即 `RESULT: EXTRACTED`，停止生成、保留已封存模拟收据、清理祝福。
- **纯内存模拟收据**：R5 清完 `sealedBosses=1, sealedMarks=5`；R13 清完 `2,15`；R7 撤离保持 `1,5`；HUD 打印 `RECEIPT(memory only; NOT saved/credited)` 与 `unsealed` 范围。没有真实物品、货币、存档或发奖接口。
- **同实例再开一局（F1d）**：仅终态且本地英雄存活时，点开始按钮清空本局所有内存态、tickets、已生成敌人的归属、活动 GE、菜单与监听，下一 tick 重新开始。最终版在 Completed 后实际开新局并完成撤离；Interrupted 后也在修 UI 前的同逻辑构建上成功重开过。
- **UI 可读性修正**：StageF final 把菜单拆为 5 个独立硬编码 `ModMenu` 类，修复了 StageE 遗留的卡面文案不随门更新问题（见 §4）。

### 1.1 层表（实现值）与计划数字校正

| 层 | 名称 | 类型 | 波 × 每波 | 本层击杀 | 累计 |
|---|---|---|---:|---:|---:|
| R0 | 余烬门厅 | Entry（1.5s） | — | 0 | 0 |
| R1 | 斜风栈道 | Combat | 1×2 | 2 | 2 |
| R2 | 拾光驿 | Supply I（gate0） | — | 0 | 2 |
| R3 | 锈钟回廊 | Combat | 1×3 | 3 | 5 |
| R4 | 逆潮铸台 | Supply II（gate1） | — | 0 | 5 |
| R5 | 裂隙之核 | BOSS-PROTOTYPE / gate2 前压力 | 1×3 | 3 | 8 |
| R6 | 首领赐福 | BossReward（gate2） | — | 0 | 8 |
| R7 | 岔口抉择 | Decision | — | 0 | 8 |
| R8 | 灰烬前庭 | Entry（1.5s） | — | 0 | 8 |
| R9 | 回响栈道 | Combat（两波） | 2×2 | 4 | 12 |
| R10 | 静默工坊 | Supply III（gate3） | — | 0 | 12 |
| R11 | 深井钟楼 | Combat（两波） | 2×2 | 4 | 16 |
| R12 | 断誓高台 | Combat（两波） | 2×2 | 4 | 20 |
| R13 | 终末之核 | BOSS-PROTOTYPE / 结算 | 2×3 | 6 | 26 |

> **对 `research/stageF-plan-gap.md` 的更正**：该研究报告 §3.2 的层表把 R9/R11/R12/R13 全写成 `2×3`，但同表总计写 26、第二章 18，二者不一致。按“第一章8+第二章18=26”以及任务口径，实现采用 R9/R11/R12 = 2波×2（各4只），R13 = 2波×3（6只）：4+4+4+6=18。本报告及 README 的层表以实际实现为准；研究文档保留原文并在此说明。

## 2. 实现与构建

- 源码目录：`takeover/probes/EndlessRiftStageF/`，主文件 `ModActor.cs`（1679 行，约 67.3 KiB，单文件加 csproj）。构建：NeoRuneExtended SDK 1.2.0、.NET10 `dotnet build -c Release`；最终日志 `evidence/stageF070-build-final.log`：**0 errors / 72 warnings**（SDK 生成代码的可空性/委托警告为主）。
- 状态机：`Waiting → Spawning → Combat → Advance → Offering → (下一层 Combat / Completed / Extracted / Failed / Interrupted)`；`Kind Entry/Combat/Supply/BossReward/Decision` 对应的状态在 `EnterFloor`/`CompleteFloorIfEmpty`/`BeginChoice`/`ChooseOffered`/`AdvanceAfterChoice` 等分支。R0/R8 是 1.5s 的节点；每波/每层切换延迟沿用 StageD/E 1.5s；多波由 `waveIndex`、`FloorWaves`、`advanceToNextWave` 控制。
- 战斗仍走已实机验证的内核：`RequestSpawnActorBP`（`Instigator=null`）→ `OnPostConstruct`/`DeprecatedActorSetup` → `OnPostSpawn`；每只一个 `RiftSpawnTicket` 并回调自绑定；清场按 actor-invalid/计数判定；归属 `ownedActors`，结束时 `DeprecatedActorTeardown`→`K2_DestroyActor`；死亡监听 `GameChannels.UIPlayerDied`。
- 祝福 GE：`RiftBoonEffect`、`RiftBoonEffectTier2`、`RiftBoonEffectBoss`、`RiftBoonEffectTier3` 四个独立 `UGameplayEffect` 子类；`UGameplayStatics.SpawnObject` 运行时生成；`HasDuration`、`BoonDurationSeconds=600`、`Additive`、`ScalableFloat`；`MakeSpecHandle → SetDuration → BP_ApplyGameplayEffectSpecToSelf`；保存 `FActiveGameplayEffectHandle`；清理由 `RemoveActiveGameplayEffect` 精确移除 + `RemoveActiveGameplayEffectBySourceEffect` 兜底。不使用 `SetNumericAttributeBase`，不改游戏资产/原生英雄/库存。
- 祝福/菜单类：`RiftGateZeroMenu`、`RiftGateOneMenu`、`RiftBossRewardMenu`、`RiftGateThreeMenu`、`RiftDecisionMenu`（全部 `ModMenu`，无 static 输入）；每门三卡与数值、两按钮决策均为独立类里的硬编码文本；`Owner` 在 `GameUI.Open` 后、用户可点击前赋值；回调与 F6–F8 都统一走 `ChooseOffered(index,"menu")`。
- 模拟收据：只是 `ModActor` 的 `sealedBosses/sealedMarks` 字段与 HUD/Toast 字符串；`NOT saved/credited`；没有 `ModSave`、`SaveGameToSlot`、`InventoryManagerComponent`、`SpawnAndAddItem`、`SpawnAndEquipItem`、`K2_GiveAbility` 等显式调用（见 `evidence/stageF070-static-checks.txt`）。注意：NeoRune SDK 清单里自带的 `SaveGameToSlot` 等字样属于其 Mark/Trail/模板；本模组未调用它们。
- 发布：`takeover/release/EndlessRiftStageF-0.7.0/` 中为最终三件套 payload、`Install.ps1`、`SHA256SUMS.txt`、README、`metadata/`（含 csproj/NeoRune 清单/ModActor.cs 与 `unpacked/` 19 个解包资源）；另打包 `takeover/release/EndlessRiftStageF-0.7.0.zip`（32 个条目含目录，221,415 bytes，SHA-256 `ed9040dc079b72b255f1138e6f50636b4255ed499d8488be0c12b19ed10dbe1a`）。安装器只管理 `~mods\EndlessRiftStageF` 与其 `EndlessRiftStageF.receipt.json`，不动其他模组；`Install/Verify/Uninstall` 均实际跑过。
- **最终 payload SHA-256**（与 `SHA256SUMS.txt` 一致）：
  - `EndlessRiftStageF_P.pak` `770d8f13b67f70d9f18bdf87a92c797c66e224c5a51c9d74b647c3b14ebf2d6d`
  - `EndlessRiftStageF_P.ucas` `cf68e543657d041cc1b93046b22cbdd882168451d117c8c8468fd1434388050d`
  - `EndlessRiftStageF_P.utoc` `8c24900db27d8867b9d98246c68b29ef52dcf2277d2fc63429322e27359cfe08`
- 解包 `retoc unpack` 得 19 资源，包含 5 个菜单 uasset、4 个 GE 类、`ModActor`、`StageFRunHud`、`RiftSpawnTicket` 等；`evidence/stageF070-unpack.log`。字符串检查确认「首领赐福」「回响补给 III」「岔口抉择」「超频·狂怒」「裂隙·狂怒」等已进最终 utoc：`evidence/stageF070-ui-string-check.txt`。

## 3. 最终实机验收（final 修正版）

**测试环境**：Windows，窗口 962×572，离线测试英雄存档（开场在营地，Esc→系统→Mods→点 StageF 右侧齿轮→「开始两章远征」→Esc×3 返回）。全程用 CUA 窗口定向鼠标/键盘：左键短挥砍、E 喝药；没有系统级输入注入、没有脚本伤害/改内存/清场/写背包。CUA 自动化用 `takeover/tmp/ui_probe.py` 的**灰色按钮带**特征（x400..580, y298..330 约 69% 近灰像素）判断三选一/二选一菜单，避免旧暗蓝阈值把深色地形误判为模态；最终以截图里的 HUD/Toast 文字验收。

### 3.1 继续分支：单局 26/26 COMPLETED

最终版启动：`evidence/stageF070-launch-acceptance.txt`（02:09:29 启动），加载后同一连续自动程序打完整局（中间在 R7 决策按钮坐标试错时停留 38 秒，仍安全因为当时无敌人）。

| 阶段 / 时间（文件 mtime） | 实机结果 | 主要证据 |
|---|---|---|
| 02:10:42 开始 R0/R1 | 进入第一关，HUD 初始；R1 2 只原生 Zombie 生成并被杀（模组 Toast/击杀到 2/26） | `stageF070-final-02-r1-start.png`、`-03-r2-modal.png` |
| R2 拾光驿三选一 → 点首项 | 菜单正确显示「补给抉择 I」三张余烬卡；Toast `APPLIED FURY / MeleeDamageMultiplier +0.2 Additive; run-only`、`CHOSE FURY via menu - R2 gate cleared`；HUD `BOONS: FURY`、**`DMG 1.2`**、其余初始，`FLOOR 2/5 R2 SUPPLY`、总2/26 | `-03-r2-modal.png`、`-04-fury1-picked.png`、`STAGE-F070-MENU-EVIDENCE-BOARD.png`、`STAGE-F070-HUD-PROGRESSION-BOARD.png` |
| R3 锈钟回廊 → R4 | 3 只清完总5/26；HUD `FLOOR 4/5 R4 SUPPLY`、`BOONS: FURY`、HP 约88 | `-05-r4-modal.png`（02:10:53） |
| R4 补给 II → 点首项 | 菜单**正确显示「补给抉择 II」超频**三卡 +0.25/+0.15/+0.05；Toast `APPLIED FURY-II / MeleeDamageMultiplier +0.25 Additive; run-only`、`CHOSE FURY-II via menu`；HUD `BOONS: FURY + FURY-II`、**`DMG 1.45`**、总5/26 | `-05-r4-modal.png`、`-06-fury2-picked.png`（02:10:55）、menu/HUD 板 |
| R5 裂隙之核（`BOSS-PROTOTYPE`，3只）→ R6 | Toast `BOSS 1 sealed (MEMORY ONLY, not saved/credited) - simulated marks +5, no items`；HUD `CH1/2 R6 BOSS-REWARD`、总 **8/26**、`BOONS: FURY + FURY-II`、`DMG 1.45`、`RECEIPT ... sealed bosses 1, marks 5 | unsealed: progress after first boss (lost on interrupt)` | `-07-r6-bossreward-modal.png`、`-06-fury2-picked.png`、HUD 板 |
| R6 首领赐福三选一 → 点首项 | 菜单**正确显示「首领赐福」裂隙**三卡 +0.35伤害/+0.25移速/+0.40护甲；Toast `APPLIED RIFT-FURY / MeleeDamageMultiplier +0.35 Additive; run-only`、`CHOSE RIFT-FURY via menu - R6 gate cleared`；HUD `BOONS: FURY + FURY-II + RIFT-FURY`、**`DMG 1.80`**、总8/26、收据1/5 | `-07-r6-bossreward-modal.png`、`-08-riftfury-picked.png`（02:11:02）、menu/HUD 板 |
| R6→R7 岔口抉择 | 约763ms 后出现**正确二按钮**菜单：「继续深入 · 进入第 2 章 [F6]」「带着模拟收据撤离 [F7]」；R7 状态、无敌人生成 | `-09-decision-modal.png`（02:11:03）、menu 板 |
| 点继续（初点 y302 未命中，改 y307 + Enter） | 约02:11:41 模态关闭，Toast `CHOSE CONTINUE via menu - descending into Chapter 2; unsealed progress remains at risk`；HUD 随即 `CH1/2 R7 DECISION`，下一 tick 进 R8→R9→R10 | `-10-...`、`-13-decision-continue-selected.png`（02:11:41）、HUD 板 |
| 第二章 R9（2波×2）→ R10 | 02:11:58 到 R10 补给，HUD `CH2/2 FLOOR 2/5 R10 SUPPLY - 静默工坊`、总 **12/26**、仍 `DMG1.8`、4项状态正常，收据仍1/5、unsealed 为“保留到首个 Boss 后”；Toast `StageF: R9 cleared (2/2, total 12/26) - next floor in 1.5s`、`StageF: R10 SUPPLY - choose one of three temporary boons` | `-14-r10-echo-modal.png`（02:11:58）、`-15-echofury-picked.png` 左侧 Toast、HUD 板 |
| R10 回响补给 III → 点首项 | 菜单**正确显示「回响补给 III」回响**三卡 +0.30/+0.20/+0.06；Toast 原文 `StageF: APPLIED ECHO-FURY / MeleeDamageMultiplier +0.3 Additive; run-only`、`CHOSE ECHO-FURY via menu - R10 gate cleared; next node soon`；HUD `BOONS: FURY + FURY-II + RIFT-FURY + ECHO-FURY`、**`DMG 2.10`**、总12/26、HP约88 | `-14-r10-echo-modal.png`、`-15-echofury-picked.png`（02:12:00；`-15-toast-zoom.png`）、menu/HUD 板 |
| R11（2波×2） | 第一波2只、第二波2只全部计入；约02:14–02:15 推进（长循环截图 long-0 等显示至 R12）；02:15:29 HUD 为 `CH2/2 FLOOR 4/5 R12 COMBAT`、总 **17/26**、`WAVE 1/2 SPAWNED2 ALIVE1 DEFEATED1`、`DMG 2.1`、四祝福仍在、sealed1/marks5 | `stageF070-final-18-long-5.png`、`STAGE-F070-COMPLETION-MILESTONES.png` |
| R12（2波×2）→ R13 | long-5/long-6 显示 R12 战至 17/26；随后进入 `FLOOR 5/5 R13 BOSS-PROTOTYPE - 终末之核`；02:15:59 `R13 WAVE 2/2`（第一波3只已清后，待发第二波）总 **23/26**、`SPAWNED3 ALIVE0 DEFEATED3`、`STATUS: WAVE CLEARED - next wave in 1.5s`、四祝福仍在、`DMG 2.1`、HP 58.104671 | `-long-5`、`-long-7`（02:15:59）、milestones 板 |
| R13 第二波 3 只清完 → 结算 | **02:16:14** 截到 `CH 2/2 FLOOR 5/5 R13 BOSS-PROTOTYPE`、`TOTAL KILLS 26/26`、`WAVE 2/2 SPAWNED3 ALIVE0 DEFEATED3`、`BOONS: FURY + FURY-II + RIFT-FURY + ECHO-FURY (cleared)`、`READBACK DMG 1.0 ASPD 1.0 MOVE 0.0 ARMOR 0.997508 REGEN 0.0 HP 40.149521`、`RECEIPT(memory only; NOT saved/credited): sealed bosses 2, marks 15 | unsealed: none`、**`RESULT: COMPLETED - CH 2/2, bosses 2/2, kills 26/26, time 5:24`**、`STATUS: COMPLETED - two chapters, 26 native Zombies; boons removed; simulated receipt only` | **`stageF070-final-18-long-8.png`**（更早的 `-long-7` 23/26；之后 `-long-9..19`、`-final-17-result.png`、`-final-19-long-last.png` 仍 COMPLETED，HP/时间不变）；总览 `STAGE-F070-ACCEPTANCE-BOARD.png` |

补充说明：

- 战斗是连续自动攻击/喝药，耗时受角色走位、自动瞄准命中率影响；HUD 的 `time 5:24` 是游戏内展示值（包含菜单停顿/自动化操作延迟），不是纯战斗秒数，也不代表真人难度/时长平衡。
- 通关截图里 `MOVE 0.0` 不是本局选了移速：本局四次都选首项原生伤害；`MOVE` 在 R4 后读数为 1.0，战斗/受击期间也会读到 0.0，撤离后的干净截图读回 `MOVE 1.0`。因此**不把 `MOVE 0.0` 当作祝福残留，也不宣称已逐项验证 MOVE 基线与所有六属性完全回到初始**；可明确确认的是 `DMG 2.1→1.0`、`BOONS ... (cleared)`、`ASPD1.0`、`ARMOR0.997508`、`REGEN0.0`。清 GE 的代码路径与撤离后 `MOVE1.0` 读回支持祝福已清。此点如实记录为未完全解释的瞬态。
- 02:16:14 之后自动程序仍继续挥砍了约三分钟寻找更多目标；终态保持不变，最终 `final-19-long-last.png` 仍 COMPLETED。这验证终态不被普通输入改写/不自动重开；未据此宣称“终态点击开始必须被拒绝”（StageF 的终态点击开始实际是重开，见 §3.2）。

### 3.2 撤离分支、同实例重开（final 修正版）

1. **Completed → 同实例新局**：最终通关（02:16:14 后终态保持）再打开 Mods→StageF→「开始两章远征」并 Esc 返回。实际 Toast（`stageF070-extract-01-newrun-after-complete-toast.png`，02:20:36）：「`previous run cleared in memory - new run armed in this level instance only`」「`in-memory armed run consumed - R0 ENTRY, opening first gate`」。随后再次从 R1→R2→R3→R4→R5→R7 走完，证明计数、祝福、收据、tickets、已生成敌人归属都从零重开；旧局 2/15 收据不残留。
2. **R7 点第二按钮撤离**：新局 R2/R4/R6 仍各点首项（`FURY`→`FURY-II`→`RIFT-FURY`），R6 后 1.55s 到 R7 二选一；02:21:07 点第二按钮（y318）+ Enter。实际截图 `stageF070-extract-06-after-click.png`：
   - `CH 1/2 R7 DECISION - 岔口抉择`
   - `TOTAL KILLS 8/26  CONTINUE OR EXTRACT - choice does not spawn enemies`
   - `BOONS: FURY + FURY-II + RIFT-FURY (cleared)`
   - `READBACK DMG 1.0 ASPD 1.0 MOVE 1.0 ARMOR 0.997508 REGEN 0.0 HP 94.014954`
   - `RECEIPT(memory only; NOT saved/credited): sealed bosses 1, marks 5 | unsealed: none`
   - **`RESULT: EXTRACTED - CH 1/2, bosses 1/2, marks +5 (memory only), time 0:30`**
   - `STATUS: EXTRACTED - left after the first boss; simulated receipt only; no item rewards`
   - Toast：`EXTRACTED - simulated receipt +5 marks (MEMORY ONLY, not saved/credited); boons removed; NO item rewards`；HUD 退出时 `TOTAL KILLS 8/26` 之后未见继续生成（02:21:07–02:21:29 关闭前无新层/新敌）。
   - 见 `STAGE-F070-ACCEPTANCE-BOARD.png` B 区、`stageF070-extract-06-after-click-zoom.png`。
3. **Interrupted → 同实例新局（修 UI 前构建的旁证）**：在修卡面 bug 之前，某次练习局 R3 被原生 Zombie 击倒，HUD `RESULT: Interrupted at 0:36 | sealed in memory: 0 marks; unsealed run progress is lost (no save)`、`STATUS: INTERRUPTED...`、祝福 cleared、HP0；回营地后再次点「开始两章远征」，实际 Toast `previous run cleared in memory - new run armed in this level instance only` / `in-memory armed run consumed - R0 ENTRY`，新局 R1 正常重新生成2只并开打（`stageF070-a2-current-after-delay.png`、`stageF070-f1d-newrun-armed.png`、`-started.png`）。该局随后因测试程序超时停手而再次被打断，未通关；它只用于证明 F1d 的 Interrupted 入口，最终验收的完成/撤离来自 final 修正版。修 UI 只改菜单类，不改 `ResetForNewRun` 逻辑；final 已在 Completed 后实测重开。
4. Game closed 02:21:29 `CloseMainWindow=True`；无残留 Dungeons 进程。之后 `EndlessRiftStageF-0.7.0 Install.ps1 -Action Verify` 与 `ER-P0-02-UE-StageA Install.ps1 -Action Verify` 通过；`~mods` 下为 `BlueprintLoader`、`EndlessRift`、`EndlessRiftStageF`。

### 3.3 过程中发现并修掉的两个真问题（诚实记录）

1. **菜单 static 状态不刷新（StageE 遗留 + StageF 初版）**
   - 现象：单菜单类 `RiftChoiceMenu` 用 `public static int PendingGroup/PendingMode`，在 `BeginChoice` 里赋值后 `GameUI.Open`。实机 R2 看起来正常（默认0）；R4 截图（StageE `...run-a4-04-r4-supply-open-fury1.png` 放大）显示的仍是「补给抉择」余烬三卡 +0.20/0.30/0.20，而不是配置中的「超频」+.25/.15/.05；StageF 初版 R6 也仍显示余烬三卡。点击首项后 **实际应用值**没有错：`ChooseOffered` 按 `FloorOfferGroup(fIndex)` 走 gate，Toast/HUD 明确 `FURY-II +0.25` / `RIFT-FURY +0.35`、`1.2→1.45→1.80`；错的是菜单卡面文案。
   - 根因处理：不把可变的 C# static 当作生成 `ModMenu` 的输入。StageF final 改成 5 个独立类（`RiftGateZeroMenu`/`RiftGateOneMenu`/`RiftBossRewardMenu`/`RiftGateThreeMenu`/`RiftDecisionMenu`），各自 Build 里硬编码标题/卡面/数值；移除 static 字段；`choiceMenu` 字段改为 `ModMenu`；`BeginChoice` 按 kind/gate `GameUI.Open` 对应类并赋 Owner。
   - 修复后实机：`STAGE-F070-MENU-EVIDENCE-BOARD.png` 四联截图显示 R2「补给抉择 I」余烬、R4「补给抉择 II」超频、R6「首领赐福」裂隙、R7「岔口抉择」两按钮；四次点击后的 Toast/HUD 数值对应一致。
   - 同步更正：`STAGE-E-REPORT.md` 顶部已注明 StageE 的 R4 卡面显示错误与真实施加值。StageE 0.6.0 历史回滚包不重打包。
2. **模态检测误报 + 自动战斗中途思考间隔**
   - 旧 `ui_probe.py` 仅用区域暗蓝占比（阈值0.55）判断模态。在 StageF R3 的深蓝码头背景上，旧判据在仍有2只 Zombie 存活时误报“modal”，导致自动程序提前停手并返回模型；模型思考期间角色被原生 Zombie 打死。后来改用灰带特征（模态按钮带约69%中性灰；实测真模态0.69、误报帧0.0、普通战斗帧0.0），最终版全部模态检测再未误报。
   - 也发生过多把“动作预算”设太短（17–25s）而在只差一只时停手，随后模型间隔内被打死的情况。最终将战斗段延长并连续执行；这是一次运行方式问题，不是战斗接口失败。`RiftBossProbe` 早期的 `no-hero-damage-observed-3.5s` 自动判定也属类似检测局限，不可当玩法失败或成功。
   - 最终版的自动化长循环在 R13 收尾前用了约2–4分钟、通关后仍继续挥砍；这些都是自动输入/命中效率问题，不代表真人流程必须如此。

## 4. 与 StageF 同时推进的研究（不属于默认发布）

### 4.1 原生 Boss 探针：生成成功，但未到可击杀/奖励闭环

- 独立探针源码 `takeover/probes/RiftBossProbe/`，发布 `release/RiftBossProbe-0.1.0/`、`-0.1.1/`（均已卸载）。`0.1.1` 编译日志 `evidence/stageF-bossprobe011-build.log`（0 errors /29 warnings）。
- **实机已证实**：在离线战斗关卡通过已实机验证的 `RequestSpawnActorBP`（null instigator）→`OnPostConstruct/DeprecatedActorSetup`→`OnPostSpawn` 路径，请求 **`SW.Mob.Witch.Type3`** 实际生成 `BP_Witch_SoulStated_C_…`；截图 `evidence/20261220-stageF-bossprobe011-soulwitch-a.png`（及 `-zoom`）、`-b.png`、`-c.png` 可见原生 Boss 血条与中文名「灵魂腐化女巫」、原生特效/毒伤。0.1.0 的 `evidence/stageF-bossprobe010-*` 还记录过生成瞬间与 `soulwitch-observe.png` 的“你倒下了”。
- **边界/局限**：0.1.1 HUD 的 `TARGETABLE/HOSTILE` 一直 `?`、`HERO HP` 与画面血条不一致；探针 `HealthOf` 未可靠读到 hero/boss 的 ABaseCharacter 属性集，且把 `IsTargetable/IsHostileTowards` 放在 `hp>0` 判断内，hp读0时会跳过敌对判定；自动 `no-hero-damage-observed-3.5s` Toast 与画面/有毒伤矛盾，不能当准确证据。**未验证 Boss 可被玩家击杀、掉落/奖励、任务进度、循环清理召唤物、宽场地安全；也未做库存/存档隔离。** StageF 默认 R5/R13 仍是 3只原生 Zombie 占位，不把生成成功写成“真实 Boss 已接入”。
- 候选表和取证：`research/stageF-mob-candidates.md`（task-5，51KB，只读研究）。首选 `SW.Mob.Witch.Type3`（Soul Witch，Type3表#12，HP1200/Poise700，BP存在）；次选 `SW.Mob.SupremeEvoker`（直接带 `SW.Trait.Boss`，HP1000/Poise650）；`SW.Mob.Monstrosity.RedStone`（HP? 类型4，模型/空间风险最高）。普通 `SW.Mob.Witch`/`SW.Mob.Evoker` 是 Type2，不是 Boss，别混。`SW.Mob.Boss.*` 在1.2.2.0全量资源0命中，只在 ModLab旧版中是程序化前缀，不能直接请求。
- 若继续：按该报告先修探针（记录 character/ASC/TryGetAttributeSlow 命中、把目标性移出 hp 门、改用已验证 HP 读法、召唤物跟踪清理、宽场地远距生成、单独可受伤/可击杀步骤）；在未拿到 G1–G5 与奖励隔离前不要接入默认层表。

### 4.2 切关/重置与计划研究

- `research/stageF-scene-transition-options.md`（task-7）：没有找到安全一行调用的 MCD2 切关/重置 API；不建议猜 `OpenLevel` 或调用 Quest 写接口。StageF 保持同场景逻辑层表；只读 `World.FindAll(ATeleportActor)` 可作为 StageG 未来线索，当前未使用。
- `research/stageF-plan-gap.md`（task-6，约65KB）：对照原手稿整理 F1/F2/F3。F1=两章继续/撤离+首领三选一+模拟收据+同实例再来一局；本报告 §1.1 已校正其 R9–R13 的算术不一致。
- 原制作方案目录已重新读到：`EndlessRift-Handoff/plan/00-START.md`、`01-设计与可行性.md`、`03-奖励商店与地图推进.md`、`04-节奏与界面交付.md`、`05-技术路线与实机验收.md`、`rules.json`。原愿景（两种开局、制式套、每五关一区段、封存奖励、碎片商店、带记忆地图等）远大于当前；本轮没有把它包装成正式 P1/P2。
- Tower 资料研究旧结论仍有效：没有官方开源完整 Tower 源码；MCD-PE 是第三方逆向还原片段；`Minecraft-Dungeons-Source` 1.10.0.0 泄漏快照与 `MCLCE-Archive` 1.0.2.0 旧原型都早于 Tower/无 Tower；Tower Guides 是社区攻略非游戏配置。见 `TOWER-SYSTEM-RESEARCH.md`、`research/*-audit.md`、`research/public-tower-search.md`。

## 5. 验收矩阵（最终版；未测不冒充通过）

| 项目 | 状态 | 依据 |
|---|---|---|
| 真实游戏启动、StageF 0.7.0 出现在 Mods 并进入战斗关卡 | **实机通过** | `stageF070-final-00-mods-list.png`、`-01-detail.png`、`-02-r1-start.png` |
| 第一章 R1 2 / R3 3 / R5 3 原生 Zombie 全清、总数8/26 | **实机通过** | 上述 HUD/模态，Toast 击杀、`TOTAL KILLS 8/26` |
| R2、R4、R6、R10 四次真三选一：卡面/数值正确、可点击、关闭并实际生效 | **实机通过（最终修正版）** | menu 四联板、四次 Toast/回读；StageE 卡面 bug 见§3.3 |
| 四道门首项同属性 Additive 叠加 1.0→1.2→1.45→1.80→2.10 | **实机通过** | HUD progression 板；Toast + 读回 |
| R5“首领压力占位”3只、清完模拟收据1/5、不写物品 | **实机通过（占位）** | `-07-r6-bossreward-modal.png`、`-08-riftfury-picked.png`；明确不是真Boss |
| R7 真实二选一 Continue、进入第二章 | **实机通过** | decision 截图、`-13`、`-14`，之后到 R13 |
| 第二章 R9/R11/R12 两波×2、R13 两波×3；总26/26 | **实机通过** | `-14` 12/26；long-5 17/26；long-7 23/26；long-8 26/26 |
| 两章完整结算 COMPLETED、模拟收据2/15、boons cleared、DMG回1.0 | **实机通过** | `STAGE-F070-ACCEPTANCE-BOARD.png` A 区、long-8；MOVE读0.0瞬态另述 |
| R7 撤离 EXTRACTED、8/26、1/2、+5 memory only、不再生成、boons cleared | **实机通过** | `stageF070-extract-06-after-click.png`、board B 区 |
| Completed 后同实例开新一局并正常进度 | **实机通过（final）** | `stageF070-extract-01-...toast.png`、随后新局 R1–R7 流程 |
| Interrupted 后同实例开新一局 | **实机通过（修 UI 前同逻辑构建；final 未重测该入口）** | `stageF070-f1d-newrun-*.png`、HUD zoom；同一`ResetForNewRun` 在final的Completed入口已实测 |
| 活动态重复点击被忽略 | 继承 StageE 已实机；StageF 逻辑保留，**final 未单独重测** | StageE 报告；不得冒称 StageF final 实测 |
| 其余未选祝福（护甲/攻速/恢复/移速）真实生效 | **未测** | UI 与 `ApplyBoon` 定义在；只验证了四个首项伤害及 StageE 的 FURY/FLEET/MOVE（StageE 的 FLEET 是第二组）不要外推 |
| 600s 到期自动移除 | **未测** | 常量为600s；没有等到期 |
| 生成失败/超时/Failed 状态与清理 | **未测** | 代码路径在，但实机没有触发失败 |
| Esc 关闭模态后 F6/F7/F8 键盘选择继续撤销 | **未测** | 有 fallback listener代码；final 验收均用鼠标（部分加了 Enter） |
| OnDisabled / 提前离关 / 切图 / 重载清理 | **未测** | 设计有，但本轮未切关/未故意禁用；仅死亡、继续、撤离、终态重开、正常关闭 |
| 真实 Boss 击杀/掉落/奖励、真实装备/金币/永久存档/换图/多人 | **未做/未验证** | 本发布没有实现；探针只是研究 |
| 用户存档/世界无任何写改（磁盘级 diff） | **未做全盘哈希对比** | 源码无显式写接口、HUD明示内存、结算只读字段；不把此说成磁盘审计 |

## 6. 如何复现 / 回滚

1. 确认游戏关闭、无 `Dungeons-WinGDK-Shipping` 进程。当前部署已是 final；重装：
   `powershell.exe -NoProfile -ExecutionPolicy Bypass -File takeover/release/EndlessRiftStageF-0.7.0/Install.ps1 -Action Install`
   然后 `-Action Verify`。
2. 启动游戏进离线营地，Esc→系统→Mods→StageF齿轮→「开始两章远征」→立刻 Esc×3。点卡用鼠标；自动战斗可用安全脚本思路，但请确保**不要在仍有存活敌人的战斗中长时间停手**。菜单不冻结游戏；恢复/重开窗口时要尽快操作。
3. 回滚：关游戏后 `Install.ps1 -Action Uninstall` 只会移除 StageF 目录；StageE 0.6.0 包在 `release/EndlessRiftStageE-0.6.0/`（其 R4 卡面 bug 已知，作为历史包），Stage-A 保持独立 Verify。
4. 证据与哈希：`evidence/STAGE-F070-ACCEPTANCE-BOARD.png`（总览）、`STAGE-F070-MENU-EVIDENCE-BOARD.png`（菜单修正）、`STAGE-F070-HUD-PROGRESSION-BOARD.png`（叠加/多波/收据）、`STAGE-F070-COMPLETION-MILESTONES.png`（17→23→26）、`evidence/stageF070-*` 原始截图与 `evidence/STAGE-F070-EVIDENCE-SHA256.txt`（生成于最终文档/zip 定稿后）。

## 7. 还差什么才像“功能可玩”的下一个里程碑

StageF 现在已经能作为**数十秒到数分钟一局、有选择、有两章、有失败/撤离/结算闭环的自制原型**来演示；但它离正式“可玩方案”仍有明显距离：

1. **真实 Boss 与奖励**：修好 `RiftBossProbe` 的读数/敌对判断，完成生成→可受伤→可击杀→清理→奖励隔离（G1–G5）后，才替换 R5/R13 的 Zombie 占位；奖励要先用离线/只读/隔离存档验证，不能未做隔离直接发真实物品。
2. **战斗可玩性**：现在自动战斗常需2–4分钟且靠固定八方向点击，很容易停手死；应改善原生攻击/锁定/移动策略或给原型加更明确的自动辅助按钮（仅离线），再评估真人节奏；不能让演示依赖极长自动脚本。
3. **祝福多样化验证**：除伤害外，逐项验证护甲/攻速/恢复/移速/暴击等是否真的改善生存并正确清理；补600s到期、Esc+键盘、生成失败等边界。
4. **换图/区域感/地图选择**：目前同一关卡场景换逻辑层；要接近原手稿“每五关一区段/封存奖励/带记忆地图”，需要安全切关/传送/独立场景重置方案或自建场景，不在本轮已证范围。
5. **正式奖励/商店/局外系统**：本轮只有内存收据；真实货币、背包、商店、永久解锁、救场等仍是空白。不要宣称正式 P1/P2 可玩切片。

本报告的“通过”仅指上述实机项；其余均为未验证设计或研究线索。当前环境无游戏进程，最终发布与部署已在 Verify 下保持一致。
