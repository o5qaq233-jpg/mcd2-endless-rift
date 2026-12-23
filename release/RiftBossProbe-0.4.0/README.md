# Endless Rift 0.4.0 (RiftBossProbe-0.4.0)

- **维度切换重构**：彻底移除 Z=50000 高空悬浮，改用地下隔离维度坐标 (-600000, -600000, -18000) + 引擎原生 APlayerCameraManager.StartCameraFade 渲染管线淡入淡出 + RiftTransitionOverlay + 物理 RiftCage 硬空气墙。
- **游戏内可交互 UI**：基于 ModMenu + GameUI.Open(..., GameLayers.InGameMenu) 实现开局选装菜单（RiftLoadoutMenu：破阵者/巡林客/引雷师/兽群守望者/直接进入）与过关三选一强化卡/商人/双门路线菜单（RiftRewardMenu）。
- **真实普通野怪波次与 Boss 分层**：R1–R3、R5–R7 刷新成群普通野怪（僵尸/骷髅/蜘蛛/掠夺者/卫道士/苦力怕/洞穴蜘蛛/史莱姆/尸壳等），仅 R4（SW.Mob.Witch.Type3）与 R8（SW.Mob.SupremeEvoker，失败自动回退 SW.Mob.Witch.Type3）出 Boss。
- **安全平地中心刷怪与双向防跌落**：8 邻点严格平坦中心探测，敌人全部刷在 RiftCage 安全内圈（半径 ≤460cm）且经 LineTraceSingle 确认脚下有实体地面；TickArenaContainment 同时守护英雄与存活敌人不越界不掉虚空。
