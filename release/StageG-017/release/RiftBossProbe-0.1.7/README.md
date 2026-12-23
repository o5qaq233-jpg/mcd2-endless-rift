# 0.1.7 · 清理后效果对照

仅用于 1.2.2.0 离线测试英雄。进入满足条件的可游玩世界后自动生成 Soul Witch，最多三轮。保留 0.1.6 的单目标清理、1 秒复查、4 秒隔离、掉血停机和 50% 生命下限。存在死亡和残留风险，禁止在正式英雄上测试。未做原生击杀试验。
在游戏关闭后使用旧版对应 Install.ps1 -Action Uninstall，然后本版 Install.ps1 -Action Install 与 Verify。不能与 StageF 同时运行。要回滚先关闭游戏，卸本版再装回原版并校验。没有任何自动按键或标题页绕过。
Read-Rift.ps1 -WatchSeconds 7200 读取本机游戏 Saved/Logs 下 RGP017、RGFX017 文件名。主报告见 results。effects.csv 的 pre 是请求前，end 是请求清理后，drop 是隔离期因掉血停机时。每阶段最多记录 12 个效果类。Complete=False 表示截断、分片不完整或标识不可用，缺行不是空效果。仅 ComparableAtDrop=True 时可解释 PersistentAtDrop，它表示前置样本未见且 end 与 drop 均存在的类名。不能据此证明效果由本次 Boss 施加、导致掉血或应当移除。额外导出有磁盘开销，游戏表现未验证。引擎会写独立 Trail。绝不对角色执行驱散。
