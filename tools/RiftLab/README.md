# RiftLab · 无尽裂隙独立试玩与三维积木工作台

零外部依赖，不依赖《地下城 2》游戏进程与真实存档，窗口可独立关闭。

## 启动方式

1. **直接双击打开（离线零服务）**：打开 [index.html](index.html) 即可试玩、切换常用场景、编辑 3D 积木、检索 2,477 条二代中文方块。
2. **启动本地热重载与 AI 指令服务（推荐用于 020/022/048）**：
   ```powershell
   powershell -ExecutionPolicy Bypass -File tools/RiftLab/start-lab.ps1
   ```
   - 默认直达「1 HP 残血首领」场景（`http://127.0.0.1:4177/?scenario=boss-last-hit`）。
   - 修改 `combat-rules.js` 保存后自动语法校验并热重载恢复起点；若存在语法错误则弹出错误横幅并保留上一可用版本。
   - AI 指令命令行派发示例（022）：
     ```powershell
     node tools/RiftLab/director-cli.mjs --room R8-FinalRift --weapon heavy-hammer --boss 终局残血首领 --boss-hp 1 --damage 55 --seed 8808 --send
     ```

## 模拟边界说明

- **本窗口实测验证范围**：房间几何、防穿墙碰撞与贴墙滑动、角色朝向、武器挥砍距离/角度判定、1 HP 单次死亡结算、地图/血量/伤害热更新与安全挤出、代码热重载、AI 指定场景指令、常用场景库、3D 分层积木编辑、人工锁定与 AI 差异合并、2,477 条中文地貌方块选择与不可用资产拦截；以及 **实战引擎 v2**（100cm 网格 A* 绕障寻路、近战绕柱/远程后撤、弹道掩体拦截、八房波次与大唤魔师技能/召唤清理、翻滚无敌帧/射箭/格挡/感电连锁/战狼协同）、**053/054 森林与丛林主题房**、**023 跨端一致性对照与变异检测**。
- **仍须二代 1.2.2.0 实机验收范围**：原生 GAS 技能、原版怪物 AI 与 NavMesh/Havok 物理、Wwise/Niagara 实机渲染、角色背包与存档零污染。

## 共享真源与离线回归命令

- 共享场景源：[scene.json](scene.json) → `node tools/RiftLab/convert.cjs --check`（同步生成 `scene.js` 与模组 `RiftSharedRoom.cs`）。
- 共享卡池源：[cards.json](cards.json) → `node tools/RiftLab/cards.cjs --check`（同步生成 `RiftCardPool.cs`）。
- 重建中文资产包与场景数据：`node tools/RiftLab/build-asset-palette.mjs`。
- 023 跨端一致性对照与变异检测：`node tools/RiftLab/parity-check.mjs --write-browser-data`。
- 完整离线回归：
  ```powershell
  node tools/RiftLab/bench.cjs
  node tools/RiftLab/convert.cjs --check
  node tools/RiftLab/cards.cjs --check
  node tools/RiftLab/view-test.cjs
  node tools/RiftLab/lab-suite.mjs
  node tools/RiftLab/sim-engine-test.mjs
  node tools/RiftLab/theme-rooms-check.mjs
  node tools/RiftLab/parity-check.mjs
  ```
