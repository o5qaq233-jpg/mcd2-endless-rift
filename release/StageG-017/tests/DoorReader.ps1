$ErrorActionPreference='Stop'
$p=Join-Path $PSScriptRoot ('doors-'+[guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($p) | Out-Null
foreach($n in 'scene_Test~Field_3_2_10_-10_25','door_0_100_Level~East_SW.Area.A_0_12_-90','door_1_110_None_NA_0_0_0','door_2_101_Weekly_W_10_23_12','done_3','door_3_100_=bad_X_0_0_0'){
 'test' | Set-Content "$p/RGD010_12345678123456781234567812345678_$n.png"
}
'test' | Set-Content "$p/RGD010_22345678123456781234567812345678_scene_NoDoors_0_0_0_0_0.png"
'test' | Set-Content "$p/RGD010_22345678123456781234567812345678_done_0.png"
$r=@(& "$PSScriptRoot/../release/RiftDoorProbe-0.1.0/Read-Doors.ps1" -Folder $p -OutDir "$p/out")
if($r.Count -ne 2 -or $r[0].Candidates -ne 1 -or !$r[0].Complete -or !$r[1].Complete -or $r[0].Level -ne 'Test_Field'){throw ($r|ConvertTo-Json)}
'PASS locked, weekly, active, malformed, zero doors'
