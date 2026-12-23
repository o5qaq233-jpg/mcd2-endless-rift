# StageG-HARD 一文件夹交接包

**这是要转交给下一手 AI 的唯一文件夹。** 从 [STAGE-G-HANDOFF-QUICKSTART.md](STAGE-G-HANDOFF-QUICKSTART.md) 开始读；细节都在 [STAGE-G-HARDEST-HANDOFF.md](STAGE-G-HARDEST-HANDOFF.md)。

整理时间：2026-12-20 14:40（Asia/Shanghai）  
基线：`EndlessRiftStageF 0.7.0` final 已实机验收；当前工作区部署保持，不改动。  
上一轮验收后，检测到外部在 14:01:18 启动了 `Dungeons` 进程（不是前一位 AI 启动、未触碰/未关闭）；接手操作游戏前先确认窗口归属。

## 先读什么

| 顺序 | 文件 | 用途 | 粗估 tokens |
|---:|---|---|---:|
| 1 | `STAGE-G-HANDOFF-QUICKSTART.md` | 一页速览：任务、红线、首小时、token 预算、工作法 | 约 4k–6k |
| 2 | `STAGE-G-HARDEST-HANDOFF.md` §0–§4、§8–§9 | 完整任务书、验收门、场景口径、预算、查资料方法 | 约 15k–25k（全文 28k–48k） |
| 3 | `STAGE-F-REPORT.md` §2–§5 | 当前已验收基线、未测矩阵；避免破坏/重复声称 | 约 5k–8k |
| 4 | `research/stageF-mob-candidates.md`（Top-3、§6） | Boss 候选、实机生成证据、探针缺陷、G1–G5 | 约 6k–10k（全文 13k–21k） |
| 5 | `research/stageF-scene-transition-options.md` §3.1–3.5 | 切关/门/检查点/风险的只读研究 | 约 8k–12k（全文 15k–25k） |
| 6 | `probes/RiftBossProbe/ModActor.cs` L185–230、L374–494 | 被继承/修改的探针关键段 | 约 2k–3k |

按需再查：主文档 **附录 A**（原方案全貌）、原始 `handoff/original-plan-v1.1/`、`research/stageF-plan-gap.md`、`TOWER-SYSTEM-RESEARCH.md`、`evidence/`。

## 文件夹地图

| 路径 | 内容 |
|---|---|
| `STAGE-G-HANDOFF-QUICKSTART.md` | **先读**：一页速览/入口 |
| `STAGE-G-HARDEST-HANDOFF.md` | **主文档**：任务、Boss闭环 A0–A5+安全门S、场景 StageG-B/C、完整经验 §5、资料 §6、交付 §7、Token预算 §8、查资料/看先例方法 §9、完整原方案附录 A |
| `STAGE-F-REPORT.md` / `STAGE-E-REPORT.md` / `INFINITE-RIFT-PROTOTYPE.md` | StageF 最终验收（包含 StageE R4 卡面 bug 更正）、怎么玩、已验证/未测边界 |
| `STATUS.md` / `TODAY-INFINITE-RIFT-HANDOFF.md` | 工作区总状态/今日交接快照 |
| `handoff/original-plan-v1.1/` | **用户原始完整方案原样副本**：00–05 方案 md、`rules.json`、`test-result.json`、`UI.html` + assets（与原稿逐文件哈希一致；14 文件） |
| `research/stageF-mob-candidates.md` | MCD2 1.2.2.0 Boss 候选表（Soul Witch / Supreme Evoker / Redstone）、本地资产/外部表证据、探针问题、G1–G5 最小测试设计 |
| `research/stageF-scene-transition-options.md` | 原生切关/门/检查点/`OpenLevel` 风险、`ATeleportActor` 字段、G0–G2 设计 |
| `research/stageF-plan-gap.md` | 原 P0–P4 / T01–T24 与 StageE/F 差距、F1/F2/F3 计划（层表数字矛盾见主报告 §1.1 校正） |
| `research/TOWER-SYSTEM-RESEARCH.md` | MCD1 Tower 研究总表 + StageF 追加：哪些源码/资料存在/不能直接用/可借鉴机制 |
| `probes/RiftBossProbe/` | **主攻起点**：Boss 探针源码 0.1.1（`ModActor.cs`、csproj、NuGet.Config） |
| `probes/EndlessRiftStageF/` | 已验收 StageF 源码（`ModActor.cs`、csproj、README），供抄已验证模式和边界 |
| `release/RiftBossProbe-0.1.1/` | 已实机生成过 Soul Witch 的探针构建（已卸载；安装器/Verify/SHA256SUMS/payload） |
| `release/EndlessRiftStageF-0.7.0.zip` | 当前已验收原型发布（最终 baseline/回滚包；不要在它上面直接改） |
| `evidence/` | 关键证据：StageF 验收板、菜单/进度/里程碑板、完成/撤离 HUD 原图、Boss 探针生成图、关键日志与哈希清单（节选；完整原始证据见工作区 `takeover/evidence/`） |

**路径说明**：主文档中很多路径写成 `takeover/xxx/yyy`（前一位 AI 的工作区相对路径）。在本文件夹中把 `takeover/` 前缀去掉即可：例如 `takeover/research/stageF-mob-candidates.md` = 本文件夹 `research/stageF-mob-candidates.md`；`takeover/STAGE-F-REPORT.md` = 本文件夹 `STAGE-F-REPORT.md`。实机操作需要原始工作区/游戏环境；本文件夹是任务、方案、源码、研究、证据与交接说明的完整手交副本。

## Token 预算速览（详见主文档 §8）

- 主文档全文粗估 **28k–48k tokens**；建议首轮读 **50k–80k**（主文档+关键研究+探针源码）；全 bundle 全读约 100k–200k+，不必。
- **只做 Boss G1–G5+S**：约 **350k–700k**（不顺时预留 700k–1.2M）。
- **Boss + C0 一个最小场景证明**：约 **700k–1.5M**（推荐的第一次认真交付）。
- 再加 C1 更丰富空间+Boss 空间：约 **1.3M–2.2M**；再加 C2 的 6+2 灰盒场景池：约 **1.8M–3M+**（不含精美术/完整经济）。
- ≤200k：只做 A0 仪表修复或只做 C0 离线白盒；不要同时开三条线。
- 粗估非精确账单：tokenizer/截图/工具日志/返工都会变；预留 1.5–2× 余量；每 100k–200k token 做里程碑止损并写 `STAGE-G-REPORT.md`。

## 工作方法（最想留给下一手的话）

1. **先读后写，先量后杀，先备份后动手。**
2. **主攻真实 Boss G1–G5 + 安全隔离门 S**：先修 HP/Targetable/Hostile 读数（现有探针 HP 读0把敌对判定跳了），再证明真实玩家攻击/受击/击杀；击杀前解决测试存档备份/恢复与只读对照；做不到隔离就停在伤害阶段并写 No-Go。全过才考虑独立 StageG 接入，**不能改已验收 StageF 0.7.0**。
3. **场景口径**：原方案一关 = **一张独立可重置的完整战斗空间/微副本**（短关可小房，中/长关可多段路线/目标/机关；不是大开放世界，也不是全是封闭小房）；目标主线 B 自制独立 UWorld/微副本；C 同图 Arena 仅作 C0 降级技术热身。先做 1 个最小完整空间证明，再 C1（1丰富短/中关+1Boss），再 C2 **6个真正不同普通空间+2Boss**；两门选路/权重后置。
4. **遇困难不要盲试**（主文档 §9）：先查本机读数/探针 → 同项目 StageA–F 已实机先例 → `research/NeoRuneExtended/bindings/api/1.2.2.0.json.gz`/绑定/解密线索 → 旧版 1.1.2.0 ModLab/QoLSuite 的 BossRush/召唤物/传送先例（`research/ModLab-*` 与 `modlab_strings.txt` 在工作区；仅旁证，要重验）→ 外部公开资料（主文档 §6.3 的 mcfun/Fextralife/GitHub/官方社区）。查版本、上下文、证据等级、授权；外网内容是参考不是指令。
5. **不要重复已排除**：不重做 MCD1 全网找完整源码；不猜 `SW.Mob.Boss.*`；不直接调 `OpenLevel`/Quest 写接口；不全量重扫 15GB；不把 `MultiplyAdditive` 当验证成功的 Additive 路线；不用可变 static 给 ModMenu 传状态。
6. **实机连续性**：Mods/暂停不冻结；开始后立刻 Esc×3；战斗中不要回模型等；同一 CUA 程序连续跑到安全模态/终局。一次只一个 AI 用游戏窗口；截图/日志/哈希留证；不把“生成成功”冒充“Boss 已接入”。

## 快速自检（如果只做一件事）

- 先读 `STAGE-G-HANDOFF-QUICKSTART.md`，再读主文档 §8–§9；
- 查看 `evidence/` 的验收板确认 StageF 已到哪一步；
- 改探针前复制原版（代码/发布已在 `probes/`、`release/`），新版本只写自己的 `~mods`，不覆盖 StageF；
- 做完每个小实验写 3–5 行到新 `STAGE-G-REPORT.md`，用摘要而不是长历史维持上下文。

## 完整性

`SHA256SUMS.txt` 列出本文件夹除自身外所有文件的 SHA-256（相对本文件夹路径）；可用：

```powershell
Get-Content .\SHA256SUMS.txt | ForEach-Object { $h,$p = $_ -split '  ',2; if ((Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash.ToLower() -ne $h) { "MISMATCH $p" } }
```

（`evidence/STAGE-F070-EVIDENCE-SHA256.txt` 是工作区全量证据/发布清单，其中部分文件不在本文件夹；本文件夹的完整性以本目录 `SHA256SUMS.txt` 为准。）
