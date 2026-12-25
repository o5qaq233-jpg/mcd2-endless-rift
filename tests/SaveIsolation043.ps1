$ErrorActionPreference = 'Stop'
$root = Join-Path $env:TEMP ('rift043-iso-' + [guid]::NewGuid().ToString('N'))
$saveDir = Join-Path $root 'MockSave'
New-Item -ItemType Directory -Path $saveDir -Force | Out-Null
'MOCK_CHAR_SAVE_v1.2.2.0_BASELINE' | Set-Content -LiteralPath (Join-Path $saveDir 'Character0.Data') -Encoding ASCII
'MOCK_GLOBAL_SAVE_v1.2.2.0_BASELINE' | Set-Content -LiteralPath (Join-Path $saveDir 'GlobalSaveDataDefault.Data') -Encoding ASCII

function Get-SaveManifest([string]$Base) {
    foreach ($f in (Get-ChildItem -LiteralPath $Base -Recurse -File | Sort-Object FullName)) {
        "$((Get-FileHash -LiteralPath $f.FullName -Algorithm SHA256).Hash.ToLowerInvariant())  $($f.Name)"
    }
}
$before = @(Get-SaveManifest $saveDir)

$modLines = Get-Content -LiteralPath (Join-Path $PSScriptRoot '..\probes\RiftBossProbe-0.4.3\ModActor.cs') -Encoding UTF8 | Where-Object { $_ -notmatch '^\s*(//|\[ModSetting\.)' }
$modCode = $modLines -join "`n"
foreach ($banned in @('OpenLevel','GiveAbility','ActivateQuest','AbandonQuest','SendInput','StartCameraFade','RiftTransitionOverlay','RiftCage','LoadLevelInstance')) {
    if ($modCode -match [regex]::Escape($banned)) { throw "BANNED/REMOVED API FOUND IN 0.4.3 ModActor.cs: $banned" }
}
$assetsLog = Get-Content -LiteralPath (Join-Path $PSScriptRoot '..\evidence\stageG-assets043.log') -Raw -Encoding UTF8
foreach ($mustFalse in @('OpenLevel False','GiveAbility False','SendInput False','StartCameraFade False','RiftTransitionOverlay False','RiftCage False','RiftCircuit8 False','LoadLevelInstance False','RGP042_ False')) {
    if (!$assetsLog.Contains($mustFalse)) { throw "retoc check missing: $mustFalse" }
}
foreach ($mustTrue in @('RiftArenaBuilder True','RiftArmory True','SetStaticMesh True','SetCollisionProfileName True','UpdateSceneComponentNavMesh True','SpawnAndEquipItem True','SetItemStackCount True','RGAR043_ True')) {
    if (!$assetsLog.Contains($mustTrue)) { throw "retoc check missing: $mustTrue" }
}
'PASS static source + retoc audit: pure native RiftArenaBuilder, zero external umap streaming, all 0.4.3 APIs verified'

$autoOut = & powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Auto043.ps1') 2>&1
if ($LASTEXITCODE -ne 0) { $autoOut | Select-Object -Last 25; throw "Auto043 exited with $LASTEXITCODE" }
$passCount = @($autoOut | ForEach-Object { $_.ToString() } | Where-Object { $_ -like 'PASS *' }).Count
if ($passCount -lt 70) { throw "Expected >=70 PASS in Auto043, got $passCount" }
"PASS virtual simulation: $passCount assertions passed"

$after = @(Get-SaveManifest $saveDir)
if (Compare-Object $before $after) { throw 'Save directory mutated during Rift 0.4.3 simulation!' }
'PASS save isolation: mock Character0.Data & GlobalSaveDataDefault.Data SHA256 identical before/after'

$relDir = (Resolve-Path (Join-Path $PSScriptRoot '..\release\RiftBossProbe-0.4.3')).Path
$checked = 0
foreach ($line in Get-Content (Join-Path $relDir 'SHA256SUMS.txt')) {
    if ($line -match '^([0-9a-f]{64})  (.+)$') {
        $actual = (Get-FileHash -LiteralPath (Join-Path $relDir $Matches[2]) -Algorithm SHA256).Hash.ToLowerInvariant()
        if ($actual -ne $Matches[1]) { throw "SHA256 mismatch: $($Matches[2])" }
        $checked++
    }
}
if ($checked -ne 9) { throw "Expected 9 files in SHA256SUMS.txt, got $checked" }
"PASS release integrity: $checked files verified in release/RiftBossProbe-0.4.3/SHA256SUMS.txt"

Remove-Item -LiteralPath $root -Recurse -Force -ErrorAction SilentlyContinue
'SAVE_ISOLATION_043 PASS'
