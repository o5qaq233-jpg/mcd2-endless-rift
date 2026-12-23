# EndlessRiftStageF 0.7.0 — 「无限裂隙 · 两章远征原型」

状态：**已实机验收（2026-12-20 02:10–02:21，离线测试英雄；完整继续通关 + 撤离分支 + 同实例重开）**。  
当前部署：BlueprintLoader + Stage-A + **EndlessRiftStageF 0.7.0**。StageE 0.6.0 已卸载，发布目录保留；StageF 是独立 `~mods\EndlessRiftStageF`，不覆盖其他模组。完整证据/边界见 `takeover/STAGE-F-REPORT.md`。

## 它是什么

同一真实 MCD2 关卡场景内的两章原创逻辑远征（不是原版 Tower，不是换图，也没有真实 Boss）：

| 章 | 编号层 | 原创名称 | 内容 | 击杀 |
|---|---|---|---:|---:|
| 1 | R1 | 斜风栈道 | Combat：1 波 × 2 只原生 Zombie | 2 |
| 1 | R2 | 拾光驿 | Supply I / 真实 ModMenu 三选一：余烬·狂怒 +.20 伤害倍率 / 余烬·坚壁 +.30 护甲倍率 / 余烬·疾风 +.20 移速倍率 | 0 |
| 1 | R3 | 锈钟回廊 | Combat：1 波 × 3 | 3 |
| 1 | R4 | 逆潮铸台 | Supply II：超频·狂怒 +.25 / 超频·迅击 +.15 近战攻速 / 超频·回春 +.05 被动恢复 | 0 |
| 1 | R5 | 裂隙之核 | `BOSS-PROTOTYPE`：1 波 × 3；清完只在本局内存记“模拟封存：1 个首领 / 5 印记” | 3 |
| 1 | R6 | 首领赐福 | BossReward / 三选一：裂隙·狂怒 +.35 伤害倍率 / 裂隙·疾风 +.25 移速倍率 / 裂隙·磐石 +.40 护甲倍率 | 0 |
| 1 | R7 | 岔口抉择 | Decision / 继续深入第 2 章，或带模拟收据撤离 | 0 |
| 2 | R9 | 回响栈道 | Combat：**2 波 × 2** | 4 |
| 2 | R10 | 静默工坊 | Supply III：回响·狂怒 +.30 / 回响·迅击 +.20 攻速 / 回响·回春 +.06 恢复 | 0 |
| 2 | R11 | 深井钟楼 | Combat：**2 波 × 2** | 4 |
| 2 | R12 | 断誓高台 | Combat：**2 波 × 2** | 4 |
| 2 | R13 | 终末之核 | `BOSS-PROTOTYPE`：**2 波 × 3**；清完结算 | 6 |

另有 R0 余烬门厅、R8 灰烬前庭两个 1.5 秒启封节点。合计 **26 只原生 Zombie / 10 个编号层 / 11 波战斗 / 4 次祝福三选一 / 2 次首领压力占位 / 1 次继续或撤离决策**。每波最多 3 只，沿用 StageD 已实机验证的 same-tick 请求和 ticket 自绑定；旧波 ticket 在下一波前全部 Unbind。

> 注：`stageF-plan-gap.md` §3.2 的表格把 R9/R11/R12 也写成“2×3”，却又把合计写成 26；二者算术不一致。本实现采用 **R9/R11/R12 = 2 波 × 2，R13 = 2 波 × 3**，第二章 4+4+4+6=18，加第一章 8 正好 26。此修正在 `STAGE-F-REPORT.md` 记录。

## 游戏内体验

1. Esc → 系统 → **Mods** → 点「无限裂隙 · 两章远征原型」右侧齿轮 → 「开始两章远征」→ **立即 Esc 返回战斗**（菜单不冻结游戏）。
2. 左键近战、键盘 **E** 药水。每清一波自动 1.5 秒后下一波/节点。HUD 常驻显示：章/层/原创层名、总击杀 x/26、波 x/y、生成/存活/击败、已选祝福、六项属性回读、模拟收据、状态。
3. R2/R4/R6/R10 用鼠标点选卡。卡面/数值与点击后实际施加的属性**一一对应**（每门是独立的硬编码 `ModMenu` 类，见下）。
4. R5 清完 → R6 首领赐福（3 选 1）→ R7 岔口抉择（2 按钮）：
   - **继续深入 · 进入第 2 章**：R8→R9（两波）→R10→R11→R12→R13（两波×3）→ `RESULT: COMPLETED`；
   - **带着模拟收据撤离**：立即 `RESULT: EXTRACTED`，停止生成；不再进入第 2 章。
5. 终局（Completed/Extracted/Interrupted/Failed）后，在角色活着时再点开始，会清空本局内存并**在同一关卡实例开新一局**；进行中重复点击仍被忽略。
6. 祝福/模拟印记仅本局内存显示：**不写游戏存档、背包、货币或任务**；没有真实装备、金币、物品或永久奖励。离开/重载/重启一概不保留。

## 核心实现

- 文件：`ModActor.cs`（单文件，1679 行 / 约 67.3 KiB；无外部游戏资产修改），另有 csproj、NeoRune 自动清单与解包取证资源。
- 四类独立 `UGameplayEffect` 子类：`RiftBoonEffect`（R2）、`RiftBoonEffectTier2`（R4）、`RiftBoonEffectBoss`（R6）、`RiftBoonEffectTier3`（R10）。运行时 `SpawnObject` 空 GE，`HasDuration / 600s / Additive / ScalableFloat`，`MakeSpecHandle→SetDuration→BP_ApplyGameplayEffectSpecToSelf`；保存每个 `FActiveGameplayEffectHandle`。全部只在本模组 4 个类上清除，`RemoveActiveGameplayEffect` 精确 + `RemoveActiveGameplayEffectBySourceEffect` 兜底。没有 `SetNumericAttributeBase`、库存、GiveAbility 或真实游戏 GE 资产修改。
- 实测叠加（同一 `MeleeDamageMultiplier`，四个独立类 / 四道门，`Additive`）：`1.0 → 1.2 → 1.45 → 1.80 → 2.10`；通关/撤离时清 4 个效果回 `1.0`。R9/R11/R12/R13 的多波清场沿用各波重建 ticket 的模式。
- 三选一 UI：`RiftGateZeroMenu/RiftGateOneMenu/RiftBossRewardMenu/RiftGateThreeMenu/RiftDecisionMenu : ModMenu`，5 个独立类，0 个 mutable static 输入。原因：StageE/StageF-v1 的单菜单读取 C# 可变 static PendingGroup 在生成的 ModMenu 中不刷新，导致 R4/R6 卡面仍是第一组文案；StageF -final 改为每个门独立类，实机截图证实 R2=补给I、R4=补给II、R6=首领赐福、R7=岔口抉择的标题/三张卡/按钮全都正确。见 `STAGE-F-REPORT.md` §4 更正说明。
- 模拟收据：`sealedBosses/sealedMarks` 只在内存。R5 后 `1/5`，R13 后 `2/15`，R7 撤离保留 `1/5`；中断保留到已封存数但未封存进度丢失；不写存档。HUD 明示 `RECEIPT(memory only; NOT saved/credited)`。这是体验占位，不是游戏内经济/奖励。
- 同实例重开 `ResetForNewRun`：仅终态且存活本地英雄可点；解绑旧 ticket、关菜单、停键/死讯、清活动 GE、清理归属 actor、零计数/零收据/清祝福，再回 `Waiting` 武装。F1d 已实机（Interrupted 后一次、Completed 后一次）；活动态点击仍被拒绝。
- 原生输入：键盘 E、左键；自动化程序只发窗口定向输入并使用灰带像素判断菜单；不注入伤害/清场、不改内存。取证以 HUD/Toast 文字为准。

## 构建与哈希

- SDK `NeoRuneExtended.Sdk 1.2.0`（gameVersion 1.2.2.0）；本机 .NET10 `...\work\dotnet10\dotnet.exe`；`dotnet build EndlessRiftStageF.csproj -c Release`。
- 最终构建日志 `takeover/evidence/stageF070-build-final.log`：0 errors / 72 warnings（SDK 可空性/委托警告等）。
- 发布：`takeover/release/EndlessRiftStageF-0.7.0/`（payload、Install.ps1、SHA256SUMS.txt、README、metadata）；`Install.ps1 -Action Install/Verify/Uninstall`。
- 最终 payload SHA-256：pak `770d8f13b67f70d9f18bdf87a92c797c66e224c5a51c9d74b647c3b14ebf2d6d`；ucas `cf68e543657d041cc1b93046b22cbdd882168451d117c8c8468fd1434388050d`；utoc `8c24900db27d8867b9d98246c68b29ef52dcf2277d2fc63429322e27359cfe08`。
- 解包 19 个资源：`ModActor`、`StageFRunHud`、`RiftSpawnTicket`、4 个 GE 类、5 个菜单类等；`evidence/stageF070-unpack.log`、`stageF070-ui-string-check.txt`。编译清单中的 `SaveGameToSlot` 等仍来自 NeoRune 自动 Mark/Trail 诊断，不是本模组显式存档写入。

## 已实机 / 未测（必须区分）

- **已实机**：真实第一章8/26推进（R1 2、R3 3、R5 3）；R2/R4/R6/R10 四次真实三选一图标正确；R7 真实二选一；继续后 R9 两波共4只、R11 两波共4只、R12 两波共4只、R13 两波共3×2=6只均计入总26；四门Additive叠加 `2.1`；Completed 时祝福清除回基线、receipt `2 bosses / 15 marks / unsealed none`；Extract 分支 `1/2, 8/26, 1 boss, +5 marks memory only`；Completed 后同实例新局、Interrupted 后同实例新局；结束时无残留/退出验证 StageF Verify与StageA Verify通过、游戏已关闭。
- **未测**：其它未选项（WARD/Tempo/Mend/Rift-Fleet/Rift-Rock/Echo-Tempo/Echo-Mend）实际应用；600s 到期自动清除；生成超时/失败分支；OnDisabled、切图/提前退出清理；F6/F7/F8 键盘选择、Esc关闭模态再继续；真实Boss/装备/金币/奖励/换图/多人/存档。
- 重要限制：全部回合约数分钟到十几分钟（成功局 HUD 记 `time 5:24`，包含长时间自动战斗的操作延迟）；战斗时长高度依赖 AI 用鼠标挥砍/喝药的命中效率，不代表真人时长或平衡；Boss 仍为压力占位。
