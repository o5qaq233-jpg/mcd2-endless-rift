# 无尽裂隙 · Endless Rift

《我的世界：地下城 II》肉鸽 Mod。开发工作分为游戏本体、RiftLab 独立试玩、三维搭建器和两代游戏资料整理。

**从 [中文任务看板](TASKBOARD.md) 开始** · [协作说明](.scratch/endless-rift-roadmap/README.md) · [当前规则](.scratch/endless-rift-roadmap/ROADMAP.md) · [模型分配](.scratch/endless-rift-roadmap/MODEL-ROUTING.md) · [资料与资产索引](.scratch/endless-rift-roadmap/KNOWLEDGE.md) · [阻塞关系](.scratch/endless-rift-roadmap/DEPENDENCIES.md)

<!-- PROGRESS:START -->
## 项目总进度与三色任务看板（GitHub Actions 自动刷新 · 0 Token）

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/board/progress-dark.svg">
  <source media="(prefers-color-scheme: light)" srcset="docs/board/progress-light.svg">
  <img alt="无尽裂隙项目总进度条" src="docs/board/progress-light.svg" width="100%">
</picture>

<img src="docs/board/done.svg" alt="已完成" width="68" height="22"> **10 张**（15.6%） &nbsp;·&nbsp; <img src="docs/board/progress.svg" alt="进行中" width="68" height="22"> **16 张**（25.0%） &nbsp;·&nbsp; <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> **38 张**（59.4%） &nbsp;·&nbsp; **[📋 打开独立全屏任务看板 →](TASKBOARD.md)**

| 模块 | 视觉进度 | 已完成 | 进行中 | 未完成 | 完成率 |
|---|---|---:|---:|---:|---:|
| A · 游戏研究与知识库 | 🟩🟩🟩🟩🟩🟩🟩🟩🟩🟩 | 4 | 0 | 0 | 100.0% |
| B · 角色隔离与稳定性 | 🟩🟩🟧🟧🟧🟧🟧🟧🟧🟥 | 2 | 8 | 1 | 18.2% |
| C · RiftLab 独立试玩 | 🟩🟩🟥🟥🟥🟥🟥🟥🟥🟥 | 2 | 0 | 7 | 22.2% |
| D · 战斗与寻路 | 🟩🟩🟧🟧🟧🟧🟧🟧🟧🟥 | 1 | 4 | 1 | 16.7% |
| E · 构筑与装备 | 🟧🟥🟥🟥🟥🟥🟥🟥🟥🟥 | 0 | 1 | 6 | 0.0% |
| F · 探索与循环 | 🟧🟥🟥🟥🟥🟥🟥🟥🟥🟥 | 0 | 1 | 6 | 0.0% |
| G · 手柄 | 🟧🟧🟧🟥🟥🟥🟥🟥🟥🟥 | 0 | 1 | 2 | 0.0% |
| H · 地图生产 | 🟩🟧🟥🟥🟥🟥🟥🟥🟥🟥 | 1 | 1 | 5 | 14.3% |
| I · 视觉与结算 | 🟥🟥🟥🟥🟥🟥🟥🟥🟥🟥 | 0 | 0 | 4 | 0.0% |
| J · 验收与扩展 | 🟥🟥🟥🟥🟥🟥🟥🟥🟥🟥 | 0 | 0 | 6 | 0.0% |

<details>
<summary><strong>点击在首页直接展开全部 64 项三色任务表（001–064）</strong></summary>

| 编号与任务 | 模块 | 状态 | 当前阶段 | 验收 | 负责人 |
|---|---|:---:|---|---:|---|
| [001 重建 0.4.4 实机时间线](.scratch/endless-rift-roadmap/issues/001-live-telemetry.md) | A | <img src="docs/board/done.svg" alt="已完成" width="68" height="22"> | 已完成 | 3/3 | Codex |
| [002 一代 Tower 机制核查](.scratch/endless-rift-roadmap/issues/002-tower-evidence.md) | A | <img src="docs/board/done.svg" alt="已完成" width="68" height="22"> | 已完成 | 3/3 | Antigravity |
| [003 建立二代接口与资产索引](.scratch/endless-rift-roadmap/issues/003-game-index.md) | A | <img src="docs/board/done.svg" alt="已完成" width="68" height="22"> | 已完成 | 3/3 | Antigravity |
| [004 按中文需求查两代知识库](.scratch/endless-rift-roadmap/issues/004-knowledge-search.md) | A | <img src="docs/board/done.svg" alt="已完成" width="68" height="22"> | 已完成 | 3/3 | Workbuddy · DeepSeek |
| [005 记录入场基线与退出差异](.scratch/endless-rift-roadmap/issues/005-character-baseline.md) | B | <img src="docs/board/done.svg" alt="已完成" width="68" height="22"> | 已完成 | 3/3 | Codex |
| [006 恢复原装并清除临时物品](.scratch/endless-rift-roadmap/issues/006-gear-restore.md) | B | <img src="docs/board/progress.svg" alt="进行中" width="68" height="22"> | 待试玩 | 0/3 | Codex |
| [007 消除绿宝石净变化](.scratch/endless-rift-roadmap/issues/007-emerald-balance.md) | B | <img src="docs/board/progress.svg" alt="进行中" width="68" height="22"> | 待试玩 | 0/3 | Codex |
| [008 隔离原版怪物掉落](.scratch/endless-rift-roadmap/issues/008-loot-isolation.md) | B | <img src="docs/board/progress.svg" alt="进行中" width="68" height="22"> | 待试玩 | 0/3 | Antigravity |
| [009 异常恢复与角色归属校验](.scratch/endless-rift-roadmap/issues/009-recovery.md) | B | <img src="docs/board/done.svg" alt="已完成" width="68" height="22"> | 已完成 | 3/3 | Codex |
| [010 隔离永久成长与主线](.scratch/endless-rift-roadmap/issues/010-progress-isolation.md) | B | <img src="docs/board/progress.svg" alt="进行中" width="68" height="22"> | 待试玩 | 0/3 | Codex |
| [011 修复回城空白](.scratch/endless-rift-roadmap/issues/011-return-world.md) | B | <img src="docs/board/progress.svg" alt="进行中" width="68" height="22"> | 待试玩 | 0/3 | Codex |
| [012 白模房四周加石墙](.scratch/endless-rift-roadmap/issues/012-stone-walls.md) | B | <img src="docs/board/progress.svg" alt="进行中" width="68" height="22"> | 待试玩 | 0/3 | Codex |
| [013 修复贴边怪物回中](.scratch/endless-rift-roadmap/issues/013-enemy-bounds.md) | B | <img src="docs/board/progress.svg" alt="进行中" width="68" height="22"> | 待试玩 | 0/3 | Codex |
| [014 分离普通战斗与测试超时](.scratch/endless-rift-roadmap/issues/014-battle-timeout.md) | B | <img src="docs/board/progress.svg" alt="进行中" width="68" height="22"> | 待试玩 | 0/3 | Codex |
| [015 实机验证离场与隔离](.scratch/endless-rift-roadmap/issues/015-isolation-check.md) | B | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | [等 8 项前置](.scratch/endless-rift-roadmap/DEPENDENCIES.md) | 0/3 | 待认领 |
| [016 验证 RiftLab 运行环境](.scratch/endless-rift-roadmap/issues/016-lab-feasibility.md) | C | <img src="docs/board/done.svg" alt="已完成" width="68" height="22"> | 已完成 | 3/3 | Codex |
| [017 独立窗口走动与碰撞](.scratch/endless-rift-roadmap/issues/017-lab-room.md) | C | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | 可立即认领 | 0/3 | 待认领 |
| [018 一键试玩残血 Boss](.scratch/endless-rift-roadmap/issues/018-lab-boss.md) | C | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | 等前置 [017](.scratch/endless-rift-roadmap/issues/017-lab-room.md) | 0/3 | 待认领 |
| [019 地图和数值即时生效](.scratch/endless-rift-roadmap/issues/019-lab-live-data.md) | C | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | 等前置 [018](.scratch/endless-rift-roadmap/issues/018-lab-boss.md) | 0/3 | 待认领 |
| [020 代码变更后恢复测试起点](.scratch/endless-rift-roadmap/issues/020-lab-reload.md) | C | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | 等前置 [018](.scratch/endless-rift-roadmap/issues/018-lab-boss.md) | 0/3 | 待认领 |
| [021 打通地图与首条共享规则](.scratch/endless-rift-roadmap/issues/021-shared-rules.md) | C | <img src="docs/board/done.svg" alt="已完成" width="68" height="22"> | 已完成 | 3/3 | Codex |
| [022 AI 指定试玩状态](.scratch/endless-rift-roadmap/issues/022-test-director.md) | C | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | 等前置 [018](.scratch/endless-rift-roadmap/issues/018-lab-boss.md) | 0/3 | 待认领 |
| [023 对比试玩与二代实机](.scratch/endless-rift-roadmap/issues/023-parity-check.md) | C | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | 等前置 [018](.scratch/endless-rift-roadmap/issues/018-lab-boss.md) | 0/3 | 待认领 |
| [024 一键复现常用场景](.scratch/endless-rift-roadmap/issues/024-scenario-library.md) | C | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | 等前置 [018](.scratch/endless-rift-roadmap/issues/018-lab-boss.md) | 0/3 | 待认领 |
| [025 持续追踪导航与卡墙](.scratch/endless-rift-roadmap/issues/025-nav-trace.md) | D | <img src="docs/board/progress.svg" alt="进行中" width="68" height="22"> | 待试玩 | 0/3 | Codex |
| [026 修复近战绕障与远程后撤](.scratch/endless-rift-roadmap/issues/026-pathfinding.md) | D | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | 等前置 [025](.scratch/endless-rift-roadmap/issues/025-nav-trace.md) | 0/3 | 待认领 |
| [027 掩体挡箭、挡网与防跳墙](.scratch/endless-rift-roadmap/issues/027-cover.md) | D | <img src="docs/board/progress.svg" alt="进行中" width="68" height="22"> | 待试玩 | 0/3 | Codex |
| [028 独立刷怪与逐个核对结果](.scratch/endless-rift-roadmap/issues/028-wave-director.md) | D | <img src="docs/board/done.svg" alt="已完成" width="68" height="22"> | 已完成 | 3/3 | Codex |
| [029 首批差异化敌群](.scratch/endless-rift-roadmap/issues/029-enemy-roster.md) | D | <img src="docs/board/progress.svg" alt="进行中" width="68" height="22"> | 待试玩 | 0/3 | Antigravity |
| [030 第八房独立首领](.scratch/endless-rift-roadmap/issues/030-final-boss.md) | D | <img src="docs/board/progress.svg" alt="进行中" width="68" height="22"> | 待试玩 | 0/3 | Antigravity |
| [031 配置化三选一](.scratch/endless-rift-roadmap/issues/031-card-engine.md) | E | <img src="docs/board/progress.svg" alt="进行中" width="68" height="22"> | 待试玩 | 0/3 | Codex |
| [032 抽卡去重、适配与重抽](.scratch/endless-rift-roadmap/issues/032-card-draw.md) | E | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | 等前置 [031](.scratch/endless-rift-roadmap/issues/031-card-engine.md) | 0/3 | 待认领 |
| [033 近战构筑首组机制](.scratch/endless-rift-roadmap/issues/033-melee.md) | E | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | 等前置 [031](.scratch/endless-rift-roadmap/issues/031-card-engine.md) | 0/3 | 待认领 |
| [034 远程穿透与分裂](.scratch/endless-rift-roadmap/issues/034-ranged.md) | E | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | 等前置 [031](.scratch/endless-rift-roadmap/issues/031-card-engine.md) | 0/3 | 待认领 |
| [035 感电和连锁构筑](.scratch/endless-rift-roadmap/issues/035-lightning.md) | E | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | 等前置 [031](.scratch/endless-rift-roadmap/issues/031-card-engine.md) | 0/3 | 待认领 |
| [036 宠物协同构筑](.scratch/endless-rift-roadmap/issues/036-summons.md) | E | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | 等前置 [031](.scratch/endless-rift-roadmap/issues/031-card-engine.md) | 0/3 | 待认领 |
| [037 局内装备比较与替换](.scratch/endless-rift-roadmap/issues/037-gear-choice.md) | E | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | 等前置 [006](.scratch/endless-rift-roadmap/issues/006-gear-restore.md)、[031](.scratch/endless-rift-roadmap/issues/031-card-engine.md) | 0/3 | 待认领 |
| [038 只展示当前可选路线](.scratch/endless-rift-roadmap/issues/038-branching.md) | F | <img src="docs/board/progress.svg" alt="进行中" width="68" height="22"> | 待试玩 | 0/3 | Codex |
| [039 局内碎片商店](.scratch/endless-rift-roadmap/issues/039-merchant.md) | F | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | 等前置 [038](.scratch/endless-rift-roadmap/issues/038-branching.md) | 0/3 | 待认领 |
| [040 铁匠改造局内装备](.scratch/endless-rift-roadmap/issues/040-smith.md) | F | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | 等前置 [037](.scratch/endless-rift-roadmap/issues/037-gear-choice.md)、[039](.scratch/endless-rift-roadmap/issues/039-merchant.md) | 0/3 | 待认领 |
| [041 首批随机事件](.scratch/endless-rift-roadmap/issues/041-events.md) | F | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | 等前置 [038](.scratch/endless-rift-roadmap/issues/038-branching.md) | 0/3 | 待认领 |
| [042 限时挑战与专用布怪](.scratch/endless-rift-roadmap/issues/042-challenge.md) | F | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | 等前置 [038](.scratch/endless-rift-roadmap/issues/038-branching.md) | 0/3 | 待认领 |
| [043 第四房继续与第八房抉择](.scratch/endless-rift-roadmap/issues/043-loop-choice.md) | F | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | 等前置 [038](.scratch/endless-rift-roadmap/issues/038-branching.md) | 0/3 | 待认领 |
| [044 图腾复活与补命试验](.scratch/endless-rift-roadmap/issues/044-totem.md) | F | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | 等前置 [043](.scratch/endless-rift-roadmap/issues/043-loop-choice.md) | 0/3 | 待认领 |
| [045 开局选装手柄导航](.scratch/endless-rift-roadmap/issues/045-pad-loadout.md) | G | <img src="docs/board/progress.svg" alt="进行中" width="68" height="22"> | 待试玩 | 0/3 | Codex |
| [046 奖励和装备比较手柄操作](.scratch/endless-rift-roadmap/issues/046-pad-rewards.md) | G | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | 等前置 [045](.scratch/endless-rift-roadmap/issues/045-pad-loadout.md) | 0/3 | 待认领 |
| [047 分支与弹窗手柄返回](.scratch/endless-rift-roadmap/issues/047-pad-routes.md) | G | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | 等前置 [038](.scratch/endless-rift-roadmap/issues/038-branching.md)、[045](.scratch/endless-rift-roadmap/issues/045-pad-loadout.md) | 0/3 | 待认领 |
| [048 积木式地图编辑](.scratch/endless-rift-roadmap/issues/048-block-editor.md) | H | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | 等前置 [017](.scratch/endless-rift-roadmap/issues/017-lab-room.md) | 0/3 | 待认领 |
| [049 保护人工精修并合并 AI 更新](.scratch/endless-rift-roadmap/issues/049-map-roundtrip.md) | H | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | 等前置 [048](.scratch/endless-rift-roadmap/issues/048-block-editor.md) | 0/3 | 待认领 |
| [050 按地貌编目二代场景资产](.scratch/endless-rift-roadmap/issues/050-asset-catalog.md) | H | <img src="docs/board/done.svg" alt="已完成" width="68" height="22"> | 已完成 | 3/3 | Workbuddy · DeepSeek |
| [051 中文方块选择器](.scratch/endless-rift-roadmap/issues/051-asset-picker.md) | H | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | 等前置 [048](.scratch/endless-rift-roadmap/issues/048-block-editor.md) | 0/3 | 待认领 |
| [052 大小房与通路检查](.scratch/endless-rift-roadmap/issues/052-map-scale.md) | H | <img src="docs/board/progress.svg" alt="进行中" width="68" height="22"> | 待试玩 | 0/3 | Codex |
| [053 完整森林主题房](.scratch/endless-rift-roadmap/issues/053-forest.md) | H | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | [等 3 项前置](.scratch/endless-rift-roadmap/DEPENDENCIES.md) | 0/3 | 待认领 |
| [054 完整丛林主题房](.scratch/endless-rift-roadmap/issues/054-jungle.md) | H | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | [等 3 项前置](.scratch/endless-rift-roadmap/DEPENDENCIES.md) | 0/3 | 待认领 |
| [055 裂隙背景与光照修整](.scratch/endless-rift-roadmap/issues/055-rift-sky.md) | I | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | 可立即认领 | 0/3 | 待认领 |
| [056 统一界面视觉和选装页面](.scratch/endless-rift-roadmap/issues/056-ui-style.md) | I | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | 等前置 [045](.scratch/endless-rift-roadmap/issues/045-pad-loadout.md) | 0/3 | 待认领 |
| [057 战斗 HUD 信息层级](.scratch/endless-rift-roadmap/issues/057-hud.md) | I | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | 可立即认领 | 0/3 | 待认领 |
| [058 第八房结算与下一步](.scratch/endless-rift-roadmap/issues/058-summary.md) | I | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | 等前置 [043](.scratch/endless-rift-roadmap/issues/043-loop-choice.md) | 0/3 | 待认领 |
| [059 多种子路线自动回归](.scratch/endless-rift-roadmap/issues/059-run-simulation.md) | J | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | [等 5 项前置](.scratch/endless-rift-roadmap/DEPENDENCIES.md) | 0/3 | 待认领 |
| [060 八房与下一轮综合实机验收](.scratch/endless-rift-roadmap/issues/060-run-verification.md) | J | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | [等 14 项前置](.scratch/endless-rift-roadmap/DEPENDENCIES.md) | 0/3 | 待认领 |
| [061 自动校验发布包与回滚](.scratch/endless-rift-roadmap/issues/061-release-check.md) | J | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | 等前置 [060](.scratch/endless-rift-roadmap/issues/060-run-verification.md) | 0/3 | 待认领 |
| [062 多轮无尽难度与性能](.scratch/endless-rift-roadmap/issues/062-endless.md) | J | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | 等前置 [043](.scratch/endless-rift-roadmap/issues/043-loop-choice.md) | 0/3 | 待认领 |
| [063 特殊能力揭示未来路线](.scratch/endless-rift-roadmap/issues/063-foresight.md) | J | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | 等前置 [038](.scratch/endless-rift-roadmap/issues/038-branching.md) | 0/3 | 待认领 |
| [064 刷怪、击杀、强化和传送反馈](.scratch/endless-rift-roadmap/issues/064-combat-feedback.md) | J | <img src="docs/board/todo.svg" alt="未完成" width="68" height="22"> | 可立即认领 | 0/3 | 待认领 |

</details>
<!-- PROGRESS:END -->

## 待实机验证的 0.4.6

[源码](probes/RiftBossProbe-0.4.6/) · [试玩清单](release/RiftBossProbe-0.4.6/LIVE-VERIFY-CHECKLIST.md) · [离线证据](.scratch/endless-rift-roadmap/evidence/046-validation.md) · [独立实验台](tools/RiftLab/index.html)

先用测试角色打一房并退出，核对背包、余额和营地。装备和回城尚未通过实机验收。轻量版可在本机打开 HTML 验证碰撞和调整数值，战斗仍需二代。

## 上一测试版 0.4.5

[源码](probes/RiftBossProbe-0.4.5/) · [复测清单](release/RiftBossProbe-0.4.5/LIVE-VERIFY-CHECKLIST.md) · [离线验证](.scratch/endless-rift-roadmap/evidence/045-arena.md)

已处理围墙、贴边回拉和普通战斗超时，待玩家实机确认。仅限测试角色。主世界空白及装备、货币隔离风险仍在。

## 给新接手的 AI

1. 先看[版本和资料可用性](.scratch/endless-rift-roadmap/KNOWLEDGE.md)。已归档 [0.4.4 源码](probes/RiftBossProbe-0.4.4/) 和 [复现指引](ARCHIVE-044.md)。开发前请核对工作副本与实际安装版本。
2. 从看板选择可认领的工单，打开原文核对依赖、模型、验收和[开发约束](.scratch/endless-rift-roadmap/ROADMAP.md#开发约束)。优先保护测试角色和主世界。
3. 更新工单原文并刷新看板。继续使用当前 Git 仓库，避免复制多份互相矛盾的任务表。

## 首批工作

|方向|建议起点|
|---|---|
|游戏研究|[一代 Tower](.scratch/endless-rift-roadmap/issues/002-tower-evidence.md) · [二代索引](.scratch/endless-rift-roadmap/issues/003-game-index.md)|
|角色与回城|[基线快照](.scratch/endless-rift-roadmap/issues/005-character-baseline.md) · [主世界空白](.scratch/endless-rift-roadmap/issues/011-return-world.md)|
|场地与复测|[实机时间线](.scratch/endless-rift-roadmap/issues/001-live-telemetry.md) · [围墙](.scratch/endless-rift-roadmap/issues/012-stone-walls.md) · [怪物回中](.scratch/endless-rift-roadmap/issues/013-enemy-bounds.md)|
|独立试玩 P1|[技术验证](.scratch/endless-rift-roadmap/issues/016-lab-feasibility.md) → [白模走动](.scratch/endless-rift-roadmap/issues/017-lab-room.md) → [残血首领](.scratch/endless-rift-roadmap/issues/018-lab-boss.md)|

工单描述计划交付的行为。具体实现与试玩状态以对应工单的证据为准。
