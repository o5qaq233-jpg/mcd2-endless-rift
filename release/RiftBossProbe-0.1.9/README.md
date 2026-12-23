# 0.1.9 · 单次近战试验（拆分前置原因 + 新实验编号）

仅用于 1.2.2.0 离线测试英雄。与 0.1.8 行为一致：进入满足条件的可游玩世界后自动预检、生成 Soul Witch、在 0.25–1 秒内请求一次普通近战、观察 5 秒、清理自己 ticket 的 Boss、+1 秒复查、4 秒隔离。仅一处变化：把原先合并的 `action-guard` 失败拆成独立原因码，并改用新的实验标记，不删除 0.1.8 的旧标记。**没有放宽任何门槛。**
未做原生击杀试验。存在死亡和残留风险，禁止在正式英雄上测试。
在游戏关闭后使用旧版对应 Install.ps1 -Action Uninstall，然后本版 Install.ps1 -Action Install 与 Verify。不能与 StageF 同时运行。要回滚先关闭游戏，卸本版再装回原版并校验。没有任何自动按键或标题页绕过。

## 与 0.1.8 的差异
- 新协议前缀：`RGP019_`、`RGFX019_`、`RGA019_`，单次标记改为 `RG019_single_used.png`；旧 `RGP018_*`、`RG018_single_used.png` 保留不动，继续用 0.1.8 的读取器查看。
- 预检通过并写出 `ready` 后，近战前置检查失败不再统一写 `action-guard`，而是 `guard-<原因>`：
  `no-pc`、`no-asc`、`attr-missing`（取不到 MeleeDamageMultiplier 属性）、`attr-notfound`（found=false）、`attr-range`（不在 (0,1.05]）、`no-input`（无 EnhancedInput 子系统）、`no-action`（动作资产为空）、`marker-used`（`RG019_single_used.png` 已存在）、`marker-write`（标记写入失败）。
- 其余状态机、采样、清理、审计、隔离、超时逻辑与 0.1.8 相同。只有 `guard-*` 失败发生在写单次标记之前时不会消耗标记；`marker-used`/`marker-write` 之外的原因均未写出单次标记。

## 读取
`Read-Rift.ps1 -WatchSeconds 7200` 读取 `Saved/Logs` 下 `RGP019_*`、`RGFX019_*`、`RGA019_*` 文件名，输出 `events.csv/summary.csv/sessions.csv/actions.csv/effects.csv/analysis.*`。`RGA019_<run>_<not-sent|sent|lower>_<before>_<min>_<lowerFrames>.png` 记录本次近战请求结果。`sent` 不证明命中，`lower` 不证明因果，`COMPLETED` 不证明击杀。旧 `RGP018_*` 请继续用 0.1.8 的读取器。绝不对角色执行驱散。
