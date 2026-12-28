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
/// 0.5.0 Isolated Rift Armory:
/// - Unconditionally deletes ALL RiftOwnedUids in EndSession BEFORE any readback check can abort (fixes Room 8 bag leak!).
/// - Adds guarded 2-step ResetTestCharacterToPlainSword (deletes locked/leaked test gear via SetItemStackCount(0), leaves 1 SW.Item.Sword).
/// </summary>
public class RiftArmory : UObject
{
    public const string RecoverySlotName = "RiftArmoryRecovery";
    static readonly string[] AllSlots = {
        "SW.ItemSlot.Equipment.MeleeWeapon", "SW.ItemSlot.Equipment.RangedWeapon",
        "SW.ItemSlot.Equipment.Armor.Helmet", "SW.ItemSlot.Equipment.Armor.Chest",
        "SW.ItemSlot.Equipment.Armor.Leggings", "SW.ItemSlot.Equipment.Armor.Boots",
        "SW.ItemSlot.Equipment.Artifact.Slot1", "SW.ItemSlot.Equipment.Artifact.Slot2", "SW.ItemSlot.Equipment.Artifact.Slot3",
        "SW.ItemSlot.Equipment.Talisman.Slot1", "SW.ItemSlot.Equipment.Talisman.Slot2", "SW.ItemSlot.Equipment.Talisman.Slot3"
    };

    public static List<string> GetAllEquipmentSlots()
    {
        var s = new List<string>();
        for (int i = 0; i < AllSlots.Length; i++) s.Add(AllSlots[i]);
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
        if (OwnedTypes == null) OwnedTypes = new List<string>();
        if (ActiveRiftItemTags == null) ActiveRiftItemTags = new List<string>();
    }

    static float ReadEmeralds(ABaseCharacter hero)
    {
        if (hero == null || !UKismetSystemLibrary.IsValid(hero) || hero.AbilitySystemComponent == null) return -1f;
        FGameplayAttribute attr;
        if (!USWCoreGASUtil.TryGetAttributeSlow(hero.AbilitySystemComponent, "Emeralds", out attr)) return -1f;
        bool found;
        float val = hero.AbilitySystemComponent.GetGameplayAttributeValue(attr, out found);
        return found ? val : -1f;
    }

    void RestoreEmeralds(ABaseCharacter hero, float target)
    {
        if (target < 0f || hero == null || !UKismetSystemLibrary.IsValid(hero) || hero.AbilitySystemComponent == null) return;
        FGameplayAttribute attr;
        if (USWCoreGASUtil.TryGetAttributeSlow(hero.AbilitySystemComponent, "Emeralds", out attr))
        {
            USWCoreGASUtil.SetNumericAttributeBase(hero.AbilitySystemComponent, attr, target);
            EmeraldsRestoredCount++;
        }
    }

    static UInventoryManagerComponent GetInv(ABaseCharacter hero)
    {
        if (hero == null || !UKismetSystemLibrary.IsValid(hero)) return null;
        var inv = UInventoryManagerComponent.GetComponent(hero);
        if (inv != null && UKismetSystemLibrary.IsValid(inv)) return inv;
        var pc = hero as APlayerCharacter;
        return (pc != null && pc.InventoryManagerComponent != null && UKismetSystemLibrary.IsValid(pc.InventoryManagerComponent)) ? pc.InventoryManagerComponent : null;
    }

    static string TagStr(FGameplayTag t) { return t.TagName.ToString(); }

    public bool Pending()
    {
        RiftArmoryRecoverySave rec;
        return SessionActive || (ModSave.Load(RecoverySlotName, out rec) && rec.Active);
    }

    bool SaveJournal()
    {
        EnsureLists();
        return ModSave.Save(RecoverySlotName, new RiftArmoryRecoverySave
        {
            Active = SessionActive, Owner = Owner, Mode = ActiveMode, SavedEmeralds = SavedOverworldEmeralds,
            OriginalSlotTags = new List<string>(OriginalSlotTags), OriginalSlotUids = new List<ulong>(OriginalSlotUids),
            OriginalSlotItemTags = new List<string>(OriginalSlotItemTags), BaselineUids = new List<ulong>(BaselineUids),
            RiftOwnedUids = new List<ulong>(RiftOwnedUids), OwnedTypes = new List<string>(OwnedTypes)
        });
    }

    static RiftArmoryRecoverySave MakeClearedSave()
    {
        return new RiftArmoryRecoverySave
        {
            Active = false, Mode = "none", Owner = "", SavedEmeralds = 0f,
            OriginalSlotTags = new List<string>(), OriginalSlotUids = new List<ulong>(), OriginalSlotItemTags = new List<string>(),
            BaselineUids = new List<ulong>(), RiftOwnedUids = new List<ulong>(), OwnedTypes = new List<string>()
        };
    }

    public bool Matches(UObject ctx, ABaseCharacter hero)
    {
        var actor = ctx as ModActor;
        return actor != null && hero != null && hero == World.Player(ctx) && !string.IsNullOrEmpty(Owner) && actor.ActiveOwner() == Owner;
    }

    public string DescribePendingState(UObject ctx)
    {
        if (SessionActive) return "session-already-active";
        RiftArmoryRecoverySave rec;
        if (!ModSave.Load(RecoverySlotName, out rec) || !rec.Active) return "none";
        var actor = ctx as ModActor;
        string cur = actor != null ? actor.ActiveOwner() : "";
        if (string.IsNullOrEmpty(rec.Owner)) return "pending-recovery-legacy";
        if (string.IsNullOrEmpty(cur)) return "pending-recovery-owner-unreadable";
        return rec.Owner != cur ? "pending-recovery-other-owner" : "pending-recovery-same-owner";
    }

    public bool ClearStaleRecoveryLock()
    {
        EnsureLists();
        if (SessionActive) { LastFailReason = "clear-refused-session-active"; return false; }
        bool saved = ModSave.Save(RecoverySlotName, MakeClearedSave());
        if (!saved || Pending()) { ModSave.Delete(RecoverySlotName); ModSave.Delete("RiftBaseline046"); }
        if (Pending()) { LastFailReason = "clear-lock-readback-still-pending"; return false; }
        LastFailReason = "";
        return true;
    }

    /// <summary>
    /// 0.5.0 Test-Character Inventory Reset (explicit 2-step confirmed Overworld-only action):
    /// Removes all locked/unsalvageable/leaked gear from bag and equipment slots via SetItemStackCount(0),
    /// spawning and equipping 1 plain SW.Item.Sword as the sole remaining weapon. Never touches currencies or cosmetics.
    /// </summary>
    public bool ResetTestCharacterToPlainSword(UObject ctx, ABaseCharacter hero, out int removedCount, out string keptSwordTag)
    {
        EnsureLists();
        removedCount = 0;
        keptSwordTag = "SW.Item.Sword";
        if (SessionActive || hero == null || !UKismetSystemLibrary.IsValid(hero)) { LastFailReason = "reset-refused-in-rift"; return false; }
        var inv = GetInv(hero);
        if (inv == null) { LastFailReason = "inv-component-null"; return false; }

        // 1) Unequip every equipment slot first so nothing is protected by equipped-state lock
        for (int i = 0; i < AllSlots.Length; i++) inv.UnequipItemFromSlot(GameUI.Tag(AllSlots[i]));

        // 2) Record existing UIDs, spawn 1 fresh plain SW.Item.Sword, and capture its exact SessionUID
        var beforeIds = new List<ulong>();
        var beforeItems = inv.GetAllItems();
        if (beforeItems != null)
            for (int i = 0; i < beforeItems.Count; i++) beforeIds.Add(beforeItems[i].ItemData.SessionUID.UID);

        UActorUtil.SpawnAndEquipItem(hero, GameUI.Tag("SW.Item.Sword"), new List<FGameplayTag>());
        var afterItems = inv.GetAllItems();
        if (afterItems == null) { LastFailReason = "inv-readback-null"; return false; }

        ulong keepUid = 0;
        for (int i = 0; i < afterItems.Count; i++)
        {
            ulong uid = afterItems[i].ItemData.SessionUID.UID;
            if (uid != 0 && !beforeIds.Contains(uid) && TagStr(afterItems[i].ItemData.TypeTag) == "SW.Item.Sword")
            {
                keepUid = uid;
                break;
            }
        }
        // Fallback: if sword merged or already existed, keep the currently equipped melee weapon UID
        if (keepUid == 0)
        {
            var eq = inv.GetEquippedItemsOnSlot(GameUI.Tag("SW.ItemSlot.Equipment.MeleeWeapon"));
            if (eq != null && eq.Count > 0) keepUid = eq[0].ItemData.SessionUID.UID;
        }
        if (keepUid == 0) { LastFailReason = "plain-sword-spawn-failed"; return false; }

        // 3) Remove every other non-currency, non-cosmetic live item via SetItemStackCount(0)
        //    (ONLY pass live entries returned by GetAllItems to avoid native null FInventoryEntry* dereference!)
        for (int i = 0; i < afterItems.Count; i++)
        {
            var entry = afterItems[i];
            ulong uid = entry.ItemData.SessionUID.UID;
            if (uid == 0 || uid == keepUid) continue;
            string tLow = TagStr(entry.ItemData.TypeTag).ToLowerInvariant();
            if (tLow.StartsWith("sw.item.currency.") || tLow.Contains("cosmetic") || tLow.Contains("skin")) continue;
            inv.SetItemStackCount(entry.ItemData.SessionUID, 0);
            removedCount++;
        }

        // 4) Ensure the plain sword is equipped and clear any stale recovery lock
        inv.EquipItem(GameUI.Tag("SW.ItemSlot.Equipment.MeleeWeapon"), new FSWSessionUID { UID = keepUid });
        ClearStaleRecoveryLock();
        return true;
    }

    public bool RecoverIfNeeded(UObject ctx, ABaseCharacter hero)
    {
        EnsureLists();
        if (SessionActive || hero == null || !UKismetSystemLibrary.IsValid(hero)) return false;
        RiftArmoryRecoverySave rec;
        if (!ModSave.Load(RecoverySlotName, out rec) || !rec.Active) return false;
        Owner = rec.Owner;
        if (!Matches(ctx, hero) || rec.RiftOwnedUids == null || rec.OwnedTypes == null || rec.BaselineUids == null ||
            rec.OriginalSlotTags == null || rec.OriginalSlotUids == null || rec.OriginalSlotItemTags == null || rec.SavedEmeralds < 0f) return false;
        OwnedTypes = new List<string>(rec.OwnedTypes);
        ActiveMode = rec.Mode ?? "recovered";
        SavedOverworldEmeralds = rec.SavedEmeralds;
        OriginalSlotTags = new List<string>(rec.OriginalSlotTags);
        OriginalSlotUids = new List<ulong>(rec.OriginalSlotUids);
        OriginalSlotItemTags = new List<string>(rec.OriginalSlotItemTags);
        BaselineUids = new List<ulong>(rec.BaselineUids);
        RiftOwnedUids = new List<ulong>(rec.RiftOwnedUids);
        SessionActive = true;
        RecoveriesRun++;
        bool ok = EndSession(ctx, hero);
        SessionActive = false;
        return ok;
    }

    static List<string> BuildPresetItemTags(string p)
    {
        var t = new List<string>();
        if (p == "vanguard") { t.Add("SW.Item.Axe"); t.Add("SW.Item.StalwartChest"); t.Add("SW.Item.Artifact.DeathcapMushroom"); }
        else if (p == "ranger") { t.Add("SW.Item.Bow"); t.Add("SW.Item.ScavengerChest"); t.Add("SW.Item.Artifact.Quiver"); }
        else if (p == "storm") { t.Add("SW.Item.Battlestaff"); t.Add("SW.Item.EvocationChest"); t.Add("SW.Item.Artifact.LightningRod"); }
        else if (p == "keeper") { t.Add("SW.Item.Glaive"); t.Add("SW.Item.WolfclutchChest"); t.Add("SW.Item.Talisman.Wolf"); }
        return t;
    }

    static List<string> BuildProgressionPool(string p)
    {
        var pool = new List<string>();
        if (p == "vanguard") { pool.Add("SW.Item.Shortbow"); pool.Add("SW.Item.StalwartHelmet"); pool.Add("SW.Item.StalwartLeggings"); pool.Add("SW.Item.StalwartBoots"); pool.Add("SW.Item.Artifact.IronHideLute"); pool.Add("SW.Item.GreatAxe"); pool.Add("SW.Item.Talisman.IronGolem"); }
        else if (p == "ranger") { pool.Add("SW.Item.Dagger"); pool.Add("SW.Item.ScavengerHelmet"); pool.Add("SW.Item.ScavengerLeggings"); pool.Add("SW.Item.ScavengerBoots"); pool.Add("SW.Item.Artifact.LightningQuiver"); pool.Add("SW.Item.Longbow"); pool.Add("SW.Item.Talisman.Wolf"); }
        else if (p == "storm") { pool.Add("SW.Item.Bow"); pool.Add("SW.Item.EvocationHelmet"); pool.Add("SW.Item.EvocationLeggings"); pool.Add("SW.Item.EvocationBoots"); pool.Add("SW.Item.Artifact.BlizzardStaff"); pool.Add("SW.Item.Artifact.CorruptedBeacon"); pool.Add("SW.Item.Talisman.Wolf"); }
        else if (p == "keeper") { pool.Add("SW.Item.Bow"); pool.Add("SW.Item.WolfclutchHelmet"); pool.Add("SW.Item.WolfclutchLeggings"); pool.Add("SW.Item.WolfclutchBoots"); pool.Add("SW.Item.Artifact.TotemOfRegeneration"); pool.Add("SW.Item.Artifact.CarapaceOcarina"); pool.Add("SW.Item.Talisman.IronGolem"); }
        else { pool.Add("SW.Item.Artifact.DeathcapMushroom"); pool.Add("SW.Item.Artifact.LightningQuiver"); pool.Add("SW.Item.Artifact.TotemOfRegeneration"); pool.Add("SW.Item.Talisman.Wolf"); pool.Add("SW.Item.Talisman.IronGolem"); }
        return pool;
    }

    void EnsureTalismansEquipped(UInventoryManagerComponent inv)
    {
        if (inv == null) return;
        var eqUids = new List<ulong>();
        var used = new List<string>();
        var eq = inv.GetEquippedItems();
        if (eq != null) foreach (var e in eq) { eqUids.Add(e.ItemData.SessionUID.UID); string s = TagStr(e.EquippedSlot); if (!string.IsNullOrEmpty(s)) used.Add(s); }
        string[] tSlots = { "SW.ItemSlot.Equipment.Talisman.Slot1", "SW.ItemSlot.Equipment.Talisman.Slot2", "SW.ItemSlot.Equipment.Talisman.Slot3" };
        var all = inv.GetAllItems();
        if (all == null) return;
        foreach (var e in all)
        {
            ulong uid = e.ItemData.SessionUID.UID;
            if (!RiftOwnedUids.Contains(uid) || eqUids.Contains(uid) || !TagStr(e.ItemData.TypeTag).Contains("Talisman")) continue;
            for (int k = 0; k < tSlots.Length; k++)
                if (!used.Contains(tSlots[k])) { inv.EquipItem(GameUI.Tag(tSlots[k]), e.ItemData.SessionUID); used.Add(tSlots[k]); eqUids.Add(uid); break; }
        }
    }

    bool SpawnTrackedInternal(UObject ctx, ABaseCharacter hero, UInventoryManagerComponent inv, string tag, bool autoEquip)
    {
        if (!Matches(ctx, hero)) return false;
        var before = inv.GetAllItems();
        if (before == null) return false;
        var ids = new List<ulong>();
        foreach (var it in before) ids.Add(it.ItemData.SessionUID.UID);
        if (autoEquip) UActorUtil.SpawnAndEquipItem(hero, GameUI.Tag(tag), new List<FGameplayTag>());
        else UActorUtil.SpawnAndAddItem(hero, GameUI.Tag(tag), new List<FGameplayTag>());
        var after = inv.GetAllItems();
        if (after == null || !Matches(ctx, hero)) return false;
        ulong uid = 0;
        foreach (var it in after)
        {
            ulong id = it.ItemData.SessionUID.UID;
            if (ids.Contains(id) || TagStr(it.ItemData.TypeTag) != tag) continue;
            if (uid != 0 || id == 0 || BaselineUids.Contains(id) || RiftOwnedUids.Contains(id) || it.StackCount != 1) return false;
            uid = id;
        }
        if (uid == 0) return false;
        RiftOwnedUids.Add(uid);
        OwnedTypes.Add(tag);
        if (!SaveJournal()) return false;
        if (autoEquip) EnsureTalismansEquipped(inv);
        RefreshActiveTags(inv);
        return true;
    }

    void RefreshActiveTags(UInventoryManagerComponent inv)
    {
        ActiveRiftItemTags.Clear();
        EquippedPetTalismans = 0;
        if (inv == null) return;
        var eq = inv.GetEquippedItems();
        if (eq == null) return;
        foreach (var e in eq)
        {
            string t = TagStr(e.ItemData.TypeTag);
            string s = TagStr(e.EquippedSlot);
            if (!string.IsNullOrEmpty(t)) { ActiveRiftItemTags.Add(t); if (t.Contains("Talisman") || s.Contains("Talisman")) EquippedPetTalismans++; }
        }
    }

    public bool BeginSession(UObject ctx, ABaseCharacter hero, string preset)
    {
        EnsureLists();
        LastFailReason = "";
        if (hero == null || !UKismetSystemLibrary.IsValid(hero)) { LastFailReason = "hero-invalid"; return false; }
        if (SessionActive) { LastFailReason = "session-already-active"; return false; }
        if (Pending() && !RecoverIfNeeded(ctx, hero) && Pending() && !ClearStaleRecoveryLock()) { LastFailReason = "stale-lock-autoclear-failed"; return false; }
        var actor = ctx as ModActor;
        if (actor == null) { LastFailReason = "actor-null"; return false; }
        var start = actor.Snapshot(hero);
        Owner = start.Owner;
        if (!Matches(ctx, hero)) { LastFailReason = string.IsNullOrEmpty(start.Owner) ? "owner-missing" : "owner-mismatch"; return false; }
        if (!start.InventoryKnown) { LastFailReason = "inv-unknown-" + actor.LastSnapshotIssue; return false; }
        if (start.Emeralds < 0f) { LastFailReason = "emeralds-unreadable"; return false; }
        if (!ModSave.Save("RiftBaseline046", start)) { LastFailReason = "save-baseline-failed"; return false; }
        var inv = GetInv(hero);
        if (inv == null) { LastFailReason = "inv-component-null"; return false; }

        OriginalSlotTags.Clear(); OriginalSlotUids.Clear(); OriginalSlotItemTags.Clear();
        BaselineUids.Clear(); RiftOwnedUids.Clear(); OwnedTypes.Clear(); ActiveRiftItemTags.Clear();
        EquippedPetTalismans = 0; UpgradesApplied = 0; SwapsApplied = 0; ProgressionGrants = 0;
        SavedOverworldEmeralds = start.Emeralds;
        ActiveMode = (preset == "none" || preset == "copy" || preset == "snapshot") ? "copy" : preset;

        var allBefore = inv.GetAllItems();
        if (allBefore != null) foreach (var e in allBefore) { ulong u = e.ItemData.SessionUID.UID; if (u != 0 && !BaselineUids.Contains(u)) BaselineUids.Add(u); }
        var eqBefore = inv.GetEquippedItems();
        if (eqBefore != null)
            foreach (var e in eqBefore)
            {
                string sl = TagStr(e.EquippedSlot);
                ulong u = e.ItemData.SessionUID.UID;
                if (!string.IsNullOrEmpty(sl) && u != 0) { OriginalSlotTags.Add(sl); OriginalSlotUids.Add(u); OriginalSlotItemTags.Add(TagStr(e.ItemData.TypeTag)); }
            }

        SessionActive = true;
        if (!SaveJournal()) { SessionActive = false; LastFailReason = "save-recovery-failed"; return false; }
        for (int i = 0; i < AllSlots.Length; i++) inv.UnequipItemFromSlot(GameUI.Tag(AllSlots[i]));

        var toSpawn = ActiveMode == "copy" ? new List<string>(OriginalSlotItemTags) : BuildPresetItemTags(ActiveMode);
        for (int i = 0; i < toSpawn.Count; i++)
        {
            if (string.IsNullOrEmpty(toSpawn[i]) || SpawnTrackedInternal(ctx, hero, inv, toSpawn[i], true)) continue;
            LastFailReason = "spawn-failed-" + toSpawn[i];
            EndSession(ctx, hero);
            return false;
        }
        return true;
    }

    public static float ComputeBalancedRewardPower(int roundNo, int sectorIndex, bool isFinalBoss, int improveStacks)
    {
        int sec = sectorIndex > 0 ? sectorIndex : 1;
        int r = roundNo > 0 ? roundNo : 1;
        float b = 8f + r * 2.5f + (sec - 1) * 14f;
        return b + (isFinalBoss ? 12f : (r % 8 == 4 ? 6f : 0f)) + improveStacks * (isFinalBoss ? 6f : 5f);
    }

    public string ChooseBossGroundDrop(int roundNo, int sectorIndex, bool isFinalBoss, out string displayName)
    {
        if (ActiveMode == "ranger") { displayName = isFinalBoss ? "雷电箭袋" : "长弓"; return isFinalBoss ? "SW.Item.Artifact.LightningQuiver" : "SW.Item.Longbow"; }
        if (ActiveMode == "storm") { displayName = isFinalBoss ? "腐化信标" : "引雷杖"; return isFinalBoss ? "SW.Item.Artifact.CorruptedBeacon" : "SW.Item.Artifact.LightningRod"; }
        if (ActiveMode == "keeper") { displayName = isFinalBoss ? "铁傀儡护符" : "长柄战刃"; return isFinalBoss ? "SW.Item.Talisman.IronGolem" : "SW.Item.Glaive"; }
        if (isFinalBoss) { displayName = sectorIndex >= 2 ? "暴雪法杖" : "再生图腾"; return sectorIndex >= 2 ? "SW.Item.Artifact.BlizzardStaff" : "SW.Item.Artifact.TotemOfRegeneration"; }
        displayName = "巨斧"; return "SW.Item.GreatAxe";
    }

    public string GrantSpecificToBag(UObject ctx, ABaseCharacter hero, string tag)
    {
        if (!SessionActive || hero == null || string.IsNullOrEmpty(tag)) return "";
        var inv = GetInv(hero);
        if (inv == null || !SpawnTrackedInternal(ctx, hero, inv, tag, false)) return "";
        SwapsApplied++;
        return tag;
    }

    public string GrantNextProgressionGear(UObject ctx, ABaseCharacter hero)
    {
        if (!SessionActive || hero == null) return "";
        var inv = GetInv(hero);
        var pool = BuildProgressionPool(ActiveMode);
        if (inv == null || ProgressionGrants >= pool.Count) return "";
        string tag = pool[ProgressionGrants];
        if (!SpawnTrackedInternal(ctx, hero, inv, tag, true)) return "";
        ProgressionGrants++;
        return tag;
    }

    public bool ImproveRiftWeapon(UObject ctx, ABaseCharacter hero, float newPower)
    {
        if (!SessionActive || !Matches(ctx, hero)) return false;
        var inv = GetInv(hero);
        if (inv == null) return false;
        var eq = inv.GetEquippedItems();
        if (eq == null) return false;
        bool up = false;
        foreach (var e in eq)
        {
            if (!RiftOwnedUids.Contains(e.ItemData.SessionUID.UID)) continue;
            string sl = TagStr(e.EquippedSlot);
            if ((sl == "SW.ItemSlot.Equipment.MeleeWeapon" || sl == "SW.ItemSlot.Equipment.RangedWeapon") && inv.UpgradeItemPower(e.EquippedSlot, e.ItemData.SessionUID, newPower)) up = true;
        }
        if (up) UpgradesApplied++;
        return up;
    }

    public bool SwapRiftItem(UObject ctx, ABaseCharacter hero, string slotTag, string newTag)
    {
        if (!SessionActive || hero == null || string.IsNullOrEmpty(newTag)) return false;
        var inv = GetInv(hero);
        if (inv == null || !SpawnTrackedInternal(ctx, hero, inv, newTag, true)) return false;
        SwapsApplied++;
        return true;
    }

    public bool ClampExperienceToBaseline(ABaseCharacter hero)
    {
        if (!SessionActive || hero == null || !UKismetSystemLibrary.IsValid(hero) || hero.AbilitySystemComponent == null) return false;
        RiftBaseline start;
        if (!ModSave.Load("RiftBaseline046", out start)) return false;
        var asc = hero.AbilitySystemComponent;
        bool clamped = false;
        FGameplayAttribute attr; bool found;
        if (start.XP >= 0f && USWCoreGASUtil.TryGetAttributeSlow(asc, "XP", out attr) && asc.GetGameplayAttributeValue(attr, out found) > start.XP + 0.01f && found)
        { USWCoreGASUtil.SetNumericAttributeBase(asc, attr, start.XP); clamped = true; }
        if (start.Level >= 0f && USWCoreGASUtil.TryGetAttributeSlow(asc, "Level", out attr) && asc.GetGameplayAttributeValue(attr, out found) > start.Level + 0.01f && found)
        { USWCoreGASUtil.SetNumericAttributeBase(asc, attr, start.Level); clamped = true; }
        return clamped;
    }

    /// <summary>
    /// 0.5.0 Leak-Proof EndSession:
    /// 1) Always unequip Rift items and UNCONDITIONALLY delete EVERY RiftOwnedUids via SetItemStackCount(0) FIRST,
    ///    so Rift gear can NEVER remain leaked in the player's bag even if a slot restore check later reports mismatch!
    /// 2) Re-equip all original Overworld slots from baseline, restore Emeralds, clamp XP, restore combat multipliers.
    /// </summary>
    public bool EndSession(UObject ctx, ABaseCharacter hero)
    {
        EnsureLists();
        if (!SessionActive || !Matches(ctx, hero)) return false;
        var actor = ctx as ModActor;
        var inv = GetInv(hero);
        RiftBaseline start;
        if (inv == null || actor == null || !ModSave.Load("RiftBaseline046", out start)) return false;

        // Step 1: Unequip any Rift-owned items and UNCONDITIONALLY delete every LIVE RiftOwnedUid FIRST!
        // IMPORTANT: ONLY pass live FSWSessionUID entries returned by GetAllItems() — NEVER call native
        // UInventoryManagerComponent methods on stale or already-deleted UIDs (causes 0x0 null-entry AV in 1.2.2.0!).
        for (int i = 0; i < AllSlots.Length; i++) inv.UnequipItemFromSlot(GameUI.Tag(AllSlots[i]));
        var liveItems = inv.GetAllItems();
        if (liveItems != null)
        {
            for (int i = 0; i < liveItems.Count; i++)
            {
                ulong uid = liveItems[i].ItemData.SessionUID.UID;
                if (uid != 0 && RiftOwnedUids.Contains(uid))
                    inv.SetItemStackCount(liveItems[i].ItemData.SessionUID, 0);
            }
        }

        // Step 2: Re-equip original Overworld slots (ONLY if the baseline UID is still present in live inventory!)
        var remainItems = inv.GetAllItems();
        var liveUidSet = new List<ulong>();
        if (remainItems != null)
            for (int i = 0; i < remainItems.Count; i++)
                if (remainItems[i].ItemData.SessionUID.UID != 0) liveUidSet.Add(remainItems[i].ItemData.SessionUID.UID);
        for (int i = 0; i < AllSlots.Length && start.Slots != null && i < start.Slots.Count; i++)
            if (start.Slots[i] != 0 && liveUidSet.Contains(start.Slots[i]))
                inv.EquipItem(GameUI.Tag(AllSlots[i]), new FSWSessionUID { UID = start.Slots[i] });

        // Step 3: Restore Emeralds, clamp XP, and restore combat multipliers
        float bal = ReadEmeralds(hero);
        if (bal >= 0f && start.Emeralds >= 0f && bal != start.Emeralds) RestoreEmeralds(hero, start.Emeralds);
        ClampExperienceToBaseline(hero);
        actor.RestoreGrowth(hero, start);

        // Step 4: Verify zero RiftOwnedUids remain in bag
        var final = actor.Snapshot(hero);
        bool riftClean = true;
        if (final.Items != null)
            for (int i = 0; i < RiftOwnedUids.Count; i++)
                if (final.Items.Contains(RiftOwnedUids[i])) riftClean = false;

        bool cleared = ModSave.Save(RecoverySlotName, MakeClearedSave());
        RiftArmoryRecoverySave chk;
        if (!cleared || (ModSave.Load(RecoverySlotName, out chk) && chk.Active)) ModSave.Delete(RecoverySlotName);

        SessionActive = false;
        ActiveMode = "none";
        ActiveRiftItemTags.Clear();
        EquippedPetTalismans = 0;
        RiftOwnedUids.Clear();
        OwnedTypes.Clear();
        return riftClean && final.Emeralds == start.Emeralds;
    }

    public string GetSummaryText()
    {
        EnsureLists();
        if (!SessionActive) return "独立装备库：未激活（外部主世界状态）";
        string ml = ActiveMode == "copy" ? "外部复制独立副本" : ("高塔白板成长[" + ActiveMode + "]");
        return "独立装备库：" + ml + " | 裂隙件数:" + RiftOwnedUids.Count + " | 补槽:" + ProgressionGrants + " | 宠物护符:" + EquippedPetTalismans + "（与主世界隔离）";
    }
}
