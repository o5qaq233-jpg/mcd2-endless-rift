# Stage G · 0.1.6 实验续记

原报告 STAGE-G-REPORT.md 在 0.1.5 的证据清单内，保留原件。以下为增量报告。

## 25 · 0.1.5 现场复核
39 项 SHA256 全匹配，部署 Verify 通过。会话 a1c97b9843376c2ed3f393bf378c9dab 见 release/RiftBossProbe-0.1.5/results/events.csv 与 evidence/stageG015-live-*.png。R2 end 到 invalid 约 1001 ms，invalid 到 halt 约 18 ms。三行战斗期 HeroLast 均为 97.60598。源码 TickQuarantine 更新 lastHeroHealth，而 Marker 导出 hLast，故无法确定清理后下降幅度、时点或来源。
## 26 · 0.1.6 构建 01
假设：复查前短暂掉血后恢复可能漏检。仅加强清理后的血量观测，250 ms 轮询，仍须完成目标复查。记录首次下降、最低、末值和失读，出现下降或失读后停止。构建 0 错误、37 警告，见 evidence/stageG-build016-1.log。方法模拟通过，首次解析仅 51/54 条，模拟器输出 97.5999984741211 超过旧解析器小数位上限。下一步扩展小数位到 17 并验证。

## 27 · 0.1.6 回归与真实部署
C# 方法模拟 51 项通过，包括 +250ms 首次下降后回血仍停止、失读中断。解析器接受预期的 54 条测试事件，拒绝畸形输入。隔离安装回滚通过。见 evidence/stageG-auto016.log、stageG-reader016.log、stageG-deploy016.log。
游戏关闭后已从 0.1.5 升级 0.1.6 并 Verify，Stage-A 同样通过。0.1.5 的 39 个证据哈希再次全匹配。见 evidence/stageG-switch016.log。后台监听 PID 47644 于 15:46:19 开始，限 4 小时。未启动游戏、操作标题、修改音量或采集画面。0.1.6 无实机结果。下一步查 RGP016 DropMs 和 DropFrom/DropTo。未知来源不得直接归因毒伤。G3–G5 和 S 仍未过。
