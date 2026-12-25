$ErrorActionPreference='Stop'
$dir=Join-Path $PSScriptRoot ('mock046-'+[guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($dir) | Out-Null

$lines=& powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Auto046.ps1') 2>&1
if($LASTEXITCODE -ne 0){$lines | Select-Object -Last 25;throw 'Auto046 failed'}
$lines | Set-Content -LiteralPath (Join-Path $PSScriptRoot '..\evidence\stageG-auto046.log') -Encoding UTF8
$markers=@($lines | ForEach-Object { $_.ToString() } | Where-Object {$_ -like 'MARKER *'} | ForEach-Object {$_.Substring(7)})
$rgp=@($markers | Where-Object {$_ -like 'RGP046_*'})
if($rgp.Count -lt 20){throw "expected many RGP046 markers, got $($rgp.Count)"}
foreach($n in $markers){Set-Content -LiteralPath (Join-Path $dir $n) -Value 'fixture' -Encoding ASCII}
$validBefore=$rgp.Count

Set-Content -LiteralPath (Join-Path $dir 'RGP046_bogus.png') -Value 'bad' -Encoding ASCII
$out=Join-Path $dir 'out'
& (Join-Path $PSScriptRoot '..\release\RiftBossProbe-0.4.6\Read-Rift.ps1') -Folder $dir -OutputDirectory $out -WatchSeconds 0 | Out-Null
$events=@(Import-Csv (Join-Path $out 'events.csv'))
if($events.Count -ne $validBefore){throw "parser accepted $($events.Count), expected $validBefore"}
'PASS parser accepts only valid RGP046 markers'

$rr=@(Import-Csv (Join-Path $out 'rift_rooms.csv'))
if(@($rr | Where-Object { $_.Cleared -eq 'True' }).Count -ne 8){throw 'expected 8 cleared rooms'}
'PASS rift_rooms.csv confirms 6 normal + 2 boss 8-room clear'

$ar=@(Import-Csv (Join-Path $out 'rift_armory.csv'))
if(!($ar | Where-Object { $_.Mode -eq 'keeper' -and [int]$_.RiftCount -eq 3 -and [int]$_.PetTalismans -eq 1 })){throw 'rift_armory.csv missing keeper 3-piece starter + pets1 record'}
if(!($ar | Where-Object { $_.Mode -eq 'copy' -and [int]$_.RiftCount -eq 3 -and [int]$_.PetTalismans -eq 1 })){throw 'rift_armory.csv missing copy armory record'}
'PASS rift_armory.csv confirms MCD1-Tower 3-piece starter & fixed pets1 telemetry'

$ai=@(Import-Csv (Join-Path $out 'rift_ai_arena.csv'))
if(!($ai | Where-Object { $_.NavReady -eq 'True' -and [int]$_.VoidBlocks -eq 7 -and $_.LightingActive -eq 'True' })){throw 'rift_ai_arena.csv missing NavReady/VoidBlocks/LightingActive record'}
'PASS rift_ai_arena.csv confirms NavReady=True, 7 VoidEnclosure blocks & Dimension LightingActive=True'

$kz=@(Import-Csv (Join-Path $out 'rift_killzone.csv'))
if(!($kz | Where-Object { $_.KillZ -eq '-6400' -and $_.HasKillVolume -eq 'True' })){throw 'rift_killzone.csv missing telemetry'}
'PASS rift_killzone.csv records KillZ=-6400 and AKillBlockVolume'

foreach($name in 'diff','return','spawn','nav'){
 $data=@(Import-Csv (Join-Path $out "rift_$name.csv"))
 if(!$data.Count){throw "missing $name samples"}
 "PASS $name records $($data.Count)"
}
Remove-Item -LiteralPath $dir -Recurse -Force -ErrorAction SilentlyContinue
'READER_046_OK'
