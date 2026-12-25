$ErrorActionPreference='Stop'
$root=Join-Path $PSScriptRoot ([guid]::NewGuid().ToString())
$script=Join-Path $PSScriptRoot '../release/RiftBossProbe-0.4.5/Install.ps1'
$mod="$root/Dungeons/Content/Paks/~mods"
New-Item -Type Directory "$mod/StageF","$root/Dungeons/Binaries/WinGDK" | Out-Null
New-Item -Type File "$root/Dungeons/Binaries/WinGDK/Dungeons-WinGDK-Shipping.exe" | Out-Null
'unchanged' | Set-Content "$mod/StageF/sentinel"
function Invoke-Fixture([bool]$running,[string]$action){
 function Get-Process {param($Name,$ErrorAction) if($running){'mock game'}}
 & $script -Action $action -GameDir $root
}
function Assert-Refusal($running,$pattern){
 try {Invoke-Fixture $running Install;throw 'unexpected install'}catch{if($_.Exception.Message -notmatch $pattern){throw};"PASS refusal $pattern"}
}
Assert-Refusal $true 'Close Dungeons'
Invoke-Fixture $false Install
if(Test-Path "$mod/RiftBossProbe/RiftCircuit8_P.pak"){throw 'broken RiftCircuit8_P.pak must NOT be installed in 0.4.5'}
if(Test-Path "$mod/RiftBossProbe/RiftCage_P.pak"){throw 'RiftCage must NOT be installed in 0.4.5'}
Invoke-Fixture $true Verify
Assert-Refusal $false 'already exists'
$file="$mod/RiftBossProbe/RiftBossProbe_P.utoc"
$bytes=[IO.File]::ReadAllBytes($file)
[IO.File]::AppendAllText($file,'changed')
try{Invoke-Fixture $false Uninstall;throw 'unexpected removal'}catch{if($_.Exception.Message -notmatch 'hash mismatch'){throw};'PASS modified payload protected'}
[IO.File]::WriteAllBytes($file,$bytes)
Invoke-Fixture $false Uninstall
if((Test-Path "$mod/RiftBossProbe") -or (Get-Content "$mod/StageF/sentinel") -ne 'unchanged'){throw 'isolation failure'}
Remove-Item -LiteralPath $root -Recurse -Force -ErrorAction SilentlyContinue
'PASS isolated rollback (pure 3-file native Mod, zero external umap)'
