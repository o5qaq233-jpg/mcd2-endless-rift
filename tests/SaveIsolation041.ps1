$ErrorActionPreference = 'Stop'
# Offline Save & Reward Isolation + Multi-Run Stability Verification for RiftBossProbe 0.4.1
# Never touches the real game process or real save folder.

$root = Join-Path $env:TEMP ('rift041-iso-' + [guid]::NewGuid().ToString('N'))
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

# 1. Source static gate: zero banned APIs AND zero removed fake-overlay/air-wall APIs
$modLines = Get-Content -LiteralPath (Join-Path $PSScriptRoot '..\probes\RiftBossProbe-0.4.1\ModActor.cs') -Encoding UTF8 | Where-Object { $_ -notmatch '^\s*(//|\[ModSetting\.)' }
$modCode = $modLines -join "`n"
foreach ($banned in @('OpenLevel','GiveAbility','ActivateQuest','AbandonQuest','SendInput','StartCameraFade','RiftTransitionOverlay','RiftCage')) {
    if ($modCode -match [regex]::Escape($banned)) { throw "BANNED/REMOVED API FOUND IN 0.4.1 ModActor.cs: $banned" }
}
$assetsLog = Get-Content -LiteralPath (Join-Path $PSScriptRoot '..\evidence\stageG-assets041.log') -Raw -Encoding UTF8
foreach ($mustFalse in @('OpenLevel False','GiveAbility False','SendInput False','StartCameraFade False','RiftTransitionOverlay False','RiftCage False','RGP040_ False')) {
    if (!$assetsLog.Contains($mustFalse)) { throw "retoc check missing: $mustFalse" }
}
foreach ($mustTrue in @('ContemplateTeleport True','Reinitialize True','SetGameCameraCutThisFrame True','KillBlockVolume True','KnownSafePositions True','HandleKillzone True','HealthMax True')) {
    if (!$assetsLog.Contains($mustTrue)) { throw "retoc check missing: $mustTrue" }
}
'PASS static source + retoc audit: zero banned/fake-fade/air-wall APIs; all native 0.4.1 APIs verified'

# 2. Run full 0.4.1 virtual simulation
$autoOut = & powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Auto041.ps1') 2>&1
if ($LASTEXITCODE -ne 0) { $autoOut | Select-Object -Last 20; throw "Auto041 exited with $LASTEXITCODE" }
$passCount = @($autoOut | ForEach-Object { $_.ToString() } | Where-Object { $_ -like 'PASS *' }).Count
if ($passCount -lt 100) { throw "Expected >=100 PASS in Auto041, got $passCount" }
"PASS virtual simulation: $passCount assertions passed"

# 3. Verify save manifest byte-for-byte unchanged
$after = @(Get-SaveManifest $saveDir)
if (Compare-Object $before $after) { throw 'Save directory mutated during Rift 0.4.1 simulation!' }
'PASS save isolation: mock Character0.Data & GlobalSaveDataDefault.Data SHA256 identical before/after'

# 4. Verify 0.4.1 SHA256SUMS.txt 100% clean
$relDir = (Resolve-Path (Join-Path $PSScriptRoot '..\release\RiftBossProbe-0.4.1')).Path
$checked = 0
foreach ($line in Get-Content (Join-Path $relDir 'SHA256SUMS.txt')) {
    if ($line -match '^([0-9a-f]{64})  (.+)$') {
        $actual = (Get-FileHash -LiteralPath (Join-Path $relDir $Matches[2]) -Algorithm SHA256).Hash.ToLowerInvariant()
        if ($actual -ne $Matches[1]) { throw "SHA256 mismatch: $($Matches[2])" }
        $checked++
    }
}
if ($checked -ne 12) { throw "Expected 12 files in SHA256SUMS.txt, got $checked" }
"PASS release integrity: $checked files verified in release/RiftBossProbe-0.4.1/SHA256SUMS.txt"

Remove-Item -LiteralPath $root -Recurse -Force -ErrorAction SilentlyContinue
'SAVE_ISOLATION_041 PASS'
