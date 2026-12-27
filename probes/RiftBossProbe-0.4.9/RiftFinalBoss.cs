using NeoRune;
using System;
using System.Collections.Generic;
using UE.CoreUObject;
using UE.Dungeons;
using UE.Engine;
using UE.GameplayAbilities;
using UE.SWCoreGameplay;

namespace RiftBossProbe;

/// <summary>
/// 030 · 第八房独立首领控制器（目标：SW.Mob.SupremeEvoker / BP_Illager_SupremeEvoker_C）。
/// 1) 真实记录生成后的 Actor 类名与 SWTypeComponent 类型标签，与第四房中段女巫明确区分。
/// 2) 严格过滤非技能走位能力（GA_EngageTargetMovement/GA_Flank/GA_Retreat/GA_Roam/GA_Chase/GA_Drop*），
///    仅记录真实首领技能释放（主动攻击/召唤/瞬移/护盾/弹幕/尖牙陷阱），且要求 SkillCastCount>=1 才判 TargetBossPassed。
/// 3) 仅收编对英雄敌对的房内召唤物，绝不误认或销毁玩家友方宠物（SW.Mob.Wolf / SW.Mob.IronGolem / SW.Mob.Pet*）。
/// 4) 失败或超时可降级至 SW.Mob.Witch.Type3 防止软锁，但强制锁定 FallbackUsed=true 且 TargetBossPassed=false。
/// 5) 死亡结算幂等加锁（最多结算一次），清理召唤物与残留攻击体并立即复位 EncounterActive，绝不波及后续房间或主世界。
/// </summary>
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
    public int ObserveScanCounter;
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
        EncounterActive = true;
        RoomNo = roomNo;
        RequestedTag = string.IsNullOrEmpty(requestedTag) ? "SW.Mob.SupremeEvoker" : requestedTag;
        FallbackTag = "";
        FallbackReason = "none";
        ActualClassName = "pending";
        ActualTypeTag = "pending";
        FallbackUsed = false;
        IsTargetBoss = false;
        SettlementCommitted = false;
        SettlementCount = 0;
        TargetBossPassed = false;
        RoomClearedWithFallback = false;
        SkillCastCount = 0;
        FirstSkillName = "none";
        LastSkillName = "none";
        SummonsCleanedCount = 0;
        HazardsCleanedCount = 0;
        HasLastBossPos = false;
        AdoptedSummons.Clear();
        ActiveHazards.Clear();
        ObservedSkills.Clear();
    }

    public void EndEncounter()
    {
        EnsureLists();
        EncounterActive = false;
        HasLastBossPos = false;
    }

    public void OnFallbackTriggered(string reason, string fallbackTag)
    {
        EnsureLists();
        FallbackUsed = true;
        FallbackReason = string.IsNullOrEmpty(reason) ? "spawn-failed" : reason;
        FallbackTag = string.IsNullOrEmpty(fallbackTag) ? "SW.Mob.Witch.Type3" : fallbackTag;
        IsTargetBoss = false;
        TargetBossPassed = false;
    }

    public void OnBossSpawned(AActor boss, bool isFallbackSpawn)
    {
        EnsureLists();
        if (boss == null || !UKismetSystemLibrary.IsValid(boss)) return;
        if (isFallbackSpawn) FallbackUsed = true;

        string clsName = UKismetSystemLibrary.GetClassDisplayName(UGameplayStatics.GetObjectClass(boss));
        if (string.IsNullOrEmpty(clsName)) clsName = UKismetSystemLibrary.GetObjectName(boss);
        ActualClassName = string.IsNullOrEmpty(clsName) ? "unknown" : clsName;

        string tagStr = USWTypeComponent.GetTypeTagFromActor(boss, true).TagName.ToString();
        ActualTypeTag = string.IsNullOrEmpty(tagStr) ? "unknown" : tagStr;

        bool matchesTarget = !FallbackUsed && !isFallbackSpawn && (
            ActualTypeTag == RequestedTag
            || (RequestedTag == "SW.Mob.SupremeEvoker" && ActualClassName.IndexOf("SupremeEvoker", StringComparison.OrdinalIgnoreCase) >= 0)
        );
        IsTargetBoss = matchesTarget;

        var pos = boss.K2_GetActorLocation();
        LastBossX = pos.X;
        LastBossY = pos.Y;
        LastBossZ = pos.Z;
        HasLastBossPos = true;
    }

    void RecordSkill(string skillName)
    {
        if (string.IsNullOrEmpty(skillName)) return;
        SkillCastCount++;
        if (FirstSkillName == "none") FirstSkillName = skillName;
        LastSkillName = skillName;
        if (!ObservedSkills.Contains(skillName)) ObservedSkills.Add(skillName);
    }

    /// <summary>
    /// 排除原版普通走位、受击、死亡与掉落 GAS 能力，防止首领仅行走或受击被误记为已释放技能。
    /// </summary>
    static bool IsRecognizedBossSkillAbility(string abilityName)
    {
        if (string.IsNullOrEmpty(abilityName)) return false;
        string low = abilityName.ToLowerInvariant();
        if (low.Contains("engagetarget") || low.Contains("movement") || low.Contains("flank")
            || low.Contains("retreat") || low.Contains("roam") || low.Contains("chase")
            || low.Contains("idle") || low.Contains("stagger") || low.Contains("hitreact")
            || low.Contains("death") || low.Contains("dropitem") || low.Contains("dropsoul")
            || low.Contains("aggro") || low.Contains("perception") || low.Contains("walk"))
            return false;
        return true;
    }

    public static bool IsFriendlyPetOrCompanion(AActor actor, ABaseCharacter hero)
    {
        if (actor == null) return false;
        if (actor is APlayerCharacter) return true;
        string tagStr = USWTypeComponent.GetTypeTagFromActor(actor, true).TagName.ToString();
        string tagLow = (tagStr ?? "").ToLowerInvariant();
        if (tagLow.StartsWith("sw.mob.pet") || tagLow.Contains("companion")
            || tagLow == "sw.mob.wolf" || tagLow.StartsWith("sw.mob.wolf.")
            || tagLow == "sw.mob.irongolem" || tagLow.StartsWith("sw.mob.irongolem.")
            || tagLow == "sw.mob.llama" || tagLow == "sw.mob.bee" || tagLow == "sw.mob.sheep")
            return true;

        var ch = actor as ABaseCharacter;
        if (ch != null && hero != null && UKismetSystemLibrary.IsValid(hero))
        {
            if (!ch.IsHostileTowards(hero)) return true;
        }
        return false;
    }

    static bool IsInsideArenaBounds(FVector pos, FVector center, double halfW, double halfD)
    {
        double dx = pos.X - center.X;
        double dy = pos.Y - center.Y;
        double dz = pos.Z - center.Z;
        return dx >= -(halfW + 450.0) && dx <= (halfW + 450.0)
            && dy >= -(halfD + 450.0) && dy <= (halfD + 450.0)
            && dz >= -1200.0 && dz <= 1200.0;
    }

    static bool IsBossHazardActor(AActor actor)
    {
        if (actor == null || !UKismetSystemLibrary.IsValid(actor) || actor is ABaseCharacter) return false;
        string name = (UKismetSystemLibrary.GetObjectName(actor) ?? "").ToLowerInvariant();
        string cls = (UKismetSystemLibrary.GetClassDisplayName(UGameplayStatics.GetObjectClass(actor)) ?? "").ToLowerInvariant();
        return name.Contains("supremeevokershield") || cls.Contains("supremeevokershield")
            || name.Contains("supremeevokerprojectile") || cls.Contains("supremeevokerprojectile")
            || name.Contains("fangtrap") || cls.Contains("fangtrap")
            || name.Contains("evoker_fang") || cls.Contains("evoker_fang")
            || name.Contains("witchpotionproj") || cls.Contains("witchpotionproj")
            || name.Contains("bossprojectile") || cls.Contains("bossprojectile");
    }

    void ScanArenaBossEntities(
        UObject ctx,
        AActor boss,
        FVector roomCenter,
        double halfW,
        double halfD,
        AActor hero,
        List<AActor> knownWaveActors,
        RiftLootGuard lootGuard,
        bool recordAsSkill)
    {
        if (ctx == null) return;
        List<AActor> allActors;
        UGameplayStatics.GetAllActorsOfClass(ctx, Unreal.ClassOf<AActor>(), out allActors);
        if (allActors == null) return;

        var heroChar = hero as ABaseCharacter;
        for (int i = 0; i < allActors.Count; i++)
        {
            var actor = allActors[i];
            if (actor == null || actor == boss || actor == hero || !UKismetSystemLibrary.IsValid(actor)) continue;
            if (!IsInsideArenaBounds(actor.K2_GetActorLocation(), roomCenter, halfW, halfD)) continue;
            if (knownWaveActors != null && knownWaveActors.Contains(actor)) continue;

            if (IsBossHazardActor(actor))
            {
                if (!ActiveHazards.Contains(actor))
                {
                    ActiveHazards.Add(actor);
                    if (recordAsSkill)
                    {
                        string hName = UKismetSystemLibrary.GetClassDisplayName(UGameplayStatics.GetObjectClass(actor));
                        if (string.IsNullOrEmpty(hName)) hName = "BossHazard";
                        RecordSkill("Hazard:" + hName);
                    }
                }
                continue;
            }

            if (actor is ABaseCharacter && !IsFriendlyPetOrCompanion(actor, heroChar))
            {
                string tagStr = USWTypeComponent.GetTypeTagFromActor(actor, true).TagName.ToString();
                if (!AdoptedSummons.Contains(actor))
                {
                    AdoptedSummons.Add(actor);
                    if (recordAsSkill)
                    {
                        RecordSkill("Summon:" + (string.IsNullOrEmpty(tagStr) ? "Add" : tagStr));
                    }
                    if (lootGuard != null) lootGuard.SuppressMobDrops(actor, "summon", tagStr);
                }
            }
        }
    }

    public void ObserveTick(
        UObject ctx,
        AActor boss,
        FVector roomCenter,
        double halfW,
        double halfD,
        AActor hero,
        List<AActor> knownWaveActors,
        RiftLootGuard lootGuard)
    {
        EnsureLists();
        if (!EncounterActive || SettlementCommitted) return;

        var bossChar = boss as ABaseCharacter;
        if (bossChar != null && UKismetSystemLibrary.IsValid(bossChar) && bossChar.AbilitySystemComponent != null)
        {
            var items = bossChar.AbilitySystemComponent.ActivatableAbilities.Items;
            if (items != null)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    var spec = items[i];
                    if (spec.ActiveCount == 0 || spec.Ability == null) continue;
                    string abName = UKismetSystemLibrary.GetClassDisplayName(UGameplayStatics.GetObjectClass(spec.Ability));
                    if (string.IsNullOrEmpty(abName)) abName = UKismetSystemLibrary.GetObjectName(spec.Ability);
                    if (IsRecognizedBossSkillAbility(abName) && !ObservedSkills.Contains(abName))
                    {
                        RecordSkill(abName);
                    }
                }
            }

            var pos = bossChar.K2_GetActorLocation();
            if (HasLastBossPos)
            {
                double dx = pos.X - LastBossX;
                double dy = pos.Y - LastBossY;
                if (dx * dx + dy * dy >= 450.0 * 450.0)
                {
                    if (!ObservedSkills.Contains("BossTeleport")) RecordSkill("BossTeleport");
                }
            }
            LastBossX = pos.X;
            LastBossY = pos.Y;
            LastBossZ = pos.Z;
            HasLastBossPos = true;
        }

        ScanArenaBossEntities(ctx, boss, roomCenter, halfW, halfD, hero, knownWaveActors, lootGuard, true);
    }

    public int CleanupBossArtifacts(
        UObject ctx,
        AActor boss,
        FVector roomCenter,
        double halfW,
        double halfD,
        AActor hero,
        List<AActor> knownWaveActors)
    {
        EnsureLists();
        var bossChar = boss as ABaseCharacter;
        if (bossChar != null && UKismetSystemLibrary.IsValid(bossChar) && bossChar.AbilitySystemComponent != null)
        {
            var asc = bossChar.AbilitySystemComponent;
            var items = asc.ActivatableAbilities.Items;
            if (items != null)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    var spec = items[i];
                    if (spec.ActiveCount > 0)
                    {
                        asc.ServerCancelAbility(spec.Handle, spec.ActivationInfo);
                    }
                }
            }
        }

        ScanArenaBossEntities(ctx, boss, roomCenter, halfW, halfD, hero, knownWaveActors, null, false);

        int totalCleaned = 0;
        for (int i = 0; i < AdoptedSummons.Count; i++)
        {
            var s = AdoptedSummons[i];
            if (s != null && UKismetSystemLibrary.IsValid(s))
            {
                USWGameplayUtil.DeprecatedActorTeardown(s);
                if (UKismetSystemLibrary.IsValid(s)) s.K2_DestroyActor();
                SummonsCleanedCount++;
                totalCleaned++;
            }
        }
        AdoptedSummons.Clear();

        for (int i = 0; i < ActiveHazards.Count; i++)
        {
            var h = ActiveHazards[i];
            if (h != null && UKismetSystemLibrary.IsValid(h))
            {
                h.K2_DestroyActor();
                HazardsCleanedCount++;
                totalCleaned++;
            }
        }
        ActiveHazards.Clear();
        return totalCleaned;
    }

    public bool SettleBossDeathOnce(
        UObject ctx,
        AActor boss,
        FVector roomCenter,
        double halfW,
        double halfD,
        AActor hero,
        List<AActor> knownWaveActors,
        RiftLootGuard lootGuard)
    {
        EnsureLists();
        if (!EncounterActive || SettlementCommitted) return false;

        SettlementCommitted = true;
        SettlementCount++;

        // 030 验收：必须目标首领真实生成、非降级替代、且观测到至少一次有效技能释放才计 TargetBossPassed
        if (IsTargetBoss && !FallbackUsed && SkillCastCount >= 1)
        {
            TargetBossPassed = true;
            RoomClearedWithFallback = false;
        }
        else
        {
            TargetBossPassed = false;
            RoomClearedWithFallback = FallbackUsed;
        }

        CleanupBossArtifacts(ctx, boss, roomCenter, halfW, halfD, hero, knownWaveActors);
        if (lootGuard != null)
        {
            var safeIgnore = knownWaveActors != null ? knownWaveActors : new List<AActor>();
            lootGuard.InterceptArenaDeathPointDrops(ctx, hero as ABaseCharacter, roomCenter, halfW, halfD, safeIgnore);
        }
        EndEncounter();
        return true;
    }

    static string SafeTok(string s)
    {
        if (string.IsNullOrEmpty(s)) return "none";
        return s.Replace(".", "~").Replace(":", "-").Replace(" ", "").Replace("/", "-");
    }

    public string BuildTelemetryMarker(string sessionKey, int runNumber)
    {
        EnsureLists();
        return "RGBOSS047_" + SafeTok(sessionKey) + "_" + runNumber + "_r" + RoomNo +
            "_req" + SafeTok(RequestedTag) +
            "_act" + SafeTok(ActualClassName) +
            "_fb" + (FallbackUsed ? "1" : "0") +
            "_tpass" + (TargetBossPassed ? "1" : "0") +
            "_skills" + SkillCastCount + "_" + SafeTok(FirstSkillName) +
            "_settle" + SettlementCount +
            "_sum" + SummonsCleanedCount + "_haz" + HazardsCleanedCount + ".png";
    }
}
