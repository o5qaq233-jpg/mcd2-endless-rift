# Endless Rift 0.4.2 (RiftBossProbe)

1. 主战场切换为 8 房间平坦白模 RiftCircuit8（坐标 (0, 0, +18000)，位于世界导航 XY 域内且高于 KillZ=-6400），8 关依次切换 8 个独立房间，彻底告别地形起伏误判地图外。
2. 双层 AI 寻路修复：进房刷新 ANavMeshBoundsVolume + RegisterNavigationInvoker，并以 AIController.MoveToActor 按近战追击/远程拉扯驱动兜底，修好僵尸/骷髅站桩不走路。
3. 独立肉鸽装备系统 RiftArmory（全 12 槽含 3 个宠物护符槽 Talisman）：支持“复制自带装备进裂隙”与 4 套全实体制式套，退出或崩溃重登自动还原原装、通过 TrySalvageItems + SetItemStackCount(0) 清理临时件（含不可分解宠物护符），并同帧回滚 ATR_Currency.Emeralds 实现零刷钱、里外彻底隔离。
4. 12 预设点 3 区 Roguelike 多波次刷怪（普通关左门 2 波/右门 3 波，第 1 波前场迎敌、第 2/3 波侧翼与后排分散不重叠）+ 二代原生刷怪特效（GameplayCue.SW.HandleOnSpawnEffects + NS_GenericMobSpawn + sfx_mob_spawn_medium/large_Play）。
5. 选卡界面严格单次锁定（选完即隐藏三张卡按钮并显示锁定与倍率变化），并移除裂隙模式下导致切关不刷怪的 unsafe-drop / cleanup-still-valid 误熔断。
