# 0.3.3 · 《无限裂隙》双门路线 + 15 实景区块池 + 词缀互斥 + 60 印记兑换（纯内存隔离）

0.3.3 在 0.3.2 实景战斗区块流式加载与核心循环的基础上，补齐整体方案 v1.1 的路线、词缀与营地兑换闭环：

1. **15 张真实游戏内战斗/Boss 区块池与双门选择（`ChooseDoorLeft` / `ChooseDoorRight`）**：
   - 地表：`MW_FIGHT_003`、`OS_MW_ANC_001`、`OS_MW_ANC_002`
   - 过渡带：`OS_RA_ANC_005`、`OS_RA_ANC_006`、`IceCaveV1`、`IceCaveV2`
   - 地下：`SpiderCaveV2`、`SpiderCaveV3`、`DD_ANC_003`
   - 筛界（首领后解锁）：`DDA1_ANC_003`、`DDA2_ANC_002`
   - Boss 竞技场：`Meadow_Anchor_Boss`、`BOSS_ANC_RA`、`Lush_Anchor_Boss`
   - 严格遵守保底与防冲突：第 3 关必出地下入口；首领前完全禁用筛界，击败第 1 位首领后第 6 关开放筛界且对侧门必为异区；右门风险路线额外 +1 碎片；`mist` 与 `volatile` 绝不共存。
2. **60 印记定向部位模拟兑换（`ExchangeSigils60`）**：
   - 余额 < 60 时拒绝并不扣费；≥ 60 时在纯内存账本扣减 60 印记并记录 `RGX033_*`（`rift_exchanges.csv`），绝不写正式背包或存档。
3. **新增协议**：`RGDR033_*`（`rift_doors.csv`）、`RGX033_*`（`rift_exchanges.csv`）。
