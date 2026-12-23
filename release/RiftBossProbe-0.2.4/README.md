# 0.2.4 · 键鼠主行动近战试验 + 绑定链路只读诊断

仅用于 1.2.2.0 离线测试英雄。注入对象与 0.2.2/0.2.3 相同（按名字从 `ActionInstanceData` 取 `IA_KBM_PrimaryAction`）。0.2.3 实机排除了 AnimInstance Montage 与朝向分流后，0.2.4 只增加**只读**绑定链路观测：

- `pcValAny`：窗口内对 PlayerController 调用 `GetBoundActionValue(action)` 是否曾为真，用于区分“英雄未绑定”和“注入未产生绑定值”。
- `heroEic` / `pcEic`：英雄 / PlayerController 上是否有 `UEnhancedInputComponent`。
- `heroInput` / `pcInput`：英雄 / PlayerController 的 `InputComponent` 是否存在。
- `actType`：`IA_KBM_PrimaryAction.ValueType`（0=Boolean, 1=Axis1D, 2=Axis2D, 3=Axis3D）。
- `mappings` / `ctxData`：`PlayerInput.EnhancedActionMappings` 与 `AppliedInputContextData` 数量。

保留 0.2.3 的 `animAny`、`heroYaw0`、`ctrlYaw0`、`yawDelta`。其余与 0.2.2 相同：同一预检、生成、0.25–1 秒单帧请求、观察 5 秒、清理、+1 秒复查、4 秒隔离、guard 拆分、RGL 动作枚举。**没有放宽任何门槛，没有新增输入次数，没有脚本伤害，没有操作系统鼠标/键盘。**

未做原生击杀试验。存在死亡和残留风险，禁止在正式英雄上测试。

在游戏关闭后使用旧版对应 Install.ps1 -Action Uninstall，然后本版 Install.ps1 -Action Install 与 Verify。不能与 StageF 同时运行。没有任何自动按键或标题页绕过。

## 协议

- `RGP024_*`、`RGA024_*`、`RGFX024_*`、`RGL024_*`：同 0.2.1。
- `RGI024_<session>_<round>_<keys>_<ctx>_<inst>_<hasInst>_<trig0>_<trigMask>_<valAny>_<injAny>_<montageAny>_<ticks>_<animAny>_<heroYaw0>_<ctrlYaw0>_<yawDelta>_<pcValAny>_<heroEic>_<pcEic>_<heroInput>_<pcInput>_<actType>_<mappings>_<ctxData>.png`：输入/挥击/朝向/绑定链路诊断。x=未知。
- `RG024_single_used.png`：单次标记，新的实验编号。

## 判读

- `heroEic=0` 且 `pcEic=1`：英雄没有 EnhancedInputComponent，英雄绑定值 0 是取错对象；应改查 PlayerController 或游戏自定义输入组件。
- `pcValAny=1` 而 `valAny=0`：注入确实产生了绑定值，但英雄侧没有绑定；下一步应让攻击调用走了 PlayerController 的链路，而不是继续改动作资产。
- `pcValAny=0` 且 `heroEic=1`：注入事件仍未形成绑定值，需看 `actType` 与注入值类型是否一致。
- `mappings>0` 而 `ctx=0`/`ctxData=0`：动作只有静态映射、没有活动上下文，说明游戏主行动可能由自定义输入配置消费，EnhancedInput 注入不会进入英雄战斗逻辑。
- `keys=0`：动作未被映射。

## 读取

`Read-Rift.ps1 -WatchSeconds 7200` 输出同 0.2.1，`input.csv` 增加 PcValAny/HeroEic/PcEic/HeroInput/PcInput/ActType/Mappings/CtxData 八列。旧协议用对应版本读取器。绝不对角色执行驱散。
