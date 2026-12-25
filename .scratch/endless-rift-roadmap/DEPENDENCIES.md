# 无尽裂隙 · 依赖表

[返回看板](TASKBOARD.md) · 仅列直接前置和直接后续，前置全部完成后才允许认领。

|工单|Blocked by|未完成前置|直接后续|
|---|---|---|---|
|[001 重建 0.4.4 实机时间线](issues/001-live-telemetry.md)|—|—|[014](issues/014-battle-timeout.md)、[025](issues/025-nav-trace.md)|
|[002 一代 Tower 机制核查](issues/002-tower-evidence.md)|—|—|[004](issues/004-knowledge-search.md)|
|[003 建立二代接口与资产索引](issues/003-game-index.md)|—|—|[004](issues/004-knowledge-search.md)、[050](issues/050-asset-catalog.md)|
|[004 按中文需求查两代知识库](issues/004-knowledge-search.md)|[002](issues/002-tower-evidence.md)、[003](issues/003-game-index.md)|[002](issues/002-tower-evidence.md)、[003](issues/003-game-index.md)|—|
|[005 记录入场基线与退出差异](issues/005-character-baseline.md)|—|—|[006](issues/006-gear-restore.md)、[007](issues/007-emerald-balance.md)、[009](issues/009-recovery.md)、[010](issues/010-progress-isolation.md)|
|[006 恢复原装并清除临时物品](issues/006-gear-restore.md)|[005](issues/005-character-baseline.md)|[005](issues/005-character-baseline.md)|[015](issues/015-isolation-check.md)、[037](issues/037-gear-choice.md)|
|[007 消除绿宝石净变化](issues/007-emerald-balance.md)|[005](issues/005-character-baseline.md)|[005](issues/005-character-baseline.md)|[015](issues/015-isolation-check.md)|
|[008 隔离原版怪物掉落](issues/008-loot-isolation.md)|—|—|[015](issues/015-isolation-check.md)|
|[009 异常恢复与角色归属校验](issues/009-recovery.md)|[005](issues/005-character-baseline.md)|[005](issues/005-character-baseline.md)|[015](issues/015-isolation-check.md)|
|[010 隔离永久成长与主线](issues/010-progress-isolation.md)|[005](issues/005-character-baseline.md)|[005](issues/005-character-baseline.md)|[015](issues/015-isolation-check.md)|
|[011 修复回城空白](issues/011-return-world.md)|—|—|[015](issues/015-isolation-check.md)|
|[012 白模房四周加石墙](issues/012-stone-walls.md)|—|—|[015](issues/015-isolation-check.md)|
|[013 修复贴边怪物回中](issues/013-enemy-bounds.md)|—|—|[015](issues/015-isolation-check.md)|
|[014 分离普通战斗与测试超时](issues/014-battle-timeout.md)|[001](issues/001-live-telemetry.md)|[001](issues/001-live-telemetry.md)|[015](issues/015-isolation-check.md)|
|[015 实机验证离场与隔离](issues/015-isolation-check.md)|[006](issues/006-gear-restore.md)、[007](issues/007-emerald-balance.md)、[008](issues/008-loot-isolation.md)、[009](issues/009-recovery.md)、[010](issues/010-progress-isolation.md)、[011](issues/011-return-world.md)、[012](issues/012-stone-walls.md)、[013](issues/013-enemy-bounds.md)、[014](issues/014-battle-timeout.md)|[006](issues/006-gear-restore.md)、[007](issues/007-emerald-balance.md)、[008](issues/008-loot-isolation.md)、[009](issues/009-recovery.md)、[010](issues/010-progress-isolation.md)、[011](issues/011-return-world.md)、[012](issues/012-stone-walls.md)、[013](issues/013-enemy-bounds.md)、[014](issues/014-battle-timeout.md)|[060](issues/060-run-verification.md)|
|[016 验证 RiftLab 运行环境](issues/016-lab-feasibility.md)|—|—|[017](issues/017-lab-room.md)、[021](issues/021-shared-rules.md)|
|[017 独立窗口走动与碰撞](issues/017-lab-room.md)|[016](issues/016-lab-feasibility.md)|[016](issues/016-lab-feasibility.md)|[018](issues/018-lab-boss.md)、[048](issues/048-block-editor.md)|
|[018 一键试玩残血 Boss](issues/018-lab-boss.md)|[017](issues/017-lab-room.md)|[017](issues/017-lab-room.md)|[019](issues/019-lab-live-data.md)、[020](issues/020-lab-reload.md)、[022](issues/022-test-director.md)、[023](issues/023-parity-check.md)、[024](issues/024-scenario-library.md)|
|[019 地图和数值即时生效](issues/019-lab-live-data.md)|[018](issues/018-lab-boss.md)|[018](issues/018-lab-boss.md)|—|
|[020 代码变更后恢复测试起点](issues/020-lab-reload.md)|[018](issues/018-lab-boss.md)|[018](issues/018-lab-boss.md)|—|
|[021 打通地图与首条共享规则](issues/021-shared-rules.md)|[016](issues/016-lab-feasibility.md)|[016](issues/016-lab-feasibility.md)|[023](issues/023-parity-check.md)、[052](issues/052-map-scale.md)|
|[022 AI 指定试玩状态](issues/022-test-director.md)|[018](issues/018-lab-boss.md)|[018](issues/018-lab-boss.md)|—|
|[023 对比试玩与二代实机](issues/023-parity-check.md)|[018](issues/018-lab-boss.md)、[021](issues/021-shared-rules.md)|[018](issues/018-lab-boss.md)、[021](issues/021-shared-rules.md)|—|
|[024 一键复现常用场景](issues/024-scenario-library.md)|[018](issues/018-lab-boss.md)|[018](issues/018-lab-boss.md)|—|
|[025 持续追踪导航与卡墙](issues/025-nav-trace.md)|[001](issues/001-live-telemetry.md)|[001](issues/001-live-telemetry.md)|[026](issues/026-pathfinding.md)|
|[026 修复近战绕障与远程后撤](issues/026-pathfinding.md)|[025](issues/025-nav-trace.md)|[025](issues/025-nav-trace.md)|[060](issues/060-run-verification.md)|
|[027 掩体挡箭、挡网与防跳墙](issues/027-cover.md)|—|—|[060](issues/060-run-verification.md)|
|[028 独立刷怪与逐个核对结果](issues/028-wave-director.md)|—|—|[029](issues/029-enemy-roster.md)、[030](issues/030-final-boss.md)、[042](issues/042-challenge.md)、[064](issues/064-combat-feedback.md)|
|[029 首批差异化敌群](issues/029-enemy-roster.md)|[028](issues/028-wave-director.md)|[028](issues/028-wave-director.md)|[060](issues/060-run-verification.md)|
|[030 第八房独立首领](issues/030-final-boss.md)|[028](issues/028-wave-director.md)|[028](issues/028-wave-director.md)|[060](issues/060-run-verification.md)|
|[031 配置化三选一](issues/031-card-engine.md)|—|—|[032](issues/032-card-draw.md)、[033](issues/033-melee.md)、[034](issues/034-ranged.md)、[035](issues/035-lightning.md)、[036](issues/036-summons.md)、[037](issues/037-gear-choice.md)|
|[032 抽卡去重、适配与重抽](issues/032-card-draw.md)|[031](issues/031-card-engine.md)|[031](issues/031-card-engine.md)|[059](issues/059-run-simulation.md)|
|[033 近战构筑首组机制](issues/033-melee.md)|[031](issues/031-card-engine.md)|[031](issues/031-card-engine.md)|[060](issues/060-run-verification.md)|
|[034 远程穿透与分裂](issues/034-ranged.md)|[031](issues/031-card-engine.md)|[031](issues/031-card-engine.md)|[060](issues/060-run-verification.md)|
|[035 感电和连锁构筑](issues/035-lightning.md)|[031](issues/031-card-engine.md)|[031](issues/031-card-engine.md)|[060](issues/060-run-verification.md)|
|[036 宠物协同构筑](issues/036-summons.md)|[031](issues/031-card-engine.md)|[031](issues/031-card-engine.md)|[060](issues/060-run-verification.md)|
|[037 局内装备比较与替换](issues/037-gear-choice.md)|[006](issues/006-gear-restore.md)、[031](issues/031-card-engine.md)|[006](issues/006-gear-restore.md)、[031](issues/031-card-engine.md)|[040](issues/040-smith.md)、[060](issues/060-run-verification.md)|
|[038 只展示当前可选路线](issues/038-branching.md)|—|—|[039](issues/039-merchant.md)、[041](issues/041-events.md)、[042](issues/042-challenge.md)、[043](issues/043-loop-choice.md)、[047](issues/047-pad-routes.md)、[063](issues/063-foresight.md)|
|[039 局内碎片商店](issues/039-merchant.md)|[038](issues/038-branching.md)|[038](issues/038-branching.md)|[040](issues/040-smith.md)、[059](issues/059-run-simulation.md)|
|[040 铁匠改造局内装备](issues/040-smith.md)|[037](issues/037-gear-choice.md)、[039](issues/039-merchant.md)|[037](issues/037-gear-choice.md)、[039](issues/039-merchant.md)|—|
|[041 首批随机事件](issues/041-events.md)|[038](issues/038-branching.md)|[038](issues/038-branching.md)|[059](issues/059-run-simulation.md)|
|[042 限时挑战与专用布怪](issues/042-challenge.md)|[028](issues/028-wave-director.md)、[038](issues/038-branching.md)|[028](issues/028-wave-director.md)、[038](issues/038-branching.md)|[059](issues/059-run-simulation.md)|
|[043 第四房继续与第八房抉择](issues/043-loop-choice.md)|[038](issues/038-branching.md)|[038](issues/038-branching.md)|[044](issues/044-totem.md)、[058](issues/058-summary.md)、[059](issues/059-run-simulation.md)、[062](issues/062-endless.md)|
|[044 图腾复活与补命试验](issues/044-totem.md)|[043](issues/043-loop-choice.md)|[043](issues/043-loop-choice.md)|—|
|[045 开局选装手柄导航](issues/045-pad-loadout.md)|—|—|[046](issues/046-pad-rewards.md)、[047](issues/047-pad-routes.md)、[056](issues/056-ui-style.md)|
|[046 奖励和装备比较手柄操作](issues/046-pad-rewards.md)|[045](issues/045-pad-loadout.md)|[045](issues/045-pad-loadout.md)|[060](issues/060-run-verification.md)|
|[047 分支与弹窗手柄返回](issues/047-pad-routes.md)|[038](issues/038-branching.md)、[045](issues/045-pad-loadout.md)|[038](issues/038-branching.md)、[045](issues/045-pad-loadout.md)|[060](issues/060-run-verification.md)|
|[048 积木式地图编辑](issues/048-block-editor.md)|[017](issues/017-lab-room.md)|[017](issues/017-lab-room.md)|[049](issues/049-map-roundtrip.md)、[051](issues/051-asset-picker.md)|
|[049 保护人工精修并合并 AI 更新](issues/049-map-roundtrip.md)|[048](issues/048-block-editor.md)|[048](issues/048-block-editor.md)|[053](issues/053-forest.md)、[054](issues/054-jungle.md)|
|[050 按地貌编目二代场景资产](issues/050-asset-catalog.md)|[003](issues/003-game-index.md)|[003](issues/003-game-index.md)|[051](issues/051-asset-picker.md)|
|[051 中文方块选择器](issues/051-asset-picker.md)|[048](issues/048-block-editor.md)、[050](issues/050-asset-catalog.md)|[048](issues/048-block-editor.md)、[050](issues/050-asset-catalog.md)|[053](issues/053-forest.md)、[054](issues/054-jungle.md)|
|[052 大小房与通路检查](issues/052-map-scale.md)|[021](issues/021-shared-rules.md)|[021](issues/021-shared-rules.md)|[053](issues/053-forest.md)、[054](issues/054-jungle.md)|
|[053 完整森林主题房](issues/053-forest.md)|[049](issues/049-map-roundtrip.md)、[051](issues/051-asset-picker.md)、[052](issues/052-map-scale.md)|[049](issues/049-map-roundtrip.md)、[051](issues/051-asset-picker.md)、[052](issues/052-map-scale.md)|—|
|[054 完整丛林主题房](issues/054-jungle.md)|[049](issues/049-map-roundtrip.md)、[051](issues/051-asset-picker.md)、[052](issues/052-map-scale.md)|[049](issues/049-map-roundtrip.md)、[051](issues/051-asset-picker.md)、[052](issues/052-map-scale.md)|—|
|[055 裂隙背景与光照修整](issues/055-rift-sky.md)|—|—|—|
|[056 统一界面视觉和选装页面](issues/056-ui-style.md)|[045](issues/045-pad-loadout.md)|[045](issues/045-pad-loadout.md)|—|
|[057 战斗 HUD 信息层级](issues/057-hud.md)|—|—|—|
|[058 第八房结算与下一步](issues/058-summary.md)|[043](issues/043-loop-choice.md)|[043](issues/043-loop-choice.md)|[060](issues/060-run-verification.md)|
|[059 多种子路线自动回归](issues/059-run-simulation.md)|[032](issues/032-card-draw.md)、[039](issues/039-merchant.md)、[041](issues/041-events.md)、[042](issues/042-challenge.md)、[043](issues/043-loop-choice.md)|[032](issues/032-card-draw.md)、[039](issues/039-merchant.md)、[041](issues/041-events.md)、[042](issues/042-challenge.md)、[043](issues/043-loop-choice.md)|[060](issues/060-run-verification.md)|
|[060 八房与下一轮综合实机验收](issues/060-run-verification.md)|[015](issues/015-isolation-check.md)、[026](issues/026-pathfinding.md)、[027](issues/027-cover.md)、[029](issues/029-enemy-roster.md)、[030](issues/030-final-boss.md)、[033](issues/033-melee.md)、[034](issues/034-ranged.md)、[035](issues/035-lightning.md)、[036](issues/036-summons.md)、[037](issues/037-gear-choice.md)、[046](issues/046-pad-rewards.md)、[047](issues/047-pad-routes.md)、[058](issues/058-summary.md)、[059](issues/059-run-simulation.md)|[015](issues/015-isolation-check.md)、[026](issues/026-pathfinding.md)、[027](issues/027-cover.md)、[029](issues/029-enemy-roster.md)、[030](issues/030-final-boss.md)、[033](issues/033-melee.md)、[034](issues/034-ranged.md)、[035](issues/035-lightning.md)、[036](issues/036-summons.md)、[037](issues/037-gear-choice.md)、[046](issues/046-pad-rewards.md)、[047](issues/047-pad-routes.md)、[058](issues/058-summary.md)、[059](issues/059-run-simulation.md)|[061](issues/061-release-check.md)|
|[061 自动校验发布包与回滚](issues/061-release-check.md)|[060](issues/060-run-verification.md)|[060](issues/060-run-verification.md)|—|
|[062 多轮无尽难度与性能](issues/062-endless.md)|[043](issues/043-loop-choice.md)|[043](issues/043-loop-choice.md)|—|
|[063 特殊能力揭示未来路线](issues/063-foresight.md)|[038](issues/038-branching.md)|[038](issues/038-branching.md)|—|
|[064 刷怪、击杀、强化和传送反馈](issues/064-combat-feedback.md)|[028](issues/028-wave-director.md)|[028](issues/028-wave-director.md)|—|
