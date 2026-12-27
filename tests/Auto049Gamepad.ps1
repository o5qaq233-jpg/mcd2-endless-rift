$ErrorActionPreference = 'Stop'
# 0.4.9 Gamepad Full Regression Suite (045 Loadout + 046 Rewards & Compare + 047 Routes & Modal Stack)
# Runs strictly offline against real probes/RiftBossProbe-0.4.9/*.cs sources without starting the game.

$auto046Raw = Get-Content -LiteralPath "$PSScriptRoot/Auto046.ps1" -Raw -Encoding UTF8
$auto047Raw = Get-Content -LiteralPath "$PSScriptRoot/Auto047Integration.ps1" -Raw -Encoding UTF8

# Reuse Auto047Integration's exact stub-building prefix up to "$src = ..."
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
$stubBuilder = $stubBuilder -replace 'public class UWidgetBlueprintLibrary \{[^\r\n]+\}', 'public class UWidgetBlueprintLibrary { public static int GameOnlyCalls; public static int FocusViewportCalls; public static object Create(UObject context, Type cls, object controller) { return Activator.CreateInstance(cls); } public static FEventReply Handled() { return new FEventReply { WasHandled = true }; } public static FEventReply Unhandled() { return new FEventReply { WasHandled = false }; } public static FInputEvent GetInputEventFromKeyEvent(FKeyEvent e) { return new FInputEvent { IsRepeat = e.IsRepeat }; } public static void SetInputMode_GameOnly(APlayerController pc, bool flush) { GameOnlyCalls++; } public static void SetFocusToGameViewport() { FocusViewportCalls++; } }'
$stubBuilder = $stubBuilder -replace '\$stubs = \$stubs -replace ''public class UNiagaraComponent', @"
`$stubs = `$stubs -replace 'public class FKey \{\}', 'public class FKey { public string KeyName = ""; }'
`$stubs = `$stubs -replace 'public static bool Save<T>\(string name, T data\) where T : struct \{ Store\[name\] = data; return true; \}', 'public static bool Save<T>(string name, T data) where T : struct { Store[name] = data; return true; } public static void Delete(string name) { Store.Remove(name); } public static bool Exists(string name) { return Store.ContainsKey(name); }'
`$stubs = `$stubs -replace 'public const string InGameMenu = "SW\.UI\.Layer\.InGameMenu";', 'public const string InGameMenu = "SW.UI.Layer.InGameMenu"; public const string Modal = "SW.UI.Layer.Modal";'
`$stubs = `$stubs -replace 'public void SetUserFocus\(APlayerController pc\)\{if\(IsFocusable\) Focus=this;\}', 'public bool IsEnabledVal = true; public ESlateVisibility Vis = ESlateVisibility.Visible; public void SetIsEnabled(bool v) { IsEnabledVal = v; } public bool GetIsEnabled() { return IsEnabledVal; } public void SetVisibility(ESlateVisibility v) { Vis = v; } public ESlateVisibility GetVisibility() { return Vis; } public void SetUserFocus(APlayerController pc){if(IsFocusable && IsEnabledVal) Focus=this;}'
`$stubs = `$stubs -replace 'public void SetText\(string text\) \{ Text = text; \}', 'public bool AutoWrap; public float WrapTextAt; public float LineHeightPercentage = 1f; public void SetText(string text) { Text = text; } public void SetAutoWrapText(bool v) { AutoWrap = v; } public void SetJustification(ETextJustify j) {}'
`$stubs = `$stubs -replace 'public void SetBackgroundColor\(FLinearColor c\) \{\}', 'public FLinearColor BgColor = new FLinearColor(); public void SetBackgroundColor(FLinearColor c) { BgColor = c; } public void SetClickMethod(EButtonClickMethod m) {} public void SetPressMethod(EButtonPressMethod m) {}'
`$stubs = `$stubs -replace 'public class UCommonActivatableWidget : UWidget \{ public bool Closed; public UWidgetTree WidgetTree = new UWidgetTree\(\); \}', 'public class UCommonActivatableWidget : UWidget { public bool Closed; public UWidgetTree WidgetTree = new UWidgetTree(); protected virtual UWidget BP_GetDesiredFocusTarget() { return this; } protected virtual bool BP_OnHandleBackAction() { return false; } public virtual FEventReply OnPreviewKeyDown(FGeometry g, FKeyEvent e) { return UWidgetBlueprintLibrary.Unhandled(); } public virtual FEventReply OnKeyDown(FGeometry g, FKeyEvent e) { return UWidgetBlueprintLibrary.Unhandled(); } public UWidget CallDesiredFocus() { return BP_GetDesiredFocusTarget(); } public bool CallBackAction() { return BP_OnHandleBackAction(); } }'
`$stubs = `$stubs -replace 'public static void SpawnAndEquipItem', 'public static void SpawnAndAddItem(AActor hero, FGameplayTag tag, List<FGameplayTag> extra) { SpawnAndEquipItem(hero, tag, extra); } public static void SpawnAndEquipItem'
`$stubs = `$stubs -replace 'public class UNiagaraComponent
"@

$stubs = $null
Invoke-Expression $stubBuilder
$stubs = $stubs -replace 'public class UWidgetBlueprintLibrary \{[^\r\n]+\}', 'public class UWidgetBlueprintLibrary { public static int GameOnlyCalls; public static int FocusViewportCalls; public static object Create(UObject context, Type cls, object controller) { return Activator.CreateInstance(cls); } public static FEventReply Handled() { return new FEventReply { WasHandled = true }; } public static FEventReply Unhandled() { return new FEventReply { WasHandled = false }; } public static FInputEvent GetInputEventFromKeyEvent(FKeyEvent e) { return new FInputEvent { IsRepeat = e.IsRepeat }; } public static void SetInputMode_GameOnly(APlayerController pc, bool flush) { GameOnlyCalls++; } public static void SetFocusToGameViewport() { FocusViewportCalls++; } }'

$src = ""
foreach ($f in @("RiftArenaBuilder.cs","RiftSharedRoom.cs","RiftCardPool.cs","RiftArmory.cs","RiftBaseline.cs","RiftWaveDirector.cs","RiftLootGuard.cs","RiftEnemyRoster.cs","RiftFinalBoss.cs","RiftAtmosphereGuard.cs","RiftHudFormatter.cs","RiftFeedbackDirector.cs","ModActor.cs","RiftMenus.cs")) {
    $rawFile = Get-Content -LiteralPath "$PSScriptRoot/../probes/RiftBossProbe-0.4.9/$f" -Raw -Encoding UTF8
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
}

public static class GamepadTests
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

    static UButton Step(UWidget from, EUINavigation dir, APlayerController pc)
    {
        if (from == null) return null;
        UWidget next;
        if (!from.Nav.TryGetValue(dir, out next) || next == null) return null;
        next.SetUserFocus(pc);
        return next as UButton;
    }

    static TestModActor CreateWorld()
    {
        AutoWorld.Reset();
        Input.Listeners.Clear();
        Input.LastByKey.Clear();
        UWidgetBlueprintLibrary.GameOnlyCalls = 0;
        UWidgetBlueprintLibrary.FocusViewportCalls = 0;
        UWidget.Focus = null;
        var a = new TestModActor();
        AutoWorld.WorldActors.Add(a);
        a.StartMod();
        return a;
    }

    static void CompleteOneRoom(TestModActor a, ref double t)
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
        while (AutoWorld.OpenedMenus.OfType<RiftRewardMenu>().Count() == 0 && t < 320)
        {
            t += 0.25;
            a.TickAt(t);
        }
    }

    public static void Run()
    {
        // =========================================================================
        // 045: Loadout Gamepad Navigation, Cancel Back-Action, Repeat Guard, Restore
        // =========================================================================
        {
            var a = CreateWorld();
            var pc = AutoWorld.PlayerControllerStub;
            double t = 1.0;
            a.OnButtonPressed("EnterRift");
            while (AutoWorld.OpenedMenus.OfType<RiftLoadoutMenu>().Count() == 0 && t < 15) { t += 0.25; a.TickAt(t); }
            var menu = AutoWorld.OpenedMenus.OfType<RiftLoadoutMenu>().First();

            Check(menu.HorizontalRowCardCount == 5, "045 loadout keeps 5 horizontal preset cards");
            var desired = menu.CallDesiredFocus() as UButton;
            Check(desired != null && desired.Label.Contains("破阵者"), "045 BP_GetDesiredFocusTarget returns default preset 0");
            menu.EnsureFocus(pc);
            Check(UWidget.Focus == desired, "045 EnsureFocus puts initial focus on Vanguard");

            // Traverse all 5 presets right -> wraps back to Vanguard
            var cur = desired;
            var visited = new List<string> { cur.Label };
            for (int i = 0; i < 5; i++)
            {
                cur = Step(cur, EUINavigation.Right, pc);
                visited.Add(cur.Label);
            }
            Check(visited[1].Contains("巡林客") && visited[2].Contains("引雷师") && visited[3].Contains("守望者") && visited[4].Contains("复制并进入") && visited[5].Contains("破阵者"),
                "045 right navigation reaches all 5 presets and wraps cleanly");

            // Move to Storm (index 2), press Down to Cancel, press Up returns to Storm (remembered!)
            cur = Step(Step(desired, EUINavigation.Right, pc), EUINavigation.Right, pc);
            menu.EnsureFocus(pc);
            Check(cur.Label.Contains("引雷师"), "045 moved to Storm");
            var cancelBtn = Step(cur, EUINavigation.Down, pc);
            Check(cancelBtn != null && cancelBtn.Label.Contains("暂不进入"), "045 Down reaches Cancel button");
            var backToTop = Step(cancelBtn, EUINavigation.Up, pc);
            Check(backToTop != null && backToTop.Label.Contains("引雷师"), "045 Up from Cancel returns to remembered Storm card");

            // Mouse hover switch + focus loss recovery
            var rangerBtn = menu.PadNav.GetButton("preset:ranger");
            rangerBtn.OnHovered.Click();
            Check(menu.PadNav.FocusedKey == "preset:ranger", "045 mouse hover syncs remembered focus to Ranger");
            UWidget.Focus = null;
            menu.EnsureFocus(pc);
            Check(UWidget.Focus == rangerBtn, "045 focus loss recovers to mouse-hovered Ranger");

            // Repeat key press is ignored (handled, does NOT cancel)
            var repReply = menu.OnKeyDown(new FGeometry(), new FKeyEvent { KeyName = "Gamepad_FaceButton_Right", IsRepeat = true });
            Check(repReply.WasHandled && !menu.Closed && menu.DuplicateBlockedCount >= 1, "045 repeat B key press is absorbed without closing");

            // Gamepad B back action cleanly cancels & restores gameplay control (never stuck in LoadoutWait!)
            int restoreBefore = UWidgetBlueprintLibrary.GameOnlyCalls;
            bool backOk = menu.CallBackAction();
            Check(backOk && menu.Closed && Field<int>(a, "state") == 7, "045 gamepad B cancels loadout into Halted (not stuck in LoadoutWait)");
            Check(UWidgetBlueprintLibrary.GameOnlyCalls > restoreBefore && UWidgetBlueprintLibrary.FocusViewportCalls > 0, "045 cancel restores GameOnly input and viewport focus");

            // Reopen and verify double-confirm guard + restore control on confirm
            t += 1.0;
            a.OnButtonPressed("EnterRift");
            while (AutoWorld.OpenedMenus.OfType<RiftLoadoutMenu>().Count() == 0 && t < 20) { t += 0.25; a.TickAt(t); }
            var menu2 = AutoWorld.OpenedMenus.OfType<RiftLoadoutMenu>().First();
            int restoreBeforeConfirm = UWidgetBlueprintLibrary.GameOnlyCalls;
            var vanBtn = menu2.PadNav.GetButton("preset:vanguard");
            vanBtn.OnClicked.Click();
            vanBtn.OnClicked.Click(); // duplicate confirm attempt
            Check(menu2.DuplicateBlockedCount >= 1 && UWidgetBlueprintLibrary.GameOnlyCalls > restoreBeforeConfirm, "045 double-confirm blocked and gameplay control restored");
        }

        // =========================================================================
        // 046 + 047: Rewards Grid, Disabled Skip, Reroll, Compare Modal, Dynamic Doors,
        //            Back Anti-Bleed, Pure Gamepad 2-Room Consecutive Choices & Control Restore
        // =========================================================================
        {
            var a = CreateWorld();
            var pc = AutoWorld.PlayerControllerStub;
            double t = 1.0;
            a.OnButtonPressed("EnterRift");
            while (AutoWorld.OpenedMenus.OfType<RiftLoadoutMenu>().Count() == 0 && t < 15) { t += 0.25; a.TickAt(t); }
            AutoWorld.OpenedMenus.OfType<RiftLoadoutMenu>().First().PadNav.GetButton("preset:vanguard").OnClicked.Click();

            // Clear Room 1 -> RewardMenu opens (shards = 1, HP full)
            CompleteOneRoom(a, ref t);
            var rm1 = AutoWorld.OpenedMenus.OfType<RiftRewardMenu>().FirstOrDefault();
            Check(rm1 != null && rm1.HorizontalRowCardCount == 3, "046 R1 RewardMenu opened with 3 cards");
            Check(RiftRewardMenu.RewardCardHeight > RiftRewardMenu.RewardCardWidth, "Reward cards are tall vertical portrait cards (" + RiftRewardMenu.RewardCardWidth + "x" + RiftRewardMenu.RewardCardHeight + ")");
            Check(RiftLoadoutMenu.CardHeight > RiftLoadoutMenu.CardWidth, "Loadout cards are vertical portrait cards (" + RiftLoadoutMenu.CardWidth + "x" + RiftLoadoutMenu.CardHeight + ")");
            Check(UWidget.Focus == rm1.MainNav.GetButton("card:0"), "046 R1 default focus starts on Card 1");

            // Verify disabled items when shards=1 and full HP: reroll(3), bandage(full HP), improve(3), wolf(2), golem(2) are DISABLED & unfocusable
            var bReroll = rm1.MainNav.GetButton("util:reroll");
            var bBandage = rm1.MainNav.GetButton("util:bandage");
            var bImprove = rm1.MainNav.GetButton("util:improve");
            var bWolf = rm1.MainNav.GetButton("util:wolf");
            var bGolem = rm1.MainNav.GetButton("util:golem");
            var bSkip = rm1.MainNav.GetButton("util:skip");
            var bCompare = rm1.MainNav.GetButton("util:compare");
            Check(!bReroll.GetIsEnabled() && !bReroll.IsFocusable && !bBandage.GetIsEnabled() && !bImprove.GetIsEnabled() && !bWolf.GetIsEnabled() && !bGolem.GetIsEnabled(),
                "046 unaffordable/full-HP utility buttons are disabled and unfocusable");
            Check(bSkip.GetIsEnabled() && bCompare.GetIsEnabled(), "046 Skip and Equipment Compare remain enabled");

            // Clicking a disabled button is blocked safely
            int shardsBeforeDisabled = Field<int>(a, "shards");
            bReroll.OnClicked.Click();
            bImprove.OnClicked.Click();
            Check(Field<int>(a, "shards") == shardsBeforeDisabled && rm1.DisabledBlockedCount >= 2, "046 disabled buttons cannot be triggered");

            // Navigate Down from Card 1 -> lands on enabled util row (Skip or Compare), never on a disabled button!
            var downFromCard = Step(rm1.MainNav.GetButton("card:0"), EUINavigation.Down, pc);
            Check(downFromCard != null && downFromCard.GetIsEnabled() && (downFromCard == bSkip || downFromCard == bCompare),
                "046 Down from cards skips all disabled buttons");
            var rightOnUtil = Step(downFromCard, EUINavigation.Right, pc);
            Check(rightOnUtil != null && rightOnUtil != downFromCard && rightOnUtil.GetIsEnabled(), "046 Left/Right on util row only visits enabled items");
            var doorFromUtil = Step(rightOnUtil, EUINavigation.Down, pc);
            Check(doorFromUtil != null && doorFromUtil.Label.Contains("踏入"), "046 Down from util reaches Doors row");
            var exitFromDoor = Step(doorFromUtil, EUINavigation.Down, pc);
            Check(exitFromDoor != null && exitFromDoor.Label.Contains("结束本次远征"), "046 Down from Doors reaches Exit button");

            // 046 + 047: Open Equipment Compare modal from util:compare, browse Card 1/2/3, close with B -> returns focus to util:compare & blocks bleed
            bCompare.SetUserFocus(pc);
            rm1.EnsureFocus(pc);
            bCompare.OnClicked.Click();
            Check(rm1.ActiveModal == "compare", "046/047 Equipment Compare modal opened");
            Check(bCompare.GetIsEnabled() && rm1.MainNav.GetButton("door:0").GetIsEnabled(), "047 main doors/buttons stay enabled while inline Compare panel is open (anti-deadlock)");
            Check(UWidget.Focus == rm1.ModalNav.GetButton("modal:cancel"), "047 Compare modal defaults focus to Cancel/Return");
            // Step through modal compare buttons
            var mCmp1 = Step(rm1.ModalNav.GetButton("modal:cancel"), EUINavigation.Right, pc);
            Check(mCmp1 != null && mCmp1.GetIsEnabled(), "046 Compare modal buttons reachable by gamepad");
            mCmp1.OnClicked.Click();
            // Repeat B ignored inside modal
            var repInModal = rm1.OnKeyDown(new FGeometry(), new FKeyEvent { KeyName = "Gamepad_FaceButton_Right", IsRepeat = true });
            Check(repInModal.WasHandled && rm1.ActiveModal == "compare", "047 repeat B ignored in modal");
            // Press B to close modal
            rm1.CallBackAction();
            Check(rm1.ActiveModal == "" && UWidget.Focus == bCompare && bCompare.IsFocusable, "047 B closes Compare modal and restores focus to util:compare");
            // Same-frame click bleed immediately after back must be absorbed (does NOT re-open modal!)
            bCompare.OnClicked.Click();
            Check(rm1.ActiveModal == "" && rm1.DuplicateBlockedCount >= 1, "047 back anti-bleed prevents triggering underlying button on same frame");

            // Advance time past anti-bleed window (0.25s) and test Main-layer B -> Exit Confirm Modal (default Cancel) -> B returns to previous Card 2
            t += 0.25; a.TickAt(t);
            var c2Btn = rm1.MainNav.GetButton("card:1");
            c2Btn.SetUserFocus(pc);
            rm1.EnsureFocus(pc);
            rm1.CallBackAction();
            Check(rm1.ActiveModal == "exit" && UWidget.Focus == rm1.ModalNav.GetButton("modal:cancel"), "047 main B opens Exit Confirm modal with safe default focus on Cancel");
            Check(!rm1.Closed, "047 main B does not strand RewardWait by closing menu silently");
            rm1.CallBackAction();
            Check(rm1.ActiveModal == "" && UWidget.Focus == c2Btn, "047 second B closes Exit Confirm and returns focus to Card 2");

            // Test rapid modal open/close x3 + mouse/gamepad mix
            for (int cycle = 0; cycle < 3; cycle++)
            {
                t += 0.25; a.TickAt(t);
                bCompare.OnHovered.Click();
                bCompare.OnClicked.Click();
                Check(rm1.ActiveModal == "compare", "047 rapid toggle open #" + cycle);
                rm1.OnKeyDown(new FGeometry(), new FKeyEvent { KeyName = "Escape", IsRepeat = false });
                Check(rm1.ActiveModal == "" && UWidget.Focus == bCompare, "047 rapid toggle close #" + cycle + " restores focus");
            }

            // Test Reroll (give 4 shards + damage hero to test bandage & in-place refresh)
            t += 0.25; a.TickAt(t);
            SetField(a, "shards", 4);
            SetField(a, "lastHeroHealth", 60f);
            SetField(a, "sessionInitialHp", 100f);
            // Refresh reward menu in-place to reflect updated shards/HP
            rm1.RefreshAllInPlace("util:reroll");
            var rm1b = AutoWorld.OpenedMenus.OfType<RiftRewardMenu>().First();
            Check(rm1b == rm1 && rm1b.MainNav.IsKeyEnabled("util:reroll") && rm1b.MainNav.IsKeyEnabled("util:bandage"), "046 reroll and bandage enabled when shards=4 and injured");

            // In-place bandage spends 1 shard (4 -> 3), stays enabled until shards=0 or full HP
            var bBand2 = rm1b.MainNav.GetButton("util:bandage");
            bBand2.SetUserFocus(pc);
            bBand2.OnClicked.Click();
            Check(Field<int>(a, "shards") == 3, "046 bandage spent 1 shard");

            // Reroll spends 3 shards (3 -> 0), refreshes IN PLACE without closing/reopening, focus returns to Card 1, reroll becomes disabled!
            t += 0.25; a.TickAt(t);
            var bReroll2 = rm1b.MainNav.GetButton("util:reroll");
            string beforeC1 = a.GetCardLabel(1);
            bReroll2.OnClicked.Click();
            var rm1AfterReroll = AutoWorld.OpenedMenus.OfType<RiftRewardMenu>().First();
            Check(Field<int>(a, "shards") == 0 && rm1AfterReroll == rm1b, "046 reroll spent 3 shards and refreshed in-place without CommonUI Pop+Push");
            Check(UWidget.Focus == rm1AfterReroll.MainNav.GetButton("card:0"), "046 after reroll focus lands cleanly on Card 1");
            Check(!rm1AfterReroll.MainNav.IsKeyEnabled("util:reroll") && !rm1AfterReroll.MainNav.IsKeyEnabled("util:bandage"),
                "046 after reroll exhausted shards, reroll & bandage are disabled and skipped");

            // Simulate boss drop pickup listener active during RewardWait -> pressing gamepad A MUST NOT pick up ground drop while menu is open!
            SetField(a, "pendingBossDropActive", true);
            SetField(a, "pendingBossDropLoc", new FVector { X = AutoWorld.Hero.Location.X, Y = AutoWorld.Hero.Location.Y, Z = AutoWorld.Hero.Location.Z });
            SetField(a, "pendingBossDropTag", "SW.Item.GreatAxe");
            CallPrivate(a, "OnTryPickupBossDrop");
            Check(Field<bool>(a, "pendingBossDropActive") == true, "045/046 menu open blocks boss ground drop pickup (no combat/world bleed)");
            SetField(a, "pendingBossDropActive", false);

            // Pick Card 1 + try duplicate pick on same instance -> only 1 card picked, focus moves to Door 0
            int pickedBefore = Field<int>(a, "cardsPickedTotal");
            var card1Btn = rm1AfterReroll.MainNav.GetButton("card:0");
            card1Btn.OnClicked.Click();
            card1Btn.OnClicked.Click();
            Check(Field<int>(a, "cardsPickedTotal") == pickedBefore + 1 && rm1AfterReroll.DuplicateBlockedCount >= 1, "046 long-press/double-click never claims twice");
            var rm1Locked = AutoWorld.OpenedMenus.OfType<RiftRewardMenu>().First();
            Check(UWidget.Focus == rm1Locked.MainNav.GetButton("door:0"), "046 after claiming card, focus moves reasonably to Door 0");

            // Pure gamepad choice #1: Door Left -> enters Room 2 and restores gameplay control
            int restoreBeforeR2 = UWidgetBlueprintLibrary.GameOnlyCalls;
            var doorLeftR1 = rm1Locked.MainNav.GetButton("door:0");
            var doorRightR1 = Step(doorLeftR1, EUINavigation.Right, pc);
            Check(doorRightR1 == rm1Locked.MainNav.GetButton("door:1"), "047 R1 has 2 doors and Right moves Left->Right");
            doorLeftR1.OnClicked.Click();
            Check(UWidgetBlueprintLibrary.GameOnlyCalls > restoreBeforeR2, "046 choice #1 restores gameplay control after entering Room 2");

            // Clear Room 2 -> Pure gamepad choice #2 (Card 2 + Door Right -> enters Room 3)
            CompleteOneRoom(a, ref t);
            var rm2 = AutoWorld.OpenedMenus.OfType<RiftRewardMenu>().First();
            Check(UWidget.Focus == rm2.MainNav.GetButton("card:0"), "046 R2 opens with focus on Card 1");
            var rm2Card2 = Step(rm2.MainNav.GetButton("card:0"), EUINavigation.Right, pc);
            rm2Card2.OnClicked.Click();
            var rm2Locked = AutoWorld.OpenedMenus.OfType<RiftRewardMenu>().First();
            Check(UWidget.Focus == rm2Locked.MainNav.GetButton("door:0"), "046 R2 after card pick focuses Door 0");
            int restoreBeforeR3 = UWidgetBlueprintLibrary.GameOnlyCalls;
            var rm2DoorRight = Step(rm2Locked.MainNav.GetButton("door:0"), EUINavigation.Right, pc);
            rm2DoorRight.OnClicked.Click();
            Check(UWidgetBlueprintLibrary.GameOnlyCalls > restoreBeforeR3 && Field<int>(a, "roundNo") == 3, "046 consecutive pure gamepad choice #2 enters Room 3 and restores control");

            // Clear Room 3 -> Next is Room 4 Boss (SINGLE DOOR!) -> verify 047 dynamic route count change (2 -> 1 door)
            // Pre-seed pending focus to "door:1" to prove out-of-range door focus clamps safely to "door:0"!
            CompleteOneRoom(a, ref t);
            var rm3 = AutoWorld.OpenedMenus.OfType<RiftRewardMenu>().First();
            rm3.RefreshAllInPlace("door:1");
            Check(a.VisibleDoorCount() == 1 && rm3.MainNav.GetButton("door:1") == null, "047 R3->R4 Boss has single door only");
            Check(UWidget.Focus == rm3.MainNav.GetButton("door:0"), "047 stale door:1 focus clamps safely to legal door:0 when route count shrinks");
            var singleDoor = rm3.MainNav.GetButton("door:0");
            Check(Step(singleDoor, EUINavigation.Left, pc) == singleDoor && Step(singleDoor, EUINavigation.Right, pc) == singleDoor,
                "047 single door Left/Right stays cleanly on legal door:0");

            // Confirm real Exit via Exit Confirm modal (Exit -> modal:cancel -> Right -> modal:confirm -> ExitRift + control restored)
            var exitBtn = rm3.MainNav.GetButton("exit");
            exitBtn.OnClicked.Click();
            Check(rm3.ActiveModal == "exit" && UWidget.Focus == rm3.ModalNav.GetButton("modal:cancel"), "047 Exit button opens confirmation modal focused on Cancel");
            var confirmExitBtn = Step(rm3.ModalNav.GetButton("modal:cancel"), EUINavigation.Right, pc);
            Check(confirmExitBtn == rm3.ModalNav.GetButton("modal:confirm"), "047 Right moves from Cancel to Confirm Exit");
            int restoreBeforeExit = UWidgetBlueprintLibrary.GameOnlyCalls;
            confirmExitBtn.OnClicked.Click();
            Check(rm3.Closed && UWidgetBlueprintLibrary.GameOnlyCalls > restoreBeforeExit, "047 confirming exit closes menu, exits Rift, and restores gameplay control");
        }

        // =========================================================================
        // Standalone External Control Hub UI (F8 / Gamepad L3 / View) & Baseline Diagnostics
        // =========================================================================
        {
            var a = CreateWorld();
            var pc = AutoWorld.PlayerControllerStub;
            double t = 1.0;

            Check(Input.LastByKey.ContainsKey("F8") && Input.LastByKey.ContainsKey("Gamepad_LeftThumbstick") && Input.LastByKey.ContainsKey("Gamepad_Special_Left"),
                "Hub registers F8, Gamepad_LeftThumbstick (L3), and Gamepad_Special_Left (View) hotkeys");

            // Open standalone Control Hub via Gamepad L3 (no Settings menu!)
            Input.LastByKey["Gamepad_LeftThumbstick"].Fire();
            var hub = AutoWorld.OpenedMenus.OfType<RiftControlMenu>().FirstOrDefault();
            Check(hub != null, "Hub opens directly via Gamepad L3 without Settings menu");
            Check(UWidget.Focus == hub.MainNav.GetButton("hub:loadout"), "Hub defaults focus to Select Loadout button");

            // Overworld disables in-rift buttons (reward, exit, stop) and skips them
            Check(!hub.MainNav.IsKeyEnabled("hub:reward") && !hub.MainNav.IsKeyEnabled("hub:exit") && !hub.MainNav.IsKeyEnabled("hub:stop"),
                "Hub disables in-rift-only buttons while in Overworld");

            // Toggle Endless / HUD Debug / Mute in-place without closing hub
            hub.MainNav.GetButton("hub:endless").OnClicked.Click();
            Check(a.IsEndlessModeEnabled(), "Hub toggles Endless mode in-place");
            t += 0.25; a.TickAt(t);
            hub.MainNav.GetButton("hub:hud").OnClicked.Click();
            Check(a.IsHudDebugEnabled(), "Hub toggles HUD debug in-place");
            t += 0.25; a.TickAt(t);
            hub.MainNav.GetButton("hub:mute").OnClicked.Click();
            Check(a.IsFeedbackMuted(), "Hub toggles Feedback mute in-place");

            // Verify OnPreviewKeyDown top-down Esc/B/F8 close works even when a child button holds focus!
            t += 0.25; a.TickAt(t);
            var closeBtn = hub.MainNav.GetButton("hub:close");
            Check(closeBtn.GetIsEnabled() && closeBtn.IsFocusable, "Hub Close button is always enabled and focusable");
            int restoreBeforeClose = UWidgetBlueprintLibrary.GameOnlyCalls;
            var escReply = hub.OnPreviewKeyDown(new FGeometry(), new FKeyEvent { KeyName = "Escape", IsRepeat = false });
            Check(escReply.WasHandled && hub.Closed && UWidgetBlueprintLibrary.GameOnlyCalls > restoreBeforeClose, "Hub OnPreviewKeyDown Esc closes panel unconditionally and restores gameplay control");

            // Reopen via F8 and launch Loadout UI directly from Hub (1-tick deferred to avoid Modal Pop+Push race)
            Input.LastByKey["F8"].Fire();
            var hub2 = AutoWorld.OpenedMenus.OfType<RiftControlMenu>().FirstOrDefault();
            Check(hub2 != null, "Hub opens directly via F8");
            hub2.MainNav.GetButton("hub:loadout").OnClicked.Click();
            t += 0.25; a.TickAt(t);
            var loadoutFromHub = AutoWorld.OpenedMenus.OfType<RiftLoadoutMenu>().FirstOrDefault();
            Check(loadoutFromHub != null, "Hub launches RiftLoadoutMenu directly");
            loadoutFromHub.CallBackAction();

            // Verify stale recovery lock (after restart SessionUID reassign) is AUTOMATICALLY cleared silently on BeginSession
            // with ZERO ugly reset buttons in the Control Hub UI!
            ModSave.Save(RiftArmory.RecoverySlotName, new RiftArmoryRecoverySave { Active = true, Owner = a.ActiveOwner() });
            t += 0.25; a.TickAt(t);
            Input.LastByKey["F8"].Fire();
            var hubClean = AutoWorld.OpenedMenus.OfType<RiftControlMenu>().FirstOrDefault();
            Check(hubClean != null && hubClean.MainNav.GetButton("hub:resetrec") == null && hubClean.MainNav.IsKeyEnabled("hub:loadout"),
                "Hub has NO ugly reset-lock button and keeps Enter Loadout directly enabled");
            hubClean.MainNav.GetButton("hub:close").OnClicked.Click();
            Check(hubClean.Closed, "Always-enabled Close button closes Hub cleanly");

            var armAuto = new RiftArmory();
            bool autoEntered = armAuto.BeginSession(a, AutoWorld.Hero, "vanguard");
            Check(autoEntered && armAuto.SessionActive, "BeginSession automatically clears stale cross-restart lock and enters Rift seamlessly");
            Check(armAuto.EndSession(a, AutoWorld.Hero) && !armAuto.Pending(), "EndSession cleanly clears recovery lock with zero residue");
        }

        Console.WriteLine("AUTO_049_GAMEPAD_OK (" + Passed + " checks passed)");
    }
}
'@

$tmpDir = Join-Path $env:TEMP ('rgp049-pad-' + [guid]::NewGuid().ToString('N'))
try {
    New-Item -ItemType Directory -Path (Join-Path $tmpDir 'Logs') -Force | Out-Null
    $env:RGP046_TEST_SAVED = $tmpDir + '\'
    $code = $stubs + "`n" + $src + "`n" + $tail
    Add-Type -TypeDefinition $code -ReferencedAssemblies @("System.Core.dll") -IgnoreWarnings
    [GamepadTests]::Run()
} finally {
    Remove-Item -LiteralPath $tmpDir -Recurse -Force -ErrorAction SilentlyContinue
}
