# 无尽裂隙 0.4.5 · P0 测试包

[短测清单](LIVE-VERIFY-CHECKLIST.md) · [开发看板](../../.scratch/endless-rift-roadmap/TASKBOARD.md) · [旧版超时证据](../../.scratch/endless-rift-roadmap/evidence/001-session-044.md)

适用于二代 1.2.2.0。只用于测试角色。尚未证明背包、绿宝石、主线和属性完全隔离，旧版曾出现回城空白。本包没有解决这些问题，不能视为正式发行版。

## 变化

- 012 在八个房间的地板外沿建四面石墙，高 520 cm，保留异常坠落保护。建墙失败不在错误地点开始刷怪。
- 013 按当前地板半宽和半深判断越界。贴边的合法位置不会被固定半径拉回。越界或坠落后选择附近避开掩体的位置。新增 RGBD045 标记，区分 fall 与 outside。
- 014 普通裂隙战斗不再沿用 120 秒观察时限。未清关的房间不计完成。生成无回调仍有 8 秒超时，失败后清场并处理迟到的怪物。专用限时挑战由 042 实现。

## 本地验证

构建时将 .NET 10 放在 PATH 首位，配置 SDK 1.2.0 本地包源。先运行 dotnet build probes/RiftBossProbe-0.4.5/RiftBossProbe.csproj -c Release -p:NeoRuneInstall=false，再运行 tests 下的 Assets045、Auto045、Reader045、SaveIsolation045、Deploy045。Assets045 接受 -Retoc 指定本地 retoc.exe。后两项需匹配当前清单的本机发布载荷。校验样本来自模拟环境。

## 安装与回滚

Git 内只保留源码和脚本。完整本地包在 payload 下有 .pak、.ucas 和 .utoc 三件套。缺件或校验不一致时不要安装。在游戏关闭且已有旧版备份时，使用对应旧版 Install.ps1 -Action Uninstall，再使用本版 Install.ps1 -Action Install，最后执行 -Action Verify。回滚时反向操作。安装脚本拒绝覆盖已有模组目录。勿混用版本或手动覆盖其他模组。
