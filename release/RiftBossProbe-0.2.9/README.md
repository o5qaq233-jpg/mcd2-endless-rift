# 0.2.9 · 召唤物与毒云归属清理（仅离线）

0.2.9 继承 0.2.8 全部安全门、原生 GAS 激活与独立 Boss 死亡判定，新增可证明归属的召唤物与临时危险物清理机制：

1. **严格归属链**：仅清理 `GetOwner()` 或 `GetInstigator()` 直接或传递指向当前 ticket 所生成 Boss 的对象；无法证明归属的无关 Actor 一律跳过（计入 `unownedSkipped`），绝不误删。
2. **毒云效果只读追踪**：延续 `GetActiveEffects` + 类显示名只读增量记录（`RGFX029_*`），绝不驱散未知效果。
3. **+1 秒联合复查**：清理结束后 +1 秒同时复查 Boss 与所有已清理归属召唤物；若仍有任何归属对象存活（`auditAlive > 0`），判定审计失败、重试清理并中止会话，绝不放行下一轮。
4. **新增证据标记**：`RGS029_<session>_<round>_o<owned>_c<cleaned>_u<unownedSkipped>_a<auditAlive>.png`，`Read-Input.ps1` 输出 `summon_audits.csv`。

## 操作边界

纯后台开发，**不部署**到当前游戏，所有实机门统一标记为“代码/模拟完成，实机待验证”。
