$ErrorActionPreference = 'Stop'
# Red-Capable Repro for Real UE5 CommonUI Async Pop + Same-Frame Push Freeze (diagnosing-bugs Phase 1/2)
# Models real UCommonActivatableWidgetStack behavior:
#   1) PopContentFromLayer is deferred (widget stays visible on screen in the same frame)
#   2) Same-frame PushContentToLayer of the SAME widget class while still active/popping keeps the existing widget on screen
# Asserts the exact user-reported symptom: after picking Card 1 in Room 1, the player MUST see updated state
# and MUST be able to select Door Left to enter Room 2 without freezing!

$auto047Raw = Get-Content -LiteralPath "$PSScriptRoot/Auto047Integration.ps1" -Raw -Encoding UTF8
$srcMarker = '$src = ""'
$idx = $auto047Raw.IndexOf($srcMarker)
$stubBuilder = $auto047Raw.Substring(0, $idx)
$stubBuilder = $stubBuilder -replace '\$PSScriptRoot', $PSScriptRoot
$stubBuilder = $stubBuilder -replace 'public class ALootActor : AActor \{\}', @"
public class ALootActor : AActor {}
public class KeyListener : AActor { public event Action Pressed; public void Stop() { Alive = false; } public void Fire() { if (Pressed != null) Pressed(); } }
public static class Input { public static Dictionary<string, KeyListener> LastByKey = new Dictionary<string, KeyListener>(); public static KeyListener OnKey(UObject ctx, string key) { var kl = new KeyListener { Name = key }; LastByKey[key] = kl; return kl; } }
public enum ESlateVisibility { Visible, Collapsed, Hidden }
public enum ETextJustify { Left, Center, Right }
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
`$stubs = `$stubs -replace 'public class UCommonActivatableWidget : UWidget \{ public bool Closed; public UWidgetTree WidgetTree = new UWidgetTree\(\); \}', 'public class UCommonActivatableWidget : UWidget { public bool Closed; public double ClosedAt = -1; public UWidgetTree WidgetTree = new UWidgetTree(); protected virtual UWidget BP_GetDesiredFocusTarget() { return this; } protected virtual bool BP_OnHandleBackAction() { return false; } public virtual FEventReply OnPreviewKeyDown(FGeometry g, FKeyEvent e) { return UWidgetBlueprintLibrary.Unhandled(); } public virtual FEventReply OnKeyDown(FGeometry g, FKeyEvent e) { return UWidgetBlueprintLibrary.Unhandled(); } public UWidget CallDesiredFocus() { return BP_GetDesiredFocusTarget(); } public bool CallBackAction() { return BP_OnHandleBackAction(); } }'
`$stubs = `$stubs -replace 'public static void SpawnAndEquipItem', 'public static void SpawnAndAddItem(AActor hero, FGameplayTag tag, List<FGameplayTag> extra) { SpawnAndEquipItem(hero, tag, extra); } public static void SpawnAndEquipItem'
`$stubs = `$stubs -replace 'public class UNiagaraComponent
"@

$stubs = $null
Invoke-Expression $stubBuilder
$stubs = $stubs -replace 'public class UWidgetBlueprintLibrary \{[^\r\n]+\}', 'public class UWidgetBlueprintLibrary { public static int GameOnlyCalls; public static int FocusViewportCalls; public static object Create(UObject context, Type cls, object controller) { return Activator.CreateInstance(cls); } public static FEventReply Handled() { return new FEventReply { WasHandled = true }; } public static FEventReply Unhandled() { return new FEventReply { WasHandled = false }; } public static FInputEvent GetInputEventFromKeyEvent(FKeyEvent e) { return new FInputEvent { IsRepeat = e.IsRepeat }; } public static void SetInputMode_GameOnly(APlayerController pc, bool flush) { GameOnlyCalls++; } public static void SetFocusToGameViewport() { FocusViewportCalls++; } }'

# Inject realistic CommonUI async-pop / same-frame-same-class-push stack behavior into GameUI.Open & GameUI.Close!
$stubs = $stubs -replace 'public void Close\(\) \{ GameUI\.Close\(this\); \}', 'public void Close() { GameUI.Close(this); }'
$stubs = $stubs -replace 'public void Close\(\) \{ Closed = true; AutoWorld\.OpenedMenus\.Remove\(this\); \}', 'public void Close() { GameUI.Close(this); }'
$stubs = $stubs -replace 'public static UCommonActivatableWidget Open\(object ctx, string layer, Type menuClass\)[\s\S]*?public static void Close\(UCommonActivatableWidget w\)\r?\n    \{\r?\n        [^\r\n]+\r?\n    \}', @'
    public static int SameFrameReopenCollisions;
    public static UCommonActivatableWidget Open(object ctx, string layer, Type menuClass)
    {
        var sameFrameStale = AutoWorld.OpenedMenus.FirstOrDefault(x => x.GetType() == menuClass && x.Closed && x.ClosedAt == AutoWorld.Now);
        if (sameFrameStale != null)
        {
            SameFrameReopenCollisions++;
            sameFrameStale.Closed = false;
            return sameFrameStale;
        }
        var m = Activator.CreateInstance(menuClass) as ModMenu;
        if (m != null) { m.InitMenu(); AutoWorld.OpenedMenus.Add(m); }
        return m;
    }
    public static void Close(UCommonActivatableWidget w)
    {
        if (w != null)
        {
            w.Closed = true;
            w.ClosedAt = AutoWorld.Now;
        }
    }
    public static void FlushPopped()
    {
        AutoWorld.OpenedMenus.RemoveAll(x => x.Closed && x.ClosedAt < AutoWorld.Now);
    }
'@

$src = ""
foreach ($f in @("RiftArenaBuilder.cs","RiftSharedRoom.cs","RiftCardPool.cs","RiftArmory.cs","RiftBaseline.cs","RiftWaveDirector.cs","RiftLootGuard.cs","RiftEnemyRoster.cs","RiftFinalBoss.cs","RiftAtmosphereGuard.cs","RiftHudFormatter.cs","RiftFeedbackDirector.cs","ModActor.cs","RiftMenus.cs")) {
    $rawFile = Get-Content -LiteralPath "$PSScriptRoot/../probes/RiftBossProbe-0.4.9/$f" -Raw -Encoding UTF8
    $rawFile = $rawFile -replace '(?m)^\s*using\s+[^;]+;\s*$', ''
    $rawFile = $rawFile -replace '(?m)^\s*namespace\s+RiftBossProbe;\s*$', ''
    $rawFile = $rawFile -replace '(?m)^\s*\[ModSetting\.[^\r\n]+\]\s*$', ''
    $src += "`n" + $rawFile
}

$tail = @'
public class ReproModActor : ModActor
{
    public void StartMod() { AutoWorld.ActiveMod = this; ReceiveBeginPlay(); }
    public void TickAt(double t) { AutoWorld.Now = t; GameUI.FlushPopped(); ReceiveTick(0.25f); }
}

public static class ReproRunner
{
    static void Check(bool cond, string msg)
    {
        if (!cond) throw new Exception("REPRO_RED: " + msg);
    }
    static T Field<T>(object obj, string name)
    {
        var t = obj is ReproModActor ? typeof(ModActor) : obj.GetType();
        return (T)t.GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public).GetValue(obj);
    }
    static void SetField(object obj, string name, object val)
    {
        var t = obj is ReproModActor ? typeof(ModActor) : obj.GetType();
        t.GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public).SetValue(obj, val);
    }

    public static void Run()
    {
        AutoWorld.Reset();
        GameUI.SameFrameReopenCollisions = 0;
        var a = new ReproModActor();
        AutoWorld.WorldActors.Add(a);
        a.StartMod();
        double t = 0.0;

        // Open Control Hub -> Select Loadout -> Vanguard -> Clear Room 1
        Input.LastByKey["F8"].Fire();
        var hub = AutoWorld.OpenedMenus.OfType<RiftControlMenu>().First();
        hub.MainNav.GetButton("hub:loadout").OnClicked.Click();
        t += 0.25; a.TickAt(t);
        var loadout = AutoWorld.OpenedMenus.OfType<RiftLoadoutMenu>().First();
        loadout.PadNav.GetButton("preset:vanguard").OnClicked.Click();

        while (AutoWorld.PendingSpawns.Count == 0 && t < 200) { t += 0.25; a.TickAt(t); }
        int waves = Field<int>(a, "wavesInRoom");
        for (int w = 1; w <= waves; w++)
        {
            if (w > 1) while (AutoWorld.PendingSpawns.Count == 0 && t < 200) { t += 0.25; a.TickAt(t); }
            var foes = AutoWorld.FireAllPendingSpawns();
            t += 0.25; a.TickAt(t);
            t += 0.75; a.TickAt(t);
            foreach (var f in foes) f.AbilitySystemComponent.hp = 0f;
            t += 0.25; a.TickAt(t);
        }
        while (AutoWorld.OpenedMenus.OfType<RiftRewardMenu>().Count(m => !m.Closed) == 0 && t < 240) { t += 0.25; a.TickAt(t); }

        var rm = AutoWorld.OpenedMenus.OfType<RiftRewardMenu>().First(m => !m.Closed);
        // Step 1: Pick Card 1 (user's exact action!)
        rm.MainNav.GetButton("card:0").OnClicked.Click();

        // Symptom check #1: ZERO same-frame Pop+Push collision on RiftRewardMenu!
        Check(GameUI.SameFrameReopenCollisions == 0, "PickCard1 caused same-frame CommonUI Pop+Push collision (" + GameUI.SameFrameReopenCollisions + ")");

        // Symptom check #2: The on-screen reward menu MUST reflect claimed state & focus Door 0
        var activeRm = AutoWorld.OpenedMenus.OfType<RiftRewardMenu>().FirstOrDefault(m => !m.Closed);
        Check(activeRm != null, "RewardMenu stayed mounted after PickCard1");
        Check(Field<UTextBlock>(activeRm, "statusLine").Text.Contains("已锁定"), "On-screen RewardMenu status updated to 已锁定 (instead of stale 待选强化卡 0/1)");
        Check(!activeRm.MainNav.IsKeyEnabled("card:0"), "Card buttons disabled after claiming");
        Check(UWidget.Focus == activeRm.MainNav.GetButton("door:0"), "Focus moved to Door Left after claiming");

        // Symptom check #3: Clicking Door Left MUST advance to Room 2 (NOT frozen!)
        t += 0.25; a.TickAt(t);
        activeRm.MainNav.GetButton("door:0").OnClicked.Click();
        Check(Field<int>(a, "roundNo") == 2 && activeRm.Closed, "Clicking Door Left after PickCard1 MUST enter Room 2 without freezing! (roundNo=" + Field<int>(a, "roundNo") + ")");

        // Also verify Reroll, EquipWolf, and Compare never trigger same-frame collision or lock out main buttons
        while (AutoWorld.PendingSpawns.Count == 0 && t < 300) { t += 0.25; a.TickAt(t); }
        int waves2 = Field<int>(a, "wavesInRoom");
        for (int w = 1; w <= waves2; w++)
        {
            if (w > 1) while (AutoWorld.PendingSpawns.Count == 0 && t < 350) { t += 0.25; a.TickAt(t); }
            var foes = AutoWorld.FireAllPendingSpawns();
            t += 0.25; a.TickAt(t);
            t += 0.75; a.TickAt(t);
            foreach (var f in foes) f.AbilitySystemComponent.hp = 0f;
            t += 0.25; a.TickAt(t);
        }
        while (AutoWorld.OpenedMenus.OfType<RiftRewardMenu>().Count(m => !m.Closed) == 0 && t < 400) { t += 0.25; a.TickAt(t); }
        var rm2 = AutoWorld.OpenedMenus.OfType<RiftRewardMenu>().First(m => !m.Closed);
        SetField(a, "shards", 8);
        rm2.RefreshAllInPlace("card:0");
        t += 0.25; a.TickAt(t);

        // Verify Reroll updates cards in place with ZERO same-frame Pop+Push collision
        rm2.MainNav.GetButton("util:reroll").OnClicked.Click();
        Check(GameUI.SameFrameReopenCollisions == 0, "Reroll caused same-frame CommonUI collision");
        Check(UWidget.Focus == rm2.MainNav.GetButton("card:0"), "Reroll keeps focus on Card 1 in-place");

        // Verify EquipWolf updates in place with ZERO same-frame Pop+Push collision
        t += 0.25; a.TickAt(t);
        rm2.MainNav.GetButton("util:wolf").OnClicked.Click();
        Check(GameUI.SameFrameReopenCollisions == 0, "EquipWolf caused same-frame CommonUI collision");

        // Verify Compare NEVER disables main door/exit buttons
        t += 0.25; a.TickAt(t);
        rm2.MainNav.GetButton("util:compare").OnClicked.Click();
        Check(rm2.MainNav.GetButton("door:0").GetIsEnabled(), "Opening Compare panel NEVER disables main door/exit buttons");
        rm2.CallBackAction();
        t += 0.25; a.TickAt(t);
        rm2.MainNav.GetButton("card:1").OnClicked.Click();
        t += 0.25; a.TickAt(t);
        rm2.MainNav.GetButton("door:1").OnClicked.Click();
        Check(Field<int>(a, "roundNo") == 3 && GameUI.SameFrameReopenCollisions == 0, "Room 2 Reroll + EquipWolf + Compare + Card2 + Door Right cleanly enters Room 3 with ZERO collisions!");

        Console.WriteLine("REPRO_049_REWARD_FREEZE_GREEN");
    }
}
'@

$tmpDir = Join-Path $env:TEMP ('rgp049-repro-' + [guid]::NewGuid().ToString('N'))
try {
    New-Item -ItemType Directory -Path (Join-Path $tmpDir 'Logs') -Force | Out-Null
    $env:RGP046_TEST_SAVED = $tmpDir + '\'
    $code = $stubs + "`n" + $src + "`n" + $tail
    Add-Type -TypeDefinition $code -ReferencedAssemblies @("System.Core.dll") -IgnoreWarnings
    [ReproRunner]::Run()
} finally {
    Remove-Item -LiteralPath $tmpDir -Recurse -Force -ErrorAction SilentlyContinue
}
