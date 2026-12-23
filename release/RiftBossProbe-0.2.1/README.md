# 0.2.1 · 单次近战试验 + 只读输入诊断与动作枚举

仅用于 1.2.2.0 离线测试英雄。行为与 0.2.0 完全相同：进入满足条件的可游玩世界后自动预检、生成 Soul Witch、在 0.25–1 秒内请求一次普通近战、观察 5 秒、清理自己 ticket 的 Boss、+1 秒复查、4 秒隔离。**没有放宽任何门槛，没有新增任何输入，没有脚本伤害。**
0.2.1 只增加一项**只读**枚举：在近战请求发出前，把 `GetPlayerInput().ActionInstanceData` 里当前实际存在的动作（名称与映射键数）写成分片文件 `RGL021_*`，用于确定键鼠游玩时真正生效的输入动作。不改变注入对象，不改变角色、Boss 或输入。
未做原生击杀试验。存在死亡和残留风险，禁止在正式英雄上测试。
在游戏关闭后使用旧版对应 Install.ps1 -Action Uninstall，然后本版 Install.ps1 -Action Install 与 Verify。不能与 StageF 同时运行。要回滚先关闭游戏，卸本版再装回原版并校验。没有任何自动按键或标题页绕过。

## 协议
- `RGP021_*`：主状态机标记（ready/end/valid/invalid/fail/halt/done），字段与 0.1.8 相同。
- `RGA021_<run>_<not-sent|sent|lower>_<before>_<min>_<lowerFrames>.png`：本次近战请求结果。`sent` 不证明命中。
- `RGFX021_*`：英雄效果类快照（pre/end/drop），与 0.1.8 相同。
- `RGI021_<session>_<round>_<keys>_<ctx>_<inst>_<hasInst>_<trig0>_<trigMask>_<valAny>_<injAny>_<montageAny>_<ticks>.png`：输入诊断，含义同 0.2.0。
- `RGL021_<session>_<round>_n<total>_p<part>_<name+keys>_...png`：发出前 ActionInstanceData 中的动作名与映射键数（`~`=`_`，`!`=其他字符，末尾 `=`=截断；`+x`=键数未知），每片最多 3 项。
- `RG021_single_used.png`：单次标记，新的实验编号，不删除旧标记。

## 读取
`Read-Rift.ps1 -WatchSeconds 7200` 读取 `RGP021_*`、`RGFX021_*`、`RGA021_*`、`RGI021_*`、`RGL021_*`，输出 `events.csv/summary.csv/sessions.csv/actions.csv/effects.csv/input.csv/actions_available.csv/analysis.*`。`Read-Input.ps1` 可单独运行。旧 `RGP018_*` 用 0.1.8 读取器，`RGP020_*` 用 0.2.0 读取器。绝不对角色执行驱散。
