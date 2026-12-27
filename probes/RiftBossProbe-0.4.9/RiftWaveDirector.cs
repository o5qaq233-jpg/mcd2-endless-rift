using NeoRune;
using System.Collections.Generic;
using UE.AIModule;
using UE.AkAudio;
using UE.EnhancedInput;
using UE.AngelscriptEnhancedInput;
using UE.CoreUObject;
using UE.Engine;
using UE.GameplayAbilities;
using UE.GameplayMessageRuntime;
using UE.GameplayTags;
using UE.InventorySystem;
using UE.MSAudioRuntime;
using UE.NavigationSystem;
using UE.Niagara;
using UE.SWCoreGAS;
using UE.SWCoreGameplay;
using UE.Dungeons;
using UE.SlateCore;
using UE.UMG;
using UE.SWCoreTypes;
using UE.SpicewoodGAS;
using UE.WorldLightRig;
using UE.WorldStateSystem;
using UE.CommonUI;

namespace RiftBossProbe;

public partial class ModActor
{
    double spawnCutoff;

    string SpawnPrefix()
    {
        return "RGSP046_" + sessionKey + "_" + Num(runNumber) + "_r" + Num(roundNo) + "_w" + Num(waveIndex) + "_";
    }

    void RecordSpawn(RiftBossTicket item, string outcome)
    {
        if (heroInRiftMap) WriteFile(SpawnPrefix() + Num(item.SlotIndex) + "_" + item.TagString + "_" + outcome + ".png");
    }

    bool TryFallbackR8Boss(RiftBossTicket sender, string reason, double now)
    {
        if (!heroInRiftMap || RoomSlotInSector(roundNo) != 8 || sender == null || sender.TagString != "SW.Mob.SupremeEvoker" || bossFallbackUsed)
            return false;
        bossFallbackUsed = true;
        r8FallbackUsed = true;
        r8TargetBossPassed = false;
        var fbBoss = EnsureFinalBoss();
        if (fbBoss != null) fbBoss.OnFallbackTriggered(reason, "SW.Mob.Witch.Type3");
        RecordSpawn(sender, "retry-witch");

        var spawn = USubsystemBlueprintLibrary.GetWorldSubsystem(this, Unreal.ClassOf<UActorSpawnSubsystem>()) as UActorSpawnSubsystem;
        var player = World.Player(this);
        if (spawn == null || player == null) return false;

        var fb = UGameplayStatics.SpawnObject(Unreal.ClassOf<RiftBossTicket>(), this) as RiftBossTicket;
        if (fb == null) return false;

        if (activeWaveSpawnPoints == null) activeWaveSpawnPoints = new List<FVector>();
        activeWaveSpawnPoints.Clear();
        spawnCutoff = now + SpawnTimeoutSeconds;
        observeDeadline = spawnCutoff;

        FGameplayTag tag = GameUI.Tag("SW.Mob.Witch.Type3");
        fb.Bind(this, tag, "SW.Mob.Witch.Type3", 0);
        activeTickets.Add(fb);
        ticket = fb;
        RecordSpawn(fb, "request");
        expectedWaveSpawnCount++;
        selectedTag = "SW.Mob.Witch.Type3";
        var at = FindSafeEnemySpawnLocation(0, 1, player, "SW.Mob.Witch.Type3");
        var tf = UKismetMathLibrary.MakeTransform(at, new FRotator { Pitch = 0, Yaw = 180, Roll = 0 }, new FVector { X = 1f, Y = 1f, Z = 1f });
        spawn.RequestSpawnActorBP(tag, tf, EActorSpawnPriority.EPriority_Normal, this, null, ESpawnActorCollisionHandlingMethod.AlwaysSpawn, fb, null);
        return true;
    }

    void ExpireWave(double now)
    {
        if (now < spawnCutoff || waveSpawnedCount + waveFailedCount >= expectedWaveSpawnCount) return;
        RiftBossTicket timedOutR8Boss = null;
        foreach (var item in activeTickets)
        {
            if (item == null || item.Ready || item.Failed) continue;
            item.DiscardOnSpawn = true;
            item.Failed = true;
            waveFailedCount++;
            RecordSpawn(item, "timeout");
            if (item.TagString == "SW.Mob.SupremeEvoker") timedOutR8Boss = item;
        }
        if (timedOutR8Boss != null && TryFallbackR8Boss(timedOutR8Boss, "spawn-timeout-8s", now))
        {
            return;
        }
        if (waveSpawnedCount == 0) FailRound("spawn-timeout-8s");
    }
    List<string> BuildWaveMobTags(int room)
    {
        var tags = new List<string>();
        // Preserve single-round Overworld probe compatibility when not inside Rift
        if (!heroInRiftMap && !allowMultiRun)
        {
            activeCompositionId = "overworld-probe";
            tags.Add("SW.Mob.Witch.Type3");
            return tags;
        }
        int slot = RoomSlotInSector(room);
        bool isRisk = (chosenDoor == 1 && doorRightRisk);
        var roster = EnsureEnemyRoster();
        if (roster != null)
        {
            string compId;
            tags = roster.BuildRoomWaveTags(slot, isRisk, waveIndex, out compId);
            activeCompositionId = compId;
            return tags;
        }
        activeCompositionId = "fallback-zombie";
        tags.Add("SW.Mob.Zombie");
        return tags;
    }

    void BeginWaveSpawn(double now)
    {
        var spawn = USubsystemBlueprintLibrary.GetWorldSubsystem(this, Unreal.ClassOf<UActorSpawnSubsystem>()) as UActorSpawnSubsystem;
        if (spawn == null)
        {
            FailRound("spawn-subsystem-null");
            return;
        }
        var player = World.Player(this);
        if (player == null || player != subject)
        {
            FailRound("player-changed");
            return;
        }

        activeTickets.Clear();
        activeEnemies.Clear();
        deadEnemies.Clear();
        healthySeenEnemies.Clear();
        enemyTagMap.Clear();
        activeWaveSlotIndices.Clear();
        if (activeWaveSpawnPoints == null) activeWaveSpawnPoints = new List<FVector>();
        activeWaveSpawnPoints.Clear();
        waveSeedCounter++;
        expectedWaveSpawnCount = 0;
        waveSpawnedCount = 0;
        waveFailedCount = 0;
        waveKilledCount = 0;
        bossFallbackUsed = false;
        if (heroInRiftMap && RoomSlotInSector(roundNo) == 8)
        {
            r8TargetBossPassed = false;
            r8FallbackUsed = false;
            var fbInit = EnsureFinalBoss();
            if (fbInit != null) fbInit.BeginBossEncounter(roundNo, "SW.Mob.SupremeEvoker");
        }

        var rosterCheck = EnsureEnemyRoster();
        if (rosterCheck != null) rosterCheck.ResetWaveCounters();
        var mobTags = BuildWaveMobTags(roundNo);
        expectedWaveSpawnCount = mobTags.Count;
        selectedTag = mobTags.Count > 0 ? mobTags[0] : "SW.Mob.Zombie";
        selectedLabel = IsBossRoom(roundNo) ? ("BOSS / " + selectedTag) : ("MOBS x" + Num(mobTags.Count) + " / " + activeCompositionId);

        state = SpawnRequest;
        stateText = "SPAWNING - W" + Num(waveIndex) + "/" + Num(wavesInRoom) + " (" + Num(expectedWaveSpawnCount) + " foes · " + activeCompositionId + ")";
        spawnCutoff = now + SpawnTimeoutSeconds;
        observeDeadline = spawnCutoff;
        UpdateHud();

        for (int i = 0; i < mobTags.Count; i++)
        {
            string tagStr = mobTags[i];
            if (heroInRiftMap && rosterCheck != null && !rosterCheck.IsVerifiedMobTag(tagStr))
            {
                rosterCheck.RecordInvalidTag(tagStr);
                waveFailedCount++;
                WriteFile(SpawnPrefix() + Num(i) + "_" + tagStr + "_invalid-tag.png");
                if (waveFailedCount == expectedWaveSpawnCount) FailRound("invalid-mob-tag");
                continue;
            }
            var tk = UGameplayStatics.SpawnObject(Unreal.ClassOf<RiftBossTicket>(), this) as RiftBossTicket;
            if (tk == null)
            {
                waveFailedCount++;
                WriteFile(SpawnPrefix() + Num(i) + "_" + tagStr + "_ticket-null.png");
                if (waveFailedCount == expectedWaveSpawnCount) FailRound("ticket-null");
                continue;
            }
            FGameplayTag tag = GameUI.Tag(tagStr);
            tk.Bind(this, tag, tagStr, i);
            activeTickets.Add(tk);
            if (i == 0) ticket = tk;
            RecordSpawn(tk, "request");

            var at = FindSafeEnemySpawnLocation(i, mobTags.Count, player, tagStr);
            var transform = UKismetMathLibrary.MakeTransform(at, new FRotator { Pitch = 0, Yaw = 180, Roll = 0 }, new FVector { X = 1f, Y = 1f, Z = 1f });
            spawn.RequestSpawnActorBP(tag, transform, EActorSpawnPriority.EPriority_Normal, this, null,
                ESpawnActorCollisionHandlingMethod.AlwaysSpawn, tk, null);
        }
        if (heroInRiftMap && rosterCheck != null)
        {
            string routeLabel = (chosenDoor == 1 && doorRightRisk) ? "risk" : "normal";
            WriteFile("RGROS047_" + sessionKey + "_" + Num(runNumber) + "_r" + Num(roundNo) + "_w" + Num(waveIndex) + "_" + routeLabel + "_" + activeCompositionId + "_n" + Num(mobTags.Count) + "_inv" + Num(rosterCheck.InvalidTagsRejectedCount) + "_ov" + Num(rosterCheck.OverlapViolations) + "_fc" + Num(rosterCheck.FaceSpawnViolations) + "_wc" + Num(rosterCheck.WallOrCoverViolations) + ".png");
        }
        Say(IsBossRoom(roundNo) ? ("首领现身：" + selectedTag) : ("第 " + Num(roundNo) + " 关 · 第 " + Num(waveIndex) + "/" + Num(wavesInRoom) + " 波[" + activeCompositionId + "]（共 " + Num(mobTags.Count) + " 只）"), 6f);
    }

    public void HandleConstructed(RiftBossTicket sender, AActor actor)
    {
        if (stopped || sender == null || !activeTickets.Contains(sender) || actor == null || sender.ConstructSeen) return;
        sender.ConstructSeen = true;
        sender.ConstructedActor = actor;
        USWGameplayUtil.DeprecatedActorSetup(actor, sender.SpawnTag);
        sender.SetupComplete = true;
    }

    public void HandleSpawned(RiftBossTicket sender, AActor actor)
    {
        if (stopped || sender == null || !activeTickets.Contains(sender) || actor == null || sender.Ready || sender.Failed) return;
        sender.ResolvedActor = actor;
        sender.Ready = true;
        if (state != SpawnRequest && state != Observing)
        {
            int late = DestroyTracked(actor);
            issuedCount += late;
            saved += "\nLate spawn cleanup attempted=" + Num(late);
            UpdateHud();
            return;
        }
        waveSpawnedCount++;
        RecordSpawn(sender, "ok");
        if (!activeEnemies.Contains(actor)) activeEnemies.Add(actor);
        enemyTagMap[actor] = sender.TagString;
        if (enemy == null || !UKismetSystemLibrary.IsValid(enemy)) enemy = actor;

        // 0.4.7: Per-mob Rift loot suppression (008) + Room 8 Final Boss identity recording (030)
        if (heroInRiftMap)
        {
            var lgSpawn = EnsureLootGuard();
            if (lgSpawn != null && lgSpawn.SessionActive)
            {
                lgSpawn.SuppressMobDrops(actor, IsBossRoom(roundNo) ? "boss" : "normal", sender.TagString);
            }
            if (RoomSlotInSector(roundNo) == 8 && finalBoss != null && finalBoss.EncounterActive)
            {
                finalBoss.OnBossSpawned(actor, bossFallbackUsed);
            }
            PlayNativeMobSpawnFx(actor, actor.K2_GetActorLocation(), IsBossRoom(roundNo));
        }

        // 0.4.6: Authentic MCD2 vanilla mob HP baseline + official CT_GlobalDifficultySettings floor progression:
        // R1 = 1.00x pure vanilla HP (Zombie 8, Skeleton 7, Spider 15, Creeper 17, Pillager 20, Vindicator 25) -> ZERO inflation!
        // R2=1.15x, R3=1.35x, R4=Mid-Boss Vanilla Witch (~300-460 HP), R5=1.60x, R6=1.90x, R7=2.25x, R8=Final Boss (1000-1200 HP).
        if (heroInRiftMap)
        {
            var heroNow = World.Player(this) as ABaseCharacter;
            ConfigureRiftMobPerceptionAndAggro(actor, heroNow);

            var foeChar = actor as ABaseCharacter;
            if (foeChar != null && foeChar.AbilitySystemComponent != null)
            {
                // Restrict this change to the enemies delivered by our own wave callbacks.
                FGameplayAttribute xpYield;
                if (heroInRiftMap && foeChar != heroNow &&
                    USWCoreGASUtil.TryGetAttributeSlow(foeChar.AbilitySystemComponent, "XPYieldMultiplier", out xpYield))
                    USWCoreGASUtil.SetNumericAttributeBase(foeChar.AbilitySystemComponent, xpYield, 0f);
                int slot = RoomSlotInSector(roundNo);
                float roomMul = slot == 1 ? 1.00f
                    : (slot == 2 ? 1.15f
                    : (slot == 3 ? 1.35f
                    : (slot == 4 ? 1.00f
                    : (slot == 5 ? 1.60f
                    : (slot == 6 ? 1.90f
                    : (slot == 7 ? 2.25f : 1.00f))))));
                float totalMul = roomMul * (sectorHpScalePct / 100f);

                FGameplayAttribute foeMaxHpAttr;
                if (USWCoreGASUtil.TryGetAttributeSlow(foeChar.AbilitySystemComponent, "HealthMax", out foeMaxHpAttr))
                {
                    bool foundMax = false;
                    float vanillaMax = foeChar.AbilitySystemComponent.GetGameplayAttributeValue(foeMaxHpAttr, out foundMax);
                    if (foundMax && vanillaMax > 0f)
                    {
                        lastMobVanillaHp = vanillaMax;
                        // Only scale when room/sector multiplier > 1.001x; keep R1 100% authentic vanilla HP!
                        if (totalMul > 1.001f)
                        {
                            float scaledHp = vanillaMax * totalMul;
                            USWCoreGASUtil.SetNumericAttributeBase(foeChar.AbilitySystemComponent, foeMaxHpAttr, scaledHp);
                            FGameplayAttribute foeHpAttr;
                            if (USWCoreGASUtil.TryGetAttributeSlow(foeChar.AbilitySystemComponent, "Health", out foeHpAttr))
                            {
                                USWCoreGASUtil.SetNumericAttributeBase(foeChar.AbilitySystemComponent, foeHpAttr, scaledHp);
                            }
                        }
                    }
                }
            }
        }

        if (state == SpawnRequest)
        {
            state = Observing;
            stateText = heroInRiftMap ? ("COMBAT - clear all " + Num(expectedWaveSpawnCount) + " foes") : "OBSERVING - waiting for real behavior";
            spawnedAt = World.RealTime(this);
            // Only the legacy overworld probe has a fixed observation window.
            // An explicit challenge must own its timer independently of wave spawns.
            observeDeadline = heroInRiftMap ? -1.0 : spawnedAt + ObserveForSeconds;
            enemyText = UKismetSystemLibrary.GetObjectName(enemy);
            nextPoll = spawnedAt + PollSeconds;
            resultText = "no damage inference";
            if (pendingStop != "")
            {
                FinishObservation(pendingStop);
                return;
            }
            if (GateIssue() != "" || World.Player(this) != subject)
            {
                FinishObservation("context-change");
                return;
            }
            Sample(0.0);
        }
        UpdateHud();
    }

    public void HandleFailed(RiftBossTicket sender)
    {
        if (stopped || sender == null || !activeTickets.Contains(sender) || sender.Failed || sender.Ready) return;
        sender.Failed = true;
        RecordSpawn(sender, "failed");
        waveFailedCount++;

        // Safe fallback if R8 SupremeEvoker fails to spawn: retry with proven Witch.Type3 so run never soft-locks,
        // extend spawnCutoff, reset altar slot, and lock FallbackUsed=true / TargetBossPassed=false.
        if (TryFallbackR8Boss(sender, "native-spawn-failed", World.RealTime(this)))
        {
            return;
        }

        if (state == SpawnRequest && waveSpawnedCount == 0 && waveFailedCount >= expectedWaveSpawnCount)
        {
            FailRound("native-spawn-failed");
        }
    }

}
