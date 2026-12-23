# 一代《Minecraft Dungeons》Tower 研究总表与「无限裂隙」架构

日期：2026-12-20（Asia/Shanghai）  
范围：用户给出的六个仓库 + 公开渠道补充检索；只研究机制、数据结构和可复现事实，不移植或再分发原游戏代码/资产。

> **最新实现更新（2026-12-20 02:22）**：本文件 §一–§九 的一代资料研究与 StageE 时点架构保留为研究/历史底稿；**当前已部署实现是 StageF 0.7.0「无限裂隙 · 两章远征原型」**，一局 26 只原生 Zombie 的继续通关、R7 撤离、同实例重开均已实机。StageF 的架构 delta、MCD2 原生 Boss 探针发现、切关研究和证据索引见本文件新增的 **§十** 与 `STAGE-F-REPORT.md`。§七的 `RiftChoiceMenu/StageERunHud` 图是 StageE 历史架构，不是当前菜单实现（StageF 改为 5 个独立 `ModMenu` 类，修了卡面 static 不刷新 bug）。

## 一、先纠正上一轮的结论

上一轮把“没有找到可信的完整一代 Tower 源码工程”写成了过宽的“没有找到一代 Tower 源码”。**这次逐仓读文件后，用户指出的 MCD-PE 确实包含 Tower 新特性的还原材料**：`_re/systems/item/Restored_Tower.h`、Tower 存档的 Ghidra 反编译片段、塔相关键/命令/统计清单等。它们不是 README 空谈。

但需要同时校正三点：

1. 它仍不是**官方公开的、完整的、可编译运行的 Tower 源码**；是第三方用旧内部源码骨架 + 最终版二进制反编译做出的**部分还原**。其中不少字段与底稿冲突或没有底稿。
2. `Minecraft-Dungeons-Source` / `MCLCE-Archive` 确实是未获官方发布的专有源码快照/泄漏归档；实际版本（1.10.0.0 / 1.0.2.0）都**早于 1.12.0.0 Tower 上线**，全文检查无 The Tower 模式实现。不能把“找到代码快照”当“找到 Tower 官方源码”。
3. 真正包含 Tower 行为或配置线索的两类补充：
   - **代码派生证据**：MCD-PE 的最终版二进制还原/反编译片段；
   - **公开配置/存档样例**：1.15 时代 23 层服务端配置转写、1.17 时代 31 层存档内 `towerInfo`（见 §四）。它们都不是源码工程，也不是可复用授权资产。

## 二、六个仓库逐项核查

> 六个远端均在 2026-12-20 实际 `git ls-remote`；工作副本浅克隆在 `takeover/research/upstream/`。源码/数据审计报告见本文件末尾索引。表中的“提交”均为实际 `HEAD` 短哈希。

| 仓库 | 实际是什么 | 实际提交/日期 | Tower 文件内容 | 能否独立构建运行 | 许可/可用边界 |
|---|---|---|---|---|---|
| [MCD-PE](https://github.com/Minecraforever/MCD-PE) | 第三方逆向/源码还原仓库；README 自述以 1.8 内部源码为骨架 + Steam 最终版 UE 4.22/Win64 二进制还原，7 个系统 | `be646dcd` / 2026-08-03；1,083 个跟踪文件 | **有 Tower 专属证据**：`Restored_Tower.h`；`_re/systems/save/ghidra/decompiled_tower_*`、`key_tower*`、`key_playerIsTowerOwner.txt`；7 条塔命令；部分统计/商人键。详见 §三 | **不能直接构建运行**：没有完整可编译 UE 工程、引擎/UHT 生成文件；完整 Ghidra 工程/重建 EXE 只在 Releases。它也不是 MCD2 1.2.2.0 SDK 插件工程 | 仓库根有 Apache-2.0；**不自动覆盖** 1.8 源码镜像、反编译底稿、还原头文件等原游戏派生内容。可读作研究线索，不复制进产品/发布包 |
| [Minecraft Dungeons Tower Guides](https://github.com/infinite8looper/minecraft-dungeons-tower-guides) | 29 周社区塔攻略的 PDF/数据/脚本；数据来自 LordForce 社区表，图标/名称来自 Minecraft Wiki | `960e342c` / 2026-12-14 | **有真实可用数据**：`data/towers.json` 为 29 塔/795 层；是攻略推荐（选什么物品、附魔、Boss、升级），不是游戏生成的原始层表 | 非游戏工程；数据脚本/构建可在 Python 环境用（Windows 需两处日期格式兼容；临时副本修后 18/18 测试通过）。生成 PDF 不等于能运行游戏 | 仓库代码 MIT；攻略数据署名 LordForce，无独立数据许可；Wiki 名称/图标 CC BY-NC-SA 3.0；不要整表/图标搬进产品 |
| [Minecraft-Dungeons-Source](https://github.com/RatCatcherVr-dev/Minecraft-Dungeons-Source) | 个人账号上传的、文件内带 Mojang 版权的专有 UE 4.22 C++ 源码快照；不是官方仓库/开源发布 | `0a7ffbb` / 2026-06-15；9,319 文件，约 200.6 MiB | **无 Tower 模式**。全仓 tower 命中是敌人 `ChickenJockeyTower`/“The Tower”、地名 `SUNKEN_WATCHTOWER` 等。`Config/DefaultGame.ini` `ProjectVersion=1.10.0.0`，早于 1.12.0.0 | **不能直接构建**：缺 `Mojang/UE4` 私有 4.22 分支、生成工程、Content 资产、BuildTools、主机 SDK 等；且没有 Tower 可编译 | 根无 LICENSE/COPYING，有专有版权声明。归类为**未授权专有源码快照**；不采用、不编译、不再分发 |
| [MCLCE-Archive](https://github.com/M2noa/MCLCE-Archive) | 非官方多版本 MC 泄漏/存档合集；`dungeons-legends/` 内 `dungeons-source` 是极早 Dungeons 原型（UE 4.14，`ProjectName=Top Down Game Template`），README 自述 source leaks | `28044f77` / 2026-03-11；整仓103,930文件（blob:none未检出）；`dungeons-source` 2,670文件 | **无 Tower**：关键代码/文本/数据0命中；`dungeons-legends` 的50个 tower 路径是 Legends 建筑 NBT，与应用模式无关。源码版本标 `1.0.2.0` | **不能直接构建**：缺 UE 4.14、VS2015 及被忽略的 `Build/.../*.lib` 等 | 根无 LICENSE；仅“preservation/educational”自述，非开源授权。按泄漏代码处理，不读作实现来源、不交付 |
| [Dungeons-Level-Format](https://github.com/Dokucraft/Dungeons-Level-Format) | 社区对 Dungeons 关卡/地砖 JSON 格式的文档 + Python 示例；非官方、非游戏源码 | `9eb6502` / 2021-06-23；18文件 | **没有 Tower**，没有真实 Dungeons 关卡 JSON；`examples/level_template.dat` 是 Java 1.17 NBT 模板（提交信息里的 1.17 不是 Dungeons 1.17）；文档主要基于 1.2.1.0–1.8.0.0 | 非可构建工程；示例依赖修改版 anvil-parser、Pillow、PySimpleGUI 等，不等于可加载/生成游戏关卡 | 根无 LICENSE（仅个别脚本含 MIT 头）。本轮未把它接入 Tower 实现；只保留“关卡/地砖是 JSON 对象组，烘焙后可加载”的格式知识，未在 MCD2 验证 |
| [DungeonTools](https://github.com/ZingBallyhoo/DungeonTools) | 2020 年社区存档加解密 CLI/库/Server，README 指向 HellPie/DungeonTools | `36188518` / 2020-06-15；79文件 | **无 Tower**：全仓 tower 0 命中；`trialsCompleted` 是 Daily Trials，不是 Tower；早于 Tower 一年半 | **不能直接用现有环境构建/解密**：本机 `dotnet --list-sdks` 无 SDK，仓库 `global.json` 要 3.1.300；AES Key/IV 被作者刻意以 `.Keys.cs` 排除，只有全零占位；Server 依赖远程密钥 | AGPL-3.0。未使用其代码；无 Tower 字段，对当前增量无直接帮助 |

## 三、MCD-PE：Tower 具体文件、函数、字段，以及哪里不能相信

本地根：`takeover/research/upstream/MCD-PE/`。以下是**审计后**的结论，不照抄 `Restored_Tower.h` 自述。

### 3.1 真实函数锚点：务必按数据流，不按文件名

基址 `0x7FF694870000`（Steam 最终版一次静态镜像的 VA，不能用于 MCD2）。文件在 `_re/systems/save/ghidra/`。

| 地址 | 仓库文件名（字面） | 反编译数据流证明的实际职责 | 关联调用 |
|---|---|---|---|
| `0x7FF695661F00` | `decompiled_tower_json_read.txt` | **内存→JSON，写盘侧**：构造键值、写入进度 | 被 `FMissionState` 序列化 `0x7FF695661640` 以 `"towerInfo"` 键调用 |
| `0x7FF69565CB90` | `decompiled_tower_json_write.txt` | **JSON→内存，读盘侧**：从 JSON 取键赋字段 | 被 `FMissionState` 反序列化 `0x7FF69565AA30` 调用 |
| `0x7FF69565C9C0` | `decompiled_tower_info_keys.txt` | 读内层 `towerInfo` 的当前层/首领数/层类型数组 | `0x65CB90` → `0x65C9C0` |
| `0x7FF695615280` | `decompiled_tower_floor_type_1.txt` | 层列表→JSON，每项只写字符串键 `towerFloorType` | `0x661F00` → `0x615280` |
| `0x7FF69565C730` | `decompiled_tower_floor_type_2.txt` | `towerFloorType` 字符串→枚举，未知/读取失败回退 `4` | `0x65C9C0` → `0x65C730` |
| `0x7FF695661A80` / `0x7FF69565D790` | `key_playerIsTowerOwner.txt` 片段 | 单玩家对象内存→JSON / JSON→内存 | `towerPlayersData` 循环 |
| `0x7FF6956640A0` / `0x7FF69565DE70` | `decompiled_stats_json_read/write.txt` | 统计对象写/读，挂在全局存档 `trackedStats`，不是 `settings` | GlobalSave JSON |
| `0x7FF69563DC10` / `0x7FF695640DF0` 等 | `decompiled_character_json_write/read.txt` 等 | 角色读/写；证明角色顶层没有 `tower` 键，塔嵌在任务状态链 | 中间 helper 正文未在仓库，`missionStatesMap → FMissionState` 是强推断 |

`decompiled_tower_json_read.txt` 等是 Ghidra 片段，不是可运行源码。Ghidra 函数多为 `FUN_...`，表里用仓库已有的地址标签便于回查。

### 3.2 审计后的 Tower 存档/配置模型

**已由反编译确认的层级**（不是 `Restored_SaveFormat.md` 那份自相矛盾的顶层 JSON）：

```text
FMissionState（强推断位于角色存档 missionStatesMap 的某项）
└─ "towerInfo": {
   ├─ "towerPlayersData": [ {
   │     "playerId", "playerLocalId":int（可选）, "localSaveGUID"(可选),
   │     "playerItems":[item], "playerArrowsAmmount":int,
   │     "playerEnchantmentPointsGranted":int, "playerIsTowerOwner":bool,
   │     "playerLastFloorIndex":int,
   │     "playerSelectedFinalReward": 可选物品对象（不是 bool）,
   │     "playerMerchantInteractions": [string]（不是 int）
   │  } ],
   ├─ "towerInfo": {
   │     "towerInfoCurrentFloor": int,
   │     "towerInfoBossesKilled": int,
   │     "towerInfoFloors": [ { "towerFloorType": string }, ... ]
   │  },
   ├─ "towerConfig": { "<未解析int键，推断seed>": int, "floors": [配置层...] },
   ├─ "towerCurrentFloorWasCompleted": bool, "towerFinished": bool,
   ├─ "towerFinalRewards": [item], "towerOfferedFloorRewards": [reward],
   ├─ "towerId": string,
   ├─ "towerMobGroupConfig": { "mob-groups": ... }（按条件写出）
   └─ 只有读盘侧使用的 "towerItems"/"towerArrowsAmount"/"towerEnchantmentPointsGranted"
}
```

几个最有价值的已证实点：

- **静态 `towerConfig.floors` 与运行态 `towerInfoFloors` 分离**：计划表与每层实际类型/完成进度不是同一个数组。
- `towerConfig` 形状是 `{整数键, floors:[...]}`，`towerId` 是顶层键不是 config 内字段。
- `towerInfoFloors` 是数组不是整数；每项只写 `towerFloorType` 字符串，未知枚举容错。
- 共享塔进度（当前层/首领数/层列表/完成标志/奖励）与每玩家数据（物品/箭/附魔点/最后层等）分层。
- 统计在全局存档 `trackedStats`；`towerFloorsCompleted`、`towerGuardsKilled` 为整数，多个 `tower*Merchant/Tracking` 与装备风格类为布尔；`towerBiomesVisited` 是字符串数组。不能把 `Restored_TrackedStats.h` 的类型当权威。

### 3.3 有证据的功能入口名

`_re/systems/item/final_console_commands.txt` / `console_commands_delta.md` 实际列出 7 条塔命令字符串（**只证明命令名存在，未调用**）：

- `Dungeons.Level.StartTowerMission`
- `Dungeons.Player.ContinueTowerMission`
- `Dungeons.Player.ClearTowerLevelState`
- `Dungeons.Player.Tower.OpenAllTowerDoors`
- `Dungeons.Player.Tower.OpenNearestTowerDoor`
- `Dungeons.Tower.SetTowerUseLocalFiles`
- `Dungeons.Tower.SetTowerFloorDifficultyIncrease`

`Restored_Tower.h` 还把 `GetNextTowerFloorType`、`GetNumOfTowerFloors`、`UpdateTowerInfoOnFloorComplete`、`UTowerRewardSelectorComponent`、`GenerateTowerCompleteRewards`、`GiveTowerFloorRewardToPlayer`、三类 `ATower*Merchant` 等列为行为名，但它们**只在该还原头文件/README 出现**，当前 clone 无 Ghidra 正文；应写“还原作者声称/待补证”，不能当已确认函数流程或接口规范。其余未证实点详见 `research/mcd-pe-tower-audit.md` §4。

### 3.4 关键文件直达链接

- [Restored_Tower.h](https://github.com/Minecraforever/MCD-PE/blob/main/_re/systems/item/Restored_Tower.h)：二次还原的数据模型/术语列表，存在已审计的类型冲突与未证实类名。
- [decompiled_tower_json_read.txt](https://github.com/Minecraforever/MCD-PE/blob/main/_re/systems/save/ghidra/decompiled_tower_json_read.txt)（实际写盘侧）、[decompiled_tower_json_write.txt](https://github.com/Minecraforever/MCD-PE/blob/main/_re/systems/save/ghidra/decompiled_tower_json_write.txt)（实际读盘侧）。
- [decompiled_tower_info_keys.txt](https://github.com/Minecraforever/MCD-PE/blob/main/_re/systems/save/ghidra/decompiled_tower_info_keys.txt)、[decompiled_tower_floor_type_1.txt](https://github.com/Minecraforever/MCD-PE/blob/main/_re/systems/save/ghidra/decompiled_tower_floor_type_1.txt)、[decompiled_tower_floor_type_2.txt](https://github.com/Minecraforever/MCD-PE/blob/main/_re/systems/save/ghidra/decompiled_tower_floor_type_2.txt)。
- [decompiled_mission_state_read.txt](https://github.com/Minecraforever/MCD-PE/blob/main/_re/systems/save/ghidra/decompiled_mission_state_read.txt) / [decompiled_mission_state_keys.txt](https://github.com/Minecraforever/MCD-PE/blob/main/_re/systems/save/ghidra/decompiled_mission_state_keys.txt)：塔进度挂载。
- [console_commands_delta.md](https://github.com/Minecraforever/MCD-PE/blob/main/_re/systems/item/console_commands_delta.md)：7 条塔命令等。

## 四、公开补充：比 MCD-PE 更直接的配置/存档样例

完整证据与 URL 见 `research/public-tower-search.md` §4。

### D-02：1.15 时代的一次 `/dungeons/config/tower` 服务端配置转写

来源：中文 Minecraft Wiki `Dungeons:API` 的 2022-05-25 样例，经 Wayback 2023-02-05 快照与 `oldid=698030` 核对。它是 Wiki 对配置树的整理，不是原始 HTTP 抓包，不应直接作为官方数据文件再分发。

- 23 层（第0…22）、`seed=7`、`configType=MANUAL`。
- 每层字段见过：`tile`、`challenges[]`、`rewards[5]`、可选 `floorDifficultyIncrease`。
- 难度修正实际分布：-1×2、-2×8、-3×7、-4×1、-5×1；只说明这个样例字段可为负，**不能把数值借给 MCD2**。
- 奖励类别格共23×5=115：`any`112、`armor`3（该例几乎全 any）。
- 第0层 `twr_floor_entrance`，第8/14层无 challenges 且是 `twr_inhabitant_*`（商人层为高置信推断），第13/19/22层有 Boss 挑战，第22层是 `twr_floor_top`。
- 该 1.15 样例的配置层没有 `type` 字段，运行态类型可在存档中看到。

### D-03：1.17 时代一个真实玩家存档内的 `towerInfo`（只读公开样本）

来源：[MatthieuLepers/mcd-save-editor](https://github.com/MatthieuLepers/mcd-save-editor)，文件 `src/renderer/public/json/thetower/fauna-faire-11-05-2024.json`，提交 `66a3e697`（2024-05-11）。JSON 含玩家标识/物品，**不转载、不进发布包**。

- 31 层；`towerConfig.seed=45`；`towerId` 是 UUID v1，解码时间 2024-05-05。
- 运行态层类型：**Empty 1、Combat 24、Merchant 3、Boss 3**；Merchant 在10/18/24，Boss 在16/23/30（30是 `twr_floor_top`）。
- 配置层 `type` 全为空串；运行态类型在 `towerInfoFloors[].towerFloorType`。
- 155 个奖励格类别：`any`110、`melee`15、`armor`13、`ranged`10、`artefact`7。
- `towerMobGroupConfig.mob-groups` 157 组，组中见 `id`、`pick-types`、`types[]`（类型、权重、部分最大百分比）。
- 这三份公开材料补齐了 MCD-PE 的推断：未解析 int 键很可能是 `seed`；层类型至少含 `Empty/Combat/Merchant/Boss`；`floorDifficultyIncrease` 确实存在。它们属于一代不同版本/平台样例，**不是 MCD2 schema，也不是逐字节证明**。

### 其他公开线索的可用性

| 资源 | 核实结果 | 用途/限制 |
|---|---|---|
| 中文 Wiki `Dungeons:API` | 端点 `/dungeons/config/tower`、`/dungeons/config/tower/mobgroups`；本地副本 `thetower.configuration.json`/`thetower.json`；称到1.17共67个高塔赛段 | 字段/机制线索；Wiki CC BY-NC-SA，不整段复制 |
| [MoDevIO/mcd-tower](https://github.com/MoDevIO/mcd-tower) | 独立 Web 层表，AI 转写30布局；与D-02逐项对照至少发现一处楼层错误 | 只能旁证；无 LICENSE，不复制其代码/数据 |
| [jhatfiel/mcdTower](https://github.com/jhatfiel/mcdTower) | OCR 采集工具，不是游戏实现 | 采集方法旁证 |
| Nexus 234 `More Tower Guards` / Nexus 335 `The Boss Tower` | 前者只替换既有生成点的敌人、**不改楼层顺序/布局/生成**；后者只筛选 Boss 类敌人 | 只说明既有敌人生成可由 pak 修改的边界；未见源码/许可，未下载/解包 pak，不采用 |
| Archive 的1.17游戏/各种“完整工程”压缩包 | 盗版本体或泄漏物 | 不使用，不下载 |

## 五、一代 Tower 功能架构图（只画证据能支持的部分）

```mermaid
flowchart TB
    subgraph CFG["静态配置（当周计划）"]
        T["/dungeons/config/tower<br/>seed · configType · id/version · activeFrom/To"]
        F["floors[]<br/>tile · challenges[]? · rewards[5] · floorDifficultyIncrease?"]
        MG["/dungeons/config/tower/mobgroups<br/>mob-groups: types + weights + pick-types"]
        T --> F
    end

    subgraph RUN["运行态 towerInfo（公开存档/反编译所证）"]
        RF["towerInfoFloors[]<br/>towerFloorType: Empty/Combat/Merchant/Boss"]
        CUR["towerInfoCurrentFloor · towerInfoBossesKilled"]
        FLAGS["towerCurrentFloorWasCompleted · towerFinished"]
        OFFER["towerOfferedFloorRewards[]"]
        FINAL["towerFinalRewards[]"]
        PD["towerPlayersData[]<br/>playerId · owner · lastFloor · items · arrows · enchant points · selectedFinalReward"]
        RF --> CUR
        FLAGS --> CUR
    end

    F -. "每层 tile/challenges 的解释、Boss/商店流程" .-> RUN
    MG -. "挑战群→敌人/波次的实际生成算法未证实" .-> ENC["原生世界/敌人遭遇"]
    CH["挑战群/楼层类型"] -.->|"字段名与引用关系"| ENC
    REW["每层结算/三选一/商人升级/最终三选一<br/>公开机制资料；代码流程未闭环"] -.-> OFFER
    OFFER -.-> PD
    FINAL -.-> PD
```

图中实线是文件/反编译能核对的字段关系或强推断；带问号/点线的是公开机制资料或未证实实现，不能当接口。**已知边界**：楼层生成完整算法、Boss 行为、奖励选择 UI、商人具体升级规则、死亡/复活判定、多人同步、场景加载和存档写入流程，无法从这批公开代码片段完整还原。

## 六、12 个重点模块：已知事实 vs 本轮原型做到哪

| # | 关注模块 | 一代资料可支持的结论 | 「无限裂隙」StageE 0.6.0 现状 |
|---:|---|---|---|
| 1 | 模式启动、退出、状态管理 | 有不可在 MCD2 调用的塔命令名；`StartTowerMission`/`ContinueTowerMission` 名存在。核心状态字段有 `towerFinished`/当前层/完成旗帜，但没有反编译闭环的完整状态机 | **自有状态机已实机**：Mods按钮→R0→…→Completed；Completed 按钮拒绝；死亡→Interrupted。非原版入口 |
| 2 | 楼层生成、地图、轮换 | 服务端配置 `floors[]` 每层 tile/challenges；seed存在。攻略数据的29周轮换是社区公式 `(date−2023-05-29)//7 % 29`，**不是游戏源码** | 没有换图/程序生成；6行原创层逻辑表写死在源码；不声称轮换 |
| 3 | 怪物生成、波次、Boss | mob-groups 的类型/权重/组名公开样例、Boss 与 Top 地块有强线索；实际生成算法/Boss AI不通 | 只用 `SW.Mob.Zombie`：R1=2、R3=3、R5=3；R5 是3只压力占位，不是Boss。真实同tick多请求/回调与逐只击杀已实机 |
| 4 | 难度与数值成长 | `floorDifficultyIncrease` 真实字段存在；1.15样例有 -1…-5；公式与对哪些数值生效不详 | 没有数值难度曲线；靠2→3→3敌人数量推进与可选择伤害/护甲/移速等临时属性作为原型成长 |
| 5 | 通关后装备/附魔选择 | 公开攻略确有每层装备/附魔推荐；D-02/D-03 有5格奖励类别槽；实际规则流程未证 | **不是装备/附魔系统**；仅两次三选一真实临时属性祝福，无物品/库存/永久解锁 |
| 6 | 武器、护甲、神器、附魔 | 属于原游戏闭源内容；初始源码快照早于 Tower，不能补；未获得合法授权的纯数据可安全接入 | 不碰真实装备/附魔；只读英雄的 `ArmorMultiplier` 等 GAS 属性并施加临时 modifier |
| 7 | 商人/升级 | loc 键 `towermerchants_*` 与无challenges的 inhabitant 层支持“存在补给层”；黑匠/独特匠/镀金匠流程只部分名称，未闭环；公开攻略确认商人层无战斗/升级推荐 | R2/R4 是**原创补给卡三选一**，不是原版商人 NPC，不能镀金/升级真实装备 |
| 8 | 死亡、复活、失败 | 没有足够一代源码事实可声称复刻原版判定 | **已实机**：`GameChannels.UIPlayerDied`→Interrupted→停止新请求→关闭菜单→清本模组活动 GE→teardown/destroy本模组3只敌人→复活后无残留/回基线。Fail超时分支未触发 |
| 9 | 通关奖励结算 | `towerOfferedFloorRewards`/`towerFinalRewards` 字段存在；攻略描述最终三选一，但没拿到流程源码/真实数据；不能修改玩家库存 | 终局仅 HUD 展示6层/8只/选的祝福/击杀，**无物品/货币/永久奖励**；`VICTORY...NO item rewards` 已实机 |
| 10 | 进度保存/恢复 | 存档内同时有 `towerConfig`、`towerMobGroupConfig`、`towerId`、运行态层类型/奖励/玩家数据；说明配置快照与进度同存的设计模式 | 纯本局内存，不写游戏存档；无续局。配置快照分层只作为后续设计参考 |
| 11 | 单人/多人合作 | `towerPlayersData[]` 与 owner/每玩家物品/商人交互暗示按玩家分层；没有多人同步/结算源码 | 离线单人；无联机，不宣称多人 |
| 12 | UI、楼层切换、场景加载 | `Restored_Tower.h` 的奖励 UI 类/loc 未证实；没有可用的场景加载流程源码；关卡格式工具也不能直接加载MCD2 | 有真实 `ScreenWidget` HUD + 真实 `ModMenu` 三选一 UI，楼层切换是**同一真实场景内逻辑推进**，不是从磁盘加载6张地图 |

## 七、「无限裂隙」当前原型架构图（已实现并实机部分）

```mermaid
flowchart TB
    BTN["Mods 页「开始塔式远征」<br/>IModSettings.OnButtonPressed"] --> RUN["ModActor: armed（当前关卡内存）"]
    RUN --> PLAN["原创六行层表<br/>R0 Entry · R1 2敌 · R2 Supply · R3 3敌 · R4 Supply · R5 Boss-pressure 3敌"]
    PLAN --> ENTRY["Entry / Advance<br/>计时 1.5s"]
    PLAN --> COMBAT["Combat / Boss-pressure<br/>SpawnRequest → Fighting"]
    PLAN --> SUPPLY["Supply: Offering"]

    COMBAT --> TICKET["每只一张 RiftSpawnTicket<br/>OnPostConstruct→DeprecatedActorSetup<br/>OnPostSpawn→Ready<br/>回调绑定到自身 Floor/Slot"]
    TICKET --> Z["原生 SW.Mob.Zombie<br/>RequestSpawnActorBP, Instigator=null"]
    Z --> FIGHT["ReceiveTick 观察归属敌人<br/>真实左键攻击 + 键盘E药水"]
    FIGHT -->|"全部归属已击败"| ALLGONE{"最后 R5 ?"}
    ALLGONE -->|否| ENTRY
    ALLGONE -->|是| VICTORY["Completed<br/>ClearActiveBoons → 回读基线<br/>HUD VICTORY / 按钮锁定 / 不写奖励"]

    SUPPLY --> MENU["RiftChoiceMenu : ModMenu<br/>GameUI.Open(...InGameMenu...)<br/>3张UButton卡；F6/F7/F8备选"]
    MENU --> CHOOSE["ChooseOffered(index)<br/>OfferGroup 0/1, 每门一次"]
    CHOOSE --> GE["RiftBoonEffect / RiftBoonEffectTier2<br/>运行时空GE实例 + Additive modifier<br/>600s, 每类最多一个活动实例"]
    GE --> ATTR["英雄 ASC<br/>MeleeDamageMultiplier / MeleeAttackSpeed /
MovementSpeedMultiplier / ArmorMultiplier / PassiveHealingPercentage"]
    ATTR --> HUD["StageERunHud<br/>层号/类型/敌人计数/击杀/祝福/属性回读/HP"]
    CHOOSE --> ENTRY

    DIE["GameChannels.UIPlayerDied<br/>或 Alive tag / HP / WorldState / pawn缺失"] --> STOP["Interrupt / Fail<br/>停止后续请求"]
    STOP --> CLEAN["解绑tickets → CloseMenu → StopKeys<br/>ClearActiveBoons: RemoveActiveGameplayEffect + 按本模组类兜底<br/>CleanupOwnedActors: teardown→IsValid→K2_DestroyActor"]
    CLEAN --> ENDHUD["HUD Interrupted / Failed<br/>再次点按钮被拒绝"]

    VICTORY -->|"再次点击"| REJECT["Toast: button ignored<br/>state=Completed, kills=8/8"]
```

### 相对 StageD 的实质增量

- StageD：固定5波 1/2/2/3/3、只有战斗/pause、无局内构筑。
- StageE：显式6层模板 + 2条战斗 + 2道补给 + 终结占位；真正三选一 modal + 两种独立 GE 类 + 可叠加的属性祝福 + 战后/死亡清理 + 终局回归基线。仍为同一场景。
- **验证事实**：R2选FURY→`DMG 1.0→1.2`；R4选FURY-II→`1.2→1.45`；终局回基线；另局FLEET→`MOVE 1.2`→死亡后`MOVE 1.0`并清3只敌人。详细时间线/截图在 `STAGE-E-REPORT.md`。

## 八、建议的下一步（按证据价值排序）

1. 用 MCD2 自有数据做真实 Boss/精英 tag 发现与小探针（不借用 MCD1 名称/数值）；通过后再替换 R5 占位。
2. 若要做“真实物品/附魔/商人”，先设计独立回滚事务并在离线测试存档验证；当前不能直接写库存/永久进度。
3. 把静态层表和运行态进度在场外研究配置中版本化（自有 JSON/seed），不碰游戏存档；可以按模式/种子复现波次。
4. 补长程清理专项：OnDisabled、换关/退出、超时 Fail、600s自动到期、mod禁用；目前只有死亡与胜利清理实机。
5. 增加研究覆盖：继续找 MCD2 自己的 Tower 相关公开资料，而不是反复搜一代源码；一代的结论已经足够支持“无官方开源完整 Tower 源码，有逆向派生证据与少量真实配置样例”。

## 九、证据与限制总索引

| 文档 | 内容 |
|---|---|
| `STAGE-E-REPORT.md` | 本轮实现、编译、实际通关/死亡/拒绝证据、未测边界 |
| `research/mcd-pe-tower-audit.md` | MCD-PE 逐行证据分级、17处头文件冲突、可借鉴结构模式、许可边界 |
| `research/tower-guides-audit.md` + `research/derived/tower-guides-stats.json` | 29塔795层逐项验证、结构统计、轮换测试、live表guard行漂移、原创层表建议 |
| `research/other-repos-audit.md` | MCLCE、Minecraft-Dungeons-Source、Dungeons-Level-Format、DungeonTools 逐仓结论与命令 |
| `research/public-tower-search.md` | 官方是否开源、D-02/D-03样例、更多网络候选、Nexus边界、URL与抓取方式 |
| `research/upstream/` | 六仓本地只读副本（其中两个源码快照未构建、未运行；研究内容为其文件事实，不进入产品） |
| `release/EndlessRiftStageF-0.7.0/` + `STAGE-F-REPORT.md` | **当前发布**：两章/26只/4三选一/多波/撤离/重开，最终实机验收、证据索引、未测矩阵 |
| `release/EndlessRiftStageE-0.6.0/` | 上一发布、安装器、哈希；StageD 0.5.1 保留回滚 |

## 十、StageF 0.7.0 实现、MCD2 Boss 线索与下一步（2026-12-20 02:22 追加）

### 10.1 当前实现状态（最终版已实机）

- 当前部署 BlueprintLoader + Stage-A + `EndlessRiftStageF 0.7.0`；源码 `probes/EndlessRiftStageF/`，发布 `release/EndlessRiftStageF-0.7.0/`，主报告 **`STAGE-F-REPORT.md`**。StageE 0.6.0 已卸载但发布保留回滚；StageD 0.5.1 更早回滚。
- 14 行原创层表（含 R0/R8 启封）：**26 只原生 Zombie、10 编号层、11 波、4 次三选一、2 次首领压力占位、1 次继续/撤离决策**。实际数量：R1 2、R3 3、R5 3、R9 两波×2=4、R11 两波×2=4、R12 两波×2=4、R13 两波×3=6；8+18=26。
- 状态：`Waiting→Spawning→Combat→Advance→Offering→(...Completed/Extracted/Failed/Interrupted)`；`FloorWaves/waveIndex/advanceToNextWave` 处理多波；R5 清完写内存 `sealedBosses=1,sealedMarks=5`；R7 Continue→R8/R9；Extract→Extracted；R13 两波全清→Completed `2/15`。没有真实奖励/存档写入；HUD/Toast 明示 memory only。
- 祝福：4 个独立 `UGameplayEffect` 子类（`RiftBoonEffect/Tier2/Boss/Tier3`），4 门 ×3=12 个定义，`Additive`、600s、运行时 `MakeSpecHandle/SetDuration/BP_ApplyGameplayEffectSpecToSelf`，保存 handle 精确清除 + 来源类兜底。**实机一局四门均选首项**：`MeleeDamageMultiplier 1.0→1.2→1.45→1.80→2.10`；Completed 显示 `(cleared)`、`DMG1.0`，Extracted 显示 `(cleared)`、`DMG1.0/MOVE1.0`。其余 8 个未选、600s到期、Fail/timeout、F6–F8/Esc 后选择未测。`MOVE 0.0` 在通关抓图里是瞬态读值（本局未选移速；撤离读回1.0），未隔离根因，不宣称六属性全部验证。
- 菜单：5 个独立类 `RiftGateZeroMenu / RiftGateOneMenu / RiftBossRewardMenu / RiftGateThreeMenu / RiftDecisionMenu : ModMenu`，各自硬编码标题/卡面/数值，无 static 输入。**StageE 遗留 + StageF 初版的单菜单 static `PendingGroup/PendingMode` 不刷新**：R4/R6 曾显示第一组「余烬」文案，但点击首项仍按楼层 gate 正确施加 FURY-II +.25 / RIFT-FURY +.35（Toast/HUD 为准）。final 已修复并用 `STAGE-F070-MENU-EVIDENCE-BOARD.png` 实机确认；`STAGE-E-REPORT.md` 顶部有更正。
- 同实例重开 `ResetForNewRun`：仅终态且英雄存活，清旧 tickets/菜单/键/监听/GE/归属/计数/收据后回 Waiting；最终版 Completed 后重开并走撤离实测；Interrupted 后重开在修 UI 前同逻辑构建实测；活动态重复点击继承 StageE（final StageF 未单独复测）。
- 最终版验收：`STAGE-F070-ACCEPTANCE-BOARD.png` 展示 `COMPLETED`（26/26, bosses2/2, sealed2/15, time5:24）与 `EXTRACTED`（8/26, bosses1/2, +5 marks, time0:30）；`STAGE-F070-HUD-PROGRESSION-BOARD.png` 展示四次叠加读回；`STAGE-F070-COMPLETION-MILESTONES.png` 展示 17/26→23/26→26/26。最终编译0 errors/72 warnings，解包19资源。

### 10.2 MCD2 原生 Boss 探针（实机生成成功，未接入默认）

- 独立 `RiftBossProbe 0.1.1`（已卸载）用已验证的 `RequestSpawnActorBP` 路径请求 **`SW.Mob.Witch.Type3`**，实机生成 `BP_Witch_SoulStated_C_…`，出现原生 Boss 血条/中文名「灵魂腐化女巫」与毒伤/召唤视觉。截图 `evidence/20261220-stageF-bossprobe011-soulwitch-*.png`。0.1.0 还记录过“你倒下了”。
- 探针 HUD `TARGETABLE/HOSTILE ?`、`HERO HP0.0` 与画面不一致；`HealthOf` 没可靠读到属性集；自动 `no-hero-damage-observed-3.5s` 不可当证据。**未证 Boss 可被击杀、掉落/奖励、任务进度、召唤物清理或库存隔离**。StageF R5/R13 仍 `BOSS-PROTOTYPE`=3只Zombie；不要把生成成功当“真Boss接入”。
- 候选研究 `research/stageF-mob-candidates.md`（51KB）：`SW.Mob.Witch.Type3`（Soul Witch）为首选；`SW.Mob.SupremeEvoker`（直接有 `SW.Trait.Boss`）次选；`SW.Mob.Monstrosity.RedStone` 模型/空间风险最高；普通 `SW.Mob.Witch/SW.Mob.Evoker` 是 Type2，不是 Boss；`SW.Mob.Boss.*` 在1.2.2.0全量资源0命中，仅旧 ModLab 的程序化前缀。下一步先修探针（读属性/TryGetAttributeSlow/目标性移出hp门/用已验证HP读法/宽场地远距/跟踪召唤物）并完成 G1–G5 与隔离再考虑替换占位。

### 10.3 切关与计划研究

- `research/stageF-scene-transition-options.md`：未找到安全一行调用的 MCD2 切关/重置接口；不要猜 `OpenLevel` 或调用 Quest 写接口。当前保持同一关卡场景；只读 `World.FindAll(ATeleportActor)` 仅是未来 StageG 线索，未使用。
- `research/stageF-plan-gap.md`：整理 F1/F2/F3，并读取原手稿目录 `EndlessRift-Handoff/plan/`。F1（两章继续/撤离、首领三选一、模拟收据、同实例重开）已实现实机；F2/F3（真实奖励/更多系统）未做。该报告层表里 R9–R13 都写2×3但总数26/第二章18自相矛盾；实现校正为 R9/R11/R12=2×2（4 each），R13=2×3（6），本文件 §10.1 与 `STAGE-F-REPORT.md` §1.1 为准。
- 一代 Tower 旧结论仍成立：没有官方完整可编译 Tower 源码；MCD-PE 是第三方逆向部分还原；旧C++快照（1.10.0.0、1.0.2.0）早于 Tower 且无 Tower；Tower Guides29塔/795层是社区攻略不是游戏配置。原研究见 §一–§九与 `research/*-audit.md`。

### 10.4 当前离正式“可玩”的差距（不要夸大）

StageF 是**单场景原创两章原型、演示级成闭环**：26只全是原生 Zombie；R5/R13 不是实 Boss；没有真实装备/祝福物品/金币/商人/永久存档；未选祝福与长程边界仍有未测；战斗自动演示常需数分钟，不是正式 P1/P2 切片。下一步价值排序：真实Boss探针 G1–G5/隔离 → 奖励与库存隔离 → 战斗手感/更多祝福/边界验证 → 安全切关/独立场景 → 经济/商店/永久成长。完整矩阵与逐图证据见 `STAGE-F-REPORT.md`。

**法律/授权口径**：Apache-2.0、MIT、AGPL-3.0 等仓库许可证仅说明该仓库作者可许可的部分；原游戏二进制、资产、存档数据、反编译文本、泄漏源码仍属原权利人。本报告及上游副本仅供内部技术研究，不应随产品发布包再分发；已进入 StageE/StageF 发布包的只有本模组原创代码、原创中文 UI、Native Zombie tag 与 SDK 生成物。
