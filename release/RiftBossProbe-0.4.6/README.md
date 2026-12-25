# 无尽裂隙 0.4.6 · 测试包

仅供本地二代 1.2.2.0 单人测试角色。优先核对装备与绿宝石，再验证回城、手柄和玩法。[试玩清单](LIVE-VERIFY-CHECKLIST.md)

- 本局发放的装备逐件登记，不通过分解回收。未知来源保留并记差异。旧日志、角色身份或物品 UID 不一致时会阻止进入。不要删除恢复记录来强行开局。
- 禁止永久印记收支。敌方经验倍率、原版任务和掉落仍需实测，无法保证主世界零变化。不要用主角色。
- 第二房改用内凹轮廓。首房主要碰撞、清关碎片和轻量实验共享配置。强化卡按标识生效，当前路线展示战斗波数与碎片，首领只显示一个入口。开局菜单支持显式焦点导航。
- 退出时三次比较分别看离场、场景清理和重进。脚下不安全或传送失败时保留场地，自动尝试五次后可再次点击退出。

## 开发复现

仓库根目录执行 node tools/RiftLab/convert.cjs --check 和 node tools/RiftLab/cards.cjs --check。改动源 JSON 后去掉 --check 重新生成。运行 tests/Auto046.ps1，用 .NET 10 与 NeoRuneExtended.Sdk 1.2.0 构建 probes/RiftBossProbe-0.4.6，保持 NeoRuneInstall=false。tests/Assets046.ps1 需提供 retoc 路径。

安装器按 SHA256SUMS.txt 对应的本地构建管理三个文件。Git 不包含 payload。重新编译得到的文件与本包校验值不相同时不能混用。游戏关闭且旧版已完整备份移出模组扫描目录后才能执行 Install.ps1 -Action Install。Verify 可只读校验。回退时先关闭游戏，确认没有未恢复记录，使用本版 Uninstall 再还原旧版完整目录。安装器不会处理其他模组。
