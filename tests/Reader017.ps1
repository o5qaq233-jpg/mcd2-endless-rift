$ErrorActionPreference='Stop'
$dir=Join-Path $PSScriptRoot ('mock017-'+[guid]::NewGuid().ToString('N'))

[IO.Directory]::CreateDirectory($dir) | Out-Null

$lines=& powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Auto017.ps1') 2>&1
if($LASTEXITCODE -ne 0){$lines | Select-Object -Last 12;throw 'Auto017 failed'}
$lines | Set-Content -LiteralPath (Join-Path $PSScriptRoot '..\evidence\stageG-auto017.log') -Encoding UTF8
$markers=@($lines | ForEach-Object { $_.ToString() } | Where-Object {$_ -like 'MARKER *'} | ForEach-Object {$_.Substring(7)})
if($markers.Count -lt 20){throw "expected many marker fixtures, got $($markers.Count)"}
foreach($n in $markers){Set-Content -LiteralPath (Join-Path $dir $n) -Value 'fixture' -Encoding ASCII}
$validBefore=@($markers | Where-Object {$_ -like "RGP017_*"}).Count

function New-Marker([string]$sid,[int]$round,[string]$phase,[string]$reason,[int]$issued=0){
 $name='RGP017_'+$sid+'_'+$round+'_'+$phase+'_'+$reason+'_100_2_1000_1000_1000_2_100_100_100_2_YES_YES_'+$issued+'_ok_ok_500_0_x_x_x_x_x_0.png'
 Set-Content -LiteralPath (Join-Path $dir $name) -Value 'fixture' -Encoding ASCII
}
$id=('a'*32); $sid="a1a1a1a1a1a1a1a1a1a1a1a1a1a1a1a1"
New-Marker $sid 1 'ready' 'none'
New-Marker $sid 1 'end' 'timeout' 1
New-Marker $sid 1 'valid' 'timeout' 1
New-Marker $sid 2 'ready' 'none'
$validBefore+=4
$sid2="b2b2b2b2b2b2b2b2b2b2b2b2b2b2b2b2"
New-Marker $sid2 1 'ready' 'none'
New-Marker $sid2 1 'end' 'timeout' 1
New-Marker $sid2 2 'ready' 'none'
$validBefore+=3
foreach($bad in @(
 'RGP017_bogus.png',
 'RGP017_12345678123456781234567812345678_ready_none_100_0_x_x_x_0_x_x_x_0_NA_NA_0_ok_NA_0.png',
 'RGP017_12345678123456781234567812345678_1_unknown_none_100_0_x_x_x_0_x_x_x_0_NA_NA_0_ok_NA_0.png',
 'RGP017_12345678123456781234567812345678_1_ready_none_100_0_x_x_x_3_x_x_x_0_NA_NA_0_ok_NA_0.png',
 'RGP017_12345678123456781234567812345678_1_ready_none_100_0_x_x_x_0_x_x_x_0_NA_NA_0_ok_NA_-1.png'
)){Set-Content -LiteralPath (Join-Path $dir $bad) -Value 'bad' -Encoding ASCII}
Set-Content -LiteralPath (Join-Path $dir 'notes.txt') -Value 'not a marker'

$out=Join-Path $dir 'out'
& (Join-Path $PSScriptRoot '..\release\RiftBossProbe-0.1.7\Read-Rift.ps1') -Folder $dir -OutputDirectory $out -WatchSeconds 0 | Out-Null
$events=@(Import-Csv (Join-Path $out 'events.csv'))
$rounds=@(Import-Csv (Join-Path $out 'summary.csv'))
$sessions=@(Import-Csv (Join-Path $out 'sessions.csv'))
if($events.Count -ne $validBefore){throw "parser accepted $($events.Count), expected $validBefore"}
if(!(Test-Path (Join-Path $out 'analysis.txt')) -or !(Test-Path (Join-Path $out 'analysis.json'))){throw 'missing analysis output'}
$json=Get-Content -LiteralPath (Join-Path $out 'analysis.json') -Raw -Encoding UTF8 | ConvertFrom-Json
if(@($json).Count -ne $sessions.Count){throw 'json/session count mismatch'}

$complete=@($rounds | Where-Object Session -eq (@($markers | Where-Object {$_ -like "RGP017_*"})[2]).Split('_')[1] | Where-Object Round -eq 3)[0]
if(!$complete -or $complete.Verdict -ne 'CLEAN-AUDIT' -or $complete.Audit -ne 'invalid' -or $complete.NextRoundStarted -ne 'False'){throw 'completed round analysis mismatch'}
$completedSession=@($sessions | Where-Object Verdict -eq 'COMPLETED')
if(!$completedSession){throw 'no COMPLETED session'}
if(@($completedSession | Where-Object RoundsCleanAudit -eq '3').Count -lt 1){throw 'completed session did not require three clean audits'}

$halted=@($sessions | Where-Object Reason -eq 'post-audit-drop' | Where-Object RoundsStarted -eq 2)
if(!$halted -or $halted.Verdict -ne 'HALTED' -or $halted.RoundsStarted -ne '2' -or $halted.RoundsCleanAudit -ne '2'){throw 'post-audit-drop session mismatch'}
$valid=@($sessions | Where-Object Reason -eq 'cleanup-still-valid')
if(!$valid -or $valid.Verdict -ne 'UNSAFE' -or $valid.ValidAudit -ne '1'){throw 'valid-audit safety verdict mismatch'}
$unsafe=@($sessions | Where-Object Session -eq $sid)
if(!$unsafe -or $unsafe.Verdict -ne 'UNSAFE' -or $unsafe.GateViolations -ne '1' -or $unsafe.ValidAudit -ne '1'){throw 'gate violation detection mismatch'}
$missing=@($sessions | Where-Object Session -eq $sid2)
if(!$missing -or $missing.Verdict -ne 'UNSAFE' -or $missing.GateViolations -ne '1' -or $missing.MissingAudit -ne '1'){throw 'missing-audit next-round detection mismatch'}
$blocked=@($sessions | Where-Object Verdict -eq 'BLOCKED')
if(!$blocked){throw 'missing BLOCKED spawn-timeout session'}
$review=@($sessions | Where-Object Verdict -eq 'NEEDS-REVIEW')
if(!$review){throw 'missing NEEDS-REVIEW session'}

$report=Get-Content -LiteralPath (Join-Path $out 'analysis.txt') -Raw -Encoding UTF8
if($report -notmatch 'COMPLETED' -or $report -notmatch 'UNSAFE'){throw 'text report omits verdicts'}
'PASS parser accepts only valid RGP017 markers and ignores malformed files'
'PASS multi-round completion, quarantine halt, valid-audit, missing-audit, gate-violation, blocked and review verdicts'

if(!($events | Where-Object { $_.Phase -eq 'halt' -and $_.DropMs -eq '250' -and $_.DropTo -eq '95' -and $_.PostLast -eq '100' })){throw 'transient drop record missing'}
if(!($events | Where-Object { $_.Phase -eq 'halt' -and $_.Gap -eq '1' })){throw 'sample gap missing'}
'PASS transient dose, recovery and missing sample retained'

$effects=Import-Csv "$out/effects.csv"
if(!($effects | Where-Object { $_.Phase -eq 'drop' -and $_.PersistentAtDrop -eq 'overlap GE_Dot' -and $_.ComparableAtDrop -eq 'True' })){throw 'missing overlap'}
'PASS effect present at cleanup and subsequent drop, absent before spawn'
if(!($effects | Where-Object {$_.Round -eq '2' -and $_.Phase -eq 'drop' -and $_.Classes -eq 'classes GE_Dot' -and $_.PersistentAtDrop -eq 'overlap '})){throw 'baseline counted as new'}
'PASS effect already at baseline excluded'
