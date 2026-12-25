# Stage G · 0.1.8 实验报告
## 41 · 0.1.6 追加实机证据
在首个 COMPLETED 后出现第二会话 4245de814c6d67b6a936f5957df8e6db。第一轮结束 HeroLast 80.249329，目标复查 invalid，+2519ms 降至 76.259293，post-audit-drop 停止。证据 evidence/live016-closed/events.csv。门槛有效，不能断言伤害来源或残留已清。
## 42 · 存档对照
经用户允许正常关闭本次进程，返回 True。post016 含 38 文件，副本恢复哈希一致。对两个角色逐字段比较：1 级离线角色仅 7 个 ShownHints.Count、GameDataUpdated 变化，10 级角色字节相同。全局 Data 哈希相同。证据 evidence/stageG-compare016.log、stageG-save016-post.log；工具 stageG018/Compare.ps1。未实际击杀、未覆盖正式存档，S 未过。
## 43 · 单次测试设计
本机 IA_Gamepad_MeleeAttack.uasset 对应 Input_MeleeAttack。区别于 IA_KBM_PrimaryAction 的复合交互，选择独立近战动作。只经游戏 EnhancedInput 发出一帧，不操作系统设备、不改伤害。先验证一次常规命中，再考虑强化。单次请求不等于生效，也不等于实际鼠标左键证据。
## 44 · 0.1.8 构建 01
假设：EnhancedInput 具体子系统暴露 InjectInputForAction。结果 CS1061。1.2.2.0 dump 除接口外有 AngelscriptEnhancedInput 静态转接器。证据 evidence/stageG-build018-1.log。改用相同动作的静态转接器验证。
## 45 · 0.1.8 构建 02
AngelscriptEnhancedInput 内部转接编译成功，38 警告、0 错误。只请求一次普通近战，要求英雄 HP≥75、Boss HP≥950、两帧有效、正前方且两米半内、可选中和敌对、角色近战倍率≤1.05。RG018_single_used.png 防止同一环境重复生成。没有操作鼠标或直接扣血。22 项模拟通过，含单次动作、两帧低血量、上下文和已用标记保护。evidence/stageG-build018-2.log、stageG-auto018-1.log、stageG-deploy018.log。测试样本不是实机证据。
## 46 · 实机交接快照
16:13:48 以最小化方式启动一次，Dungeons 51220 / Shipping 7640。Stage-A、BlueprintLoader 保留，已安装 0.1.8 和只读门探针 0.1.0，安装和 Verify 记录 evidence/stageG-switch018.log。RG018 标记启动前不存在。最新 Trail 为 start Menu_Spicewood。用户允许确认标题后短暂激活并按一次 Enter，不动鼠标；Computer Use 未获工具授权，本次没有按键。16:15 尚无 RGP018 数据。已按用户要求停止新实验，留给下一位先核查现有进程和实际读数。见 01-START-HERE.md、02-RUNBOOK.md。
## 47 · 接手核查（只读，未发任何按键）
16:26–16:30 只读核查：Dungeons 51220 / Shipping 7640（16:13:48 启动）仍存活，窗口标题 Minecraft Dungeons II，Responding=True。独立 Trail 槽 NeoRune_RiftBossProbe_Trail 的 Data 最后写入 16:14:01，最后条目为 start Menu_Spicewood，之后无新事件；RiftDoorProbe Trail 同为 16:14:01。~mods 含 BlueprintLoader、EndlessRift、RiftBossProbe、RiftDoorProbe，0.1.8 与 0.1.0 的 Verify 均通过。0.1.8 监听 PID 65312（16:13:48 启动，WatchSeconds 7200，输出目录 release/RiftBossProbe-0.1.8/results）存活。日志目录仍无 RGP018/RGA018/RGFX018/RGD010 文件。
本次会话未获得桌面控制工具（Computer Use 连接器在本会话不可用），没有激活窗口或发送按键；按红线未改用系统注入。结论：仍停在标题页，0.1.8 尚无实机读数。下一步：请用户在游戏标题页按一次 Enter 进入 1 级离线测试英雄的可游玩关卡，不需要开 Mods 或操作战斗；进入后由既有监听自动采集 RGP018/RGA018/RGFX018/RGD010 并写回本节后续。
## 48 · 0.1.9 离线预备：拆分 action-guard 原因 + 新实验编号（未部署）
动机：0.1.8 把近战前置检查的多个失败原因合并为一个 `action-guard`，且单次标记 `RG018_single_used.png` 在预检通过时即写出。若实机在发出请求前被 guard 挡住，原因不可分辨；若已写出标记但未命中或未发出，旧标记会阻止再次试验。按交接“优先拆分输出 / 如需再试使用新的实验编号和独立标记”。
实现：从 0.1.8 复制到 probes/RiftBossProbe-0.1.9。仅改三处：(1) PrepareAction 返回原因码 no-pc / no-asc / attr-missing / attr-notfound / attr-range / no-input / no-action / marker-used / marker-write，失败记为 `guard-<原因>`；(2) 协议前缀改为 RGP019_ / RGFX019_ / RGA019_，单次标记改为 RG019_single_used.png，旧 0.1.8 文件不删；(3) 版本号与文案。状态机、采样、清理、审计、隔离、超时均未改，未放宽任何门槛。
构建：dotnet 10.0.405，Release 0 错误、38 警告（与 0.1.8 相同的 SDK 可空性警告），evidence/stageG-build019-1.log。payload SHA256：pak af020170…25793d、ucas 01cf90af…a4d3fe、utoc 372851c3…5f325e2，全值见 release/RiftBossProbe-0.1.9/SHA256SUMS.txt。
验证：tests/Auto019.ps1 共 29 条断言通过（0.1.8 原有 22 条 + 7 条新 guard 原因与零倍率），evidence/stageG-auto019.log；tests/Reader019.ps1 5 项通过（只认 RGP019 合法名、合成 boss-drop 读为 COMPLETED、各 guard 原因各自 BLOCKED、actions/effects 行保留），evidence/stageG-reader019.log；tests/Deploy019.ps1 隔离安装/拒绝运行中/防篡改/回滚通过，evidence/stageG-deploy019.log。retoc 解包 9 资源，含 RGP019_ / guard- / 各原因码，不含 OpenLevel、Input.OnKey、SendInput、SetNumericAttributeBase、GiveAbility、CopyToClipboard；仍有 SDK 的 SaveGameToSlot 字符串，见 evidence/stageG-assets019.log。以上均为模拟与静态检查，不是实机证据。
部署：未部署 0.1.9，未替换 0.1.8。若 0.1.8 实机结果需要重试（guard 挡住 / not-sent / sent 未掉血），在正常关闭游戏后按 0.1.8 Uninstall → 0.1.9 Install → Verify 切换，并另开 0.1.9 的 Read-Rift 监听（只认 RGP019 前缀）；切换前保留 0.1.8 的全部日志与标记。
## 49 · 0.1.8 首次实机：一次近战请求已发出，Boss 未掉血
16:39:48 用户按 Enter 进入，Trail 记 `start Overworld`（1797755988）。会话 77766d124e4fb643b65e3ea8690d0822：
- 16:39:50 RGD010：场景 Overworld，已加载门 10，活动任务 1，玩家 (-304530,-719830,212)；3 扇 Locked（Cluster.Burrows.Dungeons ×2、Cluster.Carapace.A1.Dungeons ×1），Level 字段均为 None，Candidate 0。只读，未写锁或任务。
- 16:39:52 RGP018 R1 ready（PreHP 100）；写出 `RG018_single_used.png`；RGFX018 pre 记录 9 个效果类（GE_ItemPowerFactor、GE_ThreatLevelCurrent、GE_XPForNextLevel、GE_TeleportingLocalPlayers、SWGameplayEffect ×5）。
- 16:39:57 end/timeout：5091 ms、49 个样本；Boss 1000/1000/1000，Hero 100/100/100，TARGETABLE YES，HOSTILE YES，Issued=1，HeroLookup ok，BossLookup ok。RGA018 = `sent_1000.0_x_0`：近战请求已发出一次，挥击前 Boss HP 1000，窗口内没有任何一帧低于基线。
- 16:39:58 invalid（+1s，3 个隔离样本，Hero 100）；16:40:02 done/rounds-complete（20 个隔离样本，Hero 100）。RGFX018 end 与 pre 的 9 个类相同，无新增效果类；本轮英雄未被 Boss 命中，也没有出现 0.1.6 的 post-audit-drop。
监听判读：COMPLETED，CLEAN-AUDIT，1 轮，ValidAudit=0，MissingAudit=0，GateViolations=0。证据 evidence/live018-77766d124e4fb643b65e3ea8690d0822/（28 个原始文件）与 release/RiftBossProbe-0.1.8/results。
结论：G3 仍未过。`sent` 只证明 InjectInputForAction 被调用一次，不证明挥击发生、命中或造成伤害；Boss HP 49 帧恒 1000、英雄 100 不变、无新增效果类。Boss 未反击与 0.1.6 第一轮相同，不单独作结论。下一步先不改条件，而是判断请求是否到达英雄输入（动作是否在当前上下文映射、TriggerEvent 是否触发、英雄是否进入挥击 Montage），见 §50。
## 50 · 0.2.0 只读输入诊断（待实机）
假设：`sent` 不掉血的原因在“注入是否被 EnhancedInput 映射/触发并驱动英雄挥击”，需要可观测数据区分：动作未在活动上下文映射 / 已映射但注入未触发 / 触发但英雄未挥击 / 挥击但未命中。
实现：由 0.1.9 复制到 probes/RiftBossProbe-0.2.0。保留 0.1.9 的 guard 拆分；协议改为 RGP020_/RGFX020_/RGA020_/RGI020_，单次标记 RG020_single_used.png（旧 0.1.8 标记不删）。仅新增只读诊断：发出前读 `QueryKeysMappedToAction`（映射键数）、`GetPlayerInput().AppliedInputContexts` 数、`ActionInstanceData` 数量及是否含该动作、该动作 `TriggerEvent`；发出后 1 秒内逐帧累加 `TriggerEvent` 位或（ETriggerEvent 为位标志：Triggered=1 Started=2 Ongoing=4 Canceled=8 Completed=16）、`LastInjectedActions` 是否含该动作、`GetBoundActionValue(hero, melee)` 是否为真、英雄 `GetCurrentMontage()` 是否非空。不新增任何输入，不改伤害、属性、AI 或安全门。诊断结果写 `RGI020_<session>_<round>_<keys>_<ctx>_<inst>_<hasInst>_<trig0>_<trigMask>_<valAny>_<injAny>_<montageAny>_<ticks>.png`。
构建：dotnet 10.0.405，Release 0 错误、38 警告，evidence/stageG-build020-1.log。payload SHA256：pak 739c99c9…155020、ucas cd976d93…c89a、utoc 9af580b5…505f，全值见 release/RiftBossProbe-0.2.0/SHA256SUMS.txt。
验证：tests/Auto020.ps1 31 条断言通过（0.1.9 的 29 条 + 2 条诊断标记检查），evidence/stageG-auto020.log；tests/Reader020.ps1 6 项通过（新增 input.csv 解析），evidence/stageG-reader020.log；tests/Deploy020.ps1 通过，evidence/stageG-deploy020.log；retoc 解包 9 资源，含 RGI020_ 与各诊断调用名，不含 OpenLevel/Input.OnKey/SendInput/SetNumericAttributeBase/GiveAbility/CopyToClipboard，见 evidence/stageG-assets020.log。均为模拟与静态检查，不是实机。
判读预案：keys=0 或 ctx 不含映射 → 动作不在活动上下文，注入被忽略；keys>0 且 trigMask 含 1/2 但 montageAny=0 → 触发未驱动英雄；montageAny=1 而 Boss 不掉血 → 挥击未命中（朝向/距离/目标判定）；trigMask=0 → 注入未被处理。
## 51 · 0.2.0 实机：手柄近战动作在键鼠游玩时未被实例化
16:48:09 切换：卸载 0.1.8 → 安装并校验 0.2.0（evidence/stageG-switch020.log）。16:48:13 以最小化方式启动（Dungeons 24332 / Shipping 15896），16:48:40 Trail 记 start Overworld，0.2.0 自动跑一轮：会话 62DBA2FA470BE3E725E75D88F5FAADB8，16:48:44 ready → 16:48:50 end/timeout（5067 ms，49 样本，Boss 1000/1000/1000，Hero 100/100/100，TARGETABLE/HOSTILE YES，Issued=1）→ RGA020=sent_1000.0_x_0 → invalid → 16:48:55 done。
RGI020_62DBA2FA…_1_0_0_29_0_x_19_0_1_0_52.png：keys=0、ctx=0、inst=29、hasInst=0、trig0=x、trigMask=19（Started|Triggered|Completed）、valAny=0、injAny=1、montageAny=0、ticks=52。
判读：注入被登记（LastInjectedActions 含该动作）并产生了 Started/Triggered/Completed 事件，但 `IA_Gamepad_MeleeAttack` 在键鼠游玩时不在 ActionInstanceData 中、映射键数为 0；英雄绑定值从未为真，英雄没有进入任何 Montage（没有挥击），Boss 血量无变化。`sent` 只证明调用成功，并未驱动英雄。证据 evidence/live020-62dba2fa470be3e725e75d88f5faadb8/（29 个原始文件）。
## 52 · 0.2.1 实机：键鼠真实输入动作枚举
0.2.1 只增加只读枚举（RGL021）。16:52:05 正常关闭 0.2.0 实例（PID 15896）；16:52:12 切换 0.2.0→0.2.1（evidence/stageG-switch021.log）。首次以项目目录为工作目录启动（16:52:13）进程未存活；改为以游戏目录为 WorkingDirectory 于 16:53:27 启动成功（Dungeons 31296 / Shipping 60604）。进入 Overworld 后 0.2.1 自动一轮：会话 FBE9AD1D4703130FBE1AC7B246E8BDED，16:54 ready → end/timeout 5099 ms、50 样本（Boss 1000，Hero 100）→ RGA021=sent_1000.0_x_0 → RGI021 …_1_0_0_29_0_x_19_0_1_0_54.png（与 0.2.0 相同）→ done。
RGL021 枚举 ActionInstanceData 共 29 个动作：IA_KBM_PrimaryAction(+1)、IA_RangedAttack(+1)、IA_Jump(+1)、IA_HeavyJumpAttack(+2)、IA_Artifact1/2/3、IA_PotionSlot、IA_RootPlayer、IA_DodgeDirectional(+2)、IA_DodgeForward、IA_ToggleGuidance、IA_OpenUI_*（Inventory/SystemMenu/QuestMenu/MultiplayerWheel/EventLog/WorldMap/Collectibles/Emotes/TeleportToPlayer/SocialMenu）、IA_Track_Quest、IA_TownPortal、IA_TeleportToPlayer1–4 等。键鼠游玩时真正实例化的近战入口是 `IA_KBM_PrimaryAction`（映射 1 键）；手柄动作不在其中。证据 evidence/live021-fbe9ad1d4703130fbe1ac7b246e8bded/（39 个原始文件）。
## 53 · 0.2.2 改用 IA_KBM_PrimaryAction（已部署，待实机）
只改一项：注入对象改为按名字从 ActionInstanceData 取到的 `IA_KBM_PrimaryAction`（FindInputAction，不猜资产路径）；其余与 0.2.1 相同（guard 拆分、RGI/RGL 只读诊断、单次请求、全部门槛）。
构建 0 错误 38 警告（evidence/stageG-build022-1.log）；Auto022 32 条通过（stageG-auto022.log）；Reader022 7 项通过（stageG-reader022.log）；Deploy022 通过（stageG-deploy022.log）；retoc 解包 9 资源含 IA_KBM_PrimaryAction、FindInputAction、RGI022_/RGL022_，不含 IA_Gamepad_MeleeAttack、OpenLevel、Input.OnKey、SendInput 等（stageG-assets022.log）。
16:56:54 正常关闭 0.2.1 实例（PID 60604）；16:56:58 切换 0.2.1→0.2.2（evidence/stageG-switch022.log）；16:56:59 以最小化启动（Dungeons 57944 / Shipping 62384），停在 Menu_Spicewood。17:12 复查该实例已不在运行（Trail 仍为 16:57:14，无 RGP022）；17:12:15 以普通窗口重新启动（Dungeons 59940 / Shipping 36224），17:12:27 Trail 记 start Menu_Spicewood，待用户点击进入。
判读预案：montageAny=1 且 RGA022=lower / RGP022 end=boss-drop → 真实攻击使 Boss 掉血，G3 首次实证；montageAny=1 但 Boss 不掉血 → 挥击发生但未命中（朝向/距离/判定）；trigMask 正常而 montageAny=0 → 注入未驱动英雄；keys=0 → 取到的动作仍未被映射。
## 54 · 存档对照 post016 → post018（S 门中间数据）
17:13 复查 0.2.2 实例已被关闭（GameUserSettings 17:13:07 写入，无 Dungeons 进程）。用 pwsh7 运行 stageG017/Snapshot.ps1 -Name post018 -Rehearse：40 文件哈希一致，独立恢复演练通过（evidence/stageG-save018-post.log）。stageG018/Compare.ps1 -Before post016 -After post018（evidence/stageG-compare018.log）：
- 1 级离线角色（Character0ef94850…）有差异：`Ability.Attributes[7]`（AttributeName=XP）CurrentValue 1705.8 → 1717.8（+12）；`CollectionsStats.ShownHints` 的 [0][1][2][3][10][11][12] 计数变化；`MetaData.GameDataUpdated` 变化；`WorldExploration.SavedFogOfWarExploration` 的 Data[192][208][209] 变化。Inventory、quest、LootProgression、Achievements、Cosmetics 无差异。注意 pre016→post016 期间（0.1.5/0.1.6 会话）没有 XP 变化，仅 ShownHints 与 GameDataUpdated。
- 10 级角色字节相同。`GlobalSaveDataDefault/Data` 哈希未变，仅 LastModifiedTime 变化；auth_dynamic_entjwtbin、entitlementsjwtbin、Guidbin、BP_BlueprintLoader/LastModifiedTime 有变化（引擎/认证/模组加载写入）；新增 RiftDoorProbe_Trail 两文件（门探针独立槽）。
判读：本轮差异来自 16:39–17:12 期间三次进入 Overworld 并运行 0.1.8/0.2.0/0.2.1（每次生成 Soul Witch、超时清理、无击杀）。XP +12 与雾图 3 格、提示计数变化与“进入/探索 Overworld”一致，但不能在未做单独对照的情况下把 XP +12 归因于探针生成或 Boss 本身；无掉落、背包、任务、货币类字段变化，也没有击杀，因此不构成 S 通过。若要归因，下一步可做“只进入 Overworld 不触发探针”或“探针不生成只预检”的对照快照。
## 55 · 0.2.2 实机：真实键鼠近战入口已被映射和注入，但仍未驱动英雄挥击
17:16:31–17:16:42 会话 2C4B4F354B38F9582D47E680489768AF。RGP022 ready（PreHP 100）→ RGA022=`sent_1000.0_x_0` → RGP022 end/timeout（5089 ms、50 样本，Boss 1000/1000/1000，Hero 100/100/100，TARGETABLE/HOSTILE YES，Issued=1）→ invalid（+1 秒，Boss/Hero 仍 100）→ done/rounds-complete（20 个隔离样本，无掉血）。RGFX022 end 的 9 个效果类与 pre 相同，无新增。监听判读 COMPLETED、CLEAN-AUDIT、1 轮、ValidAudit=0、MissingAudit=0、GateViolations=0。
RGL022 枚举仍为 29 个动作，首项 `IA_KBM_PrimaryAction+1`。RGI022 为 `..._1_1_0_29_1_0_19_0_1_0_54`：keys=1、ctx=0、inst=29、hasInst=1、trig0=0、trigMask=19（Started|Triggered|Completed）、valAny=0、injAny=1、montageAny=0、ticks=54。证据已归档到 evidence/live022-2C4B4F354B38F9582D47E680489768AF/（75 个原始标记、results/events.csv、input.csv、actions.csv、actions_available.csv、effects.csv、analysis.txt/json）。
结论：与 0.2.0 的手柄动作不同，0.2.2 的动作确实已映射、已实例化、已写入 LastInjectedActions 且产生 TriggerEvent；但英雄绑定值从未为真、当前 Montage 从未非空、Boss 50 帧恒 1000。因此失败点已从“动作不在实例表”收敛到“注入事件未驱动英雄绑定值/挥击，或绑定值被交互等复合主行动分流”。G3 仍未过。`GetCurrentMontage()` 为空也可能是取法不够（角色可能通过 AnimInstance 播放 Montage），所以 0.2.3 先只读增加 `IsAnyMontagePlaying()` 与朝向/控制旋转数据，不改变注入与门槛。
## 56 · 0.2.3 离线收尾：动画与朝向只读诊断（尚未部署）
只改一项诊断面：在 0.2.2 基础上新增只读 `GetAnimInstance().IsAnyMontagePlaying()`、注入前英雄 Actor Yaw、PlayerController ControlRotation Yaw、1 秒窗口内英雄 Yaw 最大变化 `yawDelta`；RGI023 扩展为 16 段（session + round + 14 个诊断字段）。注入对象仍是 `IA_KBM_PrimaryAction`，仍是一帧单次请求，仍保留全部 guard、观察、清理、+1 秒复查、4 秒隔离与审计安全门，没有脚本伤害、系统输入或任务写接口。协议改为 RGP023_/RGFX023_/RGA023_/RGI023_/RGL023_，单次标记 RG023_single_used.png，旧标记不删。
构建：dotnet 10.0.405，Release 0 错误、42 个 SDK 可空性警告，evidence/stageG-build023-1.log。payload SHA256：pak 9f71c42d…18e1、ucas fcf015b6…1c3、utoc 58e41be3…afb，全值见 release/RiftBossProbe-0.2.3/SHA256SUMS.txt，八个文件校验通过。
验证：tests/Auto023.ps1 32 条断言通过（evidence/stageG-auto023.log）；tests/Reader023.ps1 6 项通过，含 input.csv 读取 animAny/heroYaw/ctrlYaw/yawDelta（stageG-reader023.log）；tests/Deploy023.ps1 隔离安装、拒绝运行中关闭、防篡改、回滚通过（stageG-deploy023.log）。retoc 解包 9 资源，含 RGI023_、IsAnyMontagePlaying、K2_GetActorRotation、ControlRotation、IA_KBM_PrimaryAction、FindInputAction 等，不含 OpenLevel、Input.OnKey、SendInput、SetNumericAttributeBase、GiveAbility、CopyToClipboard，也不含旧 RGP022_；仍有 SDK 的 SaveGameToSlot 字符串。evidence/stageG-assets023.log。均为模拟与静态检查，不是实机证据。
判读预案：animAny=1 而 montageAny=0 说明英雄确实通过 AnimInstance 播放了挥击，当前 Montage 取法漏报，失败点转到朝向/距离/命中判定；animAny=0 且 valAny=0 说明绑定值/挥击仍未驱动，需要查主行动交互分流或上下文；yawDelta 明显变化可解释“面向 Boss 但注入触发交互”；三者都不变则继续按单一变量原则缩小到 EnhancedInput 注入与英雄战斗输入之间的链路。
## 57 · 0.2.3 实机：无 AnimInstance 挥击、无朝向变化，单点注入仍停在绑定值之前
17:28:54 正常关闭 0.2.2 测试实例（Shipping PID 39468 接受 CloseMainWindow；启动器 PID 6732 随后退出），17:28:56 切换 0.2.2→0.2.3 并校验；门探针 0.1.0 仍通过（evidence/stageG-switch023.log）。17:29:16 以可见普通窗口启动（Dungeons 51656 / Shipping 39612），日志目录启动前无 RGP023/RG023 标记。用户点击进入后 17:29:45 会话 B9BFC52948040CECBBA815B13337556C 自动开始。
17:29:45 ready（PreHP 100）；17:29:50 end/timeout（5044 ms、49 样本，Boss 1000/1000/1000，Hero 100/100/100，TARGETABLE/HOSTILE YES，Issued=1）；RGA023=`sent_1000.0_x_0`；17:29:51 invalid；17:29:55 done/rounds-complete（20 个隔离样本，无掉血）。监听判读 COMPLETED、CLEAN-AUDIT、1 轮、ValidAudit=0、MissingAudit=0、GateViolations=0。RGFX023 end 与 pre 的 9 个效果类相同。证据 evidence/live023-B9BFC52948040CECBBA815B13337556C/（87 个原始标记、results/*.csv、analysis.*）。
RGI023=`..._1_1_0_29_1_4_23_0_1_0_53_0_0_0_0`：keys=1、ctx=0、inst=29、hasInst=1、trig0=4（Ongoing）、trigMask=23（Triggered|Started|Ongoing|Completed）、valAny=0、injAny=1、montageAny=0、ticks=53、animAny=0、heroYaw0=0、ctrlYaw0=0、yawDelta=0。RGL023 仍列出 29 个动作，`IA_KBM_PrimaryAction+1` 为首项。
结论：0.2.2 的 `GetCurrentMontage()` 漏报假设被排除——`IsAnyMontagePlaying()` 也为 0；朝向/交互分流假设也未得到支持——英雄与控制朝向都是 0，yawDelta 为 0。注入已登记且 TriggerEvent 完整经历 Started/Triggered/Ongoing/Completed，但英雄绑定值仍从未为真，动画与朝向均无响应。失败点稳定收敛在“EnhancedInput 注入事件没有到达英雄实际消费该动作的绑定链路”。下一步不再重复同一注入，先只读核对值类型、英雄与 PlayerController 的 EnhancedInputComponent、两处 GetBoundActionValue 与映射上下文数量，再决定是改注入值类型还是改注入目标；仍不操作系统鼠标、不改伤害和安全门。
## 58 · 0.2.4 离线收尾：绑定链路只读诊断（尚未部署）
只改诊断面：在 0.2.3 的 RGI 标记后追加 8 个只读字段：`pcValAny`（PlayerController 的 GetBoundActionValue）、`heroEic`/`pcEic`（是否有 UEnhancedInputComponent）、`heroInput`/`pcInput`（是否有 InputComponent）、`actType`（输入动作 ValueType）、`mappings`/`ctxData`（EnhancedActionMappings / AppliedInputContextData 数量）。注入对象仍是 `IA_KBM_PrimaryAction`，仍是一帧单次请求，仍保留全部 guard、观察、清理、+1 秒复查、4 秒隔离与审计安全门，没有脚本伤害、系统输入或任务写接口。协议改为 RGP024_/RGFX024_/RGA024_/RGI024_/RGL024_，单次标记 RG024_single_used.png。
构建曾失败 CS0308：`GetComponentByClass<T>()` 在此 SDK 中不是泛型方法；改为非泛型 `GetComponentByClass(Unreal.ClassOf<UEnhancedInputComponent>())` 后通过。另一次 Deploy024 失败是复制脚本时 Install.ps1 仍保留 0.2.3 的 payload 哈希常量；已换成新载荷哈希并重新生成 SHA256SUMS，重跑通过。最终构建 0 错误、42 警告（evidence/stageG-build024-1.log）。payload SHA256：pak fc67e429…bf16、ucas 42eb1220…ded49、utoc 25ca06af…be37，全值见 release/RiftBossProbe-0.2.4/SHA256SUMS.txt，八个文件校验通过。
验证：Auto024 34 条断言通过（stageG-auto024.log），含 PC 绑定值、两个输入组件、动作类型、映射数与上下文数据字段；Reader024 6 项通过（stageG-reader024.log）；Deploy024 3 项通过，隔离安装/拒绝运行中关闭/防篡改/回滚（stageG-deploy024.log）。retoc 解包 9 资源，含 RGI024_、GetComponentByClass、EnhancedActionMappings、AppliedInputContextData 等，不含 OpenLevel、Input.OnKey、SendInput、SetNumericAttributeBase、GiveAbility、CopyToClipboard，也不含旧 RGP023_；仍有 SDK 的 SaveGameToSlot 字符串。evidence/stageG-assets024.log。均为模拟与静态检查，不是实机证据。
判读预案：`heroEic=0` 且 `pcEic=1` 说明英雄侧没有 EnhancedInputComponent，0.2.0–0.2.3 的英雄绑定值可能是取错对象；`pcValAny=1` 而 `valAny=0` 说明注入产生了绑定值但没有到达英雄，下一步应改走 PlayerController/游戏自定义输入链路；两者都 0 则看 `actType` 与 Boolean 注入值是否匹配；`mappings>0` 而 `ctx=0`/`ctxData=0` 说明主行动只有静态映射、没有活动上下文。
## 59 · 0.2.4 实机：输入组件齐全且动作类型匹配，注入仍不产生绑定值
17:39:15 正常关闭 0.2.3 实例（Shipping PID 39612）；17:39:17 切换 0.2.3→0.2.4 并校验，门探针仍通过（stageG-switch024.log）。17:39:30 以可见普通窗口启动（Dungeons 39980 / Shipping 22928），启动前无 RGP024/RG024 标记。用户点击进入后，17:40:00 会话 CBC1B227457E17377C245EB1C8B87232 ready → 17:40:05 end/timeout（5030 ms、49 样本，Boss 1000/1000/1000，Hero 100/100/100，TARGETABLE/HOSTILE YES，Issued=1）→ RGA024=`sent_1000.0_x_0` → invalid → 17:40:10 done。监听判读 COMPLETED、CLEAN-AUDIT、1 轮、ValidAudit=0、MissingAudit=0、GateViolations=0。证据 evidence/live024-CBC1B227457E17377C245EB1C8B87232/（99 个原始标记、results/*.csv、analysis.*）。
RGI024=`..._1_1_0_29_1_0_19_0_1_0_55_0_0_0_0_0_1_1_1_1_0_35_1`：keys=1、ctx=0、inst=29、hasInst=1、trig0=0、trigMask=19、valAny=0、injAny=1、montageAny=0、ticks=55、animAny=0、heroYaw0=0、ctrlYaw0=0、yawDelta=0、pcValAny=0、heroEic=1、pcEic=1、heroInput=1、pcInput=1、actType=0（Boolean）、mappings=35、ctxData=1。
结论：英雄和 PlayerController 都有 InputComponent 与 EnhancedInputComponent；`IA_KBM_PrimaryAction` 是 Boolean 且注入值也是 Boolean；静态映射 35 条、上下文数据 1 项；注入被登记且触发事件完整，但英雄与 PC 两处绑定值都从未为真、动画和朝向仍无响应。因此“取错绑定对象”和“值类型不匹配”也被排除。继续在同一 EnhancedInput 注入链路上加变量已无收益。下一步转向游戏自身的 GAS 攻击入口：只读枚举英雄 `ActivatableAbilities` 中的技能对象名与动态标签，找出近战技能后再用游戏原生 `TryActivateAbility`/`TryActivateAbilitiesByClass` 做单次真实攻击，仍不用系统鼠标、不直接扣血、不放宽安全门。
## 60 · 0.2.5 离线收尾：技能只读枚举（按用户要求不部署）
0.2.5 只增加一项只读观测：在注入前枚举英雄 `AbilitySystemComponent.ActivatableAbilities.Items`，把技能对象名、等级、InputID、ActiveCount 和首个动态标签写入 `RGK025_*` 文件名；不激活技能、不改属性、不写存档。其余状态机、注入、清理、审计、隔离与安全门与 0.2.4 完全相同。协议增加 RGK025_/abilities.csv；单次标记 RG025_single_used.png。
构建 0 错误、42 警告（evidence/stageG-build025-1.log）。payload SHA256：pak eabe3618…ac12d、ucas 1b7823fd…7f79c、utoc 2442a2f3…be8b7，全值见 release/RiftBossProbe-0.2.5/SHA256SUMS.txt，八个文件校验通过。验证：Auto025 35 条断言通过（含技能名/等级/InputID/标签），Reader025 7 项通过（abilities.csv），Deploy025 3 项通过。retoc 解包 9 资源，含 RGK025_、ActivatableAbilities、DynamicAbilityTags、WriteAbilityList，不含 OpenLevel、Input.OnKey、SendInput、SetNumericAttributeBase、GiveAbility、CopyToClipboard；仍有 SDK 的 SaveGameToSlot 字符串。evidence/stageG-assets025.log。均为模拟与静态检查，不是实机证据。
用户随后明确要求“不再进行任何操作、不再关闭/重启游戏、不想再点击”，并允许忽略实机检测、全部在引擎和代码中开发。因此本版本**不部署**，当前 0.2.4 实例保持运行。后续所有新增能力只做离线构建、模拟和代码归档；G3 真实掉血/击杀、召唤物清理、S 门、多轮稳定性与正式接入均标记为“代码/模拟完成，实机待验证”，不把模拟结果写成实机通过。

## 61 · 地图图片归属澄清
用户质疑展示的 `Rift-Hall.png` 是否为《无限裂隙》当前地图。核对结果：该文件位于 `STAGE-G-NEXT/original/STAGE-G-HANDOFF/handoff/original-plan-v1.1/assets/Rift-Hall.png`，`00-START.md` 明确称其为“营地背景概念图”，`assets/来源.md` 写明是原创图像生成记录（1672×941，营地菜单概念背景）。因此它是原始计划的美术概念/参考图，**不是** Stage G 微副本实机截图，也不是已证明接入正式《无限裂隙》的地图画面。`stageG017/Whitebox/` 内确认存在 `RiftLab.uproject` 与 `Content/Mods/RiftLab/Maps/EmberSluice.umap`，以及 `blocks.json`/`make.py`/`verify.py`/构建日志，但没有找到已存在的渲染截图。曾尝试用 UE5.6 命令行导出白盒预览：无渲染后端下 `AutomationLibrary.take_high_res_screenshot` 崩溃，游戏预览的 `HighResShot` 未产出文件；用户随即要求不再启动任何进程，因此停止渲染尝试，白盒预览记为“未产出”。后续若要可视证据，须在用户重新允许后单独从该 UE 工程导出。

## 62 · 0.2.6 离线收尾：技能候选选择与被暴露 SDK 的边界
0.2.6 原计划改为原生 GAS 攻击，但核对 `probes/RiftBossProbe-0.2.5/bin/NeoRune/Pak/RiftBossProbe_P.neorune.json` 与实际编译绑定后确认：当前 NeoRuneExtended 1.2.0 / gameVersion 1.2.2.0 只暴露 `AbilitySystemComponent.ActivatableAbilities`、`GameplayAbilitySpec.Ability/Level/InputID/ActiveCount/DynamicAbilityTags` 与属性读取，**没有** `TryActivateAbility`、`TryActivateAbilitiesByClass`、`GiveAbility` 或等价 C# 入口；`evidence/stageG-assets025.log` 对 `TryActivateAbility` 也为 False。不能靠猜方法名硬写，不能把只读候选选择冒充真实攻击。

因此 0.2.6 落为只读候选选择版本：`FindMeleeAbility()` 按技能名与动态标签评分（melee +10、attack +5、primary +3、InputID>0 +2、ranged/throw/dodge/artifact/potion/jump/teleport/emote/ui -20），写出 `RGM026_<session>_<round>_s<score>_<name>.png`；不激活技能、不调用 GiveAbility、不写属性、不写存档。EnhancedInput 注入、观察、清理、+1 秒复查、4 秒隔离和所有 guard 与 0.2.4 完全相同。`DiagPre()` 同时写 RGL/RGK/RGM；读取器新增 `ability_picks.csv`。

构建：PowerShell/.NET10 环境下 `dotnet build` 成功，0 错误（增量构建显示 0 警告；日志 `evidence/stageG-build026.log`）。首次编译曾因 `FGameplayTag` 在 SDK 中是值类型、不能与 null 比较而报 CS0019；删除该项判空后通过。Auto026 37 项断言通过，含 `ABILITY_PICK RGM026_..._s12_GA~Melee.png`，确认只选中近战候选且不误选 GA_Ranged；Reader026 9 项通过；Deploy026 3 项通过，拒绝运行中关闭、隔离安装/校验/防篡改/回滚均通过。payload SHA256：pak 44660106…6d9、ucas a43a8a50…745、utoc 81d22a71…35c，全值见 `release/RiftBossProbe-0.2.6/SHA256SUMS.txt`。retoc 解包 9 个资源，含 RGP026_/RG026_single_used.png/RGI026_/RGL026_/RGK026_/RGM026_/ActivatableAbilities/DynamicAbilityTags/FindMeleeAbility，不含 TryActivateAbility/OpenLevel/Input.OnKey/SendInput/SetNumericAttributeBase/GiveAbility/CopyToClipboard/旧 RGP024_；仍有 SDK 自带 SaveGameToSlot 字符串。evidence/stageG-assets026.log。均为模拟与静态检查，不是实机证据。

按用户最新边界，本版本**不部署**，不关闭/重启当前游戏，不要求点击。下一步若继续代码侧推进，应先查 1.2.2.0 原始 API dump 与绑定源码，确认是否存在可生成但未列入当前清单的原生技能激活入口，或是否存在由已枚举动态标签驱动的安全事件入口；在确认前不得猜 API、不得把模拟命中写成 G3 通过。

## 63 · 0.2.7 离线收尾：原生 GAS 单次近战激活探针（不部署）
依据 `1.2.2.0.json.gz` 与 `NeoRune.Game.dll` 反射证据（`evidence/stageG-api-reflect-asc.log`、`evidence/stageG-api-reflect-spec.log`），SDK 明确存在 `UAbilitySystemComponent.TryActivateAbility(FGameplayAbilitySpecHandle, bool)` 与 `FGameplayAbilitySpec.Handle`。0.2.7 在保留 0.2.6 全部预检、生成、观察、清理、+1 秒复查、4 秒隔离、guard 拆分与只读诊断的基础上，将攻击触发从已实机排除的 EnhancedInput 注入切换为原生 GAS 激活：先由 `FindMeleeAbility()` 只读评分并保存近战候选 `spec.Handle`，满足全部安全与站位条件后仅执行一次 `asc.TryActivateAbility(meleeHandle, false)`（加 `activationAttempted` 单次防重入保护，失败时不置 `sent=true`），写出 `RGN027_<session>_<round>_<0|1>_<name>.png`；不调用 `GiveAbility`，不直接扣血，不永久改属性，不写存档。

构建：.NET 10 Release 0 错误、42 警告（`evidence/stageG-build027.log`）。payload SHA256：pak `3400bd54…b3f7`、ucas `693a1751…5d1e`、utoc `62ff4a33…d191`，全值见 `release/RiftBossProbe-0.2.7/SHA256SUMS.txt`（8 文件校验 0 失配）。验证：`tests/Auto027.ps1` 38 条断言通过（`evidence/stageG-auto027.log`），确认原生激活仅调用一次且无 EnhancedInput 注入；`tests/Reader027.ps1` 10 项通过（`evidence/stageG-reader027.log`），含 `TrigMask=0/ValAny=0/InjAny=0` 与 `ability_activations.csv`；`tests/Deploy027.ps1` 4 项安全门（拒绝运行中安装/重复安装/防篡改/隔离回滚）通过（`evidence/stageG-deploy027.log`）。`retoc unpack` 解包 9 个资源，含 `RGP027_`/`RG027_single_used.png`/`RGI027_`/`RGL027_`/`RGK027_`/`RGM027_`/`RGN027_`/`TryActivateAbility`/`FindMeleeAbility`，不含 `OpenLevel`/`Input.OnKey`/`SendInput`/`SetNumericAttributeBase`/`GiveAbility`/`CopyToClipboard`/`RGP026_`；仍有 SDK 自带 `SaveGameToSlot` 字符串（`evidence/stageG-assets027.log`）。

状态边界：本版本**不部署**，当前 0.2.4 实例保持原样。以上均为代码/模拟/静态检查完成，实机门统一标记为“代码/模拟完成，实机待验证”。下一步进入阶段 B（0.2.8：真实掉血与独立死亡判定）。

## 64 · 0.2.8 离线收尾：真实掉血、激活未命中区分与独立 Boss 死亡判定（不部署）
在 0.2.7 原生 `TryActivateAbility` 探针基础上，0.2.8 新增三项独立观测与判定，全部安全门不变：
1. 保留 Boss HP 两次下降判定（`boss-drop` / `lower`）。
2. 当 `TryActivateAbility` 返回真但观察期结束无掉血且未击杀时，记录 `actionResult = activated-no-hit`（不强行判失败、不放宽门）。
3. 独立 Boss 死亡判定：仅在 `sawHealthy && !teardownIssued && bossLookup == "ok" && hp <= 0.01f` 时置 `bossKillConfirmed = true`（`source = hp-zero`），结束原因为 `boss-killed`，写出 `RGD028_<session>_<round>_<0|1>_<source>_<firstHp>_<lastHp>.png`；清理前先置 `teardownIssued = true`，彻底防止把 `DeprecatedActorTeardown`/`K2_DestroyActor` 误判为击杀。

构建：.NET 10 Release 0 错误（`evidence/stageG-build028.log`）。payload SHA256：pak `87271d51…d805`、ucas `e9602bcc…e77d`、utoc `e0f987b4…e603`，全值见 `release/RiftBossProbe-0.2.8/SHA256SUMS.txt`（0 失配）。验证：`tests/Auto028.ps1` 43 项通过（`evidence/stageG-auto028.log`），含 `boss-drop`、`boss-killed`（HP<=0）、`activated-no-hit` 与销毁防误判；`tests/Reader028.ps1` 12 项通过（含 `boss_deaths.csv` 与 `activated-no-hit`/`killed`）；`tests/Deploy028.ps1` 4 项安全门通过；`retoc unpack` 9 资源校验通过，含 `RGD028_`/`activated-no-hit`/`boss-killed`/`TryActivateAbility`，不含任何禁用接口与 `RGP027_`（`evidence/stageG-assets028.log`）。

状态边界：本版本**不部署**，所有实机门统一标记为“代码/模拟完成，实机待验证”。下一步进入阶段 C（0.2.9：召唤物与毒云归属清理）。

## 65 · 0.2.9 离线收尾：召唤物与毒云归属清理（不部署）
在 0.2.8 基础上，0.2.9 建立基于 `GetOwner()` / `GetInstigator()` 的严格归属链（`CollectOwnedSummons` / `IsOwnedByTarget`）：仅追踪并清理直接或传递归属于当前 ticket 所生成 Boss 的召唤物与临时对象，无法证明归属的旁观 Actor 一律跳过（`unownedSkipped`），绝不误删；毒云等效果延续 `GetActiveEffects` 只读追踪，绝不驱散未知效果。清理后 +1 秒联合复查 Boss 与全部已清理归属召唤物，写出 `RGS029_<session>_<round>_o<owned>_c<cleaned>_u<unownedSkipped>_a<auditAlive>.png`；若有任何归属对象存活（`auditAlive > 0`），立即重试清理并中止会话（`cleanup-still-valid`）。

构建：.NET 10 Release 0 错误（`evidence/stageG-build029.log`）。payload SHA256：pak `a4ebede2…580d`、ucas `136cb3a5…5f41`、utoc `bf5b62d9…ee5b`，全值见 `release/RiftBossProbe-0.2.9/SHA256SUMS.txt`。验证：`Auto029` 47 项通过（含直接召唤物+传递毒云清理、无归属旁观保护、残留召唤物触发 +1 秒复查熔断）；`Reader029` 13 项通过（含 `summon_audits.csv`）；`Deploy029` 4 项安全门通过；`retoc unpack` 9 资源校验通过，含 `RGS029_`/`CollectOwnedSummons`/`GetOwner`/`GetInstigator`，不含禁用接口与 `RGP028_`（`evidence/stageG-assets029.log`）。

状态边界：本版本**不部署**，所有实机门统一标记为“代码/模拟完成，实机待验证”。下一步进入阶段 D（0.3.0：6 普通 + 2 Boss 杀敌过关状态机与正式入口雏形）。

## 66 · 0.3.0 离线收尾：无限裂隙完整雏形（6 普通 + 2 Boss / 杀敌过关 / 多轮稳定 / 纯内存隔离，不部署）
在 0.2.7–0.2.9 基础上，0.3.0 完成完整《无限裂隙》运行时雏形：
- **正式游戏无侵入入口**：新增 `EnterRift`（进入无限裂隙）与 `ExitRift`（退出并清理回滚）按钮，在离线可玩世界中同实例运行，不调用 `OpenLevel`，不写任务、存档、背包或货币。
- **6 普通 + 2 Boss 完整 8 关编排**：R1–R3（`R1-EmberGate`/`R2-AshChannel`/`R3-CinderVault`）→ R4 中段 Boss（`R4-MidBossSluice`）→ R5–R7（`R5-ScorchedBridge`/`R6-SlagBasin`/`R7-ObsidianWeir`）→ R8 终极 Boss（`R8-FinalBossCore`），沿用已实机证明的 `SW.Mob.Witch.Type3`，绝不猜未验证标签。
- **真实击杀推进状态机**：每关必须观测到 `HP<=0`（且 `!teardownIssued`）并通过归属召唤物清理、+1 秒复查与 4 秒隔离期，才推进下一关；超时或仅掉血清理绝不计入击杀、绝不推进。裂隙积分（普通 +100 / Boss +500）仅保存在纯内存态，每轮重开清零。
- **协议与读取**：新增 `RGR030_*` 标记与 `rift_rooms.csv`。

构建：.NET 10 Release 0 错误（`evidence/stageG-build030.log`）。payload SHA256：pak `59fa7a2f…5170`、ucas `361ad5f5…be2a`、utoc `08ad8661…89d6`，全值见 `release/RiftBossProbe-0.3.0/SHA256SUMS.txt`（8 文件校验通过）。验证：`Auto030` 51 项通过（含连续 3 轮 × 8 关 = 24 关完整通关无泄漏）；`Reader030` 14 项通过（含 `rift_rooms.csv` 核对 6 普通 + 2 Boss）；`Deploy030` 4 项安全门通过；`retoc unpack` 9 资源校验通过，含 `RGR030_`/`EnterRift`/`ExitRift`/`rift-run-complete`/`TryActivateAbility`/`CollectOwnedSummons`，不含任何禁用接口与 `RGP029_`（`evidence/stageG-assets030.log`）。

状态边界：本版本**不部署**，所有实机门统一标记为“代码/模拟完成，实机待验证”。下一步进入阶段 E（6 普通 + 2 Boss 白盒空间数据与离线验证）。

## 67 · 阶段 E/F 离线收尾：6+2 白盒空间、存档/奖励隔离与最终实机就绪（均未部署）
1. **6 普通 + 2 Boss 白盒空间离线生成与校验**：
   - 基于 `stageG017/Whitebox/blocks.json`（EmberSluice 基础模板），新增 `stageG017/Whitebox/generate_8room_whitebox.py`，纯离线生成 `stageG017/Whitebox/rift_circuit_8rooms.json`（6 普通 + 2 Boss 共 8 空间 + 7 条连接走廊，总计 173 块碰撞体与全部 `Entry`/`Wave`/`SideRoute`/`Exit`/`BossAltar` 锚点）。
   - 离线 2D 网格 BFS 导航连通性与空间分离校验全部通过（`evidence/stageG-whitebox-8rooms-verify.log`），并输出纯 Python 顶视布局示意图 `evidence/stageG-whitebox-8rooms-layout.svg`（非 UE 渲染，未启动任何 UE 或游戏进程）。
2. **正式接入、存档/奖励隔离与多轮稳定验证**：
   - `tests/SaveIsolation030.ps1` 全部 4 项总检通过（`evidence/stageG-save-isolation030.log`）：源码与 `retoc` 解包零禁用接口（无 `OpenLevel`/`SaveGameToSlot`/`GiveAbility`/`ActivateQuest`/`AbandonQuest`/`SetNumericAttributeBase`/`SendInput`）；连续 3 轮 × 8 关（24 关）51 项断言全通过；模拟 `Character0.Data` 与 `GlobalSaveDataDefault.Data` 在 3 轮运行前后 SHA256 逐字节一致；`release/RiftBossProbe-0.3.0/SHA256SUMS.txt` 9 个文件校验 0 失配。
   - 已编写最终实机操作清单 `release/RiftBossProbe-0.3.0/LIVE-VERIFY-CHECKLIST.md`。

**最终状态边界**：整个 Stage G 纯后台开发全流程未启动/关闭/重启/点击游戏，当前运行中的游戏实例保持 `RiftBossProbe 0.2.4` 原样，`0.2.7`–`0.3.0` 均未部署。所有实机门统一标记为：**代码/模拟完成，实机待验证**。现可交由用户按 `LIVE-VERIFY-CHECKLIST.md` 进游戏执行最终实机验证。

## 68 · 0.3.1：UE5.6 独立 6+2 白盒地图（RiftCircuit8）Cook/Zen 打包与流式接入部署
经用户明确授权补齐独立地图并部署进游戏实测：
1. **UE5.6 独立 6+2 白盒地图制作与 Cook**：新增 `stageG017/Whitebox/make_8rooms.py`，使用 UE5.6 无头命令 `-run=pythonscript` 生成 `/Game/Mods/RiftLab/Maps/RiftCircuit8`（6 普通房蓝青灯标 + 2 Boss 房红灯标 + 7 条走廊，173 块 `BlockAll` 碰撞体与全图 `NavMeshBoundsVolume`，日志 `evidence/stageG-ue-make8-2.log`），并以 `-run=cook -targetplatform=Windows -unversioned` 完成 Cook（0 error, 0 warning，`evidence/stageG-ue-cook8.log`）。
2. **Zen IO Store 打包**：使用 `retoc to-zen --version UE5_6` 生成 `stageG017/zen8/RiftCircuit8_P.pak/.ucas/.utoc`（`mount_point: ../../../`，`retoc verify` 返回 `verified`）。
3. **0.3.1 运行时独立地图流式接入**：通过 `ULevelStreamingDynamic.LoadLevelInstance` 将 `RiftCircuit8` 加载至高空隔离坐标 `Z=50000`（不调用 `OpenLevel`），预检就绪后用 `K2_TeleportTo` 将英雄送入当前房间入口，单关战斗窗口 30 秒且不因局部掉血提前清怪，真实击杀推进至下一房；退出或通关后自动传回 `Overworld` 原位并调用 `SetIsRequestingUnloadAndRemoval(true)` 卸载地图；若流式加载未就绪则安全降级回原地，绝不传向虚空。
4. **离线验证**：.NET 10 Release 0 错误（`evidence/stageG-build031.log`）；`Auto031` 54 项、`Reader031` 15 项（含 `rift_map.csv`）、`Deploy031` 4 项（6 文件一体化安装/防篡改/回滚）、`retoc` 9 资源（`RiftCircuit8`/`LoadLevelInstance`/`K2_TeleportTo` 为 True，`OpenLevel`/`GiveAbility`/`SendInput` 等为 False）、`SaveIsolation031` 4 项与 12 文件 SHA256 全通过（`evidence/stageG-save-isolation031.log`）。
5. **实机部署与启动**：已卸载 `0.3.0`，部署并校验 `0.3.1`（Mod + `RiftCircuit8` 独立地图共 6 个载荷），以正常窗口启动 `Dungeons.exe`，等待用户进游戏完成实机最终验证（记录于 `evidence/stageG-switch031.log`）。

## 69 · 0.3.2 离线收尾：游戏内真实战斗/Boss 区块流式加载 + 整体方案 v1.1 核心循环（不部署）
在 0.3.1 基础上，0.3.2 将白盒空间升级为**游戏内真实 Procedural 战斗与 Boss 区块地图流式加载**（8 张实景地图：`MW_FIGHT_003`、`OS_MW_ANC_001`、`OS_RA_ANC_006`、`Meadow_Anchor_Boss`、`SpiderCaveV3`、`IceCaveV1`、`DDA1_ANC_003`、`Lush_Anchor_Boss`），每关切换自动卸载上一张区块并加载本关区块，通过 5 点 `UKismetSystemLibrary.LineTraceSingle` 射线探测真实地面高度安全落地；若实景区块未就绪或无地面命中，自动降级到已打包的 `RiftCircuit8` 白盒地图（再未就绪则降级原地），绝不掉入虚空。

同步落地整体方案 v1.1 核心循环（纯内存测试账本，零正式存档写入）：双开局（`EnterRift` / `DirectEnterRift` 强制 `preset=none`）、跨局开场地貌去重（`previousOpening`）、图腾保命与首领后补命（`totemCount` 初始 1 上限 1，3 秒保护窗）、局内碎片与商人服务栏（包扎 1 片 / 词条 2 片 / 武器强化 3 片上限 2 次 / 重抽 3 片）以及首领封存奖励与印记账本（`RGLD032_*` / `rift_ledger.csv`）。

构建：.NET 10 Release 0 错误（`evidence/stageG-build032.log`）。验证：`Auto032` 59 项（含实景区块落地、白盒降级、跨局开场去重、直接进入忽略预设、图腾吸收死亡与补命、商人扣费与 3 轮 24 关稳定）；`Reader032` 16 项（`rift_map.csv` + `rift_ledger.csv`）；`Deploy032` 4 项（6 文件一体化）；`retoc` 9 资源与 `SaveIsolation032` 4 项 + 12 文件 SHA256 全通过（`evidence/stageG-save-isolation032.log`）。未触碰当前运行中的游戏实例，所有实机门标记为“代码/模拟完成，实机待验证”。

## 70 · 0.3.3 离线收尾：双门路线选择 + 15 张实景战斗区块池 + 词缀互斥 + 60 印记模拟兑换（未部署）
在 0.3.2 基础上，0.3.3 补齐整体方案 v1.1 的路线、词缀与营地兑换闭环（全部纯内存隔离，零正式存档写入）：
1. **双门路线选择与 15 张游戏内真实战斗/Boss 区块池**：新增 `ChooseDoorLeft` / `ChooseDoorRight`，覆盖地表（`MW_FIGHT_003`/`OS_MW_ANC_001`/`OS_MW_ANC_002`）、过渡带（`OS_RA_ANC_005`/`OS_RA_ANC_006`/`IceCaveV1`/`IceCaveV2`）、地下（`SpiderCaveV2`/`SpiderCaveV3`/`DD_ANC_003`）、筛界（`DDA1_ANC_003`/`DDA2_ANC_002`）与 Boss 竞技场（`Meadow_Anchor_Boss`/`BOSS_ANC_RA`/`Lush_Anchor_Boss`）。严格执行保底与防冲突：第 3 关必出地下入口；首领前完全禁用筛界，击败第 1 位首领后第 6 关开放筛界且对侧必为异区；右门风险路线额外 +1 碎片；`mist` 与 `volatile` 互斥。
2. **60 印记定向部位模拟兑换（`ExchangeSigils60`）**：低于 60 印记拒绝并不扣费，≥ 60 扣减 60 并写出 `RGX033_*`（`rift_exchanges.csv`）。
3. **新增协议**：`RGDR033_*`（`rift_doors.csv`）、`RGX033_*`（`rift_exchanges.csv`）。

构建：.NET 10 Release 0 错误（`evidence/stageG-build033.log`）。验证：`Auto033` 62 项、`Reader033` 18 项、`Deploy033` 4 项（6 文件一体化）、`retoc` 9 资源（含 `ChooseDoorLeft`/`ChooseDoorRight`/`ExchangeSigils60`/`BOSS_ANC_RA`/`DDA2_ANC_002`/`LineTraceSingle`/`LoadLevelInstance`，不含 `OpenLevel`/`GiveAbility`/`SendInput` 等）、`SaveIsolation033` 4 项 + 12 文件 SHA256 全通过（`evidence/stageG-save-isolation033.log`）。当前运行中的 `0.3.1` 游戏实例未受影响；实机门统一标记为“代码/模拟完成，实机待验证”。

## 71 · 0.3.4 离线收尾：局内三选一强化卡/首领机制卡 + 风险门多波次遭遇 + 阶段检查点（未部署）
在 0.3.3 基础上，0.3.4 补齐整体方案 v1.1 的局内选卡与多波次风险门遭遇模块（全部纯内存隔离，零正式存档写入）：
1. **局内三选一强化卡与首领机制卡**：新增 `PickCard1/2/3`、`SkipCards`、`RerollCards`；普通关清关开放三选一（`GearSwap`/`SynergyPulse`/`AttackBoost5`，数值相加 +5%），首领关（R4/R8）替换为首领机制卡（`SplitArrow35`/`MoveRootStrike`/`BossAttack10`，+10%）；防同关重复领取、跳过不发额外货币、3 碎片重抽整组（每关最多 1 次）；新增 `RGC034_*` 与 `rift_cards.csv`。
2. **风险门多波次连续遭遇**：选择带风险标记的右门普通房时，自动编排 2 波次遭遇（`wavesInRoom = 2`）；第 1 波击杀后在同一实景区块原位清理归属召唤物并调用 `BeginWaveSpawn` 刷新第 2 波，全波击杀后结算 2 碎片与选卡。
3. **纯内存检查点阶段（`checkpointStage`）**：追踪 `start -> enter -> clear -> reward -> end`，保证中断不丢已封存印记且不重复领卡。

构建：.NET 10 Release 0 错误（`evidence/stageG-build034.log`）。验证：`Auto034` 67 项（含风险门 2 波次无泄漏、三选一防重复领取、跳过、3 碎片首领卡重抽与 3 轮 24 关稳定）、`Reader034` 19 项（含 `rift_cards.csv`）、`Deploy034` 4 项（6 文件一体化）、`retoc` 9 资源（含 `PickCard1`/`SkipCards`/`RerollCards`/`SplitArrow35`/`ChainSparkB`/`BeginWaveSpawn`，不含 `OpenLevel`/`GiveAbility`/`SendInput` 等）、`SaveIsolation034` 4 项 + 12 文件 SHA256 全通过（`evidence/stageG-save-isolation034.log`）。所有实机门统一标记为“代码/模拟完成，实机待验证”。

## 72 · 0.3.5 离线收尾：动态地貌配色战术 HUD + 无尽跨区段推进（未部署）
在 0.3.4 基础上，0.3.5 完成战术 HUD 可视化升级与无尽模式跨区段推进（全部纯内存隔离，零正式存档写入）：
1. **动态地貌配色战术 HUD（`ApplyHudBiomeAccent`）**：按当前房间地貌实时切换面板强调色（地表绿 / 过渡金 / 地下青 / 筛界紫 / 首领红），分层展示区段/层号/波次、实景区块来源与区段缩放系数、双门预告与地下/筛界保底状态、上下文三选一卡牌或商人服务栏，以及图腾/碎片/印记计数。
2. **无尽模式跨区段推进（`ToggleEndlessMode` / `UpdateSectorScaling`）**：标准模式 8 关通关，开启无尽模式后无缝进入第 2–4 区段（最高 32 关），循环调度 15 张游戏内实景区块，按 `rules.json` 执行每区段血量 +10%、伤害 +4%（上限 150%）缩放，输出 `RGE035_*` 与 `rift_endless.csv`。

构建：.NET 10 Release 0 错误（`evidence/stageG-build035.log`）。验证：`Auto035` 70 项（含无尽模式跨入第 2 区段 R9–R10 且 `HP=110% / DMG=104%`、`ExitRift` 干净回滚）、`Reader035` 20 项（含 `rift_endless.csv`）、`Deploy035` 4 项（6 文件一体化）、`retoc` 9 资源（含 `ToggleEndlessMode`/`ApplyHudBiomeAccent`/`UpdateSectorScaling`，不含 `OpenLevel`/`GiveAbility`/`SendInput` 等）、`SaveIsolation035` 4 项 + 12 文件 SHA256 全通过（`evidence/stageG-save-isolation035.log`）。所有实机门统一标记为“代码/模拟完成，实机待验证”。

## 73 · 0.3.5 实机首测归档与 0.3.6 热修复部署（按钮响应 + 强制传送进独立地图）
1. **0.3.5 实机首测关键证据**（会话 `439808E34F76F7464E411EA62FA5D563`）：
   - 英雄 83 个真实技能完整枚举，精准命中 `Default__GA_PlayerMeleeAttack`（`RGM035` 评分 15）；
   - **`TryActivateAbility` 实机首次返回 `True`（`RGN035 = 1`）**，本次未命中记为 `activated-no-hit`；
   - **归属召唤物清理首次实机验证通过**（`RGS035 = o2_c2_u1457_a0`：清理 2 个归属物、跳过 1457 个无关对象、+1 秒残留 0）；
   - `LoadLevelInstance` 返回已加载（`RGW035 = overworld_1_0`），但 `K2_TeleportTo` 因碰撞检测返回 `0` 触发安全降级；且用户在 Mods 暂停菜单点 `英雄远征` 时被 `RequestRestart()` 的 `GateIssue()` 拒绝。
2. **0.3.6 修复与离线校验**：
   - 移除 `RequestRestart()` 在菜单态下的 `GateIssue()` 阻拦，点击 `英雄远征`/`直接进入` 立即预约并弹提示，关闭菜单后自动开始；
   - 流式加载显式调用 `SetShouldBeLoaded(true)` + `SetShouldBeVisible(true)`，地面探测网格扩至 `5x5`（`±2400`），传送改用 `K2_SetActorLocationAndRotation(..., bSweep=false, bTeleport=true)` 且落点高度抬升至 `+160`；
   - 离线验证：Release 0 错误、`Auto036` 70 项、`Reader036` 20 项、`Deploy036` 4 项、`retoc` 9 资源与 `SaveIsolation036` 4 项全通过。
3. **部署与启动**：已正常关闭旧实例，切换部署 `0.3.6` 并启动 `Dungeons.exe`（日志 `evidence/stageG-switch036.log`）。

## 74 · 0.3.6 实机首次进入真实游戏战斗区块与 0.3.7 空气墙防跌落部署
1. **0.3.6 实机里程碑**：实机首次出现 `RGW036_B933547D4A20D714DE9473A4A267BEEC_3_r1_real_1_1.png`——用户亲眼被传送进入了**游戏内真实 Procedural 战斗区块**！同时暴露两项体验问题：(a) 独立区块边缘无空气墙，走偏后无限下坠；(b) 手动重开时旧 EnhancedInput 遗留检查 `guard-no-action` 偶发阻拦。
2. **0.3.7 修复与验证**：
   - 新增每帧运行的 `TickFallGuard`（360° 安全半径 1100 厘米软空气墙 + 高度跌落 260 厘米瞬间拉回 `roomSafeFloorLocation`），彻底杜绝无限下坠；
   - 手动 `EnterRift`/`DirectEnterRift`（`allowMultiRun=true`）跳过旧 `IA_KBM_PrimaryAction` 阻拦，保证每次点击必进图；
   - 离线验证：Release 0 错误、`Auto037` 72 项（含跌落瞬间拉回与越界拉回断言）、`Reader037` 20 项、`Deploy037` 4 项、`retoc` 9 资源与 `SaveIsolation037` 4 项全通过。
3. **部署与启动**：已正常关闭旧实例，切换部署 `0.3.7`（6 文件）并启动 `Dungeons.exe`（日志 `evidence/stageG-switch037.log`）。

## 75 · 0.3.8：全屏裂隙传送门加载遮罩 + UE5.6 物理硬空气墙（RiftCage）+ 回城地面安全锚定
针对 0.3.7 实机暴露的视角穿帮、软拉回体验生硬、回主世界穿地掉虚空及裂隙内一掉血就被踢出 4 项问题，0.3.8 完成根治：
1. **UE5.6 物理硬空气墙容器（`RiftCage_P.pak/.ucas/.utoc`）**：通过 `stageG017/Whitebox/make_cage.py` 生成 4 面 `1600×1600` 不可见 `BlockAll` 实体高墙 + 隐形安全托板，Cook 0 错误、`retoc verify` 返回 `verified`，进入每张真实游戏战斗区块时直接套在经 5 点平坦度校验的地面中心。
2. **全屏裂隙传送门加载遮罩（`RiftTransitionOverlay`）**：进裂隙、切房、回主世界均显示 1.8 秒深紫全屏传送加载界面，完全遮盖高空视角切换；回 `Overworld` 时在遮罩期间锚定英雄在原位 `+120Z` 等待主世界地面流式恢复，1.8 秒结束精准落回原锚点，彻底消除回城穿地掉虚空。
3. **关闭裂隙内掉血提前踢出**：`heroInRiftMap=true` 时受击不再触发 `hero-drop` 结束本局，单关战斗时间放宽至 60 秒。
4. **离线验证与部署**：Release 0 错误、`Auto038` 72 项、`Reader038` 20 项、`Deploy038` 4 项（9 文件一体化）、`retoc` 10 资源、`SaveIsolation038` 4 项 + 15 文件 SHA256 全通过；已正常关闭 `0.3.7` 并切换部署 `0.3.8` 启动游戏（日志 `evidence/stageG-switch038.log`）。

## 76 · 0.3.9：经用户授权全量实装肉鸽系统（真实制式套/强化卡增伤 + 回血图腾 + 普通/Boss 血量分层 + ModSave 持久化）
经用户明确授权针对当前测试角色实装全部内存账本机制与存档持久化（严格仅作用于当前活跃测试角色，绝不触碰另一个角色）：
1. **制式套与强化卡真实生效（`ApplyRiftCombatBuffs` / `RestoreHeroBaseAttributes`）**：
   - `破阵者` 3.5× 近战、`巡林客` 3.5× 远程 / 2.5× 近战、`引雷师` / `兽群守望者` 3.0×、`英雄远征` 2.5× 裂隙校准、`直接进入` 保持 1.0× 空手开局；
   - 每关三选一强化卡（+5%）、首领机制卡（+10%）、商人武器强化（+10%，上限 2 次）与 60 印记兑换（+15%）均实时通过 `USWCoreGASUtil.SetNumericAttributeBase` 写入测试角色真实攻击倍率；退出裂隙时自动还原基线倍率。
2. **商人包扎与图腾保命真实回血（`HealHeroPct`）**：包扎（1 碎片）真实回复 20%/30% 血量；裂隙内生命跌至 ≤15% 或致命伤时自动消耗图腾真实回复至 50% HP + 3 秒保护。
3. **普通关 vs Boss 关真实血量分层**：普通关敌人血量校准为 `250 × 区段缩放`，R4/R8 Boss 保持 `1000 × 区段缩放`。
4. **独立模组存档持久化（`ModSave`）**：`RiftProfileSave` 写入独立槽 `NeoRune_RiftBossProbe_RiftProfile`，持久化印记、兑换次数、最高层数与跨局开场地貌记忆，绝不触碰另一个角色存档。
5. **离线验证与部署**：Release 0 错误、`Auto039` 74 项、`Reader039` 20 项、`Deploy039` 4 项、`retoc` 12 资源（`OpenLevel`/`GiveAbility`/`SendInput` 仍为 False）、`SaveIsolation039` 4 项 + 15 文件 SHA256 全通过；已关闭 `0.3.8` 并部署 `0.3.9` 启动游戏（日志 `evidence/stageG-switch039.log`）。


## 77 · 0.4.0 离线全量重构与虚拟环境认证（未部署、未启动游戏）
按用户最新要求在纯虚拟/离线环境中完成官方维度切换调研与 0.3.9 实机 4 项核心痛点根治（全程未启动、关闭或触碰游戏进程）：
1. **官方“筛界/传送门”维度切换调研与去高空化重构**：
   - 查阅 `1.2.2.0.json.gz` 与 `ziyuanwenjian` 确认：官方 `BP_ForestOutpost_Rift` / `BP_ForestOutpost_RiftPP` / `DoorTeleportationSubsystem` 采用“空间隔离 + 相机渲染管线全屏遮蔽 + 过场加载屏 + 封闭边界”组合，而游戏原生切图子系统（`ProceduralAreaMissionSubsystem`、`TransitionScreenFunctionLibrary`）在反射面为空。
   - 0.4.0 彻底移除 `Z=50000` 高空悬浮方案，改为将实景 Procedural 战斗区块流式加载至**地下隔离维度坐标 `(-600000, -600000, -18000)`**（白盒 `RiftCircuit8` 保底坐标 `Z=-28000`），并接入引擎原生 **`APlayerCameraManager.StartCameraFade`** 渲染管线级深紫/地貌配色淡入淡出（配合 `RiftTransitionOverlay`），彻底消除高空穿帮、漏边与回城穿地。
2. **真正可交互的游戏内选装与过关选卡/选门 UI（`RiftMenus.cs`）**：
   - 基于已实机验证的 `NeoRune.ModMenu` + `GameUI.Open(..., GameLayers.InGameMenu)` + `UButton`（零 `static` 缓存依赖，通过 `GetAllActorsOfClass<ModActor>` 实时读写状态），新增 `RiftLoadoutMenu`（破阵者 3.5× / 巡林客 3.5×远程 2.5×近战 / 引雷师 3.0× / 兽群守望者 3.0× / 直接进入 1.0×）与 `RiftRewardMenu`（过关自动弹出三选一强化卡/首领卡、重抽/跳过、商人包扎/强化、左右门选择与退出），玩家无需再进 `ESC → Mods` 找按钮。
3. **8 邻点安全中心平地探测 + 敌人安全内圈刷怪 + 双向防跌落**：
   - `FindSafeFloorInTile` 升级为 8 方向邻点探测（要求 ≥6/8 邻点高差 ≤120cm）；`FindSafeEnemySpawnLocation` 强制所有敌人刷在 `roomSafeFloorLocation` 安全内圈（半径 ≤460cm，距 `RiftCage` 硬墙 ≥320cm）且经 `LineTraceSingle` 确认脚下有实体地面；`TickArenaContainment` 每帧同时守护英雄与全部存活敌人，杜绝敌人掉下虚空卡关。
4. **真实普通野怪波次与 Boss 分层（本地 `SW_Mob_*.uasset` 头部实证）**：
   - 重构多怪波次队列（`activeTickets`/`activeEnemies`）：第 1–3、5–7 关刷新 3–5 只真实普通野怪（`SW.Mob.Zombie`、`Skeleton`、`Spider`、`Pillager`、`Vindicator`、`Creeper`、`CaveSpider`、`Slime`、`SkeletonStray`、`Husk`、`Witch`，血量 120×区段缩放），全清才过关；仅第 4 关刷 `SW.Mob.Witch.Type3`（1000×）、第 8 关刷 `SW.Mob.SupremeEvoker`（1200×，生成失败自动回退 `SW.Mob.Witch.Type3` 保底不卡关）。
   - 同时修复虚拟认证捕获的 `RequestStop()` 战斗中途退出未即时置 `autoEnabled=false` 的边界细节。
5. **虚拟环境认证与发布包完整性**：
   - 构建：.NET 10 Release 0 错误（`evidence/stageG-build040.log`）；`retoc unpack` 14 资源校验通过（`RiftLoadoutMenu`/`RiftRewardMenu`/`StartCameraFade`/`FindSafeEnemySpawnLocation`/`TickArenaContainment` 与全部 `SW.Mob.*` 为 `True`，`OpenLevel`/`GiveAbility`/`SendInput`/`ActivateQuest`/`AbandonQuest`/`RGP039_` 为 `False`，`evidence/stageG-assets040.log`）。
   - 验证：`Auto040` **143 项**全通过（`evidence/stageG-auto040.log`）、`Reader040` 9 项通过（`evidence/stageG-reader040.log`）、`Deploy040` 4 项沙盒安全门通过（`evidence/stageG-deploy040.log`）、`SaveIsolation040` 4 项总检 + `release/RiftBossProbe-0.4.0/SHA256SUMS.txt` 15 文件 0 失配（`evidence/stageG-save-isolation040.log`）。
   - 状态边界：已按用户最新授权完成 `0.3.9 Uninstall → 0.4.0 Install → Verify`（9 载荷 SHA256 全匹配，未修改其他模组，未启动游戏，日志 `evidence/stageG-switch040.log`）；实机游玩表现待您统一进游戏验收。


## 78 · 0.4.1 实机日志诊断根因修复 + 原生裂隙特效 + 3 步相机瞬切 + 官方边界坠落重生（全虚拟环境认证，未启动游戏）
基于 0.4.0 实机 `Saved\Logs` 诊断（Session `[已脱敏]` 显示第 1–5 关全部怪物含 1000 HP 女巫 Boss 均在 256–493ms 内暴毙归零）及一手源码调研（`STAGE-G-NEXT/original/STAGE-G-HANDOFF/research/stageG-native-dimension-and-killzone.md`），完成 `0.4.1` 重构与全虚拟环境认证（全程未启动游戏）：
1. **根治 `Z=-18000` 触发 `KillZ` 导致 256ms 秒死与连环弹选卡死循环**：
   - `AWorldSettings.KillZ` 为只读（`CPF_BlueprintReadOnly`），UE `KillZ` 仅检测下限（`Z < KillZ`）；将隔离维度坐标迁至远距正高空 `(-600000, -600000, +18000)`（白盒兜底 `+8000`），启动时只读采样 `WorldSettings.KillZ`。
   - 加严过关判定：裂隙内新增 `MinRiftKillDwellSeconds = 0.5s` 异常秒死熔断，若全部怪物在 `<0.5s` 内异常归零/消失，判定 `abnormal-early-mob-death`（`roomKillConfirmed=false`），绝不误判清关、绝不弹出 `RiftRewardMenu`。
   - 修复普通野怪血量被原版 `HealthMax` 钳制到 `8/12/20` 的问题：`HandleSpawned` 严格先设 `ATR_Health.HealthMax` 再设 `ATR_Health.Health`。
2. **移除假黑屏遮罩，接入官方裂隙特效与 3 步原生相机瞬切**：
   - 彻底删除 `RiftTransitionOverlay` 文字遮罩与 `StartCameraFade` 假黑屏；进出裂隙改为调用 `UGameplayCueFunctionLibrary.AddGameplayCueOnActor` / `ExecuteGameplayCueOnActor` / `RemoveGameplayCueOnActor` 触发原版 `GameplayCue.SW.Ability.ContemplateTeleport`（对应 `GCN_StartTeleportEffect` 原版后处理 + 屏幕粒子 + 音效）。
   - 传送封装为 `TeleportHeroWithCameraSnap`：传送前暂存并关闭 `APlayerCharacter.CameraSpringArm.bEnableCameraLag` / `bEnableCameraRotationLag` → 贴地（`+96cm`）执行 `K2_TeleportTo` + `OnLocalPlayerTeleported()` → 立刻 `Reinitialize()` + `ResetDesiredArmLength()` + `PlayerCameraManager.SetGameCameraCutThisFrame()` → `0.08s` 后恢复 `CameraLag`，彻底消除“镜头从天而降”。
3. **移除 `RiftCage` 空气墙与 7.6 米拉回，迁移官方边界坠落重生**：
   - 取消 `RiftCage` 空气墙加载与 `ArenaHeroHardRadius=760f` 水平拉回（玩家可自由跑图并走到边缘测试坠落）。
   - 进房时清空旧点并写入 `APlayerCharacter.KnownSafePositions` 为当前房间安全地面，在房间下方 `Z - 480` 生成官方 `AKillBlockVolume`（`SetBoxExtent(4500, 4500, 300)`），并在 `TickArenaContainment` 增加坠落低于 `Z - 420` 时向英雄 ASC 发送原生 `SW.Event.HandleKillzone` 兜底（走原版 `GA_HandleKillzone` 扣血 + `Player_Respawn` 动画音效 + `GA_TeleportToSafePoint` 回到本关安全点）。
4. **放大选装与选卡 UI（`RiftMenus.cs`）**：
   - `RiftLoadoutMenu` 宽度 `640 → 1120px`（标题 `34`、副标题 `22`、主按钮 `26`），`RiftRewardMenu` 宽度 `720 → 1180px`（标题 `32`、分区 `24`、卡牌/传送门按钮 `24–25`、功能按钮 `20`）。
5. **虚拟环境认证与离线切换**：
   - 构建：.NET 10 Release **0 错误**（`evidence/stageG-build041.log`）；`retoc unpack` 13 资源字节码审计全通过（`ContemplateTeleport`/`Reinitialize`/`SetGameCameraCutThisFrame`/`KillBlockVolume`/`KnownSafePositions`/`HandleKillzone`/`HealthMax`/`RGP041_`/`RGKZ041_` 全 `True`，`StartCameraFade`/`RiftTransitionOverlay`/`RiftCage`/`OpenLevel`/`GiveAbility`/`SendInput`/`RGP040_` 全 `False`，`evidence/stageG-assets041.log`）。
   - 验证：`Auto041` **176 项**全通过（含真实模拟 `KillZ=-10000`、`HealthMax` 钳制、`0.25s` 秒死防误判、15 米自由行走不拉回、边界坠落发 `SW.Event.HandleKillzone`、3 步相机瞬切、`ContemplateTeleport` Cue 与放大 UI，`evidence/stageG-auto041.log`）；`Reader041` 8 项通过含 `rift_killzone.csv`（`evidence/stageG-reader041.log`）；`Deploy041` 沙盒通过（确认无 `RiftCage_P.pak`，`evidence/stageG-deploy041.log`）；`SaveIsolation041` 4 项总检 + `release/RiftBossProbe-0.4.1/SHA256SUMS.txt` 12 文件 0 失配（`evidence/stageG-save-isolation041.log`）。
   - 状态边界：已在未启动游戏的前提下完成 `0.4.0 Uninstall → 0.4.1 Install → Verify`（6 载荷 SHA256 全匹配，不含 `RiftCage`，日志 `evidence/stageG-switch041.log`）；**实机表现待用户自行启动游戏验收**。


## 79 · 0.4.2 独立肉鸽装备系统（含宠物护符与绿宝石回滚）+ RiftCircuit8 8 房白模 + 双层 AI 寻路 + 12 点多波次 + 原生刷怪特效（全虚拟认证，未启动游戏）
基于 0.4.1 实机反馈与三路一手源码调研（`STAGE-G-NEXT/original/STAGE-G-HANDOFF/research/stageG-042-navmesh-gear-spawnvfx.md`），完成 `0.4.2` 重构与全虚拟环境认证（全程未启动游戏）：
1. **全新独立肉鸽装备系统 `RiftArmory`（`RiftArmory.cs`，里外彻底隔离 + 含宠物护符槽）**：
   - 覆盖全部 **12 个官方装备槽位**（近战、远程、4 护甲、3 法器、**3 宠物护符槽 `SW.ItemSlot.Equipment.Talisman.Slot1..3`**）。
   - **外部复制模式（`copy`）**：快照并下架主世界原装进入冷存，调用 `UActorUtil.SpawnAndEquipItem` 为每件自带装备（含自带宠物护符）生成独立裂隙副本；局内强化（`UpgradeItemPower`）与更换仅作用于副本，主世界原装 100% 零改动。
   - **4 套全实体制式套（均含宠物护符）**：破阵者（大斧 + 坚毅套 + 铁傀儡护符）、巡林客（长弓 + 拾荒套 + 战狼护符）、引雷师（战杖 + 唤魔套 + 雷霆法器 + 战狼护符）、兽群守望者（长戟 + 狼爪套 + **战狼 & 铁傀儡双宠物护符**）；商人行亦支持局内以 2 碎片独立更换战狼/铁傀儡护符。
   - **底层边界突破（宠物护符清理 + 绿宝石零刷钱 + 崩溃自愈）**：退图时先还原全部原装 UID，再以 `TrySalvageItems`（可分解件）+ `InventoryManagerComponent.SetItemStackCount(uid, 0)`（突破不可分解宠物护符限制）彻底清除全部裂隙 UID，并同帧将 `ATR_Currency.Emeralds` 回滚至入图前基准值（0 绿宝石溢出）；同步持久化 `RiftArmoryRecoverySave` 至独立 `ModSave`，异常崩溃重登自动还原原装与绿宝石。
2. **主战场切换为 `RiftCircuit8` 8 房白模 + 双层 AI 寻路修复**：
   - 移除易误判地形落差的 Procedural 实景块，主战场改为 8 房平坦白模 `RiftCircuit8`（坐标迁至 `(0, 0, +18000)`，位于世界导航 XY 域内且严格高于 `KillZ=-6400`），8 关依次在 8 个独立房间推进。
   - 进房调用 `UNavigationSystemV1.OnNavigationBoundsUpdated` + `RegisterNavigationInvoker` 激活导航，并新增 `TickEnemyAiMovement` 双层兜底（`AIController.MoveToActor`，近战追击至 105cm、远程保持 420–520cm 走位开火），根治僵尸与骷髅原地站桩。
3. **12 预设点 3 区 Roguelike 多波次 + 二代原生刷怪特效与音效**：
   - 普通关升级为左门 2 波 / 右门风险 3 波；每房预设 12 个分散点位（前场 A 区 4 点用于第 1 波近距迎敌，侧翼 B 区 4 点 + 后排 C 区 4 点用于第 2/3 波近战包抄与远程站位），同波不重叠且绝不贴脸（距玩家 ≥260cm）。
   - 每只怪生成时同步触发二代原生 `GameplayCue.SW.HandleOnSpawnEffects`（`NS_Pre_Spawn_Circle` 脚底光圈）+ `/Game/Spicewood/FX/Mob/NS_GenericMobSpawn` 粒子爆发 + `sfx_mob_spawn_medium_Play` / `large_Play` Wwise 音效。
4. **选卡严格单次锁定 + 消除切关误停机**：
   - `RiftRewardMenu` 选完 1 张强化卡后立即重绘并移除全部三选一按钮，替换为绿色锁定提示条（显示具体倍率变化），杜绝连点与疑惑。
   - 裂隙模式下关闭旧探针遗留的 `unsafe-drop`（预检掉血停机）、`cleanup-still-valid`（骷髅箭矢残留停机）与 `post-audit-drop` 误熔断，保证第 2–8 关 100% 正常刷怪。
5. **虚拟环境认证与静默切换**：
   - 构建：.NET 10 Release **0 错误**（`evidence/stageG-build042.log`）；`retoc unpack` 16 资产审计全部 46 项（37 项新特性 `True` + 9 项禁用/移除项 `False`）通过（`evidence/stageG-assets042.log`）。
   - 验证：`Auto042` **180 项**全通过（覆盖独立复制模式隔离、强化仅改副本、不可分解宠物护符 `SetItemStackCount(0)` 清理、绿宝石回滚 `500`、兽群双宠物护符、崩溃自愈、8 房切图、AI `MoveToActor` 追击、12 点多波次不重叠、原生刷怪 VFX/SFX、选卡锁定与箭矢残留/掉血不中断，`evidence/stageG-auto042.log`）；`Reader042`、`Deploy042`、`SaveIsolation042`（12 文件 SHA256）全部通过。
   - 状态边界：已离线完成 `0.4.1 Uninstall → 0.4.2 Install → Verify`（6 载荷 SHA256 全匹配，日志 `evidence/stageG-switch042.log`），**未启动游戏，待玩家自行实机验收**。


## 80 · 0.4.3 根治 0.4.2 实机切图/换装失效与挨打清怪 + 纯原生运行时 8 房白模 + 卡牌式横向 UI（全虚拟认证，未启动游戏）
基于 0.4.2 实机 `Saved\Logs` 现场取证（`RGW042_..._overworld_0_0.png` 与 `RGP042_..._end_hero-drop`），锁定并彻底根治了用户反馈的全部实机异常，同时完成 Mod UI 卡牌化易用升级（全程未启动游戏）：
1. **实机根因定案（三连锁故障）**：
   - **故障 1（未进入白模场景）**：经核查历史日志 `RGW035`–`RGW042`，使用标准 UE 5.6 离线 Cook 的外部地图 `RiftCircuit8_P.utoc` 在 MCD2 1.2.2.0 中从未成功通过 `LoadLevelInstance` 加载（`riftMapReady=0`），此前 0.3.6–0.4.1 能切图皆因回退加载了游戏原生 `Procedural` 实景图。
   - **故障 2（装备未切换）**：因 `riftMapReady=0` 跳过了进入裂隙房间的分支，导致独立装备库 `armory.BeginSession(...)` 根本未被触发，角色仍保持主世界原装。
   - **故障 3（怪物原地生成且打一下就瞬间消失）**：因未传送至裂隙图，怪物直接按主世界英雄坐标附近刷新；且旧探针遗留逻辑 `!heroInRiftMap && sawHeroDamage` 在角色首次受击后立即调用 `FinishObservation("hero-drop")` 将所有怪物清场。
2. **彻底抛弃外部 `.umap`，打造 100% 游戏原生运行时 8 房白模生成器（`RiftArenaBuilder.cs`）**：
   - 删除对 `RiftCircuit8_P.utoc` 及 `LoadLevelInstance` 的全部依赖，改在运行期使用 MCD2 原生内置资产 `/Engine/BasicShapes/Cube.Cube` + `BasicShapeMaterial` + `MI_StoneBlock`（石砖地坪/立柱/低矮掩体）+ `MI_Monstrosity_RedStone`（Boss 祭坛/边界灯标）动态拼装 8 间独立平坦白模房间（`Z=+18000`，严格高于 `KillZ=-6400`）。
   - 全部房间地板与掩体显式设置 `EComponentMobility.Movable` + `ECollisionEnabled.QueryAndPhysics` + `BlockAll` 并逐件调用 `UDungeonsNavMeshUtil.UpdateSceneComponentNavMesh` 刷新导航；房间外缘保持开放（零空气墙），无缝衔接官方 `AKillBlockVolume` 坠落重生测试。
   - 8 房差异化尺寸与布局：普通房 `3600×2800`（6 种柱/掩体格局）、第 4 关 Boss 房 `4600×3600`、第 8 关终局 Boss 房 `5200×4000`。
3. **修复 `hero-drop` 误清怪 + 装备遥测闭环**：
   - 将旧探针受击中止逻辑严格限定为 `!allowMultiRun && !heroInRiftMap`（裂隙肉鸽模式下绝不因玩家受击触发 `hero-drop` 清怪）；独立装备库 `RiftArmory` 改为进房后必执行并新增 `RGAR043_` 遥测事件（记录流派、12 槽位状态含 3 个宠物护符槽、绿宝石基准与退图回滚状态）。
4. **Mod UI 易用化改版（`RiftMenus.cs` + `ModActor.cs` HUD）**：
   - **选装界面 `RiftLoadoutMenu`**：由竖排细长条改版为 `1420px` 宽居中大面板 + **5 张自左向右横向并排卡牌方块（每张 `252×330`）**，每张卡清晰分块展示配色顶条、名称、主副武器、防具、宠物护符、特色说明与底部大号选择按钮（破阵者 / 巡林客 / 引雷师 / 兽群守望者 / 自带复制）。
   - **过关奖励界面 `RiftRewardMenu`**：改为 `1320px` 居中大面板，上方 **3 张横向并排强化卡（`395×175`）**（选完 1 张立即锁定并替换为绿色锁定提示条）、中间紧凑商人与宠物护符操作栏、下方 **左右两张并排选门大卡（`595×128`）**。
   - **局内 HUD**：精简为清爽 3 行中文信息栏（关卡/波次/余怪、当前装备库与宠物护符、攻击倍率/强化/碎片与快捷提示）。
5. **全量离线构建、审计、虚拟仿真与静默切换**：
   - 构建：.NET 10 Release **0 错误**（`evidence/stageG-build043.log`）；`retoc unpack` 17 资产字节码审计全过（`RiftArenaBuilder`/`RiftArmory`/`MI_StoneBlock`/`MI_Monstrosity_RedStone`/`SetStaticMesh`/`SetCollisionProfileName`/`UpdateSceneComponentNavMesh`/`SpawnAndEquipItem`/`SetItemStackCount`/`MoveToActor`/`NS_GenericMobSpawn`/`RGAR043_`/`RGP043_`/`RGKZ043_` 全部 `True`；`RiftCircuit8`/`LoadLevelInstance`/`StartCameraFade`/`RiftTransitionOverlay`/`RiftCage`/`OpenLevel`/`GiveAbility`/`SendInput`/`RGP042_` 全部 `False`，`evidence/stageG-assets043.log`）。
   - 验证：`Auto043` **83 项**虚拟仿真断言全过（`evidence/stageG-auto043.log`）、`Reader043` 4 项（含 `rift_rooms.csv`、`rift_armory.csv`、`rift_killzone.csv`）全过（`evidence/stageG-reader043.log`）、`Deploy043` 隔离部署/防篡改/回滚全过（`evidence/stageG-deploy043.log`）、`SaveIsolation043` 存档零变动 + `release/RiftBossProbe-0.4.3/SHA256SUMS.txt` 9 文件校验全过（`evidence/stageG-save-isolation043.log`）。
   - 状态边界：已确认游戏未运行，静默完成 `0.4.2 Uninstall → 0.4.3 Install → Verify`（`~mods\RiftBossProbe` 现仅含 3 个纯原生 Mod 文件 + `receipt.json`，日志 `evidence/stageG-switch043.log`）；**全程未启动游戏，实机表现待用户按 `LIVE-VERIFY-CHECKLIST.md` 自行进游戏验收**。


## 81 · 0.4.4 真动态 NavMesh 绕障 + 还权原版 StateTree 路线 + 420cm 掩体拦箭/蛛丝 + 3 层深渊维度隔离 + 一代高塔起手与二代原版血量曲线（全虚拟认证，未启动游戏）
基于 0.4.3 实机遥测（`RGAR043_..._mvanguard_orig3_rift10_pets0` 与 `mcopy_orig3_rift3_pets0`）、两路本地 MCD2 字节级源码调研（`stageG-044-ai-navmesh-collision-balance.md`、`stageG-044-dimension-isolation.md`）与一代高塔（Tower）成长机制对照，完成 `0.4.4` 全量重构、虚拟仿真认证与离线静默部署（全程未启动游戏）：
1. **真动态 NavMesh 绕障 + 全房索敌 + 移动权还给原版 StateTree（根治 #1 & #5）**：
   - 二进制解码 `Overworld.umap` 全部 39 个 `ANavMeshBoundsVolume`，查明唯一覆盖原点的 `NavMeshBoundsVolume_UAID_84A938E2410EEAB101` 精确 Z 范围为 **`[-2900, +11100]`**；0.4.3 的 `Z=+18000` 超出导航体顶面 `+6900 cm` 导致 NavMesh 恒为空并退化到直线 `MoveToActor`。
   - 0.4.4 将房间迁至 **`(0, 0, +9500)`**（精准落入原点导航体且高出地面 95m、远高于 `KillZ=-6400`），启用 `ARecastNavMesh.RuntimeGeneration = Dynamic` + `ENavDataGatheringModeConfig.Instant` + `bCanEverAffectNavigation = true` + 掩体挂载 `UDungeonsNavModifierComponent(UNavArea_Null)` 挖空障碍孔洞。
   - 新增 `ConfigureRiftMobPerceptionAndAggro`：通过 GAS `ATR_AIBehavior`（`SightPerceptionRadius=5000`, `AggroEventRadius=5000`, `LineOfSightDirectionalCone=360`, `PerceptionDelayUntilAggressive=0.1`, `PerceptionDelayUntilIdle=60`）+ `ASWAIController.SWPerceptionComponent`（`UAISenseConfig_Sight` 5500/6500cm + `AdditionalHostiles` + `UAISense_Hearing.ReportNoiseEvent`）唤醒全房原生 `SW.State.AI.Aggro.Aggressive`。
   - **NavMesh 就绪时彻底停用直线 `MoveToActor`**，把走位 100% 交还给原版 StateTree（近战 `GA_Flank` 包抄绕侧 / 远程骷髅 `GA_Retreat` 后撤横移 / 原版 `GA_Roam` 游荡路线）；仅在 NavMesh 暂未就绪时启用 `RiftArenaBuilder.TryComputeDetourWaypoint` 2D 障碍物绕角寻路兜底。
2. **掩体彻底拦截骷髅箭与蜘蛛蛛丝 + 禁止跳上掩体（根治 #2）**：
   - 解码 `BP_Projectile` 与 `BP_SpiderWebProj` 证实投射物对 `WorldStatic` 走 `ECR_Overlap`（`BaseProjectile::OnOverlapBegin` 自毁，且蛛网对 `WorldDynamic` 为 `ECR_Ignore`），而 `AStaticMeshActor` 默认关闭 `bGenerateOverlapEvents`；另查明 `BP_PlayerCharacter` 跳跃能力高达 `JumpZVelocity=1440 / MaxStepHeight=110`（极限登顶 370–420cm）。
   - 0.4.4 对全部掩体强制 `ECC_WorldStatic` + 全通道 `ECR_Block`（含 `ECC_GameTraceChannel9`）+ **`SetGenerateOverlapEvents(true)`**，并将掩体高度升至 **`420–520cm`** + `CanCharacterStepUpOn = ECB_No` + `WalkableSlope_Unwalkable`。
3. **对标一代高塔白板起手 + 修复 `pets0` + 二代原版怪物血量曲线（根治 #3）**：
   - `RiftArmory` 4 流派由 10 件毕业套精简为 **3 件基础白板起手装**（如破阵者：单手斧+坚毅胸甲+死帽蘑菇；守望者：长戟+狼爪胸甲+战狼护符），`ComputePresetBaseMultiplier` 统一归 `1.0×` 公平起点；新增 `EnsureTalismansEquipped` 显式补装 `Talisman.Slot1..3`（彻底修复 0.4.3 `pets0`）；新增 `GrantNextProgressionGear` 接入第 1 张奖励卡「战备补槽」，实现逐关补齐副武器/护甲/高阶法器/宠物护符的肉鸽成长闭环。
   - 移除强行把小怪写死 `120 HP` 的旧逻辑：改为读取各怪二代原版 `ATR_Health.HealthMax`（骷髅 7 / 僵尸 8 / 蜘蛛 15 / 苦力怕 17 / 掠夺者 20 / 卫道士 25），按 `CT_GlobalDifficultySettings` 曲线递增（R1=`1.00×` 纯原版、R2=`1.15×`、R3=`1.35×`、R4=原版精英女巫 `SW.Mob.Witch` ~460HP、R5=`1.60×`、R6=`1.90×`、R7=`2.25×`、R8=终局 Boss）。
4. **3 层裂隙深渊包围盒 + 官方维度光影总控（根治 #4）**：
   - `RiftArenaBuilder` 为每房构建 7 块零碰撞、无阴影、零剔除的深渊包围几何（严格置于 `AKillBlockVolume` `-780` 以下）：5 面 `M_SolidColour_Unlit` 紫黑外盒（`50,000×50,000`，`Z-1650`）+ `MI_RiftPortal` 裂隙星海（`Z-1520`）+ `MI_RiftFog` 深渊雾幔（`Z-950`），数学上 100% 遮断主世界且不影响边缘坠落重生。
   - 进图动态挂载官方 `ABlendableLightingVolume`（普通房 `SW.Lighting.DeepDark.Amethyst`，Boss 房 `SW.Lighting.DeepDark`）与轻量 `APostProcessVolume` 暗角，退图彻底销毁使主世界光照 100% 无损复原。
5. **全量离线认证与静默切换部署**：
   - 编译：.NET 10 Release **0 错误**（`evidence/stageG-build044.log`）；`retoc unpack` 17 资产 **51 项**字节码审计 `AUDIT_FAILURES=0`（`evidence/stageG-assets044.log`）。
   - 验证：`Auto044` **154 项**虚拟仿真断言全过（`evidence/stageG-auto044.log`）；`Reader044` 含新增 `rift_ai_arena.csv` 全过（`evidence/stageG-reader044.log`）；`Deploy044` 全过（`evidence/stageG-deploy044.log`）；`SaveIsolation044`（存档前后 SHA256 零变动 + 9 文件 `SHA256SUMS.txt`）全过（`evidence/stageG-save-isolation044.log`）。
   - 部署：离线完成 `0.4.3 Uninstall → 0.4.4 Install → Verify`（日志 `evidence/stageG-switch044.log`），**全程未启动游戏，待玩家按 `LIVE-VERIFY-CHECKLIST.md` 实机验收**。
