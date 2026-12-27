using NeoRune;
using System;
using System.Collections.Generic;
using UE.CoreUObject;
using UE.Dungeons;
using UE.Engine;
using UE.SWCoreGameplay;

namespace RiftBossProbe;

/// <summary>030 · Room 8 Final Boss (SW.Mob.SupremeEvoker) skill verifier, pet-safe summon cleanup & idempotent single settlement.</summary>
public class RiftFinalBoss : UObject
{
    public bool EncounterActive;
    public int RoomNo;
    public string RequestedTag;
    public string FallbackTag;
    public string FallbackReason;
    public string ActualClassName;
    public string ActualTypeTag;
    public bool FallbackUsed;
    public bool IsTargetBoss;
    public bool SettlementCommitted;
    public int SettlementCount;
    public bool TargetBossPassed;
    public bool RoomClearedWithFallback;
    public int SkillCastCount;
    public string FirstSkillName;
    public string LastSkillName;
    public int SummonsCleanedCount;
    public int HazardsCleanedCount;
    public bool HasLastBossPos;
    public double LastBossX;
    public double LastBossY;
    public double LastBossZ;
    public List<AActor> AdoptedSummons;
    public List<AActor> ActiveHazards;
    public List<string> ObservedSkills;

    public void EnsureLists()
    {
        if (AdoptedSummons == null) AdoptedSummons = new List<AActor>();
        if (ActiveHazards == null) ActiveHazards = new List<AActor>();
        if (ObservedSkills == null) ObservedSkills = new List<string>();
        if (RequestedTag == null) RequestedTag = "";
        if (FallbackTag == null) FallbackTag = "";
        if (FallbackReason == null) FallbackReason = "none";
        if (ActualClassName == null) ActualClassName = "unknown";
        if (ActualTypeTag == null) ActualTypeTag = "unknown";
        if (FirstSkillName == null) FirstSkillName = "none";
        if (LastSkillName == null) LastSkillName = "none";
    }

    public void BeginBossEncounter(int roomNo, string requestedTag)
    {
        EnsureLists();
        EncounterActive = true; RoomNo = roomNo; RequestedTag = string.IsNullOrEmpty(requestedTag) ? "SW.Mob.SupremeEvoker" : requestedTag;
        FallbackTag = ""; FallbackReason = "none"; ActualClassName = "pending"; ActualTypeTag = "pending";
        FallbackUsed = false; IsTargetBoss = false; SettlementCommitted = false; SettlementCount = 0; TargetBossPassed = false; RoomClearedWithFallback = false;
        SkillCastCount = 0; FirstSkillName = "none"; LastSkillName = "none"; SummonsCleanedCount = 0; HazardsCleanedCount = 0; HasLastBossPos = false;
        AdoptedSummons.Clear(); ActiveHazards.Clear(); ObservedSkills.Clear();
    }

    public void EndEncounter() { EnsureLists(); EncounterActive = false; HasLastBossPos = false; }

    public void OnFallbackTriggered(string reason, string fallbackTag)
    {
        EnsureLists();
        FallbackUsed = true; FallbackReason = string.IsNullOrEmpty(reason) ? "spawn-failed" : reason;
        FallbackTag = string.IsNullOrEmpty(fallbackTag) ? "SW.Mob.Witch.Type3" : fallbackTag;
        IsTargetBoss = false; TargetBossPassed = false;
    }

    public void OnBossSpawned(AActor boss, bool isFallback)
    {
        EnsureLists();
        if (boss == null || !UKismetSystemLibrary.IsValid(boss)) return;
        if (isFallback) FallbackUsed = true;
        string cls = UKismetSystemLibrary.GetClassDisplayName(UGameplayStatics.GetObjectClass(boss));
        ActualClassName = string.IsNullOrEmpty(cls) ? (UKismetSystemLibrary.GetObjectName(boss) ?? "unknown") : cls;
        string tag = USWTypeComponent.GetTypeTagFromActor(boss, true).TagName.ToString();
        ActualTypeTag = string.IsNullOrEmpty(tag) ? "unknown" : tag;
        IsTargetBoss = !FallbackUsed && !isFallback && (ActualTypeTag == RequestedTag || (RequestedTag == "SW.Mob.SupremeEvoker" && ActualClassName.IndexOf("SupremeEvoker", StringComparison.OrdinalIgnoreCase) >= 0));
        var pos = boss.K2_GetActorLocation();
        LastBossX = pos.X; LastBossY = pos.Y; LastBossZ = pos.Z; HasLastBossPos = true;
    }

    void RecordSkill(string s)
    {
        if (string.IsNullOrEmpty(s)) return;
        SkillCastCount++;
        if (FirstSkillName == "none") FirstSkillName = s;
        LastSkillName = s;
        if (!ObservedSkills.Contains(s)) ObservedSkills.Add(s);
    }

    static bool IsBossSkill(string name)
    {
        if (string.IsNullOrEmpty(name)) return false;
        string l = name.ToLowerInvariant();
        return !l.Contains("engagetarget") && !l.Contains("movement") && !l.Contains("flank") && !l.Contains("retreat") && !l.Contains("roam")
            && !l.Contains("chase") && !l.Contains("idle") && !l.Contains("stagger") && !l.Contains("hitreact") && !l.Contains("death")
            && !l.Contains("dropitem") && !l.Contains("dropsoul") && !l.Contains("aggro") && !l.Contains("perception") && !l.Contains("walk");
    }

    public static bool IsFriendlyPetOrCompanion(AActor a, ABaseCharacter hero)
    {
        if (a == null) return false;
        if (a is APlayerCharacter) return true;
        string tl = (USWTypeComponent.GetTypeTagFromActor(a, true).TagName.ToString() ?? "").ToLowerInvariant();
        if (tl.StartsWith("sw.mob.pet") || tl.Contains("companion") || tl == "sw.mob.wolf" || tl.StartsWith("sw.mob.wolf.")
            || tl == "sw.mob.irongolem" || tl.StartsWith("sw.mob.irongolem.") || tl == "sw.mob.llama" || tl == "sw.mob.bee" || tl == "sw.mob.sheep") return true;
        var ch = a as ABaseCharacter;
        return ch != null && hero != null && UKismetSystemLibrary.IsValid(hero) && !ch.IsHostileTowards(hero);
    }

    static bool IsHazard(AActor a)
    {
        if (a == null || !UKismetSystemLibrary.IsValid(a) || a is ABaseCharacter) return false;
        string s = ((UKismetSystemLibrary.GetObjectName(a) ?? "") + " " + (UKismetSystemLibrary.GetClassDisplayName(UGameplayStatics.GetObjectClass(a)) ?? "")).ToLowerInvariant();
        return s.Contains("supremeevokershield") || s.Contains("supremeevokerprojectile") || s.Contains("fangtrap") || s.Contains("evoker_fang") || s.Contains("witchpotionproj") || s.Contains("bossprojectile");
    }

    void ScanEntities(UObject ctx, AActor boss, FVector rc, double hw, double hd, AActor hero, List<AActor> known, RiftLootGuard lg, bool recSkill)
    {
        if (ctx == null) return;
        List<AActor> all;
        UGameplayStatics.GetAllActorsOfClass(ctx, Unreal.ClassOf<AActor>(), out all);
        if (all == null) return;
        var hc = hero as ABaseCharacter;
        for (int i = 0; i < all.Count; i++)
        {
            var a = all[i];
            if (a == null || a == boss || a == hero || !UKismetSystemLibrary.IsValid(a)) continue;
            var p = a.K2_GetActorLocation();
            if (Math.Abs(p.Z - rc.Z) > 1200 || Math.Abs(p.X - rc.X) > hw + 450 || Math.Abs(p.Y - rc.Y) > hd + 450) continue;
            if (known != null && known.Contains(a)) continue;
            if (IsHazard(a))
            {
                if (!ActiveHazards.Contains(a)) { ActiveHazards.Add(a); if (recSkill) RecordSkill("Hazard:" + (UKismetSystemLibrary.GetClassDisplayName(UGameplayStatics.GetObjectClass(a)) ?? "BossHazard")); }
                continue;
            }
            if (a is ABaseCharacter && !IsFriendlyPetOrCompanion(a, hc) && !AdoptedSummons.Contains(a))
            {
                string t = USWTypeComponent.GetTypeTagFromActor(a, true).TagName.ToString();
                AdoptedSummons.Add(a);
                if (recSkill) RecordSkill("Summon:" + (string.IsNullOrEmpty(t) ? "Add" : t));
                if (lg != null) lg.SuppressMobDrops(a, "summon", t);
            }
        }
    }

    public void ObserveTick(UObject ctx, AActor boss, FVector rc, double hw, double hd, AActor hero, List<AActor> known, RiftLootGuard lg)
    {
        EnsureLists();
        if (!EncounterActive || SettlementCommitted) return;
        var bc = boss as ABaseCharacter;
        if (bc != null && UKismetSystemLibrary.IsValid(bc) && bc.AbilitySystemComponent != null)
        {
            var items = bc.AbilitySystemComponent.ActivatableAbilities.Items;
            if (items != null)
                for (int i = 0; i < items.Count; i++)
                {
                    if (items[i].ActiveCount == 0 || items[i].Ability == null) continue;
                    string n = UKismetSystemLibrary.GetClassDisplayName(UGameplayStatics.GetObjectClass(items[i].Ability)) ?? UKismetSystemLibrary.GetObjectName(items[i].Ability);
                    if (IsBossSkill(n) && !ObservedSkills.Contains(n)) RecordSkill(n);
                }
            var pos = bc.K2_GetActorLocation();
            if (HasLastBossPos && ((pos.X - LastBossX) * (pos.X - LastBossX) + (pos.Y - LastBossY) * (pos.Y - LastBossY) >= 450 * 450) && !ObservedSkills.Contains("BossTeleport")) RecordSkill("BossTeleport");
            LastBossX = pos.X; LastBossY = pos.Y; LastBossZ = pos.Z; HasLastBossPos = true;
        }
        ScanEntities(ctx, boss, rc, hw, hd, hero, known, lg, true);
    }

    public int CleanupBossArtifacts(UObject ctx, AActor boss, FVector rc, double hw, double hd, AActor hero, List<AActor> known)
    {
        EnsureLists();
        var bc = boss as ABaseCharacter;
        if (bc != null && UKismetSystemLibrary.IsValid(bc) && bc.AbilitySystemComponent != null && bc.AbilitySystemComponent.ActivatableAbilities.Items != null)
            foreach (var sp in bc.AbilitySystemComponent.ActivatableAbilities.Items)
                if (sp.ActiveCount > 0) bc.AbilitySystemComponent.ServerCancelAbility(sp.Handle, sp.ActivationInfo);
        ScanEntities(ctx, boss, rc, hw, hd, hero, known, null, false);
        int tot = 0;
        foreach (var s in AdoptedSummons) if (s != null && UKismetSystemLibrary.IsValid(s)) { USWGameplayUtil.DeprecatedActorTeardown(s); if (UKismetSystemLibrary.IsValid(s)) s.K2_DestroyActor(); SummonsCleanedCount++; tot++; }
        AdoptedSummons.Clear();
        foreach (var h in ActiveHazards) if (h != null && UKismetSystemLibrary.IsValid(h)) { h.K2_DestroyActor(); HazardsCleanedCount++; tot++; }
        ActiveHazards.Clear();
        return tot;
    }

    public bool SettleBossDeathOnce(UObject ctx, AActor boss, FVector rc, double hw, double hd, AActor hero, List<AActor> known, RiftLootGuard lg)
    {
        EnsureLists();
        if (!EncounterActive || SettlementCommitted) return false;
        SettlementCommitted = true; SettlementCount++;
        TargetBossPassed = IsTargetBoss && !FallbackUsed && SkillCastCount >= 1;
        RoomClearedWithFallback = !TargetBossPassed && FallbackUsed;
        CleanupBossArtifacts(ctx, boss, rc, hw, hd, hero, known);
        if (lg != null) lg.InterceptArenaDeathPointDrops(ctx, hero as ABaseCharacter, rc, hw, hd, known ?? new List<AActor>());
        EndEncounter();
        return true;
    }

    static string Tok(string s) { return string.IsNullOrEmpty(s) ? "none" : s.Replace(".", "~").Replace(":", "-").Replace(" ", "").Replace("/", "-"); }

    public string BuildTelemetryMarker(string sess, int runNo)
    {
        EnsureLists();
        return "RGBOSS047_" + Tok(sess) + "_" + runNo + "_r" + RoomNo + "_req" + Tok(RequestedTag) + "_act" + Tok(ActualClassName) + "_fb" + (FallbackUsed ? "1" : "0") + "_tpass" + (TargetBossPassed ? "1" : "0") + "_skills" + SkillCastCount + "_" + Tok(FirstSkillName) + "_settle" + SettlementCount + "_sum" + SummonsCleanedCount + "_haz" + HazardsCleanedCount + ".png";
    }
}
