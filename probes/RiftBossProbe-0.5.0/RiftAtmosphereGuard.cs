using System.Collections.Generic;
using NeoRune;
using UE.CoreUObject;
using UE.Engine;
using UE.WorldLightRig;

namespace RiftBossProbe;

/// <summary>055 · 6-sided void enclosure audit & tracked lighting/post-process volume isolation guard.</summary>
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

    public static bool ValidateLayerSeparation(double floorZ, double starZ, double fogZ, double killZ)
    {
        return (starZ - floorZ) >= MinLayerSpacingCm && (fogZ - starZ) >= MinLayerSpacingCm && (killZ - fogZ) >= MinLayerSpacingCm;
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

    public bool ApplyLighting(UObject ctx, FVector center, int roomSlot)
    {
        EnsureInit();
        ClearAllLighting(false);
        bool isBoss = roomSlot == 4 || roomSlot == 8;
        string preset = isBoss ? "SW.Lighting.DeepDark" : "SW.Lighting.DeepDark.Amethyst";
        float weight = isBoss ? BossBlendWeight : NormalBlendWeight;
        float vig = isBoss ? 0.34f : 0.28f;
        if (vig > MaxVignetteIntensity) vig = MaxVignetteIntensity;

        bool applied = false;
        var lv = World.Spawn(ctx, Unreal.ClassOf<ABlendableLightingVolume>(), center) as ABlendableLightingVolume;
        if (lv != null && UKismetSystemLibrary.IsValid(lv))
        {
            lv.bUnbound = true; lv.Priority = 1000f; lv.BlendWeight = weight; lv.BlendRadius = 0f;
            lv.AreaPreset = GameUI.Tag(preset); lv.bEnabled = true;
            TrackedLightingVolumes.Add(lv);
            applied = true;
        }
        var pv = World.Spawn(ctx, Unreal.ClassOf<APostProcessVolume>(), center) as APostProcessVolume;
        if (pv != null && UKismetSystemLibrary.IsValid(pv))
        {
            pv.bUnbound = true; pv.Priority = 950f; pv.BlendWeight = PostProcessBlendWeight;
            var pp = pv.Settings; pp.bOverride_VignetteIntensity = true; pp.VignetteIntensity = vig;
            pv.Settings = pp; pv.bEnabled = true;
            TrackedPostVolumes.Add(pv);
        }
        LightingActive = applied;
        ActivePresetTag = applied ? preset : "none";
        LastLightingBlendWeight = weight;
        LastVignetteIntensity = vig;
        if (applied) ApplyCycles++;
        return applied;
    }

    public int ClearAllLighting(bool countExit)
    {
        EnsureInit();
        int n = 0;
        for (int i = 0; i < TrackedLightingVolumes.Count; i++) { var v = TrackedLightingVolumes[i]; if (v != null && UKismetSystemLibrary.IsValid(v)) { v.bEnabled = false; v.K2_DestroyActor(); n++; } }
        TrackedLightingVolumes.Clear();
        for (int i = 0; i < TrackedPostVolumes.Count; i++) { var p = TrackedPostVolumes[i]; if (p != null && UKismetSystemLibrary.IsValid(p)) { p.bEnabled = false; p.K2_DestroyActor(); n++; } }
        TrackedPostVolumes.Clear();
        LightingActive = false;
        ActivePresetTag = "none";
        if (countExit) CleanExitCycles++;
        return n;
    }

    public int ActiveVolumeCount()
    {
        EnsureInit();
        int c = 0;
        for (int i = 0; i < TrackedLightingVolumes.Count; i++) if (TrackedLightingVolumes[i] != null && UKismetSystemLibrary.IsValid(TrackedLightingVolumes[i]) && TrackedLightingVolumes[i].bEnabled) c++;
        for (int i = 0; i < TrackedPostVolumes.Count; i++) if (TrackedPostVolumes[i] != null && UKismetSystemLibrary.IsValid(TrackedPostVolumes[i]) && TrackedPostVolumes[i].bEnabled) c++;
        return c;
    }

    public string BuildTelemetryMarker(string sessionKey, int runNo, int snapCount)
    {
        EnsureInit();
        return "RGATM047_" + sessionKey + "_" + runNo + "_app" + ApplyCycles + "_exit" + CleanExitCycles + "_encl" + EnclosureBlocksAudited + "_ceil" + CeilingCapCount + "_viol" + CollisionAuditViolations + "_act" + ActiveVolumeCount() + "_cam" + snapCount + ".png";
    }
}
