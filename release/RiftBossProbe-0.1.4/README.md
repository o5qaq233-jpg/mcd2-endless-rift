# RiftBossProbe 0.1.4 · 离线单人非击杀自测

仅用于游戏 1.2.2.0 的离线测试英雄。进入空旷可战斗区域，在 Mods 齿轮点「自动测试 1 次：Soul Witch」，立即 Esc 三次并远离。可先选「仅自检」验证导出，不生成。禁止攻击或拾取。别在营地、多人、任务目标或原生怪旁运行。

预检约 3 秒。非单机、分屏、角色变化、无效或下降的英雄 HP、没有成功写出 ready 标记都会阻止请求。当前只自动跑一轮。每 250ms 采样，首次掉血、死亡、无效读数或满 5 秒请求清理。清理后约一秒复查目标有效性。仍可能死亡或残留毒云、召唤物。看见残留请离开，不要重复生成。

导出通过引擎在 Saved/Logs 下生成 RGP014_ 开头的空白 2×2 PNG，数值在文件名中。没有截图、剪贴板、网络或脚本伤害。SDK 自带 Trail 可能写独立诊断槽。实机输出路径与导出能力待验证。若无导出，同一实例可复看摘要或看失败 HUD。
Read-Rift.ps1 默认只读本机 Dungeons2/Saved/Logs 中该前缀的文件名和元数据，输出 results/events.csv、summary.csv。WatchSeconds 可设 0 至 14400，默认单次。CSV 的 x 和 NA 为未知。Boss 和 Hero 按首值、最低、末值排列。valid 表示清理后仍有效，invalid 也不能证明击杀或召唤物已清。若只有 ready，结束未确认。
测试版本不可与 StageF 同时运行。关闭游戏后执行 Install.ps1 -Action Verify 或 Uninstall。恢复原 StageF 后再 Verify。
