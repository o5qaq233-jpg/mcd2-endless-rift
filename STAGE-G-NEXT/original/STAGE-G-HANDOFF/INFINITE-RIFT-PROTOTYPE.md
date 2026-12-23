# 「无限裂隙」当前可玩原型：StageF 0.7.0 · 两章远征

> 更新时间：2026-12-20 02:22（Asia/Shanghai）。  
> **当前部署 = BlueprintLoader + Stage-A + `EndlessRiftStageF 0.7.0`（无限裂隙 · 两章远征原型）**。游戏已关闭，无 Dungeons 进程；StageF 与 Stage-A Verify 均通过。  
> 当前最终版：**已实机完整通关两章 26/26 + 撤离分支 + 同实例重开**。完整实机证据/限制/未测项见 **[STAGE-F-REPORT.md](STAGE-F-REPORT.md)**；状态索引见 [STATUS.md](STATUS.md)。
>
> 历史阶段：StageA 动态入口、StageC 单敌轮次、StageD 五波多敌（11只）、StageE 六层/8只塔式远征均已实机；发布目录全部保留。当前 StageE 已卸载，只留 StageF。StageD/StageE 旧说明不再代表当前体验——历史报告见 `STAGE-D-REPORT.md`、`STAGE-E-REPORT.md`。

## 这是什么

同一张真实 MCD2 关卡场景内的**两章原创逻辑远征**，不是原版 Tower 复刻，也不是换图/多人/正式 P1/P2：
- 14 行原创层表（含 R0/R8 启封节点）：10 个编号层、11 波战斗、**26 只原生 Zombie**。
- 第一章 8 只：R1 2 → R2 真三选一 → R3 3 → R4 真三选一 → R5「首领压力占位」3 → R6 首领赐福三选一 → R7 岔口抉择（继续或撤离）。
- 继续后第二章 18 只：R9 两波×2 → R10 回响补给三选一 → R11 两波×2 → R12 两波×2 → R13 两波×3 结算。
- 4 个临时祝福三选一，共 12 个定义，分别作用于近战伤害倍率/护甲倍率/移速倍率/近战攻速/被动恢复。**最终验收一局四次都选首项伤害，实测叠加 1.0→1.2→1.45→1.80→2.10**；其余 8 个未选项未实机。
- R5 后只在内存记「模拟封存：1 首领 / 5 印记」；R13 后「2 / 15」；撤离保留「1 / 5」。HUD 明写 `NOT saved/credited`。**没有真实物品、货币、装备、任务或存档奖励。**
- R5/R13 的 **`BOSS-PROTOTYPE` 仍是 3 只原生 Zombie 压力占位**。真实 Soul Witch 原生 Boss 只在独立探针里生成成功过，未接入本发布（见 `research/stageF-mob-candidates.md`、`STAGE-F-REPORT.md` §4）。
- 终态（Completed/Extracted/Interrupted/Failed）且英雄存活时，再点开始可在**同一关卡实例重开新局**并清空内存态；已完成/撤离已实机重开。

## 怎么进入

1. 用**离线测试英雄**进入可战斗关卡（营地/存档已开）。
2. Esc → 系统菜单 → **Mods** → 找到 **「无限裂隙 · 两章远征原型」**，点右侧小齿轮（不是整行名称）→ 点 **「开始两章远征」** → **立即 Esc×3 返回战斗**。菜单/暂停不冻结游戏，慢一步会被附近原生怪打。
3. 用鼠标左键近战；键盘 **E** 喝药（不是手柄提示 B）。HUD 顶部持续显示章/层/原创层名、总击杀 x/26、波 x/y、生成/存活/击败、祝福、六项属性回读、模拟收据与状态。
4. R2/R4/R6/R10 点一张卡；R7 点两按钮之一。卡面与数值一一对应（每道门独立菜单类）。
   - 继续按钮在 R7 模态第一行（实测中心约 `[480,307]`）；撤离在第二行（实测约 `[480,318]`）；三卡第一张中心约 `[480,302]`。这些是 962×572 窗口的自动化参考，普通玩家直接看见点即可。
5. 看到 `RESULT: COMPLETED` / `EXTRACTED` / `Interrupted` 后即结算。想再来一局：保持英雄存活，再走 Mods→开始按钮。

## 预期 HUD / 结果示例（最终版实机原文）

- R2 后：`CH 1/2 FLOOR 2/5 R2 SUPPLY`、`TOTAL KILLS 2/26`、`BOONS: FURY`、`READBACK DMG 1.2 ...`。
- R4 后：`BOONS: FURY + FURY-II`、`DMG 1.45`。
- R6 后：`BOONS: FURY + FURY-II + RIFT-FURY`、`DMG 1.80`、`RECEIPT ... sealed bosses 1, marks 5 | unsealed: progress after first boss (lost on interrupt)`。
- R10 后：`BOONS: FURY + FURY-II + RIFT-FURY + ECHO-FURY`、`DMG 2.10`、第二章、总12/26。
- 通关：`TOTAL KILLS 26/26 WAVE 2/2 SPAWNED3 ALIVE0 DEFEATED3`、`BOONS ... (cleared)`、`DMG 1.0`、`sealed bosses 2, marks 15 | unsealed: none`、`RESULT: COMPLETED - CH 2/2, bosses 2/2, kills 26/26, time 5:24`。
- 撤离：`CH 1/2 R7 DECISION`、`TOTAL KILLS 8/26`、`BOONS ... (cleared)`、`DMG 1.0 / MOVE 1.0`、`sealed bosses 1, marks 5`、`RESULT: EXTRACTED - CH 1/2, bosses 1/2, marks +5 (memory only), time 0:30`。
- 死亡中断示例（过程练习局）：`RESULT: Interrupted at 0:36 | sealed in memory: 0 marks; unsealed run progress is lost (no save)`、`STATUS: INTERRUPTED...`、HP0、祝福 cleared。

## 已实机验证 / 未验证

**已实机（最终 0.7.0）**
- 第一章 8/26→R5 模拟收据1/5→R6 首领赐福→R7 继续或撤离；第二章 12→16→20→26 的多波完整推进；26/26 `COMPLETED`。
- R2/R4/R6/R10 四个三选一真实鼠标点选、卡面文案和数值正确；四门首项 Additive 叠加 `2.1`；Completed 时 `DMG 1.0` / boons cleared / receipt2/15；撤离时 boons cleared / receipt1/5 / MOVE回1.0；三种祝福已实机（4×FURY类、StageE 的 FLEET/MOVE等历史见各报告）。
- 撤离后不再生成；Completed 后同实例新局；Interrupted 后同实例新局（后者在修 UI 前的同逻辑构建实证）；终局结果在持续输入/等待后仍保持。
- 自动测试全程窗口定向键鼠：左键近战、E 药水，未脚本伤害/改内存/写背包；取证以 HUD/Toast 截图为准。

**未验证 / 不能宣称**
- 真实 Boss 击杀/奖励闭环；R5/R13 仍占位；真实装备/金币/商店/永久存档；换图/程序化场景/多人。
- 其余 8 个未选祝福真实生效；600s 到期自动移除；生成失败/超时/Failed 分支；Esc 关闭模态后 F6/F7/F8；OnDisabled/提前离关清理；活动态重复点击在 StageF final 单独复测。
- `MOVE` 在通关截图中读到 0.0 的瞬态原因未隔离（本局从未选移速；撤离后读回1.0），不把它当作已验证的完整“六属性全部回基线”。
- 战斗自动脚本手感慢、可能需要数分钟；成功局 HUD `time 5:24` 包含操作停顿，不代表真人平衡/难度。战斗中途长时间停手会死；菜单不暂停。

## 如果出问题 / 回滚

- 当前安装器：`takeover/release/EndlessRiftStageF-0.7.0/Install.ps1 -Action Verify`（或 `Uninstall`），只在游戏关闭后操作。
- 先卸载 StageF，再装历史 StageE 0.6.0（`release/EndlessRiftStageE-0.6.0/`）；StageE 已知 R4 卡面误示（数值实际正确），是历史回滚包，不作为当前推荐。
- 也可卸载 StageF 回到 BlueprintLoader + Stage-A。
- 回滚不需要动 BlueprintLoader 或 Stage-A。

## 关键路径

- **当前源码**：`takeover/probes/EndlessRiftStageF/`（README 内含层表/实现/未测）
- **当前发布**：`takeover/release/EndlessRiftStageF-0.7.0/`（payload/Install.ps1/SHA256SUMS/README/metadata）
- **总验收报告**：`takeover/STAGE-F-REPORT.md`
- **证据总览**：`takeover/evidence/STAGE-F070-ACCEPTANCE-BOARD.png`、`STAGE-F070-MENU-EVIDENCE-BOARD.png`、`STAGE-F070-HUD-PROGRESSION-BOARD.png`、`STAGE-F070-COMPLETION-MILESTONES.png`
- **研究**：`research/stageF-plan-gap.md`、`research/stageF-scene-transition-options.md`、`research/stageF-mob-candidates.md`、`TOWER-SYSTEM-RESEARCH.md`
- **上一可回滚版本**：`STAGE-E-REPORT.md`、`release/EndlessRiftStageE-0.6.0/`；更早 `STAGE-D-REPORT.md`、`release/EndlessRift-InfiniteRiftPrototype-0.5.1/`
- **支持模组**：BlueprintLoader + `ER-P0-02-UE-StageA`（保持现有 Verify）。

## 与“完整肉鸽”的距离

现在是一个演示级原创原型：有选择、有失败/撤离/结算闭环、有临时构筑与多波两章，适合短时体验与继续开发；但还不够正式“可玩切片”：没有真实 Boss、真实奖励经济、真实构筑多样性和长线成长，也没有换场景/程序化探索。下一步优先级见 `STAGE-F-REPORT.md` §7：修真实 Boss探针→奖励隔离→战斗手感/更多祝福验证→切关/独立场景→正式局外系统。
