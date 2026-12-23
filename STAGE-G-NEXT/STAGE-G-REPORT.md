# Stage G 实验报告

## 00 · 0.1.1 基线
假设：原交接与当前部署一致。交接 SHA256SUMS 逐项复核无差异。14:01:18 外部 Dungeons 会话仍在，未操作。
旧证据见 STAGE-G-HANDOFF/evidence/20261220-stageF-bossprobe011-soulwitch-a.png。英雄显示 0，敌对与可选中未知。旧逻辑还可能把读取失败判作死亡。
本机 1.2.2.0 dump 和 StageF ModActor.cs 1181–1197 支持按名称查询。下一步独立构建，不写游戏目录。部署记录见 evidence/stageG-baseline.txt。

## 01 · 0.1.2 构建 01
假设：本机缓存可直接编译。实际：沙箱无法读取 NuGet 配置，MSB4236，未进入源码编译。
证据 evidence/stageG-build01.log。下一步仅改变构建权限。Stage-A 和 F Verify 均通过。

## 02 · 0.1.2 构建 02
假设：权限修正可解析本机 SDK。实际 Release 成功，24 条可空性警告，0 错误。未安装。
证据 evidence/stageG-build02.log 与 release/RiftBossProbe-0.1.2/SHA256SUMS.txt。打包时通配符多匹配 neorune.json，改按旧版三件套文件名取件。下一步模拟采样和安装隔离测试。

## 03 · 0.1.2 模拟采样
假设：缺属性或 found=false 不影响敌对查询，读数中断不会产生虚假伤害。tests/Sample.ps1 提取实际 C# 方法，以模拟 UE 对象运行，7/7 通过。
证据 evidence/stageG-sample.log。仅覆盖 C# 分支，不代表蓝图转换或引擎行为。下一步测发布脚本。

## 04 · 0.1.2 隔离部署
假设：只管理自己的三件套。tests/Deploy.ps1 在临时目录模拟进程存在/不存在，执行原安装脚本。安装、Verify、卸载、旁路目录保留通过，运行中安装、重复安装与篡改后卸载均被拒绝。
证据 evidence/stageG-deploy.log。未安装到游戏。下一步检查生成包和实机条件。

## 05 · 0.1.2 测试部署
假设：两套 HUD 可能干扰观察。游戏退出后发现 F 与新探针同时存在，均 Verify 通过。已核对 F 发布包三件套用于恢复，仅临时卸载 F。Stage-A、探针复验通过。
证据 evidence/stageG-switch.log、evidence/stageG-post-switch.log。下一步仅离线测试英雄截图确认 Soul Witch 双方 HP、目标与敌对，禁止击杀。测试结束关游戏，卸载探针，再安装并 Verify StageF 0.7.0。
当前 A0 实机待测，G1 仅旧版证据，G2–G5、S 未过，A5 No-Go。切关与场景未测。

## 06 · 0.1.2 用户完成操作后的日志检查
假设：后台可回读本轮。实际：Dungeons2/Saved/Logs 无匹配 .log，Saved/SaveGames 不存在。ModActor.cs 的 Say 仅用 GameUI.Toast，UpdateHud 只更新控件；NeoRune Log.Write 会写存档槽，本版未调用。
证据见 probes/RiftBossProbe-0.1.2/ModActor.cs 与本机 NeoRuneExtended.Sdk/src/GameUI.cs、Log.cs。游戏进程 56412、60812 仍在。未读取屏幕，未取得 HP 或敌对值，不能判定 A0。下一步收集可见文字，退出游戏后恢复 F。

## 07 · 0.1.2 非击杀实测补录
假设：原生 Boss 能再次生成并主动攻击。玩家确认出现、主动攻击，随后英雄死亡。证据 evidence/stageG-player-observation.txt（单次口述，未独立核验实例、致死来源或死亡回调）。
G1 有本轮目击，G2 有主动攻击行为证据。双方 HP、Targetable、Hostile 均未知，A0 尚未通过。英雄死亡不能证明 Boss 可受伤、可击杀或已清理。G3–G5 和 S 未过。
不重复本轮。下次先验证脱离战斗后可读的采样摘要，再考虑受击测试。进程尚在，暂不切换部署。

## 08 · 恢复 StageF 0.7.0
复查游戏已退出。0.1.2 校验后卸载，原 StageF 重新安装，StageF 与 Stage-A 三件套哈希及回执均通过。证据 evidence/stageG-restore.log。
当前部署 BlueprintLoader、EndlessRift、EndlessRiftStageF。仅恢复模组部署，未操作英雄存档。下一步先改进离线读数留存。

## 09 · 0.1.3 构建及摘要模拟
假设：累计有效读数、独立保存死亡消息能避免结算覆盖。构建通过，24 警告 0 错误。13 项 C# 模拟通过，包括失读、有效零值、死亡消息、复看与重置。证据 evidence/stageG-build013.log、stageG-review013.log。
本轮为非击杀采样，首次测到英雄下降或满 5 秒即请求清理，未实测。下一步验证实际结束分支、发布与卸载。

## 10 · 0.1.3 结束分支
模拟引擎并提取实际采样、观察 Tick 分支、死亡回调和结束方法。18/18 通过。3.5 秒未提前退出，5 秒仅清理一次，掉血后迟到死亡事件不会重复清理，先收到死亡消息不捏造 HP0，目标无效不判死。证据 evidence/stageG-end013.log。
下一步核对蓝图资源和部署，未验证真实引擎清理。

## 11 · 0.1.3 发布与部署
蓝图资源包含复看入口和结束原因。隔离安装、Verify、拒绝运行中或重复安装、篡改保护、回滚均通过。游戏退出后已在真实目录安装验证探针，临时卸载 F，保留 Stage-A 和 BlueprintLoader。
证据 evidence/stageG-assets013.log、stageG-deploy013.log、stageG-switch013.log 和 release/RiftBossProbe-0.1.3/SHA256SUMS.txt。下一步非击杀实机读取战后摘要，确认复看、可读性及丢失情况。摘要仅驻留当前实例。英雄仍可能死亡。实测后正常退出并回滚 F。

## 12 · 0.1.3 后台运行条件
假设：当前桌面可独立驱动游戏且不抢输入。实际：computer-use/docs/api.md 指明输入自动激活目标窗口，explorer 仅会话 1，未发现现成独立虚拟机。takeover/STATUS.md 的 -nullrhi 先例限编辑器蓝图验证。未启动游戏，未发送任何输入。0.1.3 Verify 通过。
下一步仍需在独立环境或用户自行操作下做实机测试。当前 0.1.3 保持部署。

## 13 · 0.1.4 构建 01
SDK Http.cs 明示 1.2.2.0 无请求插件，Log.cs 使用存档槽。改用引擎 KismetRenderingLibrary 的空白 2×2 渲染目标，将只含枚举和数字的标记写入项目 Saved/Logs。没有采集游戏画面或剪贴板。初查本机 Dungeons2/Saved/Logs 存在，RGP014 标记 0。
构建 01 通过（25 警告、0 错误），见 evidence/stageG-build014-1.log。实际游戏是否能导出未知。下一步补足等待生成期间的死亡处理、初次采样与延时校验，然后离线联测。

## 14 · 0.1.4 构建 02
假设：生成等待期的死亡或手动停止必须等回调才能清理。加入 pendingStop、上下文保护、计时和相邻预检读数检查。构建 02 通过，25 条警告，0 错误，见 evidence/stageG-build014-2.log。若生成完全超时或失去回调，仍不能证明无残留。下一步联测。
## 15 · 模拟时钟排查
tests/Auto.ps1 首轮在 automatic observation and audit queued 断言失败。预检跑到 3 秒，测试却向 Tick 传 0.25 秒的绝对时刻，未到 nextPoll 3.25。仅修测试时刻，探针构建不变。证据见本段及 tests/Auto.ps1。

## 16 · 0.1.4 联测与打包
时钟修正后 27/27 模拟通过，C# Marker 输出用于 tests/Reader014.ps1 回读，覆盖无效名、分组、部分记录和目标复查。隔离安装、回滚、篡改保护通过。见 evidence/stageG-auto014-2.log、stageG-reader014.log、stageG-deploy014.log、stageG-assets014.log。测试值不算实机。
注意修正此前“未写存档”的笼统表述。0.1.2 至 0.1.4 资产均有 SaveGameToSlot 引用。SDK 1.2.0 src/Trail.cs 声明启动或 UI 操作可自动写 NeoRune_RiftBossProbe_Trail 独立槽。新遥测未调用日志存档或英雄写接口，不能据此断言引擎无持久化副作用。S 未通过。

## 17 · 0.1.4 实际部署
退出状态下校验旧探针、卸载 0.1.3、安装 0.1.4。探针与 Stage-A Verify 通过。证据 evidence/stageG-switch014.log。StageF 仍暂时停用，发布包原样保留。
2026-12-20 15:16:12 本机启动限时监听，PID 54236，计划 17:16 自动结束。3 秒一次，仅匹配 RGP014 文件。起始零记录，见 evidence/stageG-watch014.log 和 .err。会话结束后仍可离线重读。默认表在 release/RiftBossProbe-0.1.4/results。未启动游戏、发送输入或截屏。
下一步真实自测后核对 end 和 1 秒复查。预检失败优先定位 heroLookup 或导出，不能以空记录证明失败原因。退出游戏后卸载测试版并恢复 StageF。

## 18 · 0.1.4 真实导出补录
用户随后在 0.1.4 实际自测，`Dungeons2/Saved/Logs` 生成 3 个 RGP014：`ready`、`end/hero-drop` 1512ms、`invalid`。后台 Read-Rift 读回 Hero 100→90.124664、Boss 1000/1000/1000、TARGETABLE YES、HOSTILE YES、Issued=1。它证明 0.1.4 路径的导出、后台读取、首次掉血清理与 +1s 无效复查已在真实引擎落地；Boss 可被击杀/奖励隔离仍未测。

## 19 · 0.1.5 自动状态机
用户要求继续 0.1.5：进入战斗地图后无需 Mods 自动检测、自动生成/观察/采样/清理、自动导出并仅在安全时下一轮。新增独立源码 `probes/RiftBossProbe-0.1.5/ModActor.cs`，不覆盖 0.1.4。默认最多 3 轮；自动发现门读 `IsStandalone&&!IsSplitScreen`、`WorldStateSubsystem.GetCurrentState()==InGame`、非空非 Menu 关卡名、有效本地 controller/hero/Health，稳定 1 秒；预检仍 3 秒且 HP 不低于会话初始 50%。
每轮首次 HP 下降或 5 秒后只清理自己 ticket 的 Boss；+1s 必须 `invalid` 且 Issued>0 才进入 4 秒隔离；隔离期持续有效、稳定、≥50% 才自动下一轮；`valid` 复查会再发一次清理但永久 HALT 本实例，绝不下一轮；生成超时/失败不重试，晚到回调也会清理精确 actor；提供手动 Stop/Restart（Restart 须终态、无待复查且上次 Audited invalid）。导出新协议 RGP015（带轮次、21 字段），0.1.4 的 RGP014 不混入。

## 20 · 0.1.5 自动测试和后台解析
`tests/Auto015.ps1` 直接编译真实 `ModActor.cs` 并注入 UE 模拟对象，48 条断言通过（`evidence/stageG-auto015.log`），覆盖：不点 Mods 仅靠 dwell+preflight 自动请求；7 类环境门全部阻断；缺导出不生成；3 轮 timeout→end→invalid→quarantine→下一轮→done；完成态再点 Restart；首次掉血清理并稳定进入 R2；隔离晚期再次掉血 HALT；清理后仍 valid 则重试+停止；生成超时及晚到回调清理；生成中/观察中死亡；HP<50% 拒绝下一轮；手动停止/重启；缺查询不会把敌意/伤害/死亡读成 0。
`release/RiftBossProbe-0.1.5/Read-Rift.ps1` 升级为 RGP015 只读解析，输出 `events.csv/summary.csv/sessions.csv/analysis.json/analysis.txt`，显式把 valid 审计、无审计就下一轮、重复记录标为 UNSAFE/NEEDS-REVIEW。`tests/Reader015.ps1` 通过：以真实 C# 导出的 39 个文件名 fixture 往返、拒绝损坏/旧协议、验证 3 轮 COMPLETED、post-audit-drop HALTED、valid UNSAFE、gate violation、missing audit、BLOCKED、NEEDS-REVIEW（`evidence/stageG-reader015.log`）。

## 21 · 0.1.5 构建/发布/部署
Release 最终构建 0 errors / 37 warnings（SDK nullability/可空性；`evidence/stageG-build015-final.log`），payload SHA：pak `564c175a…ae4443`、ucas `9dc32b0e…92a14d`、utoc `99dd8e2d…e3bfd7`（全值见 release SHA256SUMS）。retoc 解包确认 9 资源，含 RGP015/BossStop/BossRestart/GetWorldSubsystem，不含 OpenLevel/Input.OnKey/SetNumericAttributeBase/GiveAbility/CopyToClipboard；仍有 SDK 生成的 SaveGameToSlot 字符串（`evidence/stageG-assets015.log`）。
`tests/Deploy015.ps1` 通过运行中/重复安装拒绝、校验、篡改保护和回滚旁路不变（`evidence/stageG-deploy015.log`）。真实目录：先 Verify 0.1.4→Uninstall→Install 0.1.5→Verify，均通过（`evidence/stageG-switch015.log`）；现部署 BlueprintLoader + Stage-A + RiftBossProbe 0.1.5，StageF 发布保留但暂不在 ~mods，游戏已正常关闭。

## 22 · 0.1.5 真实自动联调
AI 启动真实 MCD2 1.2.2.0，在标题按一次 Enter 后未再发送任何游戏输入，也未打开 Mods。会话 `a1c97b9843376c2ed3f393bf378c9dab` 于 15:33:38.958 自行导出 R1 `ready`；引擎原生回调生成 Soul Witch，21 次有效样本 Boss 1000/1000/1000、Hero 100/100/100、TARGETABLE YES/HOSTILE YES；5043ms timeout 后 Issued=1，15:33:45.114 导出 invalid；15:33:52.183 自动 R2 ready（复查后约 7.07s，含隔离+预检），无人工点击。R2 再次原生生成，1508ms、7 样本后 Hero 100→97.60598，自动 hero-drop 清理，15:33:54.791 audit invalid；隔离随即读得仍继续掉血，15:33:54.809 导出 halt/post-audit-drop，没有 R3。游戏保持响应后正常关闭，之前已恢复音频静音标志。
证据：`evidence/stageG015-live-round1-audit-round2.png`（R1 审计后 R2 自动武装）、`stageG015-live-halted-post-audit-drop.png`（HALTED 画面）、`stageG-live015-analysis.log`；原始 7 个 RGP015 已由 0.1.5 Read-Rift 解析到 `release/RiftBossProbe-0.1.5/results`，结论 HALTED / post-audit-drop，2 轮都正常结束且清理确认 invalid，ValidAudit=0/MissingAudit=0/GateViolations=0。这实机证明自动启动、自动下一轮与隔离检测到继续掉血后的安全停止；不证明 3 轮完整完成（仅模拟）、击杀、奖励、召唤物清尽或 S。

## 23 · 测试时给游戏进程静音
按用户追加要求，新增独立运营工具 `tools/GameAudio.ps1`（发布副本 `release/RiftBossProbe-0.1.5/GameAudio.ps1`），通过 Windows Core Audio 每应用会话，仅按 PID 设置 Dungeons/Dungeons-WinGDK-Shipping 的静音标志，不改 Mod 音量代码、系统总音量或注册表。实测 PID 12136 Volume=1：Unmute True→False、Status False；Mute False→True、Status True；联调结束 Unmute True→False、Status False 后关闭游戏。当前无 Dungeons 进程，静音未遗留。`-Action Status|Mute|Unmute` 均可独立运行；可用 `-ProcessId` 精确指定。

## 24 · 仍未通过/下一步
实机只停在 hero-drop/post-audit-drop，不把 0.1.5 当可玩 Boss 版本；G3 可被真实攻击/可击杀、G4 召唤物清尽、G5 稳定多轮以及安全门 S 均 No-Go/未测。自动会话若因 `valid` 或未确认清理 HALT，本实例不允许 Restart；需要正常退出重进图。若要在其他机器后台无人值守，还需要独立用户会话/VM；当前只是不注入键鼠、不依赖焦点，并不保证窗口被遮挡时引擎一定继续 Tick。后续若要得到 3 轮实机完成，可在无原生敌人/延迟毒伤的更干净离线区域重新进图；若再次 post-audit-drop，优先调查持续伤害来源而非放宽安全门。

## 25 · 持续进程静音守护（用户追加要求）
用户要求写一个始终让《我的世界地下城2》进程静音的独立程序，且明确“新开的窗口和进程也可以静音，而不是一次性”，只有用户后续明确要求解除时才解除。新增源码 `tools/GameAudioGuard.ps1`、说明 `tools/MUTE-GUARD-README.md`；未改动 0.1.5 Mod/载荷。守护以隐藏 PowerShell 进程运行，每约 250ms 枚举所有活动 Windows 渲染端点的音频会话，按真实 PID 匹配 `Dungeons*` / `gamelaunchhelper*` 进程并设 `MUTE=True`（无游戏时每 500ms 检查新进程）；新进程、新窗口/会话或手动取消静音后都会再次静音。只改这些进程的 Windows 每应用静音标志，不改系统总音量。
已安装运行并设置 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\MCD2MuteGuard` 登录自启动，运行副本在 `%LOCALAPPDATA%\MCD2MuteGuard\GameAudioGuard.ps1`。安装时用户当前游戏已运行（`Dungeons` 66300、`Dungeons-WinGDK-Shipping` 62200）；守护 PID 22836 状态 `active/autostart=True/running=True`。新增的独立无声测试进程 `Dungeons-GuardTest.exe` PID 59884 被自动纳入目标并静音；只解除该测试进程的静音后 900ms 读回 `MUTE=True`、守护日志出现第二次 `REMUTED`，期间主游戏 PID 62200 保持 `MUTE=True`。测试进程/临时文件已删除；主游戏未关闭。证据：`evidence/stageG-mute-guard.log`、`stageG-mute-guard-status.json`、`tools/MUTE-GUARD-README.md`。
解除路径（**本轮未执行**）：仅在用户明确要求后运行 `tools\GameAudioGuard.ps1 -Action Uninstall`，它会停止守护 PID、移除 HKCU 自启动值、对运行中的游戏音频会话解除静音，并清理状态文件。守护脚本源文件 SHA-256 `0839c49d90ce1bfdc0dd9c5126e005c37c846ee8b7b74f4e5faeea805a035901`，运行副本与源一致。
