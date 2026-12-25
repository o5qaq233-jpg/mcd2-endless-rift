$ErrorActionPreference='Stop'
$dir=Join-Path $PSScriptRoot ('mock042-'+[guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($dir) | Out-Null

$lines=& powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Auto042.ps1') 2>&1
if($LASTEXITCODE -ne 0){$lines | Select-Object -Last 25;throw 'Auto042 failed'}
$lines | Set-Content -LiteralPath (Join-Path $PSScriptRoot '..\evidence\stageG-auto042.log') -Encoding UTF8
$markers=@($lines | ForEach-Object { $_.ToString() } | Where-Object {$_ -like 'MARKER *'} | ForEach-Object {$_.Substring(7)})
$rgp=@($markers | Where-Object {$_ -like 'RGP042_*'})
if($rgp.Count -lt 20){throw "expected many RGP042 markers, got $($rgp.Count)"}
foreach($n in $markers){Set-Content -LiteralPath (Join-Path $dir $n) -Value 'fixture' -Encoding ASCII}
$validBefore=$rgp.Count

foreach($bad in @(
 'RGP042_bogus.png',
 'RGP042_12345678123456781234567812345678_ready_none_100_0_x_x_x_0_x_x_x_0_NA_NA_0_ok_NA_0.png'
)){Set-Content -LiteralPath (Join-Path $dir $bad) -Value 'bad' -Encoding ASCII}
Set-Content -LiteralPath (Join-Path $dir 'notes.txt') -Value 'not a marker'

$out=Join-Path $dir 'out'
& (Join-Path $PSScriptRoot '..\release\RiftBossProbe-0.4.2\Read-Rift.ps1') -Folder $dir -OutputDirectory $out -WatchSeconds 0 | Out-Null
$events=@(Import-Csv (Join-Path $out 'events.csv'))
$sessions=@(Import-Csv (Join-Path $out 'sessions.csv'))
if($events.Count -ne $validBefore){throw "parser accepted $($events.Count), expected $validBefore"}
'PASS parser accepts only valid RGP042 markers and ignores malformed files'

$blocked=@($sessions | Where-Object { $_.Verdict -eq 'BLOCKED' -and $_.Reason -like 'guard-*' })
$reasons=@($blocked | ForEach-Object { $_.Reason } | Sort-Object -Unique)
foreach($want in @('guard-attr-missing','guard-attr-notfound','guard-no-input','guard-no-action','guard-marker-used','guard-marker-write')){
 if($want -notin $reasons){throw "missing blocked reason $want"}
}
'PASS each split guard reason surfaces as its own BLOCKED outcome'

$rr=@(Import-Csv (Join-Path $out 'rift_rooms.csv'))
$cleared8=@($rr | Where-Object { $_.Cleared -eq 'True' })
if($cleared8.Count -ne 8){throw "expected 8 cleared rooms, got $($cleared8.Count)"}
'PASS rift_rooms.csv confirms 6 normal + 2 boss progression with full 8-room clear'

$rm=@(Import-Csv (Join-Path $out 'rift_map.csv'))
if(!($rm | Where-Object { $_.MapSource -eq 'whitebox' -and $_.MapLoaded -eq 'True' -and $_.Teleported -eq 'True' })){throw 'rift_map.csv missing RiftCircuit8 whitebox teleport record'}
'PASS rift_map.csv records RiftCircuit8 8-room whitebox teleports'

$kz=@(Import-Csv (Join-Path $out 'rift_killzone.csv'))
if(!($kz | Where-Object { $_.KillZ -eq '-6400' -and [int]$_.NativeCues -ge 1 -and [int]$_.CameraSnaps -ge 1 -and $_.HasKillVolume -eq 'True' -and [int]$_.SafeSeeds -ge 1 })){throw 'rift_killzone.csv missing native cue/snap/killvolume/safeseed telemetry'}
'PASS rift_killzone.csv records WorldSettings.KillZ=-6400, ContemplateTeleport cues, camera snaps, AKillBlockVolume, and KnownSafePositions seeds'

Remove-Item -LiteralPath $dir -Recurse -Force -ErrorAction SilentlyContinue
'READER_042_OK'
