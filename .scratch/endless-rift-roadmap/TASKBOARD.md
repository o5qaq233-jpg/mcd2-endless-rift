# 无尽裂隙 · 任务看板

[入口](README.md) · [依赖表](DEPENDENCIES.md) · [模型](MODEL-ROUTING.md) · [资料](KNOWLEDGE.md)

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/progress-dark.svg">
  <source media="(prefers-color-scheme: light)" srcset="assets/progress-light.svg">
  <img alt="无尽裂隙项目总进度条" src="assets/progress-light.svg" width="100%">
</picture>

共 64 张：已完成 10 张（15.6%），进行中 16 张（25.0%），未完成 38 张（59.4%）。当前可立即认领 4 张，等待前置 34 张。

## 状态总览

|状态分类|颜色标识|数量|占比|包含工单状态|
|---|---|---:|---:|---|
|已完成|![已完成](assets/badge-cat-done.svg)|10|15.6%|`done`|
|进行中|![进行中](assets/badge-cat-progress.svg)|16|25.0%|`in-progress`（开发中） / `playtest`（待试玩） / `review`（待复核）|
|未完成|![未完成](assets/badge-cat-todo.svg)|38|59.4%|`ready-for-agent`（可认领 / 等待前置） / `paused`（暂停）|

## 模块进展

|模块|进度条|已完成|进行中|未完成|总数|
|---|---|---:|---:|---:|---:|
|A · 游戏研究与知识库|![A · 游戏研究与知识库 进度](assets/mod-A.svg)|4|0|0|4|
|B · 角色隔离与稳定性|![B · 角色隔离与稳定性 进度](assets/mod-B.svg)|2|8|1|11|
|C · RiftLab 独立试玩|![C · RiftLab 独立试玩 进度](assets/mod-C.svg)|2|0|7|9|
|D · 战斗与寻路|![D · 战斗与寻路 进度](assets/mod-D.svg)|1|4|1|6|
|E · 构筑与装备|![E · 构筑与装备 进度](assets/mod-E.svg)|0|1|6|7|
|F · 探索与循环|![F · 探索与循环 进度](assets/mod-F.svg)|0|1|6|7|
|G · 手柄|![G · 手柄 进度](assets/mod-G.svg)|0|1|2|3|
|H · 地图生产|![H · 地图生产 进度](assets/mod-H.svg)|1|1|5|7|
|I · 视觉与结算|![I · 视觉与结算 进度](assets/mod-I.svg)|0|0|4|4|
|J · 验收与扩展|![J · 验收与扩展 进度](assets/mod-J.svg)|0|0|6|6|

## 可立即认领

|优先级|总数|当前可认领|
|---|---:|---|
|P0|16|—|
|P1|39|[017](issues/017-lab-room.md)|
|P2|8|[055](issues/055-rift-sky.md)、[057](issues/057-hud.md)、[064](issues/064-combat-feedback.md)|
|P3|1|—|

## 按平台派单

|平台|可立即认领|
|---|---|
|Antigravity|[017](issues/017-lab-room.md)、[055](issues/055-rift-sky.md)、[057](issues/057-hud.md)、[064](issues/064-combat-feedback.md)|
|Codex|—|
|Workbuddy · DeepSeek|—|

待玩家试玩　[006](issues/006-gear-restore.md)、[007](issues/007-emerald-balance.md)、[008](issues/008-loot-isolation.md)、[010](issues/010-progress-isolation.md)、[011](issues/011-return-world.md)、[012](issues/012-stone-walls.md)、[013](issues/013-enemy-bounds.md)、[014](issues/014-battle-timeout.md)、[025](issues/025-nav-trace.md)、[027](issues/027-cover.md)、[029](issues/029-enemy-roster.md)、[030](issues/030-final-boss.md)、[031](issues/031-card-engine.md)、[038](issues/038-branching.md)、[045](issues/045-pad-loadout.md)、[052](issues/052-map-scale.md)

## A · 游戏研究与知识库

|工单|优先级|模型|状态|验收|负责人|验证|未完成前置|
|---|---|---|---|---:|---|---|---|
|[001 重建 0.4.4 实机时间线](issues/001-live-telemetry.md)|P0|C2|![已完成](assets/badge-done.svg)|3/3|Codex|离线核查|—|
|[002 一代 Tower 机制核查](issues/002-tower-evidence.md)|P0|A1|![已完成](assets/badge-done.svg)|3/3|Antigravity|离线核查|—|
|[003 建立二代接口与资产索引](issues/003-game-index.md)|P0|A1|![已完成](assets/badge-done.svg)|3/3|Antigravity|离线核查|—|
|[004 按中文需求查两代知识库](issues/004-knowledge-search.md)|P0|D1|![已完成](assets/badge-done.svg)|3/3|Workbuddy · DeepSeek|离线核查|—|

## B · 角色隔离与稳定性

|工单|优先级|模型|状态|验收|负责人|验证|未完成前置|
|---|---|---|---|---:|---|---|---|
|[005 记录入场基线与退出差异](issues/005-character-baseline.md)|P0|C2|![已完成](assets/badge-done.svg)|3/3|Codex|离线核查|—|
|[006 恢复原装并清除临时物品](issues/006-gear-restore.md)|P0|C1|![进行中 · 待试玩](assets/badge-playtest.svg)|0/3|Codex|二代实机|—|
|[007 消除绿宝石净变化](issues/007-emerald-balance.md)|P0|C2|![进行中 · 待试玩](assets/badge-playtest.svg)|0/3|Codex|二代实机|—|
|[008 隔离原版怪物掉落](issues/008-loot-isolation.md)|P0|A1|![进行中 · 待试玩](assets/badge-playtest.svg)|0/3|Antigravity|二代实机|—|
|[009 异常恢复与角色归属校验](issues/009-recovery.md)|P0|C1|![已完成](assets/badge-done.svg)|3/3|Codex|离线核查|—|
|[010 隔离永久成长与主线](issues/010-progress-isolation.md)|P0|C2|![进行中 · 待试玩](assets/badge-playtest.svg)|0/3|Codex|二代实机|—|
|[011 修复回城空白](issues/011-return-world.md)|P0|C1|![进行中 · 待试玩](assets/badge-playtest.svg)|0/3|Codex|二代实机|—|
|[012 白模房四周加石墙](issues/012-stone-walls.md)|P0|C3|![进行中 · 待试玩](assets/badge-playtest.svg)|0/3|Codex|二代实机|—|
|[013 修复贴边怪物回中](issues/013-enemy-bounds.md)|P0|C3|![进行中 · 待试玩](assets/badge-playtest.svg)|0/3|Codex|二代实机|—|
|[014 分离普通战斗与测试超时](issues/014-battle-timeout.md)|P0|C2|![进行中 · 待试玩](assets/badge-playtest.svg)|0/3|Codex|二代实机|—|
|[015 实机验证离场与隔离](issues/015-isolation-check.md)|P0|A2|![未完成 · 等待前置](assets/badge-blocked.svg)|0/3|待认领|二代实机|[006](issues/006-gear-restore.md)、[007](issues/007-emerald-balance.md)、[008](issues/008-loot-isolation.md)、[010](issues/010-progress-isolation.md)、[011](issues/011-return-world.md)、[012](issues/012-stone-walls.md)、[013](issues/013-enemy-bounds.md)、[014](issues/014-battle-timeout.md)|

## C · RiftLab 独立试玩

|工单|优先级|模型|状态|验收|负责人|验证|未完成前置|
|---|---|---|---|---:|---|---|---|
|[016 验证 RiftLab 运行环境](issues/016-lab-feasibility.md)|P1|C1|![已完成](assets/badge-done.svg)|3/3|Codex|离线核查|—|
|[017 独立窗口走动与碰撞](issues/017-lab-room.md)|P1|A1|![未完成 · 可认领](assets/badge-ready.svg)|0/3|待认领|独立试玩|—|
|[018 一键试玩残血 Boss](issues/018-lab-boss.md)|P1|C2|![未完成 · 等待前置](assets/badge-blocked.svg)|0/3|待认领|独立试玩|[017](issues/017-lab-room.md)|
|[019 地图和数值即时生效](issues/019-lab-live-data.md)|P1|C2|![未完成 · 等待前置](assets/badge-blocked.svg)|0/3|待认领|独立试玩|[018](issues/018-lab-boss.md)|
|[020 代码变更后恢复测试起点](issues/020-lab-reload.md)|P1|C1|![未完成 · 等待前置](assets/badge-blocked.svg)|0/3|待认领|独立试玩|[018](issues/018-lab-boss.md)|
|[021 打通地图与首条共享规则](issues/021-shared-rules.md)|P1|C1|![已完成](assets/badge-done.svg)|3/3|Codex|离线核查|—|
|[022 AI 指定试玩状态](issues/022-test-director.md)|P1|C3|![未完成 · 等待前置](assets/badge-blocked.svg)|0/3|待认领|独立试玩|[018](issues/018-lab-boss.md)|
|[023 对比试玩与二代实机](issues/023-parity-check.md)|P1|A2|![未完成 · 等待前置](assets/badge-blocked.svg)|0/3|待认领|二代实机|[018](issues/018-lab-boss.md)|
|[024 一键复现常用场景](issues/024-scenario-library.md)|P1|D1|![未完成 · 等待前置](assets/badge-blocked.svg)|0/3|待认领|独立试玩|[018](issues/018-lab-boss.md)|

## D · 战斗与寻路

|工单|优先级|模型|状态|验收|负责人|验证|未完成前置|
|---|---|---|---|---:|---|---|---|
|[025 持续追踪导航与卡墙](issues/025-nav-trace.md)|P0|C2|![进行中 · 待试玩](assets/badge-playtest.svg)|0/3|Codex|二代实机|—|
|[026 修复近战绕障与远程后撤](issues/026-pathfinding.md)|P1|C1|![未完成 · 等待前置](assets/badge-blocked.svg)|0/3|待认领|二代实机|[025](issues/025-nav-trace.md)|
|[027 掩体挡箭、挡网与防跳墙](issues/027-cover.md)|P1|C2|![进行中 · 待试玩](assets/badge-playtest.svg)|0/3|Codex|二代实机|—|
|[028 独立刷怪与逐个核对结果](issues/028-wave-director.md)|P1|C2|![已完成](assets/badge-done.svg)|3/3|Codex|离线核查|—|
|[029 首批差异化敌群](issues/029-enemy-roster.md)|P1|A3|![进行中 · 待试玩](assets/badge-playtest.svg)|0/3|Antigravity|二代实机|—|
|[030 第八房独立首领](issues/030-final-boss.md)|P1|A1|![进行中 · 待试玩](assets/badge-playtest.svg)|0/3|Antigravity|二代实机|—|

## E · 构筑与装备

|工单|优先级|模型|状态|验收|负责人|验证|未完成前置|
|---|---|---|---|---:|---|---|---|
|[031 配置化三选一](issues/031-card-engine.md)|P1|C2|![进行中 · 待试玩](assets/badge-playtest.svg)|0/3|Codex|二代实机|—|
|[032 抽卡去重、适配与重抽](issues/032-card-draw.md)|P1|D1|![未完成 · 等待前置](assets/badge-blocked.svg)|0/3|待认领|二代实机|[031](issues/031-card-engine.md)|
|[033 近战构筑首组机制](issues/033-melee.md)|P1|C3|![未完成 · 等待前置](assets/badge-blocked.svg)|0/3|待认领|二代实机|[031](issues/031-card-engine.md)|
|[034 远程穿透与分裂](issues/034-ranged.md)|P1|C2|![未完成 · 等待前置](assets/badge-blocked.svg)|0/3|待认领|二代实机|[031](issues/031-card-engine.md)|
|[035 感电和连锁构筑](issues/035-lightning.md)|P1|A3|![未完成 · 等待前置](assets/badge-blocked.svg)|0/3|待认领|二代实机|[031](issues/031-card-engine.md)|
|[036 宠物协同构筑](issues/036-summons.md)|P1|A3|![未完成 · 等待前置](assets/badge-blocked.svg)|0/3|待认领|二代实机|[031](issues/031-card-engine.md)|
|[037 局内装备比较与替换](issues/037-gear-choice.md)|P1|C2|![未完成 · 等待前置](assets/badge-blocked.svg)|0/3|待认领|二代实机|[006](issues/006-gear-restore.md)、[031](issues/031-card-engine.md)|

## F · 探索与循环

|工单|优先级|模型|状态|验收|负责人|验证|未完成前置|
|---|---|---|---|---:|---|---|---|
|[038 只展示当前可选路线](issues/038-branching.md)|P1|C2|![进行中 · 待试玩](assets/badge-playtest.svg)|0/3|Codex|二代实机|—|
|[039 局内碎片商店](issues/039-merchant.md)|P1|C3|![未完成 · 等待前置](assets/badge-blocked.svg)|0/3|待认领|二代实机|[038](issues/038-branching.md)|
|[040 铁匠改造局内装备](issues/040-smith.md)|P1|C2|![未完成 · 等待前置](assets/badge-blocked.svg)|0/3|待认领|二代实机|[037](issues/037-gear-choice.md)、[039](issues/039-merchant.md)|
|[041 首批随机事件](issues/041-events.md)|P1|D1|![未完成 · 等待前置](assets/badge-blocked.svg)|0/3|待认领|二代实机|[038](issues/038-branching.md)|
|[042 限时挑战与专用布怪](issues/042-challenge.md)|P1|C3|![未完成 · 等待前置](assets/badge-blocked.svg)|0/3|待认领|二代实机|[038](issues/038-branching.md)|
|[043 第四房继续与第八房抉择](issues/043-loop-choice.md)|P1|C2|![未完成 · 等待前置](assets/badge-blocked.svg)|0/3|待认领|二代实机|[038](issues/038-branching.md)|
|[044 图腾复活与补命试验](issues/044-totem.md)|P1|C3|![未完成 · 等待前置](assets/badge-blocked.svg)|0/3|待认领|二代实机|[043](issues/043-loop-choice.md)|

## G · 手柄

|工单|优先级|模型|状态|验收|负责人|验证|未完成前置|
|---|---|---|---|---:|---|---|---|
|[045 开局选装手柄导航](issues/045-pad-loadout.md)|P1|C2|![进行中 · 待试玩](assets/badge-playtest.svg)|0/3|Codex|二代实机|—|
|[046 奖励和装备比较手柄操作](issues/046-pad-rewards.md)|P1|C3|![未完成 · 等待前置](assets/badge-blocked.svg)|0/3|待认领|二代实机|[045](issues/045-pad-loadout.md)|
|[047 分支与弹窗手柄返回](issues/047-pad-routes.md)|P1|C3|![未完成 · 等待前置](assets/badge-blocked.svg)|0/3|待认领|二代实机|[038](issues/038-branching.md)、[045](issues/045-pad-loadout.md)|

## H · 地图生产

|工单|优先级|模型|状态|验收|负责人|验证|未完成前置|
|---|---|---|---|---:|---|---|---|
|[048 积木式地图编辑](issues/048-block-editor.md)|P1|A1|![未完成 · 等待前置](assets/badge-blocked.svg)|0/3|待认领|独立试玩|[017](issues/017-lab-room.md)|
|[049 保护人工精修并合并 AI 更新](issues/049-map-roundtrip.md)|P1|C2|![未完成 · 等待前置](assets/badge-blocked.svg)|0/3|待认领|独立试玩|[048](issues/048-block-editor.md)|
|[050 按地貌编目二代场景资产](issues/050-asset-catalog.md)|P1|D1|![已完成](assets/badge-done.svg)|3/3|Workbuddy · DeepSeek|离线核查|—|
|[051 中文方块选择器](issues/051-asset-picker.md)|P1|A3|![未完成 · 等待前置](assets/badge-blocked.svg)|0/3|待认领|独立试玩|[048](issues/048-block-editor.md)|
|[052 大小房与通路检查](issues/052-map-scale.md)|P1|C2|![进行中 · 待试玩](assets/badge-playtest.svg)|0/3|Codex|二代实机|—|
|[053 完整森林主题房](issues/053-forest.md)|P2|A1|![未完成 · 等待前置](assets/badge-blocked.svg)|0/3|待认领|二代实机|[049](issues/049-map-roundtrip.md)、[051](issues/051-asset-picker.md)、[052](issues/052-map-scale.md)|
|[054 完整丛林主题房](issues/054-jungle.md)|P2|A1|![未完成 · 等待前置](assets/badge-blocked.svg)|0/3|待认领|二代实机|[049](issues/049-map-roundtrip.md)、[051](issues/051-asset-picker.md)、[052](issues/052-map-scale.md)|

## I · 视觉与结算

|工单|优先级|模型|状态|验收|负责人|验证|未完成前置|
|---|---|---|---|---:|---|---|---|
|[055 裂隙背景与光照修整](issues/055-rift-sky.md)|P2|A1|![未完成 · 可认领](assets/badge-ready.svg)|0/3|待认领|二代实机|—|
|[056 统一界面视觉和选装页面](issues/056-ui-style.md)|P2|A1|![未完成 · 等待前置](assets/badge-blocked.svg)|0/3|待认领|二代实机|[045](issues/045-pad-loadout.md)|
|[057 战斗 HUD 信息层级](issues/057-hud.md)|P2|A3|![未完成 · 可认领](assets/badge-ready.svg)|0/3|待认领|二代实机|—|
|[058 第八房结算与下一步](issues/058-summary.md)|P1|C3|![未完成 · 等待前置](assets/badge-blocked.svg)|0/3|待认领|二代实机|[043](issues/043-loop-choice.md)|

## J · 验收与扩展

|工单|优先级|模型|状态|验收|负责人|验证|未完成前置|
|---|---|---|---|---:|---|---|---|
|[059 多种子路线自动回归](issues/059-run-simulation.md)|P1|D1|![未完成 · 等待前置](assets/badge-blocked.svg)|0/3|待认领|离线核查|[032](issues/032-card-draw.md)、[039](issues/039-merchant.md)、[041](issues/041-events.md)、[042](issues/042-challenge.md)、[043](issues/043-loop-choice.md)|
|[060 八房与下一轮综合实机验收](issues/060-run-verification.md)|P1|A2|![未完成 · 等待前置](assets/badge-blocked.svg)|0/3|待认领|二代实机|[015](issues/015-isolation-check.md)、[026](issues/026-pathfinding.md)、[027](issues/027-cover.md)、[029](issues/029-enemy-roster.md)、[030](issues/030-final-boss.md)、[033](issues/033-melee.md)、[034](issues/034-ranged.md)、[035](issues/035-lightning.md)、[036](issues/036-summons.md)、[037](issues/037-gear-choice.md)、[046](issues/046-pad-rewards.md)、[047](issues/047-pad-routes.md)、[058](issues/058-summary.md)、[059](issues/059-run-simulation.md)|
|[061 自动校验发布包与回滚](issues/061-release-check.md)|P2|D1|![未完成 · 等待前置](assets/badge-blocked.svg)|0/3|待认领|离线核查|[060](issues/060-run-verification.md)|
|[062 多轮无尽难度与性能](issues/062-endless.md)|P2|C2|![未完成 · 等待前置](assets/badge-blocked.svg)|0/3|待认领|二代实机|[043](issues/043-loop-choice.md)|
|[063 特殊能力揭示未来路线](issues/063-foresight.md)|P3|A3|![未完成 · 等待前置](assets/badge-blocked.svg)|0/3|待认领|二代实机|[038](issues/038-branching.md)|
|[064 刷怪、击杀、强化和传送反馈](issues/064-combat-feedback.md)|P2|A3|![未完成 · 可认领](assets/badge-ready.svg)|0/3|待认领|二代实机|—|
