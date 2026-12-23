# 0.2.6 · 技能候选选择与 EnhancedInput 注入复核（仅离线）

0.2.6 继承 0.2.4/0.2.5：同一预检、生成、0.25–1 秒单帧 `IA_KBM_PrimaryAction` 注入、观察 5 秒、清理、+1 秒复查、4 秒隔离、guard 拆分、RGI/RGL/RGK 诊断，安全门不变。

关键边界：当前 NeoRuneExtended 1.2.0 / gameVersion 1.2.2.0 的公开 SDK 清单只暴露 `AbilitySystemComponent.ActivatableAbilities`、技能项的 `Ability/Level/InputID/ActiveCount/DynamicAbilityTags` 和 `GetGameplayAttributeValue`，**没有** `TryActivateAbility`、`TryActivateAbilitiesByClass` 或等价的原生技能激活入口。因此 0.2.6 不假称完成原生攻击：它只按已授予技能的名称与动态标签做只读评分，选出最可能的近战技能候选，并记录到文件名。Boss 掉血判定仍沿用原来的 EnhancedInput 注入链路，实机门保持待验证。

## 协议

- `RGP026_*`、`RGA026_*`、`RGFX026_*`、`RGI026_*`、`RGL026_*`、`RG026_single_used.png`：同 0.2.4。
- `RGK026_<session>_<round>_n<total>_p<part>_<name+level+inputID+activeCount+tag>_....png`：英雄已授予技能列表（`~`=`_`，`!`=其他字符，末尾 `=`=截断）。每项最多 26 字符名称、16 字符标签；每片 2 项。
- `RGM026_<session>_<round>_s<score>_<name>.png`：只读近战技能候选。`score` 为评分；`none` 表示没有正分候选。选择规则：名称/标签含 `melee` +10、`attack` +5、`primary` +3、`InputID>0` +2；含 `ranged/throw/dodge/artifact/potion/jump/teleport/emote/ui` -20。

## 判读

0.2.6 不激活技能、不调用 `GiveAbility`、不写属性、不写存档，也不改变 Boss 血量判定。`RGM026` 只用于把候选对象名带回离线分析，作为后续扩展 SDK 或寻找事件入口的依据。

## 读取

`Read-Rift.ps1 -WatchSeconds 7200` 输出同 0.2.4；`Read-Input.ps1` 额外输出 `abilities.csv` 和 `ability_picks.csv`。旧协议用对应版本读取器。绝不对角色执行驱散。

## 操作边界

按用户要求，本版本不部署到当前游戏，不关闭/重启游戏，不要求用户点击；构建、模拟、读取器和安装隔离测试均只在本地离线执行。
