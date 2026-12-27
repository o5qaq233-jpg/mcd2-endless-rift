# 0.4.7 视觉背景、战斗 HUD 与视听反馈离线验证（055 / 057 / 064）

[0.4.7 掉落/敌群/首领验证](047-loot-roster-boss.md) · [0.4.7 源码目录](../../../probes/RiftBossProbe-0.4.7/) · [专项单元测试](../../../tests/Auto047VisualHudFeedback.ps1) · [八房集成测试](../../../tests/Auto047Integration.ps1)

> 本次增量落盘在 `probes/RiftBossProbe-0.4.7/`（未改动 `0.4.6` 基线目录），仅执行离线 `.NET 10` Release 编译与模拟仿真回归；**未启动游戏、未模拟输入、未触碰真实存档**。`055`、`057`、`064` 均置为 `playtest`，待玩家在测试角色二代实机验收。

## 交付变更总览

| 工单 | 新增/修改文件 | 核心实现 | 实机仍须验证 |
|---|---|---|---|
| 055 | `RiftAtmosphereGuard.cs`、`RiftArenaBuilder.cs`、`ModActor.cs` | 将深渊背景升级为 **6 面无缝重叠包围盒**（520m 底板 + 4 面 2000cm 重叠护角围墙 + `floorZ + 11500` 顶部天穹封盖），星海/雾幕/底板层间距 `>= 150cm` 防 Z-fighting；所有背景严格 `NoCollision`/`NoNav`/`NoShadow`；暗角上限收紧至 `<= 0.36` 保护敌人地面预警可读性；列表追踪全部光照/后处理体积并在退图彻底关闭销毁，导出 `RGATM047_*` 遥测 | 四边/高低视角与切房瞬间是否零主世界穿帮与闪烁、地面预警亮度观感、连续进出 3 次主世界光照与镜头复原 |
| 057 | `RiftHudFormatter.cs`、`ModActor.cs`（`RiftBossProbeHud` + `UpdateHud`） | 按房型区分目标（战斗房/限时挑战/第 4 房中段首领/第 8 房终局首领/选装/选卡），**普通战斗房隐藏无关倒计时**；大数值自动紧凑格式化（`15.0万`/`9亿+`）与 68 字符中文截断，顶部 `Y=88` 紧凑 2 行布局保留原版血条与提示空间；新增 `ToggleHudDebug` 按钮默认隐藏调试行；离场 `ReleaseRoom` 强制 `HideHud()`，重入严格单实例无重复面板 | 实机各房型 HUD 目标可读性、中英文/大数值不溢出、不遮挡原版血条与提示、连续进出零叠影 |
| 064 | `RiftFeedbackDirector.cs`、`ModActor.cs` | 统一接管 **刷怪（Spawn）/ 击杀（Kill）/ 强化（Upgrade）/ 传送（Teleport）** 四类事件；按唯一 `EventKey` 严格去重防重复触发；多怪同屏限制并发上限（VFX≤3 / 音频≤3）与最小触发间隔并阶梯衰减并发密度；刷怪预警缩放限 `<= 0.92` 不遮挡攻击范围；**修复 003 查出的 `SpiceWood` → `Spicewood` 小写规范音频路径**；新增 `ToggleFeedbackMute` 静音开关且静音保留视觉提示；资源缺失自动降级记录 `DegradedFallbacks`；切房/离场调用 `StopAllFeedback` 销毁活跃粒子并 `StopPlayingID` 停止残余声音，导出 `RGFB047_*` 遥测 | 实机四类视听辨识度、多怪同屏不爆音不糊屏、静音仍保留清晰视觉提示、切房退图声音与粒子立刻停净 |

## 已实测通过的离线验证

1. **真实 `.NET 10 + NeoRuneExtended.Sdk 1.2.0` Release 编译与字节码打包**：
   - 命令：`dotnet build probes\RiftBossProbe-0.4.7\RiftBossProbe.csproj -c Release --nologo`
   - 结果：**0 错误**（152 条既有基线可空性/未用字段警告），已通过 `NR0001` 常量路径校验与全部 UE 绑定签名检查。
2. **055 / 057 / 064 专项回归**：`powershell -ExecutionPolicy Bypass -File tests\Auto047VisualHudFeedback.ps1` → `AUTO_047_VISUAL_HUD_FEEDBACK_OK`（同时校验无大写 `SpiceWood` 残留与顶盖存在）。
3. **0.4.7 原有单测与八房端到端集成测试**：
   - `tests\Auto047.ps1` → `AUTO_047_UNIT_OK`
   - `tests\Auto047Integration.ps1` → `AUTO_047_INTEGRATION_OK`（完整包含 3 个新模块跑通 4 套 8 房场景）
4. **0.4.6 基线零破坏回归**：`tests\Auto046.ps1` → `AUTO_046_OK`

## 玩家二代实机最简短测清单（仅测试角色）

1. **进裂隙观察 055 + 057**：确认顶部 HUD 仅 2 行、无无关倒计时、不遮原版血条；沿四边绕行并切房观察无主世界穿帮与闪烁，地面敌人预警清晰。
2. **观察 064 四类反馈与静音**：刷怪、击杀、领强化卡、进出传送各触发清晰且多怪同屏不爆音；点一次 `ToggleFeedbackMute` 静音后再触发确认仍保留视觉提示；点一次 `ToggleHudDebug` 确认调试行可独立显隐。
3. **连续进出裂隙 2 次**：退回主世界确认光照、镜头恢复原状且 HUD 无重复叠影，回传 `RGATM047_*` 与 `RGFB047_*` 标记文件名。
