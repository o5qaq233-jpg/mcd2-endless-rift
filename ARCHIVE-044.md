# 无尽裂隙 · 0.4.4 工程归档

[首页](README.md) · [看板](.scratch/endless-rift-roadmap/TASKBOARD.md) · [研究索引](.scratch/endless-rift-roadmap/KNOWLEDGE.md)

## 归档范围

0.4.1 至 0.4.4 各自保存源码、构建配置、测试、发布脚本及原校验清单。以 [0.4.4 源码](probes/RiftBossProbe-0.4.4) 为本轮修复起点。[工程记录](STAGE-G-REPORT-018.md) 第 78–81 节和[研究资料](STAGE-G-NEXT/original/STAGE-G-HANDOFF/research)记录历史方案。现行开发约束和实机缺口见[路线](.scratch/endless-rift-roadmap/ROADMAP.md)。

- 游戏版本 1.2.2.0，.NET 10，NeoRuneExtended.Sdk 1.2.0。按需配置 NuGet.Config 的本地源，或使用已准备好的 SDK 缓存。安装开关默认关闭。
- 原机按各自 SHA256SUMS.txt 复核 12、12、9、9 项。Git 中仅保存脚本、文档和校验值。三件套、外部地图、提取资产、真实日志、临时夹具、个人工具与存档不随源码同步。
- [0.4.4 发布目录](release/RiftBossProbe-0.4.4) 只供查阅。发布校验值绑定原始构建，重新构建后须单独生成并验证新包。不能把缺少 payload 的 Git 目录当成可安装版本。

## 离线复现

在项目根目录运行。自动回归和读取器使用虚拟世界，无法替代实际存档或导航验收。

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tests/Auto044.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tests/Reader044.ps1
dotnet build probes/RiftBossProbe-0.4.4/RiftBossProbe.csproj -c Release -p:NeoRuneInstall=false
```

Deploy044 需要本机原始发布载荷，在模拟安装目录运行。SaveIsolation044 依赖本地资产审计输出 evidence/stageG-assets044.log，仅验证模拟存档。实机以相应版本的短测清单和玩家反馈为准。
