$ErrorActionPreference='Stop'
$dir=Join-Path $PSScriptRoot 'mock014'
[IO.Directory]::CreateDirectory($dir) | Out-Null
$names=(& "$PSScriptRoot/Auto.ps1") -split "\r?\n" | Where-Object {$_ -like 'RGP014_*'}
if($names.Count -ne 2){throw 'expected C# marker and audit'}
foreach($n in $names){'fixture' | Set-Content -LiteralPath "$dir/$n"}
'fixture' | Set-Content "$dir/RGP014_bogus.png"
$i=0
foreach($phase in 'ready','fail','valid'){
 $i++
 $n=$names[0].Replace('_end_',"_${phase}_").Replace('12345678',"1234567$i")
 'fixture' | Set-Content -LiteralPath "$dir/$n"
}
& "$PSScriptRoot/../release/RiftBossProbe-0.1.4/Read-Rift.ps1" -Folder $dir -OutputDirectory "$dir/out" | Out-Null
$e=Import-Csv "$dir/out/events.csv"
$t=Import-Csv "$dir/out/summary.csv"
if($e.Count -ne 5 -or $t.Count -ne 4){throw 'event count or grouping'}
$row=$t | Where-Object End -EQ 'hero-drop' | Where-Object Finding -Match '复查目标无效'
if(!$row -or $row.Hero -ne '100/75/75' -or $row.Target -ne 'YES' -or $row.Boss -ne '1200/1200/1200'){throw 'round trip failed'}
foreach($needle in '警告','受阻','缺少结束记录'){if(!($t.Finding -match $needle)){throw $needle}}
'PASS synthetic events round trip / grouping / malformed ignored / ready-only / fail / valid / invalid'
