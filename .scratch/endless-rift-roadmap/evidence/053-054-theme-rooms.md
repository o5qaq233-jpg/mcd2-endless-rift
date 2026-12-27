# 053 森林主题房与 054 丛林主题房离线构建与通路校验报告

[主题房真源数据](../../../tools/RiftLab/theme-rooms.js) · [自动化校验套件](../../../tools/RiftLab/theme-rooms-check.mjs) · [底层引擎 v2](../../../tools/RiftLab/sim-engine.js) · [中文方块资产表](../../../tools/RiftLab/asset-palette.js)

> 两座主题房全部采用 `050` 编目已核实的《地下城 2》1.2.2.0 可放置资产（零英文猜测、零缺失主文件资产），在 RiftLab 中可直接一键载入**实战引擎试玩**与**3D 积木二次精修**；真机战斗、遮挡观感与性能仍须玩家在二代 1.2.2.0 实机确认，两单均保持 `playtest`。

## 一、053 · 完整森林主题房（`T53-ForestGlade`）

- **空间尺度**：`4200 × 3200 cm`，西入口 `(-1760, 0)` → 东出口 `(1760, 0)`。
- **地标与视觉引导**：西入口 `SM_ForestA1_PlainsGate_Frame` 拱门衔接 5 段木桥（`SM_ForestA1_EntranceBridge` / `PlankBridge` / `SecondBridge` / `WoodcutterBridge`）直达中央空地，东侧 `SM_OutpostGate_Opened` 哨站大门明确标识出口；全部核心地标与木桥均设为 `origin=manual, locked=true`。
- **战斗空地与掩体平衡**：四角布置苔石（`SM_Forest_Blocker_Boulder_A`）与云杉（`SM_Tree_Spruce_1x1_Var1/2`）作为侧翼掩体；中央 `[-400..400, -300..300]` 战斗空地经 100cm 网格 / 65cm 净距检验 **100% 无遮挡**；外缘使用 `SM_FA1_BG_Tree` 与 `SM_FallenLog` 柔化边界过渡。
- **离线实测**：
  - 全部 20 个积木资产 100% 命中 `catalog/mcd2-scene-assets.json` 且 `placement="可放置"`。
  - 入口至出口 A* 通路可达、中心视觉引导线无阻挡、AI 周边重生成合并完整保留全部锁定地标、模拟第 2 房敌群波次全程零越界。

## 二、054 · 完整丛林主题房（`T54-JungleRuins`）

- **空间尺度**：`4600 × 3600 cm`，西入口 `(-1920, 0)` → 东出口 `(1920, 0)`。
- **双路线独立战术设计**：
  - **中央遗迹分流核**：`(0, 0, 560×820)` 遗迹区配合锁定的 `SM_DD_Altar` 祭坛与 `SM_Lush_Boulder` 岩块，彻底阻断中线直射（`hasLineOfSight(-900,0 → 900,0) === false`）。
  - **北侧宽阔远程视野通道**：沿 `y = -1050..-700` 保持长距离无遮挡视线（`hasLineOfSight(-1400,-1050 → 1400,-1050) === true`），地面辅以可通行睡莲路标（`SM_LushCaves_LilyPadsLotus`）与外缘发光藤蔓（`SM_LushCaves_Glow_DripVine_*`）。
  - **南侧近战绕障包抄通道**：错落布局苔岩掩体（`SM_Lush_Boulder`）、高层巨型滴水叶（`SM_LushCaves_LargeDripLeaf`）与孢子花（`SM_SporeBlossom`），供近战卡视野绕障切入。
- **离线实测**：
  - 封死整个南半场后，北通道独立 A* 贯通（经过 `y < -500`）；封死整个北半场后，南通道独立 A* 贯通（经过 `y > 500`），实证满足“至少两条接敌路线”。
  - 模拟卫道士在中央遗迹对侧成功 A* 绕障近身英雄；AI 局部重生成提案尝试覆盖中央祭坛时自动触发锁定冲突保护，人工核心 100% 保留。

## 三、待玩家试玩与二代实机确认项

1. 在 RiftLab 切换「场景指令」或顶部按钮一键加载「053 森林主题房 / 054 丛林主题房」，切入**实战模拟模式**测试战斗走位与遮挡，切入**3D 积木编辑**人工微调后再验证保存。
2. 后续导入二代 1.2.2.0 实机完成一场战斗及切房，补记实机帧率、遮挡与预览差异。
