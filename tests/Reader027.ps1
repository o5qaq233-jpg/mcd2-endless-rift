$ErrorActionPreference='Stop'
$dir=Join-Path $PSScriptRoot ('mock027-'+[guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($dir) | Out-Null

$lines=& powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Auto027.ps1') 2>&1
if($LASTEXITCODE -ne 0){$lines | Select-Object -Last 12;throw 'Auto027 failed'}
$lines | Set-Content -LiteralPath (Join-Path $PSScriptRoot '..\evidence\stageG-auto027.log') -Encoding UTF8
$markers=@($lines | ForEach-Object { $_.ToString() } | Where-Object {$_ -like 'MARKER *'} | ForEach-Object {$_.Substring(7)})
$rgp=@($markers | Where-Object {$_ -like 'RGP027_*'})
if($rgp.Count -lt 20){throw "expected many RGP027 markers, got $($rgp.Count)"}
foreach($n in $markers){Set-Content -LiteralPath (Join-Path $dir $n) -Value 'fixture' -Encoding ASCII}
$validBefore=$rgp.Count

foreach($bad in @(
 'RGP027_bogus.png',
 'RGP027_12345678123456781234567812345678_ready_none_100_0_x_x_x_0_x_x_x_0_NA_NA_0_ok_NA_0.png',
 'RGP027_12345678123456781234567812345678_1_unknown_none_100_0_x_x_x_0_x_x_x_0_NA_NA_0_ok_NA_0.png',
 'RGP027_12345678123456781234567812345678_1_ready_none_100_0_x_x_x_3_x_x_x_0_NA_NA_0_ok_NA_0.png',
 'RGP027_12345678123456781234567812345678_1_ready_none_100_0_x_x_x_0_x_x_x_0_NA_NA_0_ok_NA_-1.png'
)){Set-Content -LiteralPath (Join-Path $dir $bad) -Value 'bad' -Encoding ASCII}
Set-Content -LiteralPath (Join-Path $dir 'notes.txt') -Value 'not a marker'

$out=Join-Path $dir 'out'
& (Join-Path $PSScriptRoot '..\release\RiftBossProbe-0.2.7\Read-Rift.ps1') -Folder $dir -OutputDirectory $out -WatchSeconds 0 | Out-Null
$events=@(Import-Csv (Join-Path $out 'events.csv'))
$rounds=@(Import-Csv (Join-Path $out 'summary.csv'))
$sessions=@(Import-Csv (Join-Path $out 'sessions.csv'))
if($events.Count -ne $validBefore){throw "parser accepted $($events.Count), expected $validBefore"}
if(!(Test-Path (Join-Path $out 'analysis.txt')) -or !(Test-Path (Join-Path $out 'analysis.json'))){throw 'missing analysis output'}
'PASS parser accepts only valid RGP027 markers and ignores malformed files'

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
if($avail.Count -ne 4 -or !($avail | Where-Object { $_.Name -eq 'IA_KBM_PrimaryAction' -and $_.KeysMapped -eq '1' -and $_.Total -eq '4' }) -or !($avail | Where-Object { $_.Name -eq 'IA_Test_3' -and $_.Part -eq '1' })){throw 'actions_available.csv missing enumerated action names'}
if(@($avail | Where-Object { $_.Truncated -ne 'False' }).Count -ne 0){throw 'unexpected truncated action name'}
'PASS actions_available.csv lists pre-injection action names with mapped key counts'

$abil=@(Import-Csv (Join-Path $out 'abilities.csv'))
if($abil.Count -ne 2 -or !($abil | Where-Object { $_.Name -eq 'GA_Melee' -and $_.Level -eq '1' -and $_.InputID -eq '1' -and $_.Tag -eq 'Ability?Melee' }) -or !($abil | Where-Object { $_.Name -eq 'GA_Ranged' -and $_.ActiveCount -eq '1' })){throw 'abilities.csv missing granted ability rows'}
'PASS abilities.csv lists granted abilities with level, input id and tag'

$picks=@(Import-Csv (Join-Path $out 'ability_picks.csv'))
if($picks.Count -ne 1 -or $picks[0].Name -ne 'GA_Melee' -or $picks[0].Score -ne '12'){throw 'ability_picks.csv missing scored melee candidate'}
'PASS ability_picks.csv records the read-only melee candidate score'

$acts=@(Import-Csv (Join-Path $out 'ability_activations.csv'))
if($acts.Count -ne 1 -or $acts[0].Name -ne 'GA_Melee' -or $acts[0].Activated -ne 'True'){throw 'ability_activations.csv missing native activation record'}
'PASS ability_activations.csv records native TryActivateAbility result'
