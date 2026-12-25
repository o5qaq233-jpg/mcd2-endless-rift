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

    void ExpireWave(double now)
    {
        if (now < spawnCutoff || waveSpawnedCount + waveFailedCount >= expectedWaveSpawnCount) return;
        foreach (var item in activeTickets)
        {
            if (item == null || item.Ready || item.Failed) continue;
            item.DiscardOnSpawn = true;
            item.Failed = true;
            waveFailedCount++;
            RecordSpawn(item, "timeout");
        }
        if (waveSpawnedCount == 0) FailRound("spawn-timeout-8s");
    }
    List<string> BuildWaveMobTags(int room)
    {
        var tags = new List<string>();
        // Preserve single-round Overworld probe compatibility when not inside Rift
        if (!heroInRiftMap && !allowMultiRun)
        {
            tags.Add("SW.Mob.Witch.Type3");
            return tags;
        }
        int slot = RoomSlotInSector(room);
        if (slot == 4)
        {
            // 0.4.6 Mid-Boss: Vanilla Type2 Witch (~300-460 HP) for smooth mid-run progression
            tags.Add("SW.Mob.Witch");
            return tags;
        }
        if (slot == 8)
        {
            tags.Add("SW.Mob.SupremeEvoker");
            return tags;
        }
        if (slot == 1)
        {
            tags.Add("SW.Mob.Zombie");
            tags.Add("SW.Mob.Zombie");
            tags.Add("SW.Mob.Skeleton");
        }
        else if (slot == 2)
        {
            tags.Add("SW.Mob.Zombie");
            tags.Add("SW.Mob.Skeleton");
            tags.Add("SW.Mob.Spider");
            tags.Add("SW.Mob.Zombie");
        }
        else if (slot == 3)
        {
            tags.Add("SW.Mob.Pillager");
            tags.Add("SW.Mob.Vindicator");
            tags.Add("SW.Mob.Creeper");
            tags.Add("SW.Mob.CaveSpider");
        }
        else if (slot == 5)
        {
            tags.Add("SW.Mob.CaveSpider");
            tags.Add("SW.Mob.Spider");
            tags.Add("SW.Mob.Slime");
            tags.Add("SW.Mob.SkeletonStray");
        }
        else if (slot == 6)
        {
            tags.Add("SW.Mob.Husk");
            tags.Add("SW.Mob.Vindicator");
            tags.Add("SW.Mob.Pillager");
            tags.Add("SW.Mob.Skeleton");
            tags.Add("SW.Mob.Creeper");
        }
        else
        {
            tags.Add("SW.Mob.Husk");
            tags.Add("SW.Mob.CaveSpider");
            tags.Add("SW.Mob.Vindicator");
            tags.Add("SW.Mob.Slime");
            tags.Add("SW.Mob.Witch");
        }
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
        waveSeedCounter++;
        expectedWaveSpawnCount = 0;
        waveSpawnedCount = 0;
        waveFailedCount = 0;
        waveKilledCount = 0;
        bossFallbackUsed = false;

        var mobTags = BuildWaveMobTags(roundNo);
        expectedWaveSpawnCount = mobTags.Count;
        selectedTag = mobTags.Count > 0 ? mobTags[0] : "SW.Mob.Zombie";
        selectedLabel = IsBossRoom(roundNo) ? ("BOSS / " + selectedTag) : ("MOBS x" + Num(mobTags.Count) + " / " + selectedTag);

        state = SpawnRequest;
        stateText = "SPAWNING - W" + Num(waveIndex) + "/" + Num(wavesInRoom) + " (" + Num(expectedWaveSpawnCount) + " foes across 12 room anchors)";
        spawnCutoff = now + SpawnTimeoutSeconds;
        observeDeadline = spawnCutoff;
        UpdateHud();

        for (int i = 0; i < mobTags.Count; i++)
        {
            string tagStr = mobTags[i];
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
        Say(IsBossRoom(roundNo) ? ("首领现身：" + selectedTag) : ("第 " + Num(roundNo) + " 关 · 第 " + Num(waveIndex) + "/" + Num(wavesInRoom) + " 波敌人已刷出（共 " + Num(mobTags.Count) + " 只）"), 6f);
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

        // 0.4.2: Play authentic MCD2 native mob-spawn VFX & audio on every Rift enemy spawn!
        if (heroInRiftMap)
        {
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

        // Safe fallback if R8 SupremeEvoker fails to spawn: retry with proven Witch.Type3 so run never soft-locks
        if (heroInRiftMap && IsBossRoom(roundNo) && sender.TagString == "SW.Mob.SupremeEvoker" && !bossFallbackUsed)
        {
            bossFallbackUsed = true;
            RecordSpawn(sender, "retry-witch");
            var spawn = USubsystemBlueprintLibrary.GetWorldSubsystem(this, Unreal.ClassOf<UActorSpawnSubsystem>()) as UActorSpawnSubsystem;
            var player = World.Player(this);
            if (spawn != null && player != null)
            {
                var fb = UGameplayStatics.SpawnObject(Unreal.ClassOf<RiftBossTicket>(), this) as RiftBossTicket;
                if (fb != null)
                {
                    FGameplayTag tag = GameUI.Tag("SW.Mob.Witch.Type3");
                    fb.Bind(this, tag, "SW.Mob.Witch.Type3", 0);
                    activeTickets.Add(fb);
                    ticket = fb;
                    RecordSpawn(fb, "request");
                    expectedWaveSpawnCount++;
                    selectedTag = "SW.Mob.Witch.Type3";
                    var at = FindSafeEnemySpawnLocation(0, 1, player);
                    var tf = UKismetMathLibrary.MakeTransform(at, new FRotator { Pitch = 0, Yaw = 180, Roll = 0 }, new FVector { X = 1f, Y = 1f, Z = 1f });
                    spawn.RequestSpawnActorBP(tag, tf, EActorSpawnPriority.EPriority_Normal, this, null, ESpawnActorCollisionHandlingMethod.AlwaysSpawn, fb, null);
                    return;
                }
            }
        }

        if (state == SpawnRequest && waveSpawnedCount == 0 && waveFailedCount >= expectedWaveSpawnCount)
        {
            FailRound("native-spawn-failed");
        }
    }

}
