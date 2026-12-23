# 先读这一页：StageG-HARD 接手速览

> 这是 [STAGE-G-HARDEST-HANDOFF.md](STAGE-G-HARDEST-HANDOFF.md) 的一页速览（约 3–5 分钟读完）。需要细节、证据、完整方案、资料链接时再读主文档对应章节。两者及所有补充资料都在 `STAGE-G-HARDEST-HANDOFF-BUNDLE.zip`。

## 1. 你的任务

接手《无限裂隙》从“单地图两章原型”向完整肉鸽前进时**最耗实机时间、最不确定**的部分，主攻两件、探索一件：

1. **主攻（约70%，最重要）：真实原生 Boss 完整闭环（StageG-A）**  
   从 `RiftBossProbe 0.1.1` 已能生成 Soul Witch 出发，修好读数并实机证明 **G1 生成 → G2 敌对攻击 → G3 可被真实攻击/可击杀 → G4 Boss+召唤物清理 → G5 多轮稳定不崩**；另过**安全隔离门 S**（击杀不会污染存档/背包/任务/货币，或已验证恢复备份）。全过才做独立 StageG 试验版接入；**不改已验收的 StageF 0.7.0 发布/证据**。
2. **并行场景线（约20%）：独立战斗空间/微副本制作（StageG-B/C）**  
   原方案不是 Tower 每关一间封闭小房，也不是现在的一张大地图换逻辑层；而是**一关一张独立、可重置的完整小型战斗空间/微副本**（短关可小房；中/长关可多段路线、目标、支路、机关；首个可玩目标 6 个不同普通空间 + 2 个 Boss 空间）。目标主线是自制独立 UWorld/微副本（B）；切图/状态未通时，同图 Arena 预制体（C）只作 C0 降级技术热身，不能冒充原方案完成。
3. **探索（约10%）：原生切关 G0 只读**  
   枚举 `ATeleportActor` 门/目标 level；未获明确批准+备份前**不调用 `OpenLevel`/Quest 写接口**。blocked 是可接受结果。

**只交一件事时：交真实 Boss 闭环。**

## 2. 现状基线（2026-12-20 14:40）

- 当前部署：**StageF 0.7.0 final** + Stage-A + BlueprintLoader。StageE 0.6.0 已卸载但发布保留回滚。StageF/Stage-A Verify 通过。
- StageF 已实机：两章 **26/26 原生 Zombie COMPLETED**；4 次三选一×首项伤害叠加 `1.0→1.2→1.45→1.80→2.10`；R7 撤离 `EXTRACTED`；Completed/Interrupted 后同实例重开。R5/R13 仍是 **3 只 Zombie 的 `BOSS-PROTOTYPE` 占位**，无真 Boss、无真实奖励/存档。
- **探针**：`RiftBossProbe 0.1.1`（已卸载）实机生成 `SW.Mob.Witch.Type3` → `BP_Witch_SoulStated_C_…`，出现原生 Boss 血条/中文名/毒伤召唤。但 HUD `HP/TARGETABLE/HOSTILE` 读数不可靠，**未证明可受伤/可击杀/奖励隔离/清理**。
- **资料/代码位置**（相对 `takeover/`）：主文档 `STAGE-G-HARDEST-HANDOFF.md`；StageF 验收 `STAGE-F-REPORT.md`；探针源码 `probes/RiftBossProbe/ModActor.cs`；Boss 候选 `research/stageF-mob-candidates.md`；切关 `research/stageF-scene-transition-options.md`；完整原方案副本 `handoff/original-plan-v1.1/`。
- **进程**：14:01:18 检测到外部启动的 `Dungeons.exe`/`Dungeons-WinGDK-Shipping`（不是前一位 AI 启动），至 14:36 仍在运行，**未触碰/未关闭**。要独占操作游戏先确认它是否属于用户/其他 AI；不要直接关闭别人的窗口。

## 3. 先从主文档读哪几节

1. 主文档 **§0**（任务/红线/第一小时）与 **§2–§3**（Boss 现状、读数缺陷、A0–A5 与安全门 S、存档隔离）；
2. **§5.1–§5.2**（环境/CUA 操作与 API 经验，能省几小时）；
3. 要做场景读 **§4.3**（原方案场景定义、B/C 路线、UE5.6 工具、C0–C2 门）；
4. **§8 Token预算**、**§9 遇困难先查资料/先例**；
5. 需要完整设计对照读 **附录 A**；原始全文副本 `handoff/original-plan-v1.1/`。

## 4. 首小时行动清单

1. **只读核对**：读主文档 §0–§3、§5.1–2、§8–§9；读 `RiftBossProbe/ModActor.cs:185-230,374-494`；看 `stageF-mob-candidates.md` 的 Top-3 与 §6。  
2. **环境/授权**：确认游戏进程归属、无其他 AI 占窗口；记录当前 `~mods` 与 Verify；不要覆盖 StageF。测试时只装 BlueprintLoader+StageA+新探针（避免与 StageF HUD 叠加）。
3. **仪表修复优先**：证据显示 `HealthOf` 用的 `USWAttributeSet + GetGameplayAttributeCurrentValue` 对 hero/boss 读 0/-1；`IsTargetable/IsHostileTowards` 又被 `if (hp>0)` 跳过。先改读法/记录：
   - 可借鉴 StageF HUD 已验证路径：`USWCoreGASUtil.TryGetAttributeSlow(asc,"Health",out attr)` + `asc.GetGameplayAttributeValue(attr,out found)`（`EndlessRiftStageF/ModActor.cs:1181-1197`），把 `asc` 实际类名/返回/found 打进 HUD/Toast；
   - target/hostile 移到 hp 门之外；
   - 不要 3.5s 自动结束观察就清理；分阶段、手动 Clear。
4. **基线复测**：先不击杀，确认 Soul Witch 仍稳定生成、HP/Targetable/Hostile 有可信读数、真实敌意/伤害可复核。
5. **再做 G2–G3**：真实玩家攻击、Boss HP 下降、Boss 攻击英雄；不要脚本伤害。
6. **击杀前先过安全门 S**：先解决测试存档可备份/恢复与只读状态对照；做不到就停在伤害阶段，别把不可逆击杀做进主测试档。
7. **场景 C0**：等 Boss 有读数/等重启时，用本机 UE5.6.1 做 1 个最小完整空间白盒（尽量先试 B 独立小 UWorld；C 同图 Arena 只是降级热身），测“控制→1 只 Zombie 生成/寻路→玩家真实击杀→清场无残留”。先别做 6 张。

## 5. Token 预算（粗估，含阅读/工具/推理/返工余量）

- 主文档约 111KB / 56.6k 字符，粗估 **28k–48k tokens**。完整 bundle 全读约 100k–200k+；**建议首轮读 50k–80k tokens**（主文档+StageF/候选要点+探针源码），其余 `rg` 按需查。  
- **只做 Boss G1–G5+S**：约 **350k–700k**（不顺时按 700k–1.2M 预留）。  
- **Boss + C0 一个最小空间证明**：约 **700k–1.5M**（推荐的第一次认真交付组合）。  
- 再加 C1（一更丰富短/中关+1 Boss 空间）约 **1.3M–2.2M**；再加 C2 的 **6+2 灰盒**场景池约 **1.8M–3M+**（不含精美术/完整经济）。  
- ≤200k：只选 A0 仪表或 C0 单房；不要同时开三条线。每 100k–200k token 检查里程碑，写报告摘要，连续 3 次同路径失败就停下查资料/改假设。  
- 实际按模型 tokenizer/截图/工具返回/返工波动，预算留 1.5–2× 余量。详见主文档 §8。

## 6. 必须记住的红线与经验

- **只离线测试英雄、单人**；窗口定向 CUA；**一次只一个 AI 驱动游戏**。不系统级注入、不脚本伤害、不改内存/清场、不写真实背包/任务/货币/永久存档（未批准/未隔离前）。
- 不把“编译过/代码存在/实机单次/多次”混写；“能生成≠能打”；“血条没了≠清干净”；“没看到掉落≠没写存档”；自动 Toast 判定要和 HUD/独立读数交叉验证。
- 游戏 **Mods/暂停不冻结**：点开始立刻 Esc×3，战斗/模态里不要回模型干等（会被打死/浪费整局）；用同一 CUA 程序连续打完直到安全模态/终局。更细的 HUD 坐标/灰带模态检测/自动挥砍/E 喝药见主文档 §5.1。
- **API 经验**：`RequestSpawnActorBP` 的 `Instigator=null` 才会正常敌对/受击；`OnPostConstruct` 里 `DeprecatedActorSetup`，`OnPostSpawn` ready；每只一 ticket 自绑定；清理只清自己 `ownedActors`（`DeprecatedActorTeardown→IsValid→K2_DestroyActor`）。GE 用 `Additive`（`MultiplyAdditive +0.2` 回读0.2不是1.2）。**ModMenu 不要用可变 static 传参**（StageE/F初版 R4/R6 卡面错组，已证实）。  
- **遇困难先查资料/先例（主文档 §9）**：① 本机 API dump `research/NeoRuneExtended/bindings/api/1.2.2.0.json.gz`/bindings/`decrypted-tools`；② 同项目 StageC–F 已实机路径；③ 旧版 1.1.2.0 ModLab/QoLSuite 的 BossRush/召唤物跟踪/传送先例（`research/ModLab-src`等，仅旁证、要重验）；④ §6 外部链接（mcfun/Fextralife/NeoRuneExtended/ModLab/官方社区等）；⑤ 先想最小判别实验，单一变量。不要重复已排除路线、不要盲重启。  
- **不重做**：MCD1 Tower 全网搜索（无官方完整源码；MCD-PE 是旧代第三方逆向，不能直接用于 MCD2）；不猜 `SW.Mob.Boss.*`（全量1.2.2.0 0命中）；不直接调 `OpenLevel`/Quest 写接口；不全量重扫 15GB 资源。

## 7. 交付

- 新探针/版本源码+发布（新目录，不覆盖旧版；build日志/三件套 SHA/Install/Verify/README）；原始证据 `evidence/stageG-*` 与 SHA256 索引；`takeover/STAGE-G-REPORT.md`：Go/No-Go 表、读数前后、时序、隔离备份/恢复、清理与多轮、场景 B0–B2/C0–C2 或 blocked、未测清单、回滚。  
- 全过才考虑独立 StageG 试验版；否则保留 StageF 0.7.0。详细模板/字段/停止条件见主文档 §7。

> **一句话方法**：先读后写，先量后杀，先备份后动手；小实验、慢一步、多留证；遇到失败先查读数、查本机 API、查同项目/旧版/公开先例，再设计最小判别实验。
