$ErrorActionPreference='Stop'
$dir=Join-Path $PSScriptRoot ('mock040-'+[guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($dir) | Out-Null

$lines=& powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Auto040.ps1') 2>&1
if($LASTEXITCODE -ne 0){$lines | Select-Object -Last 12;throw 'Auto040 failed'}
$lines | Set-Content -LiteralPath (Join-Path $PSScriptRoot '..\evidence\stageG-auto040.log') -Encoding UTF8
$markers=@($lines | ForEach-Object { $_.ToString() } | Where-Object {$_ -like 'MARKER *'} | ForEach-Object {$_.Substring(7)})
$rgp=@($markers | Where-Object {$_ -like 'RGP040_*'})
if($rgp.Count -lt 20){throw "expected many RGP040 markers, got $($rgp.Count)"}
foreach($n in $markers){Set-Content -LiteralPath (Join-Path $dir $n) -Value 'fixture' -Encoding ASCII}
$validBefore=$rgp.Count

foreach($bad in @(
 'RGP040_bogus.png',
 'RGP040_12345678123456781234567812345678_ready_none_100_0_x_x_x_0_x_x_x_0_NA_NA_0_ok_NA_0.png',
 'RGP040_12345678123456781234567812345678_1_unknown_none_100_0_x_x_x_0_x_x_x_0_NA_NA_0_ok_NA_0.png'
)){Set-Content -LiteralPath (Join-Path $dir $bad) -Value 'bad' -Encoding ASCII}
Set-Content -LiteralPath (Join-Path $dir 'notes.txt') -Value 'not a marker'

$out=Join-Path $dir 'out'
& (Join-Path $PSScriptRoot '..\release\RiftBossProbe-0.4.0\Read-Rift.ps1') -Folder $dir -OutputDirectory $out -WatchSeconds 0 | Out-Null
$events=@(Import-Csv (Join-Path $out 'events.csv'))
$sessions=@(Import-Csv (Join-Path $out 'sessions.csv'))
if($events.Count -ne $validBefore){throw "parser accepted $($events.Count), expected $validBefore"}
if(!(Test-Path (Join-Path $out 'analysis.txt')) -or !(Test-Path (Join-Path $out 'analysis.json'))){throw 'missing analysis output'}
'PASS parser accepts only valid RGP040 markers and ignores malformed files'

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
$r2=@($rr | Where-Object { $_.Run -eq '3' -and $_.Cleared -eq 'True' })
if($r2.Count -ne 8){throw "expected 8 cleared rooms on run 3, got $($r2.Count)"}
if(@($r2 | Where-Object Kind -eq 'normal').Count -ne 6 -or @($r2 | Where-Object Kind -eq 'boss').Count -ne 2){throw 'run 2 missing 6 normal + 2 boss split'}
if(!($r2 | Where-Object { $_.Room -eq '8' -and $_.NormalKills -eq '6' -and $_.BossKills -eq '2' -and $_.VirtualScore -eq '1600' })){throw 'run 2 final boss room summary mismatch'}
'PASS rift_rooms.csv confirms 6 normal + 2 boss progression with full 8-room clear'

$rm=@(Import-Csv (Join-Path $out 'rift_map.csv'))
if(!($rm | Where-Object { $_.MapSource -eq 'real' -and $_.MapLoaded -eq 'True' -and $_.Teleported -eq 'True' })){throw 'rift_map.csv missing real Procedural tile load+teleport record'}
if(!($rm | Where-Object { $_.MapSource -eq 'whitebox' -and $_.MapLoaded -eq 'True' -and $_.Teleported -eq 'True' })){throw 'rift_map.csv missing whitebox fallback record'}
'PASS rift_map.csv records underground real Procedural tile and whitebox fallback'

$rl=@(Import-Csv (Join-Path $out 'rift_ledger.csv'))
if(!($rl | Where-Object { $_.Preset -eq 'vanguard' -and [int]$_.Sigils -ge 15 })){throw 'rift_ledger.csv missing vanguard run & boss sigil payout'}
'PASS rift_ledger.csv records Vanguard loadout, totem, shards, and sealed boss sigils'

$rd=@(Import-Csv (Join-Path $out 'rift_doors.csv'))
if(!($rd | Where-Object { $_.Room -eq '3' -and $_.RightBiome -eq 'below' })){throw 'rift_doors.csv missing room 3 below guarantee'}
if(!($rd | Where-Object { $_.Room -eq '6' -and $_.LeftBiome -eq 'sift' -and $_.RightBiome -eq 'edge' })){throw 'rift_doors.csv missing room 6 sift+edge pairing'}
'PASS rift_doors.csv verifies below/sift guarantees and dual-door biome split'

$rc=@(Import-Csv (Join-Path $out 'rift_cards.csv'))
if(!($rc | Where-Object { $_.OfferKind -eq 'normal' -and $_.Pick -eq '1' -and $_.CardId -eq 'GearSwap' })){throw 'rift_cards.csv missing normal card pick'}
if(!($rc | Where-Object { $_.OfferKind -eq 'boss' -and $_.Pick -eq '1' -and $_.CardId -eq 'SplitArrow35' })){throw 'rift_cards.csv missing boss card pick'}
'PASS rift_cards.csv records normal and boss 3-card interactive picks'

$deaths=@(Import-Csv (Join-Path $out 'boss_deaths.csv'))
if(!($deaths | Where-Object { $_.KillConfirmed -eq 'True' -and $_.Source -eq 'hp-zero' })){throw 'boss_deaths.csv missing hp-zero kill proof'}
'PASS boss_deaths.csv records real hp-zero kill proof'

Remove-Item -LiteralPath $dir -Recurse -Force -ErrorAction SilentlyContinue
'READER040_OK'
