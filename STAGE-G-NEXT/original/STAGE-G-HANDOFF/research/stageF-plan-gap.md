# StageF 方案与差距分析：从 StageE 六层演示到「两章继续/撤离」的单场景可玩原型

**task-6 · plan-gap-analyst · 2026-12-20（Asia/Shanghai）**

> 本稿为只读研究产出：只新增 `takeover/research/stageF-plan-gap.md`，未改源码、部署、游戏，也未写原 `plan/` 目录。
> **StageF 尚未实施**：下文层表、数值、HUD 文案与验收项都是**待实现、待实机验证的计划**，不是已通过结果。
> 原方案根：`C:\Users\juro0\Documents\Codex\2026-12-19\new-chat-2\work\EndlessRift-Handoff\plan\`（下称 `plan/`）；本机证据根：`takeover/`；工作区根：`C:\AI\storyai-3d-director-desk-main\storyai-3d-director-desk-main`。

---

## 0. 一页结论（给 lead）

**StageE 0.6.0 的真实位置**：同一张真实关卡场景内的 6 行逻辑层表（R0 启封 → R1 2 敌 → R2 三选一 → R3 3 敌 → R4 三选一 → R5 3 敌占位），整局 8 只原生 `SW.Mob.Zombie`、2 个真实 `ModMenu` 三选一、临时 GAS 属性祝福（已实机 `DMG 1.0→1.2→1.45`、`MOVE 1.0→1.2`，胜利/死亡后回基线）、死亡中断清场清祝福、Completed 后锁按钮。它一次通关约 25 秒（自动化记录），**没有首领后决策、没有可重复开局、没有碎片/重抽、没有第二章**（见 `STAGE-E-REPORT.md` §一、§五、§七）。

**推荐 StageF 路线（每个增量独立发布、独立验收、独立回滚；默认只承诺 F1+F2）**：

| 迭代 | 版本建议 | 主题 | 为什么排这里 | 风险 |
|---|---|---|---|---|
| **F1** | 0.7.0 | **两章继续/撤离 + 首领三选一 + 模拟收据/结算 + 同实例再来一局** | 把一次性 25 秒演示变成有「每五关一个首领 → 继续或撤离 → 结算」弧线的 1.5–2 分钟两章小局；全部复用已实机原语（ModMenu 三选一、同 tick ≤3 原生 Zombie、Additive GE、死亡清理、按钮状态机） | 中；主要是状态机扩展、GE 类从 2 个增至 4 个、终局后重置 |
| **F2** | 0.7.1 | **局内碎片 + 补给门重抽（3 碎片/门，限一次）+ 4 门祝福叠加** | 让已有三选一从「固定三张里挑一张」升级为「要不要花 3 片换一组」；第一次出现跨门资源权衡；仍不碰任何存档/货币/治疗 | 中低；纯整数账面 + 菜单多一个按钮 + 每门固定 GE 类 |
| **F3** | 0.8.0 | **可选**：逻辑二选一门（稳/险，险路多 1 波 +1 碎片）+ 第二章层序变体；更强原生 tag 仅在独立探针通过后才替换 | 增加一局内的路线变化与重复可玩性；不换图、不碰真实 Boss | 中高；菜单/状态机再加一维，应放在 F1/F2 实机通过之后 |

**不要现在做**：真实 Boss 实体、真实物品/附魔/库存/货币/永久奖励、跨场景换图/程序化关卡、图腾/复活、四套制式套/空手/英雄远征、存档续局、商店/兑换、多人、手柄/原生音效。这些是原方案 P1/P2 的大里程碑，本机 G1/G2/G3/G4/G5 与 Audio 均未过，塞进未来 2–3 个迭代只会同时扩大不可验证面（依据：`plan/05-技术路线与实机验收.md` §3 的 G1–G6、§5 边界；`STAGE-E-REPORT.md` §九）。

**若只有 1 个迭代**：做 F1 的 F1a–F1c（两章层表 + 首领赐福 + 继续/撤离 + 结算），F1d「同实例再来一局」若实机不稳可单独裁掉（用重进关卡代替），不影响 F1 的核心可玩性增量。

**一句话可宣称的目标**（F1+F2 实机通过后）：>「同一真实关卡内的两章（10 个编号层）塔式远征原型：每章 5 层、首领压力占位、4 次三选一临时属性祝福（可叠加）、补给门可用局内碎片重抽、首领后可继续或撤离；结算只显示本局内存的模拟收据，不写任何存档、背包、任务或货币。**不是**原版 Tower、不是完整肉鸽、不是原方案 P1/P2 门槛通过。」

---

## 1. 原始门槛 vs 本轮单场景原型现实

### 1.1 先分清三套容易混淆的「P0/P1」

| 名称 | 出处 | 含义 | 当前是否达到 |
|---|---|---|---|
| **阶段 P0–P4** | `plan/02-工程执行手册.md` §四 L108–114 | P0 运行验证 → P1 最小闭环 → P2 可玩切片 → P3 内容与经济 → P4 发布验证，是开发阶段门槛 | **P0 阶段未正式通过**（缺 3×300 秒稳定性、G1–G5、Audio 等依据）；现在是在 P0 未闭环情况下用 NeoRune/ModMenu 路线做出的**越级功能原型** |
| **T 表优先级 P0/P1** | `plan/02-工程执行手册.md` §五 L126–147；`plan/03` T17–T20；`plan/04` T21–T24 | T01–T12 标 P0（阻止对玩家开放），T13–T24 标 P1（进入可玩评审前应处理），与阶段编号互相独立 | **T01–T24 均未按原义执行**（多数依赖尚不存在的能力）；StageF 不宣称任何 T 项通过 |
| **「P1 玩法评审画面」** | `plan/00-START.md` L49 | 巡林客→直接进入→空手→拾取→连续换场→第3关图腾→第5关首领后补命→退出继续第6关→英雄远征复测 | **远未达到**；StageF 也不覆盖 |

> 原方案的事实前提也要更新：`plan/00-START.md` L5 写「当前阶段为 P0……完整宿主验收 0/3」「未包含可玩模组」；`plan/05` L41 同样写 0/3。这些是 2026-12-19 的交接状态。之后经 BlueprintLoader + Stage-A + NeoRune SDK，实物已推进到 StageE 0.6.0 可玩原型（见 `takeover/STATUS.md` L5–11）。**这是沿原方向的技术路线偏离与越级，不等于原 P0/P1 门槛被逐条满足。**

### 1.2 逐项对照表（原方案 → StageE 现状 → StageF 计划后 → 仍不能宣称）

| 原始要求 | StageE 现状（证据） | StageF F1+F2 后 | 仍不能宣称 |
|---|---|---|---|
| **P0 运行验证**：自制入口、3 轮启动记录、能力表、G1/G2/可取消致命事件/持久化与隔离实验依据（`02` §四） | Mods 齿轮→「开始塔式远征」入口可用；死亡消息可中断（`STAGE-E-REPORT.md` §七）；无正式 3×300 秒三轮记录，无 G1/G2/G3/G4/G5、Audio 证据 | 不改入口；补 StageF 安装/Verify/回滚往返；不补 G1–G5 | 「P0 阶段通过」「G1–G6 通过」「3 轮稳定性通过」 |
| **P1 最小闭环**：固定种子、临时角色、首领、卡牌、驿站、图腾、退出恢复；连续到第 6/11 关；死亡和撤离均安全回营；模拟账本对得上（`02` §四 L111） | 有卡牌（2 次临时祝福）、首领占位；无固定种子、无临时角色、无图腾/驿站/退出恢复/账本 | 两章 10 个编号层 + 继续/撤离 + 首领赐福 + 模拟收据**预览**；无种子（F3 前）、无临时角色、无图腾、无存档、无账本 | 「P1 最小闭环通过」「安全回营（存档恢复）」「模拟账本」 |
| **00-START 的 P1 玩法评审画面**（`00-START.md` L49） | 未开始：无制式套、空手、拾取、换场、图腾、续存、英雄远征 | 不在 StageF 范围 | 「已达 P1 玩法评审画面」 |
| **P2 可玩切片**：双开局、四套与空手、六个界面、手柄、原生音效（`02` §四 L112） | 无 | 无 | 「P2 可玩切片」「完整肉鸽」 |
| **内容目标**：6 个普通战斗空间、2 个首领空间、4 类目标、1 个驿站 UI（`01` §6 L184） | 1 个真实关卡实例、0 个真实首领、0 类目标、1 个补给三选一 UI | **仍是 1 个真实关卡实例、0 个真实首领、0 类目标**；新增的只是逻辑层/逻辑门 | 「覆盖 6 个战斗空间 / 2 个首领空间 / 首个可玩切片内容目标」 |
| **局外收益**：每三首领一组只领一件、印记 5/10/15、60 印记兑换、装备候选、稳定账本与防重（`03` §1；`rules.json` payout） | 无；VICTORY 明示 `NO item rewards` | 仅**本局内存**模拟收据预览：第 1 位首领 +5、第 2 位 +10（不给装备、不入账、不跨局、离开即无）；仍无三首领组、无账本、无兑换 | 「发奖」「印记入账」「装备候选」「封存收益」「每三首领一件」 |
| **碎片与商店**：每普通关 1 片、风险 +1、长关 +1、首领 2 片；重抽 3 片/关限一次；治疗/调词条/强化/兑换（`03` §2.1–2.2；`rules.json` rewards/trade） | 无 | F2 仅做**原型子集**：起始 3 片、普通战斗层 +1、首领层 +2、重抽 3 片/门限一次（R2/R4/R10）；无风险/长关加成、无治疗/调词条/强化/商店/兑换 | 「原方案碎片经济」「商店/商人」「平衡已调好」 |
| **图腾与复活**：新局 1 枚、致命伤消费、50% 生命、3 秒保护、同帧只扣一次、首领后补命或强化（`01` §4.2；`rules.json` totem） | 无：死亡直接 `INTERRUPTED`，不救回、不补命 | 不做；`Interrupted` 语义仍是「死亡中断并清场」 | 「图腾」「复活」「三条命/保护期」 |
| **关卡串接**：每五关一区段、两扇门、真实不同空间、种子与历史去重、地下/筛界保底（`01` §3；`03` §3） | 6 行固定表、同一场景、无门、无种子 | **每章 5 个编号层 + 1 个首领占位**（借用「每五关一个首领」的节奏）；R7 的「继续/撤离」是单次二元决策，**不是原方案的两扇门**；仍是同一场景 | 「真实多层地图」「选门」「换场」「地下/筛界」「种子复现」 |
| **节奏/时长**：短 45–90s、中 2–3 分、长 4–6 分、首领 90–180s、每层界面 35s；前 15 关 40–45 分（`04` §1） | 整局自动化约 24.9 秒（`STAGE-E-REPORT.md` §五 L125） | 约 1.5–2 分钟量级（估算，需实测）；仍是压缩演示节奏 | 「达到 T23 时长预算」「节奏已调优」 |
| **T01–T12（P0 优先级）**（`02` §五） | 依赖的套装、空手拾取、临时角色、图腾、事务、发奖、无路回退均不存在 → 未执行/不适用 | 不实现这些前提 | 「T01–T12 通过」 |
| **T13–T24（P1 优先级）＋ T17–T20＋T21–T24** | 未执行（无账本/商店/种子/长跑） | 仅 F2 的碎片/重抽可对应 T13/T16 的极小影子，仍无种子重放与账本 | 「T13–T24 通过」「100 种子长跑」 |
| **G1–G6**（`05` §3 L52–59） | G6 类入口/UI 与死亡清理有实机；G1 切图、G2 临时角色与回营 CLEAN、G3 图腾、Audio、G4/G5 事务均未过 | 不改这些 | 「G1–G6 通过」「隔离 CLEAN」 |
| **永久奖励关闭 / 单人 / 不动原文件**（`05` §5；`rules.json` productionDefaults） | 源码无主动存档/背包/任务/货币写；只读英雄属性 + 运行时空 GE；离线单机测试英雄；Stage-A 未改 | 保持；新增源码同样不写 | 「全系统绝对零写盘」（SDK 自带 Mark/Trail 诊断可能写 `NeoRune_*_Trail.sav`，只能说**本模组没有主动写**） |

### 1.3 结论口径

- StageE 是 **「P0 未正式闭环、技术路线偏离后越级做出的单场景可玩原型」**；StageF 把它从「一次性演示」推进为「**可重复游玩的两章小局**」，不是把它推进为「P1 最小闭环」。
- 对外/向用户汇报建议统一用：**「单场景两章塔式远征原型（StageF）」**；括注「非 P1/P2 门槛通过、非原版 Tower、无真实奖励/存档/换图/图腾」。
- 原方案中真正被 StageF 采用的只有 4 条精神：**每五关一个首领节奏、首领后继续/撤离取舍、三选一局内临时成长、碎片重抽**；它们的数值与实现都是原型级，不是原方案定稿。

---

## 2. StageF 设计原则与边界

### 2.1 原则

1. **新模组、新目录、可回滚**：从 `probes/EndlessRiftStageE/` 复制出 `probes/EndlessRiftStageF/`，mod 目录 `~mods\EndlessRiftStageF`，发布 `release/EndlessRiftStageF-<ver>/`（自带 `Install.ps1`/`SHA256SUMS.txt`）。**不原地改 StageE 0.6.0 的源码与发布目录**；StageE 0.6.0 保持可重装的回滚基线（其回滚往返已在 `evidence/stageE060-rollback-roundtrip.log` 证明）。
2. **只用已实机原语**：Mods 按钮 + 当前关卡内存 armed；`ModMenu` 三选一（`GameUI.Open` InGameMenu + `Ui.Button` + `OnClicked`）；`RequestSpawnActorBP` + `Instigator=null` + `DeprecatedActorSetup` + 每票独立回调（每波同 tick ≤3 个请求）；归属 actor 列表与 `IsValid/Health/WorldState` 判死；`UGameplayEffect` 子类 + `Additive` + `MakeSpecHandle/SetDuration/BP_ApplyGameplayEffectSpecToSelf` + 精确句柄/按源类移除；`GameUI.Toast`、`ScreenWidget` HUD；`GameChannels.UIPlayerDied` + health/Alive/pawn 兜底；`OnButtonPressed` 状态机。**不引入任何 StageE 未实机验证过的引擎接口**（不写 Health、不写装备、不读任务、不调 Quest/OpenLevel）。
3. **一个迭代一个可发布版本**：F1=0.7.0，F2=0.7.1，F3=0.8.0（若做）。每个版本都能独立安装、独立验收、独立回滚；F2/F3 只在上一版实机通过后开始合并。
4. **可验证优先于内容量**：新增 10 个编号层里 4 个首领/补给节点都是逻辑行；每加一个菜单/状态都必须有对应的实机路径与失败路径验收。宁少做一项，不跳过「清理回基线」证据。
5. **诚实标签**：`BOSS-PROTOTYPE` 不改为「Boss」；模拟收据必须带「模拟/不入账」；「两章」不叫「无限」；HUD/Mod 说明/报告三处口径一致（实施后做静态字符串检查）。

### 2.2 明确不做（StageF No-Go）

- 真实 Boss 实体/专属 AI/转阶段；新敌人 tag（仅 F3 在独立探针通过后才考虑；不影响 F1/F2）。
- 真实装备/物品/附魔/掉落/库存/英雄装备快照；真实印记/货币入账、账本、兑换、发奖、永久进度。
- 任何游戏存档读写、恢复续局、安全回营、断电事务。
- 换图/切场景/跨图恢复/程序化关卡/多真实战斗空间（`task-7` 的结论只用于未来独立探针，不进 F1–F3 门槛）。
- 图腾/复活/补命；四套制式套/空手/「直接进入」/首关拾取点；英雄远征/临时角色；多个开局模式。
- 商人 NPC/商店/治疗/调词条/强化装备；风险门/长关/筛界/历史去重；词缀/难度数值曲线。
- 手柄全流程、原生 Wwise 音效听音、本地化/无障碍、多人、遥测。
- 用原方案 P0/P1/P2/T01–T24 的名义给 StageF 背书。

### 2.3 与并行研究的接口（截至本稿写入时，两项仍在进行，本方案不依赖其结论）

| 研究 | 预期产出 | 与 StageF 的关系 |
|---|---|---|
| task-5 `mcd2-boss-researcher` | `takeover/research/stageF-mob-candidates.md`：更强原生 tag 候选 | 仅作为 **F3c 或独立探针**的输入。必须先用单只小探针证明「生成→敌对→会攻击→会受伤→可击杀→teardown/destroy→无残留→不崩」，才可替换层表里的 Zombie；否则 R5/R13 继续用 3 只 Zombie 占位 |
| task-7 `scene-transition-analyst` | `takeover/research/stageF-scene-transition-options.md`：换关/切图候选 API 与风险 | 不进 F1–F3；任何换图尝试属于独立 StageG 探针，先过 G1/G2 最小实验（A→B→A、20 轮），不与可玩性增量混发 |

---

## 3. F1（0.7.0）：两章继续/撤离 + 首领三选一 + 模拟收据/结算 + 同实例再来一局

### 3.1 用户可见体验（一局怎么走）

1. Esc → 系统 → **Mods** → 点「无限裂隙 · 塔式远征原型」右侧小齿轮 → 点「开始塔式远征」→ 立即 Esc 回战斗（与 StageE 相同；菜单不冻结战斗）。
2. 第一章（5 个编号层）：R0 启封 1.5s → R1 2 只 → **R2 普通三选一** → R3 3 只 → **R4 普通三选一** → R5 3 只（首领压力占位，清完全部即在本局内存记下「模拟封存：印记 +5」）。
3. 1.5s 后进入 **R6「首领赐福」**：真实 `ModMenu` 三选一，三张**首领级**祝福（数值比普通门高，见 3.4）。选完后 1.2s 进入 **R7「岔口抉择」**：
   - **[继续深入 · 第 2 章]**：进入 R8 启封 → 第二章 5 个编号层（R9、R11、R12 各 **2 波 × 3 只**，R10 为普通三选一，R13 为 **2 波 × 3 只**首领占位）。R13 清完 → **`RESULT: COMPLETED`**。
   - **[带着模拟收据撤离]**：立即 **`RESULT: EXTRACTED`**，不再进入第 2 章。
4. 结算（HUD 常驻 + 一次性 Toast；不新增结算模态，避免又多一个要处理的 UI 路径）：显示结果、章 n/2、首领数、击杀 x/26、用时、已选祝福（cleared）、**模拟收据（仅本局内存、不入账）**、以及是否可再开一局。
5. 终局（`COMPLETED / EXTRACTED / INTERRUPTED / FAILED`）后，再点「开始塔式远征」→ 同一关卡实例内**直接开新一局**（F1d；若该子项被裁则保持旧锁，需重进关卡）。进行中再点仍被忽略。

**HUD 文案示意（战斗期，F1 无碎片行）**：

```text
无尽裂隙 · 塔式远征原型
CH 1/2  层 3/5  R3 COMBAT - 锈钟回廊
TOTAL KILLS 4/26  WAVE 1/1  SPAWNED 3  ALIVE 1  DEFEATED 2
BOONS: FURY
DMG 1.2  ASPD 1.0  MOVE 1.0  ARMOR 0.997508  REGEN 0.0  HP 83.0
STATUS: FIGHTING
```

**结算 HUD 文案示意（撤离）**：

```text
RESULT: EXTRACTED - 带着模拟收据撤离（不入账）
CH 1/2  首领 1/2  击杀 8/26  层 R7 用时 00:42
BOONS: FURY + FURY-II + 裂隙·狂怒 (cleared)
模拟收据（仅本局内存，不写存档/余额）: 印记 +5 | 装备: 无 | 未封存: 无
STATUS: 撤离完成 - 再点「开始塔式远征」可开新一局
```

**继续后死亡（Interrupted）HUD 追加一行**：

```text
模拟收据（仅本局内存）: 已封存 +5（仅本局显示） | 未封存：第 2 章进度丢失（无存档可恢复）
```

> 菜单文案必须写清：**「撤离与印记只是本局内存展示，不写入游戏存档、背包、货币或任务」**。这是把「继续/撤离有取舍」做成体验、又不冒充真实发奖的关键。

### 3.2 层表（14 行 R0–R13；10 个编号层 + 2 启封 + 2 首领后节点）

| 行 | ID | 原创层名 | 类型 | 章 | 章内层号 | 波次×每波 | 击杀 | 祝福门/组 | 说明 |
|---:|---|---|---|---|---:|---|---:|---|---|
| 0 | R0 | 余烬门厅 | Entry | 1 | — | — | 0 | — | 1.5s 启封（沿用 StageE） |
| 1 | R1 | 斜风栈道 | Combat | 1 | 1 | 1×2 | 2 | — | 沿用 StageE |
| 2 | R2 | 拾光驿 | Supply | 1 | 2 | — | 0 | G0：组 0（A） | 普通三选一；F2 可重抽→组 1（B） |
| 3 | R3 | 锈钟回廊 | Combat | 1 | 3 | 1×3 | 3 | — | 沿用 StageE |
| 4 | R4 | 逆潮铸台 | Supply | 1 | 4 | — | 0 | G1：组 2（A） | 普通三选一；F2 可重抽→组 3（B） |
| 5 | R5 | 裂隙之核 | Boss | 1 | 5 | 1×3 | 3 | — | `BOSS-PROTOTYPE`；清完 → 模拟封存 +5（内存） |
| 6 | R6 | 首领赐福 | BossReward | 1 | — | — | 0 | G2：组 4 | 首领三选一（不可重抽） |
| 7 | R7 | 岔口抉择 | Decision | 1 | — | — | 0 | — | 2 按钮：继续第 2 章 / 撤离结算 |
| 8 | R8 | 灰烬前庭 | Entry | 2 | — | — | 0 | — | 仅继续时进入；1.5s |
| 9 | R9 | 回响栈道 | Combat | 2 | 1 | 2×3 | 6 | — | 新：两波 |
| 10 | R10 | 静默工坊 | Supply | 2 | 2 | — | 0 | G3：组 5（A） | 普通三选一；F2 可重抽→组 6（B） |
| 11 | R11 | 深井钟楼 | Combat | 2 | 3 | 2×3 | 6 | — | 两波 |
| 12 | R12 | 断誓高台 | Combat | 2 | 4 | 2×3 | 6 | — | 两波 |
| 13 | R13 | 终末之核 | Boss | 2 | 5 | 2×3 | 6 | — | `BOSS-PROTOTYPE`；清完再 +10（累计模拟封存 15，内存）→ Completed |

- **合计**：编号层 10（每章 R1–R5 / R9–R13）、波次 11、击杀 **26**（第一章 8 + 第二章 18）；4 个祝福门（R2/R4/R6/R10）；2 个首领占位；1 次继续/撤离决策。
- **不变量**：每波同 tick 请求数 ≤3（StageE 实机过 2 与 3）；每波必须全部 `Ready && SetupComplete` 才 FIGHTING；每波全部归属击败才进下一波/下一层；每一层每波各自重建 `members` 并 `Unbind`，旧票延迟回调由 `IsMemberActive` 拒绝。
- **命名**：R0–R5 原名保留，便于与 StageE 对照回归；R6–R13 为原创演示名，不指代官方关卡。
- **时长估算**（非承诺，需实测）：仅撤离约 35–55 秒；继续到通关约 80–120 秒（第二阶段 18 只 + 3 个菜单）。仍远低于原方案 40–45 分钟的前 15 关预算，**不是 T23 时长验收**。

### 3.3 状态机与改动点（给实现者）

现有 StageE 状态常量：`Waiting/Entry/SpawnRequest/Fighting/Advance/Offering/Completed/Failed/Interrupted`（`ModActor.cs` L212–220）。

**新增/修改**：

1. **常量与表**：`FloorCount 6→14`、`TotalEnemies 8→26`（或返回值函数）；`FloorId/FloorName/FloorKind/FloorEnemyCount/FloorOfferGroup` 扩成 14 行，函数式 if 链保持 Unreal 可织入风格（沿用现有写法）；新增 `FloorChapter(i)`（1/2）、`FloorNumberInChapter(i)`（1–5，节点为 0）、`FloorWaves(i)`（R9/R11/R12/R13=2，其余战斗=1）；`FloorRerollable(i)`（F2 用：R2/R4/R10）。
2. **新类型常量**：`KindBossReward=4`、`KindDecision=5`；新终态 `Extracted=9`（建议常量名 `Extracted`，不要与 `KindEntry` 的 `Entry` 冲突）。`IsTerminal(s)` = `Completed|Extracted|Interrupted|Failed`。
3. **`EnterFloor(index)`**：新增 `KindBossReward → BeginBossReward(index)`、`KindDecision → BeginDecision(index)` 两分支；`KindSupply` 仍 `BeginSupply`（设置本门 `offerGroup`/`rerollable`/`rerolled`）。
4. **多波**：`FloorWaves` 需要每层 `waveIndex`（0 起）。`BeginCombat` 每次只请求当前波 `waveSize=FloorEnemyCount(fIndex)`；`CompleteFloorIfEmpty` 改为 `CompleteWaveIfEmpty`：本波全清 → `UnbindMembers()`；若 `waveIndex + 1 < FloorWaves(fIndex)`：`waveIndex++`、`state=Advance`、`nextFloorAt=now+1.5s`，`Advance` 分支按 `(floorIndex, waveIndex)` 重入 `BeginCombat(floorIndex)` 而不是 `floorIndex+1`；否则按层类型结算（R13 → `CompleteRun`；R5 → 照常 `Advance→EnterFloor(R6)`，封存发生在 R5 清完时）。**建议新增 `nextFloorIndex/nextWaveIndex` 两个字段**，避免 `Advance` 分支出错。死亡发生在波间 1.5s → `Interrupt`（现有 `IsActiveRun` 覆盖 `Advance`，确认 `Advance` 在 `IsActiveRun` 内）。
5. **首领封存预览**：`OnFloorClearedForSeal(fIndex)` 在 R5 清完时 `sealedBosses=1; sealedMarks=5`（R13 时 `sealedBosses=2; sealedMarks=15`）——**纯整数**；`Interrupt/Fail` 不清这两个字段；`StartRunIfReady`/重开时清零。
6. **新状态 `Extracted`/`CompleteRun`**：新增 `ExtractRun()`（同 `CompleteRun` 的清理，`endReason="extracted-after-boss"`，不生成后续层）；`CompleteRun()` 的文案改为两章版。
7. **`HudText()`**：按状态输出层号/章/编号层/波次/总击杀/祝福/属性/HP/状态；终态追加 RESULT、首领数、用时（`runStartAt` 记录 `World.RealTime`）、模拟收据行。保留五属性回读与 HP。
8. **菜单复用**：把 `RiftChoiceMenu` 扩成三种 `PendingMode`：`Boon`（3 张卡）、`Decision`（2 个按钮：F6=继续、F7=撤离；F8 不用）、`BossReward` 可仍用 `Boon` + `PendingGroup=4`（标题不同可由 group 判定）。每次 `GameUI.Open` 前重设所有静态 `Pending*`；`ChooseOffered` 增加「当前模式/组允许」校验。**不新写第二个 ModMenu 类**（少一个 UAsset、复用已实机路径）。按键 F6/F7/F8 继续作为备选（StageE 未实机按过；本迭代仍不把按键当通过条件）。
9. **GE**：`activeBoonCount` 上限 2→**4**、`boonEffects/boonHandles` 数组 2→4；`ApplyBoon` 改成按**门**（G0–G3）选类，而不是按组 0/1；新增 2 个空类 `RiftBoonEffectBoss`（R6）、`RiftBoonEffectTier3`（R10）；`ClearActiveBoons` 的处置循环与 `RemoveActiveGameplayEffectBySourceEffect` 兜底必须覆盖 **4 个类**（`RiftBoonEffect`、`RiftBoonEffectTier2`、`RiftBoonEffectBoss`、`RiftBoonEffectTier3`）。**一门一类**：同一门无论选 A/B 组哪张卡都落到同一个类 → 一个门最多一个活动实例，避免同类多实例叠加语义未验证的问题。
10. **按钮/重开（F1d）**：`OnButtonPressed` 目前在 `state != Waiting || armed` 时一律 ignored（L518–531）。改为：终态且未 `armed`、且英雄已就绪（本地 pawn 存在且 `Health > 0`，必要时再等一帧）→ `ResetForNewRun()` 后 `armed=true`；非终态/进行中仍 ignored。`ResetForNewRun()` 清单：`UnbindMembers()`、关菜单/停键/停 death listener、`ClearActiveBoons`（幂等）、`CleanupOwnedActors()`（终态应已空）、`ownedActors.Clear()`、`members.Clear()`、清 `boonPickedText/activeBoonCount/sealed*/runStartAt/shards/gateRerolled/waveIndex/next*`、`floorIndex=-1; state=Waiting; endReason=""; ...`；**不得**把 `stopped` 设 false（`stopped` 只在 EndPlay 置真）。`StartRunIfReady` 重新 `EnsureDeathListener()` 并清计数。
11. **`ReceiveEndPlay`/`OnDisabled`/`Fail`**：逻辑沿用；`ReceiveEndPlay` 在终态不走 `Interrupted`（现有 `IsActiveRun` 判定覆盖）；新增 `Extracted` 不在 `IsActiveRun` 内。
12. **静态检查/说明**：更新 `ModSetting` 说明与 README，加入「两章/14 行/10 编号层/模拟收据不入账/BOSS-PROTOTYPE」；产物解包字符串扫描这些词；`ModInfo` 版本 0.7.0。

> 以上编号对应现有 `takeover/probes/EndlessRiftStageE/ModActor.cs`：层表 L222–270、`StartRunIfReady` L722–748、`EnterFloor` L750–783、`BeginCombat` L785–865、`ChooseOffered` L1022–1041、`ClearActiveBoons` L1043–1066、`CompleteRun` L1081–1096、`CompleteFloorIfEmpty` L1098–1114、`Fail/Interrupt` L1116–1151、`ReceiveTick` L1153–1241、`OnButtonPressed` L518–531、`RiftChoiceMenu` L132–183、HUD L84–126。

### 3.4 祝福表（A 组 = 未重抽默认；B 组供 F2 重抽；数值为原创原型调参，不是官方数值）

| 门（层） | GE 类（新/旧） | 组 | 0 号卡 [F6] | 1 号卡 [F7] | 2 号卡 [F8] |
|---|---|---|---|---|---|
| **G0** R2 普通 | `RiftBoonEffect`（旧） | 0 = A（F1/F2 默认） | 余烬·狂怒：`MeleeDamageMultiplier +0.20` | 余烬·坚壁：`ArmorMultiplier +0.30` | 余烬·疾风：`MovementSpeedMultiplier +0.20` |
| | 同上 | 1 = B（F2 重抽） | 余烬·迅击：`MeleeAttackSpeed +0.15` | 余烬·回春：`PassiveHealingPercentage +0.05` | 余烬·铁壁：`ArmorMultiplier +0.30` |
| **G1** R4 普通 | `RiftBoonEffectTier2`（旧） | 2 = A（默认） | 超频·狂怒：`MeleeDamageMultiplier +0.25` | 超频·迅击：`MeleeAttackSpeed +0.15` | 超频·回春：`PassiveHealingPercentage +0.05` |
| | 同上 | 3 = B（F2 重抽） | 超频·疾风：`MovementSpeedMultiplier +0.25` | 超频·坚壁：`ArmorMultiplier +0.35` | 超频·回春：`PassiveHealingPercentage +0.05` |
| **G2** R6 首领 | `RiftBoonEffectBoss`（**新**） | 4（仅 A，不重抽） | 裂隙·狂怒：`MeleeDamageMultiplier +0.35` | 裂隙·疾风：`MovementSpeedMultiplier +0.25` | 裂隙·磐石：`ArmorMultiplier +0.40` |
| **G3** R10 普通 | `RiftBoonEffectTier3`（**新**） | 5 = A（默认） | 回响·狂怒：`MeleeDamageMultiplier +0.30` | 回响·迅击：`MeleeAttackSpeed +0.20` | 回响·回春：`PassiveHealingPercentage +0.06` |
| | 同上 | 6 = B（F2 重抽） | 回响·疾风：`MovementSpeedMultiplier +0.30` | 回响·坚壁：`ArmorMultiplier +0.40` | 回响·回春：`PassiveHealingPercentage +0.06` |

- **沿用 StageE 的实测结论**：只使用 `EGameplayModOp.Additive`；**不要**回到 `MultiplyAdditive`（0.1.0 探针实测回读 0.2 而非 1.2）。
- **属性验证状态**：`MeleeDamageMultiplier`（实测 1.0→1.2→1.45 叠加）、`MovementSpeedMultiplier`（实测 1.0→1.2）已有实机；`ArmorMultiplier`（基线读回 0.997508）、`MeleeAttackSpeed`（基线 1.0）、`PassiveHealingPercentage`（基线 0.0）在 StageE 只是读到基线，**从未实际选中生效**。因此：F1/F2 必须逐张选中 `ARMOR / ASPD / REGEN` 并记录「基线→选中→清除」回读；若某属性读回不符合基线+增量，或效果异常，**把该卡替换为已验证属性（DMG/MOVE）或从池中移除**，并更新文案，不得把未测卡写成已验证。
- **叠加示例（全选狂怒路径）**：`1.0 → 1.2 (G0 +0.20) → 1.45 (G1 +0.25) → 1.80 (G2 +0.35) → 2.10 (G3 +0.30)`；任何终局/死亡/EndPlay 后必须回到 1.0。护甲等其余属性也应回到各自**开局基线**（不是硬写 1.0）。
- **仍然只是「属性回读 + 战斗实际使用该属性」的证据**，不是受控 DPS/减伤 A/B 测量；不得写「伤害提高 110%」。

### 3.5 模拟收据与结算语义（纯内存，不入账）

| 事件 | 内存字段变化 | 结算/HUD 显示（示例） | 是否持久化 |
|---|---|---|---|
| R5 清完（首领 1 提交） | `sealedBosses=1; sealedMarks=5` | 立刻 Toast：`模拟封存（仅本局内存）：印记 +5；无物品` | 否 |
| R7 选择撤离 | `result=Extracted` | 结算：章 1/2、首领 1、击杀 8/26、模拟收据 +5、装备无、未封存无 | 否 |
| R7 选择继续、之后清完 R13 | `sealedBosses=2; sealedMarks=15; result=Completed` | 结算：章 2/2、首领 2、击杀 26/26、模拟收据 +15、装备无 | 否 |
| 继续后死亡/中断 | 保留 `sealedBosses/sealedMarks` 供本局 HUD 展示；`result=Interrupted` | 「已封存（仅本局显示）+5；未封存：第 2 章进度丢失；无存档可恢复」 | 否 |
| 新开一局（F1d）或离开关卡 | 全部清零/丢失 | 新局从 0 开始 | 否 |

- 数值 5/10 取自原方案「第 1、2 位首领印记 5、10」的展示语义（`plan/03` §1.1），**只用于让玩家感知封存/撤离的取舍**；三首领组、装备候选、60 印记兑换、账本、防重均不实现。
- 任何 UI/Toast/报告不得把模拟收据称为「余额」「到账」「已领取」「奖励」。统一词：**「模拟收据（仅本局内存，不入账）」**。

### 3.6 F1d「同实例再来一局」的语义与守卫

- **仅终态可重开**：`Completed / Extracted / Interrupted / Failed` 且 `armed==false`、`stopped==false`、英雄本地 pawn 存在且 `Health > 0`。
- **非终态行为不变**：`Waiting(armed)`、`Entry/SpawnRequest/Fighting/Advance/Offering` 下点按钮仍 `button ignored (state=..., kills=...)`；连点两下时第一下 arm、第二下 ignored。
- **重开 = 全量重置**（3.3 第 10 条清单），不是「保留祝福再打」；上一局的一切（祝福、碎片、模拟收据、击杀、门状态、`ownedActors`、ticket 列表）清零。
- **为什么值得做**：F1 需要至少 3 条实机路径（继续通关 / 撤离 / 继续后死亡），没有同实例重开就要每次退出关卡再进入，QA 成本与不确定性大幅上升；对玩家也消除「一局结束必须重进关卡」的 StageE 遗留限制。
- **风险降级**：若出现旧回调推进新局、旧幽灵敌人、双开、药水/死亡监听残留任一现象，**立即裁掉 F1d**，恢复「终局锁 + 重新进关卡开新局」；F1a–F1c 不受影响，报告如实写「同实例重开未通过/未做」。

### 3.7 F1 验收矩阵

> 约定：`证据` 默认 = 整屏截图（HUD/Toast 文字可读）+ 对应 Toast/自动化日志；构建 ID/时间/预期/实测/证据路径按 StageE 报告格式记录。所有「通过」必须有人眼可从截图文字复核的证据；像素分类器只用作自动化时机，不作为逻辑证据（StageE 曾在 R5 深蓝背景误报一次 `modal`）。

**A. 发布/回滚门禁（F1 阻断）**

| ID | 步骤 | 通过判据 |
|---|---|---|
| F1-00 | 从 StageE 复制工程→StageF；`dotnet build -c Release`；打包；`retoc unpack`；字符串扫描 | 编译 exit 0、日志 0 errors（warnings 数记录）；产物含 `ModActor`、HUD、`RiftChoiceMenu`、`RiftSpawnTicket`、4 个 GE 类；解包/元数据命中「两章」「模拟收据」「不入账」「BOSS-PROTOTYPE」「0.7.0」等；**StageE 0.6.0 源码/发布文件哈希不变** |
| F1-01 | 安装器往返：Verify StageE+Stage-A → 卸载 StageE？**不**；直接 `Install StageF` → Verify 全部 → `Uninstall StageF` → Verify StageE/Stage-A → `Install StageF` → Verify | 全程 exit 0；`~mods` 为 BlueprintLoader、EndlessRift(Stage-A)、EndlessRiftStageE(0.6.0)、EndlessRiftStageF(0.7.0)；日志归档；StageF 安装器只管理自己的目录 |
| F1-02 | 基线回归：新局第一段 R0→R5（A 组不重抽） | R1=2、R3=3、R5=3 只；编号层 `1/5…5/5`、CH 1/2；R2/R4 仍是原 A 组三张卡；`TOTAL KILLS` 在 R5 后 = 8/26；终局文案由两章版替代（R5 后不再 `VICTORY`） |
| F1-03 | 首领三选一：R5 清完 → 等 1.5s | 进入 `R6 BOSS-REWARD`「首领赐福」`CHOICE OPEN`；三张首领卡文案可见（含 `F6/F7/F8` 提示）；鼠标点一张 → 菜单关闭、Toast `APPLIED ...`、HUD `BOONS:` 新增、属性回读=基线+增量（如 DMG 1.0→1.35）；不进入 R7 前不生成任何敌人；双点只应用一次 |
| F1-04 | 继续→第 2 章→通关（核心路径） | R7 点「继续深入」→ 1.5s 后 `R8 ENTRY` → R9 `WAVE 1/2` 3 只生成并击杀 → 1.5s 后 `WAVE 2/2` 3 只 → R10 三选一 → R11 两波×3 → R12 两波×3 → R13 `WAVE 1/2`、`2/2` 各 3 只 → `RESULT: COMPLETED`；`TOTAL KILLS 26/26`、`CH 2/2`、首领 2、模拟印记 +15；全部祝福显示 `(cleared)`；DMG/ASPD/MOVE/ARMOR/REGEN 回各自开局基线；无新生成 |
| F1-05 | 撤离路径（另一局） | R5 清完 → R6 鼠标选首领卡 → R7 点「带着模拟收据撤离」→ 立即 `RESULT: EXTRACTED`；`CH 1/2`、首领 1、击杀 8/26、模拟印记 +5；祝福 `(cleared)`、属性回基线；不出现 R8/新敌人；HUD 停留；按 F1d 再点开新局（或裁掉时 ignored） |
| F1-06 | 继续后死亡（另一局） | R7 继续 → 在 R9/R11/R12/R13 让原生 Zombie 击倒（不喝 E）→ HUD/Toast：`INTERRUPTED - player-died-game-message / owned-cleanup-issued=N`（N 为当时存活归属数）、`run-only boons cleared`；属性回基线；HUD 结算仍显示「已封存（仅本局显示）+5 / 未封存进度丢失」；复活后现场无归属 Zombie、无后续生成、无二次击倒；再点按钮（F1d）开新局 |
| F1-07 | 多波状态机（可在 F1-04 中逐层取证，必要时另局只走到 R9） | 每波：同 tick 3 个请求 → 全部 `post-construct/native setup/spawned` → `ALL 3 ... FIGHTING` → 3/3 击杀 → 1.5s 波间 → 下一波再次 3 个请求；无跳波、无重复计数、无超过 3 个并发请求、无 `spawn-timeout`/`FAILED`；R9/R11/R12/R13 各 6 杀 |
| F1-08 | F1d 重开（若保留） | 终态后点按钮：新局从 R0 开始；`TOTAL KILLS 0/26`、`BOONS: none`、属性基线、模拟收据 0、上一局 `ownedActors` 空；连点两次只开一局；新局进行中点击仍 ignored；英雄未复活（HP≤0）时点击被拒且不 arm。若裁掉 F1d：终局后点击仍 ignored，且报告明写需重进关卡 |

**B. 重要/观测项（不通过则降级描述或移出发布说明）**

| ID | 内容 | 判据/处理 |
|---|---|---|
| F1-09 | 首领卡逐张 | 3 张首领卡各至少选中一次并记录回读；`ARMOR` 等未验证属性若不符 → 换卡或移出池并改文案 |
| F1-10 | 菜单健壮性 | 双击卡只生效一次；Esc 关闭模态后 F6–F8 能否继续选择（通过则记入；不通过标「未测」，不阻断）；菜单打开失败 Toast 提示 F 键、不卡死；`RiftChoiceMenu` 静态量不串门/不串模式 |
| F1-11 | 未触发分支 | 600s 到期、spawn 失败/超时、OnDisabled/换关 EndPlay、非暂停 pawn 缺失：不要求强制触发；实测到就归档，否则明确「未测」；**不得写成通过** |
| F1-12 | 无写入/隔离口径 | 源码扫描无 `SaveGameToSlot/LoadGameFromSlot/ModSettings.Get/Set`、无库存/任务/货币写；Toast/HUD/文档有「模拟收据（不入账）」；未改 Stage-A/StageE/BlueprintLoader；只在 `~mods\EndlessRiftStageF` 新增 |

**F1 最小实机 session 组合**（在用户当次授权、游戏关闭可启动的前提下）：

| Session | 目的 | 关键步骤 | 覆盖 |
|---|---|---|---|
| S1 | 继续→通关（核心） | R2 选狂怒(A)→R4 选狂怒(A)→R6 选首领狂怒→继续→R10 选回响·狂怒→R13 清完→终局后 F1d 再开一局并确认 R0 重置 | F1-02/03/04/07/08、F1-09 部分、叠加 1.0→1.2→1.45→1.8→2.1→清回 1.0 |
| S2 | 撤离 | R2/R4 各选非狂怒（如坚壁/疾风）→R6 选一张→R7 撤离 | F1-05、F1-09 其他属性 |
| S3 | 继续后死亡 | R7 继续→R9 或 R11 中让 Zombie 击倒→复活看残留→再开一局 | F1-06/08、清理回基线 |

> 自动化注意：Mods/暂停不冻结战斗；点击开始后立即 Esc 回战斗；战斗中八方向短挥砍 + 约每 1.6s 按 E 药水；菜单出现即停手点击（StageE 的连续 CUA 程序可改造复用）。若本轮没有当次实机授权，只能完成 F1-00/静态检查并如实标「实机未验证」。

### 3.8 F1 风险与回滚

| 风险 | 影响 | 预防/验证 | 回滚 |
|---|---|---|---|
| 14 行层表/`Advance` 重构导致跳层、卡层、提前结算或无法结算 | 阻断 | 先保持 R0–R5 行为与 StageE 一致（F1-02）；用 `nextFloorIndex/nextWaveIndex` 显式推进；逐层 HUD/Toast 核对；R6/R7/R13 分支单独跑 | 卸载 StageF → 重装 StageE 0.6.0（`Install.ps1 -Action Install`）→ Verify；游戏关闭前提下可再启动 StageE 短测 |
| 祝福从 2 门增到 4 门 + 新增 GE 类漏清 → 属性污染 | **发布阻断**（00-START：主角数据污染零容忍） | 一门一类；4 类兜底清理；每局胜利/撤离/死亡/EndPlay 后回读基线；重开新局后再读；4 门全选路径实测（F2-05/06） | 立即停用 StageF、回 StageE；受影响的测试英雄重进关卡/重启游戏回基线并记录；不要继续在该 hero 上叠加 |
| F1d 同实例重开残留旧票/旧死亡监听/旧菜单/旧怪 | 双开、幽灵怪、误中断 | 全量 Reset 清单 + 守卫；F1-08；双开/连点/未复活检查 | 裁掉 F1d（恢复终局锁）；F1 其余照发 |
| 多波计数/生成失败（卡在 WAVE 1/2、第二波不生成） | 无法通关 | 复用 StageD 已验证波次模式；每波独立 `members/tickets` + 1.5s 间隔；F1-07；`spawn-timeout` 日志 | 退化方案：C2 改为「更多单波层」而非两波（仍用已验证单波路径）；再不行砍 C2，仅保留 C1 + 首领赐福 + 撤离结算（仍是比 StageE 强的增量） |
| 菜单模式扩展后串组/串模式（点首领卡应用了普通卡，或决策按钮被当卡） | 错误属性/错误推进 | `ChooseOffered` 校验 `state/floor/mode/group`；每次 Open 前重设静态量；F1-03/04/05、F1-10 | 回退到 StageE 的固定 3 卡菜单路径（决策改按键/或先只做自动撤离） |
| 600s GE 到期（长局/挂机） | 祝福提前失效但 HUD 仍列 | 正常验证局 <10 分钟；不宣称到期路径；记录为已知限制（StageE 也未测 600s 到期） | 文档标注；勿在验收局外挂机 |
| 自动化像素判断误报/漏报 | 误点、漏选、证据不可用 | 以 HUD/Toast 截图文字为最终判据；连续 CUA 状态机；每次菜单出现后人工复核截图 | 重跑该 session；不引用误报帧作为证据 |
| 未获当次授权/游戏未关闭 | 越界 | 实机前确认授权与进程状态；否则只交离线构建 | 不启动游戏，报告「实机未验证」 |

---

## 4. F2（0.7.1）：局内碎片 + 重抽 + 4 门祝福叠加

> 前置：F1（0.7.0）实机通过。F2 只改「局内碎片整数 + 补给门菜单 + 祝福 A/B 组」，不新增引擎接口、不碰存档/货币/治疗。

### 4.1 用户可见体验

- HUD 增加一行 `SHARDS n`（与 `BOONS` 分开；**不叫印记**，与局外印记区分）。新局显示 `SHARDS 3`。
- 每次清完普通战斗层 +1，清完首领占位层 +2（Toast 同时提示 `+1 shard` / `+2 shards`）；层号/波次结束才发，不在层开始或波间发。
- 到达可重抽的补给门（R2/R4/R10，G0/G1/G3）时，菜单除三张卡外多一个按钮：**「重抽本组 · 花 3 碎片换一组三选一（本门仅 1 次）」**；菜单顶部显示当前 `碎片 n`。
  - 点击且 `n ≥ 3` 且本门未重抽 → 扣 3、三张卡换成该门的 **B 组**（文案可见变化）、`shards` 减 3；然后关闭旧菜单并重开新菜单；玩家从 B 组三张里选一张（也可不选就退出——但必须选一张门才关闭，和 StageE 一致）。
  - `n < 3` → 不扣费、不换组；Toast `碎片不足：需要 3，当前 n`；原三张卡仍可选。
  - 已重抽过本门 → 不再显示重抽按钮/再点无效果、不扣费；B 组保持。
- 首领赐福门（R6）**不可重抽**（首领奖励不刷）；F2 的碎片只用于普通补给门。
- 结算：显示剩余碎片，并明确「碎片不带出（不写存档/货币/余额）」；新一局重置为 3。
- **碎片不是印记**：不入账、不兑换、不带出；与模拟印记分开显示。

**菜单文案示意（R2 初始）**：

```text
无尽裂隙 · 补给抉择                          [碎片 4]
从三项中选一项临时祝福。只在本局有效，结算/死亡/退出时移除。
[1] 余烬·狂怒  | 近战伤害倍率 +0.20  [F6]
[2] 余烬·坚壁  | 护甲倍率 +0.30      [F7]
[3] 余烬·疾风  | 移动速度倍率 +0.20  [F8]
[重抽本组] 花 3 碎片换一组三选一（本门仅 1 次）        [碎片 4 → 1]
```

**重抽后**：三张卡变为 B 组（`余烬·迅击 / 余烬·回春 / 余烬·铁壁`），顶部 `[碎片 1]`，不再显示重抽按钮或显示「本门已重抽」。

### 4.2 碎片收支与对原方案的偏离（要写进报告）

| 项 | 原方案（`plan/03` §2.1、`rules.json` rewards/trade） | StageF F2 原型 | 偏离说明 |
|---|---|---|---|
| 起始碎片 | 0 | **3** | StageE 结构每章只有 2 个普通战斗层（+1/+1），按原值第一门永远凑不到 3 片重抽；给起始 3 片让玩家在第一门就能体验重抽 |
| 普通战斗层 | 每关 1 片 | 每清一层 +1（R1/R3/R9/R11） | 沿用；无风险门/长关加成 |
| 首领层 | 2 片 | 每清一层 +2（R5/R13） | 沿用 |
| 重抽 | 3 片/关，最多一次 | 3 片/门，最多一次；仅 R2/R4/R10 | 首领赐福门 R6 不重抽；保留「一次」约束 |
| 治疗/调词条/强化/商店 | 有（1/2/3 片等） | **没有** | 不写生命/装备；这些需要未验证的写入与库存，不纳入 |
| 结算 | 带出/账本 | 不带出；新局重置 | 纯内存 |

**预期收支（原型调参，非平衡结论）**：新局 3；R1 清后 4；R2 重抽后 1；R3 清后 2；R4 若重抽则不足（2<3）→ 只能选原 A 组；R5 清后 4；R6 首领门（不重抽）；R7 继续；R9 清后 5；R10 重抽后 2（选 B 组）；R11 清后 3；R12 清后 4；R13 清后 6。一局最多收入 11（3+4+4），最多可花 9（3 门 ×3），**不会为负**。若 R2 不重抽而 R4 重抽、或 R10 不重抽，路径同样成立。

**重抽后的祝福与 GE 类**：A/B 组共用**该门的 GE 类**（G0→`RiftBoonEffect`，G1→`RiftBoonEffectTier2`，G3→`RiftBoonEffectTier3`）；每门只选一张，所以每门仍最多一个活动实例、每类最多一个实例。**不得**把 A/B 做成两个新类（那会变成 7 个类且同类多实例叠加未验证）；也**不得**让 B 组卡落到别的门类。`ClearActiveBoons` 只需继续覆盖 F1 的 4 个类。

### 4.3 F2 改动点（给实现者）

1. 运行态新增：`int shards`、`bool[] gateRerolled`（按行或按门 G0–G3，长度 14 或 4）、`int[] gateCurrentGroup`（可选；或由 `FloorOfferGroup(floorIndex)` + `gateRerolled` 推导）。
2. `StartRunIfReady`/`ResetForNewRun`：`shards = 3`；清 `gateRerolled`；清用过的 B 组。
3. 发片：`CompleteWaveIfEmpty` 在**一层最后一波清完**时按 `FloorKind` 发：Combat +1；Boss +2（R5/R13）；Supply/BossReward/Decision/Entry 不发。发片 Toast 可并入清层 Toast。
4. `FloorOfferGroup(i)` 或 `CurrentOfferGroup()`：基础组 0/2/4/5；当 `gateRerolled[i]` → 1/3/6（R6 组 4 不可重抽）。`BoonClassForGate(i)`：G0→`RiftBoonEffect`、G1→`RiftBoonEffectTier2`、G2→`RiftBoonEffectBoss`、G3→`RiftBoonEffectTier3`。`OfferLabel(group,index)`/`ShortBoonName`/`BoonAttribute`/`BoonMagnitude` 扩到 7 组（见 3.4 表）。
5. `RiftChoiceMenu`：`Boon` 模式下若 `PendingRerollable && !PendingRerolled` 追加第 4 个按钮调用 `owner.RequestReroll("menu")`，并显示 `碎片 n` / 已重抽状态；`PendingShards/PendingRerollable/PendingRerolled/PendingCost` 在 Open 前设置。
6. `RequestReroll(string source)`：
   - 守卫：`state==Offering`、当前层可重抽、`!gateRerolled[f]`、`shards >= 3`；否则 Toast 原因并返回。
   - 成功：`shards -= 3; gateRerolled[f]=true; CloseChoiceMenu(); BeginSupply(floorIndex)`（用现有键监听，不重复 Ensure；或 `EnsureChoiceKeys` 幂等）；Toast `REROLL ... -3 shards (remaining n)`。
   - **扣费/换组只发生一次**；若重开菜单返回 null：Toast「菜单未打开，请按 F6/F7/F8 从新一组选择」；不二次扣费、不回滚已换的组（卡片通过键仍可选）；记入未测/观测项。
7. `ChooseOffered`：用 `CurrentOfferGroup()` + `BoonClassForGate(floorIndex)`；校验 `index` 在当前组 0–2；校验 `state==Offering && kind==Supply`（R6 用 BossReward 走同函数但 `kind` 判断要区分；建议统一 `IsBoonOffering()`=Supply|BossReward 且用 `floorIndex` 定位）。
8. `HudText`：加 `SHARDS n`；结算加剩余碎片与「不带出」。
9. `ModSetting` 说明/README 更新：碎片是局内原型、重抽 3/门限一次、仅 R2/R4/R10、无治疗/商店/兑换。

### 4.4 F2 验收矩阵

| ID | 级别 | 场景/步骤 | 通过判据 |
|---|---|---|---|
| F2-00 | 阻断 | 构建/安装/回滚（0.7.1），并在 0.7.1 上重跑 F1 核心路径 | 编译 0 errors；安装器往返/Verify 同 F1-01；`~mods` 目录不变；F1-03/04/05/06/08 在 0.7.1 上仍有截图证据（回归） |
| F2-01 | 阻断 | 碎片发放账本 | 新局 `SHARDS 3`；R1 清后 4；R2 重抽后 1；R3 清后 2；R4 后仍 2（无重抽）；R5 清后 4；R9 清后 5；R10 重抽后 2；R11 清后 3；R12 清后 4；R13 清后 6；结算显示 6 不带出；R6/R7/R8 不改变碎片 |
| F2-02 | 阻断 | 重抽成功 | R2 初始 4 片时点重抽：菜单换成 B 组 3 张（文案不同）；`SHARDS 1`；Toast `REROLL ... remaining 1`；从 B 组鼠标选一张 → 菜单关闭、HUD 显示对应 B 组祝福、属性回读=基线+该卡增量（如 ASPD +0.15）；进入 R3；只扣 3 |
| F2-03 | 阻断 | 碎片不足 | 上述路径到 R4 时 `SHARDS 2`，点重抽：不扣、不换组；Toast `碎片不足：需要 3，当前 2`（文案可调，需含需要/当前）；仍可正常选 A 组卡并推进；`SHARDS` 仍 2 |
| F2-04 | 阻断 | 本门限一次 | R2 重抽后：重抽按钮消失（或再触发被拒：`already rerolled`），无扣费、无第二次换组；B 组保持；另可验证「R2 不重抽」路径：R1 后 4、R3 后 5，R4 可重抽一次→剩 2（另一局/另一路径） |
| F2-05 | 阻断 | 完整局 4 门叠加/清理/结算 | 走 S1 变体：R2 重抽→选 B 组（如 回春/迅击）；R4 不重抽→选 A；R6 选首领卡；R7 继续；R10 重抽→选 B 组；R13 清完 → 4 个祝福全部出现（含重抽后的卡名）；属性逐级/各自回读符合；`RESULT: COMPLETED`；4 类全部清除、各属性回开局基线；结算 `SHARDS 6（不带出）`、模拟印记 +15 |
| F2-06 | 阻断 | 四类清理兜底 | 继续后死亡路径（重抽一两次后）与胜利路径分别验证：所有门类祝福清除回基线、无残留、新局 `SHARDS 3` 且无前局 buff；死亡后 `owned-cleanup-issued=N` 与现场无残留 |
| F2-07 | 重要 | 重抽后立刻死亡/不选卡 | R2 重抽（扣 3）后让 Zombie 击倒（不选卡）：`INTERRUPTED`；菜单关闭、无残留 GE、不进入 R3；碎片已花费不回退，新局重置为 3；不卡在 Offering、不重复扣费 |
| F2-08 | 重要 | 新属性逐张验证 | `ArmorMultiplier / MeleeAttackSpeed / PassiveHealingPercentage` 各至少选一次（含 B 组卡），记录「开局基线→选中回读→清除回读」；若某属性不符/不生效 → 该卡换为 DMG/MOVE 或移出池并改文案；报告中区分「已验证属性」与「仅编译未测」 |
| F2-09 | 重要 | 菜单/回调健壮性 | 重抽关闭旧菜单再开新菜单无旧按钮残留回调；新组点击用对 index/组；`Pending*` 静态量不串门；双击卡/连点重抽不重复扣费；Esc 行为如实记录 |
| F2-10 | 观测 | 重开菜单失败 | 代码审查（不可强制触发）：失败时 Toast F6–F8、不二次扣费、不卡死；不宣称实机通过 |
| F2-11 | 观测 | 600s 到期 / spawn 失败 / EndPlay | 同 F1-11：不强制、未测如实写 |

**F2 最小实机 session**：可在 S1（F1 继续→通关）中直接覆盖：R2 重抽→选 B（如 `余烬·回春` 或 `余烬·迅击`）→ R4 试重抽（不足）→ 选 A 组 → R6 选首领卡 → 继续 → R10 重抽→选 B → R13 清完 → 结算；再用一局死亡路径验证清理（可在 S3 上做，选 2–4 张不同门祝福含 B 组）。

### 4.5 F2 风险与回滚

| 风险 | 预防/验证 | 回滚 |
|---|---|---|
| 多扣/少扣/负数/重复扣费 | 纯整数 + 明确顺序（守卫→扣→换组→重开）+ `gateRerolled`；F2-01/02/03/04/07 | 若账目有缺陷：先发「F2 无重抽版」（保留碎片展示或直接回 F1 0.7.0）；不带着错误扣费上线 |
| 重抽后选错卡/属性错配（组与类不匹配） | `CurrentOfferGroup` + `BoonClassForGate` 单点映射；7 组表逐项核对；F2-02/05/08 | 回退到 F1 的 A 组固定表；或关闭重抽入口 |
| 新属性（ARMOR/ASPD/REGEN）实际不生效或回读异常 | F2-08 逐张实机；失败即换卡/移池；不宣称 | 相关卡换回已验证 DMG/MOVE；报告更新 |
| 4 门 GE 清理漏类/残留 | 4 类兜底 + 死亡/胜利/重开三路回读；F2-06 | 停用 StageF，回 StageE；污染英雄记录 |
| 重开菜单在旧按钮回调里触发重入 | 关闭旧菜单后再重开；`Pending*` 先设后开；handler 仅取局部 owner；F2-09 | 改为「先关菜单、下一次 tick 再开」或裁掉重抽 |
| 600s 到期 / 长局表现 | 正常局 <10 分钟；不宣称到期；记录 | 文档限制 |

---

## 5. F3（可选，0.8.0）：逻辑选门 + 第二章层序变体 + 门控的敌人升级

> 只有在 F1、F2 先后实机通过、且当次仍有实机窗口时启动。F3 任一子项出问题都可独立裁掉；**F1+F2 已是本稿建议的可交付主体**。

### 5.1 建议内容（按性价比排序）

| 子项 | 做法 | 复用的原语 | 用户可见收益 |
|---|---|---|---|
| **F3a 稳/险逻辑门** | 在 R2 选择后与 R10 选择后各开一次 **2 按钮门菜单**（复用 `RiftChoiceMenu` 的 Decision 模式，不占层数）：<br>· **稳路**：下一战斗层按原表；<br>· **险路**：下一战斗层 **+1 波（+3 只）**，清完该层额外 **+1 碎片**（只清完才发）。<br>例：R3 稳=1×3；险=2×3（+1 片）；R11 稳=2×3；险=3×3（+1 片）。首领层 R5/R13 不参与险路，保持封存语义与难度口径 | 多波（F1）+ 碎片/门菜单（F2） | 「为了多拿 1 片，要不要多打一波」的即时取舍，最接近原方案「风险门」的精神 |
| **F3b 第二章层序变体** | 用本模组自己的 `runSerial`（同实例第几局，F1d 后自然递增）轮换第二章层序：<br>· 变体 A：战(两波) → 补 → 战(两波) → 战(两波) → 首领(两波)（= F1 原表）<br>· 变体 B：战(两波) → 战(两波) → 补 → 战(两波) → 首领(两波)<br>HUD 显示 `LAYOUT A/B`；不引 RNG、不读存档，只换行的顺序/补给门位置（R10 ↔ R11 互换种类） | F1 层表 + 按行 `FloorKind/Group/Waves` 查表 | 连续开两局第二章节奏不同，提升重复游玩；为将来真正的 seed/层表变体打样 |
| **F3c（条件项）更强原生 tag** | 仅当 `takeover/research/stageF-mob-candidates.md` 给出候选，且**独立小探针**先在离线测试英雄上实机通过：单只 `RequestSpawnActorBP` 生成 → 敌对/会攻击 → 可受伤/可击杀 → `DeprecatedActorTeardown`+destroy → 复活后无残留、无崩溃 → 连续 3 次可重复；再把 R13（或 R12）的 Zombie 替换为候选 tag。**Boss 仍是占位**，HUD 标 `ELITE-PROTOTYPE` / 保留 `BOSS-PROTOTYPE`；不借一代名称/数值 | `RequestSpawnActorBP` + 既有归属/清理 | 敌人外观与压力更像「关卡升级」，仍需明确非真实 Boss |

### 5.2 F3 验收要点（若启动）

| ID | 判据 |
|---|---|
| F3-01 | 两处门菜单实际出现（2 按钮、显示稳/险的敌人数/波次/碎片预告）；鼠标选险路后 HUD 显示险路生效；选稳路按原表推进；不占编号层（章内层号不变） |
| F3-02 | 险路：下一战斗层多 1 波（HUD `WAVE 1/2→2/2` 或 `1/3→3/3`），清完该层 `SHARDS +1`（基础 +1 之外）；若中途死亡不发额外片；不出现超过 3 并发请求 |
| F3-03 | 稳路：无额外波、无额外碎片；全流程 R0→R13 仍可通关（26 杀 + 险路额外 6/3 杀按所选）；F1/F2 关键验收回归 |
| F3-04 | 变体 B 的第二章节层序与 HUD `LAYOUT B` 可见；同一关卡实例连续两局看到 A/B 不同节奏；数值/祝福清理与 F1/F2 一致 |
| F3-05 | 若换 tag：附独立探针的实机证据（生成/敌对/可击杀/清理/无残留/连续 3 次）；未通过则不换，并保留 `BOSS-PROTOTYPE` |
| F3-06 | 任一门/变体/新 tag 出现卡死、残留、双开、属性异常：裁掉对应子项并回 0.7.1；F1/F2 的关键截图在 0.8.0 上重跑 |

### 5.3 F3 风险/回滚

- 新增一维菜单状态（门选择）→ 串模式/重复打开/漏推进风险，按 F1-10/F2-09 同样的守卫与单次打开逻辑；出问题裁 F3a。
- 险路多波会拉长单局与验证时长；把「险路 +1 片」控制在普通战斗层，不动首领层。
- F3c 的 tag 风险最高（AI、受击、掉落、清理都未知）；**不进 F1/F2 门槛**，失败只回滚 tag 替换，不影响层表/碎片。
- 回滚：卸 0.8.0 → 装 0.7.1（F2）或 0.7.0（F1）→ Verify；发布目录与安装器均独立保留。

---

## 6. 不宣称清单（禁语 → 事实 → 建议说法）

| 不能写/不能说 | 事实边界 | 建议说法 |
|---|---|---|
| 「完整肉鸽」「原版 Tower 移植」「无限塔」 | 单真实关卡内的逻辑层，元素原创/占位；F1/F2 只有两章固定内容 | 「单场景两章塔式远征原型（StageF）」 |
| 「无限层」「无尽模式」 | 两章共 10 个编号层（14 行含启封/结算节点），R13 后结束；F3 也只是变体 | 「两章（10 个编号层）演示；每章 5 层后结算」 |
| 「真实 Boss」「Boss 战」「首领 AI」 | R5/R13 仍是 3 只原生 Zombie（第二章为两波 ×3）占位，无 Boss 实体/专属招式 | 「首领压力占位（HUD 标 `BOSS-PROTOTYPE`）」 |
| 「真实奖励」「发奖」「印记到账/余额」「装备候选」 | 只有本局内存的模拟收据预览（+5/+10），不写任何存档/余额/背包；无物品 | 「模拟收据预览（仅本局内存，不入账）」 |
| 「首领会封存收益，死亡也能保住」 | 仅本局 HUD 显示；离开关卡/重开即丢；无账本 | 「本局内展示已封存预览；不持久化」 |
| 「存档」「续局」「安全回营」「退出恢复」 | 无存档；死亡/退出只做清理与回基线，不恢复进度 | 「死亡/退出即清理，无续局」 |
| 「图腾」「复活」「补命」「三条命」 | 未实现；死亡即 Interrupted | 「死亡中断并清场（无图腾/无原地复活）」 |
| 「驿站」「商人」「商店」「治疗」「兑换」「60 印记换装备」 | 未实现；F2 只有碎片重抽 | 「仅局内碎片重抽（R2/R4/R10，3 片/门限一次）」 |
| 「换图」「多个战斗空间」「6 个战斗空间」「地下/筛界」 | 始终在同一真实关卡实例；层是逻辑行 | 「同一真实关卡内的逻辑层」 |
| 「P1 最小闭环通过」「P2 可玩切片」「首个可玩切片覆盖 6 空间/2 Boss/4 目标」 | 缺种子/临时角色/真实首领/图腾/存档/账本/多空间；原 T01–T24 未按原义执行 | 「单场景可玩原型（StageF）；未达原 P1/P2 门槛」 |
| 「T01–T24 通过」「G1–G6 通过」「P0 阶段通过」「3 轮 300 秒稳定性」 | 仅 StageF 自有验收矩阵；G1/G2/G3/G4/G5/Audio 未过；无正式 3×300s | 「仅通过 StageF 验收项 SF/F1/F2-xx；T/G 项未按原义执行」 |
| 「双开局」「四套」「空手」「直接进入」「英雄远征」「首关拾取」 | 未实现；只支持离线测试英雄 + Mods 按钮 | 「离线测试英雄 + Mods 入口」 |
| 「手柄全流程」「原生音效」「多人」「可访问性」 | 未实现/未听音/未测 | 「键鼠 + 离线单人原型」 |
| 「伤害提高 110%」「减伤 40%」「难度曲线/平衡已调好」 | 仅属性回读（Additive）与真实战斗使用该属性；无受控 DPS/减伤测量；难度只靠数量/波次 | 「已实测属性回读与叠加；难度仅多波占位；非平衡结论」 |
| 「同 seed 同结果」「100 种子长跑」「种子复现」 | F1/F2 无种子；F3 的变体也只是同实例轮换 | 「未实现种子复现」 |
| 「碎片经济/印记体系已实现」「无风险」 | F2 碎片为原型子集且起始 3 片偏离原值；无治疗/商店/兑换；印记仅展示 | 「原型级碎片重抽 + 模拟收据预览」 |
| 「全系统零写盘」 | SDK 自动注入的 Mark/Trail 可能写 `NeoRune_*_Trail.sav` | 「本模组源码没有主动写游戏存档/背包/任务/货币」 |
| 「StageF 已实机通过」 | 本稿只是计划；F1/F2/F3 尚未实施 | 报告前先完成构建与实机证据；未做就写「未验证」 |

---

## 7. 实施顺序、工作量与决策点（给 lead 的建议）

### 7.1 推荐顺序（严格串行发布）

1. **准备（不启动游戏）**：冻结 StageE 0.6.0 作为回滚基线（记录 `probes/EndlessRiftStageE`、`release/EndlessRiftStageE-0.6.0` 哈希，保持只读）；确认构建环境（`dotnet`/NeoRuneExtended 1.2.0，沿用 StageE README）；确认 `~mods` 当前状态与游戏已关闭；确认用户当次实机授权。
2. **F1（0.7.0）**：单写者实现 → 编译/解包/静态检查 → 安装 Verify → 3 个核心 session（继续通关 / 撤离 / 继续后死亡）→ 回滚往返 → 写 `STAGE-F-REPORT.md` → 交回滚。
3. **F2（0.7.1）**：在 F1 实机通过后改；重跑关键 F1 路径 + 碎片/重抽矩阵（F2-01..08）→ 报告。
4. **F3（0.8.0，可选）**：只在 F1/F2 通过且时间/授权仍允许时做；或把窗口让给 task-5 的 boss tag 单只探针 / task-7 的换图最小实验（二者都先独立探针、不进 StageF 发布）。

### 7.2 粗估（相对 StageE 的体量；不是工期承诺）

| 迭代 | 源码/资产改动 | 实机最小 session | 主要难点 |
|---|---|---|---|
| F1 | 复制工程 + 约 +200–300 行（层表、波次、三个新节点、菜单模式、汇总、重开）+ 2 个新空 GE 类 | 3 个（可各 5–10 分钟，含启动/进入关卡） | 14 行状态机不回归、多波、终局重开清理 |
| F2 | 约 +150–250 行（碎片、重抽、7 组文案、B 组数值、HUD） | 1 个完整局 + 1 个死亡局（可并进 F1 的 session 重跑） | 账目边界、菜单重开/回调、未验证属性 |
| F3 | 约 +200–400 行（门菜单、变体、险路发片）；tag 替换另需独立探针 | 2–3 个 | 多一维菜单状态、可选 tag 风险 |

### 7.3 关键决策点（请 lead 明确）

- **D1**：是否按 F1→F2 为默认承诺、F3 仅可选？——建议是。
- **D2**：F1d「同实例再来一局」是否纳入 F1？（建议纳入；若不稳可独立裁掉；这样测试 3 条路径不必反复离开关卡。）
- **D3**：是否接受「起始 3 碎片」的原型偏离？（建议接受并写进报告；否则第一门无法重抽，F2 的体验会推迟到第二章。）
- **D4**：`ARMOR / ASPD / REGEN` 三张未实测卡是否纳入 F1/F2？——纳入但作为**必须逐张实机确认**的项；不通过就换回 DMG/MOVE，不宣称。
- **D5**：实机窗口与当次授权何时有？若本窗口只有离线时间：先完成 F1 实现+编译+静态检查（明确标未实机），**不要**借旧 StageE 授权自动启动游戏。

### 7.4 建议的交付物与证据命名（沿用 StageE 惯例）

- 源：`takeover/probes/EndlessRiftStageF/`（`EndlessRiftStageF.csproj`、`ModActor.cs`、`README.md`）
- 发布：`takeover/release/EndlessRiftStageF-0.7.0/`（F1）、`...-0.7.1/`（F2）、`...-0.8.0/`（F3，若做）：payload 三件套 + `Install.ps1` + `SHA256SUMS.txt`；可另打 zip。
- 证据：`takeover/evidence/stageF070-build.log`、`stageF070-unpack.log`、`stageF070-rollback-roundtrip.log`、`20261220-stageF070-<session>-<step>.png`、`STAGE-F070-EVIDENCE-SHA256.txt`；报告 `takeover/STAGE-F-REPORT.md`。
- 每条验收记录：构建 ID、时间、session、预期、实测（截图文字）、证据路径、通过/未测/失败；未测项单列，不与通过混算。
- 报告五段式（沿用 00-START）：已交付、如何复现、证据位置、风险、下一步。

---

## 8. 依据索引（本稿引用的事实来源）

**原方案（只读）**

- `plan/00-START.md` L5（P0 现状/宿主验收 0/3）、L27–35（任务与红线：「永久奖励保持关闭」等）、L47–49（边界与 P1 玩法评审画面）。
- `plan/01-设计与可行性.md` L43–49（双开局/入口/续局）、L50–81（制式套与空手）、L83–105（每五关区段/两门/硬约束）、L126–133（每关奖励/碎片/成长）、L135–148（图腾）、L150–163（局外收益）、L164–178（难度）、L180–187（续玩/内容目标/发布指标）。
- `plan/02-工程执行手册.md` L104–114（P0–P4 阶段门槛）、L116–122（P1 第一批改动）、L124–147（T01–T24 与 P0/P1 优先级说明）。
- `plan/03-奖励商店与地图推进.md` L7–13、L23–35（封存/三首领组/印记 5-10-15/装备候选）、L49–67（普通关、商人与碎片/重抽/治疗）、L75–76（首领卡与基础 +5）、L107–114（T17–T20）。
- `plan/04-节奏与界面交付.md` L7–26（时长预算）、L28–36（筛界曝光）、L45–54（界面动作）、L80–85（T21–T24）。
- `plan/05-技术路线与实机验收.md` L41（宿主验收 0/3）、L49–59（3×300 秒稳定性与 G1–G6/Audio）、L63–70（迁移与交付）、L72–74（边界）。
- `plan/rules.json`：`totem`（initial/cap/restoreHpPct 50/graceMs 3000）、`rewards`（normalPoints 1/riskBonus 1/longBonus 1/bossPoints 2/rerollCost 3）、`trade`（reroll 3/heal 3/retune 2/improve 3/healPct 30）、`payout`（cycle 3/marks [5,10,15]/targetCost 60）、`productionDefaults`（永久奖励 false、联机 false）。

**本机现状**

- `takeover/STAGE-E-REPORT.md`：§一（结论与边界）、§三（实现结构/祝福表）、§四（Additive 修正）、§五（整局时间线/24.9 秒）、§六（死亡清理）、§七（验收矩阵/未测项）、§八（无主动写盘）、§九（下一步）。
- `takeover/TOWER-SYSTEM-RESEARCH.md`：§六（12 模块对照）、§七（StageE 架构图）、§八（下一步：Boss tag 探针、不直接写库存、层表版本化、长程清理）。
- `takeover/STATUS.md` L3–11（当前部署/结论/未做项）。
- `takeover/probes/EndlessRiftStageE/ModActor.cs`：L84–183（HUD、`RiftChoiceMenu`）、L193–331（常量、层表、字段、Offering 文案）、L500–531（死亡监听、`OnButtonPressed`）、L624–639（`CleanupOwnedActors`）、L722–865（开始/进层/`BeginCombat` 同 tick 请求）、L948–1066（`ApplyBoon`/`ChooseOffered`/`ClearActiveBoons`）、L1081–1151（`CompleteRun`/`CompleteFloorIfEmpty`/`Fail`/`Interrupt`）、L1153–1241（`ReceiveTick`）。
- `takeover/probes/EndlessRiftStageE/README.md`（构建/部署/实测与未测）；`takeover/evidence/STAGE-E060-EVIDENCE-SHA256.txt`、`stageE060-rollback-roundtrip.log`。

**并行研究接口（写入时进行中，本稿未引用其未定结论）**

- `takeover/research/stageF-mob-candidates.md`（task-5，`mcd2-boss-researcher`）→ 仅 F3c/独立探针。
- `takeover/research/stageF-scene-transition-options.md`（task-7，`scene-transition-analyst`）→ 不进 StageF，未来 StageG 探针。

---

*本稿完。StageF 的「通过」只能在完成构建、安装、实机与回滚证据之后写；在此之前，以上全部为待验证计划。*
