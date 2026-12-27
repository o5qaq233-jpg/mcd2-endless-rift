$ErrorActionPreference = 'Stop'
$probeDir = Resolve-Path "$PSScriptRoot/../probes/RiftBossProbe-0.4.7"

function Read-SourceFile([string]$name) {
    return Get-Content -LiteralPath (Join-Path $probeDir $name) -Raw -Encoding UTF8
}

$src = ""
$src += (Read-SourceFile "RiftAtmosphereGuard.cs") + "`n"
$src += (Read-SourceFile "RiftHudFormatter.cs") + "`n"
$src += (Read-SourceFile "RiftFeedbackDirector.cs") + "`n"
$src = $src -replace '(?m)^using .*\r?\n', ''
$src = $src -replace '(?m)^namespace RiftBossProbe;\r?\n', ''

# Also verify canonical lowercase Spicewood paths in 0.4.7 ModActor.cs & RiftFeedbackDirector.cs
$modActorRaw = Read-SourceFile "ModActor.cs"
$fbRaw = Read-SourceFile "RiftFeedbackDirector.cs"
if ($modActorRaw -cmatch '/Game/Spicewood/Audio/Wwise/Events/SpiceWood/' -or $fbRaw -cmatch 'SpiceWood/') {
    throw "CASING_BUG_FOUND: uppercase SpiceWood audio path still present"
}
$arenaRaw = Read-SourceFile "RiftArenaBuilder.cs"
if ($arenaRaw -notmatch 'floorZ \+ 11500\.0') {
    throw "MISSING_CEILING_CAP: 055 ceiling cap not found in RiftArenaBuilder.cs"
}

$stubs = @'
using System;
using System.Collections.Generic;

public class UObject { public bool Alive = true; }
public class UClass { public Type ClrType; }
public struct FVector { public double X; public double Y; public double Z; }
public struct FRotator { public double Pitch; public double Yaw; public double Roll; }
public struct FName { public string Value; public static implicit operator FName(string s) { return new FName { Value = s }; } }
public struct FGameplayTag { public FName TagName; }
public struct FGameplayCueParameters { public FGameplayTag OriginalTag; }
public enum ECollisionEnabled { NoCollision = 0, QueryOnly = 1, PhysicsOnly = 2, QueryAndPhysics = 3 }
public enum ENCPoolMethod { None = 0 }

public class UActorComponent : UObject
{
    public bool Active = true;
    public bool Destroyed = false;
    public void Deactivate() { Active = false; }
    public void K2_DestroyComponent(UObject o) { Destroyed = true; Alive = false; }
}
public class UStaticMeshComponent : UActorComponent
{
    public ECollisionEnabled Collision = ECollisionEnabled.QueryAndPhysics;
    public bool bGenerateOverlapEvents = true;
    public bool bCanEverAffectNavigation = true;
    public bool CastShadow = true;
    public void SetCollisionEnabled(ECollisionEnabled c) { Collision = c; }
    public void SetCollisionProfileName(string n, bool u) {}
    public void SetGenerateOverlapEvents(bool v) { bGenerateOverlapEvents = v; }
    public void SetCastShadow(bool v) { CastShadow = v; }
    public void SetAffectDynamicIndirectLighting(bool v) {}
    public void SetAffectDistanceFieldLighting(bool v) {}
    public void SetCullDistance(float v) {}
}
public class AActor : UObject
{
    public FVector Location;
    public void K2_DestroyActor() { Alive = false; }
}
public class AStaticMeshActor : AActor
{
    public UStaticMeshComponent StaticMeshComponent = new UStaticMeshComponent();
}
public class ABlendableLightingVolume : AActor
{
    public bool bUnbound;
    public float Priority;
    public float BlendWeight;
    public float BlendRadius;
    public FGameplayTag AreaPreset;
    public bool bEnabled;
}
public struct FPostProcessSettings
{
    public bool bOverride_VignetteIntensity;
    public float VignetteIntensity;
}
public class APostProcessVolume : AActor
{
    public bool bUnbound;
    public float Priority;
    public float BlendWeight;
    public FPostProcessSettings Settings;
    public bool bEnabled;
}
public class UNiagaraSystem : UObject {}
public class UNiagaraComponent : UActorComponent {}
public class UAkAudioEvent : UObject {}

public static class UKismetSystemLibrary
{
    public static bool IsValid(UObject o) { return o != null && o.Alive; }
}
public static class Unreal
{
    public static bool MissingAssetsMode = false;
    public static UClass ClassOf<T>() { return new UClass { ClrType = typeof(T) }; }
    public static T ObjectAt<T>(string path) where T : UObject, new()
    {
        if (MissingAssetsMode) return null;
        return new T();
    }
}
public static class GameUI
{
    public static FGameplayTag Tag(string s) { return new FGameplayTag { TagName = s }; }
}
public static class World
{
    public static AActor Spawn(UObject ctx, UClass cls, FVector loc)
    {
        var a = Activator.CreateInstance(cls.ClrType) as AActor;
        if (a != null) a.Location = loc;
        return a;
    }
}
public static class UGameplayCueFunctionLibrary
{
    public static int CueCalls = 0;
    public static void ExecuteGameplayCueOnActor(AActor a, FGameplayTag t, FGameplayCueParameters p) { CueCalls++; }
}
public static class UNiagaraFunctionLibrary
{
    public static float LastScale = 0f;
    public static int SpawnCalls = 0;
    public static UNiagaraComponent SpawnSystemAtLocation(UObject ctx, UNiagaraSystem sys, FVector loc, FRotator rot, FVector scale, bool autoDestroy, bool autoActivate, ENCPoolMethod pool, bool preCull)
    {
        SpawnCalls++;
        LastScale = (float)scale.X;
        return new UNiagaraComponent();
    }
}
public static class UMSAudioStatics
{
    public static int NextPlayingId = 100;
    public static int PostCalls = 0;
    public static int StopCalls = 0;
    public static int PostEventAtLocation(UObject ctx, UAkAudioEvent ev, FGameplayTag cat, FVector loc, FRotator rot)
    {
        PostCalls++;
        return ++NextPlayingId;
    }
    public static void StopPlayingID(int id, AActor actor, float fade)
    {
        StopCalls++;
    }
}
'@

$harness = @'
public static class TestRunner055_057_064
{
    static void Assert(bool cond, string msg) { if (!cond) throw new Exception("ASSERT_FAIL: " + msg); }

    public static string RunAll()
    {
        var ctx = new UObject();
        var center = new FVector { X = 0, Y = 0, Z = 9500 };

        // === 055 RiftAtmosphereGuard ===
        Assert(RiftAtmosphereGuard.ValidateLayerSeparation(9500 - 1650, 9500 - 1500, 9500 - 960, 9500 - 780), "055 staggered Z layers >= 150cm apart");
        Assert(!RiftAtmosphereGuard.ValidateLayerSeparation(9500 - 1650, 9500 - 1620, 9500 - 960, 9500 - 780), "055 close layers rejected");

        var atm = new RiftAtmosphereGuard();
        var blk = new AStaticMeshActor();
        Assert(atm.AuditBackdropBlock(blk, true), "055 ceiling block audited non-colliding");
        Assert(blk.StaticMeshComponent.Collision == ECollisionEnabled.NoCollision, "055 backdrop NoCollision");
        Assert(!blk.StaticMeshComponent.bCanEverAffectNavigation, "055 backdrop no nav");
        Assert(atm.CeilingCapCount == 1 && atm.CollisionAuditViolations == 0, "055 ceiling cap counted");

        // Enter/exit 3 consecutive cycles -> zero lingering volumes & vignette capped
        for (int i = 0; i < 3; i++)
        {
            Assert(atm.ApplyLighting(ctx, center, i == 2 ? 8 : 1), "055 apply lighting cycle " + i);
            Assert(atm.LightingActive, "055 lighting active");
            Assert(atm.LastVignetteIntensity <= RiftAtmosphereGuard.MaxVignetteIntensity, "055 vignette capped for telegraph visibility");
            Assert(atm.ActiveVolumeCount() == 2, "055 exactly 1 light + 1 post volume active");
            int cleared = atm.ClearAllLighting(true);
            Assert(cleared == 2, "055 cleared both volumes on exit");
            Assert(atm.ActiveVolumeCount() == 0 && !atm.LightingActive, "055 zero residue after exit");
        }
        Assert(atm.CleanExitCycles == 3, "055 3 clean exit cycles recorded");
        string atmMarker = atm.BuildTelemetryMarker("sess", 1, 2);
        Assert(atmMarker.Contains("RGATM047_sess_1_app3_exit3_") && atmMarker.Contains("_act0_"), "055 telemetry format");

        // === 057 RiftHudFormatter ===
        var hud = new RiftHudFormatter();
        // Normal room: hides countdown, default hides debug info (2 lines only)
        string normalText = hud.FormatCombatHud(1, 8, 1, "R1-EmberGate", false, false, 45, false, false, 1, 2, 4, 4, 150000, 1, 1.25f, 0, false, "normal-skirmish", "Observing", "✦ 敌群刷出预警");
        Assert(!normalText.Contains("秒"), "057 normal room must hide irrelevant countdown");
        Assert(!normalText.Contains("[DBG]"), "057 debug line hidden by default");
        Assert(normalText.Contains("15.0万"), "057 large number compact formatting");
        Assert(normalText.Split('\n').Length == 2, "057 compact 2-line layout preserves vanilla HUD space");
        foreach (var ln in normalText.Split('\n')) Assert(ln.Length <= RiftHudFormatter.MaxLineChars, "057 line length clamped");

        // Timed challenge room shows countdown
        string timedText = hud.FormatCombatHud(3, 8, 3, "R3-Challenge", false, true, 30, false, false, 1, 1, 3, 5, 12, 1, 1.0f, 2, false, "risk-hazard", "Observing", "");
        Assert(timedText.Contains("30秒"), "057 timed challenge displays countdown");

        // Boss room shows boss objective + debug toggle shows 3rd line independently
        hud.ShowDebugInfo = true;
        string bossText = hud.FormatCombatHud(8, 8, 8, "R8-FinalBossCore", true, false, -1, false, false, 1, 1, 1, 1, 999999999, 1, 2.5f, 7, false, "final-boss", "Observing", "");
        Assert(bossText.Contains("击败终局首领") && bossText.Contains("9亿+") && bossText.Contains("[DBG]"), "057 boss objective + huge int + debug toggle");

        // Panel re-enter tracking: never duplicates
        hud.RecordPanelOpened();
        hud.RecordPanelClosed();
        hud.RecordPanelOpened();
        Assert(hud.ActivePanelCount == 1 && hud.OpenCalls == 2 && hud.CloseCalls == 1, "057 single active panel invariant");

        // === 064 RiftFeedbackDirector ===
        var fb = new RiftFeedbackDirector();
        Unreal.MissingAssetsMode = false;
        UGameplayCueFunctionLibrary.CueCalls = 0;
        UNiagaraFunctionLibrary.SpawnCalls = 0;
        UMSAudioStatics.PostCalls = 0;
        UMSAudioStatics.StopCalls = 0;

        // Deduplication: same EventKey triggers once
        Assert(fb.TriggerSpawn(ctx, new AActor(), center, false, "r1_w1_m0", 10.0), "064 first spawn triggers");
        Assert(!fb.TriggerSpawn(ctx, new AActor(), center, false, "r1_w1_m0", 10.5), "064 duplicate spawn key skipped");
        Assert(fb.DedupSkipped == 1 && fb.SpawnTriggered == 1, "064 dedup counter");
        Assert(UNiagaraFunctionLibrary.LastScale <= 0.92f, "064 low-profile telegraph scale");

        // Multi-mob burst concurrency cap (4 distinct spawns in rapid succession)
        fb.TriggerSpawn(ctx, new AActor(), center, false, "r1_w1_m1", 10.05); // within min interval -> throttled
        fb.TriggerSpawn(ctx, new AActor(), center, false, "r1_w1_m2", 10.25);
        fb.TriggerSpawn(ctx, new AActor(), center, false, "r1_w1_m3", 10.50);
        fb.TriggerSpawn(ctx, new AActor(), center, false, "r1_w1_m4", 10.70); // hits MaxConcurrentVfx/Audio cap
        Assert(fb.ThrottledSkipped >= 2, "064 burst concurrency throttled");
        Assert(fb.ActiveVfx.Count <= RiftFeedbackDirector.MaxConcurrentVfx, "064 VFX concurrency capped at 3");
        Assert(fb.ActivePlayingIds.Count <= RiftFeedbackDirector.MaxConcurrentAudio, "064 audio concurrency capped at 3");

        // Kill, Upgrade, Teleport distinct events
        Assert(fb.TriggerKill(ctx, center, true, "k_boss_r4", 12.0), "064 kill triggers");
        Assert(fb.LastVisualCue.Contains("首领已击破"), "064 kill visual cue");
        Assert(fb.TriggerUpgrade(ctx, center, "雷链强化", "u_r4_p1", 13.0), "064 upgrade triggers");
        Assert(fb.LastVisualCue.Contains("强化生效"), "064 upgrade visual cue");
        Assert(fb.TriggerTeleport(ctx, center, true, "tp_r5", 14.0), "064 teleport triggers");
        Assert(fb.LastVisualCue.Contains("裂隙传送"), "064 teleport visual cue");

        // Muted mode preserves visual cue & skips audio
        int postBeforeMute = UMSAudioStatics.PostCalls;
        fb.MuteAudio = true;
        Assert(fb.TriggerUpgrade(ctx, center, "静音强化", "u_mute", 15.0), "064 muted upgrade still fires visual");
        Assert(UMSAudioStatics.PostCalls == postBeforeMute, "064 mute suppresses audio post");
        Assert(fb.LastVisualCue.Contains("静音强化"), "064 mute keeps visual cue");

        // Missing asset graceful fallback
        fb.MuteAudio = false;
        Unreal.MissingAssetsMode = true;
        int degBefore = fb.DegradedFallbacks;
        Assert(fb.TriggerTeleport(ctx, center, false, "tp_missing_asset", 16.5), "064 missing asset still succeeds via fallback");
        Assert(fb.DegradedFallbacks > degBefore, "064 degraded fallback recorded");
        Unreal.MissingAssetsMode = false;

        // Room change / exit stops all active VFX & playing audio IDs cleanly
        int stopped = fb.StopAllFeedback(ctx);
        Assert(stopped > 0 && fb.ActiveVfx.Count == 0 && fb.ActivePlayingIds.Count == 0 && UMSAudioStatics.StopCalls > 0, "064 stop clears all VFX and playing IDs");
        string fbMarker = fb.BuildTelemetryMarker("sess", 1);
        Assert(fbMarker.Contains("RGFB047_sess_1_"), "064 telemetry format");

        return "AUTO_047_VISUAL_HUD_FEEDBACK_OK";
    }
}
'@

$fullCode = $stubs + "`n" + $src + "`n" + $harness
Add-Type -TypeDefinition $fullCode -Language CSharp
$res = [TestRunner055_057_064]::RunAll()
Write-Host $res
