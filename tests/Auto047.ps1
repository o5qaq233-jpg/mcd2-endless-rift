$ErrorActionPreference = 'Stop'
$probeDir = Resolve-Path "$PSScriptRoot/../probes/RiftBossProbe-0.4.7"

function Read-SourceFile([string]$name) {
    $p = Join-Path $probeDir $name
    if (-not (Test-Path $p)) {
        throw "MISSING_SOURCE_FILE: $name (TDD Red)"
    }
    return Get-Content -LiteralPath $p -Raw -Encoding UTF8
}

$src = ""
$src += (Read-SourceFile "RiftLootGuard.cs") + "`n"
$src += (Read-SourceFile "RiftEnemyRoster.cs") + "`n"
$src += (Read-SourceFile "RiftFinalBoss.cs") + "`n"
$src = $src -replace '(?m)^using .*\r?\n', ''
$src = $src -replace '(?m)^namespace RiftBossProbe;\r?\n', ''

$stubs = @'
using System;
using System.Collections.Generic;
using System.Linq;

public class UObject { public bool Alive = true; public string ObjName = "Obj"; public string ClassDisplayName = "UObject"; }
public class UClass { public Type ClrType; public string DisplayName = "UObject"; }
public struct FVector { public double X; public double Y; public double Z; }
public struct FRotator { public double Pitch; public double Yaw; public double Roll; }
public struct FName { public string Value; public override string ToString() { return Value ?? ""; } public static implicit operator FName(string s) { return new FName { Value = s }; } }
public struct FGameplayTag { public FName TagName; }
public struct FGameplayAttribute { public string Name; }
public struct FSWSessionUID { public ulong UID; }
public struct FItemData { public FSWSessionUID SessionUID; public FGameplayTag TypeTag; }
public struct FInventoryEntry { public FItemData ItemData; public int StackCount; public FGameplayTag EquippedSlot; }
public struct FGameplayAbilitySpecHandle { public int Id; }
public struct FGameplayAbilityActivationInfo { public int Mode; }
public class UGameplayAbility : UObject {}
public class USWCommonGameplayAbility : UGameplayAbility {}
public class UGA_DropItem : USWCommonGameplayAbility {}
public struct FGameplayAbilitySpec
{
    public UGameplayAbility Ability;
    public FGameplayAbilitySpecHandle Handle;
    public FGameplayAbilityActivationInfo ActivationInfo;
    public byte ActiveCount;
}
public struct FGameplayAbilitySpecContainer
{
    public List<FGameplayAbilitySpec> Items;
}
public class UActorComponent : UObject
{
    public bool Active = true;
    public bool Destroyed = false;
    public void Deactivate() { Active = false; }
    public void K2_DestroyComponent(UObject o) { Destroyed = true; Alive = false; }
}
public class ULootDropComponent : UActorComponent
{
    public bool TornDown = false;
    public void TearDownComponent() { TornDown = true; }
}
public class UWalkPickupComponent : UActorComponent
{
    public bool PullInItem = true;
    public float CollisionDistance = 120f;
    public bool AllowPickupWhenDead = false;
    public APlayerCharacter TargetPlayer;
    public bool ResetCalled = false;
    public void ResetPickup() { ResetCalled = true; }
}
public class UPickupItemComponent : UActorComponent {}
public class UAbilitySystemComponent : UActorComponent
{
    public FGameplayAbilitySpecContainer ActivatableAbilities = new FGameplayAbilitySpecContainer { Items = new List<FGameplayAbilitySpec>() };
    public float Emeralds = 500f;
    public bool EmeraldsReadable = true;
    public List<int> ClearedAbilityHandles = new List<int>();
    public List<int> CancelledAbilityHandles = new List<int>();
    public void ClearAbility(FGameplayAbilitySpecHandle h)
    {
        ClearedAbilityHandles.Add(h.Id);
        ActivatableAbilities.Items.RemoveAll(s => s.Handle.Id == h.Id);
    }
    public void ServerCancelAbility(FGameplayAbilitySpecHandle h, FGameplayAbilityActivationInfo info)
    {
        CancelledAbilityHandles.Add(h.Id);
    }
    public float GetGameplayAttributeValue(FGameplayAttribute attr, out bool found)
    {
        if (attr.Name == "Emeralds" && EmeraldsReadable) { found = true; return Emeralds; }
        found = false; return 0f;
    }
}
public static class USWCoreGASUtil
{
    public static bool TryGetAttributeSlow(UAbilitySystemComponent asc, string name, out FGameplayAttribute attr)
    {
        attr = new FGameplayAttribute { Name = name };
        return asc != null && name == "Emeralds" && asc.EmeraldsReadable;
    }
}
public class UInventoryManagerComponent : UActorComponent
{
    public List<FInventoryEntry> Items = new List<FInventoryEntry>();
    public static UInventoryManagerComponent GetComponent(AActor a) { var b = a as ABaseCharacter; return b != null ? b.InventoryManagerComponent : null; }
    public List<FInventoryEntry> GetAllItems() { return new List<FInventoryEntry>(Items); }
}
public class AActor : UObject
{
    public FVector Location;
    public AActor OwnerActor;
    public APawn InstigatorPawn;
    public string TypeTagStr = "";
    public List<UActorComponent> Components = new List<UActorComponent>();
    public FVector K2_GetActorLocation() { return Location; }
    public AActor GetOwner() { return OwnerActor; }
    public APawn GetInstigator() { return InstigatorPawn; }
    public void K2_DestroyActor() { Alive = false; }
    public UActorComponent GetComponentByClass(UClass cls) { return Components.FirstOrDefault(c => c != null && c.Alive && cls.ClrType.IsAssignableFrom(c.GetType())); }
}
public class APawn : AActor {}
public class ABaseCharacter : APawn
{
    public UAbilitySystemComponent AbilitySystemComponent = new UAbilitySystemComponent();
    public UInventoryManagerComponent InventoryManagerComponent = new UInventoryManagerComponent();
    public bool Hostile = true;
    public bool IsHostileTowards(ABaseCharacter other) { return Hostile; }
}
public class APlayerCharacter : ABaseCharacter {}
public class ALootActor : AActor {}
public static class USWTypeComponent
{
    public static FGameplayTag GetTypeTagFromActor(AActor target, bool evenIfStale)
    {
        return new FGameplayTag { TagName = new FName { Value = target != null ? target.TypeTagStr : "" } };
    }
}
public static class UKismetSystemLibrary
{
    public static bool IsValid(UObject o) { return o != null && o.Alive; }
    public static string GetObjectName(UObject o) { return o != null ? o.ObjName : ""; }
    public static string GetClassDisplayName(UClass c) { return c != null ? c.DisplayName : ""; }
}
public static class UGameplayStatics
{
    public static UObject SpawnObject(UClass cls, UObject outer) { return (UObject)Activator.CreateInstance(cls.ClrType); }
    public static UClass GetObjectClass(UObject o) { return new UClass { ClrType = o.GetType(), DisplayName = o.ClassDisplayName }; }
    public static void GetAllActorsOfClass(UObject ctx, UClass cls, out List<AActor> list)
    {
        list = StubWorld.Actors.Where(a => a != null && a.Alive && cls.ClrType.IsAssignableFrom(a.GetType())).ToList();
    }
}
public static class Unreal
{
    public static UClass ClassOf<T>() { return new UClass { ClrType = typeof(T), DisplayName = typeof(T).Name }; }
}
public static class USWGameplayUtil
{
    public static int TeardownCalls;
    public static void DeprecatedActorTeardown(AActor a) { TeardownCalls++; }
}
public static class StubWorld
{
    public static List<AActor> Actors = new List<AActor>();
    public static void Reset() { Actors.Clear(); }
}
'@

$tail = @'
public static class Auto047Check
{
    static void Check(bool cond, string msg)
    {
        if (!cond) throw new Exception("ASSERT_FAIL: " + msg);
    }

    static ABaseCharacter MakeMob(string name, string tag, FVector pos, bool withLootComp, bool withDropAbility)
    {
        var m = new ABaseCharacter { ObjName = name, ClassDisplayName = name, TypeTagStr = tag, Location = pos };
        if (withLootComp) m.Components.Add(new ULootDropComponent { ObjName = name + "_LootComp" });
        if (withDropAbility)
        {
            m.AbilitySystemComponent.ActivatableAbilities.Items.Add(new FGameplayAbilitySpec
            {
                Ability = new UGA_DropItem { ObjName = "GA_DropItem_C", ClassDisplayName = "GA_DropItem" },
                Handle = new FGameplayAbilitySpecHandle { Id = 77 }
            });
        }
        StubWorld.Actors.Add(m);
        return m;
    }

    static AActor MakePickup(string name, string tag, FVector pos, bool walkPickup, bool itemPickup)
    {
        var a = new AActor { ObjName = name, ClassDisplayName = name, TypeTagStr = tag, Location = pos };
        if (walkPickup) a.Components.Add(new UWalkPickupComponent { ObjName = name + "_Walk" });
        if (itemPickup) a.Components.Add(new UPickupItemComponent { ObjName = name + "_Item" });
        StubWorld.Actors.Add(a);
        return a;
    }

    public static string Run()
    {
        var emptyActors = new List<AActor>();
        var emptyUids = new List<ulong>();

        // === SLICE 1: 008 RiftLootGuard ===
        StubWorld.Reset();
        var ctx = new UObject();
        var hero = new APlayerCharacter { ObjName = "Hero", Location = new FVector { X = 0, Y = 0, Z = 9596 } };
        hero.AbilitySystemComponent.Emeralds = 500f;
        hero.InventoryManagerComponent.Items.Add(new FInventoryEntry
        {
            ItemData = new FItemData { SessionUID = new FSWSessionUID { UID = 101 }, TypeTag = new FGameplayTag { TagName = "SW.Item.Sword" } },
            StackCount = 1
        });
        StubWorld.Actors.Add(hero);

        // Pre-existing Overworld pickup & control mob (Z=10, far outside Rift Z=+9596)
        var overworldEmerald = MakePickup("BP_Emerald_OW", "SW.Item.Currency.Emerald", new FVector { X = 120, Y = 40, Z = 10 }, true, false);
        var overworldMob = MakeMob("BP_Zombie_OW", "SW.Mob.Zombie", new FVector { X = 300, Y = 100, Z = 10 }, true, true);
        var guard = UGameplayStatics.SpawnObject(Unreal.ClassOf<RiftLootGuard>(), ctx) as RiftLootGuard;
        Check(guard != null, "008 RiftLootGuard spawns via SpawnObject");

        // Before entering Rift: Overworld control mob must remain untouched!
        guard.SuppressMobDrops(overworldMob, "normal", "SW.Mob.Zombie");
        Check(!((ULootDropComponent)overworldMob.Components[0]).TornDown && overworldMob.AbilitySystemComponent.ClearedAbilityHandles.Count == 0,
            "008 inactive guard does NOT touch Overworld control mob");

        // Enter Rift session
        guard.BeginRiftSession(ctx, hero);
        var roomCenter = new FVector { X = 0, Y = 0, Z = 9596 };

        // 1) Normal mob, Boss, Summon each suppressed; projectile actor is ignored without false capability gap!
        var riftNormal = MakeMob("BP_Zombie_Rift", "SW.Mob.Zombie", new FVector { X = 200, Y = 0, Z = 9596 }, true, true);
        var riftBoss = MakeMob("BP_Illager_SupremeEvoker", "SW.Mob.SupremeEvoker", new FVector { X = 350, Y = 0, Z = 9596 }, true, true);
        var riftSummon = MakeMob("BP_Vex_Summon", "SW.Mob.Vex", new FVector { X = 280, Y = 120, Z = 9596 }, true, true);
        var projectile = new AActor { ObjName = "BP_WitchPotionProj_1", ClassDisplayName = "BP_WitchPotionProj_C", Location = new FVector { X = 220, Y = 0, Z = 9596 } };
        StubWorld.Actors.Add(projectile);

        Check(guard.SuppressMobDrops(riftNormal, "normal", "SW.Mob.Zombie"), "008 normal mob suppressed");
        Check(guard.SuppressMobDrops(riftBoss, "boss", "SW.Mob.SupremeEvoker"), "008 boss mob suppressed");
        Check(guard.SuppressMobDrops(riftSummon, "summon", "SW.Mob.Vex"), "008 summon mob suppressed");
        Check(!guard.SuppressMobDrops(projectile, "summon", "unknown") && guard.CapabilityGapCount == 0,
            "008 ignores non-character projectile without recording false capability gap");

        Check(((ULootDropComponent)riftNormal.Components[0]).TornDown && riftNormal.AbilitySystemComponent.ClearedAbilityHandles.Contains(77), "008 normal mob loot component torn down & GA_DropItem cleared");
        Check(((ULootDropComponent)riftBoss.Components[0]).TornDown && riftBoss.AbilitySystemComponent.ClearedAbilityHandles.Contains(77), "008 boss loot component torn down & GA_DropItem cleared");
        Check(((ULootDropComponent)riftSummon.Components[0]).TornDown && riftSummon.AbilitySystemComponent.ClearedAbilityHandles.Contains(77), "008 summon loot component torn down & GA_DropItem cleared");

        // 2) Death-point ground pickup inside Rift arena intercepts emeralds & gear ONLY;
        //    PRESERVES Soul orbs, combat consumables/arrows/food/potions, AND Overworld drops!
        var riftEmerald = MakePickup("BP_Emerald_Rift", "SW.Item.Currency.Emerald", new FVector { X = 205, Y = 5, Z = 9596 }, true, false);
        var riftGear = MakePickup("BP_DroppedGear_Rift", "SW.Item.GreatAxe", new FVector { X = 355, Y = 10, Z = 9596 }, true, true);
        var riftSoul = MakePickup("BP_Soul_Rift", "SW.Item.Currency.Soul", new FVector { X = 210, Y = 0, Z = 9596 }, true, false);
        var riftArrow = MakePickup("BP_ArrowBundle_Rift", "SW.Item.Consumable.Arrow", new FVector { X = 215, Y = 0, Z = 9596 }, true, false);
        var riftFood = MakePickup("BP_Food_Bread_Rift", "SW.Item.Food.Bread", new FVector { X = 225, Y = 0, Z = 9596 }, true, false);
        var owNewDrop = MakePickup("BP_Emerald_OW_Fresh", "SW.Item.Currency.Emerald", new FVector { X = 310, Y = 110, Z = 10 }, true, false);

        int intercepted = guard.InterceptArenaDeathPointDrops(ctx, hero, roomCenter, 1800, 1400, emptyActors);
        Check(intercepted == 2, "008 intercepts exact 2 Rift emerald/equipment drops (got " + intercepted + ")");
        Check(!riftEmerald.Alive && !((UWalkPickupComponent)riftEmerald.Components[0]).PullInItem, "008 neutralizes PullInItem & destroys Rift emerald");
        Check(!riftGear.Alive, "008 destroys Rift dropped gear");
        Check(riftSoul.Alive && riftArrow.Alive && riftFood.Alive, "008 preserves Soul orb, arrows, and combat food");
        Check(overworldEmerald.Alive && owNewDrop.Alive, "008 NEVER touches Overworld drops (no global map wipe)");

        // 3) Audit normal, boss, summon, delayed kills -> unique collision-free RGLOT047 markers!
        string mNorm = guard.AuditMobKill("sess1", 1, 1, 1, hero, new List<AActor> { riftNormal }, "normal", "SW.Mob.Zombie", emptyUids);
        string mBoss = guard.AuditMobKill("sess1", 1, 8, 1, hero, new List<AActor> { riftBoss }, "boss", "SW.Mob.SupremeEvoker", emptyUids);
        string mSum = guard.AuditMobKill("sess1", 1, 8, 1, hero, new List<AActor> { riftSummon }, "summon", "SW.Mob.Vex", emptyUids);
        string mDel = guard.AuditMobKill("sess1", 1, 8, 1, hero, emptyActors, "delayed", "quarantine", emptyUids);
        Check(mNorm != mBoss && mBoss != mSum && mSum != mDel, "008 RGLOT047 filenames are strictly unique across normal/boss/summon/delayed");
        Check(mNorm.Contains("_q1_normal_") && mNorm.Contains("_em0_it0_stk0_gapnone"), "008 clean normal kill audit: " + mNorm);
        Check(mBoss.Contains("_q2_boss_") && mBoss.Contains("_gapnone"), "008 clean boss kill audit: " + mBoss);
        Check(mSum.Contains("_q3_summon_") && mSum.Contains("_gapnone"), "008 clean summon kill audit: " + mSum);
        Check(mDel.Contains("_q4_delayed_") && mDel.Contains("_gapnone"), "008 clean delayed Quarantine audit: " + mDel);

        // 4) Capability gap honesty:
        //    a) Missing pre-drop hook + emerald leak + new item leak + existing StackCount growth
        var gapMob = MakeMob("BP_Custom_NoHook", "SW.Mob.Witch", new FVector { X = 400, Y = 0, Z = 9596 }, false, false);
        guard.SuppressMobDrops(gapMob, "boss", "SW.Mob.Witch");
        hero.AbilitySystemComponent.Emeralds = 507f;
        var grownEntry = hero.InventoryManagerComponent.Items[0];
        grownEntry.StackCount = 3; // +2 stack leak on existing UID 101!
        hero.InventoryManagerComponent.Items[0] = grownEntry;
        hero.InventoryManagerComponent.Items.Add(new FInventoryEntry
        {
            ItemData = new FItemData { SessionUID = new FSWSessionUID { UID = 999 }, TypeTag = new FGameplayTag { TagName = "SW.Item.Bow" } },
            StackCount = 1
        });
        string mGap = guard.AuditMobKill("sess1", 1, 4, 1, hero, new List<AActor> { gapMob }, "boss", "SW.Mob.Witch", emptyUids);
        Check(mGap.Contains("_em7_it1_stk2_") && mGap.Contains("no-pre-drop-hook") && mGap.Contains("emerald-leak") && mGap.Contains("item-leak") && mGap.Contains("stack-leak"),
            "008 reports honest hook/emerald/item/stack gaps: " + mGap);

        //    b) Attribute/Inventory read failure must NEVER silently report gapnone!
        hero.AbilitySystemComponent.EmeraldsReadable = false;
        var savedInv = hero.InventoryManagerComponent;
        hero.InventoryManagerComponent = null;
        string mReadFail = guard.AuditMobKill("sess1", 1, 4, 1, hero, emptyActors, "delayed", "read-check", emptyUids);
        Check(mReadFail.Contains("read-emeralds-failed") && mReadFail.Contains("read-inventory-failed") && !mReadFail.Contains("_gapnone"),
            "008 explicitly reports read failures instead of silent zero: " + mReadFail);
        hero.AbilitySystemComponent.EmeraldsReadable = true;
        hero.InventoryManagerComponent = savedInv;

        // 5) Overworld mob still untouched after Rift ends
        guard.EndRiftSession();
        Check(!((ULootDropComponent)overworldMob.Components[0]).TornDown && overworldEmerald.Alive && owNewDrop.Alive, "008 Overworld state intact after EndRiftSession");

        // === SLICE 2: 029 RiftEnemyRoster ===
        var roster = UGameplayStatics.SpawnObject(Unreal.ClassOf<RiftEnemyRoster>(), ctx) as RiftEnemyRoster;
        Check(roster != null, "029 RiftEnemyRoster spawns via SpawnObject");

        // 1) Verified 1.2.2.0 tag check distinguishes valid vs invalid tags + unified IsRangedOrCaster
        Check(roster.IsVerifiedMobTag("SW.Mob.Zombie") && roster.IsVerifiedMobTag("SW.Mob.SkeletonStray") && roster.IsVerifiedMobTag("SW.Mob.Geomancer") && roster.IsVerifiedMobTag("SW.Mob.SupremeEvoker"),
            "029 verified 1.2.2.0 tags pass validation");
        Check(!roster.IsVerifiedMobTag("SW.Mob.Necromancer") && !roster.IsVerifiedMobTag("SW.Mob.Blaze") && !roster.IsVerifiedMobTag("SW.Mob.Boss.Witch"),
            "029 nonexistent 1.2.2.0 tags rejected as invalid-tag");
        Check(roster.IsRangedOrCaster("SW.Mob.Skeleton") && roster.IsRangedOrCaster("SW.Mob.Geomancer") && roster.IsRangedOrCaster("SW.Mob.Enchanter") && roster.IsRangedOrCaster("SW.Mob.Witch.Type3") && roster.IsRangedOrCaster("SW.Mob.SupremeEvoker") && !roster.IsRangedOrCaster("SW.Mob.Zombie"),
            "029 unified IsRangedOrCaster matches ranged/caster roster");

        var rawMixed = new List<string> { "SW.Mob.Zombie", "SW.Mob.Necromancer", "SW.Mob.Creeper", "SW.Mob.Blaze" };
        var filtered = roster.FilterValidTags(rawMixed);
        Check(filtered.Count == 2 && roster.InvalidTagsRejectedCount == 2, "029 FilterValidTags separates 2 valid vs 2 invalid tags");

        // 2) Normal vs Risk route each have >=2 distinct compositions and differ in the same room
        var normalComps = new HashSet<string>();
        var riskComps = new HashSet<string>();
        int[] normalRooms = { 1, 2, 3, 5, 6, 7 };
        foreach (int r in normalRooms)
        {
            string nComp, rComp;
            var nTags = roster.BuildRoomWaveTags(r, false, 1, out nComp);
            var rTags = roster.BuildRoomWaveTags(r, true, 1, out rComp);
            normalComps.Add(nComp);
            riskComps.Add(rComp);
            Check(nComp != rComp, "029 R" + r + " Normal (" + nComp + ") differs from Risk (" + rComp + ")");
            Check(nTags.All(x => roster.IsVerifiedMobTag(x)) && rTags.All(x => roster.IsVerifiedMobTag(x)), "029 R" + r + " all configured tags verified in 1.2.2.0");
            bool nHasMelee = nTags.Any(x => roster.ClassifyMobRole(x) == "melee");
            bool nHasRangedOrArea = nTags.Any(x => roster.ClassifyMobRole(x) == "ranged" || roster.ClassifyMobRole(x) == "area");
            bool rHasArea = rTags.Any(x => roster.ClassifyMobRole(x) == "area");
            Check(nHasMelee && nHasRangedOrArea, "029 R" + r + " Normal wave mixes melee + ranged/area threat");
            Check(rHasArea, "029 R" + r + " Risk wave includes explicit area/disruptor threat");
        }
        Check(normalComps.Count >= 2, "029 Normal route demonstrates >=2 distinct compositions (" + normalComps.Count + ")");
        Check(riskComps.Count >= 2, "029 Risk route demonstrates >=2 distinct compositions (" + riskComps.Count + ")");

        // 3) Spawn placement safety: zero overlap, zero face-spawn, zero wall-clip, zero cover-clip
        var obsMinX = new List<double> { -810, 590, -165 };
        var obsMaxX = new List<double> { -590, 810,  165 };
        var obsMinY = new List<double> { -550, -230, 320 };
        var obsMaxY = new List<double> { -150,  230, 620 };
        var usedPts = new List<FVector>();
        var playerAt = new FVector { X = -680, Y = 320, Z = 9596 };
        string waveComp;
        var waveTags = roster.BuildRoomWaveTags(6, true, 2, out waveComp);
        for (int i = 0; i < waveTags.Count; i++)
        {
            FVector pt = roster.PickSafeSpawnLocation(
                roomCenter, 1800.0, 1400.0,
                obsMinX, obsMaxX, obsMinY, obsMaxY,
                playerAt, usedPts, waveTags[i], 6, 2, i);
            usedPts.Add(pt);
            double dp = Math.Sqrt((pt.X - playerAt.X) * (pt.X - playerAt.X) + (pt.Y - playerAt.Y) * (pt.Y - playerAt.Y));
            Check(dp >= 320.0, "029 spawn #" + i + " not in player face (dist=" + dp + ")");
            Check(Math.Abs(pt.X - roomCenter.X) <= 1800.0 - 180.0 && Math.Abs(pt.Y - roomCenter.Y) <= 1400.0 - 180.0, "029 spawn #" + i + " clear of perimeter walls");
            for (int o = 0; o < obsMinX.Count; o++)
            {
                bool insideObs = pt.X >= obsMinX[o] && pt.X <= obsMaxX[o] && pt.Y >= obsMinY[o] && pt.Y <= obsMaxY[o];
                Check(!insideObs, "029 spawn #" + i + " does not clip cover obstacle #" + o);
            }
            for (int prev = 0; prev < i; prev++)
            {
                double de = Math.Sqrt((pt.X - usedPts[prev].X) * (pt.X - usedPts[prev].X) + (pt.Y - usedPts[prev].Y) * (pt.Y - usedPts[prev].Y));
                Check(de >= 180.0, "029 spawn #" + i + " does not overlap spawn #" + prev + " (dist=" + de + ")");
            }
        }
        Check(roster.OverlapViolations == 0 && roster.FaceSpawnViolations == 0 && roster.WallOrCoverViolations == 0, "029 zero placement violations recorded");

        // === SLICE 3: 030 RiftFinalBoss ===
        StubWorld.Reset();
        hero.Alive = true;
        hero.Location = new FVector { X = -600, Y = 0, Z = 9596 };
        StubWorld.Actors.Add(hero);
        var owBystander = MakeMob("BP_Zombie_OW_Safe", "SW.Mob.Zombie", new FVector { X = 0, Y = 0, Z = 10 }, true, true);
        // Player friendly pets inside Room 8 (Wolf + IronGolem + generic non-hostile companion)
        var petWolf = MakeMob("BP_Wolf_Pet_1", "SW.Mob.Wolf", new FVector { X = -520, Y = 80, Z = 9596 }, false, false);
        petWolf.Hostile = false;
        var petGolem = MakeMob("BP_IronGolem_Pet_1", "SW.Mob.IronGolem", new FVector { X = -500, Y = -80, Z = 9596 }, false, false);
        petGolem.Hostile = false;
        guard.BeginRiftSession(ctx, hero);

        var bossCtrl = UGameplayStatics.SpawnObject(Unreal.ClassOf<RiftFinalBoss>(), ctx) as RiftFinalBoss;
        Check(bossCtrl != null, "030 RiftFinalBoss spawns via SpawnObject");

        // Case 0: Movement-only ability (GA_Flank / GA_EngageTargetMovement) MUST NOT count as Boss skill -> TargetBossPassed == false!
        bossCtrl.BeginBossEncounter(8, "SW.Mob.SupremeEvoker");
        var quietEvoker = MakeMob("BP_Illager_SupremeEvoker_Quiet", "SW.Mob.SupremeEvoker", new FVector { X = 350, Y = 0, Z = 9596 }, true, true);
        quietEvoker.ClassDisplayName = "BP_Illager_SupremeEvoker_C";
        quietEvoker.AbilitySystemComponent.ActivatableAbilities.Items.Add(new FGameplayAbilitySpec
        {
            Ability = new USWCommonGameplayAbility { ObjName = "GA_Flank_0", ClassDisplayName = "GA_Flank" },
            Handle = new FGameplayAbilitySpecHandle { Id = 88 },
            ActiveCount = 1
        });
        bossCtrl.OnBossSpawned(quietEvoker, false);
        var quietWave = new List<AActor> { quietEvoker };
        bossCtrl.ObserveTick(ctx, quietEvoker, roomCenter, 2600.0, 2000.0, hero, quietWave, guard);
        Check(bossCtrl.SkillCastCount == 0, "030 movement GAS ability GA_Flank is NOT counted as boss skill");
        Check(bossCtrl.AdoptedSummons.Count == 0, "030 player Wolf & IronGolem are NEVER adopted as boss summons");
        bossCtrl.SettleBossDeathOnce(ctx, quietEvoker, roomCenter, 2600.0, 2000.0, hero, quietWave, guard);
        Check(!bossCtrl.TargetBossPassed && !bossCtrl.EncounterActive, "030 0-skill Boss death gives TargetBossPassed=false and resets EncounterActive=false");
        Check(petWolf.Alive && petGolem.Alive, "030 player Wolf & IronGolem survive boss death cleanup untouched");

        // Case A: Real Target Boss (SW.Mob.SupremeEvoker) spawns, casts real skills, summons adds + hazards, settles ONCE!
        bossCtrl.BeginBossEncounter(8, "SW.Mob.SupremeEvoker");
        var evoker = MakeMob("BP_Illager_SupremeEvoker_C_1", "SW.Mob.SupremeEvoker", new FVector { X = 350, Y = 0, Z = 9596 }, true, true);
        evoker.ClassDisplayName = "BP_Illager_SupremeEvoker_C";
        evoker.AbilitySystemComponent.ActivatableAbilities.Items.Add(new FGameplayAbilitySpec
        {
            Ability = new USWCommonGameplayAbility { ObjName = "GA_RangedAttackFromSocket_0", ClassDisplayName = "GA_RangedAttackFromSocket" },
            Handle = new FGameplayAbilitySpecHandle { Id = 91 },
            ActiveCount = 1
        });
        bossCtrl.OnBossSpawned(evoker, false);
        Check(bossCtrl.IsTargetBoss && bossCtrl.ActualClassName == "BP_Illager_SupremeEvoker_C" && bossCtrl.ActualTypeTag == "SW.Mob.SupremeEvoker",
            "030 records real target boss class & tag");

        var shield = new AActor { ObjName = "BP_SupremeEvokerShield_0", ClassDisplayName = "BP_SupremeEvokerShield_C", Location = new FVector { X = 350, Y = 0, Z = 9596 } };
        var fang = new AActor { ObjName = "BP_Evoker_FangTrap_0", ClassDisplayName = "BP_Evoker_FangTrap_C", Location = new FVector { X = -100, Y = 40, Z = 9596 } };
        var vex = MakeMob("BP_Vex_C_1", "SW.Mob.Vex", new FVector { X = 260, Y = 120, Z = 9596 }, true, true);
        vex.ClassDisplayName = "BP_Vex_C";
        StubWorld.Actors.Add(shield);
        StubWorld.Actors.Add(fang);

        var waveKnown = new List<AActor> { evoker };
        bossCtrl.ObserveTick(ctx, evoker, roomCenter, 2600.0, 2000.0, hero, waveKnown, guard);
        Check(bossCtrl.SkillCastCount >= 1 && bossCtrl.FirstSkillName.Contains("GA_RangedAttackFromSocket"),
            "030 observes real boss skill cast: " + bossCtrl.FirstSkillName);
        Check(bossCtrl.AdoptedSummons.Contains(vex) && !bossCtrl.AdoptedSummons.Contains(petWolf) && !bossCtrl.AdoptedSummons.Contains(petGolem),
            "030 adopts hostile Vex summon ONLY (excludes player pets)");
        Check(((ULootDropComponent)vex.Components[0]).TornDown, "030 suppresses boss summon drops via 008 RiftLootGuard");
        Check(bossCtrl.ActiveHazards.Contains(shield) && bossCtrl.ActiveHazards.Contains(fang),
            "030 tracks boss shield and fang trap hazards");

        bool firstSettle = bossCtrl.SettleBossDeathOnce(ctx, evoker, roomCenter, 2600.0, 2000.0, hero, waveKnown, guard);
        bool secondSettle = bossCtrl.SettleBossDeathOnce(ctx, evoker, roomCenter, 2600.0, 2000.0, hero, waveKnown, guard);
        Check(firstSettle && !secondSettle && bossCtrl.SettlementCount == 1, "030 boss death settles strictly ONCE");
        Check(bossCtrl.TargetBossPassed && !bossCtrl.FallbackUsed && !bossCtrl.EncounterActive, "030 real SupremeEvoker counts as TargetBossPassed & resets EncounterActive");
        Check(!vex.Alive && !shield.Alive && !fang.Alive, "030 cleans up boss summons and lingering attack hazards");
        Check(petWolf.Alive && petGolem.Alive, "030 player Wolf & IronGolem still alive after real Boss settlement");
        Check(evoker.AbilitySystemComponent.CancelledAbilityHandles.Contains(91), "030 cancels active boss ability on settlement");
        Check(owBystander.Alive, "030 NEVER touches Overworld actors during boss cleanup");
        string mBossPass = bossCtrl.BuildTelemetryMarker("sessA", 1);
        Check(mBossPass.Contains("_fb0_tpass1_") && mBossPass.Contains("_settle1_"), "030 target boss telemetry: " + mBossPass);

        // Case B: Fallback to Witch.Type3 -> MUST NOT count as target boss pass!
        bossCtrl.BeginBossEncounter(8, "SW.Mob.SupremeEvoker");
        bossCtrl.OnFallbackTriggered("native-spawn-failed", "SW.Mob.Witch.Type3");
        var fbWitch = MakeMob("BP_Witch_SoulStated_C_9", "SW.Mob.Witch.Type3", new FVector { X = 350, Y = 0, Z = 9596 }, true, true);
        fbWitch.ClassDisplayName = "BP_Witch_SoulStated_C";
        bossCtrl.OnBossSpawned(fbWitch, true);
        Check(bossCtrl.FallbackUsed && !bossCtrl.IsTargetBoss, "030 fallback marks FallbackUsed=true and IsTargetBoss=false");
        bool fbSettle1 = bossCtrl.SettleBossDeathOnce(ctx, fbWitch, roomCenter, 2600.0, 2000.0, hero, new List<AActor> { fbWitch }, guard);
        bool fbSettle2 = bossCtrl.SettleBossDeathOnce(ctx, fbWitch, roomCenter, 2600.0, 2000.0, hero, new List<AActor> { fbWitch }, guard);
        Check(fbSettle1 && !fbSettle2 && bossCtrl.SettlementCount == 1 && !bossCtrl.EncounterActive, "030 fallback boss also settles strictly ONCE & resets EncounterActive");
        Check(!bossCtrl.TargetBossPassed && bossCtrl.RoomClearedWithFallback, "030 fallback Witch kill NEVER counts as TargetBossPassed!");
        string mBossFb = bossCtrl.BuildTelemetryMarker("sessB", 1);
        Check(mBossFb.Contains("_fb1_tpass0_") && mBossFb.Contains("_settle1_"), "030 fallback telemetry clearly marks fb1 & tpass0: " + mBossFb);

        return "AUTO_047_UNIT_OK";
    }
}
'@

$code = $stubs + "`n" + $src + "`n" + $tail
Add-Type -TypeDefinition $code -Language CSharp -IgnoreWarnings
Write-Output ([Auto047Check]::Run())
