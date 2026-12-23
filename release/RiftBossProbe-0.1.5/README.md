# RiftBossProbe 0.1.5 · 全自动离线采样（最多 3 轮）

仅用于 Minecraft Dungeons II 1.2.2.0 的**离线、单人、测试英雄**。进入可游玩的非菜单关卡后，无需打开 Mods 或点击任何按钮：Mod 自动预检、请求原生 Soul Witch、观察采样、清理所属目标、复查并在安全时进入下一轮。它不发送键鼠输入、不直接造成伤害、不击杀 Boss、不拾取或领奖。

> 当前部署：BlueprintLoader + Stage-A + `RiftBossProbe 0.1.5`。StageF 0.7.0 暂时不在 `~mods`，发布保留；详见回滚。

## 使用

1. 关闭游戏，运行 `Install.ps1 -Action Install`，再运行 `Install.ps1 -Action Verify`。
2. 启动游戏，进入离线测试英雄的空旷战斗地图。进入可游玩世界后不要再把角色停在原生敌人旁。
3. 不需要打开 Mods。HUD/Toast 会显示 `AUTO round 1/3 armed`、原生生成和采样结果，之后可切回其他程序。
4. 最多自动跑 3 轮。任何安全门失败会停止本关卡实例的自动测试并保留原因；重开本关卡或重新进图后，新实例会重新开始。
5. 可选的手动控制：在 Mods 齿轮页点「停止自动测试并清理当前目标」或「重新开始一次自动测试会话」。重启只允许在上一次会话已结束、清理复查不处于 `valid`、无待复查且没有遗留 ticket 时执行。

## 自动状态机与安全门

| 阶段 | 条件与行为 |
|---|---|
| 自动发现 | 每 0.25 秒只读检查：`IsStandalone && !IsSplitScreen`、本地 PlayerController、`WorldStateSubsystem.GetCurrentState()==InGame`、非空且不以 `Menu` 开头的 `World.LevelName`、有效本地英雄及 `Health`。稳定 1 秒才进入预检。 |
| 预检 | 3 秒内约每 250ms 读一次同一英雄的 HP，要求有效、稳定、未下降、且不低于本会话初始 HP 的 50%。准备导出 `ready` 失败则不生成。 |
| 自动生成 | 仅固定请求 `SW.Mob.Witch.Type3`，沿用 0.1.4 已验证的 `RequestSpawnActorBP → OnPostConstruct/DeprecatedActorSetup → OnPostSpawn` 路径。8 秒没有成功回调停止且不自动重试；晚到回调仍会清理该 ticket 的精确 actor。 |
| 观察采样 | 每 250ms 记录 Boss/Hero HP 首值/最低/末值、有效计数、可选中与敌对是否曾为 YES；不攻击。首次 Hero HP 下降超过 0.05、死亡游戏消息或满 5 秒即清理。 |
| 清理 | 只解绑并销毁本 Mod 持有的 ticket 和精确 actor：`DeprecatedActorTeardown → IsValid → K2_DestroyActor`，不使用范围扫描或全场景清场。 |
| +1 秒复查 | 无论是否发出清理都会导出 `valid` 或 `invalid`。`valid` 时对同一 actor 再发一次清理，但**不进入下一轮**，会话 `HALTED`。 |
| 4 秒隔离 | 清理复查必须为 `invalid` 且 `Issued>0`。隔离期每 250ms 要求同一英雄存活、有效、无再次掉血、仍为同一单人 InGame 环境、HP 不低于会话初始值 50%。失败原因含 `post-audit-drop`、`post-audit-hero-hp-invalid`、`hero-hp-low`、`post-audit-*` 上下文丢失等，全部停止。 |
| 下一轮 | 只有隔离期完整通过才自动武装下一轮；最多 3 轮，最终导出 `done`。不满足则导出 `halt` 或预检 `fail`，绝不再生成。 |

`hero-drop` 只表示观察到英雄 HP 下降，**不证明伤害来源或真实敌对击杀链**。`post-audit-drop` 是清理后的继续掉血；本次实机出现过，Mod 按设计停止而未再开下一轮。

## 导出与后台分析

每个事件是 `Dungeons2/Saved/Logs/RGP015_<session>_<round>_<phase>_<reason>_...png`：引擎写入的空白 2×2 渲染目标载体，数值只在文件名；不采集屏幕、剪贴板、网络或玩家数据。`phase` 为 `ready/end/valid/invalid/fail/halt/done`。文件名含 21 个下划线字段，保留 Boss/Hero 首低末与计数、可选中/敌对、清理次数、查询状态、毫秒数，并新增轮次。

只读分析：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Read-Rift.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\Read-Rift.ps1 -WatchSeconds 3600
```

默认读取 `%LOCALAPPDATA%\Dungeons2\Saved\Logs`，输出到 `results\`：

- `events.csv`：所有有效 RGP015 事件，忽略 0.1.4 的 RGP014 与损坏/非法文件名。
- `summary.csv`：按会话/轮次汇总，含 `Verdict= CLEAN-AUDIT / UNSAFE / NEEDS-REVIEW / BLOCKED / INCOMPLETE / ...`、`Audit`、`NextRoundStarted`。
- `sessions.csv` / `analysis.json` / `analysis.txt`：会话级完成、停止、安全违规与人工复核结论。

分析器会把以下情况标为 `UNSAFE`：清理后仍 `valid`、下一轮出现在同轮 `invalid` 审计之前、或上一轮已结束却没有审计即开始下一轮；发出清理但缺少复查则标 `NEEDS-REVIEW`。`COMPLETED` 需有 `done`，且所有已开始轮次都有 `end + Issued>0 + invalid`。解析规则只读文件名/元数据，不读 PNG 内容。

## 测试期间静音游戏进程（独立工具）

`GameAudio.ps1` 用 Windows 每应用音频会话接口，只切换 `Dungeons` / `Dungeons-WinGDK-Shipping` 进程的静音标志，不改系统总音量，也不属于 Mod 代码。游戏运行时：

```powershell
.\GameAudio.ps1 -Action Mute
.\GameAudio.ps1 -Action Status
.\GameAudio.ps1 -Action Unmute
```

可用 `-ProcessId` 精确指定。实机联调时曾将 PID 12136 从 `MUTE=False, VOLUME=1` 切到 `MUTE=True` 再恢复为 `False`。测试结束/关闭游戏前应执行 `Unmute`。游戏关闭后没有活动会话可改，本工具不修改注册表或系统静音。

## 2026-12-20 实机联调（0.1.5 beta）

环境：真实 MCD2 1.2.2.0；游戏由 AI 启动，仅在标题「按任意键」处按了一次 Enter；之后没有打开 Mods、没有点击开始或发送战斗输入，自动流程自行启动。游戏进程音频在测试期间静音，关闭前恢复。

实际会话 `a1c97b9843376c2ed3f393bf378c9dab`（日志本地时间 15:33:38–15:33:54，`results/` 为这次原始日志的只读分析）：

- R1：`ready` 后原生回调 `BP_Witch_SoulStated_…` 成功；`Boss HP 1000/1000/1000 (21 有效)`、`Hero 100/100/100`、`TARGETABLE YES`、`HOSTILE YES`；5043ms 后 `timeout`，`Issued=1`；+1.001s `invalid`，随后自动武装 R2（复查后约 7.07 秒，含 4 秒隔离和 3 秒预检）。
- R2：再次自动请求并原生生成；1508ms、7 个样本内英雄 `100 → 97.60598`，自动 `hero-drop` 并清理，`Issued=1`，+1.001s `invalid`；紧接着在隔离的首次读数发现仍继续掉血，导出 `halt/post-audit-drop`，**没有启动 R3**。
- 后台结论：`HALTED / post-audit-drop`，开始 2、结束 2、清理确认 2、`ValidAudit=0`、`MissingAudit=0`、`GateViolations=0`，英雄仍存活；游戏窗口响应正常并已正常关闭。

证据：`evidence/stageG015-live-round1-audit-round2.png`、`evidence/stageG015-live-halted-post-audit-drop.png`、`evidence/stageG-live015-analysis.log`、`release/RiftBossProbe-0.1.5/results/*`。这里只声明自动触发、原生生成/可选中/敌对读数、R1→R2 自动推进、掉血清理、无效复查及掉血安全停止；未声明击杀、奖励、召唤物/毒云清尽或存档隔离。

## 验证边界

- **已通过**：Release 编译（0 errors，37 条 SDK/可空性警告）；48 项对真实 C# 方法的模拟断言；后台解析器对 C# 生成标记与迁移场景的往返/恶意文件名/围栏检查；安装器隔离、拒绝覆盖、篡改保护、卸载保留旁路 Mod。
- **模拟通过，实机未出现**：3 轮全部 `COMPLETED`、生成失败、生成超时晚到回调、清理后 `valid`、上下文失配、低于 50% HP。这些分支只在 `tests/Auto015.ps1` 的 UE 模拟对象中验证。
- **实机未验证/不在本版范围**：Boss 可被玩家攻击/击杀、奖励或任务、召唤物（蜘蛛/毒云）是否一并消失、永久存档副作用、自动切关/自动重启、全流程无头/独立虚拟机。清理只针对本 Mod 的 ticket/主 Boss actor。
- **写盘说明**：本版没有主动写背包/任务/货币/存档，但 SDK 自动生成的 NeoRune Mark/Trail 仍带 `SaveGameToSlot` 字符串，不能声称“全系统零写盘”。本版不杀死 Boss、不领奖，安全隔离门 S 仍未通过。

## 构建、校验与回滚

- 源码：`probes/RiftBossProbe-0.1.5/ModActor.cs`、`RiftBossProbe.csproj`（NeoRuneExtended.Sdk 1.2.0，.NET 10）。
- payload：`RiftBossProbe_P.pak` SHA-256 `564c175ac213af8be49e0e281b9ee60570e8e7a642f9fa3bd0f018f738ae4443`；`.ucas` `9dc32b0eb7f77fba659e2240f8a75ab98c1ad5d7786817b19251d3c24e92a14d`；`.utoc` `99dd8e2d77134d6ac3564203f98f953d46266004d795b50a3d6b6f5416e3bfd7`。
- `Install.ps1 -Action Verify` 只校验三件套与 receipt；`Install/Uninstall` 都拒绝游戏运行中操作，只管理 `~mods\RiftBossProbe`，卸载前核对哈希，不动旁路目录。
- 回滚：正常关闭游戏 → `release\RiftBossProbe-0.1.5\Install.ps1 -Action Uninstall` → 用原交接工作区的 `takeover\release\EndlessRiftStageF-0.7.0\Install.ps1 -Action Install` 恢复 StageF → 两个 Verify。保留 BlueprintLoader 与 Stage-A；StageF 原发布包不在本工作目录复制，按交接 SHA 清单核验；若只想停止自动采样，可先卸载 0.1.5 而不重装 StageF。
