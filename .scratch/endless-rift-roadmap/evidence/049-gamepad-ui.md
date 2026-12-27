# 0.4.9 手柄 UI 全套适配离线验证（045 / 046 / 047）

[0.4.9 源码目录](../../../probes/RiftBossProbe-0.4.9/) · [0.4.9 发布包](../../../release/RiftBossProbe-0.4.9/) · [选卡卡死红转绿复现](../../../tests/Repro049RewardFreeze.ps1) · [手柄专项回归](../../../tests/Auto049Gamepad.ps1) · [0.4.9 统一集成回归](../../../tests/Auto049Unified.ps1)

> 本次改动落盘在 `probes/RiftBossProbe-0.4.9/`（同步更新 `release/RiftBossProbe-0.4.9/payload` 与校验和），仅执行离线 `.NET 10 + NeoRuneExtended.Sdk 1.2.0` Release 编译打包与仿真回归；**未启动或关闭游戏、未模拟真实输入、未触碰游戏安装目录或真实存档**。`045`、`046`、`047` 均置为 `playtest`，待玩家在测试角色二代实机验收。

## 交付变更总览

| 工单 | 新增/修改文件 | 核心实现 | 实机仍须验证 |
|---|---|---|---|
| 045 | `RiftMenus.cs`（`RiftPadNav`、`RiftLoadoutMenu`）、`ModActor.cs` | 统一接入 `RiftPadNav` 二维网格导航；覆写 `BP_GetDesiredFocusTarget()` 使打开瞬间直接落焦第 1 张「破阵者」卡；5 套流派横向循环，Down/Up 到「暂不进入」并返回上次记忆流派卡；覆写 `BP_OnHandleBackAction()` 与 `OnKeyDown()`，拦截长按 repeat 键并确保手柄 B/Esc 正确走 `CancelLoadoutUi()`（修复按 B 卡死 `LoadoutWait`）；增加防双击重复确认锁、鼠标悬停与失焦恢复同步、当前焦点高亮视觉反馈；关闭菜单统一 `RestoreGameplayControl()`（`SetInputMode_GameOnly(pc, true)` + `SetFocusToGameViewport()`） | 实机摇杆/十字键可达 5 套装与取消按钮、键鼠与手柄切换观感、按 B/Esc 取消与确认后角色移动攻击立刻恢复且无误触 |
| 046 | `RiftMenus.cs`（`RiftRewardMenu`）、`ModActor.cs` | 奖励界面全量接入 `RiftPadNav` 四行网格导航（三张选卡 ↔ 功能与装备对比栏 ↔ 裂隙门 ↔ 退出远征）；碎片不足/满血/已重抽/达上限的按钮严格 `SetIsEnabled(false)` + `IsFocusable = false` 并自动移出导航路径，杜绝误触；新增可纯手柄浏览的「装备对比」二级弹窗（切换对比卡 1/2/3 与当前装备变化，按 B/Esc 关闭返回原按钮）；重抽后焦点自动回卡 1、选卡后落到门 1、原地包扎/升阶耗尽碎片后即时重建网格并平滑回退焦点；`InputEvent_IsRepeat` + 实例提交锁防长按重复领取；菜单打开期间屏蔽 Boss 地面掉落手柄 A 拾取防战斗穿透 | 实机纯手柄连续完成两关「选卡 → 装备对比/重抽 → 选门 → 战斗恢复控制」，确认禁用项不可聚焦、长按不重复领取 |
| 047 | `RiftMenus.cs`（`RiftRewardMenu` 弹窗栈与动态路线）、`ModActor.cs` | 统一左右/单门路线选择与二级弹窗栈（装备对比弹窗、退出远征二次确认弹窗）；路线数量变化（普通关 2 门 ↔ 首领前 1 门）时按当前实际门数动态重连，过期焦点（如 `door:1`）自动安全夹紧至 `door:0`；弹窗激活期间禁用主层聚焦防漏焦；关闭二级弹窗采用 `Handled()` + 0.18s 同帧反穿透保护窗，确保手柄 B/Esc 返回不会同时选择底层原按钮；主层按 B 唤起默认聚焦「返回」的退出确认弹窗，防止静默关死菜单导致 `RewardWait` 软锁 | 实机检验第 2 关双门与第 3 关首领单门导航切换、反复开关二级弹窗与键鼠混用无焦点锁死或角色误动 |
| 外部总控 UI + 基线诊断 | `RiftMenus.cs`（`RiftControlMenu`）、`ModActor.cs`、`RiftBaseline.cs`、`RiftArmory.cs` | 将全部 Mod 控制功能从「设置 → Mods」迁出至独立外部总控界面 `RiftControlMenu`（游戏中按键盘 `F8` 或手柄 `L3 / 视图键` 一键呼出，100% 接入 `RiftPadNav` 网格与二级弹窗栈）；修复 `RiftBaseline.Snapshot` 中空/未解锁槽返回 `null` 误判 `InventoryKnown=false` 的隐患；为 `RiftArmory.BeginSession` 增加明确失败原因码 `LastFailReason`、`RGBEG049_*` 标记及总控台内置「角色基线诊断」只读弹窗 | 实机按 `F8` / 手柄 `L3` 直接呼出独立总控台（不进设置），核对选装、开关、退出及若遇拦截时诊断弹窗准确展示原因码 |

| 选卡卡死根因修复与全链路防锁死 | `RiftMenus.cs`（`RiftRewardMenu`、`RiftControlMenu`、`RiftLoadoutMenu`、`RiftPadNav`）、`ModActor.cs` | 针对实机第 1 关选卡后界面停在旧状态且全按钮失灵问题，按 `diagnosing-bugs` 流程构建真实 UE5 CommonUI 异步 Pop + 同帧 Push 碰撞复现（`Repro049RewardFreeze.ps1`）并一次性排查修复 5 类同类隐患：① `RiftRewardMenu` 的选卡/跳过/重抽/装备宠物全部改为 `RefreshAllInPlace()` 原地刷新（绝不调用同帧 `Close() + ReopenRewardMenuFromUi()`）；② 移除装备对比与退出确认内联面板对 `mainNav.SetLayerInteractive(false)` 的主层锁死，点击主按钮自动收起内联区；③ `RiftControlMenu` 打开选装或奖励页改为 `ModActor` 1-tick 延时切换避免 `GameLayers.Modal` 同帧冲突；④ 三个菜单全部取消永久布尔锁 `actionCommitted`/`closedOnce`，改用 0.35s 短防抖且永不拦截 `Esc/B` 返回；⑤ 修复 `RiftPadNav.ResolveKeyOrder` 同前缀夹紧优先级并增加 `RewardWait` 菜单意外消失自救兜底 | 实机验证第 1 关选卡 → 选门进入第 2 关，以及重抽、装备对比、控制中心切页全程流畅无卡死 |

## 已实测通过的离线验证

1. **真实 `.NET 10 + NeoRuneExtended.Sdk 1.2.0` Release 编译与字节码打包**：
   - 命令：`dotnet build probes\RiftBossProbe-0.4.9\RiftBossProbe.csproj -c Release --nologo`（使用本机 64 位 .NET 10 SDK）
   - 结果：**0 错误**，成功输出 `RiftBossProbe_P.pak / .ucas / .utoc` 并同步更新 `release/RiftBossProbe-0.4.9/` 校验和与安装校验（`Install.ps1 -Action Verify` 通过）。
2. **选卡卡死红转绿复现回归（`diagnosing-bugs`）**：
   - 命令：`powershell -ExecutionPolicy Bypass -File tests\Repro049RewardFreeze.ps1`
   - 结果：修复前稳定复现 RED（同帧 CommonUI Pop+Push 碰撞 & 对比面板锁死主门按钮）；修复后 **GREEN**（`REPRO_049_REWARD_FREEZE_GREEN`），验证第 1 关选卡 → 状态与焦点原地更新 → 进门第 2 关，以及第 2 关重抽/战狼/对比/选卡/进第 3 关全程 0 碰撞。
3. **045 / 046 / 047 + 独立总控台专项回归**：
   - 命令：`powershell -ExecutionPolicy Bypass -File tests\Auto049Gamepad.ps1`
   - 结果：`AUTO_049_GAMEPAD_OK (74 checks passed)`
   - 覆盖项：045 默认焦点/5卡循环/底栏记忆回弹/键鼠 hover 与失焦恢复/repeat 键拦截/手柄 B 取消退出 `LoadoutWait`/双击确认防重/恢复 `GameOnly` 与视口焦点；046 竖版选卡/禁用项跳过与拦截/三卡+功能栏+选门全可达/装备对比内联面板不锁主按钮/原地包扎与重抽原地更新/菜单期防 Boss 掉落 A 键误拾/长按防重领/纯手柄连续两关完整循环与恢复控制；047 双门切单门同前缀过期焦点夹紧/二级弹窗 B 返回防同帧穿透/主层 B 唤起安全确认弹窗/连续 3 次开关与键鼠混用/最终确认退图恢复控制；独立总控台 `F8`/`L3`/`视图键` 呼出、主世界禁用局内按钮、原地开关无尽/HUD/静音、延时安全拉起 `RiftLoadoutMenu` 及陈旧恢复锁静默自愈。
4. **0.4.9 全量 8 房统一集成回归**：
   - 命令：`powershell -ExecutionPolicy Bypass -File tests\Auto049Unified.ps1`
   - 结果：`AUTO_049_UNIFIED_OK`（原有 4 套 8 房场景与第 3 房女巫/卡池/掉落过滤回归全部零破坏通过）。

## 玩家二代实机最简短测清单（仅测试角色）

1. **开局选装（045）**：按 F8 或打开选装 UI，不动鼠标直接用十字键/左摇杆横向走完 5 套流派，按「下」到取消再按「上」回原卡片；按手柄 B 取消确认角色立刻恢复移动且不卡死；重新打开后确认进入裂隙并确认角色可正常战斗。
2. **选卡、禁用项、装备对比与重抽（046）**：打完第 1 关弹出奖励 UI，验证焦点自动在选卡 1、碎片不足的功能按钮呈暗色且摇杆会自动跳过；选到「装备对比」按 A 打开，左右切卡预览后按 B 返回确认焦点仍在「装备对比」且不会重复打开弹窗；领卡并进门，连续两关纯手柄操作后确认角色控制完整恢复。
3. **单/双门切换与退出确认（047）**：在第 2 关验证双门左右切换，在第 3 关首领前验证单门焦点不跑偏；在奖励页按手柄 B 唤起退出确认（默认焦点在「返回」），再按 B 返回原焦点；最后确认退出回主世界。
