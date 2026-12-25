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
/// Rift-owned clone/preset UIDs, and pre-Rift Emerald count so Overworld state is 100% restored on normal exit OR crash restart.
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
}

/// <summary>
/// Independent Roguelike Armory for Endless Rift 0.4.2:
/// 1) Completely isolates Rift equipment from Overworld gear across ALL 12 slots (Melee, Ranged, 4 Armor, 3 Artifacts, 3 Pet Talismans).
/// 2) Supports BOTH "Copy External Gear" (clones the player's Overworld equipped items including Pet Talismans into independent Rift copies)
///    AND 4 full entity preset kits (Vanguard / Ranger / Storm / Beast Keeper, all equipped with real weapons, armor, artifacts & Pet Talismans).
/// 3) Cleanly removes ALL Rift-owned items on exit (TrySalvageItems for salvageable + SetItemStackCount(uid, 0) for non-salvageable Pet Talismans)
///    and immediately restores ATR_Currency.Emeralds to the exact pre-Rift baseline (0 emerald leak).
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
    public List<string> ActiveRiftItemTags;
    public int EquippedPetTalismans;
    public int UpgradesApplied;
    public int SwapsApplied;
    public int RecoveriesRun;
    public int EmeraldsRestoredCount;

    public void EnsureLists()
    {
        if (ActiveMode == null) ActiveMode = "none";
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

    void SaveRecoveryJournal()
    {
        var rec = new RiftArmoryRecoverySave
        {
            Active = SessionActive,
            Mode = ActiveMode,
            SavedEmeralds = SavedOverworldEmeralds,
            OriginalSlotTags = new List<string>(OriginalSlotTags),
            OriginalSlotUids = new List<ulong>(OriginalSlotUids),
            OriginalSlotItemTags = new List<string>(OriginalSlotItemTags),
            BaselineUids = new List<ulong>(BaselineUids),
            RiftOwnedUids = new List<ulong>(RiftOwnedUids),
        };
        ModSave.Save(RecoverySlotName, rec);
    }

    void ClearRecoveryJournal()
    {
        var rec = new RiftArmoryRecoverySave
        {
            Active = false,
            Mode = "none",
            SavedEmeralds = -1f,
            OriginalSlotTags = new List<string>(),
            OriginalSlotUids = new List<ulong>(),
            OriginalSlotItemTags = new List<string>(),
            BaselineUids = new List<ulong>(),
            RiftOwnedUids = new List<ulong>(),
        };
        ModSave.Save(RecoverySlotName, rec);
    }

    /// <summary>
    /// Runs on Mod startup once the player character is valid: if a previous Rift run crashed or Alt+F4'd
    /// while holding independent Rift gear, automatically restores Overworld gear + deletes Rift clones + restores Emeralds.
    /// </summary>
    public bool RecoverIfNeeded(UObject ctx, ABaseCharacter hero)
    {
        EnsureLists();
        if (SessionActive || hero == null || !UKismetSystemLibrary.IsValid(hero)) return false;
        RiftArmoryRecoverySave rec;
        if (!ModSave.Load(RecoverySlotName, out rec) || !rec.Active) return false;

        ActiveMode = rec.Mode ?? "recovered";
        SavedOverworldEmeralds = rec.SavedEmeralds;
        OriginalSlotTags = rec.OriginalSlotTags != null ? new List<string>(rec.OriginalSlotTags) : new List<string>();
        OriginalSlotUids = rec.OriginalSlotUids != null ? new List<ulong>(rec.OriginalSlotUids) : new List<ulong>();
        OriginalSlotItemTags = rec.OriginalSlotItemTags != null ? new List<string>(rec.OriginalSlotItemTags) : new List<string>();
        BaselineUids = rec.BaselineUids != null ? new List<ulong>(rec.BaselineUids) : new List<ulong>();
        RiftOwnedUids = rec.RiftOwnedUids != null ? new List<ulong>(rec.RiftOwnedUids) : new List<ulong>();
        SessionActive = true;
        RecoveriesRun++;
        EndSession(ctx, hero);
        return true;
    }

    static List<string> BuildPresetItemTags(string preset)
    {
        var tags = new List<string>();
        if (preset == "vanguard")
        {
            tags.Add("SW.Item.GreatAxe");
            tags.Add("SW.Item.Shortbow");
            tags.Add("SW.Item.StalwartHelmet");
            tags.Add("SW.Item.StalwartChest");
            tags.Add("SW.Item.StalwartLeggings");
            tags.Add("SW.Item.StalwartBoots");
            tags.Add("SW.Item.Artifact.DeathcapMushroom");
            tags.Add("SW.Item.Artifact.IronHideLute");
            tags.Add("SW.Item.Artifact.Powershaker");
            tags.Add("SW.Item.Talisman.IronGolem");
        }
        else if (preset == "ranger")
        {
            tags.Add("SW.Item.Dagger");
            tags.Add("SW.Item.Longbow");
            tags.Add("SW.Item.ScavengerHelmet");
            tags.Add("SW.Item.ScavengerChest");
            tags.Add("SW.Item.ScavengerLeggings");
            tags.Add("SW.Item.ScavengerBoots");
            tags.Add("SW.Item.Artifact.LightningQuiver");
            tags.Add("SW.Item.Artifact.FireworkQuiver");
            tags.Add("SW.Item.Artifact.RallyingHorn");
            tags.Add("SW.Item.Talisman.Wolf");
        }
        else if (preset == "storm")
        {
            tags.Add("SW.Item.Battlestaff");
            tags.Add("SW.Item.Bow");
            tags.Add("SW.Item.EvocationHelmet");
            tags.Add("SW.Item.EvocationChest");
            tags.Add("SW.Item.EvocationLeggings");
            tags.Add("SW.Item.EvocationBoots");
            tags.Add("SW.Item.Artifact.LightningRod");
            tags.Add("SW.Item.Artifact.BlizzardStaff");
            tags.Add("SW.Item.Artifact.CorruptedBeacon");
            tags.Add("SW.Item.Talisman.Wolf");
        }
        else if (preset == "keeper")
        {
            tags.Add("SW.Item.Glaive");
            tags.Add("SW.Item.Bow");
            tags.Add("SW.Item.WolfclutchHelmet");
            tags.Add("SW.Item.WolfclutchChest");
            tags.Add("SW.Item.WolfclutchLeggings");
            tags.Add("SW.Item.WolfclutchBoots");
            tags.Add("SW.Item.Artifact.CarapaceOcarina");
            tags.Add("SW.Item.Artifact.Honeypot");
            tags.Add("SW.Item.Artifact.TotemOfRegeneration");
            tags.Add("SW.Item.Talisman.Wolf");
            tags.Add("SW.Item.Talisman.IronGolem");
        }
        return tags;
    }

    void TrackNewRiftItems(UInventoryManagerComponent inv)
    {
        if (inv == null) return;
        var allAfter = inv.GetAllItems();
        if (allAfter == null) return;
        foreach (var entry in allAfter)
        {
            ulong uid = entry.ItemData.SessionUID.UID;
            if (uid != 0 && !ContainsUlong(BaselineUids, uid) && !ContainsUlong(RiftOwnedUids, uid))
            {
                RiftOwnedUids.Add(uid);
            }
        }
        RefreshActiveTags(inv);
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

    /// <summary>
    /// Initializes an isolated Rift Armory session:
    /// - Snapshots all 12 Overworld equipped slots + all pre-existing inventory UIDs + pre-Rift Emeralds.
    /// - Writes crash-recovery journal to ModSave BEFORE changing any slot.
    /// - Unequips Overworld items into cold storage and either CLONES them (preset="copy"/"none") or spawns a full entity preset kit (incl. Pet Talismans!).
    /// </summary>
    public bool BeginSession(UObject ctx, ABaseCharacter hero, string preset)
    {
        EnsureLists();
        if (hero == null || !UKismetSystemLibrary.IsValid(hero)) return false;
        if (SessionActive) EndSession(ctx, hero);

        var inv = GetInv(hero);
        if (inv == null) return false;

        OriginalSlotTags.Clear();
        OriginalSlotUids.Clear();
        OriginalSlotItemTags.Clear();
        BaselineUids.Clear();
        RiftOwnedUids.Clear();
        ActiveRiftItemTags.Clear();
        EquippedPetTalismans = 0;
        UpgradesApplied = 0;
        SwapsApplied = 0;

        SavedOverworldEmeralds = ReadEmeralds(hero);
        ActiveMode = (preset == "none" || preset == "copy" || preset == "snapshot") ? "copy" : preset;

        // 1. Record every pre-existing item UID in the character's Overworld inventory
        var allBefore = inv.GetAllItems();
        if (allBefore != null)
        {
            foreach (var entry in allBefore)
            {
                ulong uid = entry.ItemData.SessionUID.UID;
                if (uid != 0 && !ContainsUlong(BaselineUids, uid)) BaselineUids.Add(uid);
            }
        }

        // 2. Snapshot all 12 equipped Overworld slots (Weapons, Armor, Artifacts, AND Pet Talismans!)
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
        // Persist BEFORE mutating any slot so even an instant crash can recover cleanly
        SaveRecoveryJournal();

        // 3. Put Overworld equipped items into untouched cold storage by unequipping all 12 slots
        var allSlots = GetAllEquipmentSlots();
        for (int i = 0; i < allSlots.Count; i++)
        {
            inv.UnequipItemFromSlot(GameUI.Tag(allSlots[i]));
        }

        // 4. Populate the independent Rift Armory
        var itemsToSpawn = new List<string>();
        if (ActiveMode == "copy")
        {
            // External Copy-In Mode: clone EVERY originally equipped item (Weapons + Armor + Artifacts + Pet Talismans!)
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

        var emptyAdditional = new List<FGameplayTag>();
        for (int i = 0; i < itemsToSpawn.Count; i++)
        {
            UActorUtil.SpawnAndEquipItem(hero, GameUI.Tag(itemsToSpawn[i]), emptyAdditional);
        }

        // 5. Capture every newly spawned Rift-owned UID and update recovery journal
        TrackNewRiftItems(inv);

        // Safety fallback: if copy mode produced 0 clones (e.g. player entered completely empty-handed), restore original slots cleanly
        if (ActiveMode == "copy" && itemsToSpawn.Count > 0 && RiftOwnedUids.Count == 0)
        {
            for (int i = 0; i < OriginalSlotTags.Count; i++)
            {
                inv.EquipItem(GameUI.Tag(OriginalSlotTags[i]), new FSWSessionUID { UID = OriginalSlotUids[i] });
            }
        }

        SaveRecoveryJournal();
        return true;
    }

    /// <summary>
    /// Upgrades ONLY the Rift-owned melee/ranged clone power inside the independent Rift Armory.
    /// Never touches any Overworld baseline item.
    /// </summary>
    public bool ImproveRiftWeapon(ABaseCharacter hero, float newPower)
    {
        if (!SessionActive || hero == null) return false;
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

    /// <summary>
    /// Independently swaps or equips a Rift-only item (including Pet Talismans!) inside the Rift Armory.
    /// Old Rift item in that slot is cleaned up with Emerald rollback; Overworld gear is never touched.
    /// </summary>
    public bool SwapRiftItem(UObject ctx, ABaseCharacter hero, string slotTagStr, string newItemTagStr)
    {
        if (!SessionActive || hero == null || string.IsNullOrEmpty(newItemTagStr)) return false;
        var inv = GetInv(hero);
        if (inv == null) return false;

        // If the target slot currently holds a Rift-owned item, remove that old Rift item cleanly first
        if (!string.IsNullOrEmpty(slotTagStr))
        {
            var slotTag = GameUI.Tag(slotTagStr);
            var existingInSlot = inv.GetEquippedItemsOnSlot(slotTag);
            inv.UnequipItemFromSlot(slotTag);
            if (existingInSlot != null)
            {
                var toRemove = new List<ulong>();
                foreach (var e in existingInSlot)
                {
                    ulong u = e.ItemData.SessionUID.UID;
                    if (ContainsUlong(RiftOwnedUids, u) && !ContainsUlong(BaselineUids, u))
                        toRemove.Add(u);
                }
                RemoveRiftItemsInternal(ctx, hero, inv, toRemove);
            }
        }

        UActorUtil.SpawnAndEquipItem(hero, GameUI.Tag(newItemTagStr), new List<FGameplayTag>());
        TrackNewRiftItems(inv);
        SwapsApplied++;
        SaveRecoveryJournal();
        return true;
    }

    void RemoveRiftItemsInternal(UObject ctx, ABaseCharacter hero, UInventoryManagerComponent inv, List<ulong> uidsToRemove)
    {
        if (inv == null || uidsToRemove == null || uidsToRemove.Count == 0) return;
        var allItems = inv.GetAllItems();
        var salvageList = new List<FSWSessionUID>();
        var zeroStackList = new List<FSWSessionUID>();

        foreach (ulong uid in uidsToRemove)
        {
            if (uid == 0 || ContainsUlong(BaselineUids, uid)) continue;
            var suid = new FSWSessionUID { UID = uid };
            bool matchedEntry = false;
            bool canSalvage = false;
            if (allItems != null)
            {
                foreach (var entry in allItems)
                {
                    if (entry.ItemData.SessionUID.UID == uid)
                    {
                        matchedEntry = true;
                        ESalvageOptions salvageOpt;
                        canSalvage = UInventoryHelperLibrary.CanSalvageItem(ctx, entry.ItemData, out salvageOpt)
                            && salvageOpt == ESalvageOptions.Enabled;
                        break;
                    }
                }
            }
            if (matchedEntry && canSalvage) salvageList.Add(suid);
            // Always also queue SetItemStackCount(uid, 0) for non-salvageable items (such as Pet Talismans!) and cleanup guarantee
            zeroStackList.Add(suid);
        }

        if (salvageList.Count > 0)
        {
            UInventoryHelperLibrary.TrySalvageItems(hero, salvageList);
        }
        for (int i = 0; i < zeroStackList.Count; i++)
        {
            inv.SetItemStackCount(zeroStackList[i], 0);
        }

        for (int i = 0; i < uidsToRemove.Count; i++)
        {
            RiftOwnedUids.Remove(uidsToRemove[i]);
        }
        // Immediately snap Emeralds back to exact pre-Rift baseline -> ZERO emerald exploit!
        RestoreEmeralds(hero, SavedOverworldEmeralds);
    }

    /// <summary>
    /// Ends the independent Rift Armory session:
    /// 1) Unequips all 12 Rift slots.
    /// 2) Re-equips every original Overworld item (including original Pet Talismans!).
    /// 3) Deletes ALL Rift-owned items (salvage + SetItemStackCount(0) for non-salvageable Pet Talismans).
    /// 4) Restores ATR_Currency.Emeralds to exact pre-Rift baseline and clears ModSave recovery journal.
    /// </summary>
    public void EndSession(UObject ctx, ABaseCharacter hero)
    {
        EnsureLists();
        if (!SessionActive) return;
        var inv = GetInv(hero);
        if (inv != null)
        {
            // Catch any extra items spawned/cloned during the run before cleanup
            TrackNewRiftItems(inv);

            var allSlots = GetAllEquipmentSlots();
            for (int i = 0; i < allSlots.Count; i++)
            {
                inv.UnequipItemFromSlot(GameUI.Tag(allSlots[i]));
            }

            // Re-equip exact Overworld original items across all 12 slots (including Pet Talismans!)
            for (int i = 0; i < OriginalSlotTags.Count && i < OriginalSlotUids.Count; i++)
            {
                inv.EquipItem(GameUI.Tag(OriginalSlotTags[i]), new FSWSessionUID { UID = OriginalSlotUids[i] });
            }

            // Delete every Rift-owned temporary item (strictly protecting BaselineUids)
            var toDelete = new List<ulong>(RiftOwnedUids);
            RemoveRiftItemsInternal(ctx, hero, inv, toDelete);
        }
        else
        {
            RestoreEmeralds(hero, SavedOverworldEmeralds);
        }

        SessionActive = false;
        ActiveMode = "none";
        ActiveRiftItemTags.Clear();
        EquippedPetTalismans = 0;
        OriginalSlotTags.Clear();
        OriginalSlotUids.Clear();
        OriginalSlotItemTags.Clear();
        BaselineUids.Clear();
        RiftOwnedUids.Clear();
        ClearRecoveryJournal();
    }

    public string GetSummaryText()
    {
        EnsureLists();
        if (!SessionActive) return "独立装备库：未激活（外部主世界状态）";
        string modeLabel = ActiveMode == "copy" ? "外部复制独立副本" : ("独立制式套[" + ActiveMode + "]");
        return "独立装备库：" + modeLabel + " | 裂隙件数:" + RiftOwnedUids.Count + " | 宠物护符:" + EquippedPetTalismans + "（主世界原装已封存隔离）";
    }
}
