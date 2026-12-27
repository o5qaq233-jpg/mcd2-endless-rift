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
        var sys = USubsystemBlueprintLibrary.GetLocalPlayerSubSystemFromPlayerController(pc, Unreal.ClassOf<UPlayerCharacterManagerSubsystem>()) as UPlayerCharacterManagerSubsystem;
        var mgr = (sys != null && UKismetSystemLibrary.IsValid(sys)) ? sys.Get() : null;
        if (mgr == null || !UKismetSystemLibrary.IsValid(mgr)) return "";
        var key = mgr.GetActiveCharacterIdString();
        return (string.IsNullOrEmpty(key) || key == "None" || key == "0" || key == "00000000-0000-0000-0000-000000000000") ? "" : key;
    }

    float ReadStat(ABaseCharacter hero, string key)
    {
        var asc = hero != null ? hero.AbilitySystemComponent : null;
        FGameplayAttribute attr;
        if (asc == null || !USWCoreGASUtil.TryGetAttributeSlow(asc, key, out attr)) return -1f;
        bool found;
        float val = asc.GetGameplayAttributeValue(attr, out found);
        return found && val >= 0f ? val : -1f;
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
        var inv = hero != null ? UInventoryManagerComponent.GetComponent(hero) : null;
        if (inv == null) { if (lastSnapshotIssue == "ok") lastSnapshotIssue = "inv-null"; }
        else
        {
            var entries = inv.GetAllItems();
            row.InventoryKnown = entries != null;
            if (entries == null) { if (lastSnapshotIssue == "ok") lastSnapshotIssue = "entries-null"; }
            else
            {
                foreach (var item in entries)
                {
                    ulong uid = item.ItemData.SessionUID.UID;
                    if (uid == 0 || row.Items.Contains(uid)) { row.InventoryKnown = false; if (lastSnapshotIssue == "ok") lastSnapshotIssue = uid == 0 ? "uid-zero" : "uid-dup"; }
                    row.Items.Add(uid);
                    row.Tags.Add(item.ItemData.TypeTag.TagName.ToString());
                    row.Counts.Add(item.StackCount);
                }
            }
            foreach (var name in RiftArmory.GetAllEquipmentSlots())
            {
                var eq = inv.GetEquippedItemsOnSlot(GameUI.Tag(name));
                ulong uid = 0;
                if (eq != null && eq.Count > 1) { row.InventoryKnown = false; if (lastSnapshotIssue == "ok") lastSnapshotIssue = "slot-gt1"; }
                else if (eq != null && eq.Count == 1)
                {
                    uid = eq[0].ItemData.SessionUID.UID;
                    if (uid == 0 || !row.Items.Contains(uid)) { row.InventoryKnown = false; if (lastSnapshotIssue == "ok") lastSnapshotIssue = "slot-uid-missing"; }
                }
                row.Slots.Add(uid);
            }
        }
        var asc = hero != null ? hero.AbilitySystemComponent : null;
        if (asc != null)
        {
            var active = asc.GetActiveEffects(new FGameplayEffectQuery());
            row.EffectsKnown = active != null;
            if (active != null)
                foreach (var h in active)
                {
                    var eff = UAbilitySystemBlueprintLibrary.GetGameplayEffectFromActiveEffectHandle(h);
                    if (eff == null || !UKismetSystemLibrary.IsValid(eff)) row.EffectsKnown = false;
                    else row.Effects.Add(UKismetSystemLibrary.GetClassDisplayName(UGameplayStatics.GetObjectClass(eff)));
                }
        }
        var runners = World.FindAll(this, Unreal.ClassOf<AQuestRunner>());
        if (runners != null)
            foreach (var a in runners)
            {
                var r = a as AQuestRunner;
                if (r == null || !UKismetSystemLibrary.IsValid(r)) continue;
                var aq = r.GetActiveQuests();
                var cq = r.GetCompletedQuests();
                if (aq == null || cq == null) continue;
                row.QuestsKnown = true;
                foreach (var q in aq) { if (q == null || string.IsNullOrEmpty(q.ID)) row.QuestsKnown = false; else row.Quests.Add("active-" + q.ID); }
                foreach (var q in cq) { if (q == null || string.IsNullOrEmpty(q.ID)) row.QuestsKnown = false; else row.Quests.Add("completed-" + q.ID); }
                break;
            }
        return row;
    }

    void DiffStat(List<string> ch, string name, float a, float b)
    {
        if (a < 0f || b < 0f) ch.Add(name + "=unknown");
        else if (a != b) ch.Add(name + "=" + Metric(a) + "->" + Metric(b));
    }

    void DiffNames(List<string> ch, string name, List<string> before, List<string> after)
    {
        var rem = new List<string>(after);
        foreach (var x in before) { if (rem.Contains(x)) rem.Remove(x); else ch.Add(name + "=" + x + "->absent"); }
        foreach (var x in rem) ch.Add(name + "=absent->" + x);
    }

    int ItemIndex(List<ulong> ids, ulong id) { for (int i = 0; i < ids.Count; i++) if (ids[i] == id) return i; return -1; }

    public int AuditBaseline(ABaseCharacter hero, string stage)
    {
        RiftBaseline before;
        if (!ModSave.Load(BaselineSlot, out before) || hero == null || hero != World.Player(this) || string.IsNullOrEmpty(before.Owner) || before.Owner != ActiveOwner()) return -1;
        var after = Snapshot(hero);
        if (after.Owner != before.Owner) return -1;
        var ch = new List<string>();
        if (!before.InventoryKnown || !after.InventoryKnown || before.Slots == null || before.Items == null || before.Counts == null || before.Tags == null || before.Slots.Count != after.Slots.Count) ch.Add("inventory=unknown");
        else
        {
            for (int i = 0; i < before.Items.Count; i++)
            {
                int j = ItemIndex(after.Items, before.Items[i]);
                if (j < 0) ch.Add("item" + Num(i) + "=" + before.Tags[i] + "->absent");
                else
                {
                    if (before.Counts[i] != after.Counts[j]) ch.Add("stack" + Num(i) + "=" + Num(before.Counts[i]) + "->" + Num(after.Counts[j]));
                    if (before.Tags[i] != after.Tags[j]) ch.Add("item" + Num(i) + "=" + before.Tags[i] + "->" + after.Tags[j]);
                }
            }
            for (int j = 0; j < after.Items.Count; j++) if (!before.Items.Contains(after.Items[j])) ch.Add("item+" + Num(j) + "=absent->" + after.Tags[j]);
            for (int k = 0; k < before.Slots.Count; k++)
                if (before.Slots[k] != after.Slots[k]) ch.Add("slot" + Num(k) + "=" + (before.Slots[k] == 0 ? "empty" : Num(ItemIndex(before.Items, before.Slots[k]))) + "->" + (after.Slots[k] == 0 ? "empty" : Num(ItemIndex(before.Items, after.Slots[k]))));
        }
        DiffStat(ch, "emeralds", before.Emeralds, after.Emeralds);
        DiffStat(ch, "xp", before.XP, after.XP);
        DiffStat(ch, "level", before.Level, after.Level);
        DiffStat(ch, "melee", before.Melee, after.Melee);
        DiffStat(ch, "ranged", before.Ranged, after.Ranged);
        if (!before.EffectsKnown || !after.EffectsKnown || before.Effects == null) ch.Add("effects=unknown"); else DiffNames(ch, "effect", before.Effects, after.Effects);
        if (!before.QuestsKnown || !after.QuestsKnown || before.Quests == null) ch.Add("quests=unknown"); else DiffNames(ch, "quest", before.Quests, after.Quests);
        ModSave.Save("RiftDiff046-" + stage, new RiftDifference { Stage = stage, Changes = ch });
        WriteFile("RGDIFF046_" + sessionKey + "_" + stage + "_" + Num(ch.Count) + ".png");
        return ch.Count;
    }
}
