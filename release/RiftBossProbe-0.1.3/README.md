# RiftBossProbe 0.1.3
仅供 1.2.2.0 离线单人测试英雄。游戏关闭后通过 Install.ps1 -Action Install、Verify、Uninstall 管理。测试时保留 BlueprintLoader 和 Stage-A，临时卸载 StageF。
在空旷处选测试 1 后立即 Esc 三次，远离 Boss，不攻击或拾取。英雄首次连续有效读数下降超过 0.05、死亡事件或满 5 秒即请求清理目标。允许手动结束。毒云和召唤物可能仍在，无法保证生存。
安全后看摘要。BOSS HP 和 HERO HP 为首次、最低、末次有效值。valid 是有效帧数。EVER 为曾出现 YES，没有有效值显示 ?。DROP 为首次下降，END 为结束原因。Cleanup issued 只代表已发请求。
同关复活后可从 Mods 选择复看本关上次摘要并关闭菜单。仅保存在当前探针实例内，切图、重载或退出可能丢失，不写入存档。测试后退出游戏卸载探针并恢复 StageF。
