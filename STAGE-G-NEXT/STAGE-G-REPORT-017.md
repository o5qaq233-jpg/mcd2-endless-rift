# Stage G · 现场和独立关卡实验

## 28 · 0.1.6 存档预备
TitleId 6B9DE498 与公共文档 MicrosoftStore/RUNE 对应目录吻合。角色、GlobalSaveDataDefault 和探针 Trail 时间也吻合。游戏关闭时复制全部 38 文件，原目录二次哈希一致，在工作区另一位置验证恢复副本一致。证据 evidence/stageG-save016.log，脚本 stageG017/Snapshot.ps1。备份只留本机，不打包。不等于已证实实际读档恢复，S 仍关闭。
## 29 · 0.1.6 自动测试启动
15:53:25 以最小化方式启动 Dungeons，PID 66300/62200。没有替用户操作鼠标或键盘。暂未收到标记，见 evidence/stageG-watch016.log。无标记无法断言具体阻点，不盲目重启。
## 30 · UE 5.6.1 白盒 01
独立项目 stageG017/Whitebox，隐藏命令行生成 EmberSluice UWorld，17 个结构块、出生点、战斗点、支路、出口和导航体。build1.log 退出 0。下一步独立重载核对碰撞和寻路。
## 31 · 白盒重载 02
独立重载后 17 处碰撞边界与设计一致，导航体覆盖 38×30 米。build2.log 失败点为 Python 的 NavigationSystemV1 没有 build 方法。下一步直接查询已加载的导航路径。
## 32 · 白盒 03–04
build3.log 直接查询三条路径均 False，日志提示缺少 RecastNavMesh。首次命令行参数引号错误，未启动 UE。修正后调用 ResavePackages -BuildNavigationData 仅针对 EmberSluice，build4.log 明示使用 35 cm 半径生成导航，退出 0。下一步重新加载找路。
## 33 · 只读门探针构建 01
假设：同版本 NeoRuneExtended 能编译目的地和任务 getter。构建命令误指向旧探针，未编译，证据 evidence/stageG-builddoor-1.log。下一步改项目路径。
## 34 · 地图验证和烹饪
build5.log 独立重载 17 处碰撞和三条寻路均通过。build6.log 走 Windows unversioned Cook 得到 .umap/.uexp，retoc UE5_6 转换并 unpack 确认 Dungeons/Content/Mods/RiftLab/Maps/EmberSluice.umap。见 stageG017/zen 和 evidence/stageG-zen*。没有挂载到实机，C0 未过。
## 35 · 门探针 0.1.0 构建 02
更正工程路径后 Release 一条警告零错误，部署隔离和解析模拟通过。证据 evidence/stageG-builddoor-2.log、stageG-door-deploy.log、stageG-door-read.log。无实际门快照。游戏运行期间未装。
## 36 · 0.1.6 启动判别
仅读取本机独立 NeoRune_RiftBossProbe_Trail 最后启动项，15:53:39 start Menu_Spicewood，未见后续关卡和 RGP016。未按 Enter，不反复启动。
## 37 · 0.1.7 只读效果对照
1.2.2.0 dump 有 GetActiveEffects 和 GetGameplayEffectFromActiveEffectHandle。保留 0.1.6 安全门。新增请求前、清理后、隔离掉血停机时的英雄效果类名快照。只读，最多 12 项。Release 编译 37 警告、0 错误，见 evidence/stageG-build017-1.log。单独诊断包，没有在游戏运行期间替换 0.1.6。
## 38 · 模拟与纠错
首轮模拟编译器拒绝 object 与 Type 的比较，改为 object.Equals。随后“清理后与掉血时均有新增效果”断言未通过，检查发现模拟器 R2 在预检时已有同名效果，排除它符合预期。保留负例，新增 R1 独立阳性对照。55 项实际 C# 模拟断言和读取器正负例通过。见 evidence/stageG-auto017.log、stageG-reader017-3.log、stageG-deploy017.log。未证明具体伤害来源。
## 39 · 结论
A0/G1 有 0.1.5 双方血量和实例证据；G2 有敌对、英雄掉血和口述攻击证据，缺玩家攻击导致 Boss 掉血的实测。G3 未测，G4 只验证旧版目标无效，G5、S 未过。B0 只读包已编译，未确认现场可用门。独立 UWorld 已烹饪且离线导航通过，实机 C0 未过。未改 StageF 发布、未接入真 Boss、未调用旅行或任务写接口。
下一步首先在当前菜单进入离线测试关卡并读取 results。若 0.1.6 仍有下降，游戏关闭后才考虑切换 0.1.7 进行效果差异对照。测试后正常退出，在完全关闭时运行 stageG017/Snapshot.ps1 -Name post016 对比 pre016。备份恢复只在独立副本演练，不自动覆盖真实存档。要恢复原型，关游戏后用当前版本 Install.ps1 -Action Uninstall，再用原始 StageF 0.7.0 Install.ps1 -Action Install 和 Verify。
## 40 · 0.1.6 实机自动三轮完成
2026-12-20 16:05:44 +08:00，用户进入游戏后，0.1.6 无战斗输入自动导出 done/rounds-complete。假设：更严格的复查窗在没有新增伤害时仍能连跑。会话 b915000443780790ff4e7a9182d128eb 3 轮开始、3 轮结束、3 轮目标无效，ValidAudit、MissingAudit、GateViolations 均 0。证据 evidence/live016-b915000443780790ff4e7a9182d128eb/，已归档五份分析文件及 SHA256。
每轮 Boss HP 1000，Targetable 和 Hostile 均 YES。R1 5097ms 超时，Hero 100；R2 1512ms 掉至 90.124664；R3 1515ms 掉至 80.249329。3 次清理后复查各有 3 个有效窗口样本，未报告新增掉血或失读。上轮持续伤害未在该会话复现，不能认定已消失。掉血来源未单独归因。
结论：A0/G1 和非击杀重复测试通过，G2 有敌对和英雄受伤证据。未验证玩家攻击导致 Boss 受伤、原生击杀、召唤物清尽、存档恢复或击杀循环。下一步在游戏正常关闭后做 post016 存档对照，控制真实非致命攻击测试。未切换部署。
