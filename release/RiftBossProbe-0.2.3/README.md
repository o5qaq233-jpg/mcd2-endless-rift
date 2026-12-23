# 0.2.3 · 键鼠主行动近战试验 + 挥击/朝向只读诊断

仅用于 1.2.2.0 离线测试英雄。注入对象与 0.2.2 相同（按名字从 ActionInstanceData 取 `IA_KBM_PrimaryAction`）。0.2.3 只增加只读观测：
- `animAny`：英雄 `GetAnimInstance().IsAnyMontagePlaying()` 在 1 秒窗口内是否曾为真（覆盖动态/槽位 Montage；0.2.2 用的 `GetCurrentMontage()` 只看根运动 Montage，可能漏报）。
- `heroYaw0` / `ctrlYaw0`：注入瞬间英雄 Actor 朝向与 PlayerController 控制朝向（度）。
- `yawDelta`：窗口内英雄 Actor 朝向相对 heroYaw0 的最大偏转（度）。若攻击时英雄转向瞄准方向，此值会大于 0。
其余与 0.2.2 相同：同一预检、生成、0.25–1 秒单帧请求、观察 5 秒、清理、+1 秒复查、4 秒隔离、guard 拆分、RGL 动作枚举。**没有放宽任何门槛，没有新增输入次数，没有脚本伤害。**
未做原生击杀试验。存在死亡和残留风险，禁止在正式英雄上测试。
在游戏关闭后使用旧版对应 Install.ps1 -Action Uninstall，然后本版 Install.ps1 -Action Install 与 Verify。不能与 StageF 同时运行。没有任何自动按键或标题页绕过。

## 协议
- `RGP023_*`、`RGA023_*`、`RGFX023_*`、`RGL023_*`：同 0.2.1。
- `RGI023_<session>_<round>_<keys>_<ctx>_<inst>_<hasInst>_<trig0>_<trigMask>_<valAny>_<injAny>_<montageAny>_<ticks>_<animAny>_<heroYaw0>_<ctrlYaw0>_<yawDelta>.png`：输入/挥击/朝向诊断。x=未知。
- `RG023_single_used.png`：单次标记，新的实验编号。

## 判读
- `animAny=1`：英雄确实进入了挥击动画 → 注入驱动了英雄；再看 Boss 是否掉血（`RGA023=lower` / `RGP023 end=boss-drop`）。若掉血则 G3 首次实证；若 animAny=1 但 Boss 不掉血，则挥击未命中，比较 `heroYaw0` 与 `ctrlYaw0` 以及 Boss 相对位置，判断是朝向（瞄准方向≠Actor 前向）还是距离问题。
- `animAny=0` 且 `valAny=0`：注入仍未驱动英雄挥击（此时看 `yawDelta` 是否变化判断英雄是否响应）。
- `keys=0`：动作未被映射。

## 读取
`Read-Rift.ps1 -WatchSeconds 7200` 输出同 0.2.1（`input.csv` 增加 AnimAny/HeroYaw0/CtrlYaw0/YawDelta 四列）。旧协议用对应版本读取器。绝不对角色执行驱散。
