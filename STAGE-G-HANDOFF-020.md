# Stage G 交接方案 020 · 参照《地下城 2》官方“筛界”维度切换重构 + 选装 UI + 真实野怪波次

生成时间：2026-12-20 20:46 GMT+8  
工作根目录：`C:/Users/juro0/Documents/ChatGPT/无限裂隙`  
前置报告：`STAGE-G-REPORT-018.md`（已写至 §76）

---

## 1. 当前最新状态（0.3.9 已部署基线）

- 当前已部署版本：`RiftBossProbe-0.3.9`（9 文件：`RiftBossProbe_P.{pak,ucas,utoc}` + `RiftCircuit8_P.{pak,ucas,utoc}` + `RiftCage_P.{pak,ucas,utoc}`），离线验证 74 项模拟 / 20 项读取 / 4 项部署 / 15 文件 SHA256 全通过。
- **已实机证明的能力**：
  - `FindMeleeAbility()` 从英雄 83 个真实技能中精准选中 `Default__GA_PlayerMeleeAttack`，`asc.TryActivateAbility(meleeHandle, false)` 实机返回 `True`；
  - 归属召唤物清理实机通过（`RGS035 = o2_c2_u1457_a0`，精准清理 2 个归属物、跳过 1457 个无关对象、+1s 残留 0）；
  - `ULevelStreamingDynamic.LoadLevelInstance` 实机成功加载游戏内真实 Procedural 战斗区块（`RGW036 = real_1_1`）；
  - `K2_SetActorLocationAndRotation(..., bSweep=false, bTeleport=true)` 实机传送成功。
- **用户最新授权边界**：
  - 允许写入当前**测试角色**的属性（`SetNumericAttributeBase`）与存档（`ModSave`），**严禁触碰用户的另一个角色**。
  - 允许部署、启动与关闭游戏进行验证（执行前正常 `CloseMainWindow`）。

---

## 2. 本次新对话的首要任务（用户明确提出）

### 任务 A：参照《地下城 2》源码与解密资源，查清官方“切场景 / 加载 / 进入筛界维度”的真实做法
1. 查阅方案与工作区中引用的《地下城 2》解密资源/源码线索（含 `STAGE-G-NEXT/original/STAGE-G-HANDOFF/research/`、`1.2.2.0.json.gz`、`C:\Game\Minecraft underground 2\dixiacheng2\ziyuanwenjian\` 中与筛界/传送门/过场加载相关的资产与蓝图/C++ 类）：
   - 重点查 **切换场景与加载动画（TransitionScreen / Loading / Portal）** 的具体机制；
   - 特别查 **进入“筛界（Sift / Portal / Dimension）”时那种像切换了维度的视觉与场景切换效果** 是怎么实现的；
   - 彻底替代当前“把区块挂在 `Z=50000` 高空再把人传上去”的权宜方案，解决高空悬浮穿帮问题。

### 任务 B：解决 0.3.9 实机暴露的 4 项体验问题
1. **缺少游戏内可视化选装界面**：目前制式套（破阵者/巡林客/引雷师/兽群守望者/直接进入）与过关三选一强化卡全挤在 `ESC → Mods` 菜单里，进入裂隙时没有弹出可点击的选装/选卡 UMG 界面（需用游戏内可交互 `ScreenWidget` / `UButton` 做出真正的开局选装与过关选卡 UI）。
2. **Boss 站在虚空边缘并掉下虚空**：目前 `BeginWaveSpawn` 把敌人刷在英雄正前方 165cm，若英雄面朝边缘或区块地形有落差，Boss 会直接站到边缘掉进虚空；必须改为**在已验证的平坦安全地面中心（且经 `LineTraceSingle` 确认脚下有实体地面 + 位于物理硬空气墙安全内圈内）生成敌人**，并给敌人也加防跌落/空气墙约束。
3. **普通关没有野怪、一开始就刷女巫 Boss**：目前 8 关全部复用 `SW.Mob.Witch.Type3` 且每关只刷 1 只，导致玩家一进第 1 关就看到女巫 Boss；必须从游戏真实标签配置/资产中查出**真实普通野怪标签**（如僵尸、骷髅、蜘蛛、苦力怕等），做到：
   - 第 1–3、5–7 普通关刷新成群普通野怪（分波次清完进下一关）；
   - 仅第 4、第 8 关刷新 Boss（如 `SW.Mob.Witch.Type3` 或其他已证实 Boss）；
   - 真正体现“一关一关推进”的肉鸽闯关节奏。
4. **物理硬空气墙与传送门过渡打磨**：结合任务 A 查到的官方筛界/传送门实现，确保每关封闭无漏缝、进出有完整传送门与加载动画、绝不出现高空虚空。

---

## 3. 常用构建与目录路径

- 工作根目录：`C:/Users/juro0/Documents/ChatGPT/无限裂隙`
- 最新源码：`probes/RiftBossProbe-0.3.9/`
- 最新打包：`release/RiftBossProbe-0.3.9/`（含 `RiftBossProbe_P.*` + `RiftCircuit8_P.*` + `RiftCage_P.*`）
- API Dump：`.dotnet/.nuget/packages/neoruneextended.sdk/1.2.0/tools/api/1.2.2.0.json.gz`
- .NET 10 构建环境：
  ```powershell
  $env:DOTNET_ROOT='C:\Users\juro0\Documents\Codex\2026-12-19\new-chat-2\work\dotnet10'
  $env:DOTNET_ROOT_X64=$env:DOTNET_ROOT
  $env:DOTNET_HOST_PATH="$env:DOTNET_ROOT\dotnet.exe"
  $env:PATH="$env:DOTNET_ROOT;$env:PATH"
  $env:NUGET_PACKAGES='C:\Users\juro0\.nuget\packages'
  ```
- 每次实验结果继续追加写入 `STAGE-G-REPORT-018.md`（从 §77 起）。
