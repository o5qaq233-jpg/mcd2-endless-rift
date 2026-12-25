# 0.4.7 · 原版掉落隔离、差异化敌群与第八房独立首领（离线验证与实机短测清单）

[0.4.4 脱敏时间线](001-session-044.md) · [0.4.5 边界复盘](045-arena.md) · [0.4.7 源码目录](../../../probes/RiftBossProbe-0.4.7/) · [单元测试](../../../tests/Auto047.ps1) · [八房集成测试](../../../tests/Auto047Integration.ps1)

> 本版本从 `0.4.6` 基线提交 `982feb1` 独立分叉为 `probes/RiftBossProbe-0.4.7/`，未改动 `0.4.6` 目录（后续合并 `367c976` 的 `0.4.6` 卡池/路线预览/围墙调整时可直接复用本目录三个独立模块 `RiftLootGuard.cs`、`RiftEnemyRoster.cs`、`RiftFinalBoss.cs`）。本报告仅记录离线编译、静态核查与模拟仿真结果；**未启动游戏、未操纵玩家输入、未读写真实存档**，`008`、`029`、`030` 均置为 `playtest`（待实机试玩）。

## 交付与离线验证总览

|工单|0.4.6 基线缺口|0.4.7 实现与离线验证|实机仍须验证|
|---|---|---|---|
|008|未针对裂隙怪拆除掉落组件或拦截死亡点拾取，缺少普通怪/首领/召唤物逐项审计|新增 `RiftLootGuard.cs`：仅对裂隙 `ABaseCharacter`（普通/首领/召唤物）拆除 `ULootDropComponent` 并 `ClearAbility(UGA_DropItem)`；房内三维边界盒仅拦绿宝石与装备（保留灵魂球、箭矢、食物、药水、TNT，绝不全图清物）；主世界对照怪与拾取物零干预；输出唯一 `RGLOT047_*` 审计绿宝石、新 UID、既定条目 `StackCount` 增量与读取/拦截缺口|真实引擎是否存在绕过 `ULootDropComponent`/`UGA_DropItem`/地面拾取物的原生 C++ 绿宝石直发或自动吸取；主世界对照怪掉落是否 100% 不受影响|
|029|0.4.6 `BuildWaveMobTags` 忽略普通/风险路线导致同房敌群一致；未在刷怪入口区分无效标签与原生失败；未按掩体 AABB 与玩家坐标防贴脸/重叠|新增 `RiftEnemyRoster.cs`：核对 1.2.2.0 `SW_Mob_*.uasset` 白名单；普通路线 3 套（`normal-skirmish`/`normal-illager`/`normal-ambush`）与风险路线 2 套（`risk-siege`/`risk-hazard`）全取自已核实 13 怪池且同房差异明显；`RiftWaveDirector` 实时拦截无效标签为 `invalid-tag` 并在 `invalid-mob-tag` 安全退回主世界；出生点强制距玩家 >=320cm、敌间距 >=180cm、离墙 >=180cm 且避开全部掩体 AABB|实机普通/风险双路线同房敌群观感与威胁区分度；真实碰撞胶囊与地形下是否零重叠、零贴脸、零卡墙/掩体|
|030|第八房缺少真实类/标签与技能释放核验、缺少召唤物与护盾/尖牙残留清理、缺少幂等单次结算与玩家宠物保护、超时未降级|新增 `RiftFinalBoss.cs`：锁定第八房目标 `SW.Mob.SupremeEvoker`（`BP_Illager_SupremeEvoker_C`），区别于第四房中段女巫；排除走位类 GAS 能力（`GA_Flank`/`GA_Roam` 等），要求真实目标且 `SkillCastCount>=1` 才计 `TargetBossPassed`；按标签与 `!IsHostileTowards` 显式保护玩家狼/铁傀儡宠物；生成失败或 8s 超时均可安全降级 `SW.Mob.Witch.Type3` 并锁定 `fb1_tpass0`、`boss-fallback`、`rift-run-complete-r8-fallback`；死亡幂等单次结算并清理敌对召唤物与护盾/弹幕/尖牙，复位 `EncounterActive`|实机 `SW.Mob.SupremeEvoker` 真实蓝图生成、AI 与可识别技能释放、护盾/召唤物死亡清理及单次结算，以及带宠物进第八房时不误伤宠物|

## 029 · 0.4.6 已配置怪物池与历史未见原因核查

基于 `003` 建立的 1.2.2.0 解包资产索引（`SWTypeSystemPrimaryDataAsset/_Generated_/SW_Mob_*.uasset`，共 239 项），复核 `0.4.6` 已配置的 13 个怪物标签与常见误猜标签：

|分类|标签清单|1.2.2.0 实证状态|历史未见/失败原因归类|
|---|---|---|---|
|0.4.6 常规与中段池（12 个）|`SW.Mob.Zombie`、`Skeleton`、`Spider`、`Pillager`、`Vindicator`、`Creeper`、`CaveSpider`、`Slime`、`SkeletonStray`、`Husk`、`Witch`、`Witch.Type3`|全部存在对应 `SW_Mob_*.uasset`（有效标签）|0.4.4 实机记录（`001-session-044.md`）中会话 B 止步 R3 超时、会话 C 在 R7 触发 120s 提前停机，导致玩家未见到 R5–R8 后续池；0.4.6 虽配齐 13 怪，但未按普通/风险路线区分编组|
|0.4.6 第八房目标首领（1 个）|`SW.Mob.SupremeEvoker`|存在 `SW_Mob_SupremeEvoker.uasset` 与 `BP_Illager_SupremeEvoker.uasset`（有效标签，实机生成与技能待 030 验证）|0.4.4 实机未推进至 R8，尚无实机运行记录|
|高危误猜标签（对照样本）|`SW.Mob.Necromancer`、`SW.Mob.Blaze`、`SW.Mob.Boss.*`|在 1.2.2.0 中均为 0 命中（`invalid-tag`）|0.4.7 `RiftWaveDirector` 在提交 `RequestSpawnActorBP` 前实时拦截，写入 `RGSP046_*_invalid-tag.png`，与原生运行时 `failed`/`timeout` 严格分流|

## 008 · 掉落隔离技术路径与诚实缺口说明

1. **单怪前置抑制（仅限裂隙 `ABaseCharacter`）**：`RiftLootGuard.SuppressMobDrops` 拆除 `UE.SpicewoodGAS.ULootDropComponent`（`TearDownComponent` + `Deactivate` + `K2_DestroyComponent`）并清理 ASC 上的 `UE.SpicewoodGAS.UGA_DropItem`（`ClearAbility`）；显式跳过投射物（避免误报缺口）与主世界怪物。
2. **房间三维范围死亡点拦截（严禁全图清物）**：`InterceptArenaDeathPointDrops` 仅在当前裂隙房 `roomCenter ± (halfW+450, halfD+450, Z±1200)` 内中和 `UWalkPickupComponent`（`PullInItem=false`、`CollisionDistance=0`、`ResetPickup()`、`Deactivate()`）并销毁绿宝石与装备拾取体，明确保留灵魂球（`SW.Item.Currency.Soul`）及战斗消耗品（箭矢/食物/药水/TNT），且跳过进房前快照的 `BaselineWorldActors`。
3. **唯一可追踪遥测与缺口暴露**：每波击杀、首领击杀、敌对召唤物与 Quarantine 延迟复检均输出唯一文件 `RGLOT047_<sess>_<run>_r<round>_w<wave>_q<seq>_<kind>_<tag>_c<comp>_a<ab>_drop<n>_em<delta>_it<delta>_stk<delta>_gap<gap>.png`。若未命中任何前置接口（`no-pre-drop-hook`）、属性或背包读取失败（`read-emeralds-failed` / `read-inventory-failed`）、绿宝石上涨（`emerald-leak`）、出现非授权新 UID（`item-leak`）或既有条目堆叠上涨（`stack-leak`），均直接标出缺口而绝不伪造 `gapnone`。
4. **已知能力边界（待实机确认）**：离线无法确认 MCD2 1.2.2.0 是否存在不经由 `ULootDropComponent`、`UGA_DropItem` 或地面拾取 Actor 的原生 C++ 直发绿宝石逻辑；若实机存在，上述 `RGLOT047_*` 的 `em>0` / `emerald-leak` 将第一时间暴露真实缺口。

## 离线验证实测记录（全部已通过）

1. **真实 `.NET 10 + NeoRuneExtended.Sdk 1.2.0` Release 构建**：
   - 命令：`dotnet build probes\RiftBossProbe-0.4.7\RiftBossProbe.csproj -c Release --nologo`（使用本机 `.NET 10` SDK，编译含完整 UE Blueprint 字节码检查）
   - 结果：**0 错误**（146 条既有基线可空性/未用字段警告，已实测通过 `NR0001` 数组非空检查及 `FInventoryEntry.StackCount`、`ABaseCharacter.IsHostileTowards`、`ULootDropComponent`、`UGA_DropItem`、`UWalkPickupComponent`、`USWTypeComponent` 真实签名验证）。
2. **0.4.6 基线回归**：
   - 命令：`powershell -ExecutionPolicy Bypass -File tests\Auto046.ps1`
   - 结果：`AUTO_046_OK`（原有 `0.4.6` 目录未修改，全量通过）。
3. **0.4.7 模块单元与边界测试**：
   - 命令：`powershell -ExecutionPolicy Bypass -File tests\Auto047.ps1`
   - 结果：`AUTO_047_UNIT_OK`（覆盖：008 普通/首领/召唤物/延迟四类唯一审计、投射物零误报、灵魂与箭矢/食物保留、绿宝石与装备拦截、主世界对照零干预、`StackCount` 增长与读取失败显式缺口；029 有效/无效标签分流、统一远程判定、普通≥2 与风险≥2 差异组合、零贴脸/零重叠/零卡墙掩体；030 走位 GAS 能力不计技能、0 技能不判通过、玩家狼/铁傀儡安全存活、目标 `SupremeEvoker` 与降级 `Witch.Type3` 严格分流、单次结算与 `EncounterActive` 复位）。
4. **0.4.7 八房端到端集成测试**：
   - 命令：`powershell -ExecutionPolicy Bypass -File tests\Auto047Integration.ps1`
   - 结果：`AUTO_047_INTEGRATION_OK`，完整验证 4 套端到端场景：
     - 场景 A：完整 8 房（普通 + 风险双路线），验证主世界对照怪与绿宝石零干预、裂隙碎片独立结算且绿宝石恒为 500、普通/首领/召唤物/延迟四类 `RGLOT047_*_gapnone`、普通≥2 与风险≥2 差异组合与 `RGROS047_*_ov0_fc0_wc0`、R8 `SupremeEvoker` 真技能 + 玩家狼/铁傀儡安全存活 + 护盾/Vex 清理 + 单次结算 `RGBOSS047_*_fb0_tpass1_*_settle1_*` + `EncounterActive` 复位。
     - 场景 B：R8 `SupremeEvoker` 原生生成失败 → 降级 `SW.Mob.Witch.Type3`，确认 `r8TargetBossPassed=false`、`bossKills=1`、`RGR046_*_r8_boss-fallback_*`、`endReason=rift-run-complete-r8-fallback`、`RGBOSS047_*_fb1_tpass0_*_settle1_*`。
     - 场景 C：R8 `SupremeEvoker` 8s 生成超时 → `ExpireWave` 自动降级 `SW.Mob.Witch.Type3` 且延长 `spawnCutoff` 顺利清房，确认 `RGSP046_*_retry-witch.png` 与 `RGBOSS047_*_fb1_tpass0_*`。
     - 场景 D：`invalid-mob-tag` 失败安全回退主世界，背包与绿宝石零污染。
5. **双轴代码复审（Standards + Spec）**：已执行并行双轴审查，并修复其检出的 12 项缺陷（含玩家狼/铁傀儡宠物误杀防护、R8 超时降级与窗口续期、走位技能误判、消费品误删、文件名覆盖、`StackCount`/读取失败缺口、`EncounterActive` 复位、`invalid-tag` 死代码与 `FailRound` 退场白名单、投射物误报缺口与临时目录 `try/finally` 清理）。

## 玩家二代实机最简短测清单（仅在测试角色执行）

> 前置前提：仅使用**独立测试角色**，部署 `probes/RiftBossProbe-0.4.7/` 构建产物前请先确认原存档安全备份；禁止在正式角色上测试。

1. **主世界对照（验证 008 零干预）**：
   - 进裂隙前先记下测试角色当前**绿宝石数量**与**背包物品数**，在主世界击杀 1 只普通怪，确认其仍正常掉落绿宝石/物品。
2. **进入裂隙并跑通 1 轮 8 房（同时验 008 + 029 + 030）**：
   - 按 `EnterRift` 入场选一套初始预设（建议含召唤物护符如“驯兽师”，顺带验证第 8 房玩家宠物安全）。
   - 推进 1–8 房时，至少选 2 次左侧普通门（如 R1/R2）和 2 次右侧风险门（如 R2→R3、R5→R6），肉眼观察：
     - **029**：同阶段普通门与风险门敌群构成是否明显不同（近战/远程/区域威胁搭配）；每波刷怪是否无重叠、无贴脸、无卡墙/卡掩体；清场后能否顺畅进选卡与下一房。
     - **008**：击杀普通怪、第 4 房中段首领及召唤物时，死亡点是否无绿宝石与原版装备残留/被吸入，战斗箭矢/食物/灵魂球仍正常可用，结算后裂隙碎片独立递增且主世界绿宝石与原背包零新增。
     - **030**：进入第 8 房观察是否刷出独立首领（非第 4 房女巫）、能否看到至少 1 次明确首领技能释放；击杀后召唤物与护盾/法阵是否清理干净、玩家宠物是否安然无恙、只结算一次并干净退回主世界。
3. **退回主世界复核（验证 008 收尾）**：
   - 离开裂隙回到主世界，确认绿宝石与原背包完全一致，再击杀 1 只主世界对照怪，确认原版掉落仍完全正常。
4. **回传脱敏遥测标记文件名（Saved 目录）**：
   - 收集并核对本轮生成的 `RGLOT047_*`（关注 `_em0_it0_stk0_gapnone` 或具体缺口词）、`RGROS047_*`（关注路线组合名与 `_inv0_ov0_fc0_wc0`）、`RGBOSS047_*`（关注 `_act*_fb0_tpass1_skills*_settle1_`）及 `RGSP046_*` 标记，据此决定 `008`、`029`、`030` 是否收口为 `done` 或针对实机缺口建单跟进。
