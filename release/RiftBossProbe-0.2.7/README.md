# 0.2.7 · 原生 GAS 单次近战激活探针（仅离线）

0.2.7 继承 0.2.6 的全部预检、生成、观察 5 秒、清理、+1 秒复查、4 秒隔离、guard 拆分与只读诊断，安全门不变；核心变化是将攻击触发路径从已实机排除的 EnhancedInput 注入切换为游戏原生 GAS 技能激活：

- 依据 `1.2.2.0.json.gz` 与 `NeoRune.Game.dll` 反射确认（`evidence/stageG-api-reflect-asc.log`、`stageG-api-reflect-spec.log`），`UAbilitySystemComponent.TryActivateAbility(FGameplayAbilitySpecHandle, bool)` 与 `FGameplayAbilitySpec.Handle` 在 SDK 中可调用。
- 攻击前先由 `FindMeleeAbility()` 只读枚举英雄 `ActivatableAbilities.Items`，按名称/动态标签评分选出近战候选并保存 `spec.Handle`。
- 满足距离、朝向、敌对、可选中与全部 guard 后，仅调用一次 `asc.TryActivateAbility(meleeHandle, false)`（禁用远程激活）；若返回 `false`，仅记录 `activate-failed` 且不置 `sent=true`。
- 绝不调用 `GiveAbility`，不直接扣血，不永久改属性，不写存档/背包/任务/货币。

## 协议

- `RGP027_*`、`RGA027_*`、`RGFX027_*`、`RGI027_*`、`RGL027_*`、`RGK027_*`、`RGM027_*`、`RG027_single_used.png`：继承 0.2.6 协议。
- `RGN027_<session>_<round>_<0|1>_<name>.png`：原生 `TryActivateAbility` 调用结果（`1`=返回真，`0`=返回假或无候选/无 ASC）。

## 判读

- 原生激活路径不再执行 EnhancedInput 注入，因此 `RGI027` 中 `TrigMask`/`ValAny`/`InjAny` 预期为 `0/0/0`，同时通过 `RGN027` 观测激活返回值，通过 `AnimAny`/`MontageAny` 与 Boss HP 两次下降观测真实挥击与掉血。
- 本版本所有实机门统一标记为：**代码/模拟完成，实机待验证**。

## 读取

`Read-Rift.ps1 -WatchSeconds 7200` 输出会话与回合结果；`Read-Input.ps1` 额外输出 `abilities.csv`、`ability_picks.csv` 与 `ability_activations.csv`。旧协议用对应版本读取器。绝不对角色执行驱散。

## 操作边界

按用户要求，本版本**不部署**到当前游戏，不启动/关闭/重启游戏，不点击游戏窗口；构建、模拟、读取器、安装隔离与 retoc 静态检查均只在本地离线执行。
