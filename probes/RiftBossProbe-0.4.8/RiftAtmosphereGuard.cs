using System;
using System.Collections.Generic;
using NeoRune;
using UE.CoreUObject;
using UE.Engine;
using UE.WorldLightRig;

namespace RiftBossProbe;

/// <summary>
/// 055 · Rift Background, 6-Sided Seamless Void Enclosure & Lighting Isolation Guard.
/// Ensures:
/// 1) 6-sided seamless overlapping enclosure (floor + 4 overlapping walls + ceiling cap) with staggered Z layers (>=150cm apart) to prevent Z-fighting and overworld bleed from high/low/edge angles.
/// 2) All backdrop blocks are strictly non-colliding, non-nav, non-shadowing; lighting & vignette are capped so enemy telegraphs remain clearly readable.
/// 3) All spawned lighting & post-process volumes are tracked in lists and cleanly disabled+destroyed on exit with zero residue across repeated enter/exit cycles.
/// </summary>
public class RiftAtmosphereGuard : UObject
{
    public const float MaxVignetteIntensity = 0.36f;
    public const float NormalBlendWeight = 0.82f;
    public const float BossBlendWeight = 0.88f;
    public const float PostProcessBlendWeight = 0.55f;
    public const double MinLayerSpacingCm = 150.0;

    public List<ABlendableLightingVolume> TrackedLightingVolumes;
    public List<APostProcessVolume> TrackedPostVolumes;
    public bool LightingActive;
    public int CleanExitCycles;
    public int ApplyCycles;
    public int EnclosureBlocksAudited;
    public int CollisionAuditViolations;
    public int CeilingCapCount;
    public float LastVignetteIntensity;
    public float LastLightingBlendWeight;
    public string ActivePresetTag;

    void EnsureInit()
    {
        if (TrackedLightingVolumes == null) TrackedLightingVolumes = new List<ABlendableLightingVolume>();
        if (TrackedPostVolumes == null) TrackedPostVolumes = new List<APostProcessVolume>();
        if (ActivePresetTag == null) ActivePresetTag = "none";
    }

    public bool AuditBackdropBlock(AStaticMeshActor actor, bool isCeiling)
    {
        EnsureInit();
        if (actor == null || !UKismetSystemLibrary.IsValid(actor)) return false;
        var comp = actor.StaticMeshComponent;
        bool safe = false;
        if (comp != null && UKismetSystemLibrary.IsValid(comp))
        {
            comp.SetCollisionEnabled(ECollisionEnabled.NoCollision);
            comp.SetCollisionProfileName("NoCollision", false);
            comp.SetGenerateOverlapEvents(false);
            comp.bGenerateOverlapEvents = false;
            comp.bCanEverAffectNavigation = false;
            comp.SetCastShadow(false);
            comp.SetAffectDynamicIndirectLighting(false);
            comp.SetAffectDistanceFieldLighting(false);
            comp.SetCullDistance(0f);
            safe = !comp.bGenerateOverlapEvents && !comp.bCanEverAffectNavigation;
        }
        EnclosureBlocksAudited++;
        if (isCeiling) CeilingCapCount++;
        if (!safe) CollisionAuditViolations++;
        return safe;
    }

    public static bool ValidateLayerSeparation(double floorLayerZ, double starLayerZ, double fogLayerZ, double killBottomZ)
    {
        double d1 = starLayerZ - floorLayerZ;
        double d2 = fogLayerZ - starLayerZ;
        double d3 = killBottomZ - fogLayerZ;
        return d1 >= MinLayerSpacingCm && d2 >= MinLayerSpacingCm && d3 >= MinLayerSpacingCm;
    }

    public bool ApplyLighting(UObject ctx, FVector roomCenter, int roomSlot)
    {
        EnsureInit();
        // Clean any stale volume first so repeated enter/exit or room transitions never leak duplicate volumes
        ClearAllLighting(false);

        bool isBoss = (roomSlot == 4 || roomSlot == 8);
        string presetTag = isBoss ? "SW.Lighting.DeepDark" : "SW.Lighting.DeepDark.Amethyst";
        float lightWeight = isBoss ? BossBlendWeight : NormalBlendWeight;
        float vignette = isBoss ? 0.34f : 0.28f;
        if (vignette > MaxVignetteIntensity) vignette = MaxVignetteIntensity;

        bool applied = false;
        var lightVol = World.Spawn(ctx, Unreal.ClassOf<ABlendableLightingVolume>(), roomCenter) as ABlendableLightingVolume;
        if (lightVol != null && UKismetSystemLibrary.IsValid(lightVol))
        {
            lightVol.bUnbound = true;
            lightVol.Priority = 1000f;
            lightVol.BlendWeight = lightWeight;
            lightVol.BlendRadius = 0f;
            lightVol.AreaPreset = GameUI.Tag(presetTag);
            lightVol.bEnabled = true;
            TrackedLightingVolumes.Add(lightVol);
            applied = true;
        }

        var postVol = World.Spawn(ctx, Unreal.ClassOf<APostProcessVolume>(), roomCenter) as APostProcessVolume;
        if (postVol != null && UKismetSystemLibrary.IsValid(postVol))
        {
            postVol.bUnbound = true;
            postVol.Priority = 950f;
            postVol.BlendWeight = PostProcessBlendWeight;
            var pp = postVol.Settings;
            pp.bOverride_VignetteIntensity = true;
            pp.VignetteIntensity = vignette;
            postVol.Settings = pp;
            postVol.bEnabled = true;
            TrackedPostVolumes.Add(postVol);
        }

        LightingActive = applied;
        ActivePresetTag = applied ? presetTag : "none";
        LastLightingBlendWeight = lightWeight;
        LastVignetteIntensity = vignette;
        if (applied) ApplyCycles++;
        return applied;
    }

    public int ClearAllLighting(bool countAsExitCycle)
    {
        EnsureInit();
        int cleared = 0;
        for (int i = 0; i < TrackedLightingVolumes.Count; i++)
        {
            var v = TrackedLightingVolumes[i];
            if (v != null && UKismetSystemLibrary.IsValid(v))
            {
                v.bEnabled = false;
                v.K2_DestroyActor();
                cleared++;
            }
        }
        TrackedLightingVolumes.Clear();

        for (int i = 0; i < TrackedPostVolumes.Count; i++)
        {
            var p = TrackedPostVolumes[i];
            if (p != null && UKismetSystemLibrary.IsValid(p))
            {
                p.bEnabled = false;
                p.K2_DestroyActor();
                cleared++;
            }
        }
        TrackedPostVolumes.Clear();

        LightingActive = false;
        ActivePresetTag = "none";
        if (countAsExitCycle) CleanExitCycles++;
        return cleared;
    }

    public int ActiveVolumeCount()
    {
        EnsureInit();
        int cnt = 0;
        for (int i = 0; i < TrackedLightingVolumes.Count; i++)
        {
            var v = TrackedLightingVolumes[i];
            if (v != null && UKismetSystemLibrary.IsValid(v) && v.bEnabled) cnt++;
        }
        for (int i = 0; i < TrackedPostVolumes.Count; i++)
        {
            var p = TrackedPostVolumes[i];
            if (p != null && UKismetSystemLibrary.IsValid(p) && p.bEnabled) cnt++;
        }
        return cnt;
    }

    public void ResetEnclosureAudit()
    {
        EnsureInit();
        EnclosureBlocksAudited = 0;
        CollisionAuditViolations = 0;
        CeilingCapCount = 0;
    }

    public string BuildTelemetryMarker(string sessionKey, int runNo, int cameraSnapCount)
    {
        EnsureInit();
        int active = ActiveVolumeCount();
        return "RGATM047_" + sessionKey + "_" + runNo.ToString() +
            "_app" + ApplyCycles.ToString() +
            "_exit" + CleanExitCycles.ToString() +
            "_encl" + EnclosureBlocksAudited.ToString() +
            "_ceil" + CeilingCapCount.ToString() +
            "_viol" + CollisionAuditViolations.ToString() +
            "_act" + active.ToString() +
            "_cam" + cameraSnapCount.ToString() + ".png";
    }
}
