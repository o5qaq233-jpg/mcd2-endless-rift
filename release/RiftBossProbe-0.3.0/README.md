# 0.3.0 · 无限裂隙完整雏形（6 普通 + 2 Boss / 杀敌过关 / 归属清理 / 内存隔离 / 多轮稳定）

0.3.0 在 0.2.7–0.2.9 全部安全门、原生 GAS 技能激活、独立死亡判定与归属召唤物清理的基础上，实现完整《无限裂隙》可玩雏形：

1. **正式游戏无侵入入口**：提供 `EnterRift`（进入无限裂隙）与 `ExitRift`（退出并清理回滚）入口按钮，在离线可玩世界中同实例运行，**不调用 `OpenLevel`**、**不写任务/存档/背包/货币**。
2. **6 普通 + 2 Boss 完整 8 关循环**：
   - Room 1–3：`R1-EmberGate` / `R2-AshChannel` / `R3-CinderVault`（普通空间）
   - Room 4：`R4-MidBossSluice`（中段 Boss 空间）
   - Room 5–7：`R5-ScorchedBridge` / `R6-SlagBasin` / `R7-ObsidianWeir`（普通空间）
   - Room 8：`R8-FinalBossCore`（终极 Boss 空间）
   - 沿用已实机证明的 `SW.Mob.Witch.Type3`，绝不猜未验证标签。
3. **杀敌过关状态机（绝不把清理当击杀）**：
   - 只有本关观测到真实击杀（`HP<=0` 且 `!teardownIssued`），并且通过归属召唤物清理、+1 秒复查与 4 秒隔离期，才自动推进到下一关；全部 8 关通关后进入 `rift-run-complete`。
   - 若本关因超时/仅掉血/英雄受创触发清理，虽执行完整清理审计，但绝不计入击杀、绝不放行进入下一关。
4. **奖励与存档隔离**：裂隙通关计数与积分（普通 +100 / Boss +500）仅在纯内存态追踪，退出或重开即归零，零存档污染。
5. **多轮稳定**：支持通过 `EnterRift` / `BossRestart` 在确认上一轮清理无残留后连续开启多轮（离线已验证连续 3 轮 × 8 关 = 24 关无泄漏）。

## 协议与读取

新增 `RGR030_<session>_<run>_r<room>_<normal|boss>_<0|1>_nk<nk>_bk<bk>_s<score>.png`，`Read-Input.ps1` 输出 `rift_rooms.csv`。

## 操作边界

纯后台开发，**不部署**到当前游戏，所有实机门统一标记为“代码/模拟完成，实机待验证”。
