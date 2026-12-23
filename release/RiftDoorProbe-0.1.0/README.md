# RiftDoorProbe 0.1.0 · 已加载门只读快照

独立试验版。与 Boss 试验分开运行。关闭游戏后使用 Install.ps1 -Action Install、Verify、Uninstall。仅限离线单人测试英雄。进入可玩世界稳定约 2 秒后扫描一次。只读取 QuestRunner 活动任务数量、关卡名、玩家位置和当前已加载的最多 24 个传送门。只导出本机 RGD010 文件名，不打开门、不切图、不修改任务。SDK 诊断槽可能自动写入。
运行 Read-Doors.ps1 得到 results/scenes.csv 及 doors.csv。空集仅代表当时未加载。Active、Locked、WeeklyLocked 是快照；Candidate 不能证明可通行。Complete=False 时核对是否截断或少文件。~ 编码下划线，! 表示不可编码字符，+ 为截断。编译和模拟通过，尚未在游戏内运行。
