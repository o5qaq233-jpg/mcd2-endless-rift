# 0.2.0 · 单次近战试验 + 只读输入诊断

仅用于 1.2.2.0 离线测试英雄。行为与 0.1.8 相同：进入满足条件的可游玩世界后自动预检、生成 Soul Witch、在 0.25–1 秒内请求一次普通近战、观察 5 秒、清理自己 ticket 的 Boss、+1 秒复查、4 秒隔离。**没有放宽任何门槛，没有新增任何输入，没有脚本伤害。**
0.2.0 在 0.1.9（拆分 guard 原因 + 新实验编号）基础上，只增加**只读**诊断：近战请求发出前读取该动作在当前输入上下文中的映射键数量、活动上下文数量、ActionInstanceData 中是否已有该动作；发出后 1 秒内逐帧记录 TriggerEvent 位掩码、LastInjectedActions、GetBoundActionValue 以及英雄当前 Montage 是否非空。诊断只读，不改变输入、角色或 Boss。
未做原生击杀试验。存在死亡和残留风险，禁止在正式英雄上测试。
在游戏关闭后使用旧版对应 Install.ps1 -Action Uninstall，然后本版 Install.ps1 -Action Install 与 Verify。不能与 StageF 同时运行。要回滚先关闭游戏，卸本版再装回原版并校验。没有任何自动按键或标题页绕过。

## 协议
- `RGP020_*`：主状态机标记（ready/end/valid/invalid/fail/halt/done），字段与 0.1.8 相同。
- `RGA020_<run>_<not-sent|sent|lower>_<before>_<min>_<lowerFrames>.png`：本次近战请求结果。`sent` 不证明命中。
- `RGFX020_*`：英雄效果类快照（pre/end/drop），与 0.1.8 相同。
- `RGI020_<session>_<round>_<keys>_<ctx>_<inst>_<hasInst>_<trig0>_<trigMask>_<valAny>_<injAny>_<montageAny>_<ticks>.png`：新增输入诊断。`keys` = QueryKeysMappedToAction 数量（x=未知）；`ctx` = AppliedInputContexts 数量；`inst`/`hasInst` = 发出前 ActionInstanceData 数量与是否含该动作；`trig0` = 发出前该动作 TriggerEvent；`trigMask` = 发出后 1 秒窗口内逐帧 TriggerEvent 位或（Triggered=1 Started=2 Ongoing=4 Canceled=8 Completed=16）；`valAny` = 窗口内 GetBoundActionValue(hero, melee) 是否曾为真；`injAny` = LastInjectedActions 是否曾含该动作；`montageAny` = 英雄 GetCurrentMontage 是否曾非空；`ticks` = 采样帧数。x 表示未知，0 表示未观测到，不证明“没有”。
- `RG020_single_used.png`：单次标记，新的实验编号，不删除 0.1.8 的 `RG018_single_used.png`。

## 读取
`Read-Rift.ps1 -WatchSeconds 7200` 读取 `RGP020_*`、`RGFX020_*`、`RGA020_*`、`RGI020_*`，输出 `events.csv/summary.csv/sessions.csv/actions.csv/effects.csv/input.csv/analysis.*`。`Read-Input.ps1` 可单独运行，只解析 `RGI020_*` 文件名。旧 `RGP018_*` 请继续用 0.1.8 的读取器。绝不对角色执行驱散。
