using NeoRune;
using System.Collections.Generic;
using UE.CoreUObject;
using UE.Dungeons;
using UE.Engine;
using UE.GameplayAbilities;
using UE.InventorySystem;
using UE.PlayerCharacterManager;
using UE.SWCoreGAS;

namespace RiftBossProbe;

// Personal values stay in local ModSave only. Export markers never contain an ID.
public struct RiftBaseline
{
    public string Owner;
    public List<ulong> Items;
    public List<int> Counts;
    public List<string> Tags;
    public List<ulong> Slots;
    public List<string> Effects;
    public List<string> Quests;
    public float Emeralds;
    public float XP;
    public float Level;
    public float Melee;
    public float Ranged;
    public bool InventoryKnown;
    public bool EffectsKnown;
    public bool QuestsKnown;
}

public struct RiftDifference
{
    public string Stage;
    public List<string> Changes;
}

public partial class ModActor
{
    const string BaselineSlot = "RiftBaseline046";
    string lastSnapshotIssue;
    public string LastSnapshotIssue { get { return string.IsNullOrEmpty(lastSnapshotIssue) ? "ok" : lastSnapshotIssue; } }

    public string ActiveOwner()
    {
        var pc = World.PlayerController(this);
        if (pc == null || !LocalOnly()) return "";
        var system = USubsystemBlueprintLibrary.GetLocalPlayerSubSystemFromPlayerController(pc,
            Unreal.ClassOf<UPlayerCharacterManagerSubsystem>()) as UPlayerCharacterManagerSubsystem;
        if (system == null || !UKismetSystemLibrary.IsValid(system)) return "";
        var manager = system.Get();
        if (manager == null || !UKismetSystemLibrary.IsValid(manager)) return "";
        var key = manager.GetActiveCharacterIdString();
        if (string.IsNullOrEmpty(key) || key == "None" || key == "0" || key == "00000000-0000-0000-0000-000000000000") return "";
        return key;
    }

    float ReadStat(ABaseCharacter hero, string key)
    {
        var asc = hero.AbilitySystemComponent;
        FGameplayAttribute attr;
        if (asc == null || !USWCoreGASUtil.TryGetAttributeSlow(asc, key, out attr)) return -1f;
        bool found;
        float value = asc.GetGameplayAttributeValue(attr, out found);
        return found && value >= 0f ? value : -1f;
    }

    public RiftBaseline Snapshot(ABaseCharacter hero)
    {
        lastSnapshotIssue = "ok";
        var row = new RiftBaseline {
            Owner = ActiveOwner(), Items = new List<ulong>(), Tags = new List<string>(),
            Counts = new List<int>(), Slots = new List<ulong>(), Effects = new List<string>(), Quests = new List<string>(),
            Emeralds = ReadStat(hero, "Emeralds"), XP = ReadStat(hero, "XP"), Level = ReadStat(hero, "Level"),
            Melee = ReadStat(hero, "MeleeDamageMultiplier"), Ranged = ReadStat(hero, "RangedDamageMultiplier")
        };
        if (string.IsNullOrEmpty(row.Owner)) lastSnapshotIssue = "owner-empty";
        var inv = UInventoryManagerComponent.GetComponent(hero);
        if (inv == null)
        {
            if (lastSnapshotIssue == "ok") lastSnapshotIssue = "inv-null";
        }
        else
        {
            var entries = inv.GetAllItems();
            row.InventoryKnown = entries != null;
            if (entries == null)
            {
                if (lastSnapshotIssue == "ok") lastSnapshotIssue = "entries-null";
            }
            else
            {
                foreach (var item in entries)
                {
                    ulong uid = item.ItemData.SessionUID.UID;
                    if (uid == 0) { row.InventoryKnown = false; if (lastSnapshotIssue == "ok") lastSnapshotIssue = "uid-zero"; }
                    else if (row.Items.Contains(uid)) { row.InventoryKnown = false; if (lastSnapshotIssue == "ok") lastSnapshotIssue = "uid-dup"; }
                    row.Items.Add(uid);
                    row.Tags.Add(item.ItemData.TypeTag.TagName.ToString());
                    row.Counts.Add(item.StackCount);
                }
            }
            foreach (var name in RiftArmory.GetAllEquipmentSlots())
            {
                var equipped = inv.GetEquippedItemsOnSlot(GameUI.Tag(name));
                ulong uid = 0;
                if (equipped != null && equipped.Count > 1)
                {
                    row.InventoryKnown = false;
                    if (lastSnapshotIssue == "ok") lastSnapshotIssue = "slot-gt1";
                }
                else if (equipped != null && equipped.Count == 1)
                {
                    uid = equipped[0].ItemData.SessionUID.UID;
                    if (uid == 0 || !row.Items.Contains(uid))
                    {
                        row.InventoryKnown = false;
                        if (lastSnapshotIssue == "ok") lastSnapshotIssue = "slot-uid-missing";
                    }
                }
                row.Slots.Add(uid);
            }
        }
        var asc = hero.AbilitySystemComponent;
        if (asc != null)
        {
            var active = asc.GetActiveEffects(new FGameplayEffectQuery());
            row.EffectsKnown = active != null;
            if (active != null)
            {
                foreach (var handle in active)
                {
                    var effect = UAbilitySystemBlueprintLibrary.GetGameplayEffectFromActiveEffectHandle(handle);
                    if (effect == null || !UKismetSystemLibrary.IsValid(effect)) row.EffectsKnown = false;
                    else row.Effects.Add(UKismetSystemLibrary.GetClassDisplayName(UGameplayStatics.GetObjectClass(effect)));
                }
            }
        }
        var runners = World.FindAll(this, Unreal.ClassOf<AQuestRunner>());
        if (runners != null)
        {
            foreach (var actor in runners)
            {
                var runner = actor as AQuestRunner;
                if (runner == null || !UKismetSystemLibrary.IsValid(runner)) continue;
                var quests = runner.GetActiveQuests();
                var completed = runner.GetCompletedQuests();
                if (quests == null || completed == null) continue;
                row.QuestsKnown = true;
                foreach (var q in quests)
                {
                    if (q == null || string.IsNullOrEmpty(q.ID)) row.QuestsKnown = false;
                    else row.Quests.Add("active-" + q.ID);
                }
                foreach (var q in completed)
                {
                    if (q == null || string.IsNullOrEmpty(q.ID)) row.QuestsKnown = false;
                    else row.Quests.Add("completed-" + q.ID);
                }
                break;
            }
        }
        return row;
    }

    void DiffStat(List<string> changes, string name, float before, float after)
    {
        if (before < 0f || after < 0f) changes.Add(name + "=unknown");
        else if (before != after) changes.Add(name + "=" + Metric(before) + "->" + Metric(after));
    }

    void DiffNames(List<string> changes, string name, List<string> before, List<string> after)
    {
        var remaining = new List<string>(after);
        foreach (var item in before)
        {
            if (remaining.Contains(item)) remaining.Remove(item);
            else changes.Add(name + "=" + item + "->absent");
        }
        foreach (var item in remaining) changes.Add(name + "=absent->" + item);
    }

    int ItemIndex(List<ulong> ids, ulong id)
    {
        for (int i = 0; i < ids.Count; i++) if (ids[i] == id) return i;
        return -1;
    }

    public int AuditBaseline(ABaseCharacter hero, string stage)
    {
        RiftBaseline before;
        if (!ModSave.Load(BaselineSlot, out before) || hero == null || hero != World.Player(this) ||
            string.IsNullOrEmpty(before.Owner) || before.Owner != ActiveOwner()) return -1;
        var after = Snapshot(hero);
        if (after.Owner != before.Owner) return -1;
        var changes = new List<string>();
        if (!before.InventoryKnown || !after.InventoryKnown || before.Slots == null || before.Items == null ||
            before.Counts == null || before.Tags == null || before.Slots.Count != after.Slots.Count ||
            before.Items.Count != before.Counts.Count || before.Items.Count != before.Tags.Count) changes.Add("inventory=unknown");
        else
        {
            for (int i = 0; i < before.Items.Count; i++)
            {
                int j = ItemIndex(after.Items, before.Items[i]);
                if (j < 0) changes.Add("item" + Num(i) + "=" + before.Tags[i] + "->absent");
                else
                {
                    if (before.Counts[i] != after.Counts[j]) changes.Add("stack" + Num(i) + "=" + Num(before.Counts[i]) + "->" + Num(after.Counts[j]));
                    if (before.Tags[i] != after.Tags[j]) changes.Add("item" + Num(i) + "=" + before.Tags[i] + "->" + after.Tags[j]);
                }
            }
            for (int j = 0; j < after.Items.Count; j++)
                if (!before.Items.Contains(after.Items[j])) changes.Add("item+" + Num(j) + "=absent->" + after.Tags[j]);
            for (int k = 0; k < before.Slots.Count; k++)
            {
                if (before.Slots[k] == after.Slots[k]) continue;
                string from = before.Slots[k] == 0 ? "empty" : Num(ItemIndex(before.Items, before.Slots[k]));
                string to = after.Slots[k] == 0 ? "empty" : Num(ItemIndex(before.Items, after.Slots[k]));
                changes.Add("slot" + Num(k) + "=" + from + "->" + to);
            }
        }
        DiffStat(changes, "emeralds", before.Emeralds, after.Emeralds);
        DiffStat(changes, "xp", before.XP, after.XP);
        DiffStat(changes, "level", before.Level, after.Level);
        DiffStat(changes, "melee", before.Melee, after.Melee);
        DiffStat(changes, "ranged", before.Ranged, after.Ranged);
        if (!before.EffectsKnown || !after.EffectsKnown || before.Effects == null) changes.Add("effects=unknown");
        else DiffNames(changes, "effect", before.Effects, after.Effects);
        if (!before.QuestsKnown || !after.QuestsKnown || before.Quests == null) changes.Add("quests=unknown");
        else DiffNames(changes, "quest", before.Quests, after.Quests);
        ModSave.Save("RiftDiff046-" + stage, new RiftDifference { Stage = stage, Changes = changes });
        WriteFile("RGDIFF046_" + sessionKey + "_" + stage + "_" + Num(changes.Count) + ".png");
        return changes.Count;
    }
}
