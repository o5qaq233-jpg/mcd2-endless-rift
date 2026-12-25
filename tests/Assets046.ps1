[CmdletBinding()]
param([string]$Retoc = 'retoc.exe')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$pak = Join-Path $root 'probes/RiftBossProbe-0.4.6/bin/NeoRune/Pak/RiftBossProbe_P.utoc'
$work = Join-Path ([IO.Path]::GetTempPath()) ('rift046-' + [guid]::NewGuid().ToString('N'))
$report = Join-Path $root 'evidence/stageG-assets046.log'
$positive = @(
 'RGDIFF046_','RGRT046_','RGNAV046_','RGSP046_','SetNavigationRuleExplicit','XPYieldMultiplier','BuildSharedRoom','ClearShards','SpawnTracked','ApplyCard','PreviewDoors',
 'RiftArenaBuilder','RiftArmory','M_SolidColour_Unlit','MI_RiftPortal','MI_RiftFog','BlendableLightingVolume',
 'PostProcessVolume','DeepDark','Amethyst','SetGenerateOverlapEvents','CanCharacterStepUpOn','SetWalkableSlopeOverride',
 'DungeonsNavModifierComponent','NavArea_Null','RuntimeGeneration','SetGeometryGatheringMode','OnNavigationBoundsUpdated',
 'UpdateSceneComponentNavMesh','SightPerceptionRadius','AggroEventRadius','LineOfSightDirectionalCone',
 'PerceptionDelayUntilAggressive','SWPerceptionComponent','AdditionalHostiles','AISenseConfig_Sight','ReportNoiseEvent',
 'AIStateComponent','GetPreferredHostileTarget','TryComputeDetourWaypoint','GrantNextProgressionGear',
 'EnsureTalismansEquipped','SpawnAndEquipItem','SetItemStackCount','NS_GenericMobSpawn','RGP046_','RGAR046_',
 'RGKZ046_','RGAI046_','RGC046_','RGBD046_','FindLanding','HalfWidth','HalfDepth','MI_StoneBlock','DiscardLateSpawn'
)
$negative = @('RiftCircuit8','LoadLevelInstance','StartCameraFade','RiftTransitionOverlay','RiftCage','OpenLevel',
 'GiveAbility','ActivateQuest','AbandonQuest','SendInput','TrySalvageItems','RGP045_','RGP044_','RGP043_','RGP042_','ArenaEnemyHardRadius')
$dir = New-Item -ItemType Directory -Path $work
try {
    & $Retoc unpack $pak $work
    if ($LASTEXITCODE) { throw 'retoc unpack failed' }
    $chunks = @(Get-ChildItem -LiteralPath $work -File -Recurse)
    if (!$chunks.Count) { throw 'No package chunks' }
    $text = ($chunks | ForEach-Object { [Text.Encoding]::ASCII.GetString([IO.File]::ReadAllBytes($_.FullName)) }) -join '|'
    $errors = @()
    $lines = @("UNPACK_ASSETS_COUNT=$($chunks.Count)")
    foreach ($term in $positive + $negative) {
        $found = $text.Contains($term)
        $expected = $positive -contains $term
        if ($found -ne $expected) { $errors += $term }
        $lines += "$($expected.ToString().ToUpperInvariant())_CHECK $term = $found"
    }
    $lines += "AUDIT_FAILURES=$($errors.Count)"
    $lines | Set-Content -LiteralPath $report -Encoding UTF8
    if ($errors.Count) { throw "Unexpected package symbols: $errors" }
    "PASS $($positive.Count+$negative.Count) package symbol checks in $($chunks.Count) chunks"
} finally {
    if ($dir.FullName -eq [IO.Path]::GetFullPath($work) -and $dir.Parent.FullName -eq [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\')) {
        Remove-Item -LiteralPath $dir.FullName -Recurse -Force
    }
}
