# 《无限裂隙》0.3.1 实机最终验证操作清单（用户决定时执行）

> 当前游戏实例仍为 `RiftBossProbe 0.2.4`，后台开发未启动/关闭/修改游戏，也未部署 `0.3.1`。
> 当您准备好进行最终实机验证时，请按以下顺序操作：

## 1. 退出当前游戏并备份存档（使用独立测试英雄）
1. 正常关闭当前运行中的 Minecraft Dungeons II。
2. 执行存档基线快照（pwsh7）：
   ```powershell
   pwsh -File .\stageG017\Snapshot.ps1 -Name pre-031-live -Rehearse
   ```

## 2. 卸载 0.2.4 并部署 0.3.1
```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\release\RiftBossProbe-0.2.4\Install.ps1 -Action Uninstall
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\release\RiftBossProbe-0.3.1\Install.ps1 -Action Install
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\release\RiftBossProbe-0.3.1\Install.ps1 -Action Verify
```

## 3. 后台启动只读监听并进入游戏
1. 在终端启动只读监听：
   ```powershell
   powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\release\RiftBossProbe-0.3.1\Read-Rift.ps1 -WatchSeconds 7200
   ```
2. 启动游戏，选择离线单人测试英雄进入可游玩区域（`Overworld`）。
3. 观察自动试跑或通过 Mod 菜单点击 **`进入无限裂隙`**（`EnterRift`）：
   - 核对 `ability_activations.csv`（`RGN031` 原生 `TryActivateAbility` 返回值）；
   - 核对 `actions.csv` / `boss_deaths.csv`（真实掉血与 `HP<=0` 击杀）；
   - 核对 `summon_audits.csv`（归属召唤物清理与 +1 秒复查）；
   - 核对 `rift_rooms.csv`（6 普通 + 2 Boss 过关与纯内存积分）；
   - 如需中断可随时点击 **`退出并回滚`**（`ExitRift`）。

## 4. 退出游戏后核对存档隔离并回滚
1. 正常退出游戏后，执行存档快照对比，确认正式背包、任务、货币与主线进度无污染。
2. 如需恢复纯净环境：
   ```powershell
   powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\release\RiftBossProbe-0.3.1\Install.ps1 -Action Uninstall
   ```
