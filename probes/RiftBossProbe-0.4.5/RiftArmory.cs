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
/// Independent Roguelike Armory for Endless Rift 0.4.5:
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
    public List<string> ActiveRiftItemTags;
    public int EquippedPetTalismans;
    public int UpgradesApplied;
    public int SwapsApplied;
    public int ProgressionGrants;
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

    /// <summary>
    /// 0.4.5 MCD1-Tower-style lean 3-piece starter kits (1 basic weapon + 1 basic chest + 1 signature tool/talisman).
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

    void TrackNewRiftItems(UInventoryManagerComponent inv)
    {
        if (inv == null) return;
        var allAfter = inv.GetAllItems();
        if (allAfter != null)
        {
            foreach (var entry in allAfter)
            {
                ulong uid = entry.ItemData.SessionUID.UID;
                if (uid != 0 && !ContainsUlong(BaselineUids, uid) && !ContainsUlong(RiftOwnedUids, uid))
                {
                    RiftOwnedUids.Add(uid);
                }
            }
        }
        EnsureTalismansEquipped(inv);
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
        ProgressionGrants = 0;

        SavedOverworldEmeralds = ReadEmeralds(hero);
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
        SaveRecoveryJournal();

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

        var emptyAdditional = new List<FGameplayTag>();
        for (int i = 0; i < itemsToSpawn.Count; i++)
        {
            UActorUtil.SpawnAndEquipItem(hero, GameUI.Tag(itemsToSpawn[i]), emptyAdditional);
        }

        TrackNewRiftItems(inv);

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
    /// Grants the next piece in the preset's Tower progression track (weapon/armor/artifact/pet talisman).
    /// Returns the granted item tag string, or "" if all progression pieces have already been granted.
    /// </summary>
    public string GrantNextProgressionGear(UObject ctx, ABaseCharacter hero)
    {
        if (!SessionActive || hero == null) return "";
        var inv = GetInv(hero);
        if (inv == null) return "";
        var pool = BuildProgressionPool(ActiveMode);
        if (ProgressionGrants >= pool.Count) return "";
        string nextTag = pool[ProgressionGrants];
        ProgressionGrants++;
        UActorUtil.SpawnAndEquipItem(hero, GameUI.Tag(nextTag), new List<FGameplayTag>());
        TrackNewRiftItems(inv);
        SaveRecoveryJournal();
        return nextTag;
    }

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

    public bool SwapRiftItem(UObject ctx, ABaseCharacter hero, string slotTagStr, string newItemTagStr)
    {
        if (!SessionActive || hero == null || string.IsNullOrEmpty(newItemTagStr)) return false;
        var inv = GetInv(hero);
        if (inv == null) return false;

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
        RestoreEmeralds(hero, SavedOverworldEmeralds);
    }

    public void EndSession(UObject ctx, ABaseCharacter hero)
    {
        EnsureLists();
        if (!SessionActive) return;
        var inv = GetInv(hero);
        if (inv != null)
        {
            TrackNewRiftItems(inv);

            var allSlots = GetAllEquipmentSlots();
            for (int i = 0; i < allSlots.Count; i++)
            {
                inv.UnequipItemFromSlot(GameUI.Tag(allSlots[i]));
            }

            for (int i = 0; i < OriginalSlotTags.Count && i < OriginalSlotUids.Count; i++)
            {
                inv.EquipItem(GameUI.Tag(OriginalSlotTags[i]), new FSWSessionUID { UID = OriginalSlotUids[i] });
            }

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
        string modeLabel = ActiveMode == "copy" ? "外部复制独立副本" : ("高塔白板成长[" + ActiveMode + "]");
        return "独立装备库：" + modeLabel + " | 裂隙件数:" + RiftOwnedUids.Count + " | 补槽:" + ProgressionGrants + " | 宠物护符:" + EquippedPetTalismans + "（与主世界隔离）";
    }
}
