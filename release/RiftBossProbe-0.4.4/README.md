# 《无尽裂隙》RiftBossProbe 0.4.4

纯原生 3 文件 Mod 载荷（`RiftBossProbe_P.{pak,ucas,utoc}`，零外部 `.umap` 依赖）。

## 0.4.4 五大核心升级
1. **真动态 NavMesh + 原版 StateTree 走位路线（#1 & #5）**：
   - 坐标迁至 `(0, 0, +9500)`（精准落入 `Overworld.umap` 原点 `ANavMeshBoundsVolume [-2900..+11100]` 内部，同时高出地面 95m、远高于 `KillZ=-6400`），并开启 `ARecastNavMesh.RuntimeGeneration = Dynamic` + `UDungeonsNavModifierComponent(UNavArea_Null)` 掩体挖孔。
   - 通过 GAS `ATR_AIBehavior`（5000cm 全房索敌 / 360° 视野）+ `USWAIPerceptionComponent` 唤醒原版 `SW.State.AI.Aggro.Aggressive`，NavMesh 就绪后 100% 把移动还给原版 StateTree（近战包抄绕侧、骷髅后撤横移、原版游荡路线）；未就绪兜底亦升级为 2D 障碍物绕角寻路。
2. **掩体彻底拦截箭矢/蛛丝 + 禁止跳上掩体（#2）**：
   - 全部掩体强制 `ECC_WorldStatic` + 全通道 `ECR_Block`（含 `ECC_GameTraceChannel9`）+ **`SetGenerateOverlapEvents(true)`**（命中 `BP_Projectile` 与 `BP_SpiderWebProj` 的 Overlap 地形销毁链路）；
   - 掩体高度升至 `420–520cm` + `CanCharacterStepUpOn = ECB_No` + `WalkableSlope_Unwalkable`，彻底阻止跳跃登顶逃课。
3. **对标一代高塔（Tower）+ 二代原版怪物血量曲线（#3）**：
   - 取消无差别 120 HP 覆盖：读取二代各怪原生 `ATR_Health.HealthMax`（骷髅 7 / 僵尸 8 / 蜘蛛 15 / 苦力怕 17 / 掠夺者 20 / 卫道士 25），R1 为 `1.00×` 纯原版血量，R2–R7 按官方 `CT_GlobalDifficultySettings` 平滑递进至 `2.25×`，R4 中段 Boss 改用原版精英女巫 `SW.Mob.Witch`。
   - 4 流派开局改为一代高塔白板 3 件起手 + `1.0×` 公平倍率，通过过关选卡「战备补槽」与铁匠逐步成长；同时修复 0.4.3 `pets0`（显式补装 `Talisman.Slot1..3`）。
4. **3 层裂隙深渊包围盒 + 官方维度光影隔离（#4）**：
   - 在 `AKillBlockVolume` 下沿 `-780` 以下构建 5 面不透明无光照深渊外盒（`M_SolidColour_Unlit`，`50,000×50,000`）+ 裂隙星海（`MI_RiftPortal`）+ 深渊雾幔（`MI_RiftFog`），100% 物理遮断下方主世界；
   - 进图动态挂载官方 `ABlendableLightingVolume`（`SW.Lighting.DeepDark.Amethyst` / Boss 房 `SW.Lighting.DeepDark`）切换天空盒与深渊光照，退图销毁即 100% 无损还原主世界。
5. **卡牌式横向 UI 与独立装备库零污染**：保留 5 张横向流派卡牌、3 张横向强化卡（单选锁定）与 2 张并排选门卡；退图 100% 还原原装与绿宝石。
