using System;
using System.Collections.Generic;
using NeoRune;
using UE.AkAudio;
using UE.CoreUObject;
using UE.Engine;
using UE.GameplayAbilities;
using UE.MSAudioRuntime;
using UE.Niagara;

namespace RiftBossProbe;

/// <summary>
/// 064 · Distinct Audio-Visual Feedback Director for Spawn, Kill, Upgrade, and Teleport.
/// Ensures:
/// 1) Per-event deduplication (each EventKey triggers once) + multi-mob concurrency cap & throttle.
/// 2) Low-profile ground spawn telegraph scale (<=0.92) so attack ranges stay clear; muted mode retains visual cues.
/// 3) Canonical lowercase /Game/Spicewood/Audio/... paths (fixes 003 SpiceWood casing issue), graceful fallback when assets are missing, and complete stop/cleanup on room change or exit.
/// </summary>
public class RiftFeedbackDirector : UObject
{
    public const int MaxConcurrentVfx = 3;
    public const int MaxConcurrentAudio = 3;
    public const double SpawnMinIntervalSec = 0.18;
    public const double KillMinIntervalSec = 0.14;
    public const double UpgradeMinIntervalSec = 0.25;
    public const double TeleportMinIntervalSec = 0.25;
    public const double ConcurrencyWindowSec = 0.75;

    // Canonical 1.2.2.0 paths (verified by 003 index: lowercase "Spicewood")
    public const string SpawnVfxPath = "/Game/Spicewood/FX/Mob/NS_GenericMobSpawn.NS_GenericMobSpawn";
    public const string SpawnSfxMediumPath = "/Game/Spicewood/Audio/Wwise/Events/Spicewood/Mobs/Mob_spawn/Spawn/sfx_mob_spawn_medium_Play.sfx_mob_spawn_medium_Play";
    public const string SpawnSfxLargePath = "/Game/Spicewood/Audio/Wwise/Events/Spicewood/Mobs/Mob_spawn/Spawn/sfx_mob_spawn_large_Play.sfx_mob_spawn_large_Play";
    public const string UpgradeSfxPath = "/Game/Spicewood/Audio/Wwise/Events/Spicewood/UI/UI_Inventory/sfx_item_swordPlace_Play.sfx_item_swordPlace_Play";
    public const string KillSfxPath = "/Game/Spicewood/Audio/Wwise/Events/Spicewood/Mobs/Mob_spawn/Spawn/sfx_mob_spawn_medium_Play.sfx_mob_spawn_medium_Play";
    public const string TeleportSfxPath = "/Game/Spicewood/Audio/Wwise/Events/Spicewood/Mobs/Mob_spawn/Spawn/sfx_mob_spawn_large_Play.sfx_mob_spawn_large_Play";

    public bool MuteAudio;
    public List<string> TriggeredEventKeys;
    public List<UNiagaraComponent> ActiveVfx;
    public List<int> ActivePlayingIds;
    public List<double> RecentAudioTimes;

    public double LastSpawnTime;
    public double LastKillTime;
    public double LastUpgradeTime;
    public double LastTeleportTime;

    public int SpawnTriggered;
    public int KillTriggered;
    public int UpgradeTriggered;
    public int TeleportTriggered;
    public int DedupSkipped;
    public int ThrottledSkipped;
    public int DegradedFallbacks;
    public int StoppedCount;
    public float LastVolumeScale;
    public string LastVisualCue;

    void EnsureInit()
    {
        if (TriggeredEventKeys == null) TriggeredEventKeys = new List<string>();
        if (ActiveVfx == null) ActiveVfx = new List<UNiagaraComponent>();
        if (ActivePlayingIds == null) ActivePlayingIds = new List<int>();
        if (RecentAudioTimes == null) RecentAudioTimes = new List<double>();
        if (LastVisualCue == null) LastVisualCue = "";
    }

    bool TryRegisterKey(string eventKey)
    {
        EnsureInit();
        if (eventKey == null || eventKey == "") return true;
        if (TriggeredEventKeys.Contains(eventKey))
        {
            DedupSkipped++;
            return false;
        }
        TriggeredEventKeys.Add(eventKey);
        return true;
    }

    void PruneConcurrency(double now)
    {
        EnsureInit();
        for (int i = RecentAudioTimes.Count - 1; i >= 0; i--)
        {
            if (now - RecentAudioTimes[i] > ConcurrencyWindowSec) RecentAudioTimes.RemoveAt(i);
        }
        for (int i = ActiveVfx.Count - 1; i >= 0; i--)
        {
            var c = ActiveVfx[i];
            if (c == null || !UKismetSystemLibrary.IsValid(c)) ActiveVfx.RemoveAt(i);
        }
    }

    UAkAudioEvent LoadAudioByKind(int audioKind)
    {
        if (audioKind == 1) return Unreal.ObjectAt<UAkAudioEvent>(SpawnSfxLargePath);
        if (audioKind == 2) return Unreal.ObjectAt<UAkAudioEvent>(UpgradeSfxPath);
        if (audioKind == 3) return Unreal.ObjectAt<UAkAudioEvent>(KillSfxPath);
        if (audioKind == 4) return Unreal.ObjectAt<UAkAudioEvent>(TeleportSfxPath);
        return Unreal.ObjectAt<UAkAudioEvent>(SpawnSfxMediumPath);
    }

    bool TryPostManagedAudio(UObject ctx, int audioKind, string categoryTag, FVector loc, double now)
    {
        if (MuteAudio)
        {
            LastVolumeScale = 0f;
            return false;
        }
        PruneConcurrency(now);
        if (RecentAudioTimes.Count >= MaxConcurrentAudio)
        {
            ThrottledSkipped++;
            LastVolumeScale = 0.45f;
            return false;
        }
        var ev = LoadAudioByKind(audioKind);
        if (ev == null)
        {
            DegradedFallbacks++;
            return false;
        }
        int playingId = UMSAudioStatics.PostEventAtLocation(ctx, ev, GameUI.Tag(categoryTag), loc, new FRotator());
        if (playingId > 0) ActivePlayingIds.Add(playingId);
        RecentAudioTimes.Add(now);
        // Step down effective density curve as concurrency rises
        LastVolumeScale = RecentAudioTimes.Count <= 1 ? 1.0f : (RecentAudioTimes.Count == 2 ? 0.75f : 0.55f);
        return true;
    }

    bool TrySpawnManagedVfx(UObject ctx, FVector loc, float scale, double now)
    {
        PruneConcurrency(now);
        if (ActiveVfx.Count >= MaxConcurrentVfx)
        {
            // Keep visual readability uncluttered when many mobs spawn together
            ThrottledSkipped++;
            return false;
        }
        var sys = Unreal.ObjectAt<UNiagaraSystem>(SpawnVfxPath);
        if (sys == null)
        {
            DegradedFallbacks++;
            return false;
        }
        float clamped = scale > 0.92f ? 0.92f : (scale < 0.45f ? 0.45f : scale);
        var comp = UNiagaraFunctionLibrary.SpawnSystemAtLocation(
            ctx, sys, loc, new FRotator(),
            new FVector { X = clamped, Y = clamped, Z = clamped },
            true, true, ENCPoolMethod.None, true);
        if (comp != null && UKismetSystemLibrary.IsValid(comp))
        {
            ActiveVfx.Add(comp);
            return true;
        }
        DegradedFallbacks++;
        return false;
    }

    public bool TriggerSpawn(UObject ctx, AActor mob, FVector loc, bool isBoss, string eventKey, double now)
    {
        EnsureInit();
        if (!TryRegisterKey("sp:" + eventKey)) return false;

        bool canEmitFull = (now - LastSpawnTime >= SpawnMinIntervalSec) || LastSpawnTime <= 0.0;
        if (canEmitFull) LastSpawnTime = now;
        else ThrottledSkipped++;

        if (mob != null && UKismetSystemLibrary.IsValid(mob))
        {
            var cueTag = GameUI.Tag("GameplayCue.SW.HandleOnSpawnEffects");
            UGameplayCueFunctionLibrary.ExecuteGameplayCueOnActor(mob, cueTag, new FGameplayCueParameters { OriginalTag = cueTag });
        }

        // Low-scale ground telegraph so melee/ranged attack area is never obscured
        if (canEmitFull)
        {
            TrySpawnManagedVfx(ctx, loc, isBoss ? 0.90f : 0.78f, now);
            TryPostManagedAudio(ctx, isBoss ? 1 : 0, "SW.Audio.Category.Mob.Hostile.Type1.Spawn", loc, now);
        }
        LastVisualCue = isBoss ? "✦ 首领降临预警" : "✦ 敌群刷出预警";
        SpawnTriggered++;
        return true;
    }

    public bool TriggerKill(UObject ctx, FVector loc, bool isBoss, string eventKey, double now)
    {
        EnsureInit();
        if (!TryRegisterKey("kl:" + eventKey)) return false;

        bool canEmit = (now - LastKillTime >= KillMinIntervalSec) || LastKillTime <= 0.0;
        if (canEmit) LastKillTime = now;
        else ThrottledSkipped++;

        if (canEmit)
        {
            TrySpawnManagedVfx(ctx, loc, isBoss ? 0.88f : 0.65f, now);
            TryPostManagedAudio(ctx, 3, "SW.Audio.Category.Mob.Hostile.Type1.Spawn", loc, now);
        }
        LastVisualCue = isBoss ? "✦ 首领已击破" : "✦ 敌方击杀";
        KillTriggered++;
        return true;
    }

    public bool TriggerUpgrade(UObject ctx, FVector loc, string label, string eventKey, double now)
    {
        EnsureInit();
        if (!TryRegisterKey("up:" + eventKey)) return false;

        bool canEmit = (now - LastUpgradeTime >= UpgradeMinIntervalSec) || LastUpgradeTime <= 0.0;
        if (canEmit) LastUpgradeTime = now;
        else ThrottledSkipped++;

        if (canEmit)
        {
            TrySpawnManagedVfx(ctx, loc, 0.72f, now);
            TryPostManagedAudio(ctx, 2, "SW.Audio.Category.UI", loc, now);
        }
        LastVisualCue = "✦ 强化生效：" + (label != null && label != "" ? label : "构筑提升");
        UpgradeTriggered++;
        return true;
    }

    public bool TriggerTeleport(UObject ctx, FVector loc, bool enteringRift, string eventKey, double now)
    {
        EnsureInit();
        if (!TryRegisterKey("tp:" + eventKey)) return false;

        bool canEmit = (now - LastTeleportTime >= TeleportMinIntervalSec) || LastTeleportTime <= 0.0;
        if (canEmit) LastTeleportTime = now;
        else ThrottledSkipped++;

        if (canEmit)
        {
            TrySpawnManagedVfx(ctx, loc, 0.85f, now);
            TryPostManagedAudio(ctx, 4, "SW.Audio.Category.Mob.Hostile.Type1.Spawn", loc, now);
        }
        LastVisualCue = enteringRift ? "✦ 裂隙传送抵达" : "✦ 已安全传回主世界";
        TeleportTriggered++;
        return true;
    }

    public int StopAllFeedback(UObject ctx)
    {
        EnsureInit();
        int stopped = 0;
        for (int i = 0; i < ActiveVfx.Count; i++)
        {
            var c = ActiveVfx[i];
            if (c != null && UKismetSystemLibrary.IsValid(c))
            {
                c.Deactivate();
                c.K2_DestroyComponent(ctx);
                stopped++;
            }
        }
        ActiveVfx.Clear();

        for (int i = 0; i < ActivePlayingIds.Count; i++)
        {
            int pid = ActivePlayingIds[i];
            if (pid > 0)
            {
                UMSAudioStatics.StopPlayingID(pid, null, 0.1f);
                stopped++;
            }
        }
        ActivePlayingIds.Clear();
        RecentAudioTimes.Clear();
        TriggeredEventKeys.Clear();
        LastVisualCue = "";
        StoppedCount += stopped;
        return stopped;
    }

    public string BuildTelemetryMarker(string sessionKey, int runNo)
    {
        EnsureInit();
        return "RGFB047_" + sessionKey + "_" + runNo.ToString() +
            "_sp" + SpawnTriggered.ToString() +
            "_kl" + KillTriggered.ToString() +
            "_up" + UpgradeTriggered.ToString() +
            "_tp" + TeleportTriggered.ToString() +
            "_dedup" + DedupSkipped.ToString() +
            "_thr" + ThrottledSkipped.ToString() +
            "_deg" + DegradedFallbacks.ToString() +
            "_stop" + StoppedCount.ToString() +
            "_mute" + (MuteAudio ? "1" : "0") + ".png";
    }
}
