$ErrorActionPreference = 'Stop'
# 0.4.8 Unified Integration Test: verifies merged probes/RiftBossProbe-0.4.8/*.cs passes all 0.4.6 + 0.4.7 integration scenarios.
$intRaw = Get-Content -LiteralPath "$PSScriptRoot/Auto047Integration.ps1" -Raw -Encoding UTF8
$intRaw = $intRaw -replace 'probes/RiftBossProbe-0\.4\.7', 'probes/RiftBossProbe-0.4.8'
$intRaw = $intRaw -replace '"RiftArenaBuilder\.cs", "RiftArmory\.cs"', '"RiftArenaBuilder.cs", "RiftSharedRoom.cs", "RiftCardPool.cs", "RiftArmory.cs"'
$intRaw = $intRaw -replace 'AUTO_047_INTEGRATION_OK', 'AUTO_048_UNIFIED_INTEGRATION_OK'

$tmp = Join-Path $env:TEMP ("Auto048Unified-" + [guid]::NewGuid().ToString("N").Substring(0,8) + ".ps1")
try {
    Set-Content -LiteralPath $tmp -Value $intRaw -Encoding UTF8
    # Copy PSScriptRoot resolution by running inline with adjusted path
    $intRaw = $intRaw -replace '\$PSScriptRoot', $PSScriptRoot
    Set-Content -LiteralPath $tmp -Value $intRaw -Encoding UTF8
    powershell -ExecutionPolicy Bypass -File $tmp
    if ($LASTEXITCODE -ne 0) { throw "Auto048Unified failed with exit $LASTEXITCODE" }
} finally {
    Remove-Item -LiteralPath $tmp -Force -ErrorAction SilentlyContinue
}
