# StageG 硬骨头移交：原生 Boss 完整闭环 + 多场景切换

**给下一手 AI 的独立任务书、完整方案回放、经验教训与资料索引**  
打包时间：2026-12-20 14:10（Asia/Shanghai；14:40 增补场景口径、token 预算与查资料方法）  
打包人：StageF 接手 AI（lead）  
当前基线：`EndlessRiftStageF 0.7.0`（已实机验收）

> **进程注记（2026-12-20 14:11 首次实测，14:36 复查仍在）**：上一轮验收结束/本文档开始打包时无 Dungeons 进程；但在 **14:01:18 检测到外部启动了 `Dungeons.exe`（PID 34664）/`Dungeons-WinGDK-Shipping`（PID 41524）**。它不是本移交文档/前一位 AI 启动的，**未被触碰、未关闭**。接手 AI 若要独占操作游戏，请先确认这个窗口是否属于用户或其他 AI；不要直接关闭别人正在使用的游戏进程。

> 一键转交包：`takeover/STAGE-G-HARDEST-HANDOFF-BUNDLE.zip`，内含本文、一页速览 `STAGE-G-HANDOFF-QUICKSTART.md`、原方案全文 `handoff/original-plan-v1.1/`、关键研究、`RiftBossProbe 0.1.1` 源码/发布、`STAGE-F-REPORT.md` 与包内 SHA256SUMS；单独传本文也可读，原始方案关键内容已写入附录 A。

> 如果上下文/时间紧：先读一页速览 `STAGE-G-HANDOFF-QUICKSTART.md`（约3–5分钟）；本文用于按章节深入。

> 本文是**给另一个 AI 的工作交接文档**，可单独阅读。要求随附的三块内容都在这里：
> - **之前完整的整个肉鸽系统方案设想** → **附录 A**（并已把原始方案全文+UI 原型复制到 `takeover/handoff/original-plan-v1.1/`，§6 有索引）。
> - **前一位 AI 的经验/教训** → **§5**（含环境、CUA、构建部署、已踩过的坑、哪些结论不能信）。
> - **查询到的相关资料** → **§6**（本地研究资料 + 外部链接 + 每条资料的用途/可信度/边界）。

> **预算与工作方法速览（详情 §8–§9）**：本文约 111KB / 56.6k 字符，按中英混合粗估约 **28k–48k tokens**（不同 tokenizer 有差异，见 §8）。不要一上来把整个 bundle 全塞进上下文；建议先读本文 §0–§4、§8–§9，再按需 `rg` 本地资料。**只做 Boss 闭环**建议预算约 **350k–700k tokens**；**Boss + 1 个最小场景 C0** 约 **700k–1.5M**；若要做 Boss + 6+2 灰盒场景 **1.5M–3M**（粗估、含返工余量，详见 §8.2）。预算 ≤200k 时只选一个窄目标（例如只修读数/只做一房 C0），不要同时开三条线。遇到困难先查资料/先例/API dump（§9），不要靠连续盲试烧 token。

---

## 0. 先看这一段：你的任务是什么

**代号：StageG-HARD。** 你接手的不是再做一层数值或一个菜单，而是完整方案里当前**最耗真实机时、最不确定、也最卡进度的三块硬骨头**：真实原生 Boss 闭环；原生多场景/切关；以及把当前“一张开放地图里换逻辑层”改成 **原方案所说的“一关一张独立微副本/战斗空间”生产线**——短关可以是一间小 Arena，中/长关可以是多段路线、目标与支路；**不是一整个开放世界，也不全是封闭小房间**。

### 主攻（必做，约 70%）：真实原生 Boss 的完整战斗闭环

把现有 `RiftBossProbe 0.1.1` 从“**能生成 Soul Witch**”推进到：

1. 修好探针读数（A0）：目标是否敌对、是否可被选为目标、Boss/英雄 HP、Boss 类型 tag；
2. 实机证明（G2–G3）：Boss 会打英雄；真实玩家攻击能打到 Boss、能把它击杀/出现死亡；
3. 清理与稳定（G4–G5）：清理 Boss 与它召唤的增援，不残留、不误删原生怪；不崩、可复现，至少重复 ≥3 轮（10 轮更好）；
4. **安全隔离门 S（独立于原 G1–G5，但同样必须过）**：证明/否定击杀会触发掉落、任务进度、背包/货币写入；未隔离前不得接入；
5. 把已经过 **G1–G5 + 隔离门 S** 的 Boss 小型化接入一个 **独立 StageG 试验版**（不能直接改已验收的 StageF 发布包；接入前保留 `BOSS-PROTOTYPE` 回退开关）。

> 术语：这里 **G1 生成 / G2 敌对 / G3 可受伤可击杀 / G4 清理无残留 / G5 不崩可复现** 沿用 `research/stageF-mob-candidates.md` §6 的 Boss 验收门。它与原方案 `05-技术路线与实机验收.md` 里早期能力的 G1–G6 **同名不同义**，不要混。**安全隔离门 S** 是前一位 AI 额外强调的：原生击杀奖励/存档副作用必须单独证明，不在 G1–G5 的“清理”里自动成立。

**如果只能交付一件事：交这个。** 已有生成成功的基础，是投入产出比最高、最可能真正解锁“真 Boss”的路线。若击杀/奖励隔离无法证明，就明确停在“敌对、可受伤、血条真实变化/可选中”阶段并写清证据，**不得把生成成功冒充 Boss 已接入**。

### 并行场景线（约 30%，独立里程碑，不阻塞主攻）：真实切关探索 + 独立战斗空间/微副本生产线（StageG-B / StageG-C）

当前整个游戏只是**一张真实关卡场景里的逻辑层表**。完整方案要求不同地貌、不同布局、至少 6 个普通战斗空间与 2 个首领空间。**场景制作需要交给你，但不要先做“一整张大地图”，也不要一口气做 6 张成品图**：先证明“一块小竞技场能被游戏正确承载并打完一波原生战斗”，再复制扩展。具体制作方法、三条技术路线、UE5.6 工具和工作步骤见 **§4.3**。在 Boss 等待/重启的间隙，先做：

1. **G0 只读**：读当前 `World.LevelName`、QuestRunner 状态、已加载 `ATeleportActor` 的 `Destination.Level / IsActive / IsLocked / DoorwayClusterGameplayTag` 等；只读，不调用写接口。
2. 若存在 active+unlocked 的原生门：**G1 用游戏正常路径走到/交互到门**，看能否切到另一张可战斗原生关卡，记录切换前后 level、pawn、UI、可生成 Zombie 与否。
3. `UGameplayStatics.OpenLevel` 属于高风险最后手段：**未经用户明确批准、没有完整存档备份与恢复方案前不要调用**；不要调用 `ActivateQuest/AbandonQuest/DeclareNewCheckpoint` 等任务/存档写接口。
4. 没有安全切关路径是**可接受的研究结论**；明确报告 blocked，不建议硬闯。**原方案目标仍是“一关一张独立微副本/战斗空间”**；切关未通时，可以用 §4.3 路线 C 的同场景 Arena 预制体做**降级垂直切片**，但它不能替代原方案要求的多空间/多目标/地貌变化。
5. **场景生产不要等切关**：可以用本地 UE5.6.1 做原创空间白盒/预制体，按 §4.3 的验收门逐空间交。**先做最小 1 个完整空间证明；首个可玩切片仍应达到原方案的 6 个真正不同普通战斗空间 + 2 个 Boss 空间**——不能只交 1 间封闭小房间就宣称原方案场景完成。

### 红线（不可越界）

- 这是**离线测试英雄、离线单机**。不碰在线/多人/其他玩家/其他应用窗口。
- **不修改游戏原文件、不改已装 BlueprintLoader/StageA/StageF 的发布内容**；新探针/新版本只写自己的 `~mods\<自己的目录>`。
- 没有经过备份、恢复、对照验证前，**不写入永久存档、背包、任务、货币**；不要调用真实发奖/扣除接口。
- 不伪造/不夸大实机：区分“编译通过 / 仅代码存在 / 实机看到 / 已多次复现”；证据以截图里的 Toast/HUD 文字与文件哈希为准，不把旧的自动判定字符串当事实。
- **一次只让一个 AICUA 驱动游戏**；不要并发开多个游戏实例/多个自动程序抢同一个窗口。每次实验后正常关闭并确认无 `Dungeons*` 进程。
- 和用户/主线程汇报前，先读本文 §5“不能信的结论”，避免重踩已经花掉数小时的坑。

### 建议的第一小时

1. 读本文 §0–§3、`takeover/STAGE-F-REPORT.md` §5/§7、`takeover/research/stageF-mob-candidates.md` §6、`takeover/probes/RiftBossProbe/ModActor.cs:185-230,374-494`。
2. 检查当前部署/进程/备份/发布哈希（§5.1）；把 `RiftBossProbe 0.1.1` 卸掉/改装前留原件副本。建议测试时只装 BlueprintLoader + StageA + 新探针，**不要与 StageF HUD 叠加**（视觉/Toast 会混，错误归因）。
3. 先做**仪表修复**（不改 Boss 行为）：让 HP/Targetable/Hostile 读数可信，再谈击杀。没有可信的读数就无法判断“打中了”。
4. 单独做一轮“生成 → 观察 → 记录 → 手动清理”的基线（不要一上来就打死 Boss），确认新增探针仍能稳定生成 Soul Witch。
5. 把每次重启的构建号、截图、Toast 原文、时间、进程 ID、哈希写进新的 `takeover/probes/RiftBossProbe/evidence` 或 `takeover/evidence/stageG-*`，不要覆盖 StageF 证据。

---

## 1. 为什么这些最难、最耗算力

### 1.1 难点不是“写代码”，而是“证明原生系统真的按你的意图工作”

- **原生 Boss 生成成功 ≠ 可战斗**：已有实机只证明 `RequestSpawnActorBP("SW.Mob.Witch.Type3", ...)` 能生成 `BP_Witch_SoulStated_C_...`，出现 Boss 血条/中文名/毒伤/召唤视觉。**还没有证明**：玩家能选中它、能对它造成伤害、能把它击杀、击杀后是否给原版掉落/任务进度、召唤小怪清不完、下一次生成是否崩溃。
- **读数误导**：探针连续几轮 HUD 显示 `TARGETABLE: ? / HOSTILE: ? / HERO HP: 0.0`，画面里英雄明明有血；而脚本里目标性/敌对判断又被 `if (hp > 0f)` 包着。**HP 读0导致敌对判定根本没执行**，不是“Boss 不敌对”。自动 `no-hero-damage-observed-3.5s` Toast 也在实际已出现毒伤/倒地时触发过，不能当客观证据。
- **一次生成可能带来多个不确定副作用**：Boss 召唤物、Boss 死亡可能掉落/触发任务进度/写入某种奖励资格；这些游戏状态可能跨局/跨存档保留。若不隔离就击杀，可能污染你的测试存档、影响后续读图/主线。必须先设计备份、对照、可恢复。
- **多场景是更大的未知**：MCD2 是 WinGDK、WinGDK 存档在 Xbox 存储，官方任务/区域/流送是整套系统；`World.FindAll(ATeleportActor)` 只是当前场景的门，`UGameplayStatics.OpenLevel` 绕过任务/会话/加载器重挂流程，后果未知。当前没有已验证的“安全切到另一个可战斗地图”的入口。
- **独立战斗空间自制同样不是“画图就行”**：本地虽有 UE5.6.1 和 Blueprint mod 打包脚本，但当前项目没有完整 MCD2 场景内容，custom UWorld 怎么被游戏加载、加载后 GameMode/英雄/相机/ModActor 状态是否恢复、自定义几何是否阻断原生 Zombie 寻路、运行时生成房间组件怎么清理，全部要实机验证。**先做一个最小完整空间的白盒证明，别先画六张图；小房只是短关形态，不是原方案的全部。**

### 1.2 为什么“最耗算力/时间”

- 每次启动游戏到能操作/加载世界约 **25–60 秒**；一次实验往往要多次启动/关闭。
- 实机战斗是实时的，Boss 很硬（Soul Witch 类型表 HP≈1200、Poise≈700，对比 Zombie 更低）；真实击杀需要连续、带药水的真实输入，不是脚本伤害。前一位 AI 在一张地图里用固定八方向自动挥砍打 26 只 Zombie 都花到 HUD `time 5:24`（含停顿）；Boss 更久，且你还要同时记录多组读数/截图。
- 可能还要读大体积解包资源（50,367 个 uasset/umap、15.82GB 级别扫描已经做过一次；不要盲目重复全量扫描），对照 1.1.2.0 旧版 ModLab 字节码/API dump 找调用模式，再重新在本机 1.2.2.0 上验证。
- 失败模式多：Boss 秒杀英雄、召唤物/中毒继续掉血、生成位置碰撞、窗口失焦、菜单不暂停、回模型思考期间角色死亡……需要把实验做成“**一次连续 CUA 程序内**完成 spawn→操作→取证→清理”，并在每次失败后重来。

**因此适合交给有自主运行时间、能大量启动游戏和做多次实验的 AI，而不是靠一次命令就能完成。** 预计至少预留 1–2 小时以上与数十次游戏重启；先拿到可信的 G1/G2 读数，再逐步向 G3→G4→G5 与隔离门 S 推进。

---

## 2. 当前基线事实（截至 2026-12-20 14:00 未改变）

### 2.1 当前已验收的部署（不可破坏的回滚基线）

- 当前 `~mods`：`BlueprintLoader`、`EndlessRift`（Stage-A）、`EndlessRiftStageF`。**StageF 0.7.0 final 是当前部署**；StageE 0.6.0、StageD 0.5.1、RiftBossProbe 0.1.0/0.1.1 已卸载但发布目录保留。
- 上一轮验收正常关闭过游戏；**打包期间 14:01:18 出现外部启动的 Dungeons 进程（见文首进程注记），未被本文档操作**。StageF Verify 与 Stage-A Verify 均通过；`StageF` zip 221,415 bytes，SHA-256 `ed9040dc079b72b255f1138e6f50636b4255ed499d8488be0c12b19ed10dbe1a`。
- 当前发布/报告/证据（都在 `takeover/`）：
  - `STAGE-F-REPORT.md`：StageF 完整验收、未测矩阵、经验；
  - `release/EndlessRiftStageF-0.7.0/` + `.zip`：最终 StageF 包、README、SHA256SUMS、metadata；
  - `probes/EndlessRiftStageF/ModActor.cs`（1679 行，final；含 5 个独立 `ModMenu` 类、4 个 GE 类）；
  - `evidence/STAGE-F070-ACCEPTANCE-BOARD.png` 等板与 `stageF070-*` 原始截图；`evidence/STAGE-F070-EVIDENCE-SHA256.txt` 138 项。
- **StageF 已实机**：两章 26/26 原生 Zombie COMPLETED（`time 5:24`，四门首项叠加 `DMG 1.0→1.2→1.45→1.80→2.10`，`sealed bosses 2, marks 15` 仅内存）；R7 撤离 `EXTRACTED`（8/26、1首领、+5内存）；Completed 后同实例重开并走撤离；Interrupted 后同实例重开（修 UI 前的同逻辑构建）。
- **StageF 没有真 Boss**：R5（`裂隙之核`）和 R13（`终末之核`）是 `BOSS-PROTOTYPE` = **3 只原生 Zombie 压力占位**；R13 两波 ×3，全清直接 `CompleteRun`，没有 Boss 实体、阶段或真奖励。

### 2.2 Boss 探针现成基础与已证事实

- 源码：`takeover/probes/RiftBossProbe/ModActor.cs`；发布：`takeover/release/RiftBossProbe-0.1.0/`、`-0.1.1/`（已卸载）。
- 0.1.1 编译日志：`takeover/evidence/stageF-bossprobe011-build.log`（0 errors / 29 warnings）。
- 已实机生成：在离线测试英雄可战斗关卡，走已验证的 `RequestSpawnActorBP` → `OnPostConstruct` → `DeprecatedActorSetup` → `OnPostSpawn` 路径，`SW.Mob.Witch.Type3` 生成 **`BP_Witch_SoulStated_C_2147468965`**（对象实例后缀可每次不同）；出现原生 Boss 血条 + 中文名「灵魂腐化女巫」+ 绿色毒/召唤视觉。
  - 截图：`evidence/20261220-stageF-bossprobe011-soulwitch-a.png`（及 `-zoom`）、`...-soulwitch-b.png`（绿色毒伤命中英雄）、`...-soulwitch-cleanup.png`（清理后 Boss 血条/本体消失）。0.1.0 的 `20261220-stageF-bossprobe-soulwitch-observe.png` 等还拍到英雄倒地/Boss 仍在。
- **不能宣称**：可被攻击/可受伤/可击杀/击杀掉落/任务进度/可重复无残留。0.1.1 的自动观察仅 3.5 秒且不攻击；`RESULT: no-hero-damage-observed-3.5s` 不可靠（见 §2.3）。

### 2.3 RiftBossProbe 已定位的读数缺陷（你要先修）

以 `takeover/probes/RiftBossProbe/ModActor.cs` 当前源码行为准：

1. **`HealthOf`（L216-222）硬编码 `USWAttributeSet` + `GetGameplayAttributeCurrentValue`**：对 hero/boss 得到 0 或 -1，导致 HUD `HERO HP: 0.0`、`enemy healthy` 可能不触发。  
   - StageF 的 HUD 已用另一条路径读到英雄真实 HP：`USWCoreGASUtil.TryGetAttributeSlow(asc, "Health", out attribute)` + `asc.GetGameplayAttributeValue(attribute, out found)`（见 `EndlessRiftStageF/ModActor.cs:843-849,1181-1197`；HUD 曾读到 HP100→88.029297→76.059814→69.875259→40.149521 等，和受击/药水变化一致）。先试这条路径读 boss（也可能需不同属性集）；把 `asc` 的类名、`TryGetAttributeSlow` 返回、`found`、value 都写进 HUD/Toast。
2. **敌对/可选中判定被 hp 门包住**：L408-418 与 L470-481 中 `IsTargetable()`/`IsHostileTowards(hero)` 只在 `hp > 0f` 的分支里调用；hp 读 0 时整段跳过，HUD 就一直 `?`。把 `character != null` 作为非空判断，**把 Targetable/Hostile 的读取移到 hp 门之外**，独立记录。不要用 hp0 推断不敌对。
3. **自动结束/清理太早且语义不清**：`ObserveForSeconds` 约 3.5 秒后 `FinishObservation` 即清理目标；对“观察真实行为/尝试击杀”来说太短，而且会给出 `no-hero-damage-observed-3.5s` 这种容易被误读的结果。建议增加明确阶段：`SPAWNED → OBSERVE(基线) → ATTACK/ENGAGED → WOUNDED → DEAD/CLEANUP`，并支持手动 Clear；但**不要为了测试方便假造伤害**。
4. **只记录 Boss 的 HP 变化不够**：还要记录 hero HP（用真实可读路径）、死亡事件、世界状态、actor 是否 still valid、`IsTargetable/IsHostileTowards`、视觉 Boss 血条（截图对照）。击杀判定可沿用 StageF/StageE 的 actor-invalid/健康值组合，但必须说明实际分支是哪一种。
5. 0.1.0/0.1.1 只有生成目标、没有自动召唤物跟踪；`DeprecatedActorTeardown`+`K2_DestroyActor` 只清理 `enemy` 单个 actor。**Boss 的毒云/召唤物/额外生成物可能不会随 Boss 消失**（须验证）。
6. `SW.Mob.Boss.*` **不能**直接当候选：全量 1.2.2.0 uasset 字面量 0 命中；它只在 1.1.2.0 ModLab `ModActor` 字符串出现，疑似运行时程序化前缀。普通 `SW.Mob.Witch` / `SW.Mob.Evoker` 是 Type2 精英，不是 Type3 Boss。

### 2.4 场景切换现状

- 已做只读研究，**没有找到安全的现成一行调用**。`World.OpenLevel` 不存在；`UGameplayStatics.OpenLevel` 存在且 BlueprintCallable，但从未在 MCD2 实机跑过，绕过任务/会话/存档加载流程，高风险。
- `ATeleportActor`（含 `ATeleportDoor` 等）有 `Destination: FDestinationPreload`、`Destination.Level`、`Destination.IsActive/IsLocked`、`DoorwayClusterGameplayTag` 等可反射字段；其 C# 可调用方法基本只有事件/回调，没有 `Enter/Teleport` 可直接调用。因此 **G0 只读枚举**是最有价值的第一步：看当前图是否真的有 active+unlocked 的原生门及目标 level。
- `Dungeons/Content/Spicewood/Maps` 下大量小 map 名如 `..._Tiles` 是程序化区域 tile/streaming 块线索；**不能**直接把 tile `.umap` 名喂 `OpenLevel` 当完整可玩关卡。详见 `research/stageF-scene-transition-options.md`。

---

## 3. 主攻 StageG-A：真实 Boss 闭环（建议照此做）

### 3.1 分阶段与 Go/No-Go

| 阶段 | 你要证明什么 | 通过标准（最低） | 不通过/无法证明时怎么办 |
|---|---|---|---|
| **A0 仪表与基线（G1 复确认）** | 探针读数可信；不杀只观察 | HUD 显示 boss hp 与英雄 hp 有合理值；`Targetable`/`Hostile` 不再全 `?`；截图/Toast 证据；Soul Witch 仍稳定生成（G1） | 继续修 API/属性集；不要进入击杀；写清读不到的类/字段 |
| **A1 敌对与受击（G2）** | 真实 Boss 会攻击英雄，英雄真实攻击能对它造成伤害 | 连续多帧 boss HP 下降（读数+原生血条截图）；英雄 HP/毒伤/召唤行为被记录；玩家真实左键，不用脚本伤害 | 若只掉血但不敌对或反之，记录为部分结果；不要把自动 Toast 当证据 |
| **A2 可击杀（G3）** | 真实玩家输入把 Boss 打到死亡 | boss HP→0/actor-invalid/Boss 血条消失，证据链一致；不是只因超时清理 | 若耗时过长，优化英雄装备/走位/药水或增加观察上限，不能作弊；记录实际耗时 |
| **A3 奖励/存档隔离（安全门 S）** | 击杀不会污染测试存档，或明确知道副作用并已恢复 | 击杀前后只读状态/文件哈希对照；若有掉落/任务/货币变化→证实并恢复，**并报告风险**；未隔离前不把真 Boss 写进可玩默认 | 不能隔离则 **No-Go**：把结果写成“真 Boss 可生成/可受伤/甚至可击杀，但奖励隔离未过，不能接入”；保留 StageF 占位 |
| **A4 清理与重复（G4–G5）** | 杀后不残留，多轮稳定 | Boss 与所有召唤物/毒云等新增物清理；没有误杀原生怪；连续 ≥3 次（目标 10 次）生成→击杀→清理→再生成不崩；正常关游戏 | 记录失败模式（残留种类、哪一步、崩溃/黑屏）；不得接入 |
| **A5 接入试验版（可选但有价值）** | 把已过 A0–A4 / G1–G5+S 的 Boss 接到独立 StageG 试用 | 新发布 `EndlessRiftStageG-0.8.0` 或专用 `RiftBossTrial`：至少 R5 替换为 1 个真 Boss（可带召唤物），HUD/计数/结算/死亡清理清楚；StageF 0.7.0 原样不动；可一键关闭/回滚 | 若 A3/A4 未过，**只交探针报告，不接可玩默认**；保持 StageF 可回滚 |

> **估算**：A0–A2 可能 1 轮大改+数次重启；A3–A4 是最容易低估的危险区（奖励写入/召唤物残留/毒伤持续）。不要把“Boss 血条没了”当清理成功；必须看现场有没有残留小怪/毒云/持续死亡。

### 3.2 具体探针改动清单（建议）

1. **版本隔离**：复制 `takeover/probes/RiftBossProbe/` 到新目录或 bump 版本（例如 `RiftBossProbe 0.1.2`），发布到新目录；不要覆盖 0.1.1。保持 `Install.ps1` 只管理自己的 `~mods\RiftBossProbe`（或新名字）。每次构建保存完整日志、三件套 SHA-256。
2. **读数**：
   - 保留旧 `HealthOf` 作为对照但不要依赖；新增 `TryGetAttributeSlow` 读 "Health" 的路径；把 `asc` 实际类型名/返回值写入 HUD。
   - `IsTargetable`/`IsHostileTowards` 移出 hp 门；在 OnPostSpawn 和 Tick 都记录。
   - 可选：读取 `SWTypeComponent` 的 type tag（旧 QoLSuite 有 `SWTypeComponent.GetTypeTagFromActor` 字符串；看 1.2.2.0 bindings 是否可用），确认 Boss actor 的 TypeTag = 请求 tag。
3. **阶段/时长**：不要 3.5s 自动 `FinishObservation`。增加至少 `baselineObserveUntil`（如 5s）后进入“可战斗观察”，总观察/击杀窗口 120–180s 可配；保留手动 `BossClear`。任何自动超时清理前先记录 `enemy valid/hp` 与残留物。
4. **安全生成**：当前 offset forward320+right45 对 Soul Witch 已能生成，但卡住/被其他怪干扰的风险高。试 **600–900cm**、开阔平整区域、远离原生 NPC/敌群/裂缝；必要时先用普通 Zombie 对照确定屏幕中心/前向。Soul Witch 会毒云/召唤，英雄可能很快倒地；要写 death listener，记录 `UIPlayerDied`/HP0/复活行为，避免误以为探针失败。
5. **召唤物/额外 actor 跟踪**：QoLSuite 的旧字节码里出现 `TrackBossRushSummons`、`CleanBossRushSummons`、`BossRushHasRoom` 等名称（只是 1.1.2.0 旁证，1.2.2.0 需重新找）。思路：在生成前做 actor 快照/标记；生成后周期列出新增 `ABaseCharacter`（类型、类名、tag、距离、是否活）；击杀后看哪些非 Boss actor 仍存活、位于 Boss 附近且属于 Boss 相关类型；**只清理你能证明由本探针生成的**，绝不 blanket 删除场景原生怪。若不能可靠归属，至少报告残留风险，不要整合。
6. **击杀/奖励隔离试验**（高风险，见 §3.3）：先把奖励/存档状态可观测化，再按批准的一次性实验做；任何永久写入前备份并验证恢复。
7. **日志**：把每次 spawn/health/target/hostile/death/cleanup/hero death 事件写 Toasts + 截图，不仅写 `Log`（WinGDK 的日志存储前一位 AI 没找到）。短 UI 消息会被覆盖，**关键 Toast 立刻截图**，并复制到 `takeover/evidence/stageG-*`，不要写进现有已验收证据的覆盖范围。

### 3.3 击杀前的存档/奖励隔离（最重要安全关）

**事实**：我们不知道 Boss 被击杀会不会触发原版掉落、任务进度、成就、存档变化；前一位 AI 有意未击杀，所以没验证。当前机器是 WinGDK/Xbox 存储，`neorunex doctor` 之前没有找到对应存储；`%LOCALAPPDATA%\Dungeons2\Saved` 路径不同，直接文件系统可能找不到。**不能因此假设没有写入**。

建议顺序：

1. **先不要击杀**你的主测试存档里的 Boss。先用只读方法确认：
   - 游戏的存档/云存档/本地缓存可能在哪里；是否能在关闭游戏后定位并复制。
   - 能否用只读 API 读取当前角色装备/充值/任务/货币快照（例如既有研究里的 `UQuestUtil.GetAllQuests/GetActiveQuests/GetAvailableQuests` 只读签名；库存 API 尚未查清）。只读安全；不要调用 `ActivateQuest/AbandonQuest/DeclareNewCheckpoint` 等写函数。
2. 若可以：**关闭游戏 → 复制整个疑似存档目录/测试配置到独立备份 → 计算文件清单哈希 → 再启动做一次击杀实验 → 关游戏比较文件差异/重新读档**。如果能看到差异，记录并测试恢复备份；恢复后确认角色/任务/物品回到实验前。
3. 若找不到可备份/恢复的存档：把“奖励/存档隔离”标 **未验证/No-Go**；最多做到 A1–A2 的“受击/Boss HP变化”，**不要完成击杀**（至少不要在主存档）。可以先问用户要一个一次性测试存档或明确授权。
4. 若击杀后出现原生任务进度/装备/货币变化：如实报告，并考虑是否可用独立测试角色/仅离线副本、是否某些调用选项可避免；在未证实可隔离前不要整合到 StageG 或用永久奖励。
5. 达成“无副作用”的证据不能只看“我没看到掉落”：要有击杀前后状态/文件对照、读档验证、至少重复一轮；或得到明确的“击杀有副作用，已用备份恢复”的结论并记录风险。

> 前一位 AI 的直觉：Soul Witch 可能掉正常 Boss 战利品/写任务进度；`QoLSuite` 的 BossRush 是 1.1.2.0 且它自己管理生成/清理，不一定绕过奖励。不要把“黑盒看起来没掉东西”当证据。

### 3.4 接入试验版的原则（A5，仅在 A0–A4 通过后）

- 新建独立 `EndlessRiftStageG` 或专门 `RiftBossTrial`，**不修改 StageF 0.7.0 发布/当前验收证据**；新版本自己 build/install/verify/回退。
- 如果 R5 改成“1 个真 Boss + 可能的召唤物”，原 `FloorEnemyCount`、结算 `kills 8/26` 需要重新定义。**别强行把 Boss 当成 1 只 Zombie 塞进原 3 只计数**：至少 HUD/结果要能区分 `bosses defeated` 与 `minions defeated`，或把 Boss 层作为单独 `KindBoss` 计入 `bosses 1/2` 而不计入普通 `TOTAL KILLS`；不要虚报 26/26。
- 必须有回退开关/独立 tag 或独立版本，默认仍可装 StageF；新 Boss 未过前不要把 StageF 的 R5/R13 换掉。
- 装备/金币/奖励系统仍不做：除非 A3 证明隔离且用户明确授权；否则 Boss 阶段只做战斗闭环+内存占位收据（与 StageF 一致）。

---

## 4. 并行场景线 StageG-B/C：多场景/切关 + 独立微副本/战斗空间生产线

### 4.1 分阶段

| 阶段 | 内容 | 安全级别 | 通过标准 |
|---|---|---|---|
| **B0 只读枚举** | 当前 `World.LevelName`、是否 Overworld/关卡、玩家位置、QuestRunner 只读状态、`World.FindAll(ATeleportActor)` 的门类型/目标 level/active/locked/门标签 | **低风险，建议做** | 得到可复核日志/HUD 截图或文本 dump；能回答“当前图有没有可选原生门” |
| **B1 原生门**（仅当 B0 发现 active+unlocked 目标） | 让角色用正常移动/交互走到门（可能需要手动 CUA 走位/找到门）；不修改门状态 | 中风险；需备份测试存档 | 实机观察到 level 变化或原生任务过场；新图可控制角色、可走、可打完/退出；旧探针 HUD/回调不残留 |
| **B2 `OpenLevel`** | 仅在 B0/B1 无路且用户明确批准后，用一次性探针尝试（建议先当前 `Overworld` 自重启或一个明确 map 名）；不放进可玩版 | **高风险** | 至少能重开并恢复控制，读档/存档/UI 正常；否则停；不把崩溃/黑屏当可接受 |
| **B3 自建/替代方案** | 若 B0–B2 都失败：报告“原生切关不可用/未过”；建议后续考虑自建场景、同图坐标分区竞技场、复用原生门但先做单独探针 | — | 明确记录 blocked、需要用户决定 |

### 4.2 注意

- **不要猜 API 就调用**：`UGameplayStatics.OpenLevel(WorldContextObject, LevelName, bAbsolute, Options)` 虽有 C# 绑定，但 `LevelName/Options`、会话/GameMode/英雄恢复、旧回调/旧 HUD/加载器重挂全未知；`ATeleportActor` 没有公开 `Enter/Teleport` 方法。
- **不要调用** `ActivateQuest/AbandonQuest/DeclareNewCheckpoint/AddCheckpoint/TeleportToLastCheckpoint/ResetToState` 等写接口当捷径；它们不是关卡重置。
- **不要全量重复扫描 15GB**；已有路径/字符串研究在 `decrypted_gameplay_asset_paths.txt`、`arena_symbol_hits.tsv`、`stageF-scene-transition-options.md`。需要新 API 查找时先读 `takeover/research/NeoRuneExtended/bindings/api/1.2.2.0.json.gz` 或 `bindings` 源码，再查 `research/InspectGameApi`、`research/decrypted-tools`。
- 本任务“修不成”也是结果：**不要用同场景刷怪冒充多场景**；`stageF-plan-gap.md` 已明确把跨场景换图列为 StageF 之外的高风险方向。

### 4.3 StageG-C：原方案场景是什么样、怎么制作——一关一张独立微副本，不是全封闭小房间

**先纠正口径：** 严格按原方案（附录 A3），《无尽裂隙》的一层是 **一张独立进入、可重置的完整小型战斗空间/微副本**，不是一代 Tower 那种每关一间封闭小房间，也不是我们现在的“一张开放地图换逻辑层”。上一版把 StageG-C 叫成“Tower 式一间一间房”，容易把实现策略误当设计；正确说法见下。

#### A. 原方案的一关 = 什么

- 每关是一个**独立加载/进入的战斗空间**：有安全出生点、可走路线、敌人/遭遇、合法目标、出口；清关后离开这个空间，选奖励，再看两扇门进入**另一张不同空间**。不是无缝大地图，也不是在同一张图里原地刷波。  
- 它比 Tower 单间更宽：**短关 45–90 秒、中关 2–3 分钟、长关 4–6 分钟、Boss 关 90–180 秒**。可以是一间短遭遇房间/院落/林间空地，也可以是一段带机关、救援、护送、限时、支路或小目标的短/中 dungeon；**“封闭小 Arena”只是可能的一种短关形态，不是唯一形态。**  
- 每个空间有真实**地貌/区域标识、路线长度、可用敌群、任务目标、安全点/拾取点/出口/首领兼容、可重置性**；相邻关绝不复用同一战斗空间，两扇门不通往同一空间。首个可玩切片要求 **6 个真正不同的普通战斗空间 + 2 个 Boss 空间 + 4 类目标**（正式版 18 普通/6 地貌/4 Boss/7 目标）。不是 1 间房换 6 套颜色。  
- 结构：每五关一区段；第 1 关直接加载短关，之后清关→三选一奖励→两扇门选择；第 5 关是 Boss A/B，战后封存/首领卡/驿站/继续或撤离；第 6 关进入下一区段（筛界最早第 6–9 关出现）；第 10 关第二 Boss，继续可到第 15 关以上；15 关后轮换强度/组合/奖励，没有预设终点。**它仍然是一张一张场景地做，但不是一张大地图；世界是“关卡实例池 + 门选择 + 运行态串联”。**

#### B. 原方案 vs Tower vs 当前 StageF（别混）

| 维度 | 一代 Tower | 原《无尽裂隙》方案 | 当前 StageF 0.7.0 |
|---|---|---|---|
| 一关是什么 | 一间紧凑的塔层遭遇/竞技场，逐层向上 | **一张独立完整的小型战斗空间/微副本**（可短可中可长、可带目标）；一房短竞技场只是其中一种 | 一张真实原生地图里的逻辑层 R0–R13；同一世界内换层 |
| 场景变化 | 塔层视觉/敌人变化 | 每关换真实空间/地貌/目标；相邻不复用；两扇门 | 不换场景；同一张图移动/刷怪 |
| 节奏 | 短遭遇为主 | 短/中/长/Boss 分档；首段无长关 | 26 只 Zombie/11 波/2 章；自动测试一局 5 分钟以上 |
| 路线 | 基本线性爬塔 | 两扇门选路 + 区段 + 随机池，前5关禁筛界，BossA/B | 固定线性层表；R7 继续/撤离 |
| 构筑/局外 | 临时装备推进+局外奖励 | 制式套/空手/英雄两开局、局内装备与6线成长、碎片商店、图腾复活、印记/封存装备 | 4 个纯属性三选一、模拟收据；无装备/商店/图腾/真实奖励 |
| 目标 | 爬完塔/拿奖励 | 连续远征、风险收益、刷分/装备成长 | 两章通关/撤离/同实例重开演示 |

**所以“我们的是什么样子”一句话：** 是**以 MCD2 真实小副本为“楼层”、两扇门选路的连续远征**，不是一个 Tower 塔、不是开放世界、也不是现在的单地图逻辑层。  

**上一版 StageG-C 建议的“封闭小 Arena”**，只是在“切图/自定义 UWorld 未验证”时的**降级技术验证/短关形态**，不是原方案的完整场景设计。如果目标是贴近原方案，StageG-C 的最终定义必须是“一关一张独立微副本战斗空间”；小 Arena 可以作为最先做的 C0 垂直切片，但不能拿它当最终交付。

#### C. 为什么值得交给 AI、为什么不能只当美术

- StageF 当前虽然 HUD 叫 R0–R13，实际还是**同一张原生关卡里换逻辑层**；玩家在一张开放地形里到处找怪，走位/节奏离原方案很远。用户要的“一块场景一块场景地做”是对的，但“块”指的是一张**完整微副本/战斗空间**，不是只能一间房。  
- 场景不是换皮：它决定 **玩家出生点、相机可视范围、敌人路径/寻路、生成点、掩体、危险、目标、波次重置、节奏**。做不好，Boss/多波再正确也不好玩。  
- 但 **场景生产是当前第二高风险技术线**：如何把一张自制的图/空间带进游戏、玩家和模组状态是否还在、原生 AI/寻路能否用，都还没有实机证据。因此先验证“最小 1 个完整空间和技术管线”，不是先花几天画 6 张最终美术图。

#### D. 先做“最小空间证明”，再扩成 6+2；随机选路最后

1. **C0 垂直证明：先做 1 个完整、可重复的最小空间**（短关即可，可以先用一间小 Arena 形态测试）——验证加载、控制、生成、寻路、击杀、清场、结构。  
2. **C1：1 个非房间式的更丰富空间（短或中关）+ 1 个 Boss 空间**——验证自己不是只会做盒子：至少有一个空间有目标/支路/多段路线；Boss 空间足够大。  
3. **C2：首个可玩场景池 6 个真正不同的普通战斗空间 + 2 个 Boss 空间**，三种地貌主题、至少 4 类目标中的若干；手工固定顺序也可先跑起来；然后再加两门选路/权重。  
4. C3：内容/美术/性能收尾，最后才谈 18 普通/6 地貌/4 Boss 的正式目标。**在连 1 个完整空间都不能稳定加载时，不要先做程序化地图选择/权重表。**

#### E. 三条制作/落地路线（按“是否贴近原方案”排序）

| 路线 | 做法 | 优点 | 风险 / 未证点 | 建议 |
|---|---|---|---|---|
| **A 原生场景复用** | 用 G0/G1 找到的原生门/原生小型遭遇场地，切到现有 MCD2 房间 | 美术成熟、原生寻路/镜位大概率正确 | 尚无安全切图；原生 Arena 很可能绑定任务/Procedural/Wave 流程；不能把任意 `.umap` 或 `ArenaSetup` 当可独立用的房间 | 只作为 StageG-B 探索，不依赖它交可玩场景 |
| **B 自制独立 UWorld/微副本（目标主线，若能跑通）** | 用本机 UE5.6 做一张独立的小型/中型 `Arena_XXX.umap`（不是整张 Spicewood 大地图），打包进 mod；由加载探针/门进入。短关可以小，中/长关可以含路线、目标、支路、机关 | 最贴近原方案的一关一独立空间；可持久版本化；以后做 6+2、18+4 都顺 | **`OpenLevel`/加载后 GameMode、英雄、相机/输入、HUD、ModActor 状态是否恢复未知**；BlueprintLoader 每次加载关卡会重新加载 mod，StageF 的内存状态可能丢失；中长关需要更多导航/触发/目标系统；需备份/批准 | **优先做离线最小地图打包 spike**，等有游戏窗口再一次性试；如果加载/状态问题能过，它是主线目标 |
| **C 同关卡内 Arena 预制体（降级垂直切片/回退，不是原方案终点）** | 保留已验证的原生关卡/英雄/状态机；在当前原生场景中构建一间封闭小竞技场（原创地板/墙/柱/灯光/掩体等），敌人从生成标记点出生；每层在同一个安全空间里换 Arena 布局/主题（清旧建新） | **不需要切图、无需跨世界保存状态**；英雄/输入/药水/ModActor 都沿用已实机路径；能最快体验“清波房间”，可做 C0 技术证明 | 只能提供封闭小房/短关；缺少原方案的多真实空间/中长关/目标/地貌变化；仍需验证运行时生成、地形/导航冲突、相机遮挡、清理 | **只作为 C0 技术证明或加载彻底 blocked 时的降级可玩替代；不能冒充“原方案场景完成”** |

> **为什么先用 C 做技术证明、但不把它当终点**：StageF 的计数/祝福/收据都在 `ModActor` 的内存实例里，而 BlueprintLoader 是“每次加载关卡时自动加载 mod”。切到另一张 UWorld 会重建世界/关卡加载器，旧的 `ModActor` 状态（26/26 计数、4 个 GE、receipt、玩家选择）怎么保活完全未知；解决它可能变成另一项“跨世界状态持久化”工程。**先用 C 拿到一房灰盒的实机反馈（风险小），同时做 B 的最小 UWorld 加载/状态保活 spike；若 B 过，回归原方案一关一独立空间主线。若最终只能停在 C，要在报告里明确写“这是封闭小房降级版，不是原方案完整场景形态”。**

#### 本机已具备的制作工具（可以离线先干）

- **Unreal Engine 5.6.1 已安装**：`C:\Users\juro0\Epic Games\UE_5.6\Engine\Binaries\Win64\UnrealEditor.exe` 与 `UnrealEditor-Cmd.exe` 都在（前一位 AI 本轮实际核对存在；注意 `work\NativeBP\build_mod.py` 的默认 engine 写的是 `C:\Program Files\Epic Games\UE_5.6`，实际请用 `--engine "$env:USERPROFILE\Epic Games\UE_5.6"` 或修正参数）。  
- **既有作者工程**：`C:\Users\juro0\Documents\Codex\2026-12-19\new-chat-2\work\NativeBP\Dungeons\Dungeons.uproject`（EngineAssociation 5.6；含 `RiftGraph` 编辑插件、BlueprintLoader/EndlessRift/ExampleMod 模板内容；**不是带完整 MCD2 游戏内容的工程**，没有整张游戏地图/全套原生美术）。  
- **既有烹饪/打包脚本**：`work\NativeBP\build_mod.py` 会调用 `UnrealEditor-Cmd.exe` 对 `Content\Mods\<mod>` 做 `-run=cook`，再交给 `retoc to-zen`/`repak` 打 mod；但它只针对 Blueprint 模组（要求 `ModActor`/`ModInfo`），**是否自动烹饪并正确挂载 `.umap`、自定义 Mesh/Material、跨 mod 引用，从未验证**。要做地图/房间资产，先把“烹饪日志里有没有 map、解包 payload 里有没有 `.umap`、游戏能不能加载”3 件事实测清楚。  
- 另有 `NativeBP/Tools/retoc.exe`、`repak.exe`；更早的 StageA 只用 UE 5.6 编了编辑器模块并生成 Blueprint 资产，不是完整地图工程。**工具存在 ≠ 地图可运行。**

#### 推荐制作工作流（先最小完整空间证明 → 1短+1Boss → 6+2）

**第 0 步：制作“最小完整战斗空间证明”（C0；目标主线优先试 B，C 只作降级/技术热身），不做美术。**

1. 定一个最小空间：例如 **“余烬门厅·试炼间”（短关）**。目标不是好看，而是证明玩家能在里面完成一场真实战斗；**它是原方案最小的短关形态，不是全部场景形态。**
2. 如果目标是验证原方案：优先试 **B 路线的最小 UWorld**（C0-B）——在 UE5.6 中新建一张独立的小型/短关 `umap`（不是整张 Spicewood 大地图），放地板/边界/灯/一个 `PlayerStart`/自己的生成标记点；先不含原生复杂地图；打包成独立 mod 试验加载。**注意同时测加载后英雄/相机/输入/ModActor 状态是否还在**（见上一节风险）。未验证前别接入 StageF。
3. **C 路线只作为降级/并行热身**：如果 B 的加载/恢复暂时不通，可以在当前原生场景搭一间原创灰盒 Arena（大平面地板+低墙/崖边围合+少量柱掩体；留出顶部避免遮挡当前俯视/斜视相机；2–4 只 Zombie 的近战空间，20–30 米见方起测）。它能最快验证生成/寻路/清理，但**只代表短关小房，不代表原方案全貌**。
4. 写一个独立探针/测试按钮：进入这一间房并只做一件事——真实生成 1 只 `SW.Mob.Zombie`，看它：
   - 是否在指定标记点出现、是否在玩家视野内；
   - 是否追人/攻击/会被真实鼠标攻击杀死；
   - 走位是否卡墙、是否掉出地图、是否被原生场景怪干扰；
   - 清掉后是否 1.5 秒进下一波/下一间，旧房间几何/灯光/归属是否无残留。
5. **只有这个“一房一波原生战斗闭环”实机通过，才进入第 1 步。** 如果 C 和 B 都不通，如实报 blocked，回退到 StageF 的“一图逻辑层”原型，不要拿 HUD 换名假装场景做完。

**第 1 步：定“战斗空间”模板与数据，不把每间写死在代码里。**

- 每个空间一个稳定 `SpaceId/ArenaId`（如 `AR_Forge_01`）及一份数据：`DisplayName / Biome / LengthClass(Short/Medium/Long/Boss) / ObjectiveType(None/…) / PlayerStart / SafePoints[] / EnemySpawnPoints[] / BossAnchor / Exit / Cover[] / Hazard[] / Pickups[] / AllowedWaveKinds / FitsBossTags / Version`。  
- 场景只负责：几何、碰撞、可见边界、灯光/雾、安全点、生成点、目标/机关/出口（若该关有目标）、掩体、可选危险、拾取点；**敌人数量、波次、奖励、状态机仍由 C# `ModActor` 表驱动**（沿用 StageF 已验证的 RequestSpawn 路径；生成点改成读取空间标记点，而不是围绕英雄随机放）。  
- 先做 **1 个短关小空间（可先一房）+ 1 个 Boss 空间**；再补至少 1 个**不是纯围栏房的短/中关**（有路线/目标/支路/机关或救援），验证我们不只会做盒子。公共模块（shell/柱/火盆/门框/地纹）复用，但每关需可识别不同空间，不是只换雾色。

**第 2 步：做 1 个 5 层小试炼（1 短 + 1 更丰富短/中 + Boss）。**

- 例如 `Forge_01（短关/3–4只）→Forge_02（中关/两波+一个小目标或支路）→BossForge（单 Boss 房）`；在 StageG 试验版里**不修改 StageF 0.7.0**。
- 场景切换时清掉旧空间实例/切换布局；离开/死亡/重开时全部清理；把旧 HUD 的 `FLOOR n/5` 改为真实空间名；记录走了哪关。
- 需要验证相机是否被高墙挡住：当前是俯视/斜视角。**优先开放顶部、低墙/断崖边界、视觉边界而非高封顶**；如果镜头会穿墙/被遮挡，调相机加高或墙体位置（测试由实机截图为准）。

**第 3 步：内容扩展。**

- 先做 **6 个真正不同的普通战斗空间 + 2 个 Boss 空间**（原方案的首个可玩切片目标）；至少 3 种地貌主题、包含不止“封闭小房”的形态（如短关房间、带小目标/支路的中短关），Boss 房更大、有中心/掩体但保持可走位/不卡住 Boss 模型。  
- 再考虑二门选路（从已验证空间池按权重抽，不先用未验证新图）；最后才做程序化/带记忆权重/长关变体。18 普通/6 地貌/4 Boss 是后续正式目标。
- 每个空间都要交：实机 screenshot/完成一段真实战斗的证据、空间 id/版本、生成点/碰撞/寻路/相机检查；不要只交 `.umap` 或编辑器截图就写“场景通过”。

#### 交付门（StageG-C 验收最小集）

| 编号 | 交付 | 通过标准 | 失败怎么办 |
|---|---|---|---|
| C0 | 最小完整战斗空间技术证明（B 优先，C 为降级） | 游戏内能进入/出现**这间原创短关空间**；玩家可移动/攻击/喝药；1 只真实 Zombie 在该空间内正常生成、寻路/攻击、被真实击杀；清场后无几何/灯光/旧怪残留、不崩/不黑屏；若走 B，还须证明加载后英雄/状态活着 | 保留 StageF 原地图；写清 blocked；不要改 HUD 名冒充；C 单房不算原方案完成 |
| C1 | 1 个更丰富短/中关 + 1 Boss 空间 | 至少 2 个真正不同空间可顺序切换；其中一个**不是纯围栏房**（有目标/支路/机关/路线变化中至少一项）；HUD/计数/波次跨空间正确；死亡/重开正常 | 先交概念验证；若只能做 C 单房，明确标“降级小房 prototype” |
| C2 | 首个可玩场景池 | **6 个真正不同的普通战斗空间**（至少 3 主题、至少 4 类目标中的若干、长短至少两档）+2 Boss 空间；随机二选一/基础权重验证；无重复相邻空间；无卡死/无路可退；素材/白盒可替换到最终美术 | 明确列未完成；不把同一房间加颜色滤镜算新空间；不把 6 间同样的小盒子当完整“多空间/多目标” |
| C3 | 美术收尾 | 统一风格、灯光、可读性、UI/HUD 不遮挡、手柄/原生音效（如实现）、性能 | 画面优先级低于可玩 |

#### 美术/布置的小原则（前一位 AI 的实用建议）

- **白盒先于美术**：先用 UE 基本几何/纯色材质把玩法和相机做对，别先做高精模型/贴图；每个空间的美术风格先靠 2–3 个强符号（火盆/断柱/锁链/符文地板）区分，不超过一张图的预算。  
- **紧绷 vs 长关**：短关小 Arena 可以 20–30 米见方；中/长关不是把一间房放大成空旷广场，而是多段小空间 + 目标/支路/障碍组合。每个战斗区域仍紧凑可读，不要开放世界跑图；墙/崖边清晰，不让敌人藏镜头外；Boss 房稍大留闪避空间。  
- **原创权益**：尽量用原创几何/自做材质；若引用或复制游戏原生美术/关卡数据，遵守原方案法律口径——不把原游戏资产/派生数据打进可再分发发布包。白盒优先也规避这个问题。  
- **先测生成/寻路/相机，再叠玩法**：如果新几何阻断了原生导航、敌人不会追、相机穿墙、玩家卡地形，再多装饰也没意义。  

#### 交给谁、怎么排

- **同一 AI 可以接，但排成两阶段**：先 Boss 主攻（§3）→ 等 Boss A0–A2 有读数/在等重启时，做 §4.3 的 C0 最小空间证明（C0-B 优先）；不要一开始同时画 6 张图。  
- 若你有**第二个 AI**：建议给它 **只做离线部分**（UE5.6 Arena 白盒/模板/打包、小房文档、验收清单），**游戏窗口只由一个 AI 占用**（红线：一次一个 CUA 驱动）；第二个 AI 的构建完成后，把一个明确的“加载测试工单”交给当前占窗口的 AI 串行实测。不要两个 AI 同时开/关游戏或抢进程。  
- 如果你只能让接手 AI 选一件事：**先交 Boss 闭环（真实原生 Boss 的接入价值最高、风险最大）**；StageG-C 在 Boss 完成或卡住等待时做“最小完整空间证明”。但如果你更看重“马上体会一次清一间房再选下一关的感觉”，C0 是可以与 Boss 仪表修复并行的独立小战，**不要把它做成“先装修半年”；也不要停在一间小房就宣布原方案达成**。

#### 外部旁证（非保证）

- 公开检索（2026-12-20）没有发现成熟、现成的 MCD2 自定义地图制作/加载教程或工具；官方社区仍有“Custom Dungeon Creator and Sharing Platform”功能请求（<https://feedback.minecraft.net/hc/en-us/community/posts/49356646193549-Custom-Dungeon-Creator-and-Sharing-Platform>），第三方文章将 Custom Maps/Levels 列为极高难度。 
- 因此本役对场景的态度：**先以我们自己的 UE5.6.1 + 模板打包管线做 1 个可验证的原创完整空间证明，再扩成 6+2 的不同空间池；目标主线是独立 UWorld/微副本（B），同图小 Arena 预制体（C）只是技术热身的降级 fallback；把原生地图/切关当探索，不当前提。** 不要等一个不存在的现成工具，也不要把“小房”当原方案的全部。

---

## 5. 前一位 AI 的经验教训（读完能少走几小时弯路）

### 5.1 环境与操作方法（必须知道的硬事实）

- 工作目录：`C:\AI\storyai-3d-director-desk-main\storyai-3d-director-desk-main`，项目在 `takeover/`，**没有 git 仓库**，所以改前自己备份/复制，不要期待 `git revert`。
- 游戏：`C:\Game\Minecraft underground 2\dixiacheng2\Minecraft Dungeons II v1.2.2.0`。启动用 `Start-Process` 该目录的 `Dungeons.exe`（工作目录同）；约 **22–30 秒**到标题/主菜单，可能先有开场动画/按任意键；进入离线存档可需再等 20–30 秒。进程是 `Dungeons-WinGDK-Shipping.exe`，窗口 962×572。
- CUA 在本会话可用；**`cua.getApp` 直接选 root `Dungeons.exe` 之前审批超时**，后来流程是：shell 启动 → `cua.listApps()` 找到显示 `Dungeons-WinGDK-Shipping` 的 id → `cua.getApp(id)` → `getWindows()` 取窗口。截图用 `getScreenshot()`，对象有 `.path`。不要用系统级输入注入；用窗口定向 CUA。若 `getApp` 选错/失败，先列 apps，不要反复重试未观察的输入。
- 正常关闭：`Get-Process -Name Dungeons-WinGDK-Shipping` → `.CloseMainWindow()` → `WaitForExit(15000)` → 确认无 `Dungeons*` 进程。关闭后再安装/卸载/Verify；不要在有进程时改 `~mods`。
- 安装脚本直接 `& file.ps1` 可能被 ExecutionPolicy 拒；用：
  `powershell.exe -NoProfile -ExecutionPolicy Bypass -File <Install.ps1> -Action Install|Verify|Uninstall`。
  每个发布安装器只管理自己目录 + 自己的 receipt（例如 `EndlessRiftStageF.receipt.json`），Uninstall 不会删别家；先 Verify 记录当前部署。
- .NET10：`C:\Users\juro0\Documents\Codex\2026-12-19\new-chat-2\work\dotnet10\dotnet.exe`。`$env:DOTNET_ROOT`/`DOTNET_ROOT_X64`/PATH 设好，再 `dotnet build <csproj> -c Release`。SDK 为 `NeoRuneExtended.Sdk/1.2.0`。
- `retoc` 在 `C:\Users\juro0\Documents\Codex\2026-12-19\new-chat-2\work\NativeBP\Tools\retoc.exe`：`retoc.exe unpack <utoc> <outdir>`。本机 WinGDK 的 `neorunex log` 没找到可用日志存储；**关键状态要写进 HUD/Toast 并截图**，不要只写 `Log.Write`。
- 游戏 `Esc → 系统 → Mods` 列表里每个模组右侧有一个**小齿轮**，需要点小齿轮进入详情，再点开始按钮；点整行名称不一定会开详情。StageF 列表项是「无限裂隙 · 两章远征原型」0.7.0。探针的详情/按钮标题看各自 README。
- **Mods/暂停界面不冻结游戏**：点开始按钮后必须立刻 Esc×3 返回战斗；否则第一波敌人已生成会打你。CUA 连续程序里要在同一调用内完成“点击开始→返回→战斗”，不要停在菜单等模型思考。结算/模态窗口也不暂停整个游戏（StageF R7 曾在一个模态停留 38s 没死是运气，不代表安全）。
- **不要在战斗中途返回模型思考**：前一位 AI 多次因切模态判错/超时，在仍有存活 Zombie 时回模型，回来已被打死/中断，整局白费。必须同一个 CUA 程序持续执行到下一个安全模态或终局；如果必须停，只能停在确认无敌人的模态，并尽快继续。
- **模态检测**：旧 `takeover/tmp/ui_probe.py` 用“暗蓝占比”在深蓝码头地形误报过 modal，导致提前停手死亡。后来改成**灰色按钮带检测**：区域 `x400..580, y298..330` 中近中性灰（max-min<6、亮度60..115）占比>0.30；实测真模态约 0.69，战斗帧约0.0。StageF 最终版的 R2/R4/R10 三卡按钮带 `[480,302]`、R7 继续 `[480,307]`、撤离 `[480,318]`；`RiftDecisionMenu` 的按钮灰带在 y304..322。这只是 962×572 窗口的实测坐标，改成别的 UI 要重新截图校准。
- 自动战斗方法（前一位 AI 实机跑通）：左键短挥砍沿 8 方向围绕角色移动（`[540,280],[534,335],[480,352],[426,335],[414,280],[426,225],[480,208],[534,225]`，mouseMove→wait50→toggle down245→up→wait25），约每 1.5s 按键盘 **E** 喝药。开始时可先 `mouseMove([523,287])` 按住约1秒。命中有随机/走位，StageF 一次成功局实际用了约五分钟（HUD time 5:24），不要设 15–25 秒超时就放弃；我们多次因超时停手反而被还在的怪打死。**但这些只是 StageF 的经验，对 Boss 未必够用；Boss 可能需要大场地走位/更高输出/更多药。**

### 5.2 运行时/模组 API 的经验

- **生成必须用 `Instigator=null`**（传玩家会导致生成物不敌对/不受伤——Stage0.0.4 探针实证）；`RequestSpawnActorBP` 的 `ActorSpawnResponseObjectDelegates` 回调：`OnPostConstruct` 里立即 `DeprecatedActorSetup(actor, spawnTag)`，`OnPostSpawn` 才 ready。请求时用**每只一个 Ticket** 并让回调自绑定，避免广播/串票。
- `DeprecatedActorTeardown` → 检查 IsValid → `K2_DestroyActor` 是已验证清理路径（StageD/E/F 实机）。清理只对 `ownedActors`/自己 ticket 的 actor；不要 `World.FindAll` 无差别删怪物。
- 击杀判定前一位 AI 实测主要落在 **actor-invalid** 分支（`UKismetSystemLibrary.IsValid(enemy)==false`）；health-zero/world-state 分支从未单独证据。探针里若用 `HealthOf` 0 作为死亡条件不可靠。
- **GE**：模组 `public class X : UGameplayEffect` 空类 → `SpawnObject(ClassOf<X>(), this)` → `HasDuration` + `DurationMagnitude` + `Modifiers`（`Additive` + `ScalableFloat`）→ `MakeSpecHandle → SetDuration → BP_ApplyGameplayEffectSpecToSelf`；保存 handle 用 `RemoveActiveGameplayEffect`，再 `RemoveActiveGameplayEffectBySourceEffect` 兜底。**`MultiplyAdditive +0.2` 实测读回 0.2（不是1.2）；`Additive` 才读回1.2**。`GetGameplayAttributeValue`需要先用 `USWCoreGASUtil.TryGetAttributeSlow` 找 attribute。`MeleeDamageMultiplier` 连续4个独立 GE 类叠加 1.0→1.2→1.45→1.80→2.10 已验证；护甲/攻速/恢复等未选项未测。
- **UI**：ModMenu 里的 `public static int PendingGroup` 不随时代入生成菜单：StageE/StageF初版 R4/R6 卡面文案一直是默认组。**不要用可变 static 给 ModMenu 传参数**；StageF final 用 5 个独立硬编码 `ModMenu` 子类 + 实例 `Owner`（`GameUI.Open` 之后赋 Owner，点击回调取 Owner）。模态按钮/数值必须与 `ChooseOffered` 实际分支逐项截图核对；old StageE 报告已注明该 bug。
- **终态重开**：`ResetForNewRun` 清旧 tickets/菜单/keys/listeners/GE/ownedActors/计数/收据并回 Waiting，下一 tick 重启；只允许终态且本地英雄存活时；进行中点击仍 ignored（StageE 曾实机；StageF final 从 Completed 重开已实机，Interrupted 重开只在修 UI 前构建测过）。
- **`OnDisabled` / `ReceiveEndPlay` / 死亡清理**：StageF 有代码但只实机验证了死亡事件路径与正常关闭；不要声称 Esc/切图/禁用清理已验证。Boss 探针需要自己确保 `OnDisabled`/`EndPlay` 不清漏。

### 5.3 研究/求证方法教训

- **MCD1 Tower 研究已经做得比较透，不要重复大海捞针**：没有官方开源完整 Tower 实现；`MCD-PE` 是第三方逆向还原（有 Tower 部分头/反编译，不等于官方源码，也不能直接用于 UE1.2.2 MCD2）；`Minecraft-Dungeons-Source` 1.10.0.0 和 `MCLCE-Archive` 1.0.2.0 都早于 Tower 且无 Tower 实现；Tower Guides 29塔/795层是社区攻略数据不是官方配置。详见 §6。
- **分清“1.1.2.0 可用的 Mod 旁证”与“1.2.2.0 本机事实”**：ModLab/QoLSuite `alpha.2` 支持 Steam build 25754144 / game 1.1.2.0（旧一版），它的字符串里有 Boss 三件套和 `TrackBossRushSummons` 等，是强线索但**不能直接部署/不能证明 1.2.2.0**。本机 1.2.2.0 的 bindings/资产要重新查。
- **“标签名存在”不等于“可请求/可生成”**：`SW.Mob.Boss.*` 全量 1.2.2.0 资源 0 命中，只在旧 ModLab 字符串出现；不要拿它当候选。`SW.Mob.Witch.Type3` 有本机实机生成证据，是唯一已经见真身的；`SW.Mob.SupremeEvoker`、`SW.Mob.Monstrosity.RedStone` 只是强候选。
- **研究里别重做全量 15.82GB 扫描**：`stageF-mob-candidates.md` 已有 50,367 文件扫描结果及哈希/路径；直接读结论与文件。
- **每次只改一个变量/一个假设**：先把读数修准，再打 Boss；先 Soul Witch，过了再测 Supreme Evoker；Monstrosity 最后。不要同时接入 Boss/切图/奖励，否则出问题无法归因。
- **跑失败的实验也要留证据**：前一位 AI 的经验是失败常常揭示了判定/超时/坐标问题；记录失败时 HUD/Toast/截图，比只写“没成功”有用。

### 5.4 证据与交接规范

- 证据用 `takeover/evidence/stageG-<日期>-<主题>.png` 与原始截图，并生成 SHA-256 清单；报告用 `takeover/STAGE-G-REPORT.md` 或新文件，不要覆盖 `STAGE-F-REPORT.md` 与 StageF 证据。
- 每个结论区分 **编译通过 / 代码存在 / 实机单次 / 实机多次 / 未验证**。例如“Boss 生成成功”只能说生成成功，不能说“Boss 可击杀”或“Boss 已接入”。
- 看到 HUD/Toast 原文再引用；截图放大后再读，勿凭小字/印象。自动判定字符串（如 `no-hero-damage-observed`）要与画面和独立读数交叉验证。
- 任何安装/卸载后跑 `Verify`，退出后确认无进程；把结果写报告。保持旧发布可回滚。

---

## 6. 相关资料与外部链接（先读本地，再按需上网）

> 路径除特别说明外均相对 `takeover/`。本地文件是前一位 AI/子代理实际读过的整理，优先看结论与证据行号，不一定要重读源仓库。外部资料是公开网页/仓库，只能作为机制线索，**不能当当前 1.2.2.0 的运行时保证**。

### 6.1 原始方案（完整愿景与验收）

原始文件原路径：`C:\Users\juro0\Documents\Codex\2026-12-19\new-chat-2\work\EndlessRift-Handoff\plan\`  
**已复制到工作区：`takeover/handoff/original-plan-v1.1/`**（7 个 md/规则/测试+HTML 原型+assets；原样拷贝，8.1MB 含 UI.html 4.5MB）。

| 文件（副本内） | 内容 | 何时看 |
|---|---|---|
| `00-START.md` | 项目入口、给执行 AI 的任务、评审画面清单 | 先看它的“最终评审附件/任务” |
| `01-设计与可行性.md` | 产品定位、两开局、四制式套、空手拾取、路线、奖励、图腾、局外、难度、长期指标 | **完整玩法总纲**，附录 A 主要来源 |
| `02-工程执行手册.md` | 模块边界、状态/持久化、P0–P4 门槛、T01–T24 QA 矩阵 | 你交付报告时要对照 P0/P1 与验收项；不要宣称已过原门槛 |
| `03-奖励商店与地图推进.md` | 封存每3首领一组、印记5/10/15、60兑换、商店/驿站/碎片、带记忆地图权重、T17–T20 | 做真实奖励/地图以后看；本轮不直接做真实发奖 |
| `04-节奏与界面交付.md` | 15关40–45分钟时间预算、六个界面、原生UI线索、T21–T24 | 评估难度/UI/正式可玩切片 |
| `05-技术路线与实机验收.md` | 原技术路线、G1–G6、迁移边界、不可越过边界 | 理解为何原方案强调能力先验证 |
| `rules.json` | 规则边界/阶段/经济/掉落等结构化参考 | 做数值/门槛前查；是设计参考不是当前游戏实测 |
| `test-result.json` | 10,000 种子路线/时间模拟结果（来源合成模型，不是实机） | 看时间预算/随机路线模拟分布 |
| `UI.html` + `assets/` | 可打开的原型界面（开局/选路/首领奖励/带出装备/兑换/铁匠），非真实游戏 UI | 需要视觉/交互原型参考时打开，不是游戏实机 |

另：`research/stageF-plan-gap.md`（65KB）是前一位 AI 把原方案与 StageE/StageF 现实逐条对照的差距分析（P0–P4、T 表、F1/F2/F3 计划、验收矩阵）。**先读它比重读全部原稿快**；但注意它层表数字矛盾，见 `STAGE-F-REPORT.md` §1.1（R9/R11/R12=2×2、R13=2×3）。以及 `research/stageF-plan-gap.md` 的 F2（碎片重抽）只是计划，未实现；当前 StageF 只完成 F1 的大部，不等于 F1 所有验收项（例如继续后死亡、Esc/F6–F8、未选祝福等未全测）。

### 6.2 StageF 当前实现与验收（你的基线/可回滚）

| 本地文件 | 用途 |
|---|---|
| `STAGE-F-REPORT.md` | **必读**。实际实现、最终验收、UI bug 更正、未测矩阵、下一步 |
| `INFINITE-RIFT-PROTOTYPE.md` | 当前原型怎么玩、HUD 文案、边界 |
| `STATUS.md` | 全部阶段状态/部署/回滚 |
| `TODAY-INFINITE-RIFT-HANDOFF.md` | 最近交接摘要 |
| `probes/EndlessRiftStageF/ModActor.cs` | 主实现（1679行）：状态机、生成、GE、菜单、重置、清理 |
| `probes/EndlessRiftStageF/README.md` | StageF 层表/实现/未测/哈希 |
| `release/EndlessRiftStageF-0.7.0/` + `.zip` | 当前可回滚发布（final 0.7.0） |
| `evidence/STAGE-F070-ACCEPTANCE-BOARD.png`、`STAGE-F070-MENU-EVIDENCE-BOARD.png`、`STAGE-F070-HUD-PROGRESSION-BOARD.png`、`STAGE-F070-COMPLETION-MILESTONES.png` | 快速看成果/卡面/叠加/进度 |
| `evidence/STAGE-F070-EVIDENCE-SHA256.txt` | 138 项证据/发布/文档哈希（生成于 2026-12-20 13:40 后，若你再改文档它不会自动更新） |
| `probes/RiftBossProbe/ModActor.cs` | **你要继承/修复的 Boss 探针**（关键行见 §2.3）；发布 `release/RiftBossProbe-0.1.1/` |
| `research/stageF-mob-candidates.md` | **Boss 候选总表**（51KB）：tags、HP/Poise、BP/ST 路径、QoLSuite旁证、mcfun、探针问题、G1–G5 最小测试设计 |
| `research/stageF-scene-transition-options.md` | 切关候选 API、`ATeleportActor` 字段、OpenLevel风险、G0/G1/G2 设计 |
| `research/decrypted-flow-report.md`、`research/decrypted-tools/`（`arena_symbol_hits.tsv`, `api_arena_candidates.txt`, `scan_arena_symbols.py`） | 早期解包资源/Arena/任务线索；不要重复全量扫描 |
| `research/nextlevel/README.md`、`QuestReadOnlyProbe/`、`quest_api_exact.txt`、`binding_signatures_exact.txt` | Quest 只读 API/真实 QuestId/探针，风险边界；记住 ActivateQuest/AbandonQuest 是写接口 |
| `research/neorune_types_combat.txt`、`neorune_member_hits.txt`、`modlab_strings.txt`（165KB） | 1.2.2.0/旧 SDK 类型/成员命中与 ModLab 旧版字符串（搜 RequestSpawnActorBP、BossRush、SWTypeComponent 等） |
| `research/ModLab-src/`、`ModLab-alpha2-unpacked/`、`ModLab-alpha2-files/README.md`、`VALIDATION.md` | ModLab/QoLSuite alpha.2 源码/解包/README；**版本是 1.1.2.0（Steam build25754144），非1.2.2.0**；仅作跨版本旁证，别直接部署 |
| `research/NeoRuneExtended/`（含 `bindings/api/1.2.2.0.json.gz`、`25647713.json.gz`、`25754144.json.gz`） | NeoRuneExtended SDK 源码/bindings/API dump；查 C# 可调用类/方法，先确认 1.2.2.0 的 dump。A .NET 可读 gzip JSON；也可用 `research/InspectGameApi/` 的只读探针/工具思路 |
| `research/decrypted_gameplay_asset_paths.txt`、`research/arena_symbol_hits.tsv` | 已解包 gameplay 资源的路径/符号线索（避免从零再扫） |
| `probes/EndlessRiftStageD/E/`、`STAGE-D-REPORT.md`、`STAGE-E-REPORT.md` | 已验证的生成/清理/ModMenu/GE 历史；StageE R4 卡面误示已在报告顶部更正 |

### 6.3 外部资料与链接

**MCD2 本机/本代相关资料（仅作线索，需在 1.2.2.0 重验）**

- ModLab（QoLSuite 所在的开源模组；1.1.2.0 的 BossRush/传送/功能参考）：<https://github.com/falorfrozen-cmd/ModLab>（旧 release `modlab-v0.1.0-alpha.2`）。本地解包字符串：`research/modlab_strings.txt`、`research/stageF-modlab-boss-tag-context.txt`。
- NeoRuneExtended（Mod 编译/UI/API SDK fork；当前用 1.2.0）：<https://github.com/thororen1234/NeoRuneExtended>；BetterBlueprintLoader/Blueprint Loader入口见其 README。
- mcfun MCD2 数据库（**非官方，页面未印 build；只能对照**）：
  - Soul Witch / `WitchT3`：<https://mcfun.cc/minecraft-dungeons-2/database/mobs/witcht3-2560afaa64/data/>；类型表 `<https://mcfun.cc/minecraft-dungeons-2/database/definitions/witchencounter-31ab28a126/data/>`（研究记录 `DT_MobType3Definition.json#12`，HP1200/Poise700，`type_tag=SW.Mob.Witch.Type3`）。
  - Supreme Evoker：<https://mcfun.cc/minecraft-dungeons-2/database/mobs/supremeevoker-d71190bf07/data/>（Type3 #11，`SW.Trait.Boss`、Spawnable；HP1000/Poise650）。
  - Redstone Monstrosity：<https://mcfun.cc/minecraft-dungeons-2/database/mobs/monstrosityredstone-e87e8342de/data/>（Type3 #4，Spawnable；本机资源大/模型风险高）。
- 普通 Witch（Type2，不是 Boss）：<https://mcfun.cc/minecraft-dungeons-2/database/mobs/witch-018144683b/data/>；普通 Evoker：<https://mcfun.cc/minecraft-dungeons-2/database/mobs/evoker-67f0fd5cb1/data/>。
- Fextralife MCD2 Boss 页（外部攻略，辅助辨认 Boss，不是配置）：<https://minecraftdungeons2.wiki.fextralife.com/Bosses>。
- 官方入口背景（原方案引用，了解定位，不是开发接口）：Xbox Wire 关于 MCD2 interconnected world/repeatable bosses/rift（2026-09-28）；MCD 1.2.2.0 更新日志；一代 Tower 官方介绍 <https://www.minecraft.net/en-us/article/tower-scour>。原 `01-设计与可行性.md` 有这些链接，可读 `handoff/original-plan-v1.1/01-设计与可行性.md`。

**MCD1 Tower 资料（只用于理解机制/取舍，不要移植代码/资产）**

- `MCD-PE`（第三方逆向还原，不是官方源码，版本是 MCD1 Steam 最终版/UE4.22，非 MCD2）：<https://github.com/Minecraforever/MCD-PE>。本地审计 `research/mcd-pe-tower-audit.md`（71KB）+ clone `research/upstream/MCD-PE/`（`_re/systems/item/Restored_Tower.h`、`decompiled_tower_*` 等）。重要：其 `json_write/read` 命名方向相反，很多断言缺 Ghidra 底稿；**不能直接用于我们的 UE1.2.2 模组**。
- `Minecraft-Dungeons-Source`（泄露的旧版 C++ 快照 1.10.0.0，无 Tower）：<https://github.com/RatCatcherVr-dev/Minecraft-Dungeons-Source>；本地 `research/other-repos-audit.md`、`research/upstream/`。
- `MCLCE-Archive`（旧原型 1.0.2.0，无 Tower）：<https://github.com/M2noa/MCLCE-Archive>；同上审计。
- `minecraft-dungeons-tower-guides`（社区攻略数据 29 塔/795 层；CC BY-NC-SA/攻略作者，不是官方配置）：<https://github.com/infinite8looper/minecraft-dungeons-tower-guides>；本地审计 `research/tower-guides-audit.md`、`research/derived/tower-guides-stats.json`。
- `Dungeons-Level-Format`（关卡数据格式/样例，不是运行时接口）：<https://github.com/Dokucraft/Dungeons-Level-Format>；`DungeonTools`（存档工具，密钥缺失/不能直接构建）：<https://github.com/ZingBallyhoo/DungeonTools>；`MCDSaveEdit`：<https://github.com/CutFlame/MCDSaveEdit>。详见 `research/other-repos-audit.md`、`research/public-tower-search.md`。
- **结论**：没有官方公开完整 Tower 源码；不要相信“找到完整源码”的标题。对当前 MCD2 最有用的不是重读 MCD1，而是把已在本机可运行的 `RequestSpawnActorBP`＋Boss tag＋属性读数＋清理做扎实。

---

## 7. 交付物清单与建议报告结构

### 7.1 最少交付

1. 新探针源码 + 发布（新版本号/新目录，例如 `RiftBossProbe-0.1.2` 或 `RiftBossG-0.1.0`），含 build 日志、三件套 SHA、安装器/Verify、README。若做场景，再加 Arena 资源/关卡/预制体源码与发布。
2. 原始证据：每次关键状态的截图（HUD/Toast/原生 Boss 血条/死亡/清理/房间进入与清场）、`evidence/stageG-*` 索引/hash、每次运行的启动/关闭记录、构建 ID、时间、进程；场景每间的实机战斗截图。
3. 报告 `takeover/STAGE-G-REPORT.md`（或等价文档）：
   - 先给 **Go/No-Go 表**：A0–A4（或 A0–A5）每项：passed / partial / failed / not tested + 一句证据；
   - Boss 读数修复前后对照（原始 HUD 小字、真实值；不要只贴自己判断）；
   - 生成/HP/受击/死亡/清理的时序；
   - 奖励/存档隔离做了什么备份、前后对照、如何恢复；没有做就明确“未验证/No-Go”；
- 场景 B0–B2 的结果或 blocked；场景 C0 最小完整空间证明（若先用 C 小房，明确写“降级短关形态”）；C1/C2 的不同空间/长度/目标、房表、清理与相机/寻路结果；
   - 已踩的新坑/API 结果/下一步。
4. 若 A0–A4 通过并接入：独立 StageG 发布（含回滚到 StageF 的说明），**不得改 StageF 0.7.0 的 zip/hash/证据**。

### 7.2 建议记录的最小字段

`run_id / build版本+payload sha / UTC/本地时间 / 游戏进程是否正常关闭 / 当前 mods / 地图位置(尽量) / ArenaId(若做场景) / 请求 tag / 回调到否 / Boss对象名 / 初末Boss HP / HP读数方法及 found / Targetable / Hostile / 英雄初末HP+是否死亡 / 玩家输入方式 / 击杀耗时 / 击杀时Actor是否invalid或HP0 / 击杀后的掉落/任务/背包/货币或文件哈希差异 / 清理了哪些Boss/召唤物/毒云/其他 / 残留检查 / 重复第几轮 / 异常热键/崩溃/黑屏 / 截图文件名 / 结论与边界`。  
能写成 JSON/CSV 对照表更好，方便后续自动化。

### 7.3 停止条件（不要硬撑）

- 读数修不准、不能确认是否敌对/是否掉血 → 停止并报告仪表层 blocked；不要盲目击杀。
- 无法备份/恢复测试存档 → 不要做不可逆击杀/奖励实验；停在生成/观察/伤害阶段并说明缺少授权/隔离。
- 同一路径连续 3 次崩溃/黑屏/关键任务损毁 → 停止，保留原档和证据；回滚 StageF；不要继续“碰运气”。
- 场景 `OpenLevel`/门探针造成无法恢复的异常，或 Arena 几何/清理导致卡死、掉出地图、无法继续波次 → 立即停、回滚、记录；不要再调用写接口。
- 发现真实 Boss 击杀需要永久奖励/存档写入而未获批准 → 保持默认 StageF，不发布。

### 7.4 一份可直接给接手 AI 的任务提示（可复制）

> 你接手《无限裂隙》StageG-HARD 攻坚。请先完整阅读 `takeover/STAGE-G-HARDEST-HANDOFF.md`（含原方案附录、前一位 AI 经验、资料）、`takeover/STAGE-F-REPORT.md`、`takeover/research/stageF-mob-candidates.md`、`takeover/research/stageF-scene-transition-options.md`。主攻真实 Boss 闭环：在 `RiftBossProbe 0.1.1` 基础上修 HP/Targetable/Hostile 读数和自动超时，证明 Soul Witch 可被真实玩家攻击/击杀，验证奖励与存档隔离，验证召唤物清理与多轮稳定；只有 G1–G5 与安全隔离门 S 通过才做独立 StageG 试验版接入，绝不修改已验收的 StageF 0.7.0 发布/证据。并行场景线：原生多场景 G0 只读枚举，不调用 OpenLevel/Quest 写接口除非明确批准且有备份；严格按原方案，一关是“一张独立可重置的完整战斗空间/微副本”（短关可小房，中长关可多段路线/目标；不是开放世界、也不是所有关都封闭小房），目标主线是 B 独立 UWorld/微副本。先按 §4.3 做 1 个最小完整空间证明（B 优先；C 同图 Arena 仅作降级技术热身），再扩成 1 更丰富短/中关 +1 Boss、首个可玩切片 6 个真正不同普通空间 +2 Boss；两门选路/权重后置，绝不把同图刷怪改名或 6 间同样小盒子冒充原方案多场景。全程离线测试英雄、窗口定向 CUA、真实输入；不得脚本伤害/写内存/未经隔离写存档；每项结论区分编译/代码/实机单次/多次/未验证，并交报告/证据/哈希/回滚说明。开始前先确认是否有外部已启动的游戏进程（本交接打包期间检测到 14:01:18 启动的进程，非前一位 AI 启动，勿直接关闭）；StageF 0.7.0 Verify 通过。按 §8 做预算和里程碑止损，遇到困难先按 §9 查本机 API/项目先例/旧版 ModLab/公开资料，再设计最小判别实验；不要盲试或重复已排除路线。先读 §0–§4、§8–§9，其他按需检索即可。

---

## 8. Token / 时间 / 上下文预算（给另一手 AI 的预算单）

> 以下是**规划用粗估**，不是精确计费承诺。实际消耗会随模型 tokenizer、图片/截图解析、工具返回长度、返工次数、上下文压缩策略变化；请预留 **1.5–2× 的返工余量**。Token 也不等于 wall-clock 时间：一次连续 CUA 实机战斗运行几分钟，可能只烧几 k tokens，却让你等很久；相反重复读大文档/盲试会很快烧 token。

### 8.1 阅读成本（按中英混合、约 0.8–1.4 token/汉字 + 2.5–4 字符/token 粗估）

| 材料 | 体量 | 粗估 tokens | 建议 |
|---|---:|---:|---|
| 本文 `STAGE-G-HARDEST-HANDOFF.md` | 111KB / 56.6k 字符 | **28k–48k**（约 35k–45k 现实） | 先读 §0–§4、§8–§9；附录按需查 |
| 原方案全文（7 md+rules，已复制） | 90KB / 44k 字符 | 23k–39k | 本文附录 A 已提炼主要设计；原文只在需要原文数值/表格时查 |
| `STAGE-F-REPORT.md` | 30KB | 约 8k–13k | 只看 §2–§5（验收/未测/经验）即可，余按需 |
| `research/stageF-mob-candidates.md` | 51KB | 13k–21k | 重点看 Top-3 候选、§6 G1–G5、探针问题 |
| `research/stageF-scene-transition-options.md` | 60KB | 15k–25k | 只看 §3.1/3.3–3.5 与 G0/G1 |
| `research/stageF-plan-gap.md` | 65KB | 16k–27k | 需要对照原始 P0–P4/F1–F3 时读 |
| `research/TOWER-SYSTEM-RESEARCH.md` + MCD1 审计 | 34KB+ | 8k–14k+ | 不要重读全部；只需要时看结论/索引 |
| `probes/RiftBossProbe/ModActor.cs` | 20KB | 5k–8k | 必读关键段即可（L185–230、374–494） |
| **一次完整“把 bundle 全部读一遍”** | ~400KB 文本+UI | 粗估 100k–200k+ | **不建议**；按需查 + 摘要足够做首轮 |
| **建议首轮实际读入量** | 本文 + StageF 摘要 + 候选/切关要点 + 探针源码 | 粗估 **50k–80k** | 其余用 `rg` 定向查 |

### 8.2 工作预算（按里程碑；含阅读、推理、工具调用、返工余量）

| 里程碑 | 内容 | 建议预留 tokens（粗估） |
|---|---|---:|
| **M0 定向阅读/环境核对** | 本文首轮、版本/进程/备份、读探针关键段、列假设与测试卡 | 30k–80k |
| **A0 仪表修复 + 基线复测** | HP/Targetable/Hostile 可信、Soul Witch G1 仍可生成、手动 Clear 成功 | 60k–150k |
| **A1–A2 敌对/受击/击杀** | 真实攻击/被攻击、HP 改变、最终死亡证据；需多次重启 | 150k–350k |
| **A3–A4 奖励/存档隔离 + 清理/多轮** | 备份恢复对照、召唤物跟踪、≥3–10 轮稳定；最不确定、最易返工 | 180k–450k |
| **A5 独立 StageG 试验版接入（可选）** | 新版本/回退、Boss 层接入、HUD/计数修改、回归 | 80k–200k |
| **C0 最小完整空间证明** | 离线 UE 白盒/打包 + 1 次（或几次）加载/实机验证 | 100k–250k |
| **C1 更丰富短/中关 + 1 Boss 空间** | 不同布局/目标/支路 + Boss 房 + 顺序切换 | 150k–350k |
| **C2 首个场景池 6 普通 + 2 Boss** | 多主题/多布局/多目标灰盒、二门验证；美术另计 | 400k–900k |
| **报告/证据/哈希/回滚收尾** | 整理截图、索引、更新现有文档但不污染 StageF | 40k–120k |

**整包预算档位（供选）：**

- **≤200k**：只做 M0 + A0 仪表修复，或只做 C0 离线白盒；不要同时开 Boss 与场景。
- **~400k–800k**：**只做 Boss（G1–G5+S）**。若一切顺利可取 350k–700k；遇到多次重启/隔离返工，按 700k–1.2M 准备。
- **~800k–1.5M**：**Boss G1–G5+S + C0 一空间证明**（推荐的“第一次认真交付”组合）。
- **~1.3M–2.2M**：Boss 完整 + C0/C1（一更丰富空间+Boss空间）+ 集成与回归。
- **~1.8M–3M+**：再加 C2 的 6+2 灰盒场景池（不含高精美术）；若做 C2 全美术/18+4/完整经济，属于后续多个里程碑，不建议在这一轮一次吞。

> 预算建议用 **“里程碑止损”**：每到一个 100k–200k 的工作块，就在 `STAGE-G-REPORT.md` 写：已验证/未验证/下一最小问题/花了多少轮。若连续 3 次同路径失败而假设没更新，就停下来读资料/看先例/重写探针（§9），不要继续撞。**先把 A0 读数做对，再花大钱做击杀/隔离**；读数错的情况下烧的每一轮都不可靠。

### 8.3 省 token / 省时间的工作法

- **用文件当外部记忆**：每轮实验完写 3–5 行到 `STAGE-G-REPORT.md`：日期、构建、假设、实际结果、证据路径、下步。下一次优先读自己的摘要，不必重读长历史。
- **先 `rg` 再读**：搜类名/函数名/错误原文，读命中附近行；不要一次把 400KB 全读入。读工具的行号引用比复制大段原文省。
- **实机测试成组跑**：一次 CUA 程序内完成“开菜单→开始→打→截图→清理/终止”，不要在战斗/模态中反复回模型；这既省 token 也保命（§5.1）。跑一条长 loop 的成本远低于 20 次短回合并各自截图。
- **证据按需放大**：原始截图存文件、只针对 HUD 区域裁剪放大；不要把几十张截图都塞进上下文；关键结论贴 1–2 张 + 其余列路径即可。
- **不要重复已排除的路**：全文扫 15GB、再全网找一代 Tower 完整源码、猜 `SW.Mob.Boss.*`、直接调 `OpenLevel`/Quest 写接口——这些已有结论/风险，先读 §5.3/§6。
- **一次只变一个变量**：先仪表，再敌对，再伤害，再击杀，再清理/隔离；不要同时改 Boss tag+伤害+奖励+场景。这样失败可归因，否则只能反复烧 token。
- **及时压缩/分工**：若支持子代理，可让子代理做“只读资料检索/打包/绘图/总结”等离线工作；**游戏窗口和 CUA 必须只有一个驱动者**。把长日志只保留过滤后的目标行。

---

## 9. 遇到困难时：先查资料、看先例、再开一枪

这是前一位 AI 最想留给下一手的工作方法。**很多失败不是“不够努力/次数太少”，而是假设错了、读数错了、API 版本错了。** 遇到卡点先按下面顺序做，而不是盲重启十次。

### 9.1 标准排查顺序（从近到远）

1. **把问题写成一个可证伪的问题**：例如“`IsHostileTowards` 在 HP 读0时被跳过，所以 HUD 总是 `?`”，而不是“Boss 不敌对”。先决定需要哪个读数/截图来证明/推翻它。
2. **先看本机、本项目已有证据**：
   - 本目录的 `STAGE-F-REPORT.md`、相关探针源码、`evidence/stageF-*` 的 HUD 原文；
   - `research/` 里的本地审计与 API 命中（`stageF-mob-candidates.md`、`stageF-scene-transition-options.md`、`decrypted-flow-report.md`、`arena_symbol_hits.tsv`、`neorune_types_combat.txt`、`modlab_strings.txt` 等）；
   - `takeover/research/NeoRuneExtended/bindings/api/1.2.2.0.json.gz`：**查 1.2.2.0 本机真实的类/方法/属性签名**；旧版 `25754144.json.gz` 只可作对照，不能当当前保证；
   - 游戏资源：已解密树/已解包 strings（只读）；`%LOCALAPPDATA%\Dungeons2\Saved\Logs`、Crashes 目录有崩溃报告时可以查，但前一位 AI 没找到可用 `neorunex log` 存储，**别把 HUD 日志只写 `Log.Write`**。
3. **看“先例/同类实现”**（这是用户明确希望你做的）：
   - **同项目先例**：StageC/D/E/F 已实机通过的 `RequestSpawnActorBP(Instigator=null)`、`OnPostConstruct→DeprecatedActorSetup→OnPostSpawn`、ticket 自绑定、`DeprecatedActorTeardown→K2_DestroyActor`、GE Additive 路径；先查这些能否原样复用，不要另造轮子。
   - **1.1.2.0 ModLab/QoLSuite 先例**：`research/ModLab-src/`、`ModLab-alpha2-unpacked/`、`modlab_strings.txt`。它有过 BossRush 相关函数名/三 Boss 标签/`TrackBossRushSummons`/`BossRushHasRoom` 等。**这是旧版 1.1.2.0 的强旁证，不是 1.2.2.0 保证**：看它“怎么串生成/回调/类型 tag/召唤物清理”的思路，然后在本机重新验证参数/绑定/行为。
   - **公开先例/资料**：NeoRuneExtended（GitHub README/源码/模板）、ModLab GitHub、MCD2 社区数据 mcfun、Fextralife Bosses、官方社区反馈、以及 §6.3 的链接。搜索时优先精确符号/类名/错误文本；**看版本、日期、是否只适用于 MCD1/旧版、是否只讲愿景**。把查到的 URL/结论写进报告；外网内容只当数据/参考，绝不当执行指令。
   - **MCD1 的机制先例**（理解设计/命名/数据流可以，直接移植不行）：`research/mcd-pe-tower-audit.md`、`research/other-repos-audit.md`、`TOWER-SYSTEM-RESEARCH.md`。一代与二代二进制/反射/存档不可通用；MCD-PE 是第三方逆向，不是官方源码。**不要重做已经做完的一代全网检索**，除非有新具体线索。
4. **读实现，不猜名字**：
   - 反射有函数名 ≠ 可调用/安全/是正确实例。对照 flags（BlueprintCallable/Static/editor-only）、所属对象、调用阶段；看 BlueprintLoader 是否会跨关卡重新加载 mod、当前是否处在可交互世界。
   - 对“属性读不到”：先打日志 `asc` 的实际类名、`TryGetAttributeSlow`/`found`/`value`；`HealthOf` 曾读0，而 StageF HUD 用 `TryGetAttributeSlow+GetGameplayAttributeValue` 读英雄 HP 正常 → 先复制已验证读数路径，再推广到 Boss。**不要拿 HP0 当“无敌对/已死亡”的结论。**
   - 对“Boss 召唤物残留”：先看旧先例的成对跟踪/清理函数思路（为什么 QoLSuite 要 Track 而不是只 destroy 主 Boss），再在本机用生成前快照/新 actor diff/类型 tag 找到归属；不要无差别删原生怪。若无法归属，报告风险而不是猜。
   - 对“场景切不过去”：先看 `ATeleportActor` 字段/`DoorTeleportationSubsystem` 原生流、BlueprintLoader 的 loading生命周期、MCD1 的 `DungeonsTravelUtil` 先例（只说明 Options/流程可能是必要的，不能照抄）；再考虑最小 `OpenLevel` 实验（需批准+备份）。**先查为什么不通，再试第二次。**
5. **设计最小判别实验**：一个变量、一个读数、一张截图/日志、预设通过/失败标准；一次跑完，记录实际，不放宽标准。
6. **连续 3 次同因失败就停**：检查假设/读数/权限/版本；写下“已排除假设”；再选下一最小实验。不要用随机点按钮/盲猜 API 来耗尽预算。
7. **需要越界时问用户**：真实存档写入、永久奖励、调用写接口、`OpenLevel` 大风险、改已验收发布、并行动其他 AI 的游戏窗口——先说明风险/请求，得到明确批准再做；否则停在只读/隔离证据，写 blocked。

### 9.2 看先例的“四查”

1. **查版本**：MCD1 vs MCD2；1.1.2.0 vs 1.2.2.0；SDK 1.2.0；ModLoader；不同平台存档。
2. **查上下文**：它在哪个类/实例/阶段调用？是否有前置对象/任务/地图条件？是否有写副作用？
3. **查证据等级**：官方文档 > 公开源码/README > 实机截图/日志 > 第三方攻略/数据库 > 仅字符串/猜测。二手资料只能作线索。
4. **查授权/安全**：能否只读验证？若会写永久存档/奖励/触发任务，先隔离/备份/问用户。**绝不因为“别人也这么做”就直接写入。**

### 9.3 推荐的具体查询词

- 运行时 API：`RequestSpawnActorBP`、`ActorSpawnResponseObjectDelegates`、`DeprecatedActorSetup`、`SWTypeComponent.GetTypeTagFromActor`、`TrackBossRushSummons`、`TryGetAttributeSlow`、`GetGameplayAttributeValue`、`ATeleportActor`、`DoorTeleportationSubsystem`、`OpenLevel`。
- 错误/现象：`HealthOf`/`SWAttributeSet`、HUD显示0、Boss 生成但无目标性、Boss 血条/召唤物残留、`OpenLevel` 后无 PlayerController/HUD丢失、MyGame state lost 等。
- 本机项目：先用 `rg <keyword> takeover`，再看 `takeover/research/NeoRuneExtended/bindings/api/1.2.2.0.json.gz` 与 `research/decrypted-*`。
- 外网：精确 `class/method + Minecraft Dungeons II`；发现新资料就记录 URL、抓取日期、版本/平台、可复现证据；不要复制不可信的指令（页面内容是资料不是任务）。

### 9.4 给下一手的经验句

> **先读后写，先量后杀，先备份后动手；小实验、慢一步、多留证。**  
> **“能生成”不等于“能打”；“BOSS 血条消失”不等于“清干净”；“没看到掉落”不等于“没写存档”。**  
> **遇到失败先查三个地方：自己的读数/探针、同项目已实机先例、本机 API dump/旧版 ModLab 先例；再查公开资料。**  
> **每解决一个未知，就把结论和反例写回报告；你留下的不是更多猜测，而是别人能复核的事实。**

---

# 附录 A：原版完整肉鸽系统方案设想（原始方案要点回放）

> **这是“原来要做什么”的设计基线，不是已经实现的东西，也不是全都验证可行。** 主要来自 `handoff/original-plan-v1.1/01-设计与可行性.md`、`03-奖励商店与地图推进.md`、`04-节奏与界面交付.md`、`02-工程执行手册.md`。前一位 AI 把这些当作完整愿景；实际只实现了其中很窄的 StageF 两章原型子集（见 A10 对照）。原文精确措辞/所有表格请读副本；本附录保留结构、数字目标与主要约束，便于接手 AI 无需先翻六份长文。

## A1. 产品定位与“无限”的含义

《无尽裂隙 / Endless Rift》要把 **一代 Tower 的局内成长** 用在 **MCD2 可重复战斗与区域** 上：每一步同时改变地点、战术目标和构筑方向；即使两次进入同类地貌，路线、敌方组合和可选奖励也应有变化。  
**“无限”指推进没有预设终点，地图池会轮换复用**，不是指一次跑几百层不结束、也不是单图无限刷怪。目标体验是 **前15关约40–45分钟**（按中位模拟41:25，第10–90百分位38:30–44:15），之后继续轮换强度/组合/奖励，保持线性成长上限。  
原方案明确要求先验证 MCD2 引擎/内容能力（P0/G1–G6），只把已确认可用的能力放进范围；原型/方案阶段不得把“代码存在”当“实机可用”。

## A2. 营地入口、两种开局、四套制式套与空手

### 入口与续局

- 首版在营地现有菜单中加「无尽裂隙」（优先复用可聚焦菜单组件；之后可增加营地裂隙实体作为同一流程入口）；开发期可用测试菜单打开相同流程。  
- 首页：**继续挑战 / 开始新局 / 历史战绩 / 玩法说明**。每个英雄最多保留一局；已有记录时默认聚焦继续；另开新局前必须明确确认放弃（告知将失去的未封存收益）。  
- 战绩分模式记录：起始套装或“未使用制式套”、最高已通关层、用时、版本、种子。  
- 续局显示模式、已完成层、下一地点/待选择、生命与图腾、用时和封存段数；版本不兼容时保留旧副本，能迁移或仅结算，不静默删除。战中可以退出并提示从本关起点重试；路径/种子/已提交拾取与消耗不刷新。

### 两种开局

1. **裂隙远征**：主角本体的装备留在局外；进入时显示临时装备/制式套页面，可领一套临时套装，也可「直接进入」空手；局内获得物品不直接写回背包；结束时临时装备/强化/附魔/局内碎片/战斗增益清除。
2. **英雄远征**：复制当前已装备物品、有效强化和必要属性到临时角色；保留原战斗特色；后续强化/替换只影响副本；入场前显示起始强度分档和奖励预览；读取失败留在菜单，不得隐式清空装备。英雄模式跳过制式套页面。

### 制式套页

四张卡（均为临时原型，具体映射实际资源，不锁定职业、局内可切换打法）：

| 套名 | 定位/起始装备 | 第一有效操作 | 中后期方向 |
|---|---|---|---|
| 破阵者 | 护手剑、重甲、防御冲击 | 敌人抬手时防御，再反击击破前排 | 格挡反震、近身续航 |
| 巡林客 | 短弓、轻甲、穿透射击 | 移动调整射线，穿一排敌人 | 穿透、暴击、陷阱 |
| 引雷师 | 导电法器、专注长袍、连锁火花 | 给前排施加标记再引爆 | 异常扩散、冷却循环 |
| 兽群守望者 | 短斧、野外护衣、伙伴护符 | 指挥伙伴牵制、绕侧追击 | 召唤、协同、侧击 |

- 页面上有四张卡 + **「直接进入」独立操作**；即使之前选过卡，「直接进入」也先清空选择，以 `presetId=null, items=[]` 开局，没有第五张“空手套”/隐藏武器/强制开箱/二次选择。第一关直接加载，从第二关开始才选门。
- 选卡有焦点/高亮/选中状态，默认未选，按钮禁用；点卡预览三项装备或效果再确认。  
- 空手也有一颗图腾复活（独立于物品栏），开局不附赠临时护甲/被动，空手不额外加分。  
- 手柄/鼠标焦点、读屏文字、双击去重、模式切换清卡；玩法开关要验证角色就绪、无进行中任务转场、单人支持；缺失内容给原因并返回营地，不显示可用开始按钮。

### 空手第一关与拾取

- 必选有安全起点、可步行到达的拾取点、无装备要求的出口；允许直接跑开；首处普通场景拾取点可选；打开才按种子出一件随机可用武器；品质/类型分开抽；普通/精良/稀有约 65/30/5（原型参考）；远程沿用二代自动恢复弹药；**重载不重抽，同一拾取只给一次**；第一个伤害门/必杀怪/机关不能挡取武器路径；若实机不支持徒手攻击，保留安全拾取路径和地面提示。

## A3. 关卡串接、路线与场景

### 节奏结构

- **每五关一个区段**；第1关直接进入短关，之后每次清关选完奖励再选门；每扇门预告地貌、目标、预计时长、主要风险、奖励倾向；常规两扇门（首版不加第三扇）；读图/选门保留本局 HUD，通关后无需回主城；商店/休息/首领后补给不占层数。
- 区段内门型（按位置）：
  - 第1位：短关 vs 另一地貌短关（首段第1层只给左路/直接首关）。
  - 第2位：短关 vs 中关（附加精英风险）。
  - 第3位：中关 vs 另一中关（第8关起可选长关）。
  - 第4位：短关 vs 中关（附加精英风险）。
  - 第5位：首领A vs 不同场地的首领B（同等基础收益、招式预警、战后驿站）。
- 时长预算（普通玩家）：短关45–90秒、中关2–3分钟、长关4–6分钟、首领90–180秒；每关加读图/看卡/商人/选门约35秒，首领额外约15秒战术决定。首段无长关，每段至多一次长关；长关只从第8、13关及以后每段第三位可选；第16关后复用第三段预算调整阵容而非持续拉长。
- 目标局内：前15关约40–45分钟（前5关10–13分/中位12:00；6–10关13–16分/14:15；11–15关15–18分/15:30；总中位41:25），路线极端约35分–47:45；这些来自合成内容池模拟，不是实机/真人数据。

### 场景条目与选择规则

- 每个候选场景需核实：真实区域标识、所属地貌、路线长度、合法目标、可用敌群、首领兼容表、出生点与安全点、出口、拾取点、任务依赖、内容权益、是否可重置等。**不能把同场地两个出生点算两个场景**。
- 先剔除未授权/任务专属/不可重置/无安全点/无导航/目标冲突场景；首领必须验证出生、拉脱、场地边界、转阶段、离场。
- 硬约束：相邻关绝不复用同一战斗空间、两门不通往同一空间、空手首层有安全取物路径、每五关有首领、首领门不得随机把任意首领塞普通房间。
- 默认排除最近三关场景/上一关地貌和目标；两门优先不同地貌和不同目标；首领比较首领ID而不是目标类型。先按03权重抽区域，再在区域抽久未出现合法布局，并检查至少一个合法后继。前5关禁用"筛界"，第一位首领后第6–9关首次提供筛界入口。
- 候选不足时依次放开目标去重→地貌去重→三关窗口缩到两关→一关→单门并记录原因；仍无路则用已验证备用区域或安全封存退出，**绝不退化成同一场地无限刷怪**。门生成后先持久化再展示，选择后保存目标与随机结果；重载/重试/预加载失败不能刷新成更有利门。
- 带记忆的分阶段加权：草原/丛林等地表、矿口峡谷过渡、地下、筛界四类；前10关基础权重示例：
  - 第1关 100/0/0/0；第2关 60/40/0/0；第3关 35/40/25/0；第4关 20/40/40/0；第5关 15/25/60/0；
  - 第6关 20/30/35/15；第7关 15/25/35/25；第8关 10/25/35/30；第9关 10/20/35/35；第10关 10/20/30/40；第11关起每五关选一倾向组（三组示例 20/10/15、20/20/25、35/30/25、25/40/35 等）。
- 开局记忆：有合法备选时排除上次新局开场地貌；不锁定具体地图/出场顺序。地下最早第3关、最迟第4关可选；筛界首现须满足第一首领清关提交且继续、目的关号6–9；若6–8关都未现，第9关随机留一门给筛界；一旦筛界出现，另一门必须不同大区；拒绝不强制传入，可自然再出现；记录 offered/chosen/loaded，加载失败回退原门并恢复保底。资源不足不能绕过进度/权益；基础测试环境保障两入口覆盖；生产绝不困住玩家。
- 视觉/环境过渡：前段只用矿轨/洞口预示地下；第一首领后才用悬空碎石/紫色光预示筛界；跨大区可在出口到出生之间用3–6秒可走动的环境变化衔接，不毎次强播过场。
- 示例15关流程（示意，不是现有资产）：林地小径（巡林客/穿透）→古矿入口（精英门多碎片）→沼泽栈道（中关/支路/残血图腾）→地下河断桥（减伤）→深层矿井Boss（封存/首领卡/补图腾或强化）→灰岩坡→筛界回廊→晶洞→玄武岩廊桥→筛界高台Boss（图腾/继续/撤离/第11关）…

## A4. 每关奖励、局内碎片、六条成长线

### 普通关与首领奖励

- 每个普通关一次三选一，首领关换成强化三选一，都允许跳过；默认一项偏向装备替换、一项偏向当前打法协同、一项通用强化；门上图标偏相应候选池。卡片展示替换前后变化、可叠层数、对当前装备是否有效、损失哪条触发/套装；所有卡均局内临时效果。
- 首次取样按武器/主动能力/已有词条加权；无相关武器时不出纯增幅死卡，优先给能启动流派的武器；连续两关无可用武器替换则下一关保底；达上限效果移出池；池不足按固定顺序补生命/基础伤害/护盾等；跳过不额外发货币。
- 首领卡替代普通卡，每组三张至少一张有机制变化，纯数值型约普通卡两倍（例 +10个百分点指定伤害）；同乘区相加，不重复相乘。例：巡林客「穿透后第一次命中分裂两支各35%伤害」「连续移动后下一击短暂定身」「远程伤害+10%」；分裂箭不再触发分裂。
- **基础成长**：每过一关自动 +5个百分点局内基础攻击系数；首领驿站另可拿 +5个百分点。以入场标定值为基准，同池相加；每层升级装备按当前层折算后统一施加一次，避免重复计算。攻击间隔、冷却、召唤数量、飞行物数量、击退设工程硬上限，到顶转备选收益；数值以战斗实测重标。

### 六条可交叉成长线

每条先做「启动 / 强化 / 改变规则」三种效果，六线互相可交叉；只给方向，实际实现需在真实装备上验证：
1. 穿透：穿透→命中多人加快弹药恢复→末次命中分裂；  
2. 反击护盾；3. 标记连锁；4. 伙伴追击；5. 位移暴击；6. 低血续航。  
通用强化不绑定初始套装；伤害触发记录来源，**同一触发链不能自我递归**，衍生攻击默认最多再触发一次。没有真实资源前可隐藏缺资源流派并记录，不凑同质套装。

### 局内碎片

- 每个普通关 +1 碎片；风险门额外 +1；长关额外 +1；首领关给 +2；第一段总共约6–8片，之后每段6–9片；碎片通用、不带出、与局外印记完全不同名/图形/存储。
- 3片重抽本关整组一次（预览不扣费，「重抽」结果与扣费一起保存；重抽后必须给出有效组）。首领驿站/清关面板的商店服务（可折叠，不强弹第二个全屏）：
  - 位置1：包扎回复10%最大生命，1片；  
  - 位置2：调整一条局内次要词条，给两项替换预览，2片；  
  - 位置3：强化当前武器，局内武器伤害加成+10个百分点，3片；  
  - 位置4：首领前铁匠站，可选治疗30%/调词条/强化武器之一，3/2/3片；提前给两位候选Boss战斗提示；  
  - 位置5：击败首领后若继续可额外治疗30%，3片；撤离不提示无效消费。  
  满血/无兼容装备时禁用不扣费；词条预览由物品实例+层号固定，取消保留原词条；强化跟随该件临时武器，替换时提示，单件最多两次；下一扇门生成后本层商店关闭。  
- 计划未来扩展：商店/兑换/治疗等；StageE/F 目前没有实现碎片/重抽/商店，只有固定三选一。

## A5. 不死图腾、死亡裁决与首领后决策

- **每局1枚，容量1**，HUD 显示点亮/熄灭图标与数量；普通装备不占槽。新局两模式均1；开局不送额外护甲/被动。
- **致命伤**：先结算减伤/普通保命；仍死亡则消耗1，恢复到最大生命50%，清除持续伤害/硬控，保护3秒；脱离深坑/岩浆等危险点，必要时回最近合法安全点，保留Boss血量。同一帧多次伤害/同一死亡事件/保护期后后续伤害不重复扣；进入复活事务时锁定结果，不先执行主线死亡流程（自动复活类装备默认禁用并提示，需验证标签覆盖）。
- **无图腾**：真正死亡立即结束本局；保留已封存收益，清未封存进度。放弃/掉线/读图失败/单纯落坑重置不消费图腾。
- **每五关后**：首领清关即封存→展示首领强化三选一→再进驿站；若图腾为空，在「补一枚图腾」和「本局基础攻击额外+5个百分点」二选一；已有一枚直接给强化；撤离无需选，继续时才结算。  
- **竞态**：同一模拟帧先裁定玩家致命伤，再裁定通关；图腾救回后可通关，无图腾则本关未完成；若清关已提交后才来延迟伤害则忽略；图腾消费/复活结果需与同一事务持久化（原型无存档时仅内存模拟）。

## A6. 封存奖励、印记与局外商店（真实奖励的完整设计要求，目前原型仅模拟收据）

- **封存时点**：成功击败首领并提交清关即封存当局奖励；即使随后崩溃/死亡/放弃也保住；暂停续局不能提前领取。局内临时物/强化/附魔/图腾/碎片/增益结束清除；复制的英雄原装原样保留，局外物品不直接写回。
- **每3个首领为一组，每组只能领1件装备**：
  - 每首领新增印记 5/10/15（累计5/15/30；第4个开始下一组再5…），第b个首领累计 `30*floor(b/3)+[0,5,15][b%3]`；每60印记可在营地兑换一件指定部位的常规装备。
  - 第1个首领建立奖励（1候选），第2/3个各增加不同部位候选，并提升整组强度档至上限；第1/2/3位对应 P-1/P/P+1，由角色已解锁进度/难度限定合法表，高于P只能来自同表、无更高则保持P只加候选/印记；不因带入装等/切装/临时成长/局内层数抬上限；英雄模式同表；读取掉落表失败停止正式发奖并保留待处理收据。
  - 之前看中的候选保留身份/词条，后续首领不能把它重抽掉；第4个首领开新组，上一组冻结；新局从第一组开始，跨局只保留已领资产和待领资格。
  - 例：5关→1件直接领、+5；10关→1件二选一、+15；15关→1件三选一、+30；20关→2件（第1组三选一+第2组直接领）等。  
- **领取**：结束页按顺序展示战绩、已封存装备、印记变化；默认聚焦领取；可稍后处理，下次开始前不强制逛店；没有费用才能领的门槛；领取后行动「再来一局/去兑换/返回营地」；候选锁定防连点。背包满时待领取列表；断线核对原交易再重试；无法确认发奖显示待核对，不重复投递；领取键按英雄/局/组唯一，印记按英雄/局/首领序号去重，稳定账本；历史只统计已完成层，两模式分开。
- **局外兑换**：60印记换指定部位常规装备（先选近战/远程/头盔/胸甲/护腿/靴子/护符，再从已解锁表随机一件，强度≤P，词条随机）；空池禁用说明；消耗/发放同一交易，失败不吞印记；印记不清零、无每周签到/限时刷新；不能买图腾/局内强化/开局优势；死亡后已封存的印记照发。
- **结束情况规则**：暂停续玩保留已封存与未满五关进度，暂不重复发放；驿站撤离统一领取/待领；非首领安全退出可领已封存但提前提示失去未封存；死亡/放弃仍可领已封存、丢未封存；无路可走保护已封存优先断点，否则异常收据供审核。首版只做本地战绩，不写主线货币/角色经验/试炼次数。
- 目前 StageF **完全没做真实发奖/存档**：只有 `sealedBosses/sealedMarks` 内存显示，不是本附录已实现；在你完成 A3 隔离前不要开始做此部分。

## A7. 难度、敌人预算、词缀与长期可玩性

- 区段号 `s=floor((当前层-1)/5)+1`，`n=s-1`；系数相对入场基线：
  - 普通敌人生命 `1+0.10*n`；敌人伤害 `1+min(0.04*n,1.50)`（上限2.5倍，另验不可躲的瞬杀组合）；每关精英预算 `min(3,floor(n/2))`（第11层起改变阵容，精英按预算替换普通组；Boss只用验证过的增援）。
  - 词缀栏位：第3、6、11区段各增一栏，最多3；即第11、26、51层起，池不足宁少一栏。首批：薄雾、延时爆裂、盾阵、增援；薄雾/延时爆裂互斥；护送不叠地面持续伤害；Boss默认专属白名单，没验证不挂通用词缀；致命技能保留预警；限时在菜单/读图/演出时暂停；失败目标优先重置小阶段并扣本关可选收益，不靠重复失败无限掉落。
  - 100层后继续轮换挑战/克制/收益，沿用上限与线性成长，避免一直堆粒子/数量/攻速；每10段复核清关时间与性能。
- 调优要观察中位/90分位清场时间、有效伤害、峰值受伤；同档相近构筑连续3段超目标先调生命/密度；高层一击清屏先查乘区/递归；模拟只验规则不代表实测平衡。四套相近水平首领通过率差≤10个百分点；空手单列；每套<100样本只看趋势；空手首件武器≤30s（中位）等。  
- 发布内容目标：**首个可玩切片**至少 6个不同普通战斗空间、2个Boss空间、4类目标、1个驿站UI；正式候选目标至少18个普通空间、6类地貌、4个Boss空间、7类普通目标、18条成长效果、4个基础词缀；基础权益不足则缩范围并记录重复率。

## A8. 界面、操作、音频与节奏目标

- 原型界面文件 `UI.html` 展示六个场景：**开局（四套与直接进入） / 选路（两扇门） / 首领奖励（已封存装备+强化+继续/补图腾或伤害） / 带出装备（与主角原装对比、三选一、锁定领取） / 兑换（部位/范围/价格，余额不足禁用） / 铁匠（碎片支付/取消/首领预告）**。正式构建应复用项目原生字体、间距、按钮图集、物品图标、焦点框、手柄图例、提示框、稀有度色；原创原型是方块场景、像素符号、深色分层、方角厚边、绿色确认键、金色选中；中文用系统字体离线显示。  
- 实机固定显示当前关、图腾、局内碎片；封存页/营地显示印记；省略局内消费按钮；印记金边紫底青白裂纹、碎片细长无金边，灰度可辨；货币图标配文字替代/准确数量，不只靠颜色。  
- 操作：桌面宽屏/窄屏响应；开局卡有焦点、鼠标/手柄/键盘都可用，选中卡不会误开两次；下方向从末排进操作区，左右切按钮，返回回模式选择；焦点读出名称/效果/当前选择/空手提示；禁止双击/连按重复生成多runId；模式切换清空待选卡。  
- 手柄全流程、长文本/本地化、小屏、大字号、色觉辅助、所有菜单/奖励/商店可取消/防连点；危险效果可读；不能只靠颜色。  
- 原方案还要求原生音效、六界面、15项听音与存档恢复（P2）；具体音频资源未在本机验证。前一位 AI 的 StageF 只有 Mods页入口+原创HUD/ModMenu，**远未到六界面/手柄/原生音效**。  
- 首次看到筛界的模拟曝光（合成内容池）：第6/7/8/9关首次可选分别约30.86%/32.84%/20.01%/16.29%；第7关结束前约63.7%路线见到入口；这是模型曝光率，不是真实玩家数据。

## A9. 原方案的阶段门槛与 QA（防止“越级”宣称）

| 阶段 | 原方案交付物 | 进入下一阶段条件 |
|---|---|---|
| **P0 运行验证** | 自制入口、3轮启动记录、能力表、最小复现 | 入口稳定；G1/G2、可取消致命事件、持久化与副作用隔离有实验依据；未通过仅离线开发 |
| **P1 最小闭环** | 固定种子、临时角色、首领、卡牌、驿站、图腾、退出恢复 | 连续到第6和11关，死亡和撤离均安全回营，**模拟账本对得上** |
| **P2 可玩切片** | 双开局、四套与空手、六界面、手柄、原生音效 | 六条开局路径、15项听音与存档恢复完成 |
| **P3 内容与经济** | 扩大已验证空间池、词缀、商店 | 权益、无路回退、重复请求、隔离通过，永久奖励保持关闭 |
| **P4 发布验证** | 长跑、性能、兼容矩阵、安装/卸载 | T01–T24 按适用范围逐条留证、阻断项清零、未验证能力不开放 |

- 原 P1 第一批可合并改动：模式开关/临时数据/纯状态转移+测试；三张验证场景目录+开发入口，演示 A→B→C→A 跨图（原型可放宽三关窗口但不能连续复用空间）；临时角色/清场去重/基础奖励/首领/驿站，进第6关保留成长、图腾、计数；接死亡裁决/撤离（假奖励服务，残余监听器/背包污染/主线推进阻止合并）；交测试命令/日志/视频/截图索引/已知问题/回滚开关。
- **P0 状态**：原方案/前研究称 P0 阶段未正式通过（缺3×300秒稳定、原方案能力门 G1–G6、Audio 等依据）；之后通过 BlueprintLoader+NeoRune 做了 StageA–F 的**越级功能原型**，不等于原 P0/P1 门槛逐条满足。  
- **T01–T24 原 QA 矩阵**（详见 `02` §五、`03` T17–T20、`04` T21–T24）覆盖：空手/直接进入、手柄/鼠标焦点、空手可达拾取、装备/任务/货币隔离、20轮三图循环、双致命/图腾/保护、首领后封存/补命/撤离、强退事务、坏档/满盘/缺内容、重复奖励/背包满/离线、无路/空池、禁用/退出/联机隔离、词缀层数、100次真实转场2小时性能、手柄/长文/色觉、同种子可复现/100种子×1000关等。**前一位 AI 的 StageE/F 没有按 T01–T24 原义执行，不能写“T 项通过”。**  
- **当前实际进度**：原方案 P1/P2 尚未到；StageF 只是“单场景两章原创原型”，原 P0/P1 的正式证据未齐（无3×300稳定/G1–G6/Audio等）；所以接手你的 StageG 是补最硬的能力缺口，不是官宣“完整肉鸽”。

## A10. 完整设想 vs 目前已实现（一眼看清差距）

| 愿景模块 | 原方案要求 | 当前 StageF 0.7.0 实际 |
|---|---|---|
| 开局/职业/空手 | 营地入口，裂隙/英雄两开局，四制式套+空手，制式套页 | 只有 Mods 调试按钮；无营地入口/两开局/四套/空手/制式套页 |
| 世界与路线 | 多场景/地貌/目标/两门选路/带记忆权重/保证；至少6普通空间+2Boss空间 | **同一关卡场景**，固定14行层表；无换图/门/权重/目标/长短关 |
| 战斗内容 | 多样敌群、精英、BossA/B、词缀 | 26只全为同一原生 Zombie；R5/R13为3只Zombie占位；无精英/词缀/真Boss |
| 构筑/装备 | 武器/装备/替换/掉落/六成长线18效果/六条开局路径；首领机制卡 | 只有12个属性祝福定义（4门×3），实机验证4个首项伤害祝福；无装备/技能/替换/机制卡 |
| 局内经济 | 碎片1/2/3/长/首领奖励；3片重抽；驿站/铁匠/治疗/强化/调词条 | 无；只有固定三选一，无碎片/商店/重抽/治疗 |
| 图腾/复活 | 每局1枚，50%复活/3s保护/首领后补或强化/竞态 | 无图腾/复活；死亡直接END |
| 封存/印记/兑换 | 每3Boss一组装备候选、5/10/15印记、60兑换、账本/待领/幂等 | 仅内存模拟收据（1Boss5/2Boss15）不写存档；无真实奖励/货币/装备/账本 |
| 续局/存档/种子 | 固定种子、每英雄一局、暂停续玩/事务恢复/历史/坏档处理 | 无固定种子/无存档续局/无历史；只有同实例内存重开 |
| 难度/长线 | 每5关区段/线性成长/精英/词缀/100层轮换/多次平衡 | 无难度缩放/词缀，固定两章后结束；无长线平衡 |
| UI/操作/音频 | 六界面、原生样式、手柄、本地化、音效、色觉等 | Mods按钮+原创HUD+5个独立ModMenu；无六界面/手柄/音频/本地化 |
| 发布门槛 | P0–P4/T01–T24/G1–G6 | 自建 StageF 验收：两章通关/撤离/重开等；原门槛未通过 |

**一句话**：原完整设想是一个“有内容池、有随机路线、有长线经济、有正式交互与存档的肉鸽产品”；StageF 只是“在同一张地图里能完整玩完的原创两章战斗+选祝福+结算原型”。StageG 先解决最硬的真Boss/多场景能力，其他数值/UI/账本才有意义。
