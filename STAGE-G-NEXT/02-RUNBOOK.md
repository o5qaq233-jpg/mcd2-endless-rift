# 后台操作与判读手册

## 先只读，以下以本机 PowerShell 7 为准

务必从当前真实工作区运行，解压目录里的 results 只是历史副本。若工作区不同，先改路径。别在交接包内重跑写输出的测试，避免破坏快照哈希。

~~~powershell
Set-Location -LiteralPath 'C:\Users\juro0\Documents\ChatGPT\无限裂隙'
$game='C:\Game\Minecraft underground 2\dixiacheng2\Minecraft Dungeons II v1.2.2.0'
$mods=Join-Path $game 'Dungeons\Content\Paks\~mods'
$root='C:\AI\storyai-3d-director-desk-main\storyai-3d-director-desk-main'
$boss='.\release\RiftBossProbe-0.1.8'
$door='.\release\RiftDoorProbe-0.1.0'
$logs=Join-Path $env:LOCALAPPDATA 'Dungeons2\Saved\Logs'
Get-Process *Dungeons* -ErrorAction SilentlyContinue | Format-List Id,StartTime,Path
Get-ChildItem -LiteralPath $mods -Name
& "$boss\Install.ps1" -Action Verify
& "$door\Install.ps1" -Action Verify
Get-ChildItem -LiteralPath $logs -File | Where-Object Name -Match '^(RGP018_|RGFX018_|RGA018_|RGD010_|RG018_single_used)' | Sort-Object LastWriteTime | Select-Object Name,LastWriteTime
Get-Content .\evidence\stageG-watch018.* -Tail 10
~~~

如目录受限，只为游戏专用日志读权限申请最窄授权。不要误以为无权限等同无记录。为避免与现有监听并发写同一 CSV，单次读取输出到独立目录：

~~~powershell
$out=Join-Path $PWD ('evidence\check018-'+(Get-Date -Format 'yyyyMMdd-HHmmss'))
& "$boss\Read-Rift.ps1" -Folder $logs -OutputDirectory "$out\boss" -WatchSeconds 0
& "$door\Read-Doors.ps1" -Folder $logs -OutDir "$out\doors"
Get-ChildItem $out -File -Recurse -ErrorAction SilentlyContinue
~~~

有现成监听就不要重复启动。若以后一轮需要无人值守采集，可在受控隐藏进程运行同一 Read-Rift.ps1，设置 WatchSeconds 7200。脚本不自动启动游戏、按键或自动修复。历史 CSV 可能有多个 session，按 LastModifiedUtc 及 Session 聚合，别只看最后一行。

## 如何判断 0.1.8

- 引擎写入的 PNG 是空白 2×2 标记，**数据在文件名**。不能把它当截图。HTTP 插件在 1.2.2.0 缺失，SDK Log.Write 会调用存档槽。SDK 自带 Trail 仍可能写独立诊断槽。普通输出没有战斗读数。
- 预检稳定后先写 ready，然后 PrepareAction 检查控制器、ASC、MeleeDamageMultiplier 在 (0,1.05]、动作和子系统。RG018_single_used.png 写成功才请求生成。ready 单独存在不能证明已生成。action-guard 的多个原因目前合并，优先拆分输出。该单次标记会跨重启保留，**不要为了重跑盲删**。如需再试用新的明确实验编号和独立标记，保留旧结果。
- 本机动作路径 /Game/Spicewood/Core/Platform/Input/EnhancedInput/Actions/IA_Gamepad_MeleeAttack.IA_Gamepad_MeleeAttack。使用 AngelscriptEnhancedInput 静态转接器，具体子系统上直接调用会 CS1061。一次布尔请求可能被映射、输入设备或时机过滤。没有桌面输入。此行为不能替代原任务要求的真实左键交叉验证。
- 发出条件包括生成后 0.25–1 秒、同英雄、当前可选中且敌对、Boss 至少两帧有效且 HP≥950 和未先下降、Hero HP≥75、距离≤250 cm、前向投影≥30 cm、高差≤110 cm。0.1.8 生成位置正前方 165 cm，区别于旧版约 320 cm。最多一轮。首次英雄受伤、坏读数或超时会结束。连续观测到两次低于挥击前血量才触发 boss-drop，这两帧不代表两次命中。
- RGA018 的 not-sent、sent、lower 分别表示未请求、已请求、至少一帧低于基线。LowerFrames 与 BossFirst/Min/Last、end、invalid、halt/done 一起看。sent 不证明命中，lower 不证明因果，COMPLETED 不证明击杀。无 actions.csv 时不能当成 not-sent。
- 0.1.7/8 引入 RGFX，pre、end、drop 分别记录请求前、清理后、隔离掉血停机时的英雄效果类。至多 12 项，每文件 2 项。Complete=False、缺行、截断均不能当“无效果”。只比较有效同一轮，扣除已有基线。不得仅凭效果名批量驱散。0.1.7 仅模拟验证，0.1.8 内含其逻辑。
- RGD010 在稳定进图约 2 秒后记录已加载门，最多 24 个。读取活动任务数量、玩家坐标、门坐标、目标 Level、Cluster、Active/Locked/WeeklyLocked。不是全图扫描。Candidate 是调查候选，未证明能交互。不要写锁状态、Quest、Checkpoint 或直接 OpenLevel。
- 旧 0.1.6 非击杀三轮的配置和 0.1.8 不同，不要拿新版本只跑一轮判回归。0.1.8 动作与效果脚本联测用的 1000→970 是**合成数据**，见 evidence/stageG-auto018-1.log，不是实机。

## 存档和恢复边界

实际根目录为 %PUBLIC%\Documents\MicrosoftStore\RUNE\Minecraft Dungeons II [6B9DE498]。方括号路径用 -LiteralPath。内含两个离线角色和其他敏感记录；不要外传。工作区 stageG017/private/pre016、post016 和恢复副本只留本机，压缩包不含真实存档。切勿整体覆盖含账号、授权、其他角色的目录。

~~~powershell
# 确认游戏完全退出后进行。不要覆盖已有快照
& .\stageG017\Snapshot.ps1 -Name post018 -Rehearse
& .\stageG018\Compare.ps1 -Before post016 -After post018 | Tee-Object .\evidence\stageG-compare018.log
~~~

Snapshot 会在工作区本机创建新副本，哈希检查并独立恢复演练。Compare 只比较角色 JSON，不覆盖游戏，需支持 ConvertFrom-Json -DateKind String 的 PowerShell。全局槽需另做哈希对照。角色 1 级与 10 级皆为离线，IsStandalone 不能识别测试档。**只用 1 级测试英雄**。若角色不明不要进关。无敌、强化获准仅用于试验，永久属性、背包、存档写入不在授权内。实际恢复必须把受影响范围、备份、新增文件、云同步和授权弄清楚，不要拿副本哈希演练当真实游戏读档已通过。

## 技术经验及下一轮

1. 属性先用 USWCoreGASUtil.TryGetAttributeSlow，再 GetGameplayAttributeValue(out found)。缺失、无效、合法零值分开，不能把 -1 判死。IsTargetable/IsHostileTowards 独立于 HP。每次生成一张 ticket，Instigator=null，OnPostConstruct 做 DeprecatedActorSetup，OnPostSpawn 就绪。只清理已确认归属目标，先 teardown 后 IsValid 再销毁。不要遍历全图删除。
2. G4 建议在请求前、目标仍有效时、清理后和隔离结束时做新增角色快照。以 GetOwner、GetInstigator 及生成时序交叉核实。位置和敌对只能作旁证，未知归属只记录。持续掉血优先区分残余效果、独立召唤物、延迟投射物、原生怪。不要为了过三轮而延长、取消保护或给英雄加无敌掩盖现象。
3. 临时强化可参考本机 takeover/probes/EndlessRiftStageF/ModActor.cs 约 1300–1420 行。空 UGameplayEffect 独立类、HasDuration、ScalableFloat、Additive、MakeSpecHandle → SetDuration → BP_ApplyGameplayEffectSpecToSelf。记录前后倍率、持有 handle、清理后复读；只移除本模组自己的效果。先跑不生成的施加/撤销实验。MultiplyAdditive 与护甲/抗性未经当前验证。不能把伤害脚本、改内存、清场销毁算作玩家击杀。
4. S 通过才做真实击杀，证据链要求真实攻击、Boss HP 下降到 0 或死亡信号、Actor 失效及原生血条同步、奖励和任务/货币/装备前后对照、无残留，连续至少 3 轮，目标 10。通过前不改 StageF，过后另发 StageG 试验版。保留旧包 SHA，不猜 SW.Mob.Boss.*，不重扫 15GB，不重复 MCD1 Tower 全网搜索。
5. UE 地图工程在 release/EmberSluice-0.1.0/Whitebox。UE5.6.1 对独立工程执行 ResavePackages -BuildNavigationData 后重载才能验证路径；仅调用 RebuildNavigation 在此项目中没有生成可用 Recast。Windows Cook /Game/Mods/RiftLab/Maps/EmberSluice 使用 -unversioned，staging 下为 Dungeons/Content/Mods/RiftLab/Maps，retoc to-zen --version UE5_6 再 unpack。现有 IoStore 是资源试验，不具备安全旅行入口。下一步验证可控的挂载与返回，再测原生 Zombie，不直接复制六个房间。C 同图 Arena 只是降级。

## 构建和回滚

~~~powershell
$work="$HOME\Documents\Codex\2026-12-19\new-chat-2\work"
$env:DOTNET_ROOT="$work\dotnet10"
$env:DOTNET_ROOT_X64=$env:DOTNET_ROOT
$env:PATH="$env:DOTNET_ROOT;$env:PATH"
$env:NUGET_PACKAGES="$HOME\.nuget\packages"
& "$env:DOTNET_ROOT\dotnet.exe" build .\probes\RiftBossProbe-0.1.8\RiftBossProbe.csproj -c Release "-p:RestoreSources=$work\neorune"
powershell.exe -NoProfile -File .\tests\Auto018.ps1
~~~

使用 .NET 10.0.405 和 NeoRuneExtended.Sdk 1.2.0。旧测试使用 Windows PowerShell 的 Add-Type。独立构建到新版本目录。不要单独替换 payload 而沿用旧安装脚本内的 SHA。原始 SDK dump 在 takeover/research/NeoRuneExtended/bindings/api/1.2.2.0.json.gz。NativeBP 位于上述 work 下，UE 在用户目录 Epic Games/UE_5.6。工作区旧报告名带版本，别覆盖原件。

以下仅在明确需要恢复 StageF、游戏无进程、部署版本与快照一致时按行执行。任何一步失败就停止排查，尤其不要强删未知文件。

~~~powershell
$ErrorActionPreference='Stop'
if(Get-Process *Dungeons* -ErrorAction SilentlyContinue){throw 'Game running'}
& "$boss\Install.ps1" -Action Verify
& "$door\Install.ps1" -Action Verify
& "$door\Install.ps1" -Action Uninstall
& "$boss\Install.ps1" -Action Uninstall
$f="$root\takeover\release\EndlessRiftStageF-0.7.0\Install.ps1"
& $f -Action Install
& $f -Action Verify
& "$root\takeover\release\ER-P0-02-UE-StageA\Install.ps1" -Action Verify
~~~

这只恢复模组，不恢复角色。保留 BlueprintLoader 和 Stage-A。若版本不同，使用现场实际版本对应的安装器。未授权不要改静音守护、系统音量或系统设置。
