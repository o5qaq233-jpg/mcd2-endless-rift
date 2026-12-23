# StageF 原生 Boss / 精英 Mob Tag 候选（MCD2 1.2.2.0，只读研究）

- 写作时间：2026-12-20 01:54（Asia/Shanghai）；写入后可能还有并行的 Boss 探针新证据，以 lead 的 StageF 报告为准。
- 任务：task-5。唯一写入本文件；**没有启动/关闭游戏、没有部署、没有运行未知 EXE、没有改模组/资源/存档**。
- 版本锚点：API dump `api-8d4d8eed-b9a8a00.json.gz` 的 `gameVersion = "1.2.2.0"`、`exeStamp = "8d4d8eed-b9a8a00"`、`dumpedAt = 2026-12-19T12:58:47Z`；解密资源在 `C:\Game\Minecraft underground 2\dixiacheng2\ziyuanwenjian`，同级安装目录为 `Minecraft Dungeons II v1.2.2.0`。
- **版本鸿沟**：ModLab alpha.2 / QoLSuite 编译产物支持的版本是 **Steam build 25754144 / game 1.1.2.0**（`takeover/research/ModLab-alpha2-files/README.md:47-49`、`VALIDATION.md:3`、`ModLab-alpha2-payload/ModLab.manifest.json:2`），不是 1.2.2.0。它只能作为“跨版本强旁证”，不能当当前版本实机结论。

## 0. 给 lead 的结论（先看这里）

**首选 3 个（按建议实验顺序）：**

| 顺序 | Tag | 游戏内实体（Boss 证据等级） | 1.2.2.0 本地资源直接证据 | 为什么可能可生成 | 主要风险 |
|---|---|---|---|---|---|
| 1 | `SW.Mob.Witch.Type3` | **Soul Corrupted Witch / “Soul Witch”**；`DT_MobType3Definition.json#12`（Boss 表），HP 1200 / Poise 700 | `SW_Mob_Witch_Type3.uasset`（tag 位于资源头）；引用 `BP_Witch_SoulStated`、`ST_Witch`；`BP_Witch_SoulStated.uasset` 存在 | 与已验证 Zombie 同属 TypeSystem Tag；QoLSuite 把该 tag 与 “Soul Witch” 成对写在 Trial 的 3 个 Boss 列表；并行探针 0.1.0/0.1.1 已实机生成 `BP_Witch_SoulStated_C_...` 并出现 Boss 血条 | 毒云/软泥/洞穴蜘蛛召唤物；英雄易被击倒；血量读取路径未校准（见 §6） |
| 2 | `SW.Mob.SupremeEvoker` | **The Supreme Evoker**；`DT_MobType3Definition.json#11`，**直接 traits 含 `SW.Trait.Boss`**，HP 1000 / Poise 650 | `SW_Mob_SupremeEvoker.uasset`；引用 `Bosses/Illager_SupremeEvoker/BP_Illager_SupremeEvoker`、`BP_SupremeEvokerShield`、`ST_SupremeEvoker` | 同上；QoLSuite 的 3 Boss 池明确写 “Supreme Evoker”；类型表 `SW.Property.Spawnable` | 护盾、6 连发弹幕、传送、召唤大量 Illager/Vex；召唤物清理 |
| 3 | `SW.Mob.Monstrosity.RedStone` | **Redstone Monstrosity**；`DT_MobType3Definition.json#4`，CharacterReference = `BP_Monstrosity_RedStone_C` | `SW_Mob_Monstrosity_RedStone.uasset`；引用 `Bosses/Monstrosities/Redstone/BP_Monstrosity_RedStone`、`BP_RedStone_Cube`、`BP_RedStoneNode`、`ST_MonstrosityRedstone`；`BP_Monstrosity_RedStone.uasset` 61,641 bytes | 同上；QoLSuite 的 3 Boss 池明确写 “Redstone Monstrosity”；本地 `SW_ArenaWave_Monstrosity_RedStone` 是 Boss 波 | 体积/胶囊最大，320cm 近距离生成很可能碰撞/失败；召唤红石立方/节点；冲锋；场地要求最高；放最后测 |

**同名普通怪 / 精英（不是同等级 Boss，别混）：**

- `SW.Mob.Witch` = `DT_MobType2Definition.json#1`，**Witch（Type2 小 Boss/精英）**，HP 460 / Poise 300，`BP_Witch_C`。`SW.Mob.Witch.Type3` 才在上面的 Boss 表；它用 `BP_Witch_SoulStated_C`。
- `SW.Mob.Evoker` = `DT_MobType2Definition.json#4`，**Evoker（Type2 小 Boss/精英）**，HP 430 / Poise 275，`BP_Evoker_C`。`SW.Mob.SupremeEvoker` 才是 Boss。
- `SW.Mob.Warden` = `DT_MobType2Definition`（Deep Dark 的 Miniboss Types），不是 Type3 Boss。
- `SW.Mob.Witch.SoulStated` / `SW.Mob.Evoker.SoulStated` 是 Soul 化变体，不等于 `Witch.Type3` / `SupremeEvoker`。

**现在不要当首选：** `SW.Mob.Boss.Witch`、`SW.Mob.Boss.Evoker` 或任何 `SW.Mob.Boss.*`。对 1.2.2.0 全量 50,367 个 `.uasset/.umap` 的字面量扫描里 **`SW.Mob.Boss` 出现 0 次**；它只出现在 QoLSuite 1.1.2.0 的字符串里，是单独 FString `SW.Mob.Boss.`（很可能是运行时拼 `SW.Mob.Boss.` + 名字，用于程序化 Boss 变体），**没有被证明是已注册、可请求的 tag**。应留作二线假设（详见 §4）。

**一句话**：目前只有 `SW.Mob.Zombie` 有本轮之前的完整实机证据；`SW.Mob.Witch.Type3` 在并行 `RiftBossProbe` 0.1.0/0.1.1 中已经“生成成功 + 原生 Boss 血条 + 可见攻击效果 + 0.1.0 观察期英雄倒下”，是最有条件先定为主候选；`SW.Mob.SupremeEvoker`、`SW.Mob.Monstrosity.RedStone` 仍是“强静态证据 + 未实机”。在独立单只探针完成“生成→敌对→可受伤→可击杀→teardown/destroy→无残留→不崩”前，StageF 的 R5/R13 应继续保持 `BOSS-PROTOTYPE`（Zombie 占位），不要直接换 Boss。

---

## 1. 证据等级：什么算“存在”，什么才算“能用 RequestSpawnActorBP 生成”

| 等级 | 含义 | 本报告中的例子 | 能证明什么 / 不能证明什么 |
|---|---|---|---|
| **E1** | **1.2.2.0 本地资源直接证据**：`SW_Mob_*.uasset` 头部就是该 TypeTag，且内部引用具体角色 BP/StateTree | `SW_Mob_Witch_Type3.uasset` 首串 `SW.Mob.Witch.Type3SW_Mob_Witch_Type3`；引用 `BP_Witch_SoulStated` | 证明 1.2.2.0 资源里这个 TypeTag 真实存在、有角色资源映射；**不证明** `ActorSpawnSubsystem` 在当前运行时接受它 |
| **E2** | **1.2.2.0 数据表的外部镜像**（mcfun.cc Raw Data；n 抓取于 2026-12-20） | `DT_MobType3Definition.json#11/#12/#4`，`CharacterReference`、traits、HP/Poise | 证明它属于 MobType3（Boss 表）、对应哪个 BP、是否 `SW.Trait.Boss`；是外部快照，不是本机运行结果，页面未印游戏 build |
| **E3** | **1.1.2.0 的 ModLab/QoLSuite 编译产物**（跨版本旁证） | ModActor 含 `RequestSpawnActorBP`、`ActorSpawnSubsystem`、`SWTypeComponent.GetTypeTagFromActor`、`BossRushRules_BossTag`；`BossRushSpawnResponse` 是 `ActorSpawnResponseObjectDelegates` 子类；字符串含 3 个 Boss tag + 显示名 | 证明 1.1.2.0 的公开 Mod 把这类 tag 用在 Boss Rush/Trial 的生成流程里；**不能**证明 1.2.2.0 仍可生成，也未反编译到具体调用点那一行 |
| **E4** | **1.2.2.0 实机**：`RequestSpawnActorBP` 收到 `OnPostConstruct/OnPostSpawn`、`DeprecatedActorSetup` 返回、actor 出现 | 历史上只有 `SW.Mob.Zombie` 完整跑通；**并行 `RiftBossProbe` 截图**显示 `SW.Mob.Witch.Type3` 生成 `BP_Witch_SoulStated_C_...` + 原生 Boss 血条 + 攻击效果 + 0.1.0 英雄倒下 | 只有 E4 才算“能用 RequestSpawnActorBP 生成”。但“生成成功”仍不等于“可选中/敌对/可受伤/可击杀/可清理”；这些要分别取证 |

**判断要点：**

1. `RequestSpawnActorBP` 的参数是 `FGameplayTag`，不是类枚举；StageE 的 `GameUI.Tag(string)` 就是 `new FGameplayTag { TagName = name }`（`takeover/research/NeoRuneExtended/sdk/NeoRuneExtended.Sdk/src/GameUI.cs` 中 `Tag` 定义）。所以**不需要 C# 枚举常量存在**；真正的门槛是运行时 TypeSystem 能把这个 tag 解析到角色类并成功构造/Spawn。
2. 目前本地能看到的 1.2.2.0 实机成功只有 `SW.Mob.Zombie`（`takeover/probes/EndlessRiftStageC/D/E/F` 的 `MobTag = "SW.Mob.Zombie"`）。`RiftBossProbe` 是 01:46 后才出现的并行探针，**它的结果不是本报告产生的**，见 §6。
3. mcfun 的 `CharacterReference` 值（如 `/Game/.../BP_Witch_SoulStated_C`）和本地 1.2.2.0 资源里对应 BP 文件存在，二者互相印证了“tag → 角色类”的映射；但“RequestSpawnActorBP 能构造它”仍要靠 E4。

---

## 2. 首选 3 个的逐项证据

### 2.1 `SW.Mob.Witch.Type3` — Soul Corrupted Witch / “Soul Witch”

**身份 / Boss 判定**

- mcfun Raw Data：<https://mcfun.cc/minecraft-dungeons-2/database/mobs/witcht3-2560afaa64/data/>（另有 `?format=json`）。表 `DT_MobType3Definition.json#12`，row name `WitchT3`，显示名 **Soul Corrupted Witch**；`type_tag = SW.Mob.Witch.Type3`；Parent Tags：`SW.Mob.Witch` → `SW.Mob` → `SW`；Health 1200、Poise 700，位于 Boss 表（Type3）。
- 注意：mcfun 该行列出的直接 traits 是 `SW.Mob.Witch.SoulStated` + 4 个 StatusImmunity；**没有直接列 `SW.Property.Spawnable`**（其父 `SW.Mob.Witch` 有）。若 `ActorSpawnSubsystem` 的解析依赖 Spawnable trait，这点要实测确认；QoLSuite 的 Trial/BossRush 使用说明它可用。
- 它是 `SW.Mob.Witch` 的**子类型行**，不是同一个东西：`SW.Mob.Witch` 是 Type2 小 Boss（HP 460，`BP_Witch_C`）；`SW.Mob.Witch.Type3` 是 Type3 Boss（HP 1200，`BP_Witch_SoulStated_C`）。
- 并行实机截图里 Boss 血条标题是 **“灵魂腐化女巫”**（`takeover/evidence/20261220-stageF-bossprobe-soulwitch-observe.png`、`...observe-zoom.png`），与 mcfun “Soul Corrupted Witch” 一致。

**1.2.2.0 本地资源（E1）**

- 类型资产：`...\ziyuanwenjian\Dungeons\Content\Spicewood\GameplayLogic\SWTypeSystemPrimaryDataAsset\_Generated_\SW_Mob_Witch_Type3.uasset`（5,015 bytes；SHA256 前16位 `f2402e230f223e82`）。首个可打印串为 `SW.Mob.Witch.Type3SW_Mob_Witch_Type3`；随后是 `.../_Generated_/SW_Mob_Witch_Type3`。
- 该资产中的引用（ASCII 串去重）：`/Game/Spicewood/Art/Characters/Enemies/Witch/BP_Witch_SoulStated`、`/Game/Spicewood/Art/Characters/Enemies/Witch/BP_WitchPotionProj`、`BP_WitchPotionProj_Damage`、`/Game/Spicewood/Art/Characters/Enemies/Slime/SlimeSmall_Witch/BP_SlimeSmall_Witch`、`/Game/Spicewood/Art/Characters/Enemies/CaveSpider/BP_CaveSpider`、`/Game/Spicewood/GameplayLogic/StateTrees/ST_Witch`、`/Game/Spicewood/GameplayLogic/StateTrees/ST_CaveSpider`、`/SpicewoodUI/Spicewood/UI/EnemyBossHealthbar/BP_EnemyBossHealthbarComponent`。
- 对应角色 BP 存在：`...\Spicewood\Art\Characters\Enemies\Witch\BP_Witch_SoulStated.uasset`（32,614 bytes）。
- 全量扫描中 `SW.Mob.Witch.Type3` 这个字面量只在 1 个文件出现（它自己的类型资产）；`SW.Mob.Witch` 则出现 6 个文件（含 `SW_Mob_Witch`、`SW_Mob_Witch_SoulStated`、`SW_Mob_Witch_Type3`、`SW_Mob_WitchSlime*`、`ST_Witch`）。这符合“tag 在 TypeSystem 数据里驱动，而不是硬编码在普通 ArenaWave 资源里”的结构。

**QoLSuite 1.1.2.0 旁证（E3）**

- `takeover/research/modlab_strings.txt:4607-4612`：
  - `SW.Mob.Witch.Type3` ↔ `Soul Witch`
  - `SW.Mob.SupremeEvoker` ↔ `Supreme Evoker`
  - `SW.Mob.Monstrosity.RedStone` ↔ `Redstone Monstrosity`
- 同文件 `:3714-3719` 是 **Trial of Fury**：`... Defeat all 3 bosses to unlock Ascension ...`、`Find a wide, level room for your Trial.`、`TRIAL OF FURY / Prepare for three bosses`；`:3909` 是 Boss Rush 池：`Pool: Soul Witch, Supreme Evoker, Redstone Monstrosity. Each set of 3 uses every boss once...`；`:3910`：`Enter a Dungeon or Rift, clear a wide room, then press START. You have 12 s to prepare before each boss. ... Requires an offline game and a room outside the main boss arena.`
- 原始字节上下文（并行检查产物 `takeover/research/stageF-modlab-boss-tag-context.txt`，非本报告创建；本报告另行复核过）显示三组 tag 与显示名在 ModActor.uasset 中成对出现/被引用：`SW.Mob.Witch.Type3` 偏移约 1,195,465 与 1,265,377；`SW.Mob.SupremeEvoker` 约 1,195,564 与 1,265,469；`SW.Mob.Monstrosity.RedStone` 约 1,195,669 与 1,265,530。
- `ModActor.uasset` 名称表/函数名里出现 `BossRushRules_BossTag`、`BossRushRules_BossName`、`RequestBossRushActor`、`BossRushSpawned`、`BossRushSpawnFailed`、`BossRushEncounterReady`、`TrackBossRushSummons`、`CleanBossRushSummons`、`BossRushHasRoom`，以及 `SWTypeComponent.GetTypeTagFromActor`（`modlab_strings.txt:1078-1094` 与 `:3499` 的长名字串）；这比“只有 tag 字符串”强：说明 mod 把 Boss tag/名字映射和生成/召唤物清理串成了一套流程。

**并行实机快照（E4，来自别的任务；截至 01:53 的文件）**

- `takeover/evidence/20261220-stageF-bossprobe-soulwitch-observe.png` / `-zoom.png`：顶部出现原生 Boss 血条 **“灵魂腐化女巫”**；观察期内英雄倒下，画面显示 **“你倒下了”**、`世界将被重置.所有被击败的生物将会重生。`。同时左侧日志已有 `spawned BP_Witch_SoulStated_C_2147469945 - observe only`。
- `takeover/evidence/20261220-stageF-bossprobe011-soulwitch-a.png`、`...-b.png`：`RiftBossProbe 0.1.1` 触发后日志：`post-construct BP_Witch_SoulStated_C_2147469965` → `native setup returned` → `spawned ... - observe only`；顶部 Boss 血条 “灵魂腐化女巫”，场景有绿色毒云/粒子；`...-cleanup.png` 中 Boss 血条消失、Boss 不在场。
- **限制**：0.1.1 的 HUD 显示 `TARGETABLE: ? HOSTILE: ?`，`HERO HP: 0.0`（但画面左下英雄血条看起来并非空；`no-hero-damage-observed-3.5s` 不能当作“Boss 被动”的证据）；0.1.0 的 14 秒观察中英雄确实倒下。血量/敌对/可击杀的定量链仍需修探针后再测，详见 §6。

**风险**

- 毒云/软泥/洞穴蜘蛛是实际战斗的一部分：会污染测试场地、留下残留、并让英雄很快死亡（0.1.0 已见）。
- 需要确认清理是否清掉召唤物与场地效果；`RiftBossProbe` 只清理它请求的 `enemy` 本身（`CleanupTrackedTarget`），未跟踪召唤物。
- 该 tag 的直接 Spawnable 未列出（靠父类型继承），实测前读一次 `SWType` 或直接单只试最稳。

---

### 2.2 `SW.Mob.SupremeEvoker` — The Supreme Evoker

**身份 / Boss 判定**

- mcfun Raw Data：<https://mcfun.cc/minecraft-dungeons-2/database/mobs/supremeevoker-d71190bf07/data/>。表 `DT_MobType3Definition.json#11`，row name `Supreme Evoker`，显示名 **The Supreme Evoker**；`type_tag = SW.Mob.SupremeEvoker`；Traits 包含 `SW.Mob.Default.Type3`、**`SW.Trait.Boss`**、`SW.Property.Spawnable`、`SW.Highlight.NoSilhouette`；`CharacterReference = /Game/Spicewood/Art/Characters/Enemies/Bosses/Illager_SupremeEvoker/BP_Illager_SupremeEvoker.BP_Illager_SupremeEvoker_C`；Health 1000、Poise 650、MovementSpeed 380。
- 这是三个首选中 **traits 直接写明 `SW.Trait.Boss`** 的唯一一个（另两个同样在 Boss 表和 `Bosses/` 路径下，但 traits 未直接列 `SW.Trait.Boss`）。因此它作为“Boss 而非同名普通怪”的证据最硬。

**1.2.2.0 本地资源（E1）**

- 类型资产：`...\_Generated_\SW_Mob_SupremeEvoker.uasset`（3,682 bytes；SHA256 前16位 `155fe4476b4362df`）；首串 `SW.Mob.SupremeEvokerSW_Mob_SupremeEvoker`。
- 引用：`/Game/Spicewood/Art/Characters/Enemies/Bosses/Illager_SupremeEvoker/BP_Illager_SupremeEvoker`、`BP_SupremeEvokerShield`、`BP_SupremeEvokerProjectile`、`ST_SupremeEvoker`、`BP_Evoker_FangTrap`，并引用 `Bosses/Illager_SupremeEvoker/Animations/AM_SupremeEvoker_Spawn/Teleport/EnchantedProjectiles/Illager-Summon/Staggered` 等。
- 角色 BP 存在：`...\Bosses\Illager_SupremeEvoker\BP_Illager_SupremeEvoker.uasset`（14,202 bytes）。
- 全量扫描：`SW.Mob.SupremeEvoker` 只出现在 `ST_SupremeEvoker.uasset` 与 `SW_Mob_SupremeEvoker.uasset` 2 个文件。
- `BP_Illager_SupremeEvoker` 在本地只被 `SW_ArenaSetup_DeepDarkA2_CA10_BR_AS01`、`SW_ArenaSetup_DeepDarkA2_CA11_AS01`、`SW_ArenaWave_DeepDarkA2_CA11_AS01` 和 `SW_Mob_SupremeEvoker` 引用（即明显挂在 Boss/BR 遭遇，不出现在普通杂兵波）。

**QoLSuite / mcfun 旁证**

- `modlab_strings.txt:4609-4610` 的 `SW.Mob.SupremeEvoker` ↔ `Supreme Evoker` 与另外两个 Boss 成组；`:3909` 的 Boss 池也列出 `Supreme Evoker`。
- 1.2.2.0 本地全量扫描没有发现 `SW.Mob.SupremeEvoker` 在普通 `SW_ArenaWave_*` 的硬编码 tag（ArenaWave 用 BP/ST 引用而非 tag 字符串），不要拿“ArenaWave 无字面量”否定它。

**为什么可能可生成**

- 同 Zombie 的 TypeTag 通道：`RequestSpawnActorBP(TypeTag, ...)` → TypeSystem → CharacterReference；`SW.Property.Spawnable` 直接存在；QoLSuite 的 Boss 池把它与另外两个 Boss 并列。1.1.2.0 的 BossRush 代码用 `RequestSpawnActorBP` + `BossRushSpawnResponse`（`OnPostConstruct → DeprecatedActorSetup`），且用 `SWTypeComponent.GetTypeTagFromActor` 读回 tag，说明这条生成链与 tag 绑定是配套设计的。

**风险**

- 能力复杂：`GA_SpawnTypeSystemActors` 召唤 Pillager 1-2 / Vindicator 2-6 / RoyalGuard 0-2 / Enchanter 0-1（MaxPopulation 6）以及 Vex x4 + Pillager 1-2 + RoyalGuard 1-2 + Enchanter 1（MaxPopulation 12）；`GA_RangedAttackFromSocket` 6 发 EnchantedProjectiles、`GA_TeleportSequence`、`BP_SupremeEvokerShield`。测试时英雄可能很快被围殴/秒；召唤物残留风险高。
- 同 Witch.Type3 一样，需额外跟踪召唤物和护盾/弹幕残留。
- 目前（截至 01:53）没有它的 1.2.2.0 实机结果，仍是“强静态候选”。

---

### 2.3 `SW.Mob.Monstrosity.RedStone` — Redstone Monstrosity

**身份 / Boss 判定**

- mcfun Raw Data：<https://mcfun.cc/minecraft-dungeons-2/database/mobs/monstrosityredstone-e87e8342de/data/>。表 `DT_MobType3Definition.json#4`，row name `MonstrosityRedStone`，`type_tag = SW.Mob.Monstrosity.RedStone`；`CharacterReference = /Game/Spicewood/Art/Characters/Enemies/Bosses/Monstrosities/Redstone/BP_Monstrosity_RedStone.BP_Monstrosity_RedStone_C`；traits：`SW.Mob.Monstrosity`、`SW.Property.Spawnable`、`SW.StatusImmunity.Burning`、`SW.Highlight.NoSilhouette`；属性表列出了 Blast/Fire/Ice 抗性倍率（0.75 / 0.65 / 1.5），未在该 JSON 的 AttributeValues 中列 Health。
- 外部攻略（[Fextralife Bosses](https://minecraftdungeons2.wiki.fextralife.com/Bosses)）把它列为故事 Boss 之一；它在 mcfun 的 Boss 表中而非 Type2；本地 `BP_Monstrosity_RedStone` 位于 `Bosses\Monstrosities\Redstone\`。

**1.2.2.0 本地资源（E1）**

- 类型资产：`...\_Generated_\SW_Mob_Monstrosity_RedStone.uasset`（7,078 bytes；SHA256 前16位 `190da4ca651e37c4`）；首串 `SW.Mob.Monstrosity.RedStoneSW_Mob_Monstrosity_RedStone`。
- 引用：`.../Bosses/Monstrosities/Redstone/BP_Monstrosity_RedStone`、`BP_RedstoneProjectile`、`BP_RedstoneNodeProjectile`、`BP_RedStone_Cube`、`BP_RedStoneNode`、`ST_MonstrosityRedstone`、`BP_EnemyBossHealthbarComponent`、以及大量 `Bosses/Monstrosities/Redstone/Animation/AM_Monstrosity_Redstone_*`（Slam/Swipe/Charge/CoreProjectile/PillarSummon）和 `MobType03Name-MonstrosityRedstone`。
- 角色 BP 存在：`...\Bosses\Monstrosities\Redstone\BP_Monstrosity_RedStone.uasset`（61,641 bytes，三个首选中最大）。
- 全量扫描：`SW.Mob.Monstrosity.RedStone` 出现在 4 个文件：`ST_MonstrosityRedstone`、`ST_MonstrosityRedstone_Storm`、`SW_Mob_Monstrosity_RedStone`、`SW_Mob_Monstrosity_RedStone_Storm`。
- 本地对应 Boss 波：`SW_ArenaWave_Monstrosity_RedStone.uasset`（7,094 bytes）与 `SW_ArenaSetup_Monstrosity_Redstone.uasset`，引用同一个 `BP_Monstrosity_RedStone` 与 Boss 血条组件；`SW_ArenaWave_DeepDarkT1_Boss`、`SW_ArenaWave_MeadowA2_BossArena`、`SW_ArenaWave_MeadowA2_CA10_BR_B` 也引用它。`SW_Mob_Monstrosity_RedStone_Storm` 是 Storm 变体，不建议首测。

**QoLSuite / mcfun 旁证**

- `modlab_strings.txt:4611-4612` 的 `SW.Mob.Monstrosity.RedStone` ↔ `Redstone Monstrosity`；`:3909` 的 Boss 池明确列出。
- `RiftBossProbe` 已把它放在“测试 3”。

**为什么可能可生成**

- 同上：`SW.Property.Spawnable` 直接存在、CharacterReference 是普通 Boss BP、QoLSuite 3 Boss 池之一。但 1.2.2.0 目前没有实机证据。

**风险（三个中最高）**

- BP 61 KB、模型大、胶囊大：320 cm 的生成距离对 Monstrosity 很可能过近（生成即碰撞/卡住/秒杀英雄）；QoLSuite 自己要求 `BossRushHasRoom`、“clear a wide room”“room outside the main boss arena”。**建议把它放在最后测，并先用 600–900 cm 距离、在开阔平整场地。**
- 会召唤 Redstone Cube / Redstone Node、发射 Redstone Projectile、冲锋与砸地；需要清理召唤物/节点，且测试时间更长。
- 如果 `RequestSpawnActorBP` 返回 `OnFailedSpawn`/超时，不能断言 tag 不可用：可能只是位置/碰撞/空间不足，需要更换宽场地二次确认（但每次仍只发一个请求）。
- 本地存在 `.Storm` 变体与 `Monstrosity.Moss/Sculk/Copper`，不要误用成普通版。

---

## 3. 其他真 Boss 候选（二线，未实机；不做首选）

以下都在 1.2.2.0 本地 `_Generated_` 有 `SW_Mob_*` 类型资产，且类型资产引用 `Bosses/...` 的 BP 或 Boss 血条/StateTree；部分有 Boss 名命名的 ArenaWave。它们没有 QoLSuite 的显式 3 Boss 池/标签配对，优先级低于前三个；但若前三个有失败，可作后备。

| Tag | 本地类型资产 / 角色 BP（均在 1.2.2.0 解密树） | Boss 依据 | 备注 / 风险 |
|---|---|---|---|
| `SW.Mob.Maw` | `SW_Mob_Maw.uasset`（3,486 bytes；sha `5aee1d4f57e540c9`）→ `Bosses/Maw/BP_Maw`；`BP_Maw.uasset` 16,294 bytes；`ST_Maw` | mcfun：`DT_MobType3Definition.json#1`，页面名 “Twisted Warden”；本地 `SW_ArenaWave_DeepDarkT1_Anchors01_PortalTileMawFight1` | 有 Burrow / SonicBoom / Spin / Summon；Boss 战专有机制多，首次测试不确定性高 |
| `SW.Mob.SoulConstruct` | `SW_Mob_SoulConstruct.uasset` → `Bosses/Soul_Construct/BP_SoulConstruct`；BP 11,197 bytes；`ST_SoulConstruct` | mcfun：`DT_MobType3Definition.json#10`，页面名 “Monstrous Opus”；本地 `SW_ArenaWave_DeepDarkA2_SoulConstruct` | 有 EarthOutbreak/OrbStorm/SoulCannon 等 5+ 技能；机制复杂 |
| `SW.Mob.Shade` | `SW_Mob_Shade.uasset`（11,601 bytes）→ `Bosses/Shade/BP_Scavenger_Shade`；`ST_Shade`、`SW_Mob_Shade_Clone` | 本地 `SW_ArenaWave_Ravines_Boss`、`SW_ArenaWave_Ravines_CA09_ShadeBoss` 都是 Shade Boss 波 | 会召唤 Clone；clone 清理与残留风险 |
| `SW.Mob.FrostbiteDesertBoss` | `SW_Mob_FrostbiteDesertBoss.uasset`（13,211 bytes）→ `Bosses/FrostbiteDesert_Boss/BP_Frostbite_Desert_Boss`；BP 23,039 bytes | 本地 `SW_ArenaWave_FrostbiteBoss`（Boss 波）；音频 `MobType03Name-FrostbiteDesertBoss` | 召唤、电击地面、冰雷；区域 Boss |
| `SW.Mob.Monstrosity.Moss` / `.Sculk` / `.Copper` | 各自 `SW_Mob_Monstrosity_*.uasset` → `Bosses/Monstrosities/...` | 本地 `SW_ArenaWave_LushT1_Boss`（Moss）、`SW_ArenaWave_MeadowT1_Boss`（Sculk）；Boss 血条组件（Copper 的专属 Boss 波本报告未逐一核实） | 机制与 RedStone 类似；`_Storm` 变体存在，别混 |
| `SW.Mob.Monstrosity.RedStone.Storm` | `SW_Mob_Monstrosity_RedStone_Storm.uasset` 5,492 bytes；`ST_MonstrosityRedstone_Storm` | Storm 变体 | 只在二线/后续；首测用非 Storm 版 |
| `SW.Mob.WellspringMiniboss` | `SW_Mob_WellspringMiniboss.uasset`（2,921 bytes）→ `Art/Characters/Enemies/Wellspring_Miniboss/...` | 名字与 Type 资产存在；更像 MiniBoss（非 Type3 表确认） | 定位较低，不优先 |

> 备注：我扫描了 `_Generated_` 的 `SW_ArenaWave_*` / `SW_ArenaSetup_*`，**没有**在这些资源里发现字面量 `SW.Mob.*`（除了类型资产自身）。所以“Boss 波引用”只能作为 **BP/ST/Boss 血条 佐证**，不能当 tag 字面量证据；tag 的归属以 `SW_Mob_*` 类型资产和 mcfun 的 `DT_MobType*Definition` 为准。

---

## 4. `SW.Mob.Boss.*`：目前只能算假设，不要放首测

**观察到什么**

- `modlab_strings.txt:3686` 有 `SW.Mob.Boss.`；`:3802` 有 `SW.Mob.`；`:4284-4285` 有 `SW.Mob.Witch` / `SW.Mob.Evoker`。
- 原始 ModActor.uasset 中 `SW.Mob.Boss.` 是 **单独 NUL 结尾的 FString**（偏移约 221,091 与 327,412；`SW.Mob.` 在约 327,098；`Witch`/`Evoker` 在 787,275/787,328），没有与 `Witch` 直接连成 `SW.Mob.Boss.Witch`。
- 合理的猜测：QoLSuite 可能在运行时把 `SW.Mob.Boss.` 当前缀拼成程序化 Boss 变体 tag（对照 `CT_ProceduralBossSpawnChances.uasset` 的字符串：`...EvokerEvokerSoulStated...WardenWardenSoulStatedWitchWitchSoulStated`，说明游戏有“把 Witch/Evoker/Warden 等提升为程序化 Boss”的配置）；`SW.Mob.Witch` / `SW.Mob.Evoker` 用于 Expedition “extra miniboss”（`modlab_strings.txt:4284-4287` 附近有 `extra miniboss has arrived!`）。
- **但**：对 1.2.2.0 全部 50,367 个 `.uasset/.umap`（15.82 GB）做 ASCII/UTF-16LE 扫描，`SW.Mob.Boss` **0 个文件命中**；本地 mcfun 中能看到的是 `SW.Trait.Boss`（trait），不是 `SW.Mob.Boss.*` tag。因此 `SW.Mob.Boss.Witch` / `SW.Mob.Boss.Evoker` 是否已注册、`RequestSpawnActorBP` 是否接受，**没有证据**。

**处置**

- 不放进 Top-3；不要因为 QoLSuite 有 `SW.Mob.Boss.` 字符串就宣称存在 `SW.Mob.Boss.Witch`。
- 若以后想验证：先做只读 `SWTypeSystem` 查询（`AS_GetType` / `TypeHasType`）或单独的 `BossRushRules_BossTag` 对应测试；只有确认 tag 注册且有类型资源后，才做单只请求。不要把 `SW.Mob.Boss.*` 与已验证的 `SW.Mob.Witch.Type3` 混写。

---

## 5. “同名普通怪” vs Boss：完整对照与证据出处

| Tag | 类型表（mcfun） | 名称 / 角色 BP | HP / Poise（mcfun） | 结论 |
|---|---|---|---|---|
| `SW.Mob.Witch` | `DT_MobType2Definition.json#1` | Witch / `.../Enemies/Witch/BP_Witch_C`；本地 BP 15,999 bytes | 460 / 300 | **Type2 小 Boss/精英**，非 Type3 故事 Boss。QoLSuite 的 “extra miniboss” 用它 |
| `SW.Mob.Evoker` | `DT_MobType2Definition.json#4` | Evoker / `.../Illagers/Evoker/BP_Evoker_C`；本地 BP 8,863 bytes | 430 / 275 | **Type2 小 Boss/精英**；QoLSuite 的 “extra miniboss” 用它 |
| `SW.Mob.Warden` | `DT_MobType2Definition`（页面见 mcfun warden） | Warden / `Bosses/Warden/BP_Warden_C` | 未摘录 | **MiniBoss**（mcfun DeepDarkA1 页把它列在 Miniboss Types；音频 `MobType02Name-Warden`） |
| `SW.Mob.Witch.SoulStated` | MobSoulStated（`SW.Mob.Witch.SoulStated`） | Soul Corrupted Witch 的 Soul 变体（`BP_Witch_SoulStated`，与 Type3 共用角色 BP） | 未摘录 | 不是 `Witch.Type3` 的替代；Soul 状态变体 |
| `SW.Mob.Evoker.SoulStated` | MobSoulStated | Soul Corrupted Evoker | 未摘录 | 不是 `SupremeEvoker` |
| `SW.Mob.Witch.Type3` | `DT_MobType3Definition.json#12` | **Soul Corrupted Witch** / `BP_Witch_SoulStated_C` | 1200 / 700 | **Boss**；父 tag 是 `SW.Mob.Witch` |
| `SW.Mob.SupremeEvoker` | `DT_MobType3Definition.json#11` | **The Supreme Evoker** / `BP_Illager_SupremeEvoker_C`；`SW.Trait.Boss` | 1000 / 650 | **Boss** |
| `SW.Mob.Monstrosity.RedStone` | `DT_MobType3Definition.json#4` | **Redstone Monstrosity** / `BP_Monstrosity_RedStone_C` | 未摘录（仅抗性） | **Boss** |

**mcfun 来源（2026-12-20 抓取；外部镜像）：**

- Witch（base）：<https://mcfun.cc/minecraft-dungeons-2/database/mobs/witch-018144683b/data/>
- Evoker（base）：<https://mcfun.cc/minecraft-dungeons-2/database/mobs/evoker-67f0fd5cb1/data/>
- Soul Corrupted Witch：<https://mcfun.cc/minecraft-dungeons-2/database/mobs/witcht3-2560afaa64/data/>
- The Supreme Evoker：<https://mcfun.cc/minecraft-dungeons-2/database/mobs/supremeevoker-d71190bf07/data/>
- Redstone Monstrosity：<https://mcfun.cc/minecraft-dungeons-2/database/mobs/monstrosityredstone-e87e8342de/data/>
- Warden：<https://mcfun.cc/minecraft-dungeons-2/database/mobs/warden-fe29af46f1/data/>；DeepDarkA1 的 Miniboss Types：<https://mcfun.cc/minecraft-dungeons-2/database/locations/deepdarka1-5037ad978f/data/>
- Maw / SoulConstruct：<https://mcfun.cc/minecraft-dungeons-2/database/mobs/maw-bd30d413f1/data/>、<https://mcfun.cc/minecraft-dungeons-2/database/mobs/soulconstruct-2912e8b939/data/>
- WitchEncounter（在 Spawn Slot 2 使用 `SW.Mob.Witch.Type3`）：<https://mcfun.cc/minecraft-dungeons-2/database/definitions/witchencounter-31ab28a126/data/>

**注意**：不要把 mcfun 的 HP/Poise 当成我已实测的数值；它们是数据表快照。本地 1.2.2.0 的 `SW_Mob_*` 类型资产只包含 tag/资源引用，不含这些数值表（数值表在 `Core/DataTables/UFS/DT_MobType*Definition.json` 位置，但本地资源树没有该 JSON；请勿把外部数据当本地磁盘证据）。这些数值只用于“区分 Boss/精英”和预估测试风险。

**Quest 快照的局限（已核对）**

- `takeover/research/nextlevel/mcfun_snapshots/CA00.json`、`CA01.json` 只出现 `SW.Mob.Zombie`、`SW.Mob.Zombie.SoulStated`、`SW.Mob.Vindicator`、`SW.Mob.Pillager` 等普通怪 tag。
- `CA02_B_BR.json` 是 “Witch - Boss Replay”，含 `SW.Quest.BossReplay`、`arena_tag = SW.ArenaSetup.Forest.CA02.B.Arena.03`、“The Witch Fight (REPLAY)” 等，**但没有 `SW.Mob.*` tag**（`CA02_B_BR.json:6,97,128-131` 附近）。因此 Quest 快照不能回答“Witch Boss 用哪个 Mob tag”；只能证明该任务存在。不要拿 `CA02_B_BR` 推出 `SW.Mob.Witch` 或 `SW.Mob.Witch.Type3`。

---

## 6. 并行 `RiftBossProbe` 的实机快照（非本报告运行，必须读其限制）

> 说明：`takeover/probes/RiftBossProbe/` 与 `takeover/release/RiftBossProbe-0.1.0/0.1.1/`、`takeover/evidence/20261220-stageF-bossprobe*` 是 **并行任务/lead 在 01:46–01:51 产生**的；本报告只读取，没有修改或重新运行。它的按钮与 tag 选择（`RiftBossProbe/ModActor.cs:112-117,226-240`）恰好与本报告 Top-3 + 两个 Type2 对照一致。

**已能确认的（截至 01:53 的截图）**

1. `SW.Mob.Witch.Type3` 在 1.2.2.0 下经 `RequestSpawnActorBP` 生成成功：日志名 `BP_Witch_SoulStated_C_2147469945`（0.1.0）/`..._2147469965`（0.1.1）；`post-construct` → `native setup returned` → `spawned`。
2. 原生 Boss 血条出现，标题为 “灵魂腐化女巫”（`...bossprobe-soulwitch-observe-zoom.png` 和 `...bossprobe011-soulwitch-a/b.png` 顶部）；血条是当前游戏 UI 的 Boss 条，不是探针 HUD 自绘。
3. 0.1.0 的观察窗口内英雄倒下（`...bossprobe-soulwitch-observe.png` 显示 “你倒下了” 和 “世界将被重置…”），此时 Boss 血条仍在顶部；0.1.1 截图有绿色毒云/召唤物视觉，`...cleanup.png` 里 Boss 血条与 Boss 本体消失。
4. 0.1.1 结束时 `RESULT: no-hero-damage-observed-3.5s` 是探针判定，不是充分的反证：画面左下英雄血条并非空，而 HUD `HERO HP: 0.0`；探针的 `TARGETABLE/HOSTILE` 只在 `hp > 0f` 分支里计算（`RiftBossProbe/ModActor.cs:408-418,470-481`），HP 读数为 0/-1 时便保持 `?`。因此不要把它写成“Soul Witch 不敌对/不造成伤害”。

**尚不能确认的**

- 探针没有拿到可读的 Boss HP / 英雄 HP：`?`/`0.0` 与画面血条不一致；`IsTargetable()`/`IsHostileTowards()` 因 HP 分支没进入而未评估。
- 没有伤害/击杀链：看不出 Boss 血量下降/击杀/死亡事件（`RiftBossProbe` 只观察 3.5 秒且不攻击；0.1.0 是英雄被击倒，不是 Boss 被击杀）。
- 没检查召唤物（毒云、软泥、洞穴蜘蛛）是否随 `CleanupTrackedTarget` 一并清掉；0.1.1 的 `cleanup.png` 画面干净不等于所有 actor 都清干净。
- `SW.Mob.SupremeEvoker`、`SW.Mob.Monstrosity.RedStone`、`SW.Mob.Witch`、`SW.Mob.Evoker` 均无 01:53 前的实机截图/结果。

**给 lead 的探针修正建议（不改现有文件，只建议）**

1. **不要用 `hp > 0f` 作为 `IsTargetable/IsHostileTowards` 的前置条件**；即使 HP 读取失败，也先记录 `character != null`、`AbilitySystemComponent != null`、`USWCoreGASUtil.TryGetAttributeSlow` 是否找到 `Health`，再调用 `IsTargetable()`/`IsHostileTowards(hero)`。
2. 记录 `SWTypeComponent.GetTypeTagFromActor(actor, true)`，确认生成 actor 的 TypeTag 与请求 tag 一致（QoLSuite 也这么用，见 `modlab_strings.txt:3499` 的 `SWTypeComponentGetTypeTagFromActorboss`）。
3. 英雄 HP 改从已验证的 StageE 路径读取（`hero.AbilitySystemComponent` + `TryGetAttributeSlow` + `GetGameplayAttributeCurrentValue`，StageE 0.6.0 已实机回读成功），并同时记录 `WorldState` 和 `UIPlayerDied` 消息；如果 `HERO HP 0.0` 与底部血条不符，把该字段标为“不可用”而不是当作 0。
4. 生成距离从 320 cm 调到 **600–900 cm**（尤其 Redstone），并确认站在“宽、平、非主 Boss 房”的已清理房间；QoLSuite 会 `BossRushHasRoom`，并明确要求“room outside the main boss arena”。
5. 第二轮要验证“可受伤/可击杀”：允许英雄攻击或加一个受控伤害步骤；记录 Boss `Health` 下降、死亡事件/血条消失；只观察 3.5 秒不足以证明可击杀。
6. 记录召唤物（进入观察前/后各一次 `World.FindAll` 或对 `BaseCharacter`/`MobCharacter` 过滤 `SWTypeComponent.GetTypeTagFromActor` 含 `SW.Mob.*` 的 actor），cleanup 时清理并复查 2–5 秒；QoLSuite 有 `TrackBossRushSummons` / `CleanBossRushSummons`。

---

## 7. 推荐的 1–3 个首测实验与最小测试设计

### 7.1 推荐顺序（结论）

1. **`SW.Mob.Witch.Type3`**（Soul Witch）——已有 1.2.2.0 生成 + Boss 血条 + 0.1.0 英雄倒下 + cleanup 可见效果；先把探针的 HP/敌对/可击杀量测修好，再把它作为首选 Boss 探针对象。
2. **`SW.Mob.SupremeEvoker`**——Boss 证据最硬（`SW.Trait.Boss`），但能力多/召唤物多；在 Soul Witch 的探针能正确读出 HP/敌对/清理后，再单只测。
3. **`SW.Mob.Monstrosity.RedStone`**——池内第三个 Boss；模型/空间风险最高，最后测，必须最宽场地 + 最大距离。

**对照（不要当 Boss）**：`SW.Mob.Witch`、`SW.Mob.Evoker`（Type2 小 Boss/精英）。如果主候选失败，先跑 `SW.Mob.Evoker` 做“低风险可生成/敌对/可击杀”的对照，可判断探针/场景/清理链路是否正常，再回头测 Boss。

### 7.2 Step 0：只读类型系统预检（零生成风险，建议先做）

由 API dump 可用的只读接口（不调用任何 spawn）：

```csharp
// API dump 签名（/Script/SWCoreGameplay）：
// GameInstanceSWTypeSystem.GetSafe(WorldContext) -> SWTypeSystem
// SWTypeSystem.AS_GetType(TypeTag) -> SWType
// SWTypeSystem.TypeHasType(TypeTag, ToCheck) -> bool
// SWType 字段：TypeTag, Parents, ChildOnlyTraits, FinalizedTypeset, FinalizedFastTypeset, Containers, ReleaseToggle
var ts = UGameInstanceSWTypeSystem.GetSafe(this);
var tag = GameUI.Tag("SW.Mob.Witch.Type3");
var t = ts?.AS_GetType(tag);
// 记录 t.TypeTag、t.Parents、t.FinalizedTypeset（是否含 SW.Mob / SW.Property.Spawnable），
// 并对照 SW.Mob.Zombie（正例）与 SW.Mob.__NoSuchTag__（负例）的 TypeHasType(tag, SW.Mob)。
```

- 该预检只读、不改游戏/存档；能先回答“这个 tag 是否注册、层级是否正确、是否 Spawnable”。
- 若 `AS_GetType` 对不存在的 tag 也返回非空/不报错，则用 `TypeHasType(tag, SW.Mob)` 和 `Zombie` 正例对比；不要把空 struct 当成功。
- 注意：`AS_GetType`/`TypeHasType` 是 1.2.2.0 API dump 里存在的方法，**本报告未实机调用**；需在探针里确认调用安全（只读）。若不想加这一步，可直接跳到 Step 1，但 Step 0 成本低且能把“tag 不存在”与“生成失败”区分开。

### 7.3 Step 1：单只、单请求的 Boss 探针（最小可执行）

**前置条件**

- 仅离线测试英雄（不在主存档/在线/多人）；先备份/确认测试英雄可牺牲。
- 选一张可战斗的真实关卡，**清空一个宽而平整、远离主 Boss 房的房间**；不要在狭窄走廊、台阶、主 Boss 竞技场或靠近墙的位置测；Redstone 尤其需要大空间。
- 只装这个探针 + 当前已验证的加载器；不要同时挂 StageE/旧 F8 探针，避免多重生成/清理归因混乱。
- 使用 `RiftBossProbe` 同类的单按钮模式（一次只测一个 tag），**一次只生成 1 只**；不并发、不波次。

**核心流程（沿用已实机验证的原语，不引入新未知）**

1. 构造 `FGameplayTag tag = GameUI.Tag("SW.Mob.Witch.Type3")`（或候选）；`GameUI.Tag` 只是 `new FGameplayTag { TagName = name }`。
2. `var spawn = USubsystemBlueprintLibrary.GetWorldSubsystem(this, Unreal.ClassOf<UActorSpawnSubsystem>()) as UActorSpawnSubsystem;`
3. 只发一个请求：
   ```csharp
   spawn.RequestSpawnActorBP(tag, transform, EActorSpawnPriority.EPriority_Normal,
       this, null, ESpawnActorCollisionHandlingMethod.AlwaysSpawn, ticket, null);
   ```
   - **`Instigator = null`**（0.0.4 已证明传玩家会让 Zombie 只游走不敌对；这是已验证链的关键）。
   - `Owner = this`（模组自身）、独立 `ticket`（`UActorSpawnResponseObjectDelegates` 子类，绑定自己的 `OnPostConstruct/OnPostSpawn/OnFailedSpawn`）。
   - 生成点：玩家前方 **600–900 cm**（地面/前景开阔处），不要 320 cm；若第一次 `OnFailedSpawn`/超时，先换更宽位置再试，不要同位置连发。
4. `OnPostConstruct(actor)` → `USWGameplayUtil.DeprecatedActorSetup(actor, tag)`；记录 `GetObjectName(actor)`。
5. `OnPostSpawn(actor)`：记录 actor 名/类；尝试 `actor as ABaseCharacter`、`AbilitySystemComponent`、`SWTypeComponent.GetTypeTagFromActor(actor, true)`、`IsTargetable()`、`IsHostileTowards(hero)`；读 `Health`（`USWCoreGASUtil.TryGetAttributeSlow` + `GetGameplayAttributeCurrentValue`），并记录 `TryGetAttributeSlow` 是否命中、`HP` 是否 <=0。
6. 8 秒 `OnFailedSpawn`/超时判失败（与 RiftBossProbe 一致）；成功则进入观察：
   - 截图 Boss 血条/标题；记录英雄 HP、`SW.State.Life.Alive` 计数、`UIPlayerDied` 消息（沿用 StageE 0.1.0 的死亡信号）、Boss HP/位置/是否移动/是否攻击/召唤物出现。
   - 观察至少 3–6 秒；不要求一次就击杀，但必须能在后续“允许攻击”的版本里验证 Boss 可受伤→可击杀。
7. 结束/清理：
   - `DeprecatedActorTeardown(actor)` → 若 `IsValid(actor)` 再 `K2_DestroyActor()`；解绑 ticket、停监听；记录 cleanup issued。
   - 跟踪并清理 Boss 召唤物/场地效果（毒云、软泥、Vex、Illager、Cube、Node 等）；`RiftBossProbe` 目前只清 `enemy` 本身，需扩展观察名单。
   - 等 2–5 秒复查：Boss 血条消失、`IsValid(actor)` 为 false、召唤物消失、英雄可移动/可复活、无崩溃/无软锁；若英雄倒下，复活后确认无残留。
8. 失败/停止：`OnFailedSpawn` 或 8 秒超时 → 记录 `native-spawn-failed`/`timeout`，**不要同局重试同一 tag**；若崩溃/卡死/无法清理 → 立即停止，回退到未部署状态，并在报告里标“高风险/未通过”，不要重复实验直到原因明确。

**最小通过标准（建议逐条记录，不允许“看起来成功了”代替）**

| 门 | 证据 | 失败含义 |
|---|---|---|
| G1 生成 | `OnPostSpawn` 在 8 秒内；actor 类名符合预期（Witch.Type3 → `BP_Witch_SoulStated_C`；SupremeEvoker → `BP_Illager_SupremeEvoker_C`；RedStone → `BP_Monstrosity_RedStone_C`）；`GetTypeTagFromActor` 返回请求 tag | tag 不被运行时解析 / 资源缺失 / 生成失败 |
| G2 敌对 | `IsHostileTowards(hero)` 为 true（如果可读），或 `UIPlayerDied`/英雄 HP 下降/英雄倒下 / Boss 造成可复核的伤害 | 生成成功但可能是无 AI 的“展示模型” |
| G3 可受伤/可击杀 | 英雄攻击后 Boss `Health` 下降；最终 HP=0 或 Boss 血条消失/死亡事件 | 只能“生成/敌对”，不代表能作为可通关 Boss |
| G4 清理 | teardown/destroy 后 actor 失效；Boss 血条消失；召唤物/场地效果无残留；复活后不再受击；不崩溃 | 不可用于 StageF 替换 Zombie |
| G5 性能/稳定 | 至少连续 1 次完整流程无崩溃/软锁；最好再来一局/重进关卡重复 1 次 | 单次偶然成功不构成可集成 |

**判定口径**

- **能生成**：G1 通过。**可战斗的 Boss**：G1–G3 通过。**可集成到 StageF**：G1–G5 全过，且“Boss 击杀后”的奖励/结算只使用本模组逻辑（不碰原生奖励/任务进度/存档）。
- 在未过 G3/G4 前，StageF 的 R5/R13 继续保留 `BOSS-PROTOTYPE` / Zombie 占位；不要因为“生成了、画面有 Boss 血条”就对外写“真实 Boss 已接入”。

---

## 8. 反向证据、局限与未决问题

1. **没有本报告自己的实机 E4**；只读研究不能替代运行。并行 Soul Witch 截图是别人的运行证据，且 HP/敌对字段有读数异常（§6）。
2. **`SW.Mob.Boss.*` 不存在于 1.2.2.0 资源字面量**（0/50,367 文件）；不要误当已注册 tag。`CT_ProceduralBossSpawnChances` 只说明游戏有“程序化 Boss”概念，不能证明该命名空间或可用性。
3. **QoLSuite 是 1.1.2.0 的编译产物**；即使它在 1.1.2.0 的 Boss Rush 中确实可用，1.2.2.0 也可能改了 TypeSystem/角色蓝图/攻击逻辑。需用当前版本验证。
4. **mcfun 是外部镜像**；页面未印游戏 build，数据可能对应 1.2.x 而非精确 1.2.2.0。但本地 1.2.2.0 的 `SW_Mob_*` 类型资产、BP 文件、ArenaWave 资源与它给出的一致，足以支持 tag 身份与 Boss 归类；数值（HP/Poise）仍以实机为准。
5. **没有证明 Boss 的完整 AI/阶段/护盾/奖励**；本报告只给候选与最小探针设计。即使单只生成+敌对成功，也不等于“原生 Boss 战”或“原版奖励/任务/存活机制可用”。
6. **没有检查/修改游戏、模组、部署、存档**。扫描只读；未启动游戏进程；`RiftBossProbe` 的启动记录（`takeover/evidence/stageF-bossprobe*-launch.txt`）来自并行任务，不是本报告。
7. **没有反编译 QoLSuite 到调用点**；`BossRushRules_BossTag` 与 tag 字面量的精确映射（哪个函数在 `RequestSpawnActorBP` 前拼了什么）仍是旁证级；如 lead 需要“1.1.2.0 调用点级证据”，需要再对 QoLSuite 1.1.2.0 做反汇编/调试（本报告未做）。
8. **未确认** `SW.Mob.Witch.Type3` 的父类型 `SW.Property.Spawnable` 是否被 `ActorSpawnSubsystem` 继承用于解析；0.1.0/0.1.1 的生成成功基本回答了这一点（能生成），但请以运行时实际结果为准。

---

## 9. 复核方法 / 证据索引

**9.1 API dump 关键类型（`api-8d4d8eed-b9a8a00.json.gz`，1,438,764 bytes；`types` 18,438 个）**

- `/Script/SWCoreGameplay.ActorSpawnSubsystem`：`RequestSpawnActorBP(TypeTag: FGameplayTag, Transform, SpawnPriority: EActorSpawnPriority, Owner: Actor, Instigator: Pawn, CollisionHandlingOverride: ESpawnActorCollisionHandlingMethod, ResponseInterfaceObject: Object, IndividualActorConstructObject: Object)`；flags `0x4c20401`（BlueprintCallable）。`RequestSpawnActorClassBP` 为同类入口。
- `/Script/SWCoreGameplay.ActorSpawnResponseObjectDelegates`：`OnPreCreateActor`、`OnPostConstruct`、`OnPreSpawn`、`OnPostSpawn`、`OnFailedSpawn`。
- `/Script/SWCoreGameplay.SWGameplayUtil`：`DeprecatedActorSetup(Actor, TypeTag)`（flags `0x4422401`）、`DeprecatedActorTeardown(Actor)`（flags `0x4022401`）。
- `/Script/SWCoreGameplay.SWTypeComponent`：`GetTypeTagFromActor(Target, EvenIfStale) -> FGameplayTag`；`SWIdentifyAsTypeComponent.SetTypeTag/GetTypeTag`。
- `/Script/SWCoreGameplay.SWTypeSystem`：`AS_GetType(TypeTag) -> FSWType`、`TypeHasType(TypeTag, ToCheck) -> bool`、`GetSWTypeSystemFromUObject` / `GetSWTypeSystemFromActor`；`/Script/SWCoreGameplay.GameInstanceSWTypeSystem.GetSafe(WorldContext) -> SWTypeSystem`；`FSWType` 含 `TypeTag/Parents/ChildOnlyTraits/FinalizedTypeset/FinalizedFastTypeset/Containers/ReleaseToggle`。
- `/Script/SWCoreGameplay.MobTypeSpawnDefinition`（`MobType: FGameplayTag`）、`MinibossTypeSpawnDefinition`、`SpawnDefinitionRow.TypeTag`、`CombatSpawnDefinition` 等：证明 TypeTag 是生成配置的一等字段。
- 备注：API dump 没有 `SW.Mob.*` 字面量（`SW.Mob` 在 raw JSON 中 0 次）；API dump 只给出类型/函数，不给 GameplayTag 注册表。

**9.2 1.2.2.0 解密资源全量只读扫描**

- 扫描范围：`C:\Game\Minecraft underground 2\dixiacheng2\ziyuanwenjian` 下所有 `.uasset/.umap`，共 **50,367 个文件 / 15.82 GB**；对每个文件同时检查 ASCII 与 UTF-16LE 的 6 个字面量；耗时约 158 秒；只读、不写入资源树。
- 结果（命中文件数）：
  - `SW.Mob.Boss` → **0**。
  - `SW.Mob.Witch` → 6：`ST_Witch`、`SW_Mob_Witch`、`SW_Mob_WitchSlime`、`SW_Mob_WitchSlime_SoulStated`、`SW_Mob_Witch_SoulStated`、`SW_Mob_Witch_Type3`（后三个与 WitchSlime 含子串匹配；注意 `WitchSlime` 是独立 tag `SW.Mob.WitchSlime`）。
  - `SW.Mob.Evoker` → 3：`ST_Evoker`、`SW_Mob_Evoker`、`SW_Mob_Evoker_SoulStated`。
  - `SW.Mob.SupremeEvoker` → 2：`ST_SupremeEvoker`、`SW_Mob_SupremeEvoker`。
  - `SW.Mob.Monstrosity.RedStone` → 4：`ST_MonstrosityRedstone`、`ST_MonstrosityRedstone_Storm`、`SW_Mob_Monstrosity_RedStone`、`SW_Mob_Monstrosity_RedStone_Storm`。
  - `SW.Mob.Witch.Type3` → 1：`SW_Mob_Witch_Type3`。
- 另对 `_Generated_` 的 `SW_Arena*` / `SW_Area*Boss*` 等做过候选 tag 扫描：没有在 ArenaWave 资源里发现 `SW.Mob.*` 字面量（ArenaWave 用 `BP_*`/`ST_*`/Boss 血条引用）；不要因此误判 tag 不存在。
- 类型资产 SHA256 前16位 / 大小（便于复核）：
  - `SW_Mob_Witch_Type3.uasset` `f2402e230f223e82` / 5,015
  - `SW_Mob_SupremeEvoker.uasset` `155fe4476b4362df` / 3,682
  - `SW_Mob_Monstrosity_RedStone.uasset` `190da4ca651e37c4` / 7,078
  - `SW_Mob_Witch.uasset` `49242d2523314f63` / 4,007
  - `SW_Mob_Evoker.uasset` `d3ab92f5de4c38b2` / 3,647
  - `SW_Mob_Zombie.uasset` `6e377c9cc9069eae` / 6,365
  - `SW_Mob_Warden.uasset` `eeae37d315f4dae0` / 2,709
  - `SW_Mob_Maw.uasset` `5aee1d4f57e540c9` / 3,486
  - `CT_ProceduralBossSpawnChances.uasset` `05fd65856923be30` / 1,926
  - `ModLab.../QoLSuite/.../ModActor.uasset` `581e511c5fc9403f` / 1,268,967
  - `.../BossRushSpawnResponse.uasset` `2533e355c55d1e66` / 8,364
  - `.../ExpeditionSpawnResponse.uasset` `7b46a017f016575b` / 3,975
- 角色 BP：`BP_Witch.uasset` 15,999；`BP_Witch_SoulStated.uasset` 32,614；`BP_Evoker.uasset` 8,863；`BP_Illager_SupremeEvoker.uasset` 14,202；`BP_Monstrosity_RedStone.uasset` 61,641；`BP_Warden.uasset` 10,301；`BP_Maw.uasset` 16,294；`BP_Scavenger_Shade.uasset` 15,288；`BP_Frostbite_Desert_Boss.uasset` 23,039；`BP_SoulConstruct.uasset` 11,197（均在 `Dungeons\Content\Spicewood\Art\Characters\Enemies\...` 下）。

**9.3 ModLab alpha.2 / QoLSuite（1.1.2.0）**

- `takeover/research/ModLab-alpha2-unpacked/QoLSuite/Dungeons/Content/Mods/QoLSuite/`：`ModActor.uasset` 含 `RequestSpawnActorBP`、`ActorSpawnSubsystem`、`SWTypeComponent.GetTypeTagFromActor`、`BossRushRules_BossTag`、`BossRushRules_BossName`、`RequestBossRushActor`、`BossRushHasRoom`、`TrackBossRushSummons`、`CleanBossRushSummons`、`SW.Mob.*` 字符串。
- `BossRushSpawnResponse.uasset`：类继承头 `/Script/SWCoreGameplay.ActorSpawnResponseObjectDelegates`；含 `OnPostConstruct`、`OnPostSpawn`、`DeprecatedActorSetup`、`GetScaledCapsuleHalfHeight`、`GetScaledCapsuleRadius`、`[BossRush] Construct`、`[BossRush] Spawn rejected`。`ExpeditionSpawnResponse.uasset` 同类。
- `takeover/research/modlab_strings.txt` 关键行：3686-3688（`SW.Mob.Boss.`/`Witch`/`Evoker`）、3802（`SW.Mob.`）、4284-4287（`SW.Mob.Witch`/`SW.Mob.Evoker`/`extra miniboss`）、3714-3719（Trial of Fury / wide room）、3884-3887（Native boss ready / Confirmed native boss death）、3909-3910（Boss 池/宽房间/主 Boss 房外）、4602-4612（3 Trial 标签 + 显示名）。`:3499` 为 ModActor 名称/函数长串（含 `RequestBossRushActor`、`BossRushSpawned`、`BossRushSpawnFailed`、`BossRushEncounterReady`、`BossRushDied`、`TrackBossRushSummons`、`CleanBossRushSummons`、`SWTypeComponentGetTypeTagFromActor`、`BossRushRules_BossTag`/`BossRushRules_BossName`）。
- `takeover/research/stageF-modlab-boss-tag-context.txt`（并行产物）：上面 tag 的原始字节偏移与邻近数据；本报告用独立 Python 扫描复核过 `ModActor.uasset` 的 NUL 结尾/字符串成对出现与偏移（221091/327098/327412/787275/787328/1195465/1195564/1195669/1265377/1265469/1265530 附近）。
- 版本：`ModLab-alpha2-files/README.md:47-49`（Steam build 25754144 / game 1.1.2.0）；`VALIDATION.md:3` 同；`ModLab.manifest.json:2` `SteamBuild: 25754144`。

**9.4 Quest 快照**

- `takeover/research/nextlevel/mcfun_snapshots/CA00.json`、`CA01.json`：只有 `SW.Mob.Zombie`、`SW.Mob.Zombie.SoulStated`、`SW.Mob.Vindicator`、`SW.Mob.Pillager` 等普通怪。
- `takeover/research/nextlevel/mcfun_snapshots/CA02_B_BR.json`：Witch Boss Replay，`SW.Quest.BossReplay`、`SW.ArenaSetup.Forest.CA02.B.Arena.03`，**无 `SW.Mob.*` tag**。不能用来推断 Boss 的 Mob tag。

**9.5 并行实机证据（非本报告生成）**

- `takeover/probes/RiftBossProbe/ModActor.cs`（0.1.1 源；`ModSetting.EventButton` 112-117；tag 映射 226-240；单请求 345-372；观察/HP/敌对 460-524；清理 249-265）。
- `takeover/release/RiftBossProbe-0.1.0/`、`-0.1.1/`、`takeover/evidence/stageF-bossprobe-build.log`、`stageF-bossprobe-launch.txt`、`stageF-bossprobe011-build.log`、`stageF-bossprobe011-launch.txt`。
- 截图：`20261220-stageF-bossprobe-soulwitch-first-zoom.png`、`...-observe.png`、`...-observe-zoom.png`、`...-after-soulwitch.png`、`...-after-soulwitch-zoom.png`；`20261220-stageF-bossprobe011-soulwitch-a.png`、`...-a-zoom.png`、`...-b.png`、`...-b-zoom.png`、`...-cleanup.png`、`...-cleanup-zoom.png`。
- 以上为并行任务的运行证据；本报告只读引用，未重跑。其读数限制见 §6。

**9.6 外部镜像（2026-12-20 抓取）**

- 见 §5 的 mcfun 链接；均为 `?format=json` 原始结构 + 页面渲染内容。引用其 `table`、`row_index`、`type_tag`、`CharacterReference`、`Traits`、`AttributeValues`、`Parent Tags` 字段；页面未印游戏 build，按外部资料对待。

---

## 10. 一页速查（给实施者）

```
首选 1  SW.Mob.Witch.Type3            → 期望 BP_Witch_SoulStated_C；Boss 血条“灵魂腐化女巫”；已见生成/攻击/0.1.0 英雄倒下
首选 2  SW.Mob.SupremeEvoker           → 期望 BP_Illager_SupremeEvoker_C；SW.Trait.Boss；召唤/护盾/弹幕
首选 3  SW.Mob.Monstrosity.RedStone    → 期望 BP_Monstrosity_RedStone_C；最大模型，最后测、最宽场地、600–900cm
对照    SW.Mob.Witch / SW.Mob.Evoker   → Type2 小 Boss/精英，不是 Boss；用于验证链路
不要首测 SW.Mob.Boss.*                → 1.2.2.0 资源 0 命中，仅 QoLSuite 1.1.2.0 前缀字符串
不要混  SoulStated / Storm / WitchSlime / RedStoneCube / Warden → 非目标 Boss 本体
门      G1 生成 → G2 敌对 → G3 可受伤/可击杀 → G4 teardown/destroy+召唤物无残留 → G5 不崩/可复现
```

---

*本文件是 task-5 的唯一写入产物。若与并行探针/lead 的最新实机结果冲突，以 lead 的实机记录为准，并请把本文件的静态证据与运行结果分开引用。*
