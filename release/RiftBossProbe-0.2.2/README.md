# 0.2.2 · 单次近战试验：改用键鼠主行动（IA_KBM_PrimaryAction）

仅用于 1.2.2.0 离线测试英雄。与 0.2.1 相比只改一项：注入对象从 `IA_Gamepad_MeleeAttack` 改为 `IA_KBM_PrimaryAction`。原因是 0.2.0/0.2.1 实机诊断显示：键鼠游玩时 `IA_Gamepad_MeleeAttack` 不在 `ActionInstanceData` 中、映射键数为 0，注入后只得到 Started/Triggered/Completed 事件，`GetBoundActionValue` 从未为真、英雄没有 Montage、Boss 不掉血；而 `IA_KBM_PrimaryAction` 是实例表中真实存在且已映射 1 个键的动作。
其余不变：同样的预检、生成、0.25–1 秒单帧请求、观察 5 秒、清理、+1 秒复查、4 秒隔离；同样的 guard 拆分与只读诊断（RGI/RGL）。**没有放宽任何门槛，没有新增输入次数，没有脚本伤害。** 注入的动作对象按名字从 `ActionInstanceData` 取用，不猜资产路径。
注意：`IA_KBM_PrimaryAction` 是主行动（近战攻击/交互共用）。若英雄面前恰好有可交互物，这一帧可能触发交互而不是挥击；诊断标记会记录是否出现 Montage 与 Boss 是否掉血。
未做原生击杀试验。存在死亡和残留风险，禁止在正式英雄上测试。
在游戏关闭后使用旧版对应 Install.ps1 -Action Uninstall，然后本版 Install.ps1 -Action Install 与 Verify。不能与 StageF 同时运行。要回滚先关闭游戏，卸本版再装回原版并校验。没有任何自动按键或标题页绕过。

## 协议
- `RGP022_*`、`RGA022_*`、`RGFX022_*`、`RGI022_*`、`RGL022_*`：含义同 0.2.1。
- `RG022_single_used.png`：单次标记，新的实验编号，不删除旧标记。
- 诊断判读：`keys` 现应为 1；`hasInst` 应为 1；`trig0` 应为 0；`trigMask` 含 1/2（Triggered/Started）说明注入被处理；`valAny=1` 说明英雄绑定值收到；`montageAny=1` 说明英雄进入挥击 Montage；Boss 掉血看 `RGA022=lower` 与 `RGP022 end=boss-drop`。

## 读取
`Read-Rift.ps1 -WatchSeconds 7200` 读取 `RGP022_*`、`RGFX022_*`、`RGA022_*`、`RGI022_*`、`RGL022_*`，输出同 0.2.1。旧协议用对应版本读取器。绝不对角色执行驱散。
