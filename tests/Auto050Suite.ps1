$ErrorActionPreference = 'Stop'
# 0.5.0 Full Behavioral Offline Regression Suite
# Compiles real probes/RiftBossProbe-0.5.0/*.cs against offline C# stubs and exercises all 5 live bug fixes + core gameplay parity.

$auto047Raw = Get-Content -LiteralPath "$PSScriptRoot/Auto047Integration.ps1" -Raw -Encoding UTF8
$srcMarker = '$src = ""'
$idx = $auto047Raw.IndexOf($srcMarker)
if ($idx -lt 0) { throw "Cannot locate stub builder in Auto047Integration.ps1" }
$stubBuilder = $auto047Raw.Substring(0, $idx)
$stubBuilder = $stubBuilder -replace '\$PSScriptRoot', $PSScriptRoot
$stubBuilder = $stubBuilder -replace 'public class ALootActor : AActor \{\}', @"
public class ALootActor : AActor {}
public class KeyListener : AActor { public event Action Pressed; public void Stop() { Alive = false; } public void Fire() { if (Pressed != null) Pressed(); } }
public static class Input { public static List<KeyListener> Listeners = new List<KeyListener>(); public static Dictionary<string, KeyListener> LastByKey = new Dictionary<string, KeyListener>(); public static KeyListener OnKey(UObject ctx, string key) { var kl = new KeyListener { Name = key }; Listeners.Add(kl); LastByKey[key] = kl; return kl; } }
public enum ESlateVisibility { Visible, Collapsed, Hidden }
public enum ETextJustify { Left, Center, Right }
public enum EMouseLockMode { DoNotLock, LockOnCapture, LockAlways, LockInFullscreen }
public enum ESpicewoodWidgetInputMode { Menu, Game, GameAndMenu }
public enum EButtonClickMethod { DownAndUp, MouseDown, MouseUp, PreciseClick }
public enum EButtonPressMethod { DownAndUp, ButtonPress, ButtonRelease }
public struct FGeometry {}
public struct FInputEvent { public bool IsRepeat; }
public struct FKeyEvent { public string KeyName; public bool IsRepeat; }
public struct FEventReply { public bool WasHandled; }
public static class UKismetInputLibrary
{
    public static FKey GetKey(FKeyEvent e) { return new FKey { KeyName = e.KeyName ?? "" }; }
    public static bool InputEvent_IsRepeat(FInputEvent e) { return e.IsRepeat; }
}
"@
$stubBuilder = $stubBuilder -replace '\$stubs = \$stubs -replace ''public class UNiagaraComponent', @"
`$stubs = `$stubs -replace 'public class FKey \{\}', 'public class FKey { public string KeyName = ""; }'
`$stubs = `$stubs -replace 'public static bool Save<T>\(string name, T data\) where T : struct \{ Store\[name\] = data; return true; \}', 'public static bool Save<T>(string name, T data) where T : struct { Store[name] = data; return true; } public static void Delete(string name) { Store.Remove(name); } public static bool Exists(string name) { return Store.ContainsKey(name); }'
`$stubs = `$stubs -replace 'public const string InGameMenu = "SW\.UI\.Layer\.InGameMenu";', 'public const string InGameMenu = "SW.UI.Layer.InGameMenu"; public const string Modal = "SW.UI.Layer.Modal";'
`$stubs = `$stubs -replace 'public void SetUserFocus\(APlayerController pc\)\{if\(IsFocusable\) Focus=this;\}', 'public bool IsEnabledVal = true; public ESlateVisibility Vis = ESlateVisibility.Visible; public void SetIsEnabled(bool v) { IsEnabledVal = v; } public bool GetIsEnabled() { return IsEnabledVal; } public void SetVisibility(ESlateVisibility v) { Vis = v; } public ESlateVisibility GetVisibility() { return Vis; } public void SetUserFocus(APlayerController pc){if(IsFocusable && IsEnabledVal) Focus=this;}'
`$stubs = `$stubs -replace 'public void SetText\(string text\) \{ Text = text; \}', 'public bool AutoWrap; public float WrapTextAt; public float LineHeightPercentage = 1f; public void SetText(string text) { Text = text; } public void SetAutoWrapText(bool v) { AutoWrap = v; } public void SetJustification(ETextJustify j) {}'
`$stubs = `$stubs -replace 'public void SetBackgroundColor\(FLinearColor c\) \{\}', 'public FLinearColor BgColor = new FLinearColor(); public void SetBackgroundColor(FLinearColor c) { BgColor = c; } public void SetClickMethod(EButtonClickMethod m) {} public void SetPressMethod(EButtonPressMethod m) {}'
`$stubs = `$stubs -replace 'public class UCommonActivatableWidget : UWidget \{ public bool Closed; public UWidgetTree WidgetTree = new UWidgetTree\(\); \}', 'public class UCommonActivatableWidget : UWidget { public bool Closed; public UWidgetTree WidgetTree = new UWidgetTree(); public bool bSupportsActivationFocus; public bool bAutoRestoreFocus; public bool bShouldUpdateLocalPlayerInput; public int RefreshFocusCalls; public void RequestRefreshFocus() { RefreshFocusCalls++; } protected virtual UWidget BP_GetDesiredFocusTarget() { return this; } protected virtual bool BP_OnHandleBackAction() { return false; } protected virtual void BP_OnActivated() {} public virtual FEventReply OnPreviewKeyDown(FGeometry g, FKeyEvent e) { return UWidgetBlueprintLibrary.Unhandled(); } public virtual FEventReply OnKeyDown(FGeometry g, FKeyEvent e) { return UWidgetBlueprintLibrary.Unhandled(); } public UWidget CallDesiredFocus() { return BP_GetDesiredFocusTarget(); } public bool CallBackAction() { return BP_OnHandleBackAction(); } public void CallActivated() { BP_OnActivated(); } } public abstract class USpicewoodActivatableWidget : UCommonActivatableWidget { public ESpicewoodWidgetInputMode InputConfig; public bool bIsBackHandler; public bool bIsFocusable; public FGameplayTag ActivatedAudioTag; public FGameplayTag DeactivatedAudioTag; public virtual void OnInitialized() {} }'
`$stubs = `$stubs -replace 'public static void SpawnAndEquipItem', 'public static void SpawnAndAddItem(AActor hero, FGameplayTag tag, List<FGameplayTag> extra) { SpawnAndEquipItem(hero, tag, extra); } public static void SpawnAndEquipItem'
`$stubs = `$stubs -replace 'public class UNiagaraComponent
"@

$stubs = $null
Invoke-Expression $stubBuilder

# Patch stubs for 0.5.0 APIs cleanly
$stubs = $stubs -replace 'public class FName \{[^\r\n]+\}', 'public class FName { public string Value = ""; public override string ToString() { return Value ?? ""; } public static implicit operator FName(string s) { return new FName { Value = s ?? "" }; } public static bool operator ==(FName a, string b) { return (!object.ReferenceEquals(a, null) ? (a.Value ?? "") : "") == (b ?? ""); } public static bool operator !=(FName a, string b) { return !(a == b); } public override bool Equals(object o) { return o is FName f && (Value ?? "") == (f.Value ?? ""); } public override int GetHashCode() { return (Value ?? "").GetHashCode(); } }'
$stubs = $stubs -replace 'public class FKey \{ public string KeyName = ""; \}', 'public class FKey { public FName KeyName = ""; }'
$stubs = $stubs -replace 'public static FKey GetKey\(FKeyEvent e\) \{ return new FKey \{ KeyName = e\.KeyName \?\? "" \}; \}', 'public static FKey GetKey(FKeyEvent e) { return new FKey { KeyName = e.KeyName ?? "" }; }'
$stubs = $stubs -replace 'public abstract class ModMenu : UCommonActivatableWidget', 'public abstract class ModMenu : USpicewoodActivatableWidget'
$stubs = $stubs -replace 'public static List<ModMenu> OpenedMenus = new List<ModMenu>\(\);', 'public static List<UCommonActivatableWidget> OpenedMenus = new List<UCommonActivatableWidget>();'
$stubs = $stubs -replace 'public static UBorder Panel\(', 'public static UWidgetTree Tree(UCommonActivatableWidget w) { return w != null ? w.WidgetTree : null; } public static UBorder Panel('
$stubs = $stubs -replace 'public class UWidgetBlueprintLibrary \{[^\r\n]+\}', 'public class UWidgetBlueprintLibrary { public static int GameOnlyCalls; public static int GameAndUICalls; public static int FocusViewportCalls; public static UWidget LastGameAndUIFocus; public static object Create(UObject context, Type cls, object controller) { return Activator.CreateInstance(cls); } public static FEventReply Handled() { return new FEventReply { WasHandled = true }; } public static FEventReply Unhandled() { return new FEventReply { WasHandled = false }; } public static FInputEvent GetInputEventFromKeyEvent(FKeyEvent e) { return new FInputEvent { IsRepeat = e.IsRepeat }; } public static void SetInputMode_GameOnly(APlayerController pc, bool flush) { GameOnlyCalls++; } public static void SetInputMode_GameAndUIEx(APlayerController pc, UWidget focus, EMouseLockMode lockMode, bool hideCursor, bool flush) { GameAndUICalls++; LastGameAndUIFocus = focus; } public static void SetFocusToGameViewport() { FocusViewportCalls++; } }'
$stubs = $stubs -replace 'public static class Sounds \{[^\r\n]+\}', 'public static class Sounds { public const string MenuOpenTag = "SW.UI.WidgetName.SystemMenu.Audio.Activate"; public const string MenuCloseTag = "SW.UI.WidgetName.SystemMenu.Audio.Deactivate"; public static List<string> PlayedTags = new List<string>(); public static void Click(UObject ctx) {} public static void Hover(UObject ctx) {} public static void Play(UObject ctx, string tag) { PlayedTags.Add(tag); } }'
if ($stubs -notmatch 'public static class Sounds') {
    $stubs += "`npublic static class Sounds { public const string MenuOpenTag = ""SW.UI.WidgetName.SystemMenu.Audio.Activate""; public const string MenuCloseTag = ""SW.UI.WidgetName.SystemMenu.Audio.Deactivate""; public static List<string> PlayedTags = new List<string>(); public static void Click(UObject ctx) {} public static void Hover(UObject ctx) {} public static void Play(UObject ctx, string tag) { PlayedTags.Add(tag); } }"
}
$stubs = $stubs -replace 'public List<FInventoryEntry> Items = new List<FInventoryEntry>\(\);', 'public List<FInventoryEntry> Items = new List<FInventoryEntry>(); public HashSet<ulong> Favourited = new HashSet<ulong>(); public bool ForceEquipFail; bool HasUid(ulong u) { for (int i = 0; i < Items.Count; i++) if (Items[i].ItemData.SessionUID.UID == u) return true; return false; } public bool IsItemFavourited(FSWSessionUID id) { if (!HasUid(id.UID)) throw new NullReferenceException("MCD2_NATIVE_CRASH_0x0: IsItemFavourited dereferenced null FInventoryEntry* for stale/deleted UID " + id.UID); return Favourited.Contains(id.UID); } public bool FavouriteItem(FSWSessionUID id, bool fav) { if (!HasUid(id.UID)) throw new NullReferenceException("MCD2_NATIVE_CRASH_0x0: FavouriteItem dereferenced null FInventoryEntry* for UID " + id.UID); if (fav) Favourited.Add(id.UID); else Favourited.Remove(id.UID); return true; }'
$stubs = $stubs -replace 'public void SetItemStackCount\(FSWSessionUID uid, int stackAmount\)\r?\n\s*\{', 'public void SetItemStackCount(FSWSessionUID uid, int stackAmount) { if (!HasUid(uid.UID)) throw new NullReferenceException("MCD2_NATIVE_CRASH_0x0: SetItemStackCount called on stale/deleted UID " + uid.UID);'
$stubs = $stubs -replace 'public bool EquipItem\(FGameplayTag slot, FSWSessionUID uid\)\r?\n\s*\{', "public bool EquipItem(FGameplayTag slot, FSWSessionUID uid) { if (!HasUid(uid.UID)) throw new NullReferenceException(""MCD2_NATIVE_CRASH_0x0: EquipItem called on stale/deleted UID "" + uid.UID); if (ForceEquipFail) return false;"
$stubs = $stubs -replace 'public void K2_DestroyActor\(\)\s*\{', 'public static int TotalDestroyActorCalls; public void K2_DestroyActor() { TotalDestroyActorCalls++;'
$stubs = $stubs -replace 'public static void DeprecatedActorTeardown\(AActor actor\)', 'public static int TotalDeprecatedTeardownCalls; public static void DeprecatedActorTeardown(AActor actor)'
$stubs = $stubs -replace 'DeprecatedActorTeardown\(AActor actor\) \{ AutoWorld\.Cleanups\+\+; \}', 'DeprecatedActorTeardown(AActor actor) { TotalDeprecatedTeardownCalls++; AutoWorld.Cleanups++; }'
$stubs = $stubs -replace 'public void SetCollisionEnabled\(ECollisionEnabled m\) \{\}', 'public void SetCollisionEnabled(ECollisionEnabled m) {} public bool Visible = true; public void SetVisibility(bool v, bool prop) { Visible = v; }'
if ($stubs -notmatch 'SetVisibility\(bool v, bool prop\)') {
    $stubs = $stubs -replace '(public class UStaticMeshComponent[^{]*\{)', '$1 public bool Visible = true; public void SetVisibility(bool v, bool prop) { Visible = v; }'
}
$stubs = $stubs -replace '(?s)public static class GameUI\s*\{.*?\r?\n\}', @'
public static class GameUI
{
    public static FGameplayTag Tag(string value) { return new FGameplayTag { Value = value, TagName = new FName { Value = value } }; }
    public static void Toast(object owner, string message, float seconds) { AutoWorld.Toasts.Add(message); }
    public static string LastOpenLayer = "";
    public static List<string> OpenLayerHistory = new List<string>();
    public static UCommonActivatableWidget Open(object ctx, string layer, Type menuClass)
    {
        LastOpenLayer = layer;
        OpenLayerHistory.Add(layer);
        var w = Activator.CreateInstance(menuClass) as USpicewoodActivatableWidget;
        if (w != null) { w.OnInitialized(); AutoWorld.OpenedMenus.Add(w); }
        return w;
    }
    public static void Close(UCommonActivatableWidget w)
    {
        if (w != null) { w.Closed = true; AutoWorld.OpenedMenus.Remove(w); }
    }
}
'@
$stubs = $stubs -replace 'public static bool LineTraceSingle\(object context, FVector start, FVector end, ETraceTypeQuery channel, bool complex, List<AActor> ignore, EDrawDebugTrace debug, out FHitResult hit, bool ignoreSelf, FLinearColor tc, FLinearColor hc, float drawTime\)\r?\n\s*\{', 'public static bool LineTraceSingle(object context, FVector start, FVector end, ETraceTypeQuery channel, bool complex, List<AActor> ignore, EDrawDebugTrace debug, out FHitResult hit, bool ignoreSelf, FLinearColor tc, FLinearColor hc, float drawTime) {'

$src = ""
foreach ($f in @("RiftArenaBuilder.cs","RiftSharedRoom.cs","RiftCardPool.cs","RiftArmory.cs","RiftBaseline.cs","RiftWaveDirector.cs","RiftLootGuard.cs","RiftEnemyRoster.cs","RiftFinalBoss.cs","RiftAtmosphereGuard.cs","RiftHudFormatter.cs","RiftFeedbackDirector.cs","ModActor.cs","RiftMenus.cs")) {
    $rawFile = Get-Content -LiteralPath "$PSScriptRoot/../probes/RiftBossProbe-0.5.0/$f" -Raw -Encoding UTF8
    $rawFile = $rawFile -replace '(?m)^\s*using\s+[^;]+;\s*$', ''
    $rawFile = $rawFile -replace '(?m)^\s*namespace\s+RiftBossProbe;\s*$', ''
    $rawFile = $rawFile -replace '(?m)^\s*\[ModSetting\.[^\r\n]+\]\s*$', ''
    $src += "`n" + $rawFile
}

$tail = @'
public class TestModActor : ModActor
{
    public void StartMod() { AutoWorld.ActiveMod = this; ReceiveBeginPlay(); }
    public void TickAt(double t) { AutoWorld.Now = t; ReceiveTick(0.25f); }
    public void TriggerPlayerDied()
    {
        var mi = typeof(ModActor).GetMethod("OnPlayerDied", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
        mi.Invoke(this, new object[] { null, new FGameplayTag() });
    }
}

public static class Program
{
    public static int Main()
    {
        Auto050Tests.RunAll();
        return 0;
    }
}

public static class Auto050Tests
{
    static int Passed;
    static void Check(bool cond, string msg)
    {
        if (!cond) throw new Exception("FAIL: " + msg);
        Passed++;
    }
    static T Field<T>(object obj, string name)
    {
        var t = obj is TestModActor ? typeof(ModActor) : obj.GetType();
        var fi = t.GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
        return (T)fi.GetValue(obj);
    }
    static void SetField(object obj, string name, object val)
    {
        var t = obj is TestModActor ? typeof(ModActor) : obj.GetType();
        var fi = t.GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
        fi.SetValue(obj, val);
    }
    static object CallPrivate(object obj, string name, params object[] args)
    {
        var t = obj is TestModActor ? typeof(ModActor) : obj.GetType();
        var mi = t.GetMethod(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
        return mi.Invoke(obj, args);
    }

    static FInventoryEntry MakeItem(ulong uid, string typeTag, string slotTag)
    {
        return new FInventoryEntry
        {
            ItemData = new FItemData { SessionUID = new FSWSessionUID { UID = uid }, TypeTag = GameUI.Tag(typeTag), Power = 10f },
            StackCount = 1,
            EquippedSlot = GameUI.Tag(slotTag)
        };
    }

    static TestModActor CreateWorld()
    {
        AutoWorld.Reset();
        Input.Listeners.Clear();
        Input.LastByKey.Clear();
        Sounds.PlayedTags.Clear();
        GameUI.LastOpenLayer = "";
        GameUI.OpenLayerHistory.Clear();
        UWidgetBlueprintLibrary.GameOnlyCalls = 0;
        UWidgetBlueprintLibrary.GameAndUICalls = 0;
        UWidgetBlueprintLibrary.FocusViewportCalls = 0;
        AutoWorld.MissingGround = false;
        AActor.TotalDestroyActorCalls = 0;
        USWGameplayUtil.TotalDeprecatedTeardownCalls = 0;
        UWidget.Focus = null;
        var a = new TestModActor();
        AutoWorld.WorldActors.Add(a);
        a.StartMod();
        return a;
    }

    static void CompleteRoomSpawns(TestModActor a, ref double t)
    {
        while (AutoWorld.PendingSpawns.Count == 0 && t < 300) { t += 0.25; a.TickAt(t); }
        int waves = Field<int>(a, "wavesInRoom");
        for (int w = 1; w <= waves; w++)
        {
            if (w > 1) while (AutoWorld.PendingSpawns.Count == 0 && t < 300) { t += 0.25; a.TickAt(t); }
            var foes = AutoWorld.FireAllPendingSpawns();
            t += 0.25; a.TickAt(t);
            t += 0.75; a.TickAt(t);
            foreach (var f in foes) f.AbilitySystemComponent.hp = 0f;
            t += 0.25; a.TickAt(t);
        }
        while (AutoWorld.OpenedMenus.OfType<RiftRewardMenu>().Count() == 0 && t < 350) { t += 0.25; a.TickAt(t); }
    }

    public static void RunAll()
    {
        // --- TEST 1: Bug #1 Plain Sword Clean Reset + Unconditional Leak-Proof EndSession ---
        {
            var a = CreateWorld();
            var hero = AutoWorld.Hero;
            var inv = hero.InventoryManagerComponent;
            inv.Items.Clear();
            inv.Favourited.Clear();
            inv.Items.Add(MakeItem(101, "SW.Item.Axe", "SW.ItemSlot.Equipment.MeleeWeapon"));
            inv.Items.Add(MakeItem(102, "SW.Item.Bow", "SW.ItemSlot.Equipment.RangedWeapon"));
            inv.Favourited.Add(102); // starred/locked item
            inv.Items.Add(MakeItem(103, "SW.Item.Talisman.Wolf", "SW.ItemSlot.Equipment.Talisman.Slot1"));
            inv.Items.Add(MakeItem(104, "SW.Item.Talisman.IronGolem", ""));
            inv.Items.Add(MakeItem(105, "SW.Item.StalwartChest", ""));
            inv.Items.Add(MakeItem(106, "SW.Item.GreatAxe", ""));
            inv.Items.Add(MakeItem(107, "SW.Item.Currency.Emerald", ""));
            inv.Items.Add(MakeItem(108, "SW.Item.Cosmetic.HeroCape", ""));

            var arm = (RiftArmory)CallPrivate(a, "EnsureArmory");
            int removed; string kept;
            bool ok = arm.ResetTestCharacterToPlainSword(a, hero, out removed, out kept);
            Check(ok, "Bug1: ResetTestCharacterToPlainSword returned true");
            Check(removed == 6, "Bug1: removed all 6 non-currency/non-cosmetic gear items (got " + removed + ")");
            Check(kept == "SW.Item.Sword", "Bug1: kept tag is SW.Item.Sword");
            bool hasSword = false, hasCurrency = false, hasCosmetic = false, hasOldGear = false;
            foreach (var it in inv.Items)
            {
                string t = it.ItemData.TypeTag.Value;
                if (t == "SW.Item.Sword") hasSword = true;
                else if (t == "SW.Item.Currency.Emerald") hasCurrency = true;
                else if (t == "SW.Item.Cosmetic.HeroCape") hasCosmetic = true;
                else hasOldGear = true;
            }
            Check(hasSword, "Bug1: plain SW.Item.Sword exists after reset");
            Check(hasCurrency && hasCosmetic, "Bug1: currency and cosmetic preserved");
            Check(!hasOldGear, "Bug1: ZERO old locked/leaked gear remains in bag");

            // Now test EndSession leak-proof deletion even if re-equip fails!
            Check(arm.BeginSession(a, hero, "vanguard"), "Bug1: BeginSession succeeds after clean reset");
            Check(arm.RiftOwnedUids.Count >= 3, "Bug1: RiftOwnedUids populated");
            var leakedIds = new List<ulong>(arm.RiftOwnedUids);
            inv.ForceEquipFail = true;
            arm.EndSession(a, hero);
            inv.ForceEquipFail = false;
            foreach (var rid in leakedIds)
            {
                bool stillInBag = false;
                foreach (var it in inv.Items) if (it.ItemData.SessionUID.UID == rid) stillInBag = true;
                Check(!stillInBag, "Bug1: RiftOwnedUid " + rid + " unconditionally deleted even when re-equip failed!");
            }

            // Also test stale-session RecoverIfNeeded with deleted/non-existent RiftOwnedUids (exact 2026-12-28 19:49:40 crash repro!)
            ModSave.Save("RiftArmoryJournal046", new RiftArmoryRecoverySave
            {
                Active = true,
                Owner = AutoWorld.OwnerKey,
                Mode = "vanguard",
                SavedEmeralds = 100f,
                OriginalSlotTags = new List<string> { "SW.ItemSlot.Equipment.MeleeWeapon" },
                OriginalSlotUids = new List<ulong> { 999999 }, // stale old session UID no longer in bag!
                OriginalSlotItemTags = new List<string> { "SW.Item.Sword" },
                BaselineUids = new List<ulong> { 999999 },
                RiftOwnedUids = new List<ulong> { 888881, 888882 }, // stale old Rift UIDs no longer in bag!
                OwnedTypes = new List<string> { "SW.Item.Axe", "SW.Item.StalwartChest" }
            });
            arm.RecoverIfNeeded(a, hero);
            Check(!arm.Pending(), "CrashRepro: RecoverIfNeeded with stale/deleted UIDs never crashes on null FInventoryEntry* and clears lock!");
        }

        // --- TEST 2: Bug #2 UI Menu Audio Ducking Fix + One-Click Restore ---
        {
            var a = CreateWorld();
            var m1 = GameUI.Open(a, GameLayers.Modal, typeof(RiftLoadoutMenu)) as USpicewoodActivatableWidget;
            var m2 = GameUI.Open(a, GameLayers.Modal, typeof(RiftRewardMenu)) as USpicewoodActivatableWidget;
            var m3 = GameUI.Open(a, GameLayers.Modal, typeof(RiftControlMenu)) as USpicewoodActivatableWidget;
            Check(m1 != null && m2 != null && m3 != null, "Bug2: all 3 menus instantiated");
            Check(string.IsNullOrEmpty(m1.ActivatedAudioTag.Value) && string.IsNullOrEmpty(m1.DeactivatedAudioTag.Value), "Bug2: LoadoutMenu has empty audio tags (no ducking)");
            Check(string.IsNullOrEmpty(m2.ActivatedAudioTag.Value) && string.IsNullOrEmpty(m2.DeactivatedAudioTag.Value), "Bug2: RewardMenu has empty audio tags (no ducking)");
            Check(string.IsNullOrEmpty(m3.ActivatedAudioTag.Value) && string.IsNullOrEmpty(m3.DeactivatedAudioTag.Value), "Bug2: ControlMenu has empty audio tags (no ducking)");
            a.RestoreGameAudioFromControl();
            Check(Sounds.PlayedTags.Contains(Sounds.MenuCloseTag), "Bug2: RestoreGameAudioFromControl plays SystemMenu.Audio.Deactivate");
        }

        // --- TEST 3: Bug #3 Creeper Lethal Explosion Deferred Death (Zero Synchronous Teardown) ---
        {
            var a = CreateWorld();
            double t = 1.0;
            a.OpenLoadoutFromControl();
            while (AutoWorld.OpenedMenus.OfType<RiftLoadoutMenu>().Count() == 0 && t < 15) { t += 0.25; a.TickAt(t); }
            a.ConfirmLoadoutFromUi("preset", "vanguard");
            while (AutoWorld.PendingSpawns.Count == 0 && t < 120) { t += 0.25; a.TickAt(t); }
            AutoWorld.FireAllPendingSpawns();
            t += 0.25; a.TickAt(t);
            SetField(a, "totemCount", 0);

            int destroyBefore = AActor.TotalDestroyActorCalls;
            int teardownBefore = USWGameplayUtil.TotalDeprecatedTeardownCalls;
            a.TriggerPlayerDied();
            Check(Field<bool>(a, "pendingHeroDeath"), "Bug3: OnPlayerDied sets pendingHeroDeath=true");
            Check(AActor.TotalDestroyActorCalls == destroyBefore, "Bug3: ZERO synchronous DestroyActor calls inside OnPlayerDied!");
            Check(USWGameplayUtil.TotalDeprecatedTeardownCalls == teardownBefore, "Bug3: ZERO synchronous DeprecatedActorTeardown inside OnPlayerDied!");
            Check(Field<int>(a, "state") == 3, "Bug3: state stays Observing until stack unwinds (no sync FinishObservation)");

            t += 0.30; a.TickAt(t);
            Check(!Field<bool>(a, "pendingHeroDeath"), "Bug3: pendingHeroDeath cleared on deferred ReceiveTick");
            Check(Field<int>(a, "state") != 3, "Bug3: deferred death transitioned out of Observing safely");
        }

        // --- TEST 4: Bug #4 Gamepad Selection on Reward Menu (Modal + Focus + DPad/Stick/A/B + Boss Drop Detach) ---
        {
            var a = CreateWorld();
            double t = 1.0;
            a.OpenLoadoutFromControl();
            while (AutoWorld.OpenedMenus.OfType<RiftLoadoutMenu>().Count() == 0 && t < 15) { t += 0.25; a.TickAt(t); }
            a.ConfirmLoadoutFromUi("preset", "vanguard");
            CompleteRoomSpawns(a, ref t);
            CallPrivate(a, "CloseActiveMenu");
            CallPrivate(a, "SpawnBossGroundDrop", new FVector { X = 250000, Y = 0, Z = 100 }, 1, false);
            var dropPad = Field<KeyListener>(a, "dropKeyGamepad");
            Check(dropPad != null && dropPad.Alive, "Bug4: Boss drop gamepad key attached before menu");

            GameUI.OpenLayerHistory.Clear();
            UWidgetBlueprintLibrary.GameAndUICalls = 0;
            CallPrivate(a, "OpenRewardMenuUi");

            var rw = Field<UCommonActivatableWidget>(a, "activeMenu") as RiftRewardMenu;
            Check(rw != null, "Bug4: RiftRewardMenu opened");
            Check(GameUI.LastOpenLayer == GameLayers.Modal, "Bug4: RewardMenu opened on GameLayers.Modal (got " + GameUI.LastOpenLayer + ")");
            Check(!dropPad.Alive, "Bug4: dropKeyGamepad detached when RewardMenu opened");
            Check(rw.bSupportsActivationFocus && rw.bAutoRestoreFocus && rw.bShouldUpdateLocalPlayerInput, "Bug4: CommonUI activation focus flags enabled");
            Check(UWidgetBlueprintLibrary.GameAndUICalls > 0, "Bug4: SetInputMode_GameAndUIEx called");

            rw.CallActivated();
            Check(rw.MainNav.FocusedKey == "card:0", "Bug4: initial focus on card:0 (got " + rw.MainNav.FocusedKey + ")");

            t += 0.25; AutoWorld.Now = t;
            rw.OnPreviewKeyDown(new FGeometry(), new FKeyEvent { KeyName = "Gamepad_DPad_Right" });
            Check(rw.MainNav.FocusedKey == "card:1", "Bug4: DPad Right moved focus to card:1 (got " + rw.MainNav.FocusedKey + ")");
            t += 0.25; AutoWorld.Now = t;
            rw.OnPreviewKeyDown(new FGeometry(), new FKeyEvent { KeyName = "Gamepad_LeftStick_Right" });
            Check(rw.MainNav.FocusedKey == "card:2", "Bug4: LeftStick Right moved focus to card:2 (got " + rw.MainNav.FocusedKey + ")");

            t += 0.25; AutoWorld.Now = t;
            rw.OnPreviewKeyDown(new FGeometry(), new FKeyEvent { KeyName = "Gamepad_FaceButton_Bottom" });
            Check(a.IsCardClaimedThisRoom(), "Bug4: A button claimed card 3");
            Check(rw.MainNav.FocusedKey == "door:0", "Bug4: after card claim focus shifted to door:0 (got " + rw.MainNav.FocusedKey + ")");
            Check(rw.RefreshFocusCalls >= 1, "Bug4: RequestRefreshFocus called on in-place card refresh");

            t += 0.25; AutoWorld.Now = t;
            rw.OnPreviewKeyDown(new FGeometry(), new FKeyEvent { KeyName = "Gamepad_FaceButton_Right" });
            Check(rw.ActiveModal == "exit", "Bug4: B opened exit confirm modal");
            t += 0.25; AutoWorld.Now = t;
            rw.OnPreviewKeyDown(new FGeometry(), new FKeyEvent { KeyName = "Gamepad_FaceButton_Right" });
            Check(rw.ActiveModal == "", "Bug4: second B closed modal");
            Check(rw.MainNav.FocusedKey == "door:0", "Bug4: focus returned to door:0 after closing modal");
        }

        // --- TEST 5: Bug #5 Room 8 Return Never Swaps Overworld Gear Inside Rift + Safety Pad Streaming ---
        {
            var a = CreateWorld();
            double t = 1.0;
            AutoWorld.Hero.Location = new FVector { X = 1200, Y = 800, Z = 100 };
            a.OpenLoadoutFromControl();
            while (AutoWorld.OpenedMenus.OfType<RiftLoadoutMenu>().Count() == 0 && t < 15) { t += 0.25; a.TickAt(t); }
            a.ConfirmLoadoutFromUi("preset", "vanguard");
            while (!Field<bool>(a, "heroInRiftMap") && t < 120) { t += 0.25; a.TickAt(t); }
            var arm = Field<RiftArmory>(a, "armory");
            Check(arm != null && arm.SessionActive, "Bug5A: entered Rift with active armory");

            AutoWorld.MissingGround = true;
            CallPrivate(a, "UnloadRiftMapAndReturn");
            AutoWorld.Hero.Location = new FVector { X = 250000, Y = 0, Z = 100 };
            Check(arm.SessionActive, "Bug5A: armory stays active immediately after UnloadRiftMapAndReturn while streaming");
            Check(Field<AStaticMeshActor>(a, "returnSafetyPad") != null, "Bug5A: returnSafetyPad spawned under Overworld anchor");

            for (int poll = 0; poll < 16; poll++)
            {
                AutoWorld.Hero.Location = new FVector { X = 250000, Y = 0, Z = 100 };
                t += 0.50; a.TickAt(t);
            }
            Check(arm.SessionActive, "Bug5A: NEVER swapped Overworld gear when hero remained in Rift after 14 streaming retries!");
            Check(Field<bool>(a, "heroInRiftMap"), "Bug5A: heroInRiftMap remains true so player can retry exit cleanly");

            // 5B: Overworld terrain wakes up on poll #3 -> lands safely, destroys pad, deletes Rift gear & restores Overworld gear!
            var b = CreateWorld();
            t = 1.0;
            AutoWorld.Hero.Location = new FVector { X = 1200, Y = 800, Z = 100 };
            b.OpenLoadoutFromControl();
            while (AutoWorld.OpenedMenus.OfType<RiftLoadoutMenu>().Count() == 0 && t < 15) { t += 0.25; b.TickAt(t); }
            b.ConfirmLoadoutFromUi("preset", "vanguard");
            while (!Field<bool>(b, "heroInRiftMap") && t < 120) { t += 0.25; b.TickAt(t); }
            var armB = Field<RiftArmory>(b, "armory");
            var riftIds = new List<ulong>(armB.RiftOwnedUids);
            AutoWorld.MissingGround = true;
            CallPrivate(b, "UnloadRiftMapAndReturn");
            Check(armB.SessionActive, "Bug5B: poll 1 keeps Rift gear while Overworld terrain unstreamed");
            t += 0.50; b.TickAt(t);
            Check(armB.SessionActive, "Bug5B: poll 2 keeps Rift gear while Overworld terrain unstreamed");
            AutoWorld.MissingGround = false;
            t += 0.50; b.TickAt(t);
            Check(!armB.SessionActive, "Bug5B: poll 3 confirmed Overworld terrain and completed EndSession");
            Check(!Field<bool>(b, "heroInRiftMap"), "Bug5B: heroInRiftMap is false after Overworld arrival");
            Check(Field<AStaticMeshActor>(b, "returnSafetyPad") == null, "Bug5B: temporary safety pad destroyed after real terrain landing");
            foreach (var rid in riftIds)
            {
                bool found = false;
                foreach (var it in AutoWorld.Hero.InventoryManagerComponent.Items) if (it.ItemData.SessionUID.UID == rid) found = true;
                Check(!found, "Bug5B: zero Rift items leaked after confirmed Overworld return (uid " + rid + ")");
            }
        }

        // --- TEST 6: Core Gameplay Parity ---
        {
            var a = CreateWorld();
            var roster = (RiftEnemyRoster)CallPrivate(a, "EnsureEnemyRoster");
            string comp1, comp2, comp4, comp8;
            var r3 = roster.BuildRoomWaveTags(3, false, 1, out comp1);
            var r3b = roster.BuildRoomWaveTags(3, true, 2, out comp2);
            var r4 = roster.BuildRoomWaveTags(4, false, 1, out comp4);
            var r8 = roster.BuildRoomWaveTags(8, false, 1, out comp8);
            Check(!r3.Contains("SW.Mob.Witch") && !r3b.Contains("SW.Mob.Witch"), "Parity: Room 3 contains ZERO Witches");
            Check(r4.Contains("SW.Mob.Witch"), "Parity: Room 4 mid-boss is Witch");
            Check(r8.Contains("SW.Mob.SupremeEvoker"), "Parity: Room 8 final boss is SupremeEvoker");
            var wolf = new ABaseCharacter { Name = "BP_Mob_Friendly_Wolf_C_1", TypeTagStr = "SW.Mob.Wolf" };
            var vex = new ABaseCharacter { Name = "BP_Mob_Vex_C_1", TypeTagStr = "SW.Mob.Vex" };
            Check(RiftFinalBoss.IsFriendlyPetOrCompanion(wolf, AutoWorld.Hero), "Parity: friendly Wolf (SW.Mob.Wolf) is protected on Room 8 cleanup");
            Check(!RiftFinalBoss.IsFriendlyPetOrCompanion(vex, AutoWorld.Hero), "Parity: hostile Vex (SW.Mob.Vex) is NOT treated as friendly pet");
            Check(RiftArmory.ComputeBalancedRewardPower(8, 1, true, 1) > RiftArmory.ComputeBalancedRewardPower(1, 1, false, 0), "Parity: weapon power scaling grows monotonically");
        }

        Console.WriteLine("AUTO_050_SUITE_PASSED (" + Passed + " checks)");
    }
}
'@

$fullCode = $stubs + "`n" + $src + "`n" + $tail
$tmpDir = Join-Path ([System.IO.Path]::GetTempPath()) "Auto050SuiteProj"
New-Item -Path $tmpDir -ItemType Directory -Force | Out-Null
Set-Content -LiteralPath (Join-Path $tmpDir "Program.cs") -Value $fullCode -Encoding UTF8
Set-Content -LiteralPath (Join-Path $tmpDir "Auto050SuiteProj.csproj") -Value @'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>disable</Nullable>
    <ImplicitUsings>disable</ImplicitUsings>
    <NoWarn>CS0108;CS0169;CS0414;CS0219;CS0649</NoWarn>
  </PropertyGroup>
</Project>
'@ -Encoding UTF8

$dotnetRoot = 'C:\Users\juro0\Documents\Codex\2026-12-19\new-chat-2\work\dotnet10'
if (Test-Path (Join-Path $dotnetRoot 'dotnet.exe')) {
    $env:DOTNET_ROOT = $dotnetRoot
    $env:PATH = "$dotnetRoot;$env:PATH"
}
& dotnet run --project (Join-Path $tmpDir "Auto050SuiteProj.csproj") --nologo
if ($LASTEXITCODE -ne 0) { throw "Auto050Suite failed with exit code $LASTEXITCODE" }
