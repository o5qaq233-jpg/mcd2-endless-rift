param(
    [string]$ProbeDir = "probes/RiftBossProbe-0.4.9"
)
$ErrorActionPreference = 'Stop'
# Red-to-green reproduction harness for all 5 live playtest bugs:
# 1) Bug #1: Locked/leaked bag items + missing clean-to-plain-sword reset & EndSession aborting before deleting RiftOwnedUids
# 2) Bug #2: UI menu volume ducking (ModMenu leaves SystemMenu.Audio.Activate active without clearing)
# 3) Bug #3: Creeper death crash (OnPlayerDied synchronously destroys/tears down actors inside UIPlayerDied callback)
# 4) Bug #4: Gamepad selection broken on Reward Menu (InGameMenu layer + missing bSupportsActivationFocus + no DPad/Stick/A handler)
# 5) Bug #5: Room 8 return fails -> swaps Overworld gear INSIDE Rift while leaving Rift items in bag

$root = Split-Path -Parent $PSScriptRoot
$dir = Join-Path $root $ProbeDir
if (!(Test-Path $dir)) { throw "Probe directory not found: $dir" }

$modActor = Get-Content (Join-Path $dir 'ModActor.cs') -Raw -Encoding UTF8
$menus = Get-Content (Join-Path $dir 'RiftMenus.cs') -Raw -Encoding UTF8
$armory = Get-Content (Join-Path $dir 'RiftArmory.cs') -Raw -Encoding UTF8

$failures = New-Object System.Collections.Generic.List[string]

# --- Check 1: Bug #1 (Plain sword clean reset + unconditional RiftOwnedUids deletion in EndSession) ---
if ($armory -notmatch 'ResetTestCharacterToPlainSword' -or $armory -notmatch 'SW\.Item\.Sword') {
    $failures.Add("BUG1_RED: RiftArmory missing ResetTestCharacterToPlainSword(SW.Item.Sword) cleanup")
}
$endIdx = $armory.IndexOf('public bool EndSession(')
if ($endIdx -lt 0) {
    $failures.Add("BUG1_RED: EndSession not found")
} else {
    $endBody = $armory.Substring($endIdx)
    $delIdx = $endBody.IndexOf('SetItemStackCount')
    $equipCheckIdx = $endBody.IndexOf('if (equipped.Slots[i] != start.Slots[i]) return false;')
    if ($equipCheckIdx -ge 0 -and ($delIdx -lt 0 -or $equipCheckIdx -lt $delIdx)) {
        $failures.Add("BUG1_RED: EndSession returns false on slot check BEFORE deleting RiftOwnedUids via SetItemStackCount(0)")
    }
}

# --- Check 2: Bug #2 (UI Menu Volume Ducking via SystemMenu.Audio.Activate) ---
if ($menus -notmatch 'ActivatedAudioTag\s*=' -or $menus -notmatch 'DeactivatedAudioTag\s*=') {
    $failures.Add("BUG2_RED: Menus inherit ModMenu SystemMenu.Audio.Activate ducking without clearing/overriding ActivatedAudioTag & DeactivatedAudioTag")
}

# --- Check 3: Bug #3 (Creeper death synchronous teardown crash inside OnPlayerDied) ---
$diedMatch = [regex]::Match($modActor, 'void OnPlayerDied\([^\)]*\)\s*\{[\s\S]*?\n    \}')
if (!$diedMatch.Success) {
    $failures.Add("BUG3_RED: OnPlayerDied method not found")
} else {
    $diedBody = $diedMatch.Value
    if ($diedBody -match 'FinishObservation\s*\(' -or $diedBody -match 'CleanupTrackedTarget\s*\(' -or $diedBody -match 'HealHeroPct\s*\(') {
        $failures.Add("BUG3_RED: OnPlayerDied synchronously invokes FinishObservation/Cleanup/Heal inside UIPlayerDied callback stack (Creeper explosion AV 0x5d)")
    }
    if ($diedBody -notmatch 'pendingHeroDeath\s*=\s*true') {
        $failures.Add("BUG3_RED: OnPlayerDied does not defer death handling to ReceiveTick via pendingHeroDeath")
    }
}

# --- Check 4: Bug #4 (Gamepad selection failure in Reward Menu) ---
$openRewMatch = [regex]::Match($modActor, 'void OpenRewardMenuUi\([^\)]*\)\s*\{[\s\S]*?\n    \}')
if (!$openRewMatch.Success -or $openRewMatch.Value -match 'GameUI\.Open\(this,\s*GameLayers\.InGameMenu,\s*Unreal\.ClassOf<RiftRewardMenu>') {
    $failures.Add("BUG4_RED: OpenRewardMenuUi opens on InGameMenu instead of Modal first")
}
if ($menus -notmatch 'bSupportsActivationFocus\s*=\s*true') {
    $failures.Add("BUG4_RED: Menus never set bSupportsActivationFocus = true")
}
if ($menus -notmatch 'Gamepad_DPad_Left' -or $menus -notmatch 'Gamepad_LeftStick_Left' -or $menus -notmatch 'Gamepad_FaceButton_Bottom') {
    $failures.Add("BUG4_RED: Menus OnPreviewKeyDown/OnKeyDown do not explicitly handle Gamepad DPad/LeftStick/A fallback navigation")
}

# --- Check 5: Bug #5 (Room 8 failed return swaps Overworld gear INSIDE Rift) ---
$unloadMatch = [regex]::Match($modActor, 'void UnloadRiftMapAndReturn\([^\)]*\)\s*\{[\s\S]*?\n    \}')
if (!$unloadMatch.Success) {
    $failures.Add("BUG5_RED: UnloadRiftMapAndReturn not found")
} else {
    if ($unloadMatch.Value -match 'armory\.EndSession\s*\(') {
        $failures.Add("BUG5_RED: UnloadRiftMapAndReturn calls armory.EndSession BEFORE Overworld landing is confirmed (causes Overworld gear swap inside Rift!)")
    }
}
if ($modActor -notmatch 'returnSafetyPad') {
    $failures.Add("BUG5_RED: TryReturn lacks temporary Overworld streaming safety pad to prevent fall-back-to-Rift during World Partition wake")
}

# --- Check 5b: 0.5.0 Crash Regression Guards (no IsItemFavourited on stale UIDs, no FKeyEvent passed to helper BP fn) ---
if ($armory -match 'IsItemFavourited\s*\(' -or $armory -match 'FavouriteItem\s*\(') {
    $failures.Add("CRASH_GUARD_RED: RiftArmory calls native IsItemFavourited/FavouriteItem (null FInventoryEntry* AV 0x0 on stale UIDs)")
}
if ($menus -match 'HandleMenuKey\s*\(\s*FKeyEvent') {
    $failures.Add("CRASH_GUARD_RED: RiftMenus passes opaque FKeyEvent across Blueprint helper function")
}

# --- Check 6: Code size reduction check (target <= 5400 lines vs 0.4.9's 10,577 lines) ---
$totalLines = (Get-ChildItem $dir -Filter '*.cs' | ForEach-Object { (Get-Content $_.FullName).Count } | Measure-Object -Sum).Sum
Write-Host "TOTAL_CS_LINES ($ProbeDir): $totalLines"
if ($totalLines -gt 5400) {
    $failures.Add("SIZE_RED: Total CS lines ($totalLines) exceeds 50% reduction target (<= 5400, 0.4.9 baseline = 10577)")
}

if ($failures.Count -gt 0) {
    Write-Host "REPRO_050_LIVE_BUGS_RED ($($failures.Count) failures):"
    foreach ($f in $failures) { Write-Host "  - $f" }
    exit 1
}

Write-Host "REPRO_050_LIVE_BUGS_GREEN ($ProbeDir, $totalLines lines)"
exit 0
