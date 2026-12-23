$ErrorActionPreference='Stop'
$dir=Join-Path $PSScriptRoot ('mock019-'+[guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($dir) | Out-Null

$lines=& powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Auto019.ps1') 2>&1
if($LASTEXITCODE -ne 0){$lines | Select-Object -Last 12;throw 'Auto019 failed'}
$lines | Set-Content -LiteralPath (Join-Path $PSScriptRoot '..\evidence\stageG-auto019.log') -Encoding UTF8
$markers=@($lines | ForEach-Object { $_.ToString() } | Where-Object {$_ -like 'MARKER *'} | ForEach-Object {$_.Substring(7)})
$rgp=@($markers | Where-Object {$_ -like 'RGP019_*'})
if($rgp.Count -lt 20){throw "expected many RGP019 markers, got $($rgp.Count)"}
foreach($n in $markers){Set-Content -LiteralPath (Join-Path $dir $n) -Value 'fixture' -Encoding ASCII}
$validBefore=$rgp.Count

foreach($bad in @(
 'RGP019_bogus.png',
 'RGP019_12345678123456781234567812345678_ready_none_100_0_x_x_x_0_x_x_x_0_NA_NA_0_ok_NA_0.png',
 'RGP019_12345678123456781234567812345678_1_unknown_none_100_0_x_x_x_0_x_x_x_0_NA_NA_0_ok_NA_0.png',
 'RGP019_12345678123456781234567812345678_1_ready_none_100_0_x_x_x_3_x_x_x_0_NA_NA_0_ok_NA_0.png',
 'RGP019_12345678123456781234567812345678_1_ready_none_100_0_x_x_x_0_x_x_x_0_NA_NA_0_ok_NA_-1.png'
)){Set-Content -LiteralPath (Join-Path $dir $bad) -Value 'bad' -Encoding ASCII}
Set-Content -LiteralPath (Join-Path $dir 'notes.txt') -Value 'not a marker'

$out=Join-Path $dir 'out'
& (Join-Path $PSScriptRoot '..\release\RiftBossProbe-0.1.9\Read-Rift.ps1') -Folder $dir -OutputDirectory $out -WatchSeconds 0 | Out-Null
$events=@(Import-Csv (Join-Path $out 'events.csv'))
$rounds=@(Import-Csv (Join-Path $out 'summary.csv'))
$sessions=@(Import-Csv (Join-Path $out 'sessions.csv'))
if($events.Count -ne $validBefore){throw "parser accepted $($events.Count), expected $validBefore"}
if(!(Test-Path (Join-Path $out 'analysis.txt')) -or !(Test-Path (Join-Path $out 'analysis.json'))){throw 'missing analysis output'}
'PASS parser accepts only valid RGP019 markers and ignores malformed files'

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
