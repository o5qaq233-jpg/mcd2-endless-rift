# 技术资料与资产索引

[项目入口](README.md) · [当前决策](ROADMAP.md) · [工单](TASKBOARD.md)

## 版本与可用性

[0.4.4 脱敏时间线](evidence/001-session-044.md) · [0.4.5 离线验证与实机缺口](evidence/045-arena.md)

0.4.5 用房间实际尺寸判断矩形边界，FindLanding 选择附近避开掩体的位置。RGBD045 标记记录异常坠落或水平越界。普通战斗不使用旧观察期限，生成等待仍有时限。

|来源|归档范围|开发前检查|
|---|---|---|
|Git 基线 099cef8|0.4.0 及历史资料、旧白模工程|查看当前提交，核对对应版本，不以工单编号猜测游戏版本|
|[0.4.4 归档](../../ARCHIVE-044.md)|0.4.1–0.4.4 源码、测试、发布脚本及三篇补充研究|本地构建产物与完整日志未入库，运行前核对版本与依赖|
|本机游戏 1.2.2.0|SDK 反射库、C# 绑定、已提取资产和实机遥测|这些材料没有证明持有完整官方可编译工程。实测记录和敏感信息留本地|

本机 0.4.4 对应 probes/RiftBossProbe-0.4.4、release/RiftBossProbe-0.4.4、tests 下的 Auto044、Reader044、Deploy044、SaveIsolation044。工程报告的本机增量在 STAGE-G-REPORT-018.md 第 80–81 节。以上源码、报告和脚本均已入库。

## 知识库

- [一代 Tower 研究与仓库核查](../../STAGE-G-NEXT/original/STAGE-G-HANDOFF/research/TOWER-SYSTEM-RESEARCH.md) · [原设计总览](../../STAGE-G-NEXT/original/STAGE-G-HANDOFF/handoff/original-plan-v1.1/00-START.md) · [奖励与行业参考](../../STAGE-G-NEXT/original/STAGE-G-HANDOFF/handoff/original-plan-v1.1/03-奖励商店与地图推进.md)
- 一代资料包含社区还原线索、攻略数据和官方行为描述。逐项核实掉落等问题，攻略推荐不能证明内部实现。
- 二代先核对 SDK 提供的类型、绑定及版本，再回查对应资产和实测行为。002–004 负责补齐检索链路，050 负责可用资产目录。

## 角色与返回

[维度切换与坠落机制](../../STAGE-G-NEXT/original/STAGE-G-HANDOFF/research/stageG-native-dimension-and-killzone.md) · [历史需求差异](../../STAGE-G-NEXT/original/STAGE-G-HANDOFF/research/stageF-plan-gap.md)

[研究目录](../../STAGE-G-NEXT/original/STAGE-G-HANDOFF/research/)补充文档 stageG-042-navmesh-gear-spawnvfx.md。可查 RiftArmory 的入场快照、清理、异常恢复，以及 ModActor 的返回锚点和光照撤销。重点检查物品身份、三个护符槽、分解收益、印记和远程属性恢复。旧版模拟存档检查不能证明实际角色无变化。

## 战斗

[怪物候选](../../STAGE-G-NEXT/original/STAGE-G-HANDOFF/research/stageF-mob-candidates.md) · [历史切换实验](../../STAGE-G-NEXT/original/STAGE-G-HANDOFF/research/stageF-scene-transition-options.md)

本机文档 stageG-044-ai-navmesh-collision-balance.md。普通房半宽 1800，而旧回拉半径为 1750。进入房间时 nav0 只说明当时采样未就绪。第七房超时与后续结束标记需结合状态机确认。区分请求生成的标签与真正进入战斗的敌人。

## 试玩和地图

[UE 5.6 白模工程](../../stageG017/Whitebox/RiftLab.uproject) · [八房数据](../../stageG017/Whitebox/rift_circuit_8rooms.json) · [生成及通路检查脚本](../../stageG017/Whitebox/generate_8room_whitebox.py)

旧白模可作数据样本。运行前检查脚本写入目标，避免覆盖人工地图。AI 生成和用户精修使用同一版本的数据，保留稳定标识、锁定和冲突预览。与实机比较时记录同一场景、种子、血量、攻击、碰撞和死亡事件。

## 玩法

[规则样本](../../STAGE-G-NEXT/original/STAGE-G-HANDOFF/handoff/original-plan-v1.1/rules.json) · [离线参考实现](../../STAGE-G-NEXT/original/STAGE-G-HANDOFF/handoff/original-plan-v1.1/reference.mjs) · [规则验证](../../STAGE-G-NEXT/original/STAGE-G-HANDOFF/handoff/original-plan-v1.1/verify.mjs) · [奖励与商店](../../STAGE-G-NEXT/original/STAGE-G-HANDOFF/handoff/original-plan-v1.1/03-奖励商店与地图推进.md)

旧稿用于追溯思路。请先读[本轮决定](ROADMAP.md)，特别是第 4 和第 8 房、路线可见性、零带回及图腾试验。

## 界面

[节奏与界面设计](../../STAGE-G-NEXT/original/STAGE-G-HANDOFF/handoff/original-plan-v1.1/04-节奏与界面交付.md) · [离线界面原型](../../STAGE-G-NEXT/original/STAGE-G-HANDOFF/handoff/original-plan-v1.1/UI.html)

本机 0.4.4 的 RiftMenus 对应选装、奖励和分支。背景与光照分析见[研究目录](../../STAGE-G-NEXT/original/STAGE-G-HANDOFF/research/)的 stageG-044-dimension-isolation.md。验证默认焦点、返回路径、输入设备切换以及离场恢复。

## 验证

区分静态检查、模拟回归、独立试玩与真实游戏。提交结论时注明版本、最短复现、预期、实际结果、剩余风险和脱敏证据。只在测试角色验证；禁止借故操作其他角色。

## 新资料如何入库

在本目录下按需新建 research/ 记录分析结论、catalog/ 记录可共享资产元数据、evidence/ 存放脱敏验证摘要，并在这里补相对链接。原始游戏资产、二进制、第三方源码包、存档与未脱敏日志保留本地。可共享索引按下表登记。

|中文功能及别名|游戏与版本|类型或资源标识|来源与定位|证据级别|限制与失败案例|关联工单|
|---|---|---|---|---|---|---|
|怪物回中、越界|Mod 0.4.4|TickArenaContainment|本机 ModActor|源码检查|固定半径误判，修复待实测|[013](issues/013-enemy-bounds.md)|
|首领奖励、印记|Mod 0.4.4|SealBossPayout|本机 ModActor|源码检查|现阶段应隔离永久收益|[010](issues/010-progress-isolation.md)|
|地图、白模|RiftLab 旧工程|rift_circuit_8rooms|上方八房数据|离线样本|与当前运行时尚需对齐|[021](issues/021-shared-rules.md)|
