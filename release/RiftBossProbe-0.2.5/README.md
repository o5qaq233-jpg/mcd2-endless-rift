# 0.2.5 · 键鼠主行动试验 + 英雄技能只读枚举

仅用于 1.2.2.0 离线测试英雄。行为与 0.2.4 完全相同：同一预检、生成、0.25–1 秒单帧 `IA_KBM_PrimaryAction` 注入、观察 5 秒、清理、+1 秒复查、4 秒隔离、guard 拆分、RGI/RGL 诊断，安全门不变。

0.2.4 已证明：动作映射、实例化、输入组件、Boolean 值类型和 EnhancedInputComponent 都齐全，但注入仍不产生绑定值或挥击。0.2.5 只增加一项**只读**观测：在注入前枚举英雄 `AbilitySystemComponent.ActivatableAbilities.Items`，把技能对象名、等级、InputID、ActiveCount 和首个动态标签写入 `RGK025_*` 文件名。**不激活任何技能，不改属性，不写存档。**

## 协议

- `RGP025_*`、`RGA025_*`、`RGFX025_*`、`RGI025_*`、`RGL025_*`、`RG025_single_used.png`：同 0.2.4。
- `RGK025_<session>_<round>_n<total>_p<part>_<name+level+inputID+activeCount+tag>_....png`：英雄已授予技能列表（`~`=`_`，`!`=其他字符，末尾 `=`=截断）。每项最多 26 字符名称、16 字符标签；每片 2 项。

## 判读

目标是找出真实近战技能的对象名/标签，再用游戏原生 `TryActivateAbility` / `TryActivateAbilitiesByClass` 做单次真实攻击。本版本本身不尝试攻击，也不改变 Boss 血量判定。

## 读取

`Read-Rift.ps1 -WatchSeconds 7200` 输出同 0.2.4；`Read-Input.ps1` 额外输出 `abilities.csv`。旧协议用对应版本读取器。绝不对角色执行驱散。
