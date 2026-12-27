using NeoRune;
using System;
using System.Collections.Generic;
using UE.CoreUObject;
using UE.Dungeons;
using UE.Engine;
using UE.GameplayAbilities;
using UE.InventorySystem;
using UE.SpicewoodGAS;
using UE.SWCoreGAS;
using UE.SWCoreGameplay;

namespace RiftBossProbe;

/// <summary>008 · Rift-scoped vanilla loot drop suppressor & Z-first arena death-point interceptor.</summary>
public class RiftLootGuard : UObject
{
    public bool SessionActive;
    public float LastAuditEmeralds;
    public int AuditSequence;
    public int NormalSuppressedCount;
    public int BossSuppressedCount;
    public int SummonSuppressedCount;
    public int LootCompStrippedCount;
    public int DropAbilityClearedCount;
    public int ArenaDropsInterceptedCount;
    public int EmeraldLeakEvents;
    public int ItemLeakEvents;
    public int CapabilityGapCount;
    public string LastCapabilityGap;
    public List<AActor> BaselineWorldActors;
    public List<AActor> SuppressedMobs;
    public List<string> SuppressedMobTags;
    public List<int> MobCompStrippedFlags;
    public List<int> MobAbilityClearedCounts;
    public List<string> MobGapNotes;
    public List<ulong> KnownSafeItemUids;
    public List<int> KnownSafeItemStacks;

    public void EnsureLists()
    {
        if (BaselineWorldActors == null) BaselineWorldActors = new List<AActor>();
        if (SuppressedMobs == null) SuppressedMobs = new List<AActor>();
        if (SuppressedMobTags == null) SuppressedMobTags = new List<string>();
        if (MobCompStrippedFlags == null) MobCompStrippedFlags = new List<int>();
        if (MobAbilityClearedCounts == null) MobAbilityClearedCounts = new List<int>();
        if (MobGapNotes == null) MobGapNotes = new List<string>();
        if (KnownSafeItemUids == null) KnownSafeItemUids = new List<ulong>();
        if (KnownSafeItemStacks == null) KnownSafeItemStacks = new List<int>();
        if (LastCapabilityGap == null) LastCapabilityGap = "none";
    }

    static int IdxOf(List<ulong> l, ulong v) { if (l == null) return -1; for (int i = 0; i < l.Count; i++) if (l[i] == v) return i; return -1; }

    static float ReadEm(ABaseCharacter hero)
    {
        if (hero == null || !UKismetSystemLibrary.IsValid(hero) || hero.AbilitySystemComponent == null) return -1f;
        FGameplayAttribute a;
        if (!USWCoreGASUtil.TryGetAttributeSlow(hero.AbilitySystemComponent, "Emeralds", out a)) return -1f;
        bool f; float v = hero.AbilitySystemComponent.GetGameplayAttributeValue(a, out f);
        return f ? v : -1f;
    }

    static UInventoryManagerComponent GetInv(ABaseCharacter hero)
    {
        if (hero == null || !UKismetSystemLibrary.IsValid(hero)) return null;
        var inv = UInventoryManagerComponent.GetComponent(hero);
        if (inv != null && UKismetSystemLibrary.IsValid(inv)) return inv;
        var pc = hero as APlayerCharacter;
        return (pc != null && pc.InventoryManagerComponent != null && UKismetSystemLibrary.IsValid(pc.InventoryManagerComponent)) ? pc.InventoryManagerComponent : null;
    }

    static bool IsDropAbility(UGameplayAbility ab)
    {
        if (ab == null) return false;
        if (ab is UGA_DropItem) return true;
        string s = ((UKismetSystemLibrary.GetObjectName(ab) ?? "") + " " + (UKismetSystemLibrary.GetClassDisplayName(UGameplayStatics.GetObjectClass(ab)) ?? "")).ToLowerInvariant();
        if (s.Contains("dropsoul")) return false;
        return s.Contains("dropitem") || s.Contains("droploot") || s.Contains("spawncurrency") || s.Contains("lootdrop");
    }

    static bool IsBlockedLootPickup(AActor actor)
    {
        if (actor == null || !UKismetSystemLibrary.IsValid(actor) || actor is ABaseCharacter) return false;
        string t = (USWTypeComponent.GetTypeTagFromActor(actor, true).TagName.ToString() ?? "").ToLowerInvariant();
        string n = (UKismetSystemLibrary.GetObjectName(actor) ?? "").ToLowerInvariant();
        string c = (UKismetSystemLibrary.GetClassDisplayName(UGameplayStatics.GetObjectClass(actor)) ?? "").ToLowerInvariant();
        string all = t + " " + n + " " + c;
        if (all.Contains("soul") || all.Contains("consumable") || all.Contains("arrow") || all.Contains("food") || all.Contains("potion") || all.Contains("tnt") || all.Contains("bread") || all.Contains("apple")) return false;
        if (t.StartsWith("sw.item.currency.emerald") || (t.StartsWith("sw.item.") && !t.StartsWith("sw.item.currency."))) return true;
        if (actor is ALootActor) return true;
        var ic = actor.GetComponentByClass(Unreal.ClassOf<UPickupItemComponent>());
        if (ic != null && UKismetSystemLibrary.IsValid(ic)) return true;
        var wc = actor.GetComponentByClass(Unreal.ClassOf<UWalkPickupComponent>());
        return wc != null && UKismetSystemLibrary.IsValid(wc) && (all.Contains("emerald") || all.Contains("gear") || all.Contains("weapon") || all.Contains("armor") || all.Contains("artifact") || all.Contains("talisman") || all.Contains("droppeditem"));
    }

    public void BeginRiftSession(UObject ctx, ABaseCharacter hero)
    {
        EnsureLists();
        SessionActive = true; AuditSequence = 0; NormalSuppressedCount = 0; BossSuppressedCount = 0; SummonSuppressedCount = 0;
        LootCompStrippedCount = 0; DropAbilityClearedCount = 0; ArenaDropsInterceptedCount = 0; EmeraldLeakEvents = 0; ItemLeakEvents = 0; CapabilityGapCount = 0; LastCapabilityGap = "none";
        BaselineWorldActors.Clear(); SuppressedMobs.Clear(); SuppressedMobTags.Clear(); MobCompStrippedFlags.Clear(); MobAbilityClearedCounts.Clear(); MobGapNotes.Clear(); KnownSafeItemUids.Clear(); KnownSafeItemStacks.Clear();
        LastAuditEmeralds = ReadEm(hero);
        var inv = GetInv(hero);
        if (inv != null)
        {
            var items = inv.GetAllItems();
            if (items != null) for (int i = 0; i < items.Count; i++) { ulong u = items[i].ItemData.SessionUID.UID; if (u != 0 && IdxOf(KnownSafeItemUids, u) < 0) { KnownSafeItemUids.Add(u); KnownSafeItemStacks.Add(items[i].StackCount); } }
        }
        if (ctx != null)
        {
            List<AActor> existing;
            UGameplayStatics.GetAllActorsOfClass(ctx, Unreal.ClassOf<AActor>(), out existing);
            if (existing != null) for (int i = 0; i < existing.Count; i++) if (IsBlockedLootPickup(existing[i])) BaselineWorldActors.Add(existing[i]);
        }
    }

    public void EndRiftSession()
    {
        EnsureLists();
        SessionActive = false;
        BaselineWorldActors.Clear(); SuppressedMobs.Clear(); SuppressedMobTags.Clear(); MobCompStrippedFlags.Clear(); MobAbilityClearedCounts.Clear(); MobGapNotes.Clear(); KnownSafeItemUids.Clear(); KnownSafeItemStacks.Clear();
    }

    public void SyncAuthorizedRiftUids(List<ulong> auth, ABaseCharacter hero)
    {
        EnsureLists();
        if (auth == null) return;
        var inv = GetInv(hero);
        if (inv == null)
        {
            for (int i = 0; i < auth.Count; i++) { ulong u = auth[i]; if (u != 0 && IdxOf(KnownSafeItemUids, u) < 0) { KnownSafeItemUids.Add(u); KnownSafeItemStacks.Add(1); } }
            return;
        }
        var items = inv.GetAllItems();
        for (int i = 0; i < auth.Count; i++)
        {
            ulong u = auth[i]; if (u == 0) continue;
            int stk = 1;
            if (items != null) for (int j = 0; j < items.Count; j++) if (items[j].ItemData.SessionUID.UID == u) { stk = items[j].StackCount; break; }
            int idx = IdxOf(KnownSafeItemUids, u);
            if (idx < 0) { KnownSafeItemUids.Add(u); KnownSafeItemStacks.Add(stk); }
            else if (stk > KnownSafeItemStacks[idx]) KnownSafeItemStacks[idx] = stk;
        }
    }

    public bool SuppressMobDrops(AActor mob, string kind, string tag)
    {
        EnsureLists();
        var foe = mob as ABaseCharacter;
        if (!SessionActive || foe == null || !UKismetSystemLibrary.IsValid(mob)) return false;
        if (SuppressedMobs.Contains(mob)) return true;

        int comp = 0;
        var lc = mob.GetComponentByClass(Unreal.ClassOf<ULootDropComponent>()) as ULootDropComponent;
        if (lc != null && UKismetSystemLibrary.IsValid(lc)) { lc.TearDownComponent(); lc.Deactivate(); lc.K2_DestroyComponent(mob); comp = 1; LootCompStrippedCount++; }

        int ab = 0;
        if (foe.AbilitySystemComponent != null && UKismetSystemLibrary.IsValid(foe.AbilitySystemComponent))
        {
            var items = foe.AbilitySystemComponent.ActivatableAbilities.Items;
            if (items != null)
            {
                var clear = new List<FGameplayAbilitySpecHandle>();
                for (int i = 0; i < items.Count; i++) if (IsDropAbility(items[i].Ability)) clear.Add(items[i].Handle);
                for (int i = 0; i < clear.Count; i++) { foe.AbilitySystemComponent.ClearAbility(clear[i]); ab++; DropAbilityClearedCount++; }
            }
        }
        string gap = (comp == 0 && ab == 0) ? "no-pre-drop-hook" : "none";
        if (gap != "none") { CapabilityGapCount++; LastCapabilityGap = gap; }
        SuppressedMobs.Add(mob); SuppressedMobTags.Add(string.IsNullOrEmpty(tag) ? "unknown" : tag);
        MobCompStrippedFlags.Add(comp); MobAbilityClearedCounts.Add(ab); MobGapNotes.Add(gap);
        if (kind == "boss") BossSuppressedCount++; else if (kind == "summon") SummonSuppressedCount++; else NormalSuppressedCount++;
        return comp > 0 || ab > 0;
    }

    public int InterceptArenaDeathPointDrops(UObject ctx, ABaseCharacter hero, FVector roomCenter, double halfW, double halfD, List<AActor> ignore)
    {
        EnsureLists();
        if (!SessionActive || ctx == null) return 0;
        List<AActor> all;
        UGameplayStatics.GetAllActorsOfClass(ctx, Unreal.ClassOf<AActor>(), out all);
        if (all == null) return 0;
        double maxDx = halfW + 450.0, maxDy = halfD + 450.0;
        int n = 0;
        for (int i = 0; i < all.Count; i++)
        {
            var a = all[i];
            if (a == null || a == hero || !UKismetSystemLibrary.IsValid(a)) continue;
            var pos = a.K2_GetActorLocation();
            double dz = pos.Z - roomCenter.Z;
            if (dz < -1200.0 || dz > 1200.0) continue;
            double dx = pos.X - roomCenter.X, dy = pos.Y - roomCenter.Y;
            if (dx < -maxDx || dx > maxDx || dy < -maxDy || dy > maxDy) continue;
            if (BaselineWorldActors.Contains(a) || (ignore != null && ignore.Contains(a)) || !IsBlockedLootPickup(a)) continue;
            var w = a.GetComponentByClass(Unreal.ClassOf<UWalkPickupComponent>()) as UWalkPickupComponent;
            if (w != null && UKismetSystemLibrary.IsValid(w)) { w.PullInItem = false; w.TargetPlayer = null; w.CollisionDistance = 0f; w.AllowPickupWhenDead = false; w.ResetPickup(); w.Deactivate(); }
            a.K2_DestroyActor(); n++; ArenaDropsInterceptedCount++;
        }
        return n;
    }

    static string AppendGap(string c, string e) { if (string.IsNullOrEmpty(e) || e == "none") return c; if (string.IsNullOrEmpty(c) || c == "none") return e; return c.Contains(e) ? c : (c + "+" + e); }
    static string Tok(string s) { return string.IsNullOrEmpty(s) ? "unknown" : s.Replace(".", "~").Replace(":", "-").Replace(" ", "").Replace("/", "-"); }

    public string AuditMobKill(string sess, int runNo, int roundNo, int waveIdx, ABaseCharacter hero, List<AActor> mobs, string kind, string fallbackTag, List<ulong> authUids)
    {
        EnsureLists();
        SyncAuthorizedRiftUids(authUids, hero);
        AuditSequence++;
        int cTot = 0, aTot = 0; string gap = "none"; string tag = fallbackTag;
        if (mobs != null && mobs.Count > 0)
            for (int m = 0; m < mobs.Count; m++)
            {
                int idx = SuppressedMobs.IndexOf(mobs[m]);
                if (idx >= 0) { cTot += MobCompStrippedFlags[idx]; aTot += MobAbilityClearedCounts[idx]; gap = AppendGap(gap, MobGapNotes[idx]); if (string.IsNullOrEmpty(tag) || tag == "unknown") tag = SuppressedMobTags[idx]; }
                else gap = AppendGap(gap, "untracked");
            }
        else if (kind != "delayed") gap = AppendGap(gap, "untracked");

        int emDelta = 0; float curEm = ReadEm(hero);
        if (curEm < 0f) gap = AppendGap(gap, "read-emeralds-failed");
        else { if (LastAuditEmeralds >= 0f) emDelta = (int)Math.Round(curEm - LastAuditEmeralds); LastAuditEmeralds = curEm; }

        int newIt = 0, stkGrow = 0;
        var inv = GetInv(hero);
        if (inv == null) gap = AppendGap(gap, "read-inventory-failed");
        else
        {
            var items = inv.GetAllItems();
            if (items != null) for (int i = 0; i < items.Count; i++)
            {
                ulong u = items[i].ItemData.SessionUID.UID; int stk = items[i].StackCount; if (u == 0) continue;
                int idx = IdxOf(KnownSafeItemUids, u);
                if (idx < 0) { newIt++; KnownSafeItemUids.Add(u); KnownSafeItemStacks.Add(stk); }
                else if (stk > KnownSafeItemStacks[idx]) { stkGrow += stk - KnownSafeItemStacks[idx]; KnownSafeItemStacks[idx] = stk; }
            }
        }
        if (emDelta > 0) { EmeraldLeakEvents++; gap = AppendGap(gap, "emerald-leak"); }
        if (newIt > 0) { ItemLeakEvents++; gap = AppendGap(gap, "item-leak"); }
        if (stkGrow > 0) { ItemLeakEvents++; gap = AppendGap(gap, "stack-leak"); }
        if (gap != "none") { CapabilityGapCount++; LastCapabilityGap = gap; }
        return "RGLOT047_" + (string.IsNullOrEmpty(sess) ? "nosess" : Tok(sess)) + "_" + runNo + "_r" + roundNo + "_w" + waveIdx + "_q" + AuditSequence + "_" + Tok(kind) + "_" + Tok(tag) + "_c" + cTot + "_a" + aTot + "_drop" + ArenaDropsInterceptedCount + "_em" + emDelta + "_it" + newIt + "_stk" + stkGrow + "_gap" + gap;
    }
}
