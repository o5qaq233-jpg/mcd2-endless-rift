# 「无限裂隙」今日进展交接（2026-12-20 02:22，StageF 0.7.0 已实机验收）

## 一句话 / 当前到哪了

**StageF 0.7.0「无限裂隙 · 两章远征原型」已完成最终实机验收：一局连续打满第一章 8 只→R5 首领压力占位/首领赐福→R7 岔口抉择→继续第二章 18 只（含 R9/R11/R12 两波×2、R13 两波×3）→26/26 `RESULT: COMPLETED`；同一最终版还实机通过 R7 撤离（8/26、+5 印记仅内存、不再生成）、Completed 后同实例新开一局、Interrupted 后同实例新开一局（后者在修 UI 前的同逻辑构建）。**  
**当前部署 = BlueprintLoader + Stage-A + `EndlessRiftStageF 0.7.0`（final 修正版）**；StageE 0.6.0、StageD 0.5.1、RiftBlessingProbe、RiftBossProbe 均已从 `~mods` 卸载但发布保留；游戏已关闭，无 Dungeons 进程；StageF Verify 和 Stage-A Verify 通过。  
**先读**：`STAGE-F-REPORT.md`（完整证据/边界/未测）、`INFINITE-RIFT-PROTOTYPE.md`（怎么玩）、`STATUS.md`（全局索引）。当前源码 `probes/EndlessRiftStageF/`，发布 `release/EndlessRiftStageF-0.7.0/` 与 `release/EndlessRiftStageF-0.7.0.zip`（README、安装器、SHA256SUMS、源码/解包 metadata 均已入包；证据清单 `evidence/STAGE-F070-EVIDENCE-SHA256.txt`）。

## StageF 最终验收结果（2026-12-20 02:10–02:21，真实游戏窗口 CUA）

- 环境：MCD2 v1.2.2.0，窗口 962×572；离线测试英雄；全程窗口定向鼠标/键盘（左键近战、E 药水）、未脚本伤害/清场/改内存/写背包；最终以截图 HUD/Toast 为准。CUA 自动模态判断改用中性灰按钮带（`takeover/tmp/ui_probe.py`），避免暗蓝地形误报。
- **继续通关**：02:10:42 R1 开始；R2 首项 FURY `DMG1.2`；R3→R4 首项 FURY-II `1.45`；R5 清 3 只→模拟收据 `1 boss/5 marks`→R6 卡面「首领赐福」点首项 RIFT-FURY `1.80`；R7 点继续→R9 两波共4只到总12/26→R10 「回响补给 III」点首项 ECHO-FURY `2.10`→R11 两波共4只→R12 两波共4只（17/26时 HUD `R12 WAVE1/2`）→R13 两波×3（23/26 时为第一波清后待发第二波）→**02:16:14 抓到 `COMPLETED`：`TOTAL KILLS 26/26 WAVE 2/2 SPAWNED3 ALIVE0 DEFEATED3`, `BOONS ... (cleared)`, `DMG 1.0`, `RECEIPT ... sealed bosses 2, marks 15 | unsealed: none`, `time 5:24`**。之后持续输入三分钟终态仍保持。
- **卡面/数值修复**：StageE 遗留单菜单 static bug 导致 R4 仍显示第一组余烬文案（实际施加 FURY-II+.25 正确）；StageF 初版 R6 同样。final 改 5 个独立硬编码 `ModMenu` 类，`STAGE-F070-MENU-EVIDENCE-BOARD.png` 证实 R2=补给 I 余烬、R4=补给 II 超频、R6=首领赐福 裂隙、R7=岔口抉择 两按钮，四次点击 Toast/HUD 与卡面一致。`STAGE-E-REPORT.md` 顶部已更正。
- **撤离**：Completed 后同实例新局→R1..R7 各首项→R7 第二按钮（y318）→ **`RESULT: EXTRACTED - CH 1/2, bosses 1/2, marks +5 (memory only), time 0:30`**、`BOONS ... (cleared)`、`DMG 1.0 / MOVE 1.0`、`unsealed: none`、HUD 总8/26 后不再生成；见 `evidence/stageF070-extract-06-after-click.png`、总览板 B 区。
- **同实例重开**：Completed 后按钮实际 Toast `previous run cleared in memory - new run armed in this level instance only`→`in-memory armed run consumed - R0 ENTRY`，新局完整走到 R7 撤离（`stageF070-extract-01-newrun-after-complete-toast.png`）。Interrupted 后同实例重开在修 UI 前同逻辑构建成功：`stageF070-a2-current-after-delay.png`、`stageF070-f1d-newrun-armed.png`、`-started.png`；最终版只在同一 `ResetForNewRun` 逻辑上修菜单类，Completed 入口已最终版实测。
- **重要限制**：R5/R13 仍是 3只原生 Zombie 压力占位；祝福/印记仅内存模拟，不写存档/背包/货币/任务。未选 8 个祝福、600s 到期、生成失败/Failed、Esc 后 F6–F8、OnDisabled/提前离关清理等未测；`MOVE` 通关瞬态读 0.0 原因未隔离（本局未选移速；撤离读回 1.0）。`STAGE-F-REPORT.md` §5 有验收矩阵逐项列明；不要写成正式 P1/P2 或真实 Boss。
- 证据总览：`evidence/STAGE-F070-ACCEPTANCE-BOARD.png`、`STAGE-F070-HUD-PROGRESSION-BOARD.png`、`STAGE-F070-MENU-EVIDENCE-BOARD.png`、`STAGE-F070-COMPLETION-MILESTONES.png`；原始 PNG 均 `stageF070-*` 前缀。
- 构建：`evidence/stageF070-build-final.log` 0 errors /72 warnings；最终 payload SHA-256：pak `770d8f13…f2d6d`、ucas `cf68e543…38050d`、utoc `8c24900d…cfe08`（全值见 `release/EndlessRiftStageF-0.7.0/SHA256SUMS.txt`）；retoc 解包19资源 `evidence/stageF070-unpack.log`、字符串检查 `stageF070-ui-string-check.txt`。

## 研究增量（未混入默认发布）

- **原生 Boss 探针 `RiftBossProbe 0.1.1` 实机生成成功**：同已验证生成路径请求 `SW.Mob.Witch.Type3` 生成 `BP_Witch_SoulStated` 真 Boss；原生 Boss 血条/中文名「灵魂腐化女巫」、原生毒伤/召唤视觉可见。截图 `evidence/20261220-stageF-bossprobe011-soulwitch-*.png`。但探针属性/目标性读数失败（`?`/`HERO HP 0.0`）、自动 `no-hero-damage` Toast 不可靠，未验证可击杀/掉落奖励/清理，**不要接入默认**。候选与下一步见 `research/stageF-mob-candidates.md`。
- **切关/重置研究**：未找到安全一行调用的切关 API；不要猜 `OpenLevel`/Quest 写接口；StageF 保持同场景。见 `research/stageF-scene-transition-options.md`。
- **计划 gap**：`research/stageF-plan-gap.md` 已整理 F1/F2/F3；其层表 R9–R13 数字自相矛盾，StageF 实现按第一章8+第二章18=26校正为 R9/R11/R12=2×2（各4）、R13=2×3（6）。原方案目录 `EndlessRift-Handoff/plan/` 已读。
- Tower 资料研究旧结论不变（无官方完整 Tower 源码；MCD-PE 逆向片段；两份C++旧快照无 Tower；Tower Guides是社区攻略）。见 `TOWER-SYSTEM-RESEARCH.md`、`research/*-audit.md`。

## 下一步建议（按价值/风险）

1. **本轮交付已收尾**：发布 README/metadata/zip、证据 SHA256 清单、TOWER 研究文档 StageF 追加、状态/原型/交接文档均完成；StageF/Stage-A Verify 与游戏关闭状态见 `STAGE-F-REPORT.md`。当前可以停下来交付，也可按下面 2–4 继续下一里程碑。
2. **修 Boss 探针并完成 G1–G5**：读 character/ASC/TryGetAttributeSlow、目标性移出 hp 门、改用已验证 HP 读法、宽场地远距、跟踪召唤物、可受伤→可击杀→清场→奖励隔离；优先 Soul Witch，其次 SupremeEvoker，RedStone最后；普通 Witch/Evoker 是 Type2 不是 Boss。
3. **让演示更可玩**：自动战斗常需数分钟且易在停手时死；改善战斗辅助/锁定/移动，或做更明确的离线原型自动辅助开关；验证其余 8 个祝福、600s、Esc/F6–F8、失败/离关清理。
4. **更大的下一步**：安全切关/独立场景或自建场景；真实经济/奖励/商店/永久解锁；真实Boss与难度曲线。当前仍是单场景原创原型，不是正式肉鸽。

## 历史阶段（发布保留、均已卸载）

- StageE 0.6.0：六层/8只/两次真三选一/首领压力占位/属性叠加1.2→1.45/通关清除/死亡清3只/Completed按钮拒绝；`STAGE-E-REPORT.md`、`release/EndlessRiftStageE-0.6.0/`。已更正其 R4 卡面误示。
- StageD 0.5.1：五波 1/2/2/3/3 共11只/胜利锁定/死亡清2只；`STAGE-D-REPORT.md`、`release/EndlessRift-InfiniteRiftPrototype-0.5.1/`。
- StageC 0.4.x/0.3.x：单敌轮次/两连战/原生生成原语/死亡监听；`STAGE-C-REPORT.md`、`STAGE-C2-REPORT.md`。
- 支持：BlueprintLoader + Stage-A（`release/ER-P0-02-UE-StageA/`）；保留回滚，不要覆盖。

## 环境与恢复提示

- 工作目录 `C:\AI\storyai-3d-director-desk-main\storyai-3d-director-desk-main`，项目 `takeover/`，无 git。
- 游戏 `C:\Game\Minecraft underground 2\dixiacheng2\Minecraft Dungeons II v1.2.2.0`；启动 `Dungeons.exe` 约25–30s 到标题/主菜单；CUA attach `Dungeons-WinGDK-Shipping`。关闭用 `CloseMainWindow()`，验证无进程再 Verify。当前无进程。
- .NET10 `C:\Users\juro0\Documents\Codex\2026-12-19\new-chat-2\work\dotnet10\dotnet.exe`；retoc 工具在同级 `work\NativeBP\Tools\retoc.exe`；安装脚本必须 `powershell.exe -NoProfile -ExecutionPolicy Bypass -File ... -Action Install|Verify|Uninstall`。
- 游戏内模态不冻结、不暂停；自动战斗停手超过模型思考间隔会被原生怪打死。最终阶段已用最终版验收完，当前无需操作游戏；若要重测务必先看 `STAGE-F-REPORT.md` 的自动化教训与按钮坐标。
