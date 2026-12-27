using NeoRune;
using System.Collections.Generic;
using UE.CoreUObject;
using UE.Engine;
using UE.GameplayTags;
using UE.Slate;
using UE.SlateCore;
using UE.SpicewoodUI;
using UE.UMG;

namespace RiftBossProbe;

/// <summary>
/// 0.5.0 Unified 2D Grid Gamepad Focus Navigator (with explicit Move(dRow, dCol) fallback so D-Pad/LeftStick NEVER drops out).
/// Obeys NeoRune UObject rules: no field initializers, lazy init, no Action parameters, no empty FName.
/// </summary>
public class RiftPadNav : UObject
{
    List<string> keys;
    List<UButton> buttons;
    List<int> rows;
    List<int> cols;
    List<bool> enabledFlags;
    List<FLinearColor> normalColors;
    string focusedKey;
    string lastRowZeroKey;
    bool layerInteractive;
    int focusRecoverCount;
    int navBuildCount;

    public void EnsureInit()
    {
        if (keys == null) keys = new List<string>();
        if (buttons == null) buttons = new List<UButton>();
        if (rows == null) rows = new List<int>();
        if (cols == null) cols = new List<int>();
        if (enabledFlags == null) enabledFlags = new List<bool>();
        if (normalColors == null) normalColors = new List<FLinearColor>();
        if (focusedKey == null) focusedKey = "";
        if (lastRowZeroKey == null) lastRowZeroKey = "";
    }

    public void Reset()
    {
        EnsureInit();
        keys.Clear(); buttons.Clear(); rows.Clear(); cols.Clear(); enabledFlags.Clear(); normalColors.Clear();
        focusedKey = ""; lastRowZeroKey = ""; layerInteractive = true;
    }

    public int FocusRecoverCount { get { return focusRecoverCount; } }
    public int NavBuildCount { get { return navBuildCount; } }
    public string FocusedKey { get { EnsureInit(); return focusedKey; } }
    public int Count { get { EnsureInit(); return keys.Count; } }
    public int EnabledCount { get { EnsureInit(); int c = 0; for (int i = 0; i < enabledFlags.Count; i++) if (enabledFlags[i]) c++; return c; } }

    int IndexOfKey(string key) { if (string.IsNullOrEmpty(key)) return -1; for (int i = 0; i < keys.Count; i++) if (keys[i] == key) return i; return -1; }
    public bool IsKeyEnabled(string key) { EnsureInit(); int i = IndexOfKey(key); return i >= 0 && enabledFlags[i]; }
    public UButton GetButton(string key) { EnsureInit(); int i = IndexOfKey(key); return i >= 0 ? buttons[i] : null; }

    public void Add(string key, UButton btn, int row, int col, bool enabled, FLinearColor colNorm)
    {
        EnsureInit();
        if (btn == null || string.IsNullOrEmpty(key)) return;
        keys.Add(key); buttons.Add(btn); rows.Add(row); cols.Add(col); enabledFlags.Add(enabled); normalColors.Add(colNorm);
        ApplyState(keys.Count - 1);
    }

    public void SetEnabled(string key, bool enabled)
    {
        EnsureInit();
        int idx = IndexOfKey(key);
        if (idx < 0) return;
        enabledFlags[idx] = enabled;
        ApplyState(idx);
    }

    public void SetNormalColor(string key, FLinearColor col)
    {
        EnsureInit();
        int idx = IndexOfKey(key);
        if (idx >= 0) { normalColors[idx] = col; RefreshHighlights(); }
    }

    public void SetLayerInteractive(bool interactive)
    {
        EnsureInit();
        layerInteractive = interactive;
        for (int i = 0; i < buttons.Count; i++) ApplyState(i);
        if (interactive) BuildGridNavigation(false);
    }

    void ApplyState(int i)
    {
        if (i < 0 || i >= buttons.Count || buttons[i] == null) return;
        bool active = layerInteractive && enabledFlags[i];
        buttons[i].SetIsEnabled(active);
        buttons[i].IsFocusable = active;
        buttons[i].SetBackgroundColor(enabledFlags[i] ? normalColors[i] : Ui.Color(0.11f, 0.11f, 0.14f, 0.72f));
    }

    List<int> GetActiveRows()
    {
        var rList = new List<int>();
        for (int i = 0; i < buttons.Count; i++)
            if (enabledFlags[i] && !rList.Contains(rows[i])) rList.Add(rows[i]);
        for (int a = 0; a < rList.Count; a++)
            for (int b = a + 1; b < rList.Count; b++)
                if (rList[b] < rList[a]) { int t = rList[a]; rList[a] = rList[b]; rList[b] = t; }
        return rList;
    }

    List<int> GetSortedRow(int r)
    {
        var list = new List<int>();
        for (int i = 0; i < buttons.Count; i++) if (enabledFlags[i] && rows[i] == r) list.Add(i);
        for (int a = 0; a < list.Count; a++)
            for (int b = a + 1; b < list.Count; b++)
                if (cols[list[b]] < cols[list[a]]) { int t = list[a]; list[a] = list[b]; list[b] = t; }
        return list;
    }

    int MapCol(int ci, int rowLen, List<int> dest)
    {
        if (dest.Count <= 1 || rowLen <= 1) return dest[0];
        int m = (ci * (dest.Count - 1) + (rowLen - 1) / 2) / (rowLen - 1);
        return dest[m < 0 ? 0 : (m >= dest.Count ? dest.Count - 1 : m)];
    }

    public void BuildGridNavigation(bool rememberTopRow)
    {
        EnsureInit();
        navBuildCount++;
        if (!layerInteractive) return;
        var activeRows = GetActiveRows();
        if (activeRows.Count == 0) return;

        for (int ri = 0; ri < activeRows.Count; ri++)
        {
            var cur = GetSortedRow(activeRows[ri]);
            var up = GetSortedRow(activeRows[(ri + activeRows.Count - 1) % activeRows.Count]);
            var dn = GetSortedRow(activeRows[(ri + 1) % activeRows.Count]);
            int n = cur.Count;
            for (int ci = 0; ci < n; ci++)
            {
                var btn = buttons[cur[ci]];
                if (btn == null) continue;
                btn.IsFocusable = true;
                btn.SetNavigationRuleExplicit(EUINavigation.Left, buttons[cur[(ci + n - 1) % n]]);
                btn.SetNavigationRuleExplicit(EUINavigation.Right, buttons[cur[(ci + 1) % n]]);
                int uIdx = MapCol(ci, n, up), dIdx = MapCol(ci, n, dn);
                if (rememberTopRow && activeRows.Count == 2 && ri == 1 && !string.IsNullOrEmpty(lastRowZeroKey))
                {
                    int m = IndexOfKey(lastRowZeroKey);
                    if (m >= 0 && enabledFlags[m] && rows[m] == activeRows[0]) { uIdx = m; dIdx = m; }
                }
                btn.SetNavigationRuleExplicit(EUINavigation.Up, buttons[uIdx]);
                btn.SetNavigationRuleExplicit(EUINavigation.Down, buttons[dIdx]);
            }
        }
    }

    // Explicit deterministic directional move (used by OnPreviewKeyDown gamepad DPad/LeftStick handler!)
    public string Move(int dRow, int dCol, APlayerController pc, bool rememberTopRow)
    {
        EnsureInit();
        if (!layerInteractive || buttons.Count == 0) return "";
        var activeRows = GetActiveRows();
        if (activeRows.Count == 0) return "";

        string curKey = ResolveRecoverKey("");
        int curIdx = IndexOfKey(curKey);
        if (curIdx < 0) return "";

        int ri = activeRows.IndexOf(rows[curIdx]);
        if (ri < 0) ri = 0;
        var curRow = GetSortedRow(activeRows[ri]);
        int ci = curRow.IndexOf(curIdx);
        if (ci < 0) ci = 0;

        int nextIdx = curIdx;
        if (dCol != 0)
        {
            int n = curRow.Count;
            nextIdx = curRow[(ci + (dCol > 0 ? 1 : -1) + n) % n];
        }
        else if (dRow != 0)
        {
            int nextRi = (ri + (dRow > 0 ? 1 : -1) + activeRows.Count) % activeRows.Count;
            if (rememberTopRow && activeRows.Count == 2 && ri == 1 && !string.IsNullOrEmpty(lastRowZeroKey))
            {
                int m = IndexOfKey(lastRowZeroKey);
                if (m >= 0 && enabledFlags[m] && rows[m] == activeRows[0]) nextIdx = m;
                else nextIdx = MapCol(ci, curRow.Count, GetSortedRow(activeRows[nextRi]));
            }
            else
            {
                nextIdx = MapCol(ci, curRow.Count, GetSortedRow(activeRows[nextRi]));
            }
        }
        FocusKeyImmediate(pc, keys[nextIdx], rememberTopRow);
        return keys[nextIdx];
    }

    public string ResolveValidKey(string preferred) { return ResolveOrder(preferred, focusedKey); }
    public string ResolveRecoverKey(string fallback) { return ResolveOrder(focusedKey, fallback); }

    string ResolveOrder(string primary, string secondary)
    {
        EnsureInit();
        if (IsKeyEnabled(primary)) return primary;
        string p1 = MatchPrefix(primary); if (p1 != "") return p1;
        if (IsKeyEnabled(secondary)) return secondary;
        string p2 = MatchPrefix(secondary); if (p2 != "") return p2;
        int best = -1;
        for (int i = 0; i < keys.Count; i++)
            if (enabledFlags[i] && (best < 0 || rows[i] < rows[best] || (rows[i] == rows[best] && cols[i] < cols[best]))) best = i;
        return best >= 0 ? keys[best] : "";
    }

    string MatchPrefix(string key)
    {
        if (string.IsNullOrEmpty(key)) return "";
        int c = key.IndexOf(':');
        if (c <= 0) return "";
        string pre = key.Substring(0, c + 1);
        for (int i = 0; i < keys.Count; i++) if (enabledFlags[i] && keys[i].StartsWith(pre)) return keys[i];
        return "";
    }

    public UButton GetDesiredFocusButton(string preferred)
    {
        EnsureInit();
        if (!layerInteractive) return null;
        string r = ResolveValidKey(preferred);
        if (string.IsNullOrEmpty(r)) return null;
        focusedKey = r;
        int idx = IndexOfKey(r);
        if (idx >= 0 && rows[idx] == 0) lastRowZeroKey = r;
        RefreshHighlights();
        return idx >= 0 ? buttons[idx] : null;
    }

    public void EnsureFocus(APlayerController pc, string fallback, bool rememberTopRow)
    {
        EnsureInit();
        if (!layerInteractive || pc == null || buttons.Count == 0) return;
        for (int i = 0; i < buttons.Count; i++)
        {
            if (enabledFlags[i] && buttons[i] != null && buttons[i].HasUserFocus(pc))
            {
                bool changed = focusedKey != keys[i];
                focusedKey = keys[i];
                if (rows[i] == 0 && lastRowZeroKey != keys[i]) { lastRowZeroKey = keys[i]; if (rememberTopRow) BuildGridNavigation(true); }
                if (changed) RefreshHighlights();
                return;
            }
        }
        string t = ResolveRecoverKey(fallback);
        int idx = IndexOfKey(t);
        if (idx >= 0 && buttons[idx] != null)
        {
            focusedKey = t;
            if (rows[idx] == 0) lastRowZeroKey = t;
            buttons[idx].SetUserFocus(pc);
            focusRecoverCount++;
            if (rememberTopRow) BuildGridNavigation(true);
            RefreshHighlights();
        }
    }

    public void FocusKeyImmediate(APlayerController pc, string target, bool rememberTopRow)
    {
        EnsureInit();
        if (!layerInteractive || buttons.Count == 0) return;
        string r = ResolveValidKey(target);
        int idx = IndexOfKey(r);
        if (idx < 0 || buttons[idx] == null) return;
        focusedKey = r;
        if (rows[idx] == 0) lastRowZeroKey = r;
        if (pc != null) buttons[idx].SetUserFocus(pc);
        if (rememberTopRow) BuildGridNavigation(true);
        RefreshHighlights();
    }

    public void NotifyHovered(string key, APlayerController pc, bool rememberTopRow)
    {
        EnsureInit();
        if (!layerInteractive) return;
        int idx = IndexOfKey(key);
        if (idx < 0 || !enabledFlags[idx]) return;
        focusedKey = key;
        if (rows[idx] == 0) { lastRowZeroKey = key; if (rememberTopRow) BuildGridNavigation(true); }
        if (pc != null && buttons[idx] != null) buttons[idx].SetUserFocus(pc);
        RefreshHighlights();
    }

    public void RefreshHighlights()
    {
        EnsureInit();
        for (int i = 0; i < buttons.Count; i++)
        {
            if (buttons[i] == null) continue;
            if (!enabledFlags[i]) { buttons[i].SetBackgroundColor(Ui.Color(0.11f, 0.11f, 0.14f, 0.72f)); continue; }
            var c = normalColors[i];
            if (layerInteractive && keys[i] == focusedKey)
            {
                float r = c.R + 0.34f; float g = c.G + 0.34f; float b = c.B + 0.22f;
                buttons[i].SetBackgroundColor(Ui.Color(r > 1f ? 1f : r, g > 1f ? 1f : g, b > 1f ? 1f : b, 1f));
            }
            else buttons[i].SetBackgroundColor(c);
        }
    }
}

/// <summary>
/// 0.5.0 Shared Menu Base:
/// - FIX #2 (Audio Ducking): Overrides ModMenu.OnInitialized() to clear SystemMenu.Audio.Activate/Deactivate tags so opening/closing UI NEVER lowers game volume!
/// - FIX #4 (Gamepad): Sets bSupportsActivationFocus=true, bAutoRestoreFocus=true, and explicitly routes Gamepad DPad/LeftStick/A/B inside OnPreviewKeyDown & OnKeyDown!
/// </summary>
public abstract class RiftMenuBase : USpicewoodActivatableWidget
{
    protected double lastNavMoveAt;
    protected int padKeyHandledCount;

    public int PadKeyHandledCount { get { return padKeyHandledCount; } }

    public override void OnInitialized()
    {
        // FIX #2: Inherit USpicewoodActivatableWidget directly and clear audio tags so opening/closing UI NEVER ducks game volume!
        ActivatedAudioTag = new FGameplayTag();
        DeactivatedAudioTag = new FGameplayTag();
        // FIX #4: Force CommonUI activation focus & local player menu input routing
        InputConfig = ESpicewoodWidgetInputMode.Menu;
        bIsBackHandler = true;
        bIsFocusable = true;
        bSupportsActivationFocus = true;
        bAutoRestoreFocus = true;
        bShouldUpdateLocalPlayerInput = true;
        var tree = Ui.Tree(this);
        if (tree != null) tree.RootWidget = Build(tree);
    }

    protected abstract UWidget Build(UWidgetTree tree);
    protected abstract RiftPadNav ActiveNav();
    protected abstract bool RememberTopRow();
    protected abstract void TriggerFocusedKey(string key);
    protected abstract void OnBackAction();

    protected UButton WithSounds(UButton button)
    {
        if (button == null) return null;
        button.OnClicked += OnBtnClickSound;
        button.OnHovered += OnBtnHoverSound;
        return button;
    }

    void OnBtnClickSound() { Sounds.Click(this); }
    void OnBtnHoverSound() { Sounds.Hover(this); }
    public void Close() { GameUI.Close(this); }

    protected override bool BP_OnHandleBackAction() { OnBackAction(); return true; }

    protected override void BP_OnActivated()
    {
        var pc = World.PlayerController(this);
        var nav = ActiveNav();
        if (nav != null && pc != null && UKismetSystemLibrary.IsValid(pc))
        {
            nav.EnsureFocus(pc, nav.FocusedKey, RememberTopRow());
            var btn = nav.GetButton(nav.FocusedKey);
            UWidget target = btn != null ? (UWidget)btn : this;
            UWidgetBlueprintLibrary.SetInputMode_GameAndUIEx(pc, target, EMouseLockMode.DoNotLock, false, false);
        }
        RequestRefreshFocus();
    }

    FEventReply HandleMenuKey(FKeyEvent ev)
    {
        var key = UKismetInputLibrary.GetKey(ev).KeyName;
        bool isRep = UKismetInputLibrary.InputEvent_IsRepeat(UWidgetBlueprintLibrary.GetInputEventFromKeyEvent(ev));
        if (key == "Escape" || key == "Gamepad_FaceButton_Right")
        {
            if (isRep) return UWidgetBlueprintLibrary.Handled();
            OnBackAction();
            padKeyHandledCount++;
            return UWidgetBlueprintLibrary.Handled();
        }
        var nav = ActiveNav();
        if (nav == null) return UWidgetBlueprintLibrary.Unhandled();

        int dRow = 0, dCol = 0;
        if (key == "Gamepad_DPad_Left" || key == "Gamepad_LeftStick_Left" || key == "Left") dCol = -1;
        else if (key == "Gamepad_DPad_Right" || key == "Gamepad_LeftStick_Right" || key == "Right") dCol = 1;
        else if (key == "Gamepad_DPad_Up" || key == "Gamepad_LeftStick_Up" || key == "Up") dRow = -1;
        else if (key == "Gamepad_DPad_Down" || key == "Gamepad_LeftStick_Down" || key == "Down") dRow = 1;
        else if (key == "Gamepad_FaceButton_Bottom" || key == "Enter" || key == "SpaceBar")
        {
            if (isRep) return UWidgetBlueprintLibrary.Handled();
            string fk = nav.FocusedKey;
            if (!string.IsNullOrEmpty(fk)) { Sounds.Click(this); TriggerFocusedKey(fk); padKeyHandledCount++; }
            return UWidgetBlueprintLibrary.Handled();
        }
        else return UWidgetBlueprintLibrary.Unhandled();

        double now = World.RealTime(this);
        if (isRep && lastNavMoveAt > 0.0 && now > lastNavMoveAt && (now - lastNavMoveAt) < 0.14) return UWidgetBlueprintLibrary.Handled();
        lastNavMoveAt = now;
        nav.Move(dRow, dCol, World.PlayerController(this), RememberTopRow());
        Sounds.Hover(this);
        padKeyHandledCount++;
        return UWidgetBlueprintLibrary.Handled();
    }

    public override FEventReply OnPreviewKeyDown(FGeometry g, FKeyEvent e) { return HandleMenuKey(e); }
    public override FEventReply OnKeyDown(FGeometry g, FKeyEvent e) { return HandleMenuKey(e); }

    protected ModActor FindMod()
    {
        List<AActor> list;
        UGameplayStatics.GetAllActorsOfClass(this, Unreal.ClassOf<ModActor>(), out list);
        if (list != null) foreach (var a in list) { var m = a as ModActor; if (m != null && UKismetSystemLibrary.IsValid(m)) return m; }
        return null;
    }

    protected static UTextBlock WrapText(UWidgetTree tree, string text, int size, FLinearColor col, float wrap, ETextJustify j)
    {
        var tb = Ui.Text(tree, text, size, col);
        if (tb != null) { tb.SetAutoWrapText(true); tb.WrapTextAt = wrap; tb.LineHeightPercentage = 1.22f; tb.SetJustification(j); }
        return tb;
    }

    protected UButton LabeledBtn(UWidgetTree tree, string label, int size, FLinearColor bg, out UTextBlock outTxt)
    {
        outTxt = null;
        var btn = UGameplayStatics.SpawnObject(Unreal.ClassOf<UButton>(), tree) as UButton;
        if (btn == null) return null;
        btn.SetBackgroundColor(bg);
        var txt = Ui.Text(tree, label, size, Ui.Color(1f, 1f, 1f, 1f));
        if (txt != null) { txt.SetJustification(ETextJustify.Center); btn.AddChild(txt); outTxt = txt; }
        return WithSounds(btn);
    }

    protected static UWidget WrapBox(UWidgetTree tree, UWidget child, float w, float h = 0f)
    {
        var box = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
        if (box == null || child == null) return child;
        if (w > 0f) box.SetWidthOverride(w);
        if (h > 0f) box.SetHeightOverride(h);
        box.AddChild(child);
        return box;
    }

    protected static void AddV(UVerticalBox col, UWidget c, float pad, EHorizontalAlignment align)
    {
        if (col == null || c == null) return;
        var s = col.AddChildToVerticalBox(c);
        if (s != null) { s.SetPadding(new FMargin { Bottom = pad }); s.SetHorizontalAlignment(align); }
    }

    protected static void AddH(UHorizontalBox row, UWidget c, float pad)
    {
        if (row == null || c == null) return;
        var s = row.AddChildToHorizontalBox(c);
        if (s != null) { s.SetPadding(new FMargin { Right = pad }); s.SetVerticalAlignment(EVerticalAlignment.VAlign_Fill); }
    }
}

public class RiftLoadoutMenu : RiftMenuBase
{
    public const float PanelWidth = 1520f;
    RiftPadNav nav;
    double leavingUntil;
    int duplicateBlockedCount;

    public RiftPadNav Nav { get { return nav; } }
    public int DuplicateBlockedCount { get { return duplicateBlockedCount; } }

    protected override RiftPadNav ActiveNav() { return nav; }
    protected override bool RememberTopRow() { return true; }
    protected override void OnBackAction() { ClickCancel(); }

    public void EnsureFocus(APlayerController pc)
    {
        if (leavingUntil > 0.0 && World.RealTime(this) < leavingUntil) return;
        if (nav != null) nav.EnsureFocus(pc, "preset:vanguard", true);
    }

    protected override UWidget BP_GetDesiredFocusTarget()
    {
        if (nav != null) { var b = nav.GetDesiredFocusButton("preset:vanguard"); if (b != null) return b; }
        return this;
    }

    protected override void TriggerFocusedKey(string key)
    {
        if (key == "preset:vanguard") ClickVanguard();
        else if (key == "preset:ranger") ClickRanger();
        else if (key == "preset:storm") ClickStorm();
        else if (key == "preset:keeper") ClickKeeper();
        else if (key == "preset:copy") ClickCopy();
        else if (key == "cancel") ClickCancel();
    }

    UWidget BuildCard(UWidgetTree tree, string title, string role, string gear, string tip, FLinearColor bg, FLinearColor acc, FLinearColor btnCol, string btnTxt, out UButton outBtn)
    {
        outBtn = null;
        var inner = Ui.Column(tree);
        if (inner == null) return null;
        float w = 236f;
        AddV(inner, WrapText(tree, role, 15, acc, w, ETextJustify.Center), 6f, EHorizontalAlignment.HAlign_Fill);
        AddV(inner, WrapText(tree, title, 25, Ui.Color(1f, 0.96f, 0.88f, 1f), w, ETextJustify.Center), 10f, EHorizontalAlignment.HAlign_Fill);
        AddV(inner, Ui.Panel(tree, null, acc, 2f), 10f, EHorizontalAlignment.HAlign_Fill);
        AddV(inner, WrapBox(tree, WrapText(tree, gear + "\n" + tip, 16, Ui.Color(0.92f, 0.96f, 1f, 1f), w, ETextJustify.Center), w, 175f), 10f, EHorizontalAlignment.HAlign_Center);
        var btn = WithSounds(Ui.Button(tree, btnTxt, 19));
        if (btn != null) { btn.SetBackgroundColor(btnCol); outBtn = btn; AddV(inner, btn, 0f, EHorizontalAlignment.HAlign_Fill); }
        return WrapBox(tree, Ui.Panel(tree, inner, bg, 16f), 276f, 400f);
    }

    protected override UWidget Build(UWidgetTree tree)
    {
        leavingUntil = -10.0; duplicateBlockedCount = 0;
        nav = UGameplayStatics.SpawnObject(Unreal.ClassOf<RiftPadNav>(), this) as RiftPadNav;
        if (nav != null) nav.Reset();
        var mod = FindMod();
        var col = Ui.Column(tree);
        if (col == null) return null;
        float tw = PanelWidth - 96f;
        AddV(col, WrapText(tree, "《无尽裂隙》开局武装选择（0.5.0）", 34, Ui.Color(0.96f, 0.84f, 0.44f, 1f), tw, ETextJustify.Center), 8f, EHorizontalAlignment.HAlign_Fill);
        AddV(col, WrapText(tree, (mod != null ? mod.GetLoadoutSummaryText() : "") + "  |  十字键/摇杆选流派 · A 确认 · B/Esc 返回", 18, Ui.Color(0.70f, 0.95f, 0.88f, 1f), tw, ETextJustify.Center), 16f, EHorizontalAlignment.HAlign_Fill);

        var row = Ui.Row(tree);
        if (row != null)
        {
            UButton b1, b2, b3, b4, b5;
            var c1 = Ui.Color(0.56f, 0.22f, 0.16f, 1f);
            AddH(row, BuildCard(tree, "破阵者", "近战重装", "战斧 + 铁壁胸甲 + 死帽蘑菇", "贴身爆发，攻守均衡", Ui.Color(0.22f, 0.10f, 0.08f, 0.96f), Ui.Color(1f, 0.62f, 0.46f, 1f), c1, "选破阵者", out b1), 16f);
            if (b1 != null) { nav?.Add("preset:vanguard", b1, 0, 0, true, c1); b1.OnClicked += ClickVanguard; b1.OnHovered += H1; }

            var c2 = Ui.Color(0.16f, 0.44f, 0.28f, 1f);
            AddH(row, BuildCard(tree, "裂隙游侠", "远程风筝", "长弓 + 拾荒胸甲 + 箭袋", "利用石柱掩体拉扯输出", Ui.Color(0.08f, 0.20f, 0.14f, 0.96f), Ui.Color(0.46f, 0.96f, 0.68f, 1f), c2, "选游侠", out b2), 16f);
            if (b2 != null) { nav?.Add("preset:ranger", b2, 0, 1, true, c2); b2.OnClicked += ClickRanger; b2.OnHovered += H2; }

            var c3 = Ui.Color(0.26f, 0.24f, 0.58f, 1f);
            AddH(row, BuildCard(tree, "唤雷使", "法术爆发", "战棍 + 唤魔胸甲 + 引雷杖", "清群高效，爆发强劲", Ui.Color(0.12f, 0.10f, 0.26f, 0.96f), Ui.Color(0.74f, 0.66f, 1f, 1f), c3, "选唤雷使", out b3), 16f);
            if (b3 != null) { nav?.Add("preset:storm", b3, 0, 2, true, c3); b3.OnClicked += ClickStorm; b3.OnHovered += H3; }

            var c4 = Ui.Color(0.16f, 0.38f, 0.50f, 1f);
            AddH(row, BuildCard(tree, "御兽守望", "宠物协同", "战刃 + 狼契胸甲 + 战狼护符", "战狼吸引火力，稳步推进", Ui.Color(0.08f, 0.18f, 0.24f, 0.96f), Ui.Color(0.48f, 0.88f, 1f, 1f), c4, "选守望者", out b4), 16f);
            if (b4 != null) { nav?.Add("preset:keeper", b4, 0, 3, true, c4); b4.OnClicked += ClickKeeper; b4.OnHovered += H4; }

            var c5 = Ui.Color(0.46f, 0.34f, 0.12f, 1f);
            AddH(row, BuildCard(tree, "自带装备", "原装镜像", "复制当前身上装备进入", "离场自动恢复原装，零污染", Ui.Color(0.20f, 0.15f, 0.06f, 0.96f), Ui.Color(1f, 0.86f, 0.44f, 1f), c5, "直接进入", out b5), 0f);
            if (b5 != null) { nav?.Add("preset:copy", b5, 0, 4, true, c5); b5.OnClicked += ClickCopy; b5.OnHovered += H5; }
            AddV(col, row, 18f, EHorizontalAlignment.HAlign_Center);
        }

        var cCancel = Ui.Color(0.26f, 0.14f, 0.16f, 1f);
        var bCancel = WithSounds(Ui.Button(tree, "暂不进入，返回主世界（手柄 B / Esc）", 21));
        if (bCancel != null) { bCancel.SetBackgroundColor(cCancel); bCancel.OnClicked += ClickCancel; bCancel.OnHovered += HC; nav?.Add("cancel", bCancel, 1, 0, true, cCancel); AddV(col, WrapBox(tree, bCancel, 560f), 4f, EHorizontalAlignment.HAlign_Center); }

        if (nav != null) { nav.BuildGridNavigation(true); nav.GetDesiredFocusButton("preset:vanguard"); }
        return Ui.Center(tree, Ui.Panel(tree, col, Ui.Color(0.03f, 0.03f, 0.08f, 0.96f), 24f), PanelWidth);
    }

    bool TryCommit() { double now = World.RealTime(this); if (leavingUntil > 0.0 && now < leavingUntil) { duplicateBlockedCount++; return false; } leavingUntil = now + 0.35; return true; }
    void Confirm(string mode, string preset) { if (!TryCommit()) return; var m = FindMod(); Close(); if (m != null) m.ConfirmLoadoutFromUi(mode, preset); }
    void ClickVanguard() { Confirm("preset", "vanguard"); }
    void ClickRanger() { Confirm("preset", "ranger"); }
    void ClickStorm() { Confirm("preset", "storm"); }
    void ClickKeeper() { Confirm("preset", "keeper"); }
    void ClickCopy() { Confirm("hero", "copy"); }
    void ClickCancel() { if (!TryCommit()) return; var m = FindMod(); Close(); if (m != null) m.CancelLoadoutUi(); }
    void H1() { nav?.NotifyHovered("preset:vanguard", World.PlayerController(this), true); }
    void H2() { nav?.NotifyHovered("preset:ranger", World.PlayerController(this), true); }
    void H3() { nav?.NotifyHovered("preset:storm", World.PlayerController(this), true); }
    void H4() { nav?.NotifyHovered("preset:keeper", World.PlayerController(this), true); }
    void H5() { nav?.NotifyHovered("preset:copy", World.PlayerController(this), true); }
    void HC() { nav?.NotifyHovered("cancel", World.PlayerController(this), true); }
}

public class RiftRewardMenu : RiftMenuBase
{
    public const float PanelWidth = 1460f;
    UTextBlock statusLine, armoryLineText, cardsHeaderText, claimedBannerText, cardTitle1, cardBody1, cardTitle2, cardBody2, cardTitle3, cardBody3, inlineTitle, inlineBody, exitBtnLabel;
    UHorizontalBox cardsRowBox;
    UBorder claimedBannerBox, inlineInfoBox;
    UButton bRerollRef, bSkipRef, bModalCmp1, bModalCmp2, bModalCmp3, bModalCancel, bModalConfirmExit;
    RiftPadNav mainNav, modalNav;
    string activeModal, modalReturnKey;
    double leavingUntil, lastActionAt, backConsumeUntil, backConsumeAt;
    int duplicateBlockedCount, modalBackCount, disabledBlockedCount;
    bool claimedAtBuild;

    public RiftPadNav MainNav { get { return mainNav; } }
    public RiftPadNav ModalNav { get { return modalNav; } }
    public string ActiveModal { get { return activeModal ?? ""; } }
    public int DuplicateBlockedCount { get { return duplicateBlockedCount; } }
    public int ModalBackCount { get { return modalBackCount; } }
    public int DisabledBlockedCount { get { return disabledBlockedCount; } }

    protected override RiftPadNav ActiveNav() { return (!string.IsNullOrEmpty(activeModal) && modalNav != null && modalNav.EnabledCount > 0) ? modalNav : mainNav; }
    protected override bool RememberTopRow() { return false; }
    protected override void OnBackAction() { if (!string.IsNullOrEmpty(activeModal)) CloseModal(); else OpenExitConfirmPanel(); }

    public void EnsureFocus(APlayerController pc)
    {
        if (leavingUntil > 0.0 && World.RealTime(this) < leavingUntil) return;
        if (!string.IsNullOrEmpty(activeModal) && modalNav != null && modalNav.EnabledCount > 0) { modalNav.EnsureFocus(pc, "modal:cancel", false); return; }
        if (mainNav != null)
        {
            var m = FindMod();
            string pref = m != null ? m.GetPendingRewardFocusKey() : "";
            mainNav.EnsureFocus(pc, string.IsNullOrEmpty(pref) ? (claimedAtBuild ? "door:0" : "card:0") : pref, false);
        }
    }

    protected override UWidget BP_GetDesiredFocusTarget()
    {
        if (!string.IsNullOrEmpty(activeModal) && modalNav != null) { var mb = modalNav.GetDesiredFocusButton("modal:cancel"); if (mb != null) return mb; }
        if (mainNav != null)
        {
            var m = FindMod();
            string pref = m != null ? m.GetPendingRewardFocusKey() : "";
            var b = mainNav.GetDesiredFocusButton(string.IsNullOrEmpty(pref) ? (claimedAtBuild ? "door:0" : "card:0") : pref);
            if (b != null) return b;
        }
        return this;
    }

    protected override void TriggerFocusedKey(string key)
    {
        if (key == "modal:cmp1") UpdateCompare(1);
        else if (key == "modal:cmp2") UpdateCompare(2);
        else if (key == "modal:cmp3") UpdateCompare(3);
        else if (key == "modal:cancel") CloseModal();
        else if (key == "modal:confirm") ClickModalConfirmExit();
        else if (key == "card:0") ClickCard1();
        else if (key == "card:1") ClickCard2();
        else if (key == "card:2") ClickCard3();
        else if (key == "util:reroll") ClickReroll();
        else if (key == "util:skip") ClickSkip();
        else if (key == "util:bandage") ClickBandage();
        else if (key == "util:improve") ClickImprove();
        else if (key == "util:wolf") ClickEquipWolf();
        else if (key == "util:golem") ClickEquipGolem();
        else if (key == "util:compare") ClickOpenCompare();
        else if (key == "door:0") ClickGoLeft();
        else if (key == "door:1") ClickGoRight();
        else if (key == "exit") ClickExit();
    }

    static void SplitCard(string idx, string desc, out string name, out string body)
    {
        name = idx; body = desc ?? "";
        int s = body.IndexOf(" · ");
        if (s > 0) { name = body.Substring(0, s); body = body.Substring(s + 3); }
    }

    UWidget BuildCard(UWidgetTree tree, string idx, string desc, FLinearColor bg, FLinearColor acc, FLinearColor bCol, out UButton outBtn, out UTextBlock outT, out UTextBlock outB)
    {
        outBtn = null;
        var inner = Ui.Column(tree);
        SplitCard(idx, desc, out string cn, out string cb);
        float w = 318f;
        AddV(inner, WrapText(tree, idx, 17, acc, w, ETextJustify.Center), 8f, EHorizontalAlignment.HAlign_Fill);
        outT = WrapText(tree, cn, 28, Ui.Color(1f, 0.96f, 0.86f, 1f), w, ETextJustify.Center);
        AddV(inner, outT, 12f, EHorizontalAlignment.HAlign_Fill);
        AddV(inner, Ui.Panel(tree, null, acc, 2f), 14f, EHorizontalAlignment.HAlign_Fill);
        outB = WrapText(tree, cb, 20, Ui.Color(0.92f, 0.95f, 1f, 1f), w, ETextJustify.Center);
        AddV(inner, WrapBox(tree, outB, w, 165f), 12f, EHorizontalAlignment.HAlign_Center);
        var btn = WithSounds(Ui.Button(tree, idx + " · 选择此卡", 21));
        if (btn != null) { btn.SetBackgroundColor(bCol); outBtn = btn; AddV(inner, btn, 0f, EHorizontalAlignment.HAlign_Fill); }
        return WrapBox(tree, Ui.Panel(tree, inner, bg, 20f), 370f, 396f);
    }

    UWidget BuildDoor(UWidgetTree tree, string tag, string desc, string btnTxt, FLinearColor bg, FLinearColor acc, FLinearColor bCol, out UButton outBtn)
    {
        outBtn = null;
        var inner = Ui.Column(tree);
        AddV(inner, WrapText(tree, tag, 18, acc, 556f, ETextJustify.Center), 4f, EHorizontalAlignment.HAlign_Fill);
        AddV(inner, WrapText(tree, desc, 20, Ui.Color(0.96f, 0.98f, 1f, 1f), 556f, ETextJustify.Center), 10f, EHorizontalAlignment.HAlign_Fill);
        var btn = WithSounds(Ui.Button(tree, btnTxt, 22));
        if (btn != null) { btn.SetBackgroundColor(bCol); outBtn = btn; AddV(inner, btn, 0f, EHorizontalAlignment.HAlign_Fill); }
        return WrapBox(tree, Ui.Panel(tree, inner, bg, 14f), 600f, 136f);
    }

    protected override UWidget Build(UWidgetTree tree)
    {
        activeModal = ""; modalReturnKey = ""; leavingUntil = -10.0; lastActionAt = -10.0; backConsumeUntil = -10.0; backConsumeAt = -10.0;
        duplicateBlockedCount = 0; modalBackCount = 0; disabledBlockedCount = 0;
        mainNav = UGameplayStatics.SpawnObject(Unreal.ClassOf<RiftPadNav>(), this) as RiftPadNav; mainNav?.Reset();
        modalNav = UGameplayStatics.SpawnObject(Unreal.ClassOf<RiftPadNav>(), this) as RiftPadNav; modalNav?.Reset();

        var mod = FindMod();
        var col = Ui.Column(tree);
        if (col == null) return null;
        bool claimed = mod != null && mod.IsCardClaimedThisRoom();
        claimedAtBuild = claimed;
        float tw = PanelWidth - 96f;

        AddV(col, WrapText(tree, mod != null ? mod.GetRewardTitleText() : "本关肃清！选择强化卡与下一关", 34, Ui.Color(0.98f, 0.86f, 0.42f, 1f), tw, ETextJustify.Center), 6f, EHorizontalAlignment.HAlign_Fill);
        statusLine = WrapText(tree, mod != null ? mod.GetRewardSummaryText() : "", 20, Ui.Color(0.88f, 0.94f, 1f, 1f), tw, ETextJustify.Center);
        AddV(col, statusLine, 4f, EHorizontalAlignment.HAlign_Fill);
        string armLine = mod != null ? mod.GetArmorySummaryText() : "";
        armoryLineText = WrapText(tree, armLine, 18, Ui.Color(0.64f, 0.96f, 0.86f, 1f), tw, ETextJustify.Center);
        if (armoryLineText != null) { armoryLineText.SetVisibility(string.IsNullOrEmpty(armLine) ? ESlateVisibility.Collapsed : ESlateVisibility.Visible); AddV(col, armoryLineText, 10f, EHorizontalAlignment.HAlign_Fill); }

        cardsHeaderText = WrapText(tree, "一、三选一裂隙成长卡（十字键/摇杆选卡 · A 确认 · B 退出确认）", 21, Ui.Color(0.82f, 0.74f, 1f, 1f), tw, ETextJustify.Center);
        if (cardsHeaderText != null) { cardsHeaderText.SetVisibility(claimed ? ESlateVisibility.Collapsed : ESlateVisibility.Visible); AddV(col, cardsHeaderText, 10f, EHorizontalAlignment.HAlign_Fill); }

        cardsRowBox = Ui.Row(tree);
        if (cardsRowBox != null)
        {
            UButton bc1, bc2, bc3;
            var k1 = Ui.Color(0.30f, 0.24f, 0.58f, 1f);
            AddH(cardsRowBox, BuildCard(tree, "选卡 1", mod != null ? mod.GetCardLabel(1) : "强化卡 1", Ui.Color(0.14f, 0.12f, 0.26f, 0.97f), Ui.Color(0.76f, 0.66f, 1f, 1f), k1, out bc1, out cardTitle1, out cardBody1), 24f);
            if (bc1 != null) { mainNav?.Add("card:0", bc1, 0, 0, !claimed, k1); bc1.OnClicked += ClickCard1; bc1.OnHovered += HC1; }
            var k2 = Ui.Color(0.18f, 0.42f, 0.50f, 1f);
            AddH(cardsRowBox, BuildCard(tree, "选卡 2", mod != null ? mod.GetCardLabel(2) : "强化卡 2", Ui.Color(0.10f, 0.20f, 0.24f, 0.97f), Ui.Color(0.46f, 0.88f, 0.96f, 1f), k2, out bc2, out cardTitle2, out cardBody2), 24f);
            if (bc2 != null) { mainNav?.Add("card:1", bc2, 0, 1, !claimed, k2); bc2.OnClicked += ClickCard2; bc2.OnHovered += HC2; }
            var k3 = Ui.Color(0.50f, 0.28f, 0.18f, 1f);
            AddH(cardsRowBox, BuildCard(tree, "选卡 3", mod != null ? mod.GetCardLabel(3) : "强化卡 3", Ui.Color(0.24f, 0.14f, 0.10f, 0.97f), Ui.Color(1f, 0.68f, 0.44f, 1f), k3, out bc3, out cardTitle3, out cardBody3), 0f);
            if (bc3 != null) { mainNav?.Add("card:2", bc3, 0, 2, !claimed, k3); bc3.OnClicked += ClickCard3; bc3.OnHovered += HC3; }
            cardsRowBox.SetVisibility(claimed ? ESlateVisibility.Collapsed : ESlateVisibility.Visible);
            AddV(col, cardsRowBox, 12f, EHorizontalAlignment.HAlign_Center);
        }

        claimedBannerText = WrapText(tree, mod != null ? mod.GetClaimedCardBannerText() : "", 22, Ui.Color(0.44f, 0.98f, 0.60f, 1f), tw - 40f, ETextJustify.Center);
        claimedBannerBox = Ui.Panel(tree, claimedBannerText, Ui.Color(0.07f, 0.20f, 0.12f, 0.95f), 14f);
        if (claimedBannerBox != null) { claimedBannerBox.SetVisibility(claimed ? ESlateVisibility.Visible : ESlateVisibility.Collapsed); AddV(col, claimedBannerBox, 12f, EHorizontalAlignment.HAlign_Fill); }

        var uRow = Ui.Row(tree);
        if (uRow != null)
        {
            int uc = 0;
            bRerollRef = WithSounds(Ui.Button(tree, "重抽(3片)", 19));
            if (bRerollRef != null) { bRerollRef.OnClicked += ClickReroll; bRerollRef.OnHovered += HRr; mainNav?.Add("util:reroll", bRerollRef, 1, uc++, !claimed && (mod == null || mod.CanUseReroll()), Ui.Color(0.30f, 0.22f, 0.40f, 1f)); bRerollRef.SetVisibility(claimed ? ESlateVisibility.Collapsed : ESlateVisibility.Visible); AddH(uRow, bRerollRef, 10f); }
            bSkipRef = WithSounds(Ui.Button(tree, "跳过选卡", 19));
            if (bSkipRef != null) { bSkipRef.OnClicked += ClickSkip; bSkipRef.OnHovered += HSk; mainNav?.Add("util:skip", bSkipRef, 1, uc++, !claimed, Ui.Color(0.22f, 0.22f, 0.28f, 1f)); bSkipRef.SetVisibility(claimed ? ESlateVisibility.Collapsed : ESlateVisibility.Visible); AddH(uRow, bSkipRef, 10f); }
            var bBand = WithSounds(Ui.Button(tree, "包扎(1片)", 19));
            if (bBand != null) { bBand.OnClicked += ClickBandage; bBand.OnHovered += HBa; mainNav?.Add("util:bandage", bBand, 1, uc++, mod == null || mod.CanUseMerchantBandage(), Ui.Color(0.14f, 0.38f, 0.24f, 1f)); AddH(uRow, bBand, 10f); }
            var bImp = WithSounds(Ui.Button(tree, "升阶武器(3片)", 19));
            if (bImp != null) { bImp.OnClicked += ClickImprove; bImp.OnHovered += HIm; mainNav?.Add("util:improve", bImp, 1, uc++, mod == null || mod.CanUseMerchantImprove(), Ui.Color(0.42f, 0.28f, 0.10f, 1f)); AddH(uRow, bImp, 10f); }
            bool canPet = mod == null || mod.CanUseMerchantPet();
            var bW = WithSounds(Ui.Button(tree, "战狼(2片)", 19));
            if (bW != null) { bW.OnClicked += ClickEquipWolf; bW.OnHovered += HWo; mainNav?.Add("util:wolf", bW, 1, uc++, canPet, Ui.Color(0.22f, 0.34f, 0.48f, 1f)); AddH(uRow, bW, 10f); }
            var bG = WithSounds(Ui.Button(tree, "铁傀儡(2片)", 19));
            if (bG != null) { bG.OnClicked += ClickEquipGolem; bG.OnHovered += HGo; mainNav?.Add("util:golem", bG, 1, uc++, canPet, Ui.Color(0.36f, 0.30f, 0.20f, 1f)); AddH(uRow, bG, 10f); }
            var bCmp = WithSounds(Ui.Button(tree, "装备对比", 19));
            if (bCmp != null) { bCmp.OnClicked += ClickOpenCompare; bCmp.OnHovered += HCm; mainNav?.Add("util:compare", bCmp, 1, uc++, true, Ui.Color(0.20f, 0.32f, 0.56f, 1f)); AddH(uRow, bCmp, 0f); }
            AddV(col, uRow, 10f, EHorizontalAlignment.HAlign_Center);
        }

        // Inline Compare / Exit-Confirm box
        var iCol = Ui.Column(tree);
        inlineTitle = WrapText(tree, "装备与强化卡对比", 22, Ui.Color(0.98f, 0.86f, 0.44f, 1f), tw - 24f, ETextJustify.Center);
        inlineBody = WrapText(tree, "", 19, Ui.Color(0.92f, 0.96f, 1f, 1f), tw - 24f, ETextJustify.Left);
        AddV(iCol, inlineTitle, 6f, EHorizontalAlignment.HAlign_Fill);
        AddV(iCol, inlineBody, 10f, EHorizontalAlignment.HAlign_Fill);
        var mRow = Ui.Row(tree);
        if (mRow != null)
        {
            bModalCmp1 = WithSounds(Ui.Button(tree, "对比卡 1", 20)); if (bModalCmp1 != null) { bModalCmp1.OnClicked += ClickMC1; bModalCmp1.OnHovered += HMC1; AddH(mRow, bModalCmp1, 10f); }
            bModalCmp2 = WithSounds(Ui.Button(tree, "对比卡 2", 20)); if (bModalCmp2 != null) { bModalCmp2.OnClicked += ClickMC2; bModalCmp2.OnHovered += HMC2; AddH(mRow, bModalCmp2, 10f); }
            bModalCmp3 = WithSounds(Ui.Button(tree, "对比卡 3", 20)); if (bModalCmp3 != null) { bModalCmp3.OnClicked += ClickMC3; bModalCmp3.OnHovered += HMC3; AddH(mRow, bModalCmp3, 10f); }
            bModalCancel = WithSounds(Ui.Button(tree, "返回奖励页（手柄 B / Esc）", 21)); if (bModalCancel != null) { bModalCancel.OnClicked += ClickMCancel; bModalCancel.OnHovered += HMCan; AddH(mRow, bModalCancel, 10f); }
            bModalConfirmExit = WithSounds(Ui.Button(tree, "确认退出并返回主世界", 21)); if (bModalConfirmExit != null) { bModalConfirmExit.OnClicked += ClickModalConfirmExit; bModalConfirmExit.OnHovered += HMCfm; AddH(mRow, bModalConfirmExit, 0f); }
            AddV(iCol, mRow, 2f, EHorizontalAlignment.HAlign_Center);
        }
        inlineInfoBox = Ui.Panel(tree, iCol, Ui.Color(0.06f, 0.08f, 0.16f, 0.98f), 18f);
        if (inlineInfoBox != null) { inlineInfoBox.SetVisibility(ESlateVisibility.Collapsed); AddV(col, inlineInfoBox, 10f, EHorizontalAlignment.HAlign_Fill); }

        string dLeft = mod != null ? mod.GetDoorLabel(0) : "左门（2波次常规）";
        string dRight = mod != null ? mod.GetDoorLabel(1) : "右门（3波次风险 +1碎片）";
        AddV(col, WrapText(tree, "二、选择下一关裂隙门（独立深渊维度房间）", 21, Ui.Color(0.50f, 0.90f, 1f, 1f), tw, ETextJustify.Center), 8f, EHorizontalAlignment.HAlign_Fill);
        var dRow = Ui.Row(tree);
        if (dRow != null)
        {
            UButton bdL, bdR;
            var cL = Ui.Color(0.14f, 0.36f, 0.52f, 1f);
            AddH(dRow, BuildDoor(tree, dRight == "" ? "首领裂隙门" : "左侧裂隙门 · 稳健路线", dLeft, "踏入左门 →", Ui.Color(0.08f, 0.18f, 0.26f, 0.96f), Ui.Color(0.45f, 0.86f, 1f, 1f), cL, out bdL), dRight == "" ? 0f : 24f);
            if (bdL != null) { mainNav?.Add("door:0", bdL, 2, 0, true, cL); bdL.OnClicked += ClickGoLeft; bdL.OnHovered += HDL; }
            if (dRight != "")
            {
                var cR = Ui.Color(0.50f, 0.18f, 0.30f, 1f);
                AddH(dRow, BuildDoor(tree, "右侧裂隙门 · 高危高回报", dRight, "踏入右门 →", Ui.Color(0.26f, 0.09f, 0.16f, 0.96f), Ui.Color(1f, 0.56f, 0.68f, 1f), cR, out bdR), 0f);
                if (bdR != null) { mainNav?.Add("door:1", bdR, 2, 1, true, cR); bdR.OnClicked += ClickGoRight; bdR.OnHovered += HDR; }
            }
            AddV(col, dRow, 18f, EHorizontalAlignment.HAlign_Center);
        }

        var cEx = Ui.Color(0.28f, 0.12f, 0.15f, 1f);
        var bEx = LabeledBtn(tree, "结束本次远征并返回主世界（手柄 B 唤起确认）", 22, cEx, out exitBtnLabel);
        if (bEx != null) { bEx.OnClicked += ClickExit; bEx.OnHovered += HEx; mainNav?.Add("exit", bEx, 3, 0, true, cEx); AddV(col, WrapBox(tree, bEx, 640f), 4f, EHorizontalAlignment.HAlign_Center); }

        if (mainNav != null)
        {
            mainNav.BuildGridNavigation(false);
            string initK = mod != null ? mod.GetPendingRewardFocusKey() : "";
            mainNav.GetDesiredFocusButton(string.IsNullOrEmpty(initK) ? (claimed ? "door:0" : "card:0") : initK);
        }
        return Ui.Center(tree, Ui.Panel(tree, col, Ui.Color(0.03f, 0.03f, 0.08f, 0.96f), 24f), PanelWidth);
    }

    bool BlockedBack() { double now = World.RealTime(this); if (backConsumeUntil > 0.0 && (now == backConsumeAt || now < backConsumeUntil)) { duplicateBlockedCount++; return true; } return false; }

    bool CanAcceptMain(string key, bool commits)
    {
        if (BlockedBack()) return false;
        double now = World.RealTime(this);
        if (leavingUntil > 0.0 && now < leavingUntil) { duplicateBlockedCount++; return false; }
        if (claimedAtBuild && (key == "card:0" || key == "card:1" || key == "card:2" || key == "util:skip" || key == "util:reroll")) { duplicateBlockedCount++; return false; }
        if (!string.IsNullOrEmpty(activeModal)) { activeModal = ""; modalNav?.SetLayerInteractive(false); inlineInfoBox?.SetVisibility(ESlateVisibility.Collapsed); }
        if (mainNav != null && !mainNav.IsKeyEnabled(key)) { disabledBlockedCount++; return false; }
        if (!commits && lastActionAt > 0.0 && now > lastActionAt && (now - lastActionAt) < 0.14) { duplicateBlockedCount++; return false; }
        lastActionAt = now;
        if (commits) leavingUntil = now + 0.35;
        return true;
    }

    public void RefreshAllInPlace(string preferredFocusKey)
    {
        var mod = FindMod();
        if (mod == null) return;
        claimedAtBuild = mod.IsCardClaimedThisRoom();
        statusLine?.SetText(mod.GetRewardSummaryText());
        string armLine = mod.GetArmorySummaryText();
        if (armoryLineText != null) { armoryLineText.SetText(armLine); armoryLineText.SetVisibility(string.IsNullOrEmpty(armLine) ? ESlateVisibility.Collapsed : ESlateVisibility.Visible); }
        if (!claimedAtBuild)
        {
            SplitCard("选卡 1", mod.GetCardLabel(1), out string n1, out string d1); cardTitle1?.SetText(n1); cardBody1?.SetText(d1);
            SplitCard("选卡 2", mod.GetCardLabel(2), out string n2, out string d2); cardTitle2?.SetText(n2); cardBody2?.SetText(d2);
            SplitCard("选卡 3", mod.GetCardLabel(3), out string n3, out string d3); cardTitle3?.SetText(n3); cardBody3?.SetText(d3);
        }
        else claimedBannerText?.SetText(mod.GetClaimedCardBannerText());
        var vCard = claimedAtBuild ? ESlateVisibility.Collapsed : ESlateVisibility.Visible;
        var vDone = claimedAtBuild ? ESlateVisibility.Visible : ESlateVisibility.Collapsed;
        cardsHeaderText?.SetVisibility(vCard); cardsRowBox?.SetVisibility(vCard); bRerollRef?.SetVisibility(vCard); bSkipRef?.SetVisibility(vCard);
        claimedBannerBox?.SetVisibility(vDone);

        if (mainNav != null)
        {
            mainNav.SetEnabled("card:0", !claimedAtBuild); mainNav.SetEnabled("card:1", !claimedAtBuild); mainNav.SetEnabled("card:2", !claimedAtBuild);
            mainNav.SetEnabled("util:reroll", !claimedAtBuild && mod.CanUseReroll()); mainNav.SetEnabled("util:skip", !claimedAtBuild);
            mainNav.SetEnabled("util:bandage", mod.CanUseMerchantBandage()); mainNav.SetEnabled("util:improve", mod.CanUseMerchantImprove());
            bool cp = mod.CanUseMerchantPet(); mainNav.SetEnabled("util:wolf", cp); mainNav.SetEnabled("util:golem", cp);
            mainNav.BuildGridNavigation(false);
            string resolved = mainNav.ResolveValidKey(string.IsNullOrEmpty(preferredFocusKey) ? (claimedAtBuild ? "door:0" : "card:0") : preferredFocusKey);
            mod.SetPendingRewardFocusKey(resolved);
            var pc = World.PlayerController(this);
            mainNav.FocusKeyImmediate(pc, resolved, false);
            var targetBtn = mainNav.GetButton(resolved);
            if (pc != null && UKismetSystemLibrary.IsValid(pc))
                UWidgetBlueprintLibrary.SetInputMode_GameAndUIEx(pc, targetBtn != null ? (UWidget)targetBtn : this, EMouseLockMode.DoNotLock, false, false);
            RequestRefreshFocus();
        }
    }

    void ConfigModal(bool isCompare)
    {
        if (modalNav == null) return;
        modalNav.Reset();
        bool sc = isCompare && !claimedAtBuild;
        SetSub(bModalCmp1, sc); SetSub(bModalCmp2, sc); SetSub(bModalCmp3, sc); SetSub(bModalCancel, true); SetSub(bModalConfirmExit, !isCompare);
        int c = 0;
        if (sc) { modalNav.Add("modal:cmp1", bModalCmp1, 0, c++, true, Ui.Color(0.24f, 0.22f, 0.48f, 1f)); modalNav.Add("modal:cmp2", bModalCmp2, 0, c++, true, Ui.Color(0.16f, 0.34f, 0.42f, 1f)); modalNav.Add("modal:cmp3", bModalCmp3, 0, c++, true, Ui.Color(0.42f, 0.24f, 0.16f, 1f)); }
        modalNav.Add("modal:cancel", bModalCancel, 0, c++, true, Ui.Color(0.18f, 0.38f, 0.26f, 1f));
        if (!isCompare) modalNav.Add("modal:confirm", bModalConfirmExit, 0, c++, true, Ui.Color(0.52f, 0.16f, 0.16f, 1f));
        modalNav.BuildGridNavigation(false);
        modalNav.SetLayerInteractive(true);
        modalNav.FocusKeyImmediate(World.PlayerController(this), "modal:cancel", false);
    }

    static void SetSub(UButton b, bool v) { if (b == null) return; b.SetVisibility(v ? ESlateVisibility.Visible : ESlateVisibility.Collapsed); b.SetIsEnabled(v); b.IsFocusable = v; }

    void OpenComparePanel(int idx)
    {
        if (BlockedBack()) return;
        var m = FindMod();
        modalReturnKey = (mainNav != null && !string.IsNullOrEmpty(mainNav.FocusedKey)) ? mainNav.FocusedKey : "util:compare";
        activeModal = "compare";
        inlineTitle?.SetText("局内装备与强化卡对比");
        inlineBody?.SetText(m != null ? m.GetEquipmentCompareText(idx) : "当前无对比数据");
        inlineInfoBox?.SetVisibility(ESlateVisibility.Visible);
        ConfigModal(true);
    }

    void OpenExitConfirmPanel()
    {
        if (BlockedBack()) return;
        var m = FindMod();
        modalReturnKey = (mainNav != null && !string.IsNullOrEmpty(mainNav.FocusedKey)) ? mainNav.FocusedKey : "exit";
        activeModal = "exit";
        inlineTitle?.SetText("确认结束本次裂隙远征？");
        inlineBody?.SetText("确认后先传回主世界落点，确认落地后再清理本局裂隙物品并还原原装（绝不在裂隙内换装穿帮）。" + (m != null ? m.GetRewardSummaryText() : ""));
        inlineInfoBox?.SetVisibility(ESlateVisibility.Visible);
        ConfigModal(false);
    }

    public void CloseModal()
    {
        if (string.IsNullOrEmpty(activeModal)) return;
        activeModal = ""; modalBackCount++;
        double now = World.RealTime(this); backConsumeAt = now; backConsumeUntil = now + 0.18;
        modalNav?.SetLayerInteractive(false);
        inlineInfoBox?.SetVisibility(ESlateVisibility.Collapsed);
        mainNav?.FocusKeyImmediate(World.PlayerController(this), string.IsNullOrEmpty(modalReturnKey) ? (claimedAtBuild ? "door:0" : "card:0") : modalReturnKey, false);
    }

    void UpdateCompare(int idx) { if (activeModal == "compare") { var m = FindMod(); inlineBody?.SetText(m != null ? m.GetEquipmentCompareText(idx) : ""); } }
    void ClickMC1() { UpdateCompare(1); } void ClickMC2() { UpdateCompare(2); } void ClickMC3() { UpdateCompare(3); } void ClickMCancel() { CloseModal(); }
    void ClickModalConfirmExit() { if (activeModal != "exit") return; double now = World.RealTime(this); if (leavingUntil > 0.0 && now < leavingUntil) return; leavingUntil = now + 0.35; activeModal = ""; var m = FindMod(); Close(); m?.OnButtonPressed("ExitRift"); }
    void ClickCard1() { if (!CanAcceptMain("card:0", false)) return; var m = FindMod(); if (m != null) { m.OnButtonPressed("PickCard1"); RefreshAllInPlace("door:0"); } }
    void ClickCard2() { if (!CanAcceptMain("card:1", false)) return; var m = FindMod(); if (m != null) { m.OnButtonPressed("PickCard2"); RefreshAllInPlace("door:0"); } }
    void ClickCard3() { if (!CanAcceptMain("card:2", false)) return; var m = FindMod(); if (m != null) { m.OnButtonPressed("PickCard3"); RefreshAllInPlace("door:0"); } }
    void ClickSkip() { if (!CanAcceptMain("util:skip", false)) return; var m = FindMod(); if (m != null) { m.OnButtonPressed("SkipCards"); RefreshAllInPlace("door:0"); } }
    void ClickReroll() { if (!CanAcceptMain("util:reroll", false)) return; var m = FindMod(); if (m != null) { m.OnButtonPressed("RerollCards"); RefreshAllInPlace("card:0"); } }
    void ClickBandage() { if (!CanAcceptMain("util:bandage", false)) return; var m = FindMod(); if (m != null) { m.OnButtonPressed("MerchantBandage"); RefreshAllInPlace("util:bandage"); } }
    void ClickImprove() { if (!CanAcceptMain("util:improve", false)) return; var m = FindMod(); if (m != null) { m.OnButtonPressed("MerchantImprove"); RefreshAllInPlace("util:improve"); } }
    void ClickEquipWolf() { if (!CanAcceptMain("util:wolf", false)) return; var m = FindMod(); if (m != null) { m.OnButtonPressed("MerchantPetWolf"); RefreshAllInPlace("util:wolf"); } }
    void ClickEquipGolem() { if (!CanAcceptMain("util:golem", false)) return; var m = FindMod(); if (m != null) { m.OnButtonPressed("MerchantPetGolem"); RefreshAllInPlace("util:golem"); } }
    void ClickOpenCompare() { if (!CanAcceptMain("util:compare", false)) return; OpenComparePanel(claimedAtBuild ? 0 : 1); }
    void ClickGoLeft() { if (!CanAcceptMain("door:0", true)) return; var m = FindMod(); Close(); m?.ProceedFromRewardMenu(0); }
    void ClickGoRight() { if (!CanAcceptMain("door:1", true)) return; var m = FindMod(); Close(); m?.ProceedFromRewardMenu(1); }
    void ClickExit() { if (!CanAcceptMain("exit", false)) return; OpenExitConfirmPanel(); }
    void HC1() { mainNav?.NotifyHovered("card:0", World.PlayerController(this), false); } void HC2() { mainNav?.NotifyHovered("card:1", World.PlayerController(this), false); } void HC3() { mainNav?.NotifyHovered("card:2", World.PlayerController(this), false); }
    void HRr() { mainNav?.NotifyHovered("util:reroll", World.PlayerController(this), false); } void HSk() { mainNav?.NotifyHovered("util:skip", World.PlayerController(this), false); } void HBa() { mainNav?.NotifyHovered("util:bandage", World.PlayerController(this), false); }
    void HIm() { mainNav?.NotifyHovered("util:improve", World.PlayerController(this), false); } void HWo() { mainNav?.NotifyHovered("util:wolf", World.PlayerController(this), false); } void HGo() { mainNav?.NotifyHovered("util:golem", World.PlayerController(this), false); }
    void HCm() { mainNav?.NotifyHovered("util:compare", World.PlayerController(this), false); } void HDL() { mainNav?.NotifyHovered("door:0", World.PlayerController(this), false); } void HDR() { mainNav?.NotifyHovered("door:1", World.PlayerController(this), false); }
    void HEx() { mainNav?.NotifyHovered("exit", World.PlayerController(this), false); } void HMC1() { modalNav?.NotifyHovered("modal:cmp1", World.PlayerController(this), false); } void HMC2() { modalNav?.NotifyHovered("modal:cmp2", World.PlayerController(this), false); }
    void HMC3() { modalNav?.NotifyHovered("modal:cmp3", World.PlayerController(this), false); } void HMCan() { modalNav?.NotifyHovered("modal:cancel", World.PlayerController(this), false); } void HMCfm() { modalNav?.NotifyHovered("modal:confirm", World.PlayerController(this), false); }
}

/// <summary>0.5.0 Independent Control Hub (F8 / L3 / View) with Restore Audio + 2-Step Clean Test Bag to Plain Sword.</summary>
public class RiftControlMenu : RiftMenuBase
{
    public const float PanelWidth = 1480f;
    RiftPadNav mainNav;
    UTextBlock statusText, lblEndless, lblHudDebug, lblMute, lblExit, lblCleanBag;
    bool exitConfirmArmed, cleanBagConfirmArmed;
    double leavingUntil, lastActionAt;

    public RiftPadNav MainNav { get { return mainNav; } }
    protected override RiftPadNav ActiveNav() { return mainNav; }
    protected override bool RememberTopRow() { return false; }
    protected override void OnBackAction() { CloseHub(); }

    public void EnsureFocus(APlayerController pc)
    {
        if (leavingUntil > 0.0 && World.RealTime(this) < leavingUntil) return;
        mainNav?.EnsureFocus(pc, "hub:loadout", false);
    }

    protected override UWidget BP_GetDesiredFocusTarget()
    {
        if (mainNav != null) { var b = mainNav.GetDesiredFocusButton("hub:loadout"); if (b != null) return b; }
        return this;
    }

    protected override void TriggerFocusedKey(string key)
    {
        if (key == "hub:loadout") ClickLoadout();
        else if (key == "hub:direct") ClickDirect();
        else if (key == "hub:reward") ClickReward();
        else if (key == "hub:endless") ClickEndless();
        else if (key == "hub:hud") ClickHud();
        else if (key == "hub:mute") ClickMute();
        else if (key == "hub:audio") ClickRestoreAudio();
        else if (key == "hub:cleanbag") ClickCleanBag();
        else if (key == "hub:exit") ClickExit();
        else if (key == "hub:stop") ClickStop();
        else if (key == "hub:close") CloseHub();
    }

    protected override UWidget Build(UWidgetTree tree)
    {
        exitConfirmArmed = false; cleanBagConfirmArmed = false; leavingUntil = -10.0; lastActionAt = -10.0;
        mainNav = UGameplayStatics.SpawnObject(Unreal.ClassOf<RiftPadNav>(), this) as RiftPadNav; mainNav?.Reset();
        var mod = FindMod();
        var col = Ui.Column(tree);
        if (col == null) return null;
        float tw = PanelWidth - 96f;

        var hRow = Ui.Row(tree);
        AddH(hRow, Ui.Text(tree, "《无尽裂隙》控制中心（0.5.0）", 34, Ui.Color(0.94f, 0.80f, 1f, 1f)), 40f);
        var bTopX = WithSounds(Ui.Button(tree, "✕ 关闭（Esc / B）", 21));
        if (bTopX != null) { bTopX.SetBackgroundColor(Ui.Color(0.46f, 0.16f, 0.18f, 1f)); bTopX.OnClicked += CloseHub; AddH(hRow, WrapBox(tree, bTopX, 290f), 0f); }
        AddV(col, hRow, 8f, EHorizontalAlignment.HAlign_Center);
        AddV(col, WrapText(tree, "随时按 [F8] 或手柄 [L3 / 视图键] 开关 · 十字键/摇杆选按钮 · A 确认 · B/Esc 关闭", 18, Ui.Color(0.70f, 0.95f, 0.88f, 1f), tw, ETextJustify.Center), 8f, EHorizontalAlignment.HAlign_Fill);

        statusText = WrapText(tree, (mod != null ? mod.GetControlSummaryText() : "") + "\n" + (mod != null ? mod.GetLightControlDiagLine() : ""), 19, Ui.Color(0.92f, 0.96f, 1f, 1f), tw - 40f, ETextJustify.Center);
        AddV(col, Ui.Panel(tree, statusText, Ui.Color(0.06f, 0.08f, 0.16f, 0.96f), 14f), 16f, EHorizontalAlignment.HAlign_Fill);

        bool canEnter = mod == null || mod.CanEnterRiftFromControl();
        bool canRew = mod != null && mod.CanOpenRewardMenuFromControl();
        bool canExit = mod != null && mod.CanExitRiftFromControl();
        bool canStop = mod != null && mod.CanStopRiftFromControl();

        var r0 = Ui.Row(tree);
        var bLoad = WithSounds(Ui.Button(tree, "▶ 选流派进入裂隙", 22)); if (bLoad != null) { bLoad.OnClicked += ClickLoadout; bLoad.OnHovered += HLo; mainNav?.Add("hub:loadout", bLoad, 0, 0, canEnter, Ui.Color(0.18f, 0.48f, 0.34f, 1f)); AddH(r0, WrapBox(tree, bLoad, 430f), 16f); }
        var bDir = WithSounds(Ui.Button(tree, "⚡ 复制自带装备直入", 22)); if (bDir != null) { bDir.OnClicked += ClickDirect; bDir.OnHovered += HDi; mainNav?.Add("hub:direct", bDir, 0, 1, canEnter, Ui.Color(0.20f, 0.36f, 0.56f, 1f)); AddH(r0, WrapBox(tree, bDir, 430f), 16f); }
        var bRew = WithSounds(Ui.Button(tree, "✦ 打开过关选卡 / 选门", 22)); if (bRew != null) { bRew.OnClicked += ClickReward; bRew.OnHovered += HRe; mainNav?.Add("hub:reward", bRew, 0, 2, canRew, Ui.Color(0.42f, 0.24f, 0.54f, 1f)); AddH(r0, WrapBox(tree, bRew, 430f), 0f); }
        AddV(col, r0, 14f, EHorizontalAlignment.HAlign_Center);

        var r1 = Ui.Row(tree);
        var bEnd = LabeledBtn(tree, "无尽循环：" + (mod != null && mod.IsEndlessModeEnabled() ? "已开启" : "已关闭"), 20, Ui.Color(0.24f, 0.26f, 0.44f, 1f), out lblEndless);
        if (bEnd != null) { bEnd.OnClicked += ClickEndless; bEnd.OnHovered += HEn; mainNav?.Add("hub:endless", bEnd, 1, 0, true, Ui.Color(0.24f, 0.26f, 0.44f, 1f)); AddH(r1, WrapBox(tree, bEnd, 430f), 16f); }
        var bHud = LabeledBtn(tree, "HUD 调试：" + (mod != null && mod.IsHudDebugEnabled() ? "显示" : "隐藏"), 20, Ui.Color(0.22f, 0.30f, 0.42f, 1f), out lblHudDebug);
        if (bHud != null) { bHud.OnClicked += ClickHud; bHud.OnHovered += HHu; mainNav?.Add("hub:hud", bHud, 1, 1, true, Ui.Color(0.22f, 0.30f, 0.42f, 1f)); AddH(r1, WrapBox(tree, bHud, 430f), 16f); }
        var bMut = LabeledBtn(tree, "裂隙反馈音：" + (mod != null && mod.IsFeedbackMuted() ? "静音" : "开启"), 20, Ui.Color(0.28f, 0.26f, 0.36f, 1f), out lblMute);
        if (bMut != null) { bMut.OnClicked += ClickMute; bMut.OnHovered += HMu; mainNav?.Add("hub:mute", bMut, 1, 2, true, Ui.Color(0.28f, 0.26f, 0.36f, 1f)); AddH(r1, WrapBox(tree, bMut, 430f), 0f); }
        AddV(col, r1, 14f, EHorizontalAlignment.HAlign_Center);

        var r2 = Ui.Row(tree);
        var bAud = WithSounds(Ui.Button(tree, "🔊 恢复游戏正常音量", 20));
        if (bAud != null) { bAud.OnClicked += ClickRestoreAudio; bAud.OnHovered += HAu; mainNav?.Add("hub:audio", bAud, 2, 0, true, Ui.Color(0.16f, 0.40f, 0.46f, 1f)); AddH(r2, WrapBox(tree, bAud, 430f), 16f); }
        var bCln = LabeledBtn(tree, "🧹 清理测试背包（仅留普通剑）", 20, Ui.Color(0.54f, 0.30f, 0.10f, 1f), out lblCleanBag);
        if (bCln != null) { bCln.OnClicked += ClickCleanBag; bCln.OnHovered += HCl; mainNav?.Add("hub:cleanbag", bCln, 2, 1, canEnter, Ui.Color(0.54f, 0.30f, 0.10f, 1f)); AddH(r2, WrapBox(tree, bCln, 430f), 16f); }
        var bEx = LabeledBtn(tree, "安全退出裂隙并回主世界", 20, Ui.Color(0.42f, 0.16f, 0.18f, 1f), out lblExit);
        if (bEx != null) { bEx.OnClicked += ClickExit; bEx.OnHovered += HEx; mainNav?.Add("hub:exit", bEx, 2, 2, canExit, Ui.Color(0.42f, 0.16f, 0.18f, 1f)); AddH(r2, WrapBox(tree, bEx, 430f), 0f); }
        AddV(col, r2, 14f, EHorizontalAlignment.HAlign_Center);

        var r3 = Ui.Row(tree);
        var bStp = WithSounds(Ui.Button(tree, "停止当前测试会话", 20));
        if (bStp != null) { bStp.OnClicked += ClickStop; bStp.OnHovered += HSt; mainNav?.Add("hub:stop", bStp, 3, 0, canStop, Ui.Color(0.32f, 0.22f, 0.16f, 1f)); AddH(r3, WrapBox(tree, bStp, 430f), 16f); }
        var bCls = WithSounds(Ui.Button(tree, "关闭返回游戏（B / Esc / F8）", 20));
        if (bCls != null) { bCls.OnClicked += CloseHub; bCls.OnHovered += HCx; mainNav?.Add("hub:close", bCls, 3, 1, true, Ui.Color(0.18f, 0.30f, 0.38f, 1f)); AddH(r3, WrapBox(tree, bCls, 430f), 0f); }
        AddV(col, r3, 4f, EHorizontalAlignment.HAlign_Center);

        if (mainNav != null) { mainNav.BuildGridNavigation(false); mainNav.GetDesiredFocusButton(canEnter ? "hub:loadout" : (canRew ? "hub:reward" : "hub:close")); }
        return Ui.Center(tree, Ui.Panel(tree, col, Ui.Color(0.03f, 0.03f, 0.08f, 0.96f), 24f), PanelWidth);
    }

    bool CanAct(string key, bool commits)
    {
        double now = World.RealTime(this);
        if (leavingUntil > 0.0 && now < leavingUntil) return false;
        if (mainNav != null && !mainNav.IsKeyEnabled(key)) return false;
        if (!commits && lastActionAt > 0.0 && now > lastActionAt && (now - lastActionAt) < 0.14) return false;
        lastActionAt = now;
        if (commits) leavingUntil = now + 0.35;
        return true;
    }

    void Refresh(ModActor m, string focus)
    {
        if (m == null) return;
        statusText?.SetText(m.GetControlSummaryText() + "\n" + m.GetLightControlDiagLine());
        lblEndless?.SetText("无尽循环：" + (m.IsEndlessModeEnabled() ? "已开启" : "已关闭"));
        lblHudDebug?.SetText("HUD 调试：" + (m.IsHudDebugEnabled() ? "显示" : "隐藏"));
        lblMute?.SetText("裂隙反馈音：" + (m.IsFeedbackMuted() ? "静音" : "开启"));
        mainNav?.FocusKeyImmediate(World.PlayerController(this), focus, false);
    }

    void CloseHub() { var m = FindMod(); Close(); m?.NotifyControlMenuClosed(); }
    void ClickLoadout() { if (!CanAct("hub:loadout", true)) return; var m = FindMod(); Close(); m?.OpenLoadoutFromControl(); }
    void ClickDirect() { if (!CanAct("hub:direct", true)) return; var m = FindMod(); Close(); m?.DirectEnterFromControl(); }
    void ClickReward() { if (!CanAct("hub:reward", true)) return; var m = FindMod(); Close(); m?.OpenRewardFromControl(); }
    void ClickEndless() { if (!CanAct("hub:endless", false)) return; var m = FindMod(); if (m != null) { m.OnButtonPressed("ToggleEndlessMode"); Refresh(m, "hub:endless"); } }
    void ClickHud() { if (!CanAct("hub:hud", false)) return; var m = FindMod(); if (m != null) { m.OnButtonPressed("ToggleHudDebug"); Refresh(m, "hub:hud"); } }
    void ClickMute() { if (!CanAct("hub:mute", false)) return; var m = FindMod(); if (m != null) { m.OnButtonPressed("ToggleFeedbackMute"); Refresh(m, "hub:mute"); } }
    void ClickRestoreAudio() { if (!CanAct("hub:audio", false)) return; var m = FindMod(); if (m != null) { m.RestoreGameAudioFromControl(); Refresh(m, "hub:audio"); } }
    void ClickCleanBag()
    {
        if (!CanAct("hub:cleanbag", false)) return;
        if (!cleanBagConfirmArmed)
        {
            cleanBagConfirmArmed = true;
            lblCleanBag?.SetText("⚠️ 再次点击确认：清包仅留普通剑");
            mainNav?.SetNormalColor("hub:cleanbag", Ui.Color(0.76f, 0.22f, 0.14f, 1f));
            statusText?.SetText("【二次确认】仅限测试角色！再次点击将删除所有上锁/残留装备，仅保留一把普通剑（SW.Item.Sword）。");
            return;
        }
        cleanBagConfirmArmed = false;
        lblCleanBag?.SetText("🧹 清理测试背包（仅留普通剑）");
        mainNav?.SetNormalColor("hub:cleanbag", Ui.Color(0.54f, 0.30f, 0.10f, 1f));
        var m = FindMod();
        if (m != null) { m.ResetTestCharacterFromControl(); Refresh(m, "hub:loadout"); }
    }
    void ClickExit()
    {
        if (!CanAct("hub:exit", false)) return;
        if (!exitConfirmArmed)
        {
            exitConfirmArmed = true;
            lblExit?.SetText("⚠️ 再次点击确认回城");
            mainNav?.SetNormalColor("hub:exit", Ui.Color(0.72f, 0.16f, 0.16f, 1f));
            return;
        }
        leavingUntil = World.RealTime(this) + 0.35;
        var m = FindMod(); Close(); m?.OnButtonPressed("ExitRift");
    }
    void ClickStop() { if (!CanAct("hub:stop", true)) return; var m = FindMod(); Close(); m?.OnButtonPressed("BossStop"); }
    void HLo() { mainNav?.NotifyHovered("hub:loadout", World.PlayerController(this), false); } void HDi() { mainNav?.NotifyHovered("hub:direct", World.PlayerController(this), false); }
    void HRe() { mainNav?.NotifyHovered("hub:reward", World.PlayerController(this), false); } void HEn() { mainNav?.NotifyHovered("hub:endless", World.PlayerController(this), false); }
    void HHu() { mainNav?.NotifyHovered("hub:hud", World.PlayerController(this), false); } void HMu() { mainNav?.NotifyHovered("hub:mute", World.PlayerController(this), false); }
    void HAu() { mainNav?.NotifyHovered("hub:audio", World.PlayerController(this), false); } void HCl() { mainNav?.NotifyHovered("hub:cleanbag", World.PlayerController(this), false); }
    void HEx() { mainNav?.NotifyHovered("hub:exit", World.PlayerController(this), false); } void HSt() { mainNav?.NotifyHovered("hub:stop", World.PlayerController(this), false); }
    void HCx() { mainNav?.NotifyHovered("hub:close", World.PlayerController(this), false); }
}
