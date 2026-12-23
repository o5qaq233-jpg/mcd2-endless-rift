# MCD2MuteGuard · 《我的世界地下城2》持续进程静音守护

状态：**已安装、正在运行、已启用登录自启动**。用户未明确要求解除前，不要运行 `Uninstall`。

## 它做什么

- 守护进程每约 250ms 扫描一次 `Dungeons*` / `gamelaunchhelper*` 进程（包括 `Dungeons.exe`、`Dungeons-WinGDK-Shipping.exe`、之后新开的实例和窗口），并对它们当前所有 Windows 音频输出会话设为 `MUTE=True`。
- 发现新进程、新的音频会话，或原会话被取消静音时，下一轮扫描会再次静音；不是一次性设置。
- 只切换游戏进程音频会话的静音标志。不改系统总音量、不改 Mod、不改注册表里无关项目、不发送键鼠输入。
- 空闲时仍持续运行；没有游戏进程时每 500ms 检查新进程。
- 进程崩溃/注销后，下次登录由 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` 的 `MCD2MuteGuard` 值自动启动。

## 当前安装位置

- 运行副本：`%LOCALAPPDATA%\MCD2MuteGuard\GameAudioGuard.ps1`
- 配置：`%LOCALAPPDATA%\MCD2MuteGuard\config.json`
- 实时状态：`%LOCALAPPDATA%\MCD2MuteGuard\status.json`
- 事件日志：`%LOCALAPPDATA%\MCD2MuteGuard\guard.log`
- 源码：`tools\GameAudioGuard.ps1`
- 自启动值：`HKCU\Software\Microsoft\Windows\CurrentVersion\Run` → `MCD2MuteGuard`

## 控制命令

```powershell
# 查看是否运行、是否自启动、当前目标 PID / 活动静音会话数
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\GameAudioGuard.ps1 -Action Status

# 仅当用户明确要求解除时运行
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\GameAudioGuard.ps1 -Action Uninstall
```

`Uninstall` 会先通知守护退出（超时才仅结束该守护 PID）、删除 `MCD2MuteGuard` 自启动值、对仍在运行的游戏进程音频会话执行解除静音，并删除 `stop.flag`/`status.json`。源脚本与日志保留，可供复查。**当前没有执行 Uninstall。**

`Install` 是幂等的：已运行时只刷新自启动条目；未运行时复制到运行目录、注册登录自启动并隐藏启动。正常重装/更新可先让旧守护看到 `stop.flag` 退出，再执行 `Install`。

## 已执行的验证（2026-12-20）

- 安装后守护 PID `22836`，状态 `phase=active`、`autostart=True`、`running=True`。
- 用户当前游戏：`Dungeons.exe` PID `66300`、`Dungeons-WinGDK-Shipping.exe` PID `62200`；Windows 每应用音频状态 `MUTE_BEFORE=True`、`VOLUME=1`，主游戏未关闭。
- 另起新的独立无声测试进程 `Dungeons-GuardTest.exe` PID `59884`：守护自动把它加入目标，日志出现 `REMUTED changed=1 mutedSessions=2 pids=59884,62200`，只读状态显示该进程 `MUTE=True`。
- 仅对临时测试进程 PID `59884` 执行 `Unmute`：立即读到 `False`；等待 900ms 后读到 `True`，日志再次出现 `REMUTED changed=1`。同一时间主游戏 PID `62200` 始终 `MUTE=True`。测试进程和临时文件已删除。
- 守护每约 250ms 轮询一次，默认输出端点及所有活动输出端点里的会话均按真实 PID 匹配。测试结束后守护与自启动均保留，未解除。
- 守护 5 秒 CPU 增量约 0.172 秒（单核约 3.4%）；状态文件持续刷新。

## 已知边界

- 静音只针对进程名为 `Dungeons*` 或 `gamelaunchhelper*` 的游戏进程；其他无关进程不会被静音。当前游戏的全部已知可执行入口均被覆盖。
- 若用户退出登录/重启，守护会随登录自动重启；它不安装服务，因此登录前或休眠中不存在可操作的游戏会话。
- 如果用户强制结束守护进程，自启动仍会在下次登录生效；也可用 `GameAudioGuard.ps1 -Action Install` 立即重启守护。
