# 无尽裂隙 · Endless Rift

《我的世界：地下城 II》肉鸽 Mod。开发工作分为游戏本体、RiftLab 独立试玩、三维搭建器和两代游戏资料整理。

**从 [中文任务看板](.scratch/endless-rift-roadmap/TASKBOARD.md) 开始** · [协作说明](.scratch/endless-rift-roadmap/README.md) · [当前规则](.scratch/endless-rift-roadmap/ROADMAP.md) · [模型分配](.scratch/endless-rift-roadmap/MODEL-ROUTING.md) · [资料与资产索引](.scratch/endless-rift-roadmap/KNOWLEDGE.md) · [阻塞关系](.scratch/endless-rift-roadmap/DEPENDENCIES.md)

<!-- PROGRESS:START -->
## 项目总进度（GitHub Actions 自动刷新 · 0 Token）

<picture>
  <source media="(prefers-color-scheme: dark)" srcset=".scratch/endless-rift-roadmap/assets/progress-dark.svg">
  <source media="(prefers-color-scheme: light)" srcset=".scratch/endless-rift-roadmap/assets/progress-light.svg">
  <img alt="无尽裂隙项目总进度条" src=".scratch/endless-rift-roadmap/assets/progress-light.svg" width="100%">
</picture>

![已完成](.scratch/endless-rift-roadmap/assets/badge-cat-done.svg) **10 张**（15.6%） · ![进行中](.scratch/endless-rift-roadmap/assets/badge-cat-progress.svg) **30 张**（46.9%） · ![未完成](.scratch/endless-rift-roadmap/assets/badge-cat-todo.svg) **24 张**（37.5%） · [打开完整三色任务看板 →](.scratch/endless-rift-roadmap/TASKBOARD.md)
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
