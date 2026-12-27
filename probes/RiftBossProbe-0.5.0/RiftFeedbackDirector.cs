using System.Collections.Generic;
using NeoRune;
using UE.AkAudio;
using UE.CoreUObject;
using UE.Engine;
using UE.GameplayAbilities;
using UE.MSAudioRuntime;
using UE.Niagara;

namespace RiftBossProbe;

/// <summary>064 · Deduplicated, concurrency-capped audio-visual feedback director with canonical lowercase Spicewood paths.</summary>
public class RiftFeedbackDirector : UObject
{
    public const int MaxConcurrentVfx = 3;
    public const int MaxConcurrentAudio = 3;
    public const double ConcurrencyWindowSec = 0.75;
    public const string SpawnVfxPath = "/Game/Spicewood/FX/Mob/NS_GenericMobSpawn.NS_GenericMobSpawn";
    public const string SpawnSfxMediumPath = "/Game/Spicewood/Audio/Wwise/Events/Spicewood/Mobs/Mob_spawn/Spawn/sfx_mob_spawn_medium_Play.sfx_mob_spawn_medium_Play";
    public const string SpawnSfxLargePath = "/Game/Spicewood/Audio/Wwise/Events/Spicewood/Mobs/Mob_spawn/Spawn/sfx_mob_spawn_large_Play.sfx_mob_spawn_large_Play";
    public const string UpgradeSfxPath = "/Game/Spicewood/Audio/Wwise/Events/Spicewood/UI/UI_Inventory/sfx_item_swordPlace_Play.sfx_item_swordPlace_Play";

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

    bool TryKey(string key)
    {
        EnsureInit();
        if (string.IsNullOrEmpty(key)) return true;
        if (TriggeredEventKeys.Contains(key)) { DedupSkipped++; return false; }
        TriggeredEventKeys.Add(key);
        return true;
    }

    void Prune(double now)
    {
        for (int i = RecentAudioTimes.Count - 1; i >= 0; i--) if (now - RecentAudioTimes[i] > ConcurrencyWindowSec) RecentAudioTimes.RemoveAt(i);
        for (int i = ActiveVfx.Count - 1; i >= 0; i--) if (ActiveVfx[i] == null || !UKismetSystemLibrary.IsValid(ActiveVfx[i])) ActiveVfx.RemoveAt(i);
    }

    void Emit(UObject ctx, FVector loc, float scale, int audioKind, string catTag, double now)
    {
        Prune(now);
        if (ActiveVfx.Count < MaxConcurrentVfx)
        {
            var sys = Unreal.ObjectAt<UNiagaraSystem>(SpawnVfxPath);
            if (sys == null) DegradedFallbacks++;
            else
            {
                float s = scale > 0.92f ? 0.92f : (scale < 0.45f ? 0.45f : scale);
                var c = UNiagaraFunctionLibrary.SpawnSystemAtLocation(ctx, sys, loc, new FRotator(), new FVector { X = s, Y = s, Z = s }, true, true, ENCPoolMethod.None, true);
                if (c != null && UKismetSystemLibrary.IsValid(c)) ActiveVfx.Add(c); else DegradedFallbacks++;
            }
        }
        else ThrottledSkipped++;

        if (MuteAudio) { LastVolumeScale = 0f; return; }
        if (RecentAudioTimes.Count >= MaxConcurrentAudio) { ThrottledSkipped++; LastVolumeScale = 0.45f; return; }
        UAkAudioEvent ev = audioKind == 2
            ? Unreal.ObjectAt<UAkAudioEvent>(UpgradeSfxPath)
            : ((audioKind == 1 || audioKind == 4)
                ? Unreal.ObjectAt<UAkAudioEvent>(SpawnSfxLargePath)
                : Unreal.ObjectAt<UAkAudioEvent>(SpawnSfxMediumPath));
        if (ev == null) { DegradedFallbacks++; return; }
        int pid = UMSAudioStatics.PostEventAtLocation(ctx, ev, GameUI.Tag(catTag), loc, new FRotator());
        if (pid > 0) ActivePlayingIds.Add(pid);
        RecentAudioTimes.Add(now);
        LastVolumeScale = RecentAudioTimes.Count <= 1 ? 1.0f : (RecentAudioTimes.Count == 2 ? 0.75f : 0.55f);
    }

    public bool TriggerSpawn(UObject ctx, AActor mob, FVector loc, bool isBoss, string key, double now)
    {
        if (!TryKey("sp:" + key)) return false;
        if (mob != null && UKismetSystemLibrary.IsValid(mob))
        {
            var ct = GameUI.Tag("GameplayCue.SW.HandleOnSpawnEffects");
            UGameplayCueFunctionLibrary.ExecuteGameplayCueOnActor(mob, ct, new FGameplayCueParameters { OriginalTag = ct });
        }
        if (LastSpawnTime <= 0.0 || now - LastSpawnTime >= 0.18) { LastSpawnTime = now; Emit(ctx, loc, isBoss ? 0.90f : 0.78f, isBoss ? 1 : 0, "SW.Audio.Category.Mob.Hostile.Type1.Spawn", now); }
        else ThrottledSkipped++;
        LastVisualCue = isBoss ? "✦ 首领降临预警" : "✦ 敌群刷出预警";
        SpawnTriggered++;
        return true;
    }

    public bool TriggerKill(UObject ctx, FVector loc, bool isBoss, string key, double now)
    {
        if (!TryKey("kl:" + key)) return false;
        if (LastKillTime <= 0.0 || now - LastKillTime >= 0.14) { LastKillTime = now; Emit(ctx, loc, isBoss ? 0.88f : 0.65f, 3, "SW.Audio.Category.Mob.Hostile.Type1.Spawn", now); }
        else ThrottledSkipped++;
        LastVisualCue = isBoss ? "✦ 首领已击破" : "✦ 敌方击杀";
        KillTriggered++;
        return true;
    }

    public bool TriggerUpgrade(UObject ctx, FVector loc, string label, string key, double now)
    {
        if (!TryKey("up:" + key)) return false;
        if (LastUpgradeTime <= 0.0 || now - LastUpgradeTime >= 0.25) { LastUpgradeTime = now; Emit(ctx, loc, 0.72f, 2, "SW.Audio.Category.UI", now); }
        else ThrottledSkipped++;
        LastVisualCue = "✦ 强化生效：" + (!string.IsNullOrEmpty(label) ? label : "构筑提升");
        UpgradeTriggered++;
        return true;
    }

    public bool TriggerTeleport(UObject ctx, FVector loc, bool entering, string key, double now)
    {
        if (!TryKey("tp:" + key)) return false;
        if (LastTeleportTime <= 0.0 || now - LastTeleportTime >= 0.25) { LastTeleportTime = now; Emit(ctx, loc, 0.85f, 4, "SW.Audio.Category.Mob.Hostile.Type1.Spawn", now); }
        else ThrottledSkipped++;
        LastVisualCue = entering ? "✦ 裂隙传送抵达" : "✦ 已安全传回主世界";
        TeleportTriggered++;
        return true;
    }

    public int StopAllFeedback(UObject ctx)
    {
        EnsureInit();
        int n = 0;
        for (int i = 0; i < ActiveVfx.Count; i++) { var c = ActiveVfx[i]; if (c != null && UKismetSystemLibrary.IsValid(c)) { c.Deactivate(); c.K2_DestroyComponent(ctx); n++; } }
        ActiveVfx.Clear();
        for (int i = 0; i < ActivePlayingIds.Count; i++) if (ActivePlayingIds[i] > 0) { UMSAudioStatics.StopPlayingID(ActivePlayingIds[i], null, 0.1f); n++; }
        ActivePlayingIds.Clear(); RecentAudioTimes.Clear(); TriggeredEventKeys.Clear();
        LastVisualCue = ""; StoppedCount += n;
        return n;
    }

    public string BuildTelemetryMarker(string sess, int runNo)
    {
        EnsureInit();
        return "RGFB047_" + sess + "_" + runNo + "_sp" + SpawnTriggered + "_kl" + KillTriggered + "_up" + UpgradeTriggered + "_tp" + TeleportTriggered + "_dedup" + DedupSkipped + "_thr" + ThrottledSkipped + "_deg" + DegradedFallbacks + "_stop" + StoppedCount + "_mute" + (MuteAudio ? "1" : "0") + ".png";
    }
}
