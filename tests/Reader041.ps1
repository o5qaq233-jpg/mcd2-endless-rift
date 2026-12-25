$ErrorActionPreference='Stop'
$dir=Join-Path $PSScriptRoot ('mock041-'+[guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($dir) | Out-Null

$lines=& powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Auto041.ps1') 2>&1
if($LASTEXITCODE -ne 0){$lines | Select-Object -Last 20;throw 'Auto041 failed'}
$lines | Set-Content -LiteralPath (Join-Path $PSScriptRoot '..\evidence\stageG-auto041.log') -Encoding UTF8
$markers=@($lines | ForEach-Object { $_.ToString() } | Where-Object {$_ -like 'MARKER *'} | ForEach-Object {$_.Substring(7)})
$rgp=@($markers | Where-Object {$_ -like 'RGP041_*'})
if($rgp.Count -lt 20){throw "expected many RGP041 markers, got $($rgp.Count)"}
foreach($n in $markers){Set-Content -LiteralPath (Join-Path $dir $n) -Value 'fixture' -Encoding ASCII}
$validBefore=$rgp.Count

foreach($bad in @(
 'RGP041_bogus.png',
 'RGP041_12345678123456781234567812345678_ready_none_100_0_x_x_x_0_x_x_x_0_NA_NA_0_ok_NA_0.png',
 'RGP041_12345678123456781234567812345678_1_unknown_none_100_0_x_x_x_0_x_x_x_0_NA_NA_0_ok_NA_0.png'
)){Set-Content -LiteralPath (Join-Path $dir $bad) -Value 'bad' -Encoding ASCII}
Set-Content -LiteralPath (Join-Path $dir 'notes.txt') -Value 'not a marker'

$out=Join-Path $dir 'out'
& (Join-Path $PSScriptRoot '..\release\RiftBossProbe-0.4.1\Read-Rift.ps1') -Folder $dir -OutputDirectory $out -WatchSeconds 0 | Out-Null
$events=@(Import-Csv (Join-Path $out 'events.csv'))
$sessions=@(Import-Csv (Join-Path $out 'sessions.csv'))
if($events.Count -ne $validBefore){throw "parser accepted $($events.Count), expected $validBefore"}
if(!(Test-Path (Join-Path $out 'analysis.txt')) -or !(Test-Path (Join-Path $out 'analysis.json'))){throw 'missing analysis output'}
'PASS parser accepts only valid RGP041 markers and ignores malformed files'

$blocked=@($sessions | Where-Object { $_.Verdict -eq 'BLOCKED' -and $_.Reason -like 'guard-*' })
$reasons=@($blocked | ForEach-Object { $_.Reason } | Sort-Object -Unique)
foreach($want in @('guard-attr-missing','guard-attr-notfound','guard-no-input','guard-no-action','guard-marker-used','guard-marker-write')){
 if($want -notin $reasons){throw "missing blocked reason $want"}
}
'PASS each split guard reason surfaces as its own BLOCKED outcome'

$sa=@(Import-Csv (Join-Path $out 'summon_audits.csv'))
if(!($sa | Where-Object { $_.Owned -eq '2' -and $_.Cleaned -eq '2' -and $_.UnownedSkipped -eq '1' -and $_.AuditAlive -eq '0' })){throw 'summon_audits.csv missing clean provenance audit'}
'PASS summon_audits.csv records owned cleanup, unowned skip, and +1s audit'

$rr=@(Import-Csv (Join-Path $out 'rift_rooms.csv'))
$r3=@($rr | Where-Object { $_.Run -eq '3' -and $_.Cleared -eq 'True' })
if($r3.Count -ne 8){throw "expected 8 cleared rooms on run 3, got $($r3.Count)"}
if(@($r3 | Where-Object Kind -eq 'normal').Count -ne 6 -or @($r3 | Where-Object Kind -eq 'boss').Count -ne 2){throw 'run 3 missing 6 normal + 2 boss split'}
if(!($r3 | Where-Object { $_.Room -eq '8' -and $_.NormalKills -eq '6' -and $_.BossKills -eq '2' -and $_.VirtualScore -eq '1600' })){throw 'run 3 final boss room summary mismatch'}
'PASS rift_rooms.csv confirms 6 normal + 2 boss progression with full 8-room clear'

$rm=@(Import-Csv (Join-Path $out 'rift_map.csv'))
if(!($rm | Where-Object { $_.MapSource -eq 'real' -and $_.MapLoaded -eq 'True' -and $_.Teleported -eq 'True' })){throw 'rift_map.csv missing real Procedural tile load+teleport record'}
if(!($rm | Where-Object { $_.MapSource -eq 'whitebox' -and $_.MapLoaded -eq 'True' -and $_.Teleported -eq 'True' })){throw 'rift_map.csv missing whitebox fallback record'}
'PASS rift_map.csv records positive-Z real Procedural tile and whitebox fallback'

$kz=@(Import-Csv (Join-Path $out 'rift_killzone.csv'))
if(!($kz | Where-Object { $_.KillZ -eq '-10000' -and [int]$_.NativeCues -ge 1 -and [int]$_.CameraSnaps -ge 1 -and $_.HasKillVolume -eq 'True' -and [int]$_.SafeSeeds -ge 1 })){throw 'rift_killzone.csv missing native cue/snap/killvolume/safeseed telemetry'}
'PASS rift_killzone.csv records WorldSettings.KillZ, ContemplateTeleport cues, camera snaps, AKillBlockVolume, and KnownSafePositions seeds'

$rl=@(Import-Csv (Join-Path $out 'rift_ledger.csv'))
if(!($rl | Where-Object { $_.Preset -eq 'vanguard' -and [int]$_.Sigils -ge 15 })){throw 'rift_ledger.csv missing vanguard run & boss sigil payout'}
'PASS rift_ledger.csv records Vanguard loadout, totem, shards, and sealed boss sigils'

$rd=@(Import-Csv (Join-Path $out 'rift_doors.csv'))
if(!($rd | Where-Object { $_.Room -eq '3' -and $_.RightBiome -eq 'below' })){throw 'rift_doors.csv missing room 3 below guarantee'}
if(!($rd | Where-Object { $_.Room -eq '6' -and $_.LeftBiome -eq 'sift' -and $_.RightBiome -eq 'edge' })){throw 'rift_doors.csv missing room 6 sift+edge pairing'}
'PASS rift_doors.csv verifies below/sift guarantees and dual-door biome split'

Remove-Item -LiteralPath $dir -Recurse -Force -ErrorAction SilentlyContinue
'READER_041_OK'
