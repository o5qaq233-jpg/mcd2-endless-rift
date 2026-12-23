# 0.2.8 · 原生 GAS 攻击、真实掉血与独立 Boss 死亡判定（仅离线）

0.2.8 继承 0.2.7 全部安全门、原生 `TryActivateAbility` 激活链路与诊断协议，新增三项核心判定能力：

1. **真实掉血观测**：保留 Boss HP 两次下降判定（`boss-drop` / `lower`）。
2. **激活成功但未命中语义**：当 `TryActivateAbility` 返回 `true`、但观察期结束仍无 Boss 掉血且未击杀时，明确记录 `activated-no-hit`，不强行判失败，也不放宽安全门。
3. **独立 Boss 死亡判定（防销毁误判）**：
   - 仅当 `sawHealthy && !teardownIssued && bossLookup=="ok" && hp<=0` 时，置 `bossKillConfirmed=true`（`source=hp-zero`），结束原因 `boss-killed`，输出 `RGD028_<session>_<round>_<0|1>_<source>_<firstHp>_<lastHp>.png`。
   - 探针主动执行的 `DeprecatedActorTeardown` / `K2_DestroyActor` 会先置 `teardownIssued=true`，绝不会把销毁误判为击杀。

## 协议

- 继承 0.2.7 全部标记（升级为 `RGP028_*` / `RGA028_*` / `RGFX028_*` / `RGI028_*` / `RGL028_*` / `RGK028_*` / `RGM028_*` / `RGN028_*` / `RG028_single_used.png`）。
- 新增 `RGD028_<session>_<round>_<0|1>_<source>_<firstHp>_<lastHp>.png`：Boss 真实死亡证据标记。

## 读取

`Read-Input.ps1` 新增输出 `boss_deaths.csv`。

## 操作边界

纯后台开发，**不部署**到当前游戏，不启动/关闭/重启游戏，不点击游戏窗口；所有实机门统一标记为“代码/模拟完成，实机待验证”。
