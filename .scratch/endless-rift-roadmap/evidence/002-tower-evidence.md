# 002 · 一代 Tower 机制核查验证摘要

[工单 002](../issues/002-tower-evidence.md) · [完整核查报告](../research/002-tower-mechanics.md) · [前期总表](../../../STAGE-G-NEXT/original/STAGE-G-HANDOFF/research/TOWER-SYSTEM-RESEARCH.md)

## 核查范围与方法

- 核查对象：《我的世界：地下城》（Minecraft Dungeons 一代）`1.12.0.0`–`1.17.0.0` The Tower 模式。
- 核查方式：独立研究代理对照官方文章（`minecraft.net` `tower-scour` / `tower-team-up`）、官方补丁说明（含 `MCD-6893`/`MCD-6961`/`MCD-6912`/`MCD-7173`/`MCD-7178` 等 Mojira 编号）、英文/中文 Minecraft Wiki 规范词条与仓内既有 MCD-PE / D-02 / D-03 审计底稿执行交叉核查。
- 合规检查：未引入任何第三方反编译代码、未授权源码快照、LordForce 29 塔攻略原表或受限资产；全部引用仅限机制事实、版本号与可公开检索的 URL / 相对路径。

## 关键验证结论

1. **版本勘误与可信度分级**：确认 4 人多人高塔上线于 `1.16.2.0`（Fauna Faire）而非 `1.17.0.0`（周更轮换 + 季节独占装备进池）；所有核心结论均按 `官方` / `社区` / `逆向派生` / `推断` 四级标明来源与版本。
2. **五大环节闭环**：起手（Avatar 隔离 + 剑/弓/雇佣兵甲 + 3 命）、逐层选装（清层自动 1 附魔点 + 5 选 1 或额外 1 点 + 7 层去重 + 直接替换退点）、商人（Powersmith / Uniquesmith / Gildsmith 免费单次改造及历史顺序演变）、怪物掉落（禁常规装备/绿宝石/主英雄 XP，留消耗品与灵魂）、最终结算（≥1 Boss 解锁 1–3 候选带走 1 件永久装 + Adventure Points，清除全部塔内临时物）。
3. **装备与绿宝石全生命周期核查**：逐项拆解“产生 → 拾取 → 局内消耗/分解 → 带出主存档”四阶段，明确标注 7 处证据空白或文档冲突（如 `Prospector`/`Lucky Explorer`/`Death Barter` 塔内底层代码行为、`Piggy Bank` 生成/掉落冲突、精确装等与概率公式、多人装等锚点、第 0 层奖励细则），不作未经证实的臆测。
4. **八房方案对照**：结合 `ROADMAP.md` 明确列出可迁移原则（进场快照与防残留红线、选装对比与短窗去重、配置/运行态分层）与必须改写项（8 房中段 Boss + 尾房循环抉择、只露眼前路线、独立局内碎片经济、现阶段零带回）。

## 局限与后续交接

- 本单属于离线文献与一手资料核查，未启动一代或二代游戏实机验证。
- 002 完成后，与已完成的 [003](../issues/003-game-index.md) 共同解除 [004 按中文需求查两代知识库](../issues/004-knowledge-search.md) 的全部前置阻塞。
- 一代 `MCD-6961`（失败残留神器）与 `MCD-7178`（带原装入塔）事故可作为二代 P0 隔离工单（[006](../issues/006-gear-restore.md)、[008](../issues/008-loot-isolation.md)、[015](../issues/015-isolation-check.md)）的重点回归对照案例。
