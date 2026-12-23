# 0.3.1 · 《无限裂隙》独立 6+2 地图完整雏形（RiftCircuit8 + 杀敌过关 + 归属清理 + 内存隔离）

0.3.1 在 0.3.0 全部安全门、原生 GAS 技能激活、独立死亡判定、归属召唤物清理与 8 关状态机的基础上，正式接入 **UE5.6 Cook 并 Zen 打包的独立 6 普通 + 2 Boss 白盒地图 `/Game/Mods/RiftLab/Maps/RiftCircuit8`**（`RiftCircuit8_P.pak/.ucas/.utoc`）：

1. **游戏内独立 6+2 地图流式加载（零 `OpenLevel`）**：
   - 进入裂隙前自动记录英雄在 `Overworld` 的原位坐标与朝向；
   - 通过 `ULevelStreamingDynamic.LoadLevelInstance` 将 `RiftCircuit8` 加载至高空隔离坐标（`Z = 50000`，与 `Overworld` 零碰撞），加载就绪后 `K2_TeleportTo` 将英雄传送至当前房间入口（R1–R3 普通蓝青灯标、R4 中段 Boss 红灯标、R5–R7 普通、R8 终极 Boss 红灯标），单关战斗窗口 30 秒，允许完整打死 Boss 推进下一关；
   - 退出（`ExitRift`）或通关后自动将英雄传回 `Overworld` 原位并卸载独立地图（`SetIsRequestingUnloadAndRemoval(true)`）。
   - 安全降级：若独立地图未加载就绪，绝不把英雄传向虚空，自动记录 `RGW031_*_0_0.png` 并在原地安全降级运行。
2. **完整 6 文件一体化部署与回滚**：`Install.ps1` 统一校验与管理 `RiftBossProbe_P.{pak,ucas,utoc}` + `RiftCircuit8_P.{pak,ucas,utoc}`，卸载时一次性干净回滚。
3. **新增地图状态协议**：`RGW031_<session>_<run>_r<room>_<loaded01>_<tp01>.png`，`Read-Input.ps1` 输出 `rift_map.csv`。
