param([string]$Editor = "$HOME/Epic Games/UE_5.6/Engine/Binaries/Win64/UnrealEditor-Cmd.exe")
$ErrorActionPreference='Stop'
$root=Join-Path $env:TEMP ('RiftBench-'+[guid]::NewGuid())
New-Item -ItemType Directory -Path $root,"$root/Content","$root/Config" | Out-Null
Copy-Item -LiteralPath "$PSScriptRoot/../../stageG017/Whitebox/RiftLab.uproject","$PSScriptRoot/scene.json","$PSScriptRoot/bench_ue.py" -Destination $root
$clock=[System.Diagnostics.Stopwatch]::StartNew()
& $Editor "$root/RiftLab.uproject" -run=pythonscript "-script=$root/bench_ue.py" -unattended -nosplash -nullrhi -nosound -nop4 -NoCrashDialog "-abslog=$root/bench.log" *> "$root/out.txt"
"exit=$LASTEXITCODE elapsed=$($clock.Elapsed.TotalSeconds) log=$root/bench.log"
Get-Content "$root/bench.log" | Select-String 'LogPython: RIFTBENCH|LogPython: Error|Log file open'
if($LASTEXITCODE -or !(Select-String -LiteralPath "$root/bench.log" -Pattern 'RIFTBENCH OK' -Quiet)){ throw 'UE bench failed' }
