using NeoRune;
using System;
using System.Collections.Generic;
using UE.CoreUObject;
using UE.Dungeons;
using UE.Engine;
using UE.GameplayAbilities;
using UE.GameplayTags;
using UE.InventorySystem;
using UE.SpicewoodGAS;
using UE.SWCoreGAS;
using UE.SWCoreGameplay;

namespace RiftBossProbe;

/// <summary>
/// 008 · 裂隙范围原版怪物掉落隔离器（不执行全图清物，主世界对照怪零干预）。
/// 1) 进图快照已有世界拾取物与角色初始背包（UID + StackCount）/绿宝石；未进裂隙时所有方法严格空操作。
/// 2) 仅对裂隙归属的普通怪、首领、敌对召唤物（ABaseCharacter）执行单怪前置拦截：
///    - 拆除 ULootDropComponent（TearDownComponent + Deactivate + K2_DestroyComponent）
///    - 清除 ASC 上的 UGA_DropItem / DropLoot 技能（ClearAbility）
///    - 两者均未命中时显式记录能力缺口（no-pre-drop-hook），绝不隐瞒。
/// 3) 死亡点拾取拦截严格限定在当前裂隙房间三维边界盒内，且只拦绿宝石与装备掉落（保留灵魂球与战斗消耗品/箭矢/食物）。
/// 4) 每次审计生成带会话/关次/波次/序号的唯一 RGLOT047 标记，核查绿宝石增量、非授权新 UID、既有物品堆叠增量与读取失败缺口。
/// </summary>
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
    public List<string> SuppressedMobKinds;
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
        if (SuppressedMobKinds == null) SuppressedMobKinds = new List<string>();
        if (SuppressedMobTags == null) SuppressedMobTags = new List<string>();
        if (MobCompStrippedFlags == null) MobCompStrippedFlags = new List<int>();
        if (MobAbilityClearedCounts == null) MobAbilityClearedCounts = new List<int>();
        if (MobGapNotes == null) MobGapNotes = new List<string>();
        if (KnownSafeItemUids == null) KnownSafeItemUids = new List<ulong>();
        if (KnownSafeItemStacks == null) KnownSafeItemStacks = new List<int>();
        if (LastCapabilityGap == null) LastCapabilityGap = "none";
    }

    static int IndexOfUlong(List<ulong> list, ulong val)
    {
        if (list == null) return -1;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] == val) return i;
        }
        return -1;
    }

    static float ReadHeroEmeralds(ABaseCharacter hero)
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

    static UInventoryManagerComponent GetHeroInventory(ABaseCharacter hero)
    {
        if (hero == null || !UKismetSystemLibrary.IsValid(hero)) return null;
        var inv = UInventoryManagerComponent.GetComponent(hero);
        if (inv != null && UKismetSystemLibrary.IsValid(inv)) return inv;
        var pc = hero as APlayerCharacter;
        if (pc != null && pc.InventoryManagerComponent != null && UKismetSystemLibrary.IsValid(pc.InventoryManagerComponent))
            return pc.InventoryManagerComponent;
        return null;
    }

    static bool IsDropAbility(UGameplayAbility ab)
    {
        if (ab == null) return false;
        if (ab is UGA_DropItem) return true;
        string name = (UKismetSystemLibrary.GetObjectName(ab) ?? "").ToLowerInvariant();
        string cls = (UKismetSystemLibrary.GetClassDisplayName(UGameplayStatics.GetObjectClass(ab)) ?? "").ToLowerInvariant();
        if (name.Contains("dropsoul") || cls.Contains("dropsoul")) return false;
        return name.Contains("dropitem") || name.Contains("droploot") || name.Contains("spawncurrency") || name.Contains("lootdrop")
            || cls.Contains("dropitem") || cls.Contains("droploot") || cls.Contains("spawncurrency") || cls.Contains("lootdrop");
    }

    static bool IsCombatConsumableOrSoul(string tagLower, string nameLower, string clsLower)
    {
        if (tagLower.Contains(".soul") || nameLower.Contains("soul") || clsLower.Contains("soul")) return true;
        if (tagLower.Contains("consumable") || tagLower.Contains("arrow") || tagLower.Contains("food") || tagLower.Contains("potion") || tagLower.Contains("tnt"))
            return true;
        if (nameLower.Contains("arrow") || nameLower.Contains("bread") || nameLower.Contains("apple") || nameLower.Contains("potion")
            || nameLower.Contains("food") || nameLower.Contains("consumable") || nameLower.Contains("berry") || nameLower.Contains("pork")
            || nameLower.Contains("melon") || nameLower.Contains("salmon") || nameLower.Contains("tnt"))
            return true;
        if (clsLower.Contains("consumable") || clsLower.Contains("arrow") || clsLower.Contains("potion") || clsLower.Contains("food"))
            return true;
        return false;
    }

    /// <summary>
    /// 严格限定只拦截“绿宝石”与“原版装备/宝箱”掉落，保留灵魂球与局内战斗消耗品（食物/箭矢/药水/TNT）。
    /// </summary>
    static bool IsBlockedLootPickup(AActor actor)
    {
        if (actor == null || !UKismetSystemLibrary.IsValid(actor)) return false;
        if (actor is ABaseCharacter) return false;

        string tagStr = USWTypeComponent.GetTypeTagFromActor(actor, true).TagName.ToString();
        string tagLow = (tagStr ?? "").ToLowerInvariant();
        string nameLow = (UKismetSystemLibrary.GetObjectName(actor) ?? "").ToLowerInvariant();
        string clsLow = (UKismetSystemLibrary.GetClassDisplayName(UGameplayStatics.GetObjectClass(actor)) ?? "").ToLowerInvariant();

        if (IsCombatConsumableOrSoul(tagLow, nameLow, clsLow)) return false;

        if (!string.IsNullOrEmpty(tagLow))
        {
            if (tagLow.StartsWith("sw.item.currency.emerald")) return true;
            if (tagLow.StartsWith("sw.item.") && !tagLow.StartsWith("sw.item.currency.")) return true;
        }

        if (actor is ALootActor) return true;
        var itemComp = actor.GetComponentByClass(Unreal.ClassOf<UPickupItemComponent>());
        if (itemComp != null && UKismetSystemLibrary.IsValid(itemComp)) return true;

        var walkComp = actor.GetComponentByClass(Unreal.ClassOf<UWalkPickupComponent>());
        if (walkComp != null && UKismetSystemLibrary.IsValid(walkComp))
        {
            return nameLow.Contains("emerald") || clsLow.Contains("emerald")
                || nameLow.Contains("gear") || clsLow.Contains("gear")
                || nameLow.Contains("weapon") || nameLow.Contains("armor") || nameLow.Contains("artifact") || nameLow.Contains("talisman")
                || nameLow.Contains("droppeditem") || clsLow.Contains("droppeditem");
        }
        return false;
    }

    void SnapshotHeroBaseline(ABaseCharacter hero)
    {
        LastAuditEmeralds = ReadHeroEmeralds(hero);
        KnownSafeItemUids.Clear();
        KnownSafeItemStacks.Clear();
        var inv = GetHeroInventory(hero);
        if (inv == null) return;
        var items = inv.GetAllItems();
        if (items == null) return;
        for (int i = 0; i < items.Count; i++)
        {
            ulong uid = items[i].ItemData.SessionUID.UID;
            if (uid != 0 && IndexOfUlong(KnownSafeItemUids, uid) < 0)
            {
                KnownSafeItemUids.Add(uid);
                KnownSafeItemStacks.Add(items[i].StackCount);
            }
        }
    }

    public void BeginRiftSession(UObject ctx, ABaseCharacter hero)
    {
        EnsureLists();
        SessionActive = true;
        AuditSequence = 0;
        NormalSuppressedCount = 0;
        BossSuppressedCount = 0;
        SummonSuppressedCount = 0;
        LootCompStrippedCount = 0;
        DropAbilityClearedCount = 0;
        ArenaDropsInterceptedCount = 0;
        EmeraldLeakEvents = 0;
        ItemLeakEvents = 0;
        CapabilityGapCount = 0;
        LastCapabilityGap = "none";

        BaselineWorldActors.Clear();
        SuppressedMobs.Clear();
        SuppressedMobKinds.Clear();
        SuppressedMobTags.Clear();
        MobCompStrippedFlags.Clear();
        MobAbilityClearedCounts.Clear();
        MobGapNotes.Clear();

        SnapshotHeroBaseline(hero);

        if (ctx != null)
        {
            List<AActor> existing;
            UGameplayStatics.GetAllActorsOfClass(ctx, Unreal.ClassOf<AActor>(), out existing);
            if (existing != null)
            {
                for (int i = 0; i < existing.Count; i++)
                {
                    var a = existing[i];
                    if (a != null && UKismetSystemLibrary.IsValid(a) && IsBlockedLootPickup(a))
                    {
                        BaselineWorldActors.Add(a);
                    }
                }
            }
        }
    }

    public void EndRiftSession()
    {
        EnsureLists();
        SessionActive = false;
        BaselineWorldActors.Clear();
        SuppressedMobs.Clear();
        SuppressedMobKinds.Clear();
        SuppressedMobTags.Clear();
        MobCompStrippedFlags.Clear();
        MobAbilityClearedCounts.Clear();
        MobGapNotes.Clear();
        KnownSafeItemUids.Clear();
        KnownSafeItemStacks.Clear();
    }

    public void SyncAuthorizedRiftUids(List<ulong> authorizedUids, ABaseCharacter hero)
    {
        EnsureLists();
        if (authorizedUids == null) return;
        var inv = GetHeroInventory(hero);
        var items = inv != null ? inv.GetAllItems() : new List<FInventoryEntry>();
        for (int i = 0; i < authorizedUids.Count; i++)
        {
            ulong uid = authorizedUids[i];
            if (uid == 0) continue;
            int stackNow = 1;
            if (items != null)
            {
                for (int j = 0; j < items.Count; j++)
                {
                    if (items[j].ItemData.SessionUID.UID == uid) { stackNow = items[j].StackCount; break; }
                }
            }
            int idx = IndexOfUlong(KnownSafeItemUids, uid);
            if (idx < 0)
            {
                KnownSafeItemUids.Add(uid);
                KnownSafeItemStacks.Add(stackNow);
            }
            else if (stackNow > KnownSafeItemStacks[idx])
            {
                KnownSafeItemStacks[idx] = stackNow;
            }
        }
    }

    public bool SuppressMobDrops(AActor mob, string kind, string tag)
    {
        EnsureLists();
        if (!SessionActive) return false;
        if (mob == null || !UKismetSystemLibrary.IsValid(mob)) return false;
        // 仅作用于角色单位，禁止对箭矢/药水弹/VFX 等投射物调用导致假缺口
        var foe = mob as ABaseCharacter;
        if (foe == null) return false;
        if (SuppressedMobs.Contains(mob)) return true;

        int compStripped = 0;
        var lootComp = mob.GetComponentByClass(Unreal.ClassOf<ULootDropComponent>()) as ULootDropComponent;
        if (lootComp != null && UKismetSystemLibrary.IsValid(lootComp))
        {
            lootComp.TearDownComponent();
            lootComp.Deactivate();
            lootComp.K2_DestroyComponent(mob);
            compStripped = 1;
            LootCompStrippedCount++;
        }

        int abCleared = 0;
        if (foe.AbilitySystemComponent != null && UKismetSystemLibrary.IsValid(foe.AbilitySystemComponent))
        {
            var asc = foe.AbilitySystemComponent;
            var items = asc.ActivatableAbilities.Items;
            if (items != null)
            {
                var toClear = new List<FGameplayAbilitySpecHandle>();
                for (int i = 0; i < items.Count; i++)
                {
                    var spec = items[i];
                    if (IsDropAbility(spec.Ability))
                    {
                        toClear.Add(spec.Handle);
                    }
                }
                for (int i = 0; i < toClear.Count; i++)
                {
                    asc.ClearAbility(toClear[i]);
                    abCleared++;
                    DropAbilityClearedCount++;
                }
            }
        }

        string gap = (compStripped == 0 && abCleared == 0) ? "no-pre-drop-hook" : "none";
        if (gap != "none")
        {
            CapabilityGapCount++;
            LastCapabilityGap = gap;
        }

        string safeKind = string.IsNullOrEmpty(kind) ? "normal" : kind;
        string safeTag = string.IsNullOrEmpty(tag) ? "unknown" : tag;
        SuppressedMobs.Add(mob);
        SuppressedMobKinds.Add(safeKind);
        SuppressedMobTags.Add(safeTag);
        MobCompStrippedFlags.Add(compStripped);
        MobAbilityClearedCounts.Add(abCleared);
        MobGapNotes.Add(gap);

        if (safeKind == "boss") BossSuppressedCount++;
        else if (safeKind == "summon") SummonSuppressedCount++;
        else NormalSuppressedCount++;

        return compStripped > 0 || abCleared > 0;
    }

    public int InterceptArenaDeathPointDrops(
        UObject ctx,
        ABaseCharacter hero,
        FVector roomCenter,
        double halfW,
        double halfD,
        List<AActor> ignoreActors)
    {
        EnsureLists();
        if (!SessionActive || ctx == null) return 0;

        List<AActor> allActors;
        UGameplayStatics.GetAllActorsOfClass(ctx, Unreal.ClassOf<AActor>(), out allActors);
        if (allActors == null) return 0;

        double maxDx = halfW + 450.0;
        double maxDy = halfD + 450.0;
        int intercepted = 0;

        for (int i = 0; i < allActors.Count; i++)
        {
            var actor = allActors[i];
            if (actor == null || actor == hero || !UKismetSystemLibrary.IsValid(actor)) continue;

            // 0.4.9 PERF FIX: Check 3D arena bounds FIRST (Z=+9500 filters out ~99.8% of 3000+ Overworld actors in O(1)
            // before touching O(N) BaselineWorldActors.Contains or UObject component/tag reflection).
            var pos = actor.K2_GetActorLocation();
            double dz = pos.Z - roomCenter.Z;
            if (dz < -1200.0 || dz > 1200.0) continue;
            double dx = pos.X - roomCenter.X;
            if (dx < -maxDx || dx > maxDx) continue;
            double dy = pos.Y - roomCenter.Y;
            if (dy < -maxDy || dy > maxDy) continue;

            if (BaselineWorldActors.Contains(actor)) continue;
            if (ignoreActors != null && ignoreActors.Contains(actor)) continue;
            if (!IsBlockedLootPickup(actor)) continue;

            var walk = actor.GetComponentByClass(Unreal.ClassOf<UWalkPickupComponent>()) as UWalkPickupComponent;
            if (walk != null && UKismetSystemLibrary.IsValid(walk))
            {
                walk.PullInItem = false;
                walk.TargetPlayer = null;
                walk.CollisionDistance = 0f;
                walk.AllowPickupWhenDead = false;
                walk.ResetPickup();
                walk.Deactivate();
            }
            actor.K2_DestroyActor();
            intercepted++;
            ArenaDropsInterceptedCount++;
        }
        return intercepted;
    }

    static string AppendGap(string current, string extra)
    {
        if (string.IsNullOrEmpty(extra) || extra == "none") return current;
        if (string.IsNullOrEmpty(current) || current == "none") return extra;
        if (current.Contains(extra)) return current;
        return current + "+" + extra;
    }

    static string CleanTok(string s)
    {
        if (string.IsNullOrEmpty(s)) return "unknown";
        return s.Replace(".", "~").Replace(":", "-").Replace(" ", "").Replace("/", "-");
    }

    /// <summary>
    /// 审计单次或整波击杀（普通怪 / 首领 / 召唤物 / 延迟复检）：
    /// 生成唯一 RGLOT047 标记，汇总目标集合内所有怪的前置拦截缺口、绿宝石变化、新 UID、堆叠增长与读取失败。
    /// </summary>
    public string AuditMobKill(
        string sessionKey,
        int runNumber,
        int roundNo,
        int waveIdx,
        ABaseCharacter hero,
        List<AActor> auditedMobs,
        string kind,
        string fallbackTag,
        List<ulong> authorizedRiftUids)
    {
        EnsureLists();
        SyncAuthorizedRiftUids(authorizedRiftUids, hero);
        AuditSequence++;

        int compStrippedTotal = 0;
        int abClearedTotal = 0;
        string preGap = "none";
        string resolvedTag = fallbackTag;
        bool matchedAny = false;

        if (auditedMobs != null && auditedMobs.Count > 0)
        {
            for (int m = 0; m < auditedMobs.Count; m++)
            {
                var mob = auditedMobs[m];
                if (mob == null) continue;
                int idx = SuppressedMobs.IndexOf(mob);
                if (idx >= 0)
                {
                    matchedAny = true;
                    compStrippedTotal += MobCompStrippedFlags[idx];
                    abClearedTotal += MobAbilityClearedCounts[idx];
                    if (MobGapNotes[idx] != "none") preGap = AppendGap(preGap, MobGapNotes[idx]);
                    if (string.IsNullOrEmpty(resolvedTag) || resolvedTag == "unknown") resolvedTag = SuppressedMobTags[idx];
                }
                else
                {
                    preGap = AppendGap(preGap, "untracked");
                }
            }
        }
        if (!matchedAny && kind != "delayed" && (auditedMobs == null || auditedMobs.Count == 0))
        {
            preGap = AppendGap(preGap, "untracked");
        }

        string gap = preGap;
        int emDelta = 0;
        float curEm = ReadHeroEmeralds(hero);
        if (curEm < 0f)
        {
            gap = AppendGap(gap, "read-emeralds-failed");
        }
        else if (LastAuditEmeralds >= 0f)
        {
            emDelta = (int)Math.Round(curEm - LastAuditEmeralds);
            LastAuditEmeralds = curEm;
        }
        else
        {
            LastAuditEmeralds = curEm;
        }

        int unexpectedItems = 0;
        int stackGrowth = 0;
        var inv = GetHeroInventory(hero);
        if (inv == null)
        {
            gap = AppendGap(gap, "read-inventory-failed");
        }
        else
        {
            var items = inv.GetAllItems();
            if (items != null)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    ulong uid = items[i].ItemData.SessionUID.UID;
                    int stk = items[i].StackCount;
                    if (uid == 0) continue;
                    int idx = IndexOfUlong(KnownSafeItemUids, uid);
                    if (idx < 0)
                    {
                        unexpectedItems++;
                        KnownSafeItemUids.Add(uid);
                        KnownSafeItemStacks.Add(stk);
                    }
                    else if (stk > KnownSafeItemStacks[idx])
                    {
                        stackGrowth += (stk - KnownSafeItemStacks[idx]);
                        KnownSafeItemStacks[idx] = stk;
                    }
                }
            }
        }

        if (emDelta > 0)
        {
            EmeraldLeakEvents++;
            gap = AppendGap(gap, "emerald-leak");
        }
        if (unexpectedItems > 0)
        {
            ItemLeakEvents++;
            gap = AppendGap(gap, "item-leak");
        }
        if (stackGrowth > 0)
        {
            ItemLeakEvents++;
            gap = AppendGap(gap, "stack-leak");
        }
        if (gap != "none")
        {
            CapabilityGapCount++;
            LastCapabilityGap = gap;
        }

        string safeSess = string.IsNullOrEmpty(sessionKey) ? "nosess" : CleanTok(sessionKey);
        string safeKind = string.IsNullOrEmpty(kind) ? "normal" : CleanTok(kind);
        string safeTag = CleanTok(resolvedTag);
        return "RGLOT047_" + safeSess + "_" + runNumber + "_r" + roundNo + "_w" + waveIdx + "_q" + AuditSequence +
            "_" + safeKind + "_" + safeTag +
            "_c" + compStrippedTotal + "_a" + abClearedTotal +
            "_drop" + ArenaDropsInterceptedCount +
            "_em" + emDelta + "_it" + unexpectedItems + "_stk" + stackGrowth +
            "_gap" + gap;
    }
}
