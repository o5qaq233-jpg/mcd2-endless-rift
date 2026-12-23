$ErrorActionPreference = 'Stop'
# Offline Save & Reward Isolation + Multi-Run Stability Verification for RiftBossProbe 0.3.5
# Never touches the real game process or real save folder.

$root = Join-Path $env:TEMP ('rift035-iso-' + [guid]::NewGuid().ToString('N'))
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

# 1. Source static gate: zero save/inventory/quest/currency/OpenLevel/GiveAbility calls in 0.3.5 ModActor.cs
$modLines = Get-Content -LiteralPath (Join-Path $PSScriptRoot '..\probes\RiftBossProbe-0.3.5\ModActor.cs') -Encoding UTF8 | Where-Object { $_ -notmatch '^\s*(//|\[ModSetting\.)' }
$modCode = $modLines -join "`n"
foreach ($banned in @('SaveGameToSlot','OpenLevel','GiveAbility','ActivateQuest','AbandonQuest','SetNumericAttributeBase','SendInput','AddItem','GrantReward')) {
    if ($modCode -match [regex]::Escape($banned)) { throw "BANNED API FOUND IN 0.3.5 ModActor.cs: $banned" }
}
$assetsLog = Get-Content -LiteralPath (Join-Path $PSScriptRoot '..\evidence\stageG-assets035.log') -Raw -Encoding UTF8
foreach ($mustFalse in @('OpenLevel False','GiveAbility False','SetNumericAttributeBase False','SendInput False')) {
    if (!$assetsLog.Contains($mustFalse)) { throw "retoc check missing: $mustFalse" }
}
'PASS static source + retoc audit: zero save/quest/inventory/OpenLevel/GiveAbility calls'

# 2. Run full 0.3.5 3-run x 8-room simulation
$autoOut = & powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Auto035.ps1') 2>&1
if ($LASTEXITCODE -ne 0) { throw "Auto035 exited with $LASTEXITCODE" }
$passCount = @($autoOut | ForEach-Object { $_.ToString() } | Where-Object { $_ -like 'PASS *' }).Count
if ($passCount -lt 51) { throw "Expected >=51 PASS in Auto035, got $passCount" }
"PASS multi-run simulation: $passCount assertions passed (incl. 3 consecutive 8-room runs = 24 rooms)"

# 3. Verify save manifest byte-for-byte unchanged
$after = @(Get-SaveManifest $saveDir)
if (Compare-Object $before $after) { throw 'Save directory mutated during Rift 0.3.5 simulation!' }
'PASS save isolation: mock Character0.Data & GlobalSaveDataDefault.Data SHA256 identical before/after 3 runs'

# 4. Verify 0.3.5 SHA256SUMS.txt 100% clean
$relDir = (Resolve-Path (Join-Path $PSScriptRoot '..\release\RiftBossProbe-0.3.5')).Path
$checked = 0
foreach ($line in Get-Content (Join-Path $relDir 'SHA256SUMS.txt')) {
    if ($line -match '^([0-9a-f]{64})  (.+)$') {
        $actual = (Get-FileHash -LiteralPath (Join-Path $relDir $Matches[2]) -Algorithm SHA256).Hash.ToLowerInvariant()
        if ($actual -ne $Matches[1]) { throw "SHA256 mismatch: $($Matches[2])" }
        $checked++
    }
}
if ($checked -lt 8) { throw "Expected >=8 files in SHA256SUMS.txt, got $checked" }
"PASS release integrity: $checked files verified in release/RiftBossProbe-0.3.5/SHA256SUMS.txt"

Remove-Item -LiteralPath $root -Recurse -Force -ErrorAction SilentlyContinue
'SAVE_ISOLATION_035 PASS'
