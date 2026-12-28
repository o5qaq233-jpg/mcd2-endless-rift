# 0.5.0 实机问题修复与 52.9% 代码精简离线验证证据

- 版本：`RiftBossProbe-0.5.0`
- 日期：2026-12-27
- 源码目录：`probes/RiftBossProbe-0.5.0/`（14 个 `.cs` 文件，共 **4,977 行**；相对 `0.4.9` 基线 **10,577 行**缩减 **-52.9% / -5,600 行**）
- 打包产物：`release/RiftBossProbe-0.5.0/`（`RiftBossProbe_P.pak` 72,791 B / `.ucas` 1,101,308 B / `.utoc` 3,417 B；`.ucas` 体积较 `0.4.11` 的 1,343,764 B 缩小 18.0%）

## 2026-12-28 实机选职业后闪退（`0x0000000000000000` AV）根因与热修

- **根因定位（已由 `RGDIFF046_s63966_reload_92.png` 时间戳 `19:49:40.003` 与崩溃时间 `19:49:40.337` 及 4 层蓝图调用栈证实）**：并非 50% 精简破坏逻辑，而是 `0.5.0` 在 `RiftArmory.EndSession()` 中新增了未实测的原生接口 `inv.IsItemFavourited(sid)` + 二次按旧 `RiftOwnedUids` 扫尾循环；当玩家带旧版残留恢复锁选完职业进入首次 `TickDetecting → RecoverIfNeeded → EndSession()` 时，把已删除/过期 UID 传入 `IsItemFavourited(sid)` 触发游戏 C++ 原生 `FInventoryEntry*` 空指针解引用（`0x0000000000000000`）。
- **修复与次级加固**：
  1. `RiftArmory.cs`：彻底移除 `IsItemFavourited` / `FavouriteItem` 与二次死 UID 循环；`EndSession()` 与 `ResetTestCharacterToPlainSword()` 仅对实时 `inv.GetAllItems()` 中存在的活 UID 调用 `SetItemStackCount(0)` 和 `EquipItem`。
  2. `RiftMenus.cs`：`OnPreviewKeyDown / OnKeyDown` 原地解出 `(FName, bool)` 传给 `HandleMenuKeyName`（杜绝跨蓝图函数传不透明 C++ 结构体 `FKeyEvent` / `FEventReply`）；`BP_OnActivated` 移除递归 `RequestRefreshFocus()`；移除空子控件 `Ui.Panel(tree, null, ...)`。
  3. 回归锁定：`Auto050Suite.ps1` 增加严格死 UID 空指针陷阱（`MCD2_NATIVE_CRASH_0x0`）与过期恢复锁回放用例（先红后绿，57/57 通过）；`Repro050LiveBugs.ps1` 增加静态红线检查。

## 修复与离线验证对照

| 实机问题 | 修复方案 | 离线验证脚本与结果 |
|---|---|---|
| 1. 历史锁装无法分解 / 测试背包重置 | `RiftArmory.ResetTestCharacterToPlainSword`（主世界二次确认：全卸槽 + `FavouriteItem(false)` 解除收藏锁 + `SetItemStackCount(0)`，仅留 `SW.Item.Sword` 且保护货币/饰品）；`EndSession()` 改为先无条件删除全部 `RiftOwnedUids` 再还原原装 | `Repro050LiveBugs.ps1` 红转绿；`Auto050Suite.ps1` TEST 1 全通过 |
| 2. Mod UI 开关导致音量永久变小 | `RiftMenuBase` 直接继承 `USpicewoodActivatableWidget` 并清空 `ActivatedAudioTag` / `DeactivatedAudioTag`（不再挂载 `SystemMenu.Audio.Activate`）；总控台新增一键「恢复游戏正常音量」 | `Repro050LiveBugs.ps1` 红转绿；`Auto050Suite.ps1` TEST 2 全通过 |
| 3. 苦力怕炸死瞬间闪退（`0x5d` AV） | `ModActor.OnPlayerDied` 零同步销毁/零同步治疗，仅标记 `pendingHeroDeath = true` 延迟 `0.25s` 在 `ReceiveTick` 退栈后安全清理 | `Repro050LiveBugs.ps1` 红转绿；`Auto050Suite.ps1` TEST 3 全通过 |
| 4. 选卡界面手柄断连失效 | `OpenRewardMenuUi` 改开在 `GameLayers.Modal`，卸载首领掉落 `Gamepad_FaceButton_Bottom` 监听；`RiftMenuBase` 开启激活聚焦 + `BP_OnActivated()` + `RequestRefreshFocus()` + 显式十字键/左摇杆/A/B 导航 | `Repro050LiveBugs.ps1` 红转绿；`Auto050Suite.ps1` TEST 4 全通过 |
| 5. 第 8 关回城失败与裂隙内换装穿帮 | `UnloadRiftMapAndReturn` 禁止提前 `EndSession()`；`TryReturn` 在主世界锚点下生成隐形承托地板 `returnSafetyPad` + 重置 `KnownSafePositions` + 14 次轮询与主世界坐标距离硬校验，确认落回主世界前绝不换回原装 | `Repro050LiveBugs.ps1` 红转绿；`Auto050Suite.ps1` TEST 5A/5B 全通过 |

## 实测命令清单

1. 真实 .NET 10 / NeoRune 编译打包：`dotnet build probes/RiftBossProbe-0.5.0/RiftBossProbe.csproj -c Release` → **0 错误**。
2. 红转绿专项验证：`powershell -ExecutionPolicy Bypass -File tests/Repro050LiveBugs.ps1 -ProbeDir probes/RiftBossProbe-0.5.0` → `REPRO_050_LIVE_BUGS_GREEN (4978 lines)`（对 `0.4.9` 稳定报 11 项红）。
3. 真实源码运行态行为套件：`powershell -ExecutionPolicy Bypass -File tests/Auto050Suite.ps1` → `AUTO_050_SUITE_PASSED (57 checks)`。
4. 共享房间校验：`node tools/RiftLab/convert.cjs --check` → `SHARED_ROOM_OK`。
5. 游戏目录安装校验：`release/RiftBossProbe-0.5.0/Install.ps1 -Action Install` 与 `-Action Verify` → 双通过。
