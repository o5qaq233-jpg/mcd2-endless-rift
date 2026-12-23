$ErrorActionPreference='Stop'
$dir=Join-Path $PSScriptRoot ('mock035-'+[guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($dir) | Out-Null

$lines=& powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Auto035.ps1') 2>&1
if($LASTEXITCODE -ne 0){$lines | Select-Object -Last 12;throw 'Auto035 failed'}
$lines | Set-Content -LiteralPath (Join-Path $PSScriptRoot '..\evidence\stageG-auto035.log') -Encoding UTF8
$markers=@($lines | ForEach-Object { $_.ToString() } | Where-Object {$_ -like 'MARKER *'} | ForEach-Object {$_.Substring(7)})
$rgp=@($markers | Where-Object {$_ -like 'RGP035_*'})
if($rgp.Count -lt 20){throw "expected many RGP035 markers, got $($rgp.Count)"}
foreach($n in $markers){Set-Content -LiteralPath (Join-Path $dir $n) -Value 'fixture' -Encoding ASCII}
$validBefore=$rgp.Count

foreach($bad in @(
 'RGP035_bogus.png',
 'RGP035_12345678123456781234567812345678_ready_none_100_0_x_x_x_0_x_x_x_0_NA_NA_0_ok_NA_0.png',
 'RGP035_12345678123456781234567812345678_1_unknown_none_100_0_x_x_x_0_x_x_x_0_NA_NA_0_ok_NA_0.png',
 'RGP035_12345678123456781234567812345678_1_ready_none_100_0_x_x_x_3_x_x_x_0_NA_NA_0_ok_NA_0.png',
 'RGP035_12345678123456781234567812345678_1_ready_none_100_0_x_x_x_0_x_x_x_0_NA_NA_0_ok_NA_-1.png'
)){Set-Content -LiteralPath (Join-Path $dir $bad) -Value 'bad' -Encoding ASCII}
Set-Content -LiteralPath (Join-Path $dir 'notes.txt') -Value 'not a marker'

$out=Join-Path $dir 'out'
& (Join-Path $PSScriptRoot '..\release\RiftBossProbe-0.3.5\Read-Rift.ps1') -Folder $dir -OutputDirectory $out -WatchSeconds 0 | Out-Null
$events=@(Import-Csv (Join-Path $out 'events.csv'))
$rounds=@(Import-Csv (Join-Path $out 'summary.csv'))
$sessions=@(Import-Csv (Join-Path $out 'sessions.csv'))
if($events.Count -ne $validBefore){throw "parser accepted $($events.Count), expected $validBefore"}
if(!(Test-Path (Join-Path $out 'analysis.txt')) -or !(Test-Path (Join-Path $out 'analysis.json'))){throw 'missing analysis output'}
'PASS parser accepts only valid RGP035 markers and ignores malformed files'

$okSid=(@($rgp | Where-Object {$_ -like '*_done_rounds-complete_*'})[0]).Split('_')[1]
$completed=@($sessions | Where-Object Session -eq $okSid)
if($completed.Count -ne 1 -or $completed.Verdict -ne 'COMPLETED' -or $completed.RoundsCleanAudit -ne '1' -or $completed.ValidAudit -ne '0'){throw 'boss-drop session not COMPLETED'}
'PASS synthetic boss-drop session reads COMPLETED with one clean audit'

$blocked=@($sessions | Where-Object { $_.Verdict -eq 'BLOCKED' -and $_.Reason -like 'guard-*' })
$reasons=@($blocked | ForEach-Object { $_.Reason } | Sort-Object -Unique)
foreach($want in @('guard-attr-range','guard-attr-missing','guard-attr-notfound','guard-no-input','guard-no-action','guard-marker-used','guard-marker-write')){
 if($want -notin $reasons){throw "missing blocked reason $want"}
}
if(@($blocked | Where-Object { $_.RoundsEnded -ne 0 -or $_.RoundsCleanAudit -ne 0 }).Count -ne 0){throw 'guard-blocked session must end without cleanup audit'}
'PASS each split guard reason surfaces as its own BLOCKED outcome'

$actions=@(Import-Csv (Join-Path $out 'actions.csv'))
if(!($actions | Where-Object { $_.Result -eq 'lower' -and $_.Before -eq '1000' -and $_.Min -eq '970' -and $_.LowerFrames -eq '2' })){throw 'lower action record missing'}
if(!($actions | Where-Object { $_.Result -eq 'not-sent' })){throw 'not-sent action record missing'}
'PASS actions.csv keeps lower/not-sent rows'

$effects=@(Import-Csv (Join-Path $out 'effects.csv'))
if(!($effects | Where-Object { $_.Phase -eq 'end' -and $_.NewClasses -eq 'new GE_Dot' })){throw 'effect delta record missing'}
'PASS effects.csv records new class at cleanup'

$input=@(Import-Csv (Join-Path $out 'input.csv'))
if(!($input | Where-Object { $_.MappedKeys -eq '1' -and $_.Contexts -eq '1' -and $_.HasMeleeInstance -eq '1' -and $_.TrigMask -eq '0' -and $_.ValAny -eq '0' -and $_.InjAny -eq '0' })){throw 'input diagnostics row missing'}
if(@($input | Where-Object { $_.MappedKeys -eq 'x' -and $_.TrigMask -eq '0' }).Count -lt 1){throw 'non-sent round should keep unknown diag values'}
if(!($input | Where-Object { $_.AnimAny -eq '1' -and $_.HeroYaw0 -eq '30' -and $_.CtrlYaw0 -eq '45' -and $_.YawDelta -eq '0' })){throw 'anim/yaw diagnostics row missing'}
if(!($input | Where-Object { $_.PcValAny -eq '1' -and $_.HeroEic -eq '1' -and $_.PcEic -eq '1' -and $_.HeroInput -eq '1' -and $_.PcInput -eq '1' -and $_.ActType -eq '0' -and $_.Mappings -eq '1' -and $_.CtxData -eq '0' })){throw 'binding-chain diagnostics row missing'}
'PASS input.csv reads mapped keys, trigger mask, bound value, animAny, yaw and binding-chain fields'

$avail=@(Import-Csv (Join-Path $out 'actions_available.csv'))
if($avail.Count -lt 4 -or !($avail | Where-Object { $_.Name -eq 'IA_KBM_PrimaryAction' -and $_.KeysMapped -eq '1' -and $_.Total -eq '4' }) -or !($avail | Where-Object { $_.Name -eq 'IA_Test_3' -and $_.Part -eq '1' })){throw 'actions_available.csv missing enumerated action names'}
if(@($avail | Where-Object { $_.Truncated -ne 'False' }).Count -ne 0){throw 'unexpected truncated action name'}
'PASS actions_available.csv lists pre-injection action names with mapped key counts'

$abil=@(Import-Csv (Join-Path $out 'abilities.csv'))
if($abil.Count -lt 2 -or !($abil | Where-Object { $_.Name -eq 'GA_Melee' -and $_.Level -eq '1' -and $_.InputID -eq '1' -and $_.Tag -eq 'Ability?Melee' }) -or !($abil | Where-Object { $_.Name -eq 'GA_Ranged' -and $_.ActiveCount -eq '1' })){throw 'abilities.csv missing granted ability rows'}
'PASS abilities.csv lists granted abilities with level, input id and tag'

$picks=@(Import-Csv (Join-Path $out 'ability_picks.csv'))
if($picks.Count -lt 1 -or !($picks | Where-Object { $_.Name -eq 'GA_Melee' -and $_.Score -eq '12' })){throw 'ability_picks.csv missing scored melee candidate'}
'PASS ability_picks.csv records the read-only melee candidate score'

$acts=@(Import-Csv (Join-Path $out 'ability_activations.csv'))
if($acts.Count -lt 1 -or !($acts | Where-Object { $_.Name -eq 'GA_Melee' -and $_.Activated -eq 'True' })){throw 'ability_activations.csv missing native activation record'}
'PASS ability_activations.csv records native TryActivateAbility result'

$deaths=@(Import-Csv (Join-Path $out 'boss_deaths.csv'))
if(!($deaths | Where-Object { $_.KillConfirmed -eq 'True' -and $_.Source -eq 'hp-zero' -and $_.BossLast -eq '0' })){throw 'boss_deaths.csv missing hp-zero kill proof'}
if(!($deaths | Where-Object { $_.KillConfirmed -eq 'False' -and $_.Source -eq 'none' })){throw 'boss_deaths.csv missing non-kill teardown record'}
'PASS boss_deaths.csv separates real hp-zero kill from non-kill teardown'

if(!($actions | Where-Object { $_.Result -eq 'activated-no-hit' })){throw 'actions.csv missing activated-no-hit row'}
if(!($actions | Where-Object { $_.Result -eq 'killed' })){throw 'actions.csv missing killed row'}
'PASS actions.csv records activated-no-hit and killed outcomes'

$sa=@(Import-Csv (Join-Path $out 'summon_audits.csv'))
if(!($sa | Where-Object { $_.Owned -eq '2' -and $_.Cleaned -eq '2' -and $_.UnownedSkipped -eq '1' -and $_.AuditAlive -eq '0' })){throw 'summon_audits.csv missing clean provenance audit'}
if(!($sa | Where-Object { $_.Owned -eq '1' -and $_.AuditAlive -eq '1' })){throw 'summon_audits.csv missing sticky summon audit failure'}
'PASS summon_audits.csv records owned cleanup, unowned skip, and +1s audit'

$rr=@(Import-Csv (Join-Path $out 'rift_rooms.csv'))
$r3=@($rr | Where-Object { $_.Run -eq '3' -and $_.Cleared -eq 'True' })
if($r3.Count -ne 8){throw "expected 8 cleared rooms on run 3, got $($r3.Count)"}
if(@($r3 | Where-Object Kind -eq 'normal').Count -ne 6 -or @($r3 | Where-Object Kind -eq 'boss').Count -ne 2){throw 'run 3 missing 6 normal + 2 boss split'}
if(!($r3 | Where-Object { $_.Room -eq '8' -and $_.NormalKills -eq '6' -and $_.BossKills -eq '2' -and $_.VirtualScore -eq '1600' })){throw 'run 3 final boss room summary mismatch'}
'PASS rift_rooms.csv confirms 6 normal + 2 boss progression across 3 runs'

$rm=@(Import-Csv (Join-Path $out 'rift_map.csv'))
if(!($rm | Where-Object { $_.MapSource -eq 'real' -and $_.MapLoaded -eq 'True' -and $_.Teleported -eq 'True' })){throw 'rift_map.csv missing real Procedural tile load+teleport record'}
if(!($rm | Where-Object { $_.MapSource -eq 'whitebox' -and $_.MapLoaded -eq 'True' -and $_.Teleported -eq 'True' })){throw 'rift_map.csv missing whitebox fallback record'}
if(!($rm | Where-Object { $_.MapSource -eq 'overworld' -and $_.MapLoaded -eq 'False' })){throw 'rift_map.csv missing overworld fallback record'}
'PASS rift_map.csv records real Procedural tile, whitebox fallback, and overworld fallback'

$rl=@(Import-Csv (Join-Path $out 'rift_ledger.csv'))
if(!($rl | Where-Object { $_.Mode -eq 'expedition' -and $_.Preset -eq 'none' })){throw 'rift_ledger.csv missing DirectEnterRift expedition/none row'}
if(!($rl | Where-Object { $_.SealedGroups -eq '1' -and [int]$_.Sigils -ge 15 })){throw 'rift_ledger.csv missing sealed boss payout row'}
'PASS rift_ledger.csv records DirectEnterRift, totem, shards, and sealed boss sigils'

$rd=@(Import-Csv (Join-Path $out 'rift_doors.csv'))
if(!($rd | Where-Object { $_.Room -eq '3' -and $_.RightBiome -eq 'below' })){throw 'rift_doors.csv missing room 3 below guarantee'}
if(!($rd | Where-Object { $_.Room -eq '6' -and $_.LeftBiome -eq 'sift' -and $_.RightBiome -eq 'edge' })){throw 'rift_doors.csv missing room 6 sift+edge pairing'}
'PASS rift_doors.csv verifies below/sift guarantees and dual-door biome split'

$rx=@(Import-Csv (Join-Path $out 'rift_exchanges.csv'))
if($rx.Count -lt 1 -or !($rx | Where-Object { $_.Slot -eq 'melee' -and $_.RemainingSigils -eq '0' -and $_.Count -eq '1' })){throw 'rift_exchanges.csv missing 60-sigil exchange record'}
'PASS rift_exchanges.csv records simulated 60-sigil targeted exchange'

$rc=@(Import-Csv (Join-Path $out 'rift_cards.csv'))
if(!($rc | Where-Object { $_.OfferKind -eq 'normal' -and $_.Pick -eq '1' -and $_.CardId -eq 'GearSwap' })){throw 'rift_cards.csv missing normal card pick'}
if(!($rc | Where-Object { $_.OfferKind -eq 'normal' -and $_.Pick -eq '0' -and $_.CardId -eq 'skip' })){throw 'rift_cards.csv missing skip record'}
if(!($rc | Where-Object { $_.OfferKind -eq 'boss' -and $_.CardId -eq 'ChainSparkB' -and $_.Rerolled -eq 'True' })){throw 'rift_cards.csv missing rerolled boss card record'}
'PASS rift_cards.csv records normal pick, skip, and rerolled boss mechanism card'

$re=@(Import-Csv (Join-Path $out 'rift_endless.csv'))
if(!($re | Where-Object { $_.Sector -eq '2' -and $_.Room -eq '10' -and $_.HpScalePct -eq '110' -and $_.DmgScalePct -eq '104' -and $_.Endless -eq 'True' })){throw 'rift_endless.csv missing Sector 2 scaling row'}
'PASS rift_endless.csv verifies Endless Sector 2 progression and HP=110% DMG=104% scaling'
