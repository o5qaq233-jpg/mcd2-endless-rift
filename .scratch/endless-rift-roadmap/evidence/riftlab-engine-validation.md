# RiftLab 独立试玩与三维积木工作台离线验证（017–024 / 048 / 049 / 051）

[UE 5.6.1 原生运行可行性报告](../research/ue5-native-host-feasibility.md) · [RiftLab 启动说明](../../../tools/RiftLab/README.md) · [全量回归套件](../../../tools/RiftLab/lab-suite.mjs) · [视图逻辑回归](../../../tools/RiftLab/view-test.cjs)

> 本报告记录 RiftLab 独立试玩引擎与三维积木编辑器的离线代码实现与自动化测试证据；所有测试均在本地独立沙箱完成，**零依赖官方《地下城 2》进程与真实存档**。相关工单统一置为 `playtest`，待玩家打开独立窗口亲手试玩验收。

## 交付模块与覆盖范围

| 工单 | 交付实现 | 离线自动化实测 | 模拟范围与待玩家手测 |
|---|---|---|---|
| 017 | `runner.js`（`validateScenario`、`createLabSession`）、`index.html` 2.5D/2D 视图 | 贴左墙严格停在 `-1746cm`（半宽 1800 / 半径 50）、朝向角同步、重置复原出生点、错误版本/出生点受阻输出可读中文原因 | 窗口独立打开/关闭、WASD 移动不穿墙、R 重置 |
| 018 | `combat-rules.js`、`scenarios.json`（`boss-last-hit`）、顶部“一键 1 HP 残血首领”入口 | 背对挥砍 0 伤不扣血；正面命中触发唯一一次死亡结算（`settlementCount=1`）；连续攻击防重结算；R 重置立刻恢复 1 HP 再打 | 点击「一键 1 HP 残血首领」，先背对挥空再正面挥砍并连按，最后按 R 重试 |
| 019 | `runner.js`（`updateCover`/`updateTargetHp`/`updateWeapon`/`updateDamage` + 安全挤出） | 掩体移至玩家坐标时自动挤出到合法空位；负数/零/未知武器拒绝并保留原值；修改伤害 37 后下一次挥砍立即按 37 结算且保留玩家位置与 `appliedVersion` | 窗口运行中拖动掩体滑杆、改血量与伤害后直接挥砍观察即时生效 |
| 020 | `server.mjs`（Node 内置 HTTP + `fs.watch` + SSE）、`start-lab.ps1` | 修改 `combat-rules.js` 后热重载自动恢复 1 HP/初始种子/出生点且不带入已死状态；注入语法错误时服务截获报错并返回上一可用版本（`X-RiftLab-Fallback: last-good`） | 运行 `start-lab.ps1`，修改 `combat-rules.js` 伤害值保存观察自动回起点，故意制造语法错误观察报错保底 |
| 022 | `director.js`、`director-cli.mjs`、HTTP `POST /api/directive`、页面指令面板 | 指定 `R8-FinalRift` + `heavy-hammer` + 1 HP + 种子 8808 精确构建；非法房号/武器/负血量/越界坐标返回 400 可读错误 | 在「场景指令」页点击「应用指令」「重建同状态」「测试非法参数」 |
| 024 | `scenarios.json`、`scenarios-data.js`、`director.js#loadScenarios` | 内置 4 套场景（含最后一击、贴墙移动、武器伤害对比、一号房标准起点）；混入损坏场景时单条跳过不影响其他可用场景 | 在「场景指令」页逐项点击切换并按 R 连续重置 |
| 048 | `map-roundtrip.js`、`index.html` 3D 等距积木编辑模式 | 左键放置/右键仅删当前层（不误删相邻层）/旋转 90°/撤销重做/保存重开布局一致/地面阻挡同步试玩碰撞 | 切「3D 积木编辑」放置、右键删除、Q/E 旋转、滚轮缩放、Ctrl+Z/Y、保存重开并切回试玩 |
| 049 | `map-roundtrip.js`（稳定 `blockId`、人工锁定、`previewAiUpdate`/`cancelAiUpdate`/`applyAiUpdate`） | 预览阶段零副作用（取消后状态字节级一致）；手工木桥 5 块锁定后应用 AI 周边森林重生成，5 块锁定桥 100% 保留且整次合并可一步撤销 | 点击「加载手工桥梁示范」→「AI 局部重生成周边森林」→ 先取消再重新预览并应用，确认桥梁未变且可 Ctrl+Z 撤销 |
| 051 | `build-asset-palette.mjs` → `asset-palette.js`（源自 050 编目 2,477 条 1.2.2.0 场景资产） | 零英文按中文地貌（森林 306 / 丛林 30 等）与中文别名检索；2 个缺失主文件（`placement="不可用"`）孤立 `.ubulk` 资产在选择器与编辑器双层强制拦截 | 在「中文方块」页搜索“木桥 / 石墙 / 藤蔓 / 篝火”、测试收藏/最近重开保留、点击不可用篝火确认被拦截 |

## 已实测通过的离线命令

```powershell
node tools/RiftLab/build-asset-palette.mjs   # 2477 条资产（森林 306 / 丛林 30 / 不可用 2）
node tools/RiftLab/lab-suite.mjs             # RIFTLAB_FULL_SUITE_OK (10 suites passed)
node tools/RiftLab/view-test.cjs             # LAB_VIEW_LOGIC_OK
node tools/RiftLab/bench.cjs                 # LAB_SMOKE_OK
node tools/RiftLab/convert.cjs --check       # SHARED_ROOM_OK（与 RiftSharedRoom.cs 100% 对齐）
node tools/RiftLab/director-cli.mjs --room R8-FinalRift --weapon heavy-hammer --boss-hp 1 --seed 8808
```
