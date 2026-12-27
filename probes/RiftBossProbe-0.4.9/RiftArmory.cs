using NeoRune;
using System.Collections.Generic;
using UE.CoreUObject;
using UE.Dungeons;
using UE.Engine;
using UE.GameplayAbilities;
using UE.GameplayTags;
using UE.InventorySystem;
using UE.SWCoreGameplay;
using UE.SWCoreGAS;

namespace RiftBossProbe;

/// <summary>
/// Crash-safe persistent recovery journal for the independent Endless Rift Armory.
/// Persists the exact Overworld equipped snapshot (all 12 slots incl. Pet Talismans), baseline inventory UIDs,
/// Rift-owned clone/preset UIDs, and pre-Rift Emerald count for guarded recovery. Never infer ownership from inventory differences.
/// </summary>
public struct RiftArmoryRecoverySave
{
    public bool Active;
    public string Mode;
    public float SavedEmeralds;
    public List<string> OriginalSlotTags;
    public List<ulong> OriginalSlotUids;
    public List<string> OriginalSlotItemTags;
    public List<ulong> BaselineUids;
    public List<ulong> RiftOwnedUids;
    public List<string> OwnedTypes;
    public string Owner;
}

/// <summary>
/// Independent Roguelike Armory for Endless Rift 0.4.6:
/// 1) Modeled after MCD1 Tower progression: each preset starts with a lean 3-item starter kit (1 base weapon +
///    1 chest armor + 1 signature artifact/talisman) so the player grows stronger piece-by-piece via post-room
///    gear progression cards and merchant upgrades instead of starting overpowered with a 10-piece full set.
/// 2) Fixes 0.4.3 pets0 telemetry bug by explicitly equipping spawned Talisman items into Talisman.Slot1..3.
/// 3) Strictly isolates all 12 slots (including non-salvageable Pet Talismans via SetItemStackCount(uid, 0))
///    and restores ATR_Currency.Emeralds to the exact pre-Rift baseline on exit or crash recovery.
/// </summary>
public class RiftArmory : UObject
{
    public const string RecoverySlotName = "RiftArmoryRecovery";

    public static List<string> GetAllEquipmentSlots()
    {
        var s = new List<string>();
        s.Add("SW.ItemSlot.Equipment.MeleeWeapon");
        s.Add("SW.ItemSlot.Equipment.RangedWeapon");
        s.Add("SW.ItemSlot.Equipment.Armor.Helmet");
        s.Add("SW.ItemSlot.Equipment.Armor.Chest");
        s.Add("SW.ItemSlot.Equipment.Armor.Leggings");
        s.Add("SW.ItemSlot.Equipment.Armor.Boots");
        s.Add("SW.ItemSlot.Equipment.Artifact.Slot1");
        s.Add("SW.ItemSlot.Equipment.Artifact.Slot2");
        s.Add("SW.ItemSlot.Equipment.Artifact.Slot3");
        s.Add("SW.ItemSlot.Equipment.Talisman.Slot1");
        s.Add("SW.ItemSlot.Equipment.Talisman.Slot2");
        s.Add("SW.ItemSlot.Equipment.Talisman.Slot3");
        return s;
    }

    public bool SessionActive;
    public string ActiveMode;
    public float SavedOverworldEmeralds;
    public List<string> OriginalSlotTags;
    public List<ulong> OriginalSlotUids;
    public List<string> OriginalSlotItemTags;
    public List<ulong> BaselineUids;
    public List<ulong> RiftOwnedUids;
    public List<string> OwnedTypes;
    public string Owner;
    public List<string> ActiveRiftItemTags;
    public int EquippedPetTalismans;
    public int UpgradesApplied;
    public int SwapsApplied;
    public int ProgressionGrants;
    public int RecoveriesRun;
    public int EmeraldsRestoredCount;
    public string LastFailReason;

    public void EnsureLists()
    {
        if (ActiveMode == null) ActiveMode = "none";
        if (LastFailReason == null) LastFailReason = "";
        if (OriginalSlotTags == null) OriginalSlotTags = new List<string>();
        if (OriginalSlotUids == null) OriginalSlotUids = new List<ulong>();
        if (OriginalSlotItemTags == null) OriginalSlotItemTags = new List<string>();
        if (BaselineUids == null) BaselineUids = new List<ulong>();
        if (RiftOwnedUids == null) RiftOwnedUids = new List<ulong>();
        if (ActiveRiftItemTags == null) ActiveRiftItemTags = new List<string>();
    }

    static float ReadEmeralds(ABaseCharacter hero)
    {
        if (hero == null || !UKismetSystemLibrary.IsValid(hero)) return -1f;
        var asc = hero.AbilitySystemComponent;
        if (asc == null || !UKismetSystemLibrary.IsValid(asc)) return -1f;
        FGameplayAttribute attr;
        if (!USWCoreGASUtil.TryGetAttributeSlow(asc, "Emeralds", out attr)) return -1f;
        bool found = false;
        float val = asc.GetGameplayAttributeValue(attr, out found);
        return found ? val : -1f;
    }

    void RestoreEmeralds(ABaseCharacter hero, float target)
    {
        if (target < 0f || hero == null || !UKismetSystemLibrary.IsValid(hero)) return;
        var asc = hero.AbilitySystemComponent;
        if (asc == null || !UKismetSystemLibrary.IsValid(asc)) return;
        FGameplayAttribute attr;
        if (USWCoreGASUtil.TryGetAttributeSlow(asc, "Emeralds", out attr))
        {
            USWCoreGASUtil.SetNumericAttributeBase(asc, attr, target);
            EmeraldsRestoredCount++;
        }
    }

    static UInventoryManagerComponent GetInv(ABaseCharacter hero)
    {
        if (hero == null || !UKismetSystemLibrary.IsValid(hero)) return null;
        var inv = UInventoryManagerComponent.GetComponent(hero);
        if (inv != null && UKismetSystemLibrary.IsValid(inv)) return inv;
        var pc = hero as APlayerCharacter;
        if (pc != null && pc.InventoryManagerComponent != null && UKismetSystemLibrary.IsValid(pc.InventoryManagerComponent))
            return pc.InventoryManagerComponent;
        return null;
    }

    static bool ContainsUlong(List<ulong> list, ulong val)
    {
        if (list == null) return false;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] == val) return true;
        }
        return false;
    }

    static string TagToString(FGameplayTag tag)
    {
        return tag.TagName.ToString();
    }

    public bool Pending()
    {
        RiftArmoryRecoverySave rec;
        return SessionActive || (ModSave.Load(RecoverySlotName, out rec) && rec.Active);
    }

    bool SaveRecoveryJournal()
    {
        var rec = new RiftArmoryRecoverySave
        {
            Active = SessionActive,
            Owner = Owner, OwnedTypes = new List<string>(OwnedTypes),
            Mode = ActiveMode,
            SavedEmeralds = SavedOverworldEmeralds,
            OriginalSlotTags = new List<string>(OriginalSlotTags),
            OriginalSlotUids = new List<ulong>(OriginalSlotUids),
            OriginalSlotItemTags = new List<string>(OriginalSlotItemTags),
            BaselineUids = new List<ulong>(BaselineUids),
            RiftOwnedUids = new List<ulong>(RiftOwnedUids),
        };
        return ModSave.Save(RecoverySlotName, rec);
    }

    public bool Matches(UObject ctx, ABaseCharacter hero)
    {
        var actor = ctx as ModActor;
        return actor != null && hero != null && hero == World.Player(ctx) &&
            !string.IsNullOrEmpty(Owner) && actor.ActiveOwner() == Owner;
    }

    public bool RecoverIfNeeded(UObject ctx, ABaseCharacter hero)
    {
        EnsureLists();
        if (SessionActive || hero == null || !UKismetSystemLibrary.IsValid(hero)) return false;
        RiftArmoryRecoverySave rec;
        if (!ModSave.Load(RecoverySlotName, out rec) || !rec.Active) return false;
        Owner = rec.Owner;
        if (!Matches(ctx, hero) || rec.RiftOwnedUids == null || rec.OwnedTypes == null ||
            rec.BaselineUids == null || rec.OriginalSlotTags == null || rec.OriginalSlotUids == null ||
            rec.OriginalSlotItemTags == null || rec.SavedEmeralds < 0f) return false;
        OwnedTypes = new List<string>(rec.OwnedTypes);

        ActiveMode = rec.Mode ?? "recovered";
        SavedOverworldEmeralds = rec.SavedEmeralds;
        OriginalSlotTags = rec.OriginalSlotTags != null ? new List<string>(rec.OriginalSlotTags) : new List<string>();
        OriginalSlotUids = rec.OriginalSlotUids != null ? new List<ulong>(rec.OriginalSlotUids) : new List<ulong>();
        OriginalSlotItemTags = rec.OriginalSlotItemTags != null ? new List<string>(rec.OriginalSlotItemTags) : new List<string>();
        BaselineUids = rec.BaselineUids != null ? new List<ulong>(rec.BaselineUids) : new List<ulong>();
        RiftOwnedUids = rec.RiftOwnedUids != null ? new List<ulong>(rec.RiftOwnedUids) : new List<ulong>();
        SessionActive = true;
        RecoveriesRun++;
        bool ok = EndSession(ctx, hero);
        SessionActive = false;
        return ok;
    }

    /// <summary>
    /// 0.4.6 MCD1-Tower-style lean 3-piece starter kits (1 basic weapon + 1 basic chest + 1 signature tool/talisman).
    /// Remaining armor, off-hand weapon, artifacts and pet talismans are earned room-by-room during the run!
    /// </summary>
    static List<string> BuildPresetItemTags(string preset)
    {
        var tags = new List<string>();
        if (preset == "vanguard")
        {
            tags.Add("SW.Item.Axe");
            tags.Add("SW.Item.StalwartChest");
            tags.Add("SW.Item.Artifact.DeathcapMushroom");
        }
        else if (preset == "ranger")
        {
            tags.Add("SW.Item.Bow");
            tags.Add("SW.Item.ScavengerChest");
            tags.Add("SW.Item.Artifact.Quiver");
        }
        else if (preset == "storm")
        {
            tags.Add("SW.Item.Battlestaff");
            tags.Add("SW.Item.EvocationChest");
            tags.Add("SW.Item.Artifact.LightningRod");
        }
        else if (preset == "keeper")
        {
            tags.Add("SW.Item.Glaive");
            tags.Add("SW.Item.WolfclutchChest");
            tags.Add("SW.Item.Talisman.Wolf");
        }
        return tags;
    }

    /// <summary>
    /// Progressive Tower-style gear unlock sequence per preset: each Gear Progression pick equips the next piece
    /// (secondary weapon -> helmet -> leggings -> boots -> upgraded artifact -> Pet Talisman) inside the isolated Rift Armory.
    /// </summary>
    static List<string> BuildProgressionPool(string preset)
    {
        var pool = new List<string>();
        if (preset == "vanguard")
        {
            pool.Add("SW.Item.Shortbow");
            pool.Add("SW.Item.StalwartHelmet");
            pool.Add("SW.Item.StalwartLeggings");
            pool.Add("SW.Item.StalwartBoots");
            pool.Add("SW.Item.Artifact.IronHideLute");
            pool.Add("SW.Item.GreatAxe");
            pool.Add("SW.Item.Talisman.IronGolem");
        }
        else if (preset == "ranger")
        {
            pool.Add("SW.Item.Dagger");
            pool.Add("SW.Item.ScavengerHelmet");
            pool.Add("SW.Item.ScavengerLeggings");
            pool.Add("SW.Item.ScavengerBoots");
            pool.Add("SW.Item.Artifact.LightningQuiver");
            pool.Add("SW.Item.Longbow");
            pool.Add("SW.Item.Talisman.Wolf");
        }
        else if (preset == "storm")
        {
            pool.Add("SW.Item.Bow");
            pool.Add("SW.Item.EvocationHelmet");
            pool.Add("SW.Item.EvocationLeggings");
            pool.Add("SW.Item.EvocationBoots");
            pool.Add("SW.Item.Artifact.BlizzardStaff");
            pool.Add("SW.Item.Artifact.CorruptedBeacon");
            pool.Add("SW.Item.Talisman.Wolf");
        }
        else if (preset == "keeper")
        {
            pool.Add("SW.Item.Bow");
            pool.Add("SW.Item.WolfclutchHelmet");
            pool.Add("SW.Item.WolfclutchLeggings");
            pool.Add("SW.Item.WolfclutchBoots");
            pool.Add("SW.Item.Artifact.TotemOfRegeneration");
            pool.Add("SW.Item.Artifact.CarapaceOcarina");
            pool.Add("SW.Item.Talisman.IronGolem");
        }
        else
        {
            // External copy-in progression pieces (independent Rift-only upgrades)
            pool.Add("SW.Item.Artifact.DeathcapMushroom");
            pool.Add("SW.Item.Artifact.LightningQuiver");
            pool.Add("SW.Item.Artifact.TotemOfRegeneration");
            pool.Add("SW.Item.Talisman.Wolf");
            pool.Add("SW.Item.Talisman.IronGolem");
        }
        return pool;
    }

    /// <summary>
    /// Explicit Talisman slot equipper (fixes 0.4.3 pets0 where SpawnAndEquipItem placed Talismans in inventory
    /// without binding them to Talisman.Slot1..3).
    /// </summary>
    void EnsureTalismansEquipped(UInventoryManagerComponent inv)
    {
        if (inv == null) return;
        var equippedUids = new List<ulong>();
        var usedSlots = new List<string>();
        var eq = inv.GetEquippedItems();
        if (eq != null)
        {
            foreach (var e in eq)
            {
                equippedUids.Add(e.ItemData.SessionUID.UID);
                string s = TagToString(e.EquippedSlot);
                if (!string.IsNullOrEmpty(s)) usedSlots.Add(s);
            }
        }

        string[] talismanSlots = {
            "SW.ItemSlot.Equipment.Talisman.Slot1",
            "SW.ItemSlot.Equipment.Talisman.Slot2",
            "SW.ItemSlot.Equipment.Talisman.Slot3"
        };

        var allItems = inv.GetAllItems();
        if (allItems == null) return;
        foreach (var entry in allItems)
        {
            ulong uid = entry.ItemData.SessionUID.UID;
            if (!ContainsUlong(RiftOwnedUids, uid) || ContainsUlong(equippedUids, uid)) continue;
            string t = TagToString(entry.ItemData.TypeTag);
            if (string.IsNullOrEmpty(t) || !t.Contains("Talisman")) continue;

            for (int k = 0; k < talismanSlots.Length; k++)
            {
                if (!usedSlots.Contains(talismanSlots[k]))
                {
                    inv.EquipItem(GameUI.Tag(talismanSlots[k]), entry.ItemData.SessionUID);
                    usedSlots.Add(talismanSlots[k]);
                    equippedUids.Add(uid);
                    break;
                }
            }
        }
    }

    bool SpawnTrackedInternal(UObject ctx, ABaseCharacter hero, UInventoryManagerComponent inv, string tag, bool autoEquip)
    {
        if (!Matches(ctx, hero)) return false;
        var before = inv.GetAllItems();
        if (before == null) return false;
        var ids = new List<ulong>();
        foreach (var item in before) ids.Add(item.ItemData.SessionUID.UID);
        if (autoEquip) UActorUtil.SpawnAndEquipItem(hero, GameUI.Tag(tag), new List<FGameplayTag>());
        else UActorUtil.SpawnAndAddItem(hero, GameUI.Tag(tag), new List<FGameplayTag>());
        var entries = inv.GetAllItems();
        if (entries == null || !Matches(ctx, hero)) return false;
        ulong uid = 0;
        foreach (var item in entries)
        {
            ulong id = item.ItemData.SessionUID.UID;
            if (ids.Contains(id) || TagToString(item.ItemData.TypeTag) != tag) continue;
            if (uid != 0 || id == 0 || BaselineUids.Contains(id) || RiftOwnedUids.Contains(id) || item.StackCount != 1) return false;
            uid = id;
        }
        if (uid == 0) return false;
        RiftOwnedUids.Add(uid);
        OwnedTypes.Add(tag);
        if (!SaveRecoveryJournal()) return false;
        if (autoEquip) EnsureTalismansEquipped(inv);
        RefreshActiveTags(inv);
        return true;
    }

    bool SpawnTracked(UObject ctx, ABaseCharacter hero, UInventoryManagerComponent inv, string tag)
    {
        return SpawnTrackedInternal(ctx, hero, inv, tag, true);
    }

    bool SpawnTrackedToBag(UObject ctx, ABaseCharacter hero, UInventoryManagerComponent inv, string tag)
    {
        return SpawnTrackedInternal(ctx, hero, inv, tag, false);
    }

    void RefreshActiveTags(UInventoryManagerComponent inv)
    {
        ActiveRiftItemTags.Clear();
        EquippedPetTalismans = 0;
        if (inv == null) return;
        var eq = inv.GetEquippedItems();
        if (eq == null) return;
        foreach (var entry in eq)
        {
            string t = TagToString(entry.ItemData.TypeTag);
            string slot = TagToString(entry.EquippedSlot);
            if (!string.IsNullOrEmpty(t))
            {
                ActiveRiftItemTags.Add(t);
                if (t.Contains("Talisman") || slot.Contains("Talisman")) EquippedPetTalismans++;
            }
        }
    }

    public string DescribePendingState(UObject ctx)
    {
        if (SessionActive) return "session-already-active";
        RiftArmoryRecoverySave rec;
        if (!ModSave.Load(RecoverySlotName, out rec) || !rec.Active) return "none";
        var actor = ctx as ModActor;
        string curOwner = actor != null ? actor.ActiveOwner() : "";
        if (string.IsNullOrEmpty(rec.Owner)) return "pending-recovery-legacy";
        if (string.IsNullOrEmpty(curOwner)) return "pending-recovery-owner-unreadable";
        if (rec.Owner != curOwner) return "pending-recovery-other-owner";
        return "pending-recovery-same-owner";
    }

    static RiftArmoryRecoverySave MakeClearedRecoverySave()
    {
        return new RiftArmoryRecoverySave
        {
            Active = false,
            Mode = "none",
            Owner = "",
            SavedEmeralds = 0f,
            OriginalSlotTags = new List<string>(),
            OriginalSlotUids = new List<ulong>(),
            OriginalSlotItemTags = new List<string>(),
            BaselineUids = new List<ulong>(),
            RiftOwnedUids = new List<ulong>(),
            OwnedTypes = new List<string>()
        };
    }

    /// <summary>
    /// Manually clears only the mod's own stale recovery lock (RiftArmoryRecovery.Active = false)
    /// when a player has already verified their test character's gear & emeralds after a restart
    /// (where SessionUIDs were reassigned across game launches). Never modifies player items or game saves.
    /// Uses non-null lists + ModSave.Delete fallback + readback verification.
    /// </summary>
    public bool ClearStaleRecoveryLock()
    {
        EnsureLists();
        if (SessionActive)
        {
            LastFailReason = "clear-refused-session-active";
            return false;
        }
        bool saved = ModSave.Save(RecoverySlotName, MakeClearedRecoverySave());
        if (!saved || Pending())
        {
            ModSave.Delete(RecoverySlotName);
            ModSave.Delete("RiftBaseline046");
        }
        if (Pending())
        {
            LastFailReason = "clear-lock-readback-still-pending";
            return false;
        }
        LastFailReason = "";
        return true;
    }

    public bool BeginSession(UObject ctx, ABaseCharacter hero, string preset)
    {
        EnsureLists();
        LastFailReason = "";
        if (hero == null || !UKismetSystemLibrary.IsValid(hero)) { LastFailReason = "hero-invalid"; return false; }
        if (SessionActive) { LastFailReason = "session-already-active"; return false; }
        if (Pending())
        {
            // First try legitimate auto-recovery; if stale across restarts (reassigned SessionUIDs), auto-clear the mod's own stale lock without touching player gear.
            if (!RecoverIfNeeded(ctx, hero) && Pending())
            {
                if (!ClearStaleRecoveryLock())
                {
                    LastFailReason = "stale-lock-autoclear-failed";
                    return false;
                }
            }
        }
        var actor = ctx as ModActor;
        if (actor == null) { LastFailReason = "actor-null"; return false; }
        var start = actor.Snapshot(hero);
        Owner = start.Owner;
        if (!Matches(ctx, hero)) { LastFailReason = string.IsNullOrEmpty(start.Owner) ? "owner-missing" : "owner-mismatch"; return false; }
        if (!start.InventoryKnown) { LastFailReason = "inv-unknown-" + actor.LastSnapshotIssue; return false; }
        if (start.Emeralds < 0f) { LastFailReason = "emeralds-unreadable"; return false; }
        if (!ModSave.Save("RiftBaseline046", start)) { LastFailReason = "save-baseline-failed"; return false; }
        OwnedTypes = new List<string>();

        var inv = GetInv(hero);
        if (inv == null) { LastFailReason = "inv-component-null"; return false; }

        OriginalSlotTags.Clear();
        OriginalSlotUids.Clear();
        OriginalSlotItemTags.Clear();
        BaselineUids.Clear();
        RiftOwnedUids.Clear();
        ActiveRiftItemTags.Clear();
        EquippedPetTalismans = 0;
        UpgradesApplied = 0;
        SwapsApplied = 0;
        ProgressionGrants = 0;

        SavedOverworldEmeralds = start.Emeralds;
        ActiveMode = (preset == "none" || preset == "copy" || preset == "snapshot") ? "copy" : preset;

        var allBefore = inv.GetAllItems();
        if (allBefore != null)
        {
            foreach (var entry in allBefore)
            {
                ulong uid = entry.ItemData.SessionUID.UID;
                if (uid != 0 && !ContainsUlong(BaselineUids, uid)) BaselineUids.Add(uid);
            }
        }

        var equippedBefore = inv.GetEquippedItems();
        if (equippedBefore != null)
        {
            foreach (var entry in equippedBefore)
            {
                string slotStr = TagToString(entry.EquippedSlot);
                string typeStr = TagToString(entry.ItemData.TypeTag);
                ulong uid = entry.ItemData.SessionUID.UID;
                if (!string.IsNullOrEmpty(slotStr) && uid != 0)
                {
                    OriginalSlotTags.Add(slotStr);
                    OriginalSlotUids.Add(uid);
                    OriginalSlotItemTags.Add(typeStr);
                }
            }
        }

        SessionActive = true;
        if (!ValidInventory(start, start, false)) { SessionActive = false; LastFailReason = "valid-inv-failed"; return false; }
        if (!SaveRecoveryJournal()) { SessionActive = false; LastFailReason = "save-recovery-failed"; return false; }

        var allSlots = GetAllEquipmentSlots();
        for (int i = 0; i < allSlots.Count; i++)
        {
            inv.UnequipItemFromSlot(GameUI.Tag(allSlots[i]));
        }

        var itemsToSpawn = new List<string>();
        if (ActiveMode == "copy")
        {
            for (int i = 0; i < OriginalSlotItemTags.Count; i++)
            {
                if (!string.IsNullOrEmpty(OriginalSlotItemTags[i]))
                    itemsToSpawn.Add(OriginalSlotItemTags[i]);
            }
        }
        else
        {
            itemsToSpawn = BuildPresetItemTags(ActiveMode);
        }

        foreach (var tag in itemsToSpawn)
        {
            if (SpawnTracked(ctx, hero, inv, tag)) continue;
            LastFailReason = "spawn-failed-" + tag;
            EndSession(ctx, hero);
            return false;
        }
        return true;
    }

    /// <summary>
    /// Grants the next piece in the preset's Tower progression track (weapon/armor/artifact/pet talisman).
    /// Returns the granted item tag string, or "" if all progression pieces have already been granted.
    /// </summary>
    /// <summary>
    /// 0.4.9: Grants a specific verified Rift-only weapon, artifact, or pet talisman (Soul Knight-style Boss/Card reward).
    /// Always tracked in RiftOwnedUids so exit cleanly removes it without leaking into Overworld.
    /// </summary>
    /// <summary>
    /// 0.4.9: Balanced power scaling based on current room depth, sector & Boss tier (never OP early).
    /// </summary>
    public static float ComputeBalancedRewardPower(int roundNo, int sectorIndex, bool isFinalBoss, int improveStacks)
    {
        int sec = sectorIndex > 0 ? sectorIndex : 1;
        int r = roundNo > 0 ? roundNo : 1;
        float baseTier = 8f + r * 2.5f + (sec - 1) * 14f;
        if (isFinalBoss) return baseTier + 12f + improveStacks * 6f;
        if (r % 8 == 4) return baseTier + 6f + improveStacks * 5f;
        return baseTier + improveStacks * 5f;
    }

    public string ChooseBossGroundDrop(int roundNo, int sectorIndex, bool isFinalBoss, out string displayName)
    {
        displayName = "";
        // Mid-Boss (Room 4) drops solid mid-tier weapon/artifact; Final Boss (Room 8+) drops high-tier weapon/skill
        if (ActiveMode == "ranger")
        {
            if (isFinalBoss) { displayName = "雷电箭袋"; return "SW.Item.Artifact.LightningQuiver"; }
            displayName = "长弓"; return "SW.Item.Longbow";
        }
        if (ActiveMode == "storm")
        {
            if (isFinalBoss) { displayName = "腐化信标"; return "SW.Item.Artifact.CorruptedBeacon"; }
            displayName = "引雷杖"; return "SW.Item.Artifact.LightningRod";
        }
        if (ActiveMode == "keeper")
        {
            if (isFinalBoss) { displayName = "铁傀儡护符"; return "SW.Item.Talisman.IronGolem"; }
            displayName = "长柄战刃"; return "SW.Item.Glaive";
        }
        if (isFinalBoss)
        {
            displayName = sectorIndex >= 2 ? "暴雪法杖" : "再生图腾";
            return sectorIndex >= 2 ? "SW.Item.Artifact.BlizzardStaff" : "SW.Item.Artifact.TotemOfRegeneration";
        }
        displayName = "巨斧";
        return "SW.Item.GreatAxe";
    }

    /// <summary>
    /// 0.4.9: Adds a specific verified Rift-only item directly to player's inventory BAG without auto-equipping
    /// so it never overwrites the player's current weapon. Tracked in RiftOwnedUids for clean exit removal.
    /// </summary>
    public string GrantSpecificToBag(UObject ctx, ABaseCharacter hero, string itemTag)
    {
        if (!SessionActive || hero == null || string.IsNullOrEmpty(itemTag)) return "";
        var inv = GetInv(hero);
        if (inv == null) return "";
        if (!SpawnTrackedToBag(ctx, hero, inv, itemTag)) return "";
        SwapsApplied++;
        return itemTag;
    }

    public string GrantSpecificRiftItem(UObject ctx, ABaseCharacter hero, string itemTag)
    {
        return GrantSpecificToBag(ctx, hero, itemTag);
    }

    public bool ClampExperienceToBaseline(ABaseCharacter hero)
    {
        if (!SessionActive || hero == null || !UKismetSystemLibrary.IsValid(hero)) return false;
        RiftBaseline start;
        if (!ModSave.Load("RiftBaseline046", out start)) return false;
        var asc = hero.AbilitySystemComponent;
        if (asc == null || !UKismetSystemLibrary.IsValid(asc)) return false;
        bool clamped = false;
        FGameplayAttribute xpAttr;
        if (start.XP >= 0f && USWCoreGASUtil.TryGetAttributeSlow(asc, "XP", out xpAttr))
        {
            bool found = false;
            float curXp = asc.GetGameplayAttributeValue(xpAttr, out found);
            if (found && curXp > start.XP + 0.01f)
            {
                USWCoreGASUtil.SetNumericAttributeBase(asc, xpAttr, start.XP);
                clamped = true;
            }
        }
        FGameplayAttribute lvlAttr;
        if (start.Level >= 0f && USWCoreGASUtil.TryGetAttributeSlow(asc, "Level", out lvlAttr))
        {
            bool foundLvl = false;
            float curLvl = asc.GetGameplayAttributeValue(lvlAttr, out foundLvl);
            if (foundLvl && curLvl > start.Level + 0.01f)
            {
                USWCoreGASUtil.SetNumericAttributeBase(asc, lvlAttr, start.Level);
                clamped = true;
            }
        }
        return clamped;
    }

    public string GrantNextProgressionGear(UObject ctx, ABaseCharacter hero)
    {
        if (!SessionActive || hero == null) return "";
        var inv = GetInv(hero);
        if (inv == null) return "";
        var pool = BuildProgressionPool(ActiveMode);
        if (ProgressionGrants >= pool.Count) return "";
        string nextTag = pool[ProgressionGrants];
        if (!SpawnTracked(ctx, hero, inv, nextTag)) return "";
        ProgressionGrants++;
        return nextTag;
    }

    public bool ImproveRiftWeapon(UObject ctx, ABaseCharacter hero, float newPower)
    {
        if (!SessionActive || !Matches(ctx, hero)) return false;
        var inv = GetInv(hero);
        if (inv == null) return false;
        var eq = inv.GetEquippedItems();
        if (eq == null) return false;
        bool upgraded = false;
        foreach (var entry in eq)
        {
            ulong uid = entry.ItemData.SessionUID.UID;
            if (!ContainsUlong(RiftOwnedUids, uid)) continue;
            string slotStr = TagToString(entry.EquippedSlot);
            if (slotStr == "SW.ItemSlot.Equipment.MeleeWeapon" || slotStr == "SW.ItemSlot.Equipment.RangedWeapon")
            {
                if (inv.UpgradeItemPower(entry.EquippedSlot, entry.ItemData.SessionUID, newPower))
                {
                    upgraded = true;
                }
            }
        }
        if (upgraded) UpgradesApplied++;
        return upgraded;
    }

    public bool SwapRiftItem(UObject ctx, ABaseCharacter hero, string slotTagStr, string newItemTagStr)
    {
        if (!SessionActive || hero == null || string.IsNullOrEmpty(newItemTagStr)) return false;
        var inv = GetInv(hero);
        if (inv == null) return false;

        // Keep displaced pieces in the journal until final readback.
        if (!SpawnTracked(ctx, hero, inv, newItemTagStr)) return false;
        SwapsApplied++;
        return true;
    }

    bool ValidInventory(RiftBaseline start, RiftBaseline now, bool restored)
    {
        if (start.Owner != Owner || now.Owner != Owner || !start.InventoryKnown || !now.InventoryKnown ||
            start.Items == null || start.Tags == null || start.Counts == null || start.Slots == null ||
            start.Items.Count != start.Tags.Count || start.Items.Count != start.Counts.Count ||
            start.Slots.Count != 12 || now.Slots.Count != 12 || start.Items.Count != BaselineUids.Count ||
            start.Emeralds != SavedOverworldEmeralds || now.Emeralds < 0f ||
            OwnedTypes == null || OwnedTypes.Count != RiftOwnedUids.Count) return false;
        for (int i = 0; i < start.Items.Count; i++)
        {
            ulong uid = start.Items[i];
            int j = now.Items.IndexOf(uid);
            if (j < 0 || BaselineUids[i] != uid || now.Tags[j] != start.Tags[i] || now.Counts[j] != start.Counts[i]) return false;
        }
        for (int i = 0; i < RiftOwnedUids.Count; i++)
        {
            ulong uid = RiftOwnedUids[i];
            int j = now.Items.IndexOf(uid);
            if (uid == 0 || start.Items.Contains(uid) || RiftOwnedUids.IndexOf(uid) != i ||
                (j >= 0 && (restored || now.Tags[j] != OwnedTypes[i] || now.Counts[j] != 1))) return false;
        }
        if (OriginalSlotTags.Count != OriginalSlotUids.Count || OriginalSlotUids.Count != OriginalSlotItemTags.Count) return false;
        var names = GetAllEquipmentSlots();
        for (int i = 0; i < 12; i++)
        {
            int k = OriginalSlotTags.IndexOf(names[i]);
            if (start.Slots[i] == 0 && k >= 0) return false;
            if (start.Slots[i] != 0)
            {
                int at = start.Items.IndexOf(start.Slots[i]);
                if (at < 0 || k < 0 || OriginalSlotUids[k] != start.Slots[i] || OriginalSlotItemTags[k] != start.Tags[at]) return false;
            }
            if (restored && start.Slots[i] != now.Slots[i]) return false;
        }
        return true;
    }

    public bool EndSession(UObject ctx, ABaseCharacter hero)
    {
        if (!SessionActive || !Matches(ctx, hero)) return false;
        var actor = ctx as ModActor;
        var inv = GetInv(hero);
        RiftBaseline start;
        if (inv == null || !ModSave.Load("RiftBaseline046", out start)) return false;
        var now = actor.Snapshot(hero);
        if (!ValidInventory(start, now, false)) return false;
        var slots = GetAllEquipmentSlots();
        for (int i = 0; i < slots.Count; i++)
            if (now.Slots[i] != 0 && now.Slots[i] != start.Slots[i]) inv.UnequipItemFromSlot(GameUI.Tag(slots[i]));
        for (int i = 0; i < slots.Count; i++)
            if (start.Slots[i] != 0 && now.Slots[i] != start.Slots[i])
                inv.EquipItem(GameUI.Tag(slots[i]), new FSWSessionUID { UID = start.Slots[i] });

        var equipped = actor.Snapshot(hero);
        if (!ValidInventory(start, equipped, false)) return false;
        for (int i = 0; i < slots.Count; i++) if (equipped.Slots[i] != start.Slots[i]) return false;
        foreach (var id in RiftOwnedUids)
            if (equipped.Items.Contains(id)) inv.SetItemStackCount(new FSWSessionUID { UID = id }, 0);

        float balance = ReadEmeralds(hero);
        if (balance < 0 || !Matches(ctx, hero)) return false;
        if (balance != start.Emeralds) RestoreEmeralds(hero, start.Emeralds);
        ClampExperienceToBaseline(hero);
        actor.RestoreGrowth(hero, start);
        var final = actor.Snapshot(hero);
        if (!ValidInventory(start, final, true) || final.Emeralds != start.Emeralds ||
            (start.Melee >= 0 && final.Melee != start.Melee) || (start.Ranged >= 0 && final.Ranged != start.Ranged)) return false;
        bool cleared = ModSave.Save(RecoverySlotName, MakeClearedRecoverySave());
        RiftArmoryRecoverySave chk;
        if (!cleared || (ModSave.Load(RecoverySlotName, out chk) && chk.Active))
        {
            ModSave.Delete(RecoverySlotName);
        }
        RiftArmoryRecoverySave chk2;
        if (ModSave.Load(RecoverySlotName, out chk2) && chk2.Active) return false;
        SessionActive = false;
        ActiveMode = "none";
        ActiveRiftItemTags.Clear();
        EquippedPetTalismans = 0;
        RiftOwnedUids.Clear();
        OwnedTypes.Clear();
        return true;
    }

    public string GetSummaryText()
    {
        EnsureLists();
        if (!SessionActive) return "独立装备库：未激活（外部主世界状态）";
        string modeLabel = ActiveMode == "copy" ? "外部复制独立副本" : ("高塔白板成长[" + ActiveMode + "]");
        return "独立装备库：" + modeLabel + " | 裂隙件数:" + RiftOwnedUids.Count + " | 补槽:" + ProgressionGrants + " | 宠物护符:" + EquippedPetTalismans + "（与主世界隔离）";
    }
}
