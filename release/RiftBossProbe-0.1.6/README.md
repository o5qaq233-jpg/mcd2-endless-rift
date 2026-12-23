# RiftBossProbe 0.1.6 · 清理后血量诊断

仅限游戏 1.2.2.0 的离线单人测试英雄。进入可游玩世界即自动测试，最多三轮。不要在正式档使用。无需打开 Mods 或发送战斗输入。英雄仍有死亡风险，毒云和召唤物未确认清理。不会自动启动游戏、操作标题页、击杀目标、拾取或修改音量。
沿用 0.1.5 的关卡门、3 秒预检、5 秒观察上限、单目标清理、1 秒复查、4 秒隔离及 50% 生命下限。在清理与复查之间每 250ms 尝试采样。若测到比清理时或随后的峰值下降超过 0.05，即使已经回血也停止后续轮次。采样读数无效或环境异常也会阻止下一轮。若游戏暂停 Tick，间隔可能更长。
用 Read-Rift.ps1 读取 Saved/Logs 下 RGP016 文件名，默认单次，可指定 -WatchSeconds 7200。结果位于 results 下的 events.csv、summary.csv、sessions.csv、analysis.json 和 analysis.txt。战斗期 HeroLast 保持原义。清理后看 events.csv 的 PostCount、PostMin、PostLast、DropMs、DropFrom、DropTo、Gap。DropMs 从清理返回起算，表示首次测到下降的毫秒数，不能反推出攻击者。x 表示未知。Gap 表示明确读数或上下文异常。审计行截至复查前，终止行覆盖该轮后续隔离。正常推进下一轮时不额外导出隔离期结束行。
关闭游戏后使用 Install.ps1 -Action Install 或 Verify 或 Uninstall。回滚时先卸载 0.1.6，再用原包安装并 Verify 0.1.5，或只恢复 StageF。不要同时安装探针和 StageF。该版仅通过离线模拟，未实机验收。
