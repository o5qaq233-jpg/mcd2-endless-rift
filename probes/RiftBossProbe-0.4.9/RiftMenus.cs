using NeoRune;
using System.Collections.Generic;
using UE.CoreUObject;
using UE.Engine;
using UE.Slate;
using UE.SlateCore;
using UE.UMG;

namespace RiftBossProbe;

/// <summary>
/// Unified 2D Grid Gamepad Focus Navigator for Endless Rift (045 / 046 / 047 + External Control Hub).
/// Strictly obeys NeoRune UObject constraints: no field initializers, lazy list init, no Action parameters, no empty FName.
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
        keys.Clear();
        buttons.Clear();
        rows.Clear();
        cols.Clear();
        enabledFlags.Clear();
        normalColors.Clear();
        focusedKey = "";
        lastRowZeroKey = "";
        layerInteractive = true;
    }

    public int FocusRecoverCount { get { return focusRecoverCount; } }
    public int NavBuildCount { get { return navBuildCount; } }
    public string FocusedKey { get { EnsureInit(); return focusedKey; } }

    public int Count
    {
        get { EnsureInit(); return keys.Count; }
    }

    public int EnabledCount
    {
        get
        {
            EnsureInit();
            int c = 0;
            for (int i = 0; i < enabledFlags.Count; i++)
            {
                if (enabledFlags[i]) c++;
            }
            return c;
        }
    }

    public void Add(string key, UButton btn, int row, int col, bool enabled, FLinearColor normalCol)
    {
        EnsureInit();
        if (btn == null || string.IsNullOrEmpty(key)) return;
        keys.Add(key);
        buttons.Add(btn);
        rows.Add(row);
        cols.Add(col);
        enabledFlags.Add(enabled);
        normalColors.Add(normalCol);
        ApplyButtonInteractiveState(keys.Count - 1);
    }

    public void SetEnabled(string key, bool enabled)
    {
        EnsureInit();
        int idx = IndexOfKey(key);
        if (idx < 0) return;
        enabledFlags[idx] = enabled;
        ApplyButtonInteractiveState(idx);
    }

    public void SetNormalColor(string key, FLinearColor col)
    {
        EnsureInit();
        int idx = IndexOfKey(key);
        if (idx < 0) return;
        normalColors[idx] = col;
        RefreshVisualHighlights();
    }

    public bool IsKeyEnabled(string key)
    {
        EnsureInit();
        int idx = IndexOfKey(key);
        return idx >= 0 && enabledFlags[idx];
    }

    public UButton GetButton(string key)
    {
        EnsureInit();
        int idx = IndexOfKey(key);
        return idx >= 0 ? buttons[idx] : null;
    }

    public void SetLayerInteractive(bool interactive)
    {
        EnsureInit();
        layerInteractive = interactive;
        for (int i = 0; i < buttons.Count; i++)
        {
            ApplyButtonInteractiveState(i);
        }
        if (interactive)
        {
            BuildGridNavigation(false);
        }
    }

    void ApplyButtonInteractiveState(int i)
    {
        if (i < 0 || i >= buttons.Count) return;
        var btn = buttons[i];
        if (btn == null) return;
        bool active = layerInteractive && enabledFlags[i];
        btn.SetIsEnabled(active);
        btn.IsFocusable = active;
        if (!enabledFlags[i])
        {
            btn.SetBackgroundColor(Ui.Color(0.11f, 0.11f, 0.14f, 0.72f));
        }
        else
        {
            btn.SetBackgroundColor(normalColors[i]);
        }
    }

    int IndexOfKey(string key)
    {
        if (string.IsNullOrEmpty(key)) return -1;
        for (int i = 0; i < keys.Count; i++)
        {
            if (keys[i] == key) return i;
        }
        return -1;
    }

    public void BuildGridNavigation(bool rememberTopRowReturn)
    {
        EnsureInit();
        navBuildCount++;
        if (!layerInteractive) return;

        var activeRows = new List<int>();
        for (int i = 0; i < buttons.Count; i++)
        {
            if (!enabledFlags[i]) continue;
            int r = rows[i];
            bool exists = false;
            for (int j = 0; j < activeRows.Count; j++)
            {
                if (activeRows[j] == r) { exists = true; break; }
            }
            if (!exists) activeRows.Add(r);
        }
        for (int a = 0; a < activeRows.Count; a++)
        {
            for (int b = a + 1; b < activeRows.Count; b++)
            {
                if (activeRows[b] < activeRows[a])
                {
                    int tmp = activeRows[a];
                    activeRows[a] = activeRows[b];
                    activeRows[b] = tmp;
                }
            }
        }
        if (activeRows.Count == 0) return;

        for (int ri = 0; ri < activeRows.Count; ri++)
        {
            var cur = GetSortedEnabledIndicesInRow(activeRows[ri]);
            var upRow = GetSortedEnabledIndicesInRow(activeRows[(ri + activeRows.Count - 1) % activeRows.Count]);
            var downRow = GetSortedEnabledIndicesInRow(activeRows[(ri + 1) % activeRows.Count]);
            int n = cur.Count;
            for (int ci = 0; ci < n; ci++)
            {
                int idx = cur[ci];
                var btn = buttons[idx];
                if (btn == null) continue;
                btn.IsFocusable = true;

                var leftBtn = buttons[cur[(ci + n - 1) % n]];
                var rightBtn = buttons[cur[(ci + 1) % n]];
                btn.SetNavigationRuleExplicit(EUINavigation.Left, leftBtn);
                btn.SetNavigationRuleExplicit(EUINavigation.Right, rightBtn);

                int upTargetIdx = MapColumn(ci, n, upRow);
                int downTargetIdx = MapColumn(ci, n, downRow);

                if (rememberTopRowReturn && activeRows.Count == 2 && ri == 1 && !string.IsNullOrEmpty(lastRowZeroKey))
                {
                    int memIdx = IndexOfKey(lastRowZeroKey);
                    if (memIdx >= 0 && enabledFlags[memIdx] && rows[memIdx] == activeRows[0])
                    {
                        upTargetIdx = memIdx;
                        downTargetIdx = memIdx;
                    }
                }

                btn.SetNavigationRuleExplicit(EUINavigation.Up, buttons[upTargetIdx]);
                btn.SetNavigationRuleExplicit(EUINavigation.Down, buttons[downTargetIdx]);
            }
        }
    }

    List<int> GetSortedEnabledIndicesInRow(int targetRow)
    {
        var list = new List<int>();
        for (int i = 0; i < buttons.Count; i++)
        {
            if (enabledFlags[i] && rows[i] == targetRow) list.Add(i);
        }
        for (int a = 0; a < list.Count; a++)
        {
            for (int b = a + 1; b < list.Count; b++)
            {
                if (cols[list[b]] < cols[list[a]])
                {
                    int tmp = list[a];
                    list[a] = list[b];
                    list[b] = tmp;
                }
            }
        }
        return list;
    }

    int MapColumn(int ci, int rowLen, List<int> destRow)
    {
        if (destRow.Count == 1) return destRow[0];
        if (rowLen <= 1) return destRow[0];
        int mapped = (ci * (destRow.Count - 1) + (rowLen - 1) / 2) / (rowLen - 1);
        if (mapped < 0) mapped = 0;
        if (mapped >= destRow.Count) mapped = destRow.Count - 1;
        return destRow[mapped];
    }

    public string ResolveValidKey(string preferredKey)
    {
        return ResolveKeyOrder(preferredKey, focusedKey);
    }

    public string ResolveRecoverKey(string fallbackKey)
    {
        return ResolveKeyOrder(focusedKey, fallbackKey);
    }

    string ResolveKeyOrder(string primaryKey, string secondaryKey)
    {
        EnsureInit();
        if (IsKeyEnabled(primaryKey)) return primaryKey;

        if (!string.IsNullOrEmpty(primaryKey))
        {
            int colon = primaryKey.IndexOf(':');
            if (colon > 0)
            {
                string prefix = primaryKey.Substring(0, colon + 1);
                for (int i = 0; i < keys.Count; i++)
                {
                    if (enabledFlags[i] && keys[i].StartsWith(prefix)) return keys[i];
                }
            }
        }

        if (IsKeyEnabled(secondaryKey)) return secondaryKey;

        if (!string.IsNullOrEmpty(secondaryKey))
        {
            int colon = secondaryKey.IndexOf(':');
            if (colon > 0)
            {
                string prefix = secondaryKey.Substring(0, colon + 1);
                for (int i = 0; i < keys.Count; i++)
                {
                    if (enabledFlags[i] && keys[i].StartsWith(prefix)) return keys[i];
                }
            }
        }

        int bestIdx = -1;
        for (int i = 0; i < keys.Count; i++)
        {
            if (!enabledFlags[i]) continue;
            if (bestIdx < 0 || rows[i] < rows[bestIdx] || (rows[i] == rows[bestIdx] && cols[i] < cols[bestIdx]))
            {
                bestIdx = i;
            }
        }
        return bestIdx >= 0 ? keys[bestIdx] : "";
    }

    public UButton GetDesiredFocusButton(string preferredKey)
    {
        EnsureInit();
        if (!layerInteractive) return null;
        string resolved = ResolveValidKey(preferredKey);
        if (string.IsNullOrEmpty(resolved)) return null;
        focusedKey = resolved;
        int idx = IndexOfKey(resolved);
        if (idx >= 0 && rows[idx] == 0) lastRowZeroKey = resolved;
        RefreshVisualHighlights();
        return idx >= 0 ? buttons[idx] : null;
    }

    public void EnsureFocus(APlayerController pc, string fallbackKey, bool rememberTopRowReturn)
    {
        EnsureInit();
        if (!layerInteractive || pc == null || buttons.Count == 0) return;

        for (int i = 0; i < buttons.Count; i++)
        {
            if (!enabledFlags[i] || buttons[i] == null) continue;
            if (buttons[i].HasUserFocus(pc))
            {
                bool changed = focusedKey != keys[i];
                focusedKey = keys[i];
                if (rows[i] == 0 && lastRowZeroKey != keys[i])
                {
                    lastRowZeroKey = keys[i];
                    if (rememberTopRowReturn) BuildGridNavigation(true);
                }
                if (changed) RefreshVisualHighlights();
                return;
            }
        }

        string targetKey = ResolveRecoverKey(fallbackKey);
        int tIdx = IndexOfKey(targetKey);
        if (tIdx >= 0 && buttons[tIdx] != null)
        {
            focusedKey = targetKey;
            if (rows[tIdx] == 0) lastRowZeroKey = targetKey;
            buttons[tIdx].SetUserFocus(pc);
            focusRecoverCount++;
            if (rememberTopRowReturn) BuildGridNavigation(true);
            RefreshVisualHighlights();
        }
    }

    public void FocusKeyImmediate(APlayerController pc, string targetKey, bool rememberTopRowReturn)
    {
        EnsureInit();
        if (!layerInteractive || buttons.Count == 0) return;
        string resolved = ResolveValidKey(targetKey);
        int idx = IndexOfKey(resolved);
        if (idx < 0 || buttons[idx] == null) return;
        focusedKey = resolved;
        if (rows[idx] == 0) lastRowZeroKey = resolved;
        if (pc != null) buttons[idx].SetUserFocus(pc);
        if (rememberTopRowReturn) BuildGridNavigation(true);
        RefreshVisualHighlights();
    }

    public void NotifyHovered(string key, APlayerController pc, bool rememberTopRowReturn)
    {
        EnsureInit();
        if (!layerInteractive) return;
        int idx = IndexOfKey(key);
        if (idx < 0 || !enabledFlags[idx]) return;
        focusedKey = key;
        if (rows[idx] == 0)
        {
            lastRowZeroKey = key;
            if (rememberTopRowReturn) BuildGridNavigation(true);
        }
        if (pc != null && buttons[idx] != null && !buttons[idx].HasUserFocus(pc))
        {
            buttons[idx].SetUserFocus(pc);
        }
        RefreshVisualHighlights();
    }

    public void RefreshVisualHighlights()
    {
        EnsureInit();
        for (int i = 0; i < buttons.Count; i++)
        {
            var btn = buttons[i];
            if (btn == null) continue;
            if (!enabledFlags[i])
            {
                btn.SetBackgroundColor(Ui.Color(0.11f, 0.11f, 0.14f, 0.72f));
                continue;
            }
            if (layerInteractive && keys[i] == focusedKey)
            {
                var c = normalColors[i];
                float r = c.R + (1.0f - c.R) * 0.45f;
                float g = c.G + (1.0f - c.G) * 0.45f;
                float b = c.B + (1.0f - c.B) * 0.30f;
                btn.SetBackgroundColor(Ui.Color(r, g, b, 1.0f));
            }
            else
            {
                btn.SetBackgroundColor(normalColors[i]);
            }
        }
    }
}

/// <summary>
/// 045 Enlarged Horizontal Card-Tile Loadout Selection Screen (5 cards left-to-right + Cancel).
/// Full gamepad navigation, BP_GetDesiredFocusTarget, unconditional B/Esc safe cancel, repeat/double-confirm guard.
/// </summary>
public class RiftLoadoutMenu : ModMenu
{
    public const float PanelWidth = 1580f;
    public const float CardWidth = 286f;
    public const float CardHeight = 420f;

    RiftPadNav nav;
    double commitBlockedUntil;
    int duplicateBlockedCount;

    public int DuplicateBlockedCount { get { return duplicateBlockedCount; } }
    public RiftPadNav PadNav { get { return nav; } }

    public void EnsureFocus(APlayerController pc)
    {
        if (nav == null) return;
        double now = World.RealTime(this);
        if (commitBlockedUntil > 0.0 && now < commitBlockedUntil) return;
        nav.EnsureFocus(pc, "preset:vanguard", true);
    }

    protected override UWidget BP_GetDesiredFocusTarget()
    {
        if (nav != null)
        {
            var target = nav.GetDesiredFocusButton("preset:vanguard");
            if (target != null) return target;
        }
        return this;
    }

    protected override bool BP_OnHandleBackAction()
    {
        CancelMenu();
        return true;
    }

    public override FEventReply OnPreviewKeyDown(FGeometry MyGeometry, FKeyEvent InKeyEvent)
    {
        var key = UKismetInputLibrary.GetKey(InKeyEvent).KeyName;
        if (key == "Escape" || key == "Gamepad_FaceButton_Right")
        {
            if (UKismetInputLibrary.InputEvent_IsRepeat(UWidgetBlueprintLibrary.GetInputEventFromKeyEvent(InKeyEvent)))
            {
                duplicateBlockedCount++;
                return UWidgetBlueprintLibrary.Handled();
            }
            CancelMenu();
            return UWidgetBlueprintLibrary.Handled();
        }
        return UWidgetBlueprintLibrary.Unhandled();
    }

    public override FEventReply OnKeyDown(FGeometry MyGeometry, FKeyEvent InKeyEvent)
    {
        var key = UKismetInputLibrary.GetKey(InKeyEvent).KeyName;
        if (key == "Escape" || key == "Gamepad_FaceButton_Right")
        {
            if (UKismetInputLibrary.InputEvent_IsRepeat(UWidgetBlueprintLibrary.GetInputEventFromKeyEvent(InKeyEvent)))
            {
                duplicateBlockedCount++;
                return UWidgetBlueprintLibrary.Handled();
            }
            CancelMenu();
            return UWidgetBlueprintLibrary.Handled();
        }
        return UWidgetBlueprintLibrary.Unhandled();
    }

    ModActor FindMod()
    {
        List<AActor> list;
        UGameplayStatics.GetAllActorsOfClass(this, Unreal.ClassOf<ModActor>(), out list);
        if (list != null)
        {
            foreach (var a in list)
            {
                var m = a as ModActor;
                if (m != null && UKismetSystemLibrary.IsValid(m)) return m;
            }
        }
        return null;
    }

    UTextBlock MakeWrappedText(UWidgetTree tree, string text, int size, FLinearColor col, float wrapWidth, ETextJustify justify)
    {
        var tb = Ui.Text(tree, text, size, col);
        if (tb != null)
        {
            tb.SetAutoWrapText(true);
            tb.WrapTextAt = wrapWidth;
            tb.LineHeightPercentage = 1.18f;
            tb.SetJustification(justify);
        }
        return tb;
    }

    UWidget BuildLoadoutCard(
        UWidgetTree tree,
        string name,
        string roleTag,
        string weaponLine,
        string artifactLine,
        string growthLine,
        string buttonText,
        FLinearColor bgCol,
        FLinearColor accentCol,
        FLinearColor btnCol,
        out UButton outBtn)
    {
        outBtn = null;
        var inner = Ui.Column(tree);
        if (inner == null) return null;

        float textWrap = CardWidth - 44f;
        AddV(inner, MakeWrappedText(tree, roleTag, 18, accentCol, textWrap, ETextJustify.Center), 6f, EHorizontalAlignment.HAlign_Fill);
        AddV(inner, MakeWrappedText(tree, name, 28, Ui.Color(1f, 1f, 1f, 1f), textWrap, ETextJustify.Center), 14f, EHorizontalAlignment.HAlign_Fill);
        AddV(inner, MakeWrappedText(tree, weaponLine, 18, Ui.Color(0.90f, 0.93f, 0.98f, 1f), textWrap, ETextJustify.Left), 8f, EHorizontalAlignment.HAlign_Fill);
        AddV(inner, MakeWrappedText(tree, artifactLine, 18, Ui.Color(0.84f, 0.89f, 0.96f, 1f), textWrap, ETextJustify.Left), 8f, EHorizontalAlignment.HAlign_Fill);
        AddV(inner, MakeWrappedText(tree, growthLine, 17, Ui.Color(0.72f, 0.96f, 0.84f, 1f), textWrap, ETextJustify.Left), 20f, EHorizontalAlignment.HAlign_Fill);

        var btn = WithSounds(Ui.Button(tree, buttonText, 21));
        if (btn != null)
        {
            btn.SetBackgroundColor(btnCol);
            outBtn = btn;
            AddV(inner, btn, 0f, EHorizontalAlignment.HAlign_Fill);
        }

        var cardPanel = Ui.Panel(tree, inner, bgCol, 18f);
        var box = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
        if (box != null && cardPanel != null)
        {
            box.SetWidthOverride(CardWidth);
            box.SetHeightOverride(CardHeight);
            box.AddChild(cardPanel);
            return box;
        }
        return cardPanel;
    }

    protected override UWidget Build(UWidgetTree tree)
    {
        commitBlockedUntil = -10.0;
        duplicateBlockedCount = 0;

        nav = UGameplayStatics.SpawnObject(Unreal.ClassOf<RiftPadNav>(), this) as RiftPadNav;
        if (nav != null) nav.Reset();

        var mod = FindMod();
        var rootCol = Ui.Column(tree);
        if (rootCol == null) return null;

        string sub = mod != null ? mod.GetLoadoutSummaryText() : "0.4.9 测试版 · 十字键/摇杆导航 · A 确认 · B/Esc 取消";
        AddV(rootCol, MakeWrappedText(tree, "《无尽裂隙》选择开局流派卡牌（0.4.9）", 36, Ui.Color(0.94f, 0.80f, 1.0f, 1f), PanelWidth - 96f, ETextJustify.Center), 8f, EHorizontalAlignment.HAlign_Fill);
        AddV(rootCol, MakeWrappedText(tree, sub, 20, Ui.Color(0.85f, 0.90f, 0.98f, 1f), PanelWidth - 96f, ETextJustify.Center), 22f, EHorizontalAlignment.HAlign_Fill);

        var cardRow = Ui.Row(tree);
        if (cardRow != null)
        {
            var colVan = Ui.Color(0.60f, 0.19f, 0.16f, 1f);
            UButton bVan;
            AddH(cardRow, BuildLoadoutCard(
                tree, "破阵者", "近战基础起手 (3件)",
                "起手：单手斧 + 坚毅胸甲",
                "法器：死帽蘑菇",
                "成长：补重甲 / 大斧 / 铁傀儡",
                "选择【破阵者】",
                Ui.Color(0.24f, 0.08f, 0.08f, 0.96f),
                Ui.Color(1.0f, 0.56f, 0.48f, 1f),
                colVan,
                out bVan), 16f);
            if (bVan != null)
            {
                if (nav != null) nav.Add("preset:vanguard", bVan, 0, 0, true, colVan);
                bVan.OnClicked += PickVanguard;
                bVan.OnHovered += HoverVanguard;
            }

            var colRan = Ui.Color(0.16f, 0.46f, 0.26f, 1f);
            UButton bRan;
            AddH(cardRow, BuildLoadoutCard(
                tree, "巡林客", "远程基础起手 (3件)",
                "起手：基础长弓 + 拾荒胸甲",
                "法器：基础箭袋",
                "成长：补轻甲 / 雷箭 / 战狼",
                "选择【巡林客】",
                Ui.Color(0.08f, 0.22f, 0.13f, 0.96f),
                Ui.Color(0.46f, 0.94f, 0.62f, 1f),
                colRan,
                out bRan), 16f);
            if (bRan != null)
            {
                if (nav != null) nav.Add("preset:ranger", bRan, 0, 1, true, colRan);
                bRan.OnClicked += PickRanger;
                bRan.OnHovered += HoverRanger;
            }

            var colSto = Ui.Color(0.18f, 0.36f, 0.64f, 1f);
            UButton bSto;
            AddH(cardRow, BuildLoadoutCard(
                tree, "引雷师", "法术基础起手 (3件)",
                "起手：基础战杖 + 唤魔胸甲",
                "法器：雷霆杖",
                "成长：补法袍 / 暴雪杖 / 战狼",
                "选择【引雷师】",
                Ui.Color(0.08f, 0.15f, 0.28f, 0.96f),
                Ui.Color(0.50f, 0.80f, 1.0f, 1f),
                colSto,
                out bSto), 16f);
            if (bSto != null)
            {
                if (nav != null) nav.Add("preset:storm", bSto, 0, 2, true, colSto);
                bSto.OnClicked += PickStorm;
                bSto.OnHovered += HoverStorm;
            }

            var colKee = Ui.Color(0.50f, 0.36f, 0.12f, 1f);
            UButton bKee;
            AddH(cardRow, BuildLoadoutCard(
                tree, "兽群守望者", "召唤基础起手 (3件)",
                "起手：基础长戟 + 狼爪胸甲",
                "护符：战狼宠物护符",
                "成长：补狼甲 / 回血图腾 / 傀儡",
                "选择【守望者】",
                Ui.Color(0.23f, 0.17f, 0.07f, 0.96f),
                Ui.Color(1.0f, 0.82f, 0.42f, 1f),
                colKee,
                out bKee), 16f);
            if (bKee != null)
            {
                if (nav != null) nav.Add("preset:keeper", bKee, 0, 3, true, colKee);
                bKee.OnClicked += PickKeeper;
                bKee.OnHovered += HoverKeeper;
            }

            var colCop = Ui.Color(0.28f, 0.32f, 0.46f, 1f);
            UButton bCop;
            AddH(cardRow, BuildLoadoutCard(
                tree, "自带装备", "原装独立复制",
                "起手：复制主世界原装",
                "隔离：原装封存零改动",
                "成长：局内可补法器与护符",
                "复制并进入",
                Ui.Color(0.14f, 0.14f, 0.20f, 0.96f),
                Ui.Color(0.78f, 0.82f, 0.92f, 1f),
                colCop,
                out bCop), 0f);
            if (bCop != null)
            {
                if (nav != null) nav.Add("preset:copy", bCop, 0, 4, true, colCop);
                bCop.OnClicked += PickCopy;
                bCop.OnHovered += HoverCopy;
            }

            AddV(rootCol, cardRow, 28f, EHorizontalAlignment.HAlign_Center);
        }

        var colCancel = Ui.Color(0.18f, 0.18f, 0.25f, 1f);
        var bCancel = WithSounds(Ui.Button(tree, "暂不进入（Esc / 手柄 B 关闭）", 24));
        if (bCancel != null)
        {
            bCancel.SetBackgroundColor(colCancel);
            bCancel.OnClicked += CancelMenu;
            bCancel.OnHovered += HoverCancel;
            if (nav != null) nav.Add("cancel", bCancel, 1, 0, true, colCancel);
            var cancelBox = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
            if (cancelBox != null)
            {
                cancelBox.SetWidthOverride(480f);
                cancelBox.AddChild(bCancel);
                AddV(rootCol, cancelBox, 4f, EHorizontalAlignment.HAlign_Center);
            }
            else
            {
                AddV(rootCol, bCancel, 4f, EHorizontalAlignment.HAlign_Center);
            }
        }

        if (nav != null)
        {
            nav.BuildGridNavigation(true);
            nav.GetDesiredFocusButton("preset:vanguard");
        }

        var panel = Ui.Panel(tree, rootCol, Ui.Color(0.03f, 0.03f, 0.07f, 0.95f), 36f);
        return Ui.Center(tree, panel, PanelWidth);
    }

    void AddV(UVerticalBox col, UWidget child, float bottomPad, EHorizontalAlignment align)
    {
        if (col == null || child == null) return;
        var slot = col.AddChildToVerticalBox(child);
        if (slot != null)
        {
            slot.SetPadding(new FMargin { Left = 0f, Top = 0f, Right = 0f, Bottom = bottomPad });
            slot.SetHorizontalAlignment(align);
        }
    }

    void AddH(UHorizontalBox row, UWidget child, float rightPad)
    {
        if (row == null || child == null) return;
        var slot = row.AddChildToHorizontalBox(child);
        if (slot != null)
        {
            slot.SetPadding(new FMargin { Left = 0f, Top = 0f, Right = rightPad, Bottom = 0f });
            slot.SetVerticalAlignment(EVerticalAlignment.VAlign_Fill);
        }
    }

    bool TryBeginCommit()
    {
        double now = World.RealTime(this);
        if (commitBlockedUntil > 0.0 && (now == commitBlockedUntil - 0.35 || now < commitBlockedUntil))
        {
            duplicateBlockedCount++;
            return false;
        }
        commitBlockedUntil = now + 0.35;
        return true;
    }

    void HoverVanguard() { if (nav != null) nav.NotifyHovered("preset:vanguard", World.PlayerController(this), true); }
    void HoverRanger() { if (nav != null) nav.NotifyHovered("preset:ranger", World.PlayerController(this), true); }
    void HoverStorm() { if (nav != null) nav.NotifyHovered("preset:storm", World.PlayerController(this), true); }
    void HoverKeeper() { if (nav != null) nav.NotifyHovered("preset:keeper", World.PlayerController(this), true); }
    void HoverCopy() { if (nav != null) nav.NotifyHovered("preset:copy", World.PlayerController(this), true); }
    void HoverCancel() { if (nav != null) nav.NotifyHovered("cancel", World.PlayerController(this), true); }

    void PickVanguard() { if (!TryBeginCommit()) return; var m = FindMod(); Close(); if (m != null) m.ConfirmLoadoutFromUi("expedition", "vanguard"); }
    void PickRanger() { if (!TryBeginCommit()) return; var m = FindMod(); Close(); if (m != null) m.ConfirmLoadoutFromUi("expedition", "ranger"); }
    void PickStorm() { if (!TryBeginCommit()) return; var m = FindMod(); Close(); if (m != null) m.ConfirmLoadoutFromUi("expedition", "storm"); }
    void PickKeeper() { if (!TryBeginCommit()) return; var m = FindMod(); Close(); if (m != null) m.ConfirmLoadoutFromUi("expedition", "keeper"); }
    void PickCopy() { if (!TryBeginCommit()) return; var m = FindMod(); Close(); if (m != null) m.ConfirmLoadoutFromUi("hero", "copy"); }
    void CancelMenu() { var m = FindMod(); Close(); if (m != null) m.CancelLoadoutUi(); }
}

/// <summary>
/// 046 + 047 Vertical Card-Style Reward, Inline Equipment Comparison & Dynamic Route Door Selection Screen.
/// Uses tall vertical roguelike cards (370x400) with strict AutoWrapText + WrapTextAt to prevent text overflow.
/// </summary>
public class RiftRewardMenu : ModMenu
{
    public const float PanelWidth = 1460f;
    public const float RewardCardWidth = 370f;
    public const float RewardCardHeight = 400f;
    public const float DoorCardWidth = 600f;
    public const float DoorCardHeight = 136f;

    UTextBlock statusLine;
    UTextBlock armoryLineText;
    UTextBlock cardsHeaderText;
    UHorizontalBox cardsRowBox;
    UBorder claimedBannerBox;
    UTextBlock claimedBannerText;
    UTextBlock cardTitle1;
    UTextBlock cardBody1;
    UTextBlock cardTitle2;
    UTextBlock cardBody2;
    UTextBlock cardTitle3;
    UTextBlock cardBody3;
    UButton bRerollRef;
    UButton bSkipRef;
    UTextBlock inlineInfoTitle;
    UTextBlock inlineInfoBody;
    UTextBlock exitBtnLabel;
    UBorder inlineInfoBox;

    UButton bModalCompare1;
    UButton bModalCompare2;
    UButton bModalCompare3;
    UButton bModalCancel;
    UButton bModalConfirmExit;

    RiftPadNav mainNav;
    RiftPadNav modalNav;

    string activeModal;
    string modalReturnFocusKey;
    double leavingBlockedUntil;
    double lastActionAt;
    double backConsumeUntil;
    double backConsumeAt;
    int duplicateBlockedCount;
    int modalBackCount;
    int disabledBlockedCount;
    bool claimedAtBuild;

    public RiftPadNav MainNav { get { return mainNav; } }
    public RiftPadNav ModalNav { get { return modalNav; } }
    public string ActiveModal { get { return activeModal == null ? "" : activeModal; } }
    public int DuplicateBlockedCount { get { return duplicateBlockedCount; } }
    public int ModalBackCount { get { return modalBackCount; } }
    public int DisabledBlockedCount { get { return disabledBlockedCount; } }

    public void EnsureFocus(APlayerController pc)
    {
        double now = World.RealTime(this);
        if (leavingBlockedUntil > 0.0 && now < leavingBlockedUntil) return;
        if (!string.IsNullOrEmpty(activeModal) && modalNav != null && modalNav.EnabledCount > 0)
        {
            modalNav.EnsureFocus(pc, "modal:cancel", false);
            return;
        }
        if (mainNav != null)
        {
            var mod = FindMod();
            string pref = mod != null ? mod.GetPendingRewardFocusKey() : "";
            if (string.IsNullOrEmpty(pref)) pref = claimedAtBuild ? "door:0" : "card:0";
            mainNav.EnsureFocus(pc, pref, false);
        }
    }

    protected override UWidget BP_GetDesiredFocusTarget()
    {
        if (!string.IsNullOrEmpty(activeModal) && modalNav != null)
        {
            var mBtn = modalNav.GetDesiredFocusButton("modal:cancel");
            if (mBtn != null) return mBtn;
        }
        if (mainNav != null)
        {
            var mod = FindMod();
            string pref = mod != null ? mod.GetPendingRewardFocusKey() : "";
            if (string.IsNullOrEmpty(pref)) pref = claimedAtBuild ? "door:0" : "card:0";
            var btn = mainNav.GetDesiredFocusButton(pref);
            if (btn != null) return btn;
        }
        return this;
    }

    protected override bool BP_OnHandleBackAction()
    {
        HandleBackPressed();
        return true;
    }

    public override FEventReply OnPreviewKeyDown(FGeometry MyGeometry, FKeyEvent InKeyEvent)
    {
        var key = UKismetInputLibrary.GetKey(InKeyEvent).KeyName;
        if (key == "Escape" || key == "Gamepad_FaceButton_Right")
        {
            if (UKismetInputLibrary.InputEvent_IsRepeat(UWidgetBlueprintLibrary.GetInputEventFromKeyEvent(InKeyEvent)))
            {
                duplicateBlockedCount++;
                return UWidgetBlueprintLibrary.Handled();
            }
            HandleBackPressed();
            return UWidgetBlueprintLibrary.Handled();
        }
        return UWidgetBlueprintLibrary.Unhandled();
    }

    public override FEventReply OnKeyDown(FGeometry MyGeometry, FKeyEvent InKeyEvent)
    {
        var key = UKismetInputLibrary.GetKey(InKeyEvent).KeyName;
        if (key == "Escape" || key == "Gamepad_FaceButton_Right")
        {
            if (UKismetInputLibrary.InputEvent_IsRepeat(UWidgetBlueprintLibrary.GetInputEventFromKeyEvent(InKeyEvent)))
            {
                duplicateBlockedCount++;
                return UWidgetBlueprintLibrary.Handled();
            }
            HandleBackPressed();
            return UWidgetBlueprintLibrary.Handled();
        }
        return UWidgetBlueprintLibrary.Unhandled();
    }

    void HandleBackPressed()
    {
        if (!string.IsNullOrEmpty(activeModal))
        {
            CloseModal();
            return;
        }
        OpenExitConfirmPanel();
    }

    ModActor FindMod()
    {
        List<AActor> list;
        UGameplayStatics.GetAllActorsOfClass(this, Unreal.ClassOf<ModActor>(), out list);
        if (list != null)
        {
            foreach (var a in list)
            {
                var m = a as ModActor;
                if (m != null && UKismetSystemLibrary.IsValid(m)) return m;
            }
        }
        return null;
    }

    UTextBlock MakeWrappedText(UWidgetTree tree, string text, int size, FLinearColor col, float wrapWidth, ETextJustify justify)
    {
        var tb = Ui.Text(tree, text, size, col);
        if (tb != null)
        {
            tb.SetAutoWrapText(true);
            tb.WrapTextAt = wrapWidth;
            tb.LineHeightPercentage = 1.22f;
            tb.SetJustification(justify);
        }
        return tb;
    }

    UButton MakeLabeledButton(UWidgetTree tree, string label, int fontSize, FLinearColor bgCol, out UTextBlock outLabel)
    {
        outLabel = null;
        var btn = UGameplayStatics.SpawnObject(Unreal.ClassOf<UButton>(), tree) as UButton;
        if (btn == null) return null;
        btn.SetBackgroundColor(bgCol);
        var txt = Ui.Text(tree, label, fontSize, Ui.Color(1f, 1f, 1f, 1f));
        if (txt != null)
        {
            txt.SetJustification(ETextJustify.Center);
            btn.AddChild(txt);
            outLabel = txt;
        }
        return WithSounds(btn);
    }

    void SplitCardLabel(string indexLabel, string fullDesc, out string cardName, out string cardBody)
    {
        cardName = indexLabel;
        cardBody = fullDesc == null ? "" : fullDesc;
        int sep = cardBody.IndexOf(" · ");
        if (sep > 0)
        {
            cardName = cardBody.Substring(0, sep);
            cardBody = cardBody.Substring(sep + 3);
        }
    }

    UWidget BuildUpgradeCard(UWidgetTree tree, string indexLabel, string fullDesc, FLinearColor bgCol, FLinearColor accentCol, FLinearColor btnCol, out UButton outBtn, out UTextBlock outTitle, out UTextBlock outBody)
    {
        outBtn = null;
        outTitle = null;
        outBody = null;
        var inner = Ui.Column(tree);
        if (inner == null) return null;

        string cardName;
        string cardBody;
        SplitCardLabel(indexLabel, fullDesc, out cardName, out cardBody);

        float textWrap = RewardCardWidth - 52f;
        AddV(inner, MakeWrappedText(tree, indexLabel, 17, accentCol, textWrap, ETextJustify.Center), 8f, EHorizontalAlignment.HAlign_Fill);
        outTitle = MakeWrappedText(tree, cardName, 28, Ui.Color(1f, 0.96f, 0.86f, 1f), textWrap, ETextJustify.Center);
        AddV(inner, outTitle, 12f, EHorizontalAlignment.HAlign_Fill);

        // Decorative thin accent divider bar
        var bar = Ui.Panel(tree, null, accentCol, 2f);
        if (bar != null) AddV(inner, bar, 16f, EHorizontalAlignment.HAlign_Fill);

        // Wrapped body inside a fixed-height container so all 3 vertical cards align their bottom buttons cleanly
        var bodyTxt = MakeWrappedText(tree, cardBody, 20, Ui.Color(0.92f, 0.95f, 1.0f, 1f), textWrap, ETextJustify.Center);
        outBody = bodyTxt;
        var bodyBox = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
        if (bodyBox != null && bodyTxt != null)
        {
            bodyBox.SetWidthOverride(textWrap);
            bodyBox.SetHeightOverride(170f);
            bodyBox.AddChild(bodyTxt);
            AddV(inner, bodyBox, 14f, EHorizontalAlignment.HAlign_Center);
        }
        else if (bodyTxt != null)
        {
            AddV(inner, bodyTxt, 18f, EHorizontalAlignment.HAlign_Fill);
        }

        var btn = WithSounds(Ui.Button(tree, indexLabel + " · 选择此卡", 21));
        if (btn != null)
        {
            btn.SetBackgroundColor(btnCol);
            outBtn = btn;
            AddV(inner, btn, 0f, EHorizontalAlignment.HAlign_Fill);
        }

        var card = Ui.Panel(tree, inner, bgCol, 22f);
        var box = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
        if (box != null && card != null)
        {
            box.SetWidthOverride(RewardCardWidth);
            box.SetHeightOverride(RewardCardHeight);
            box.AddChild(card);
            return box;
        }
        return card;
    }

    UWidget BuildDoorCard(UWidgetTree tree, string tagLabel, string doorDesc, string btnText, FLinearColor bgCol, FLinearColor accentCol, FLinearColor btnCol, out UButton outBtn)
    {
        outBtn = null;
        var inner = Ui.Column(tree);
        if (inner == null) return null;
        float textWrap = DoorCardWidth - 44f;
        AddV(inner, MakeWrappedText(tree, tagLabel, 18, accentCol, textWrap, ETextJustify.Center), 4f, EHorizontalAlignment.HAlign_Fill);
        AddV(inner, MakeWrappedText(tree, doorDesc, 20, Ui.Color(0.96f, 0.98f, 1.0f, 1f), textWrap, ETextJustify.Center), 10f, EHorizontalAlignment.HAlign_Fill);
        var btn = WithSounds(Ui.Button(tree, btnText, 22));
        if (btn != null)
        {
            btn.SetBackgroundColor(btnCol);
            outBtn = btn;
            AddV(inner, btn, 0f, EHorizontalAlignment.HAlign_Fill);
        }
        var card = Ui.Panel(tree, inner, bgCol, 14f);
        var box = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
        if (box != null && card != null)
        {
            box.SetWidthOverride(DoorCardWidth);
            box.SetHeightOverride(DoorCardHeight);
            box.AddChild(card);
            return box;
        }
        return card;
    }

    UBorder BuildInlineInfoPanel(UWidgetTree tree)
    {
        var col = Ui.Column(tree);
        if (col == null) return null;

        float infoWrap = PanelWidth - 120f;
        inlineInfoTitle = MakeWrappedText(tree, "装备与强化卡对比", 22, Ui.Color(0.98f, 0.86f, 0.44f, 1f), infoWrap, ETextJustify.Center);
        AddV(col, inlineInfoTitle, 8f, EHorizontalAlignment.HAlign_Fill);

        inlineInfoBody = MakeWrappedText(tree, "", 19, Ui.Color(0.92f, 0.96f, 1.0f, 1f), infoWrap, ETextJustify.Left);
        AddV(col, inlineInfoBody, 12f, EHorizontalAlignment.HAlign_Fill);

        var row = Ui.Row(tree);
        if (row != null)
        {
            bModalCompare1 = WithSounds(Ui.Button(tree, "对比卡 1", 20));
            if (bModalCompare1 != null)
            {
                bModalCompare1.OnClicked += ClickModalCompare1;
                bModalCompare1.OnHovered += HoverModalCompare1;
                AddH(row, bModalCompare1, 12f);
            }
            bModalCompare2 = WithSounds(Ui.Button(tree, "对比卡 2", 20));
            if (bModalCompare2 != null)
            {
                bModalCompare2.OnClicked += ClickModalCompare2;
                bModalCompare2.OnHovered += HoverModalCompare2;
                AddH(row, bModalCompare2, 12f);
            }
            bModalCompare3 = WithSounds(Ui.Button(tree, "对比卡 3", 20));
            if (bModalCompare3 != null)
            {
                bModalCompare3.OnClicked += ClickModalCompare3;
                bModalCompare3.OnHovered += HoverModalCompare3;
                AddH(row, bModalCompare3, 12f);
            }
            bModalCancel = WithSounds(Ui.Button(tree, "返回奖励页（手柄 B / Esc）", 21));
            if (bModalCancel != null)
            {
                bModalCancel.OnClicked += ClickModalCancel;
                bModalCancel.OnHovered += HoverModalCancel;
                AddH(row, bModalCancel, 12f);
            }
            bModalConfirmExit = WithSounds(Ui.Button(tree, "确认退出并返回主世界", 21));
            if (bModalConfirmExit != null)
            {
                bModalConfirmExit.OnClicked += ClickModalConfirmExit;
                bModalConfirmExit.OnHovered += HoverModalConfirmExit;
                AddH(row, bModalConfirmExit, 0f);
            }
            AddV(col, row, 2f, EHorizontalAlignment.HAlign_Center);
        }

        var panel = Ui.Panel(tree, col, Ui.Color(0.06f, 0.08f, 0.16f, 0.98f), 20f);
        if (panel != null) panel.SetVisibility(ESlateVisibility.Collapsed);
        return panel;
    }

    protected override UWidget Build(UWidgetTree tree)
    {
        activeModal = "";
        modalReturnFocusKey = "";
        leavingBlockedUntil = -10.0;
        lastActionAt = -10.0;
        backConsumeUntil = -10.0;
        backConsumeAt = -10.0;
        duplicateBlockedCount = 0;
        modalBackCount = 0;
        disabledBlockedCount = 0;

        mainNav = UGameplayStatics.SpawnObject(Unreal.ClassOf<RiftPadNav>(), this) as RiftPadNav;
        if (mainNav != null) mainNav.Reset();
        modalNav = UGameplayStatics.SpawnObject(Unreal.ClassOf<RiftPadNav>(), this) as RiftPadNav;
        if (modalNav != null) modalNav.Reset();

        var mod = FindMod();
        var col = Ui.Column(tree);
        if (col == null) return null;

        string title = mod != null ? mod.GetRewardTitleText() : "本关肃清！选择强化卡与下一关";
        string summary = mod != null ? mod.GetRewardSummaryText() : "";
        string armoryLine = mod != null ? mod.GetArmorySummaryText() : "";
        bool claimed = mod != null && mod.IsCardClaimedThisRoom();
        claimedAtBuild = claimed;
        string claimedText = mod != null ? mod.GetClaimedCardBannerText() : "";
        string dLeft = mod != null ? mod.GetDoorLabel(0) : "左门（2波次常规）";
        string dRight = mod != null ? mod.GetDoorLabel(1) : "右门（3波次风险 +1碎片）";

        float topWrap = PanelWidth - 96f;
        AddV(col, MakeWrappedText(tree, title, 34, Ui.Color(0.98f, 0.86f, 0.42f, 1f), topWrap, ETextJustify.Center), 6f, EHorizontalAlignment.HAlign_Fill);
        statusLine = MakeWrappedText(tree, summary, 20, Ui.Color(0.88f, 0.94f, 1.0f, 1f), topWrap, ETextJustify.Center);
        AddV(col, statusLine, 4f, EHorizontalAlignment.HAlign_Fill);
        armoryLineText = MakeWrappedText(tree, armoryLine, 18, Ui.Color(0.64f, 0.96f, 0.86f, 1f), topWrap, ETextJustify.Center);
        if (armoryLineText != null)
        {
            armoryLineText.SetVisibility(string.IsNullOrEmpty(armoryLine) ? ESlateVisibility.Collapsed : ESlateVisibility.Visible);
            AddV(col, armoryLineText, 12f, EHorizontalAlignment.HAlign_Fill);
        }

        string c1 = mod != null ? mod.GetCardLabel(1) : "强化卡 1";
        string c2 = mod != null ? mod.GetCardLabel(2) : "强化卡 2";
        string c3 = mod != null ? mod.GetCardLabel(3) : "强化卡 3";

        cardsHeaderText = MakeWrappedText(tree, "一、三选一裂隙成长卡（十字键/摇杆选卡 · A 确认 · B 退出确认）", 21, Ui.Color(0.82f, 0.74f, 1.0f, 1f), topWrap, ETextJustify.Center);
        if (cardsHeaderText != null)
        {
            cardsHeaderText.SetVisibility(claimed ? ESlateVisibility.Collapsed : ESlateVisibility.Visible);
            AddV(col, cardsHeaderText, 10f, EHorizontalAlignment.HAlign_Fill);
        }

        cardsRowBox = Ui.Row(tree);
        if (cardsRowBox != null)
        {
            var colC1 = Ui.Color(0.30f, 0.24f, 0.58f, 1f);
            UButton bc1;
            UTextBlock t1;
            UTextBlock b1;
            AddH(cardsRowBox, BuildUpgradeCard(tree, "选卡 1", c1, Ui.Color(0.14f, 0.12f, 0.26f, 0.97f), Ui.Color(0.76f, 0.66f, 1.0f, 1f), colC1, out bc1, out t1, out b1), 24f);
            cardTitle1 = t1;
            cardBody1 = b1;
            if (bc1 != null)
            {
                if (mainNav != null) mainNav.Add("card:0", bc1, 0, 0, !claimed, colC1);
                bc1.OnClicked += ClickCard1;
                bc1.OnHovered += HoverCard1;
            }

            var colC2 = Ui.Color(0.18f, 0.42f, 0.50f, 1f);
            UButton bc2;
            UTextBlock t2;
            UTextBlock b2;
            AddH(cardsRowBox, BuildUpgradeCard(tree, "选卡 2", c2, Ui.Color(0.10f, 0.20f, 0.24f, 0.97f), Ui.Color(0.46f, 0.88f, 0.96f, 1f), colC2, out bc2, out t2, out b2), 24f);
            cardTitle2 = t2;
            cardBody2 = b2;
            if (bc2 != null)
            {
                if (mainNav != null) mainNav.Add("card:1", bc2, 0, 1, !claimed, colC2);
                bc2.OnClicked += ClickCard2;
                bc2.OnHovered += HoverCard2;
            }

            var colC3 = Ui.Color(0.50f, 0.28f, 0.18f, 1f);
            UButton bc3;
            UTextBlock t3;
            UTextBlock b3;
            AddH(cardsRowBox, BuildUpgradeCard(tree, "选卡 3", c3, Ui.Color(0.24f, 0.14f, 0.10f, 0.97f), Ui.Color(1.0f, 0.68f, 0.44f, 1f), colC3, out bc3, out t3, out b3), 0f);
            cardTitle3 = t3;
            cardBody3 = b3;
            if (bc3 != null)
            {
                if (mainNav != null) mainNav.Add("card:2", bc3, 0, 2, !claimed, colC3);
                bc3.OnClicked += ClickCard3;
                bc3.OnHovered += HoverCard3;
            }

            cardsRowBox.SetVisibility(claimed ? ESlateVisibility.Collapsed : ESlateVisibility.Visible);
            AddV(col, cardsRowBox, 14f, EHorizontalAlignment.HAlign_Center);
        }

        claimedBannerText = MakeWrappedText(tree, claimedText, 22, Ui.Color(0.44f, 0.98f, 0.60f, 1f), topWrap - 40f, ETextJustify.Center);
        claimedBannerBox = Ui.Panel(tree, claimedBannerText, Ui.Color(0.07f, 0.20f, 0.12f, 0.95f), 16f);
        if (claimedBannerBox != null)
        {
            claimedBannerBox.SetVisibility(claimed ? ESlateVisibility.Visible : ESlateVisibility.Collapsed);
            AddV(col, claimedBannerBox, 14f, EHorizontalAlignment.HAlign_Fill);
        }

        var utilRow = Ui.Row(tree);
        if (utilRow != null)
        {
            int uCol = 0;
            bool canReroll = !claimed && (mod == null || mod.CanUseReroll());
            var colReroll = Ui.Color(0.30f, 0.22f, 0.40f, 1f);
            bRerollRef = WithSounds(Ui.Button(tree, "重抽(3片)", 19));
            if (bRerollRef != null)
            {
                bRerollRef.OnClicked += ClickReroll;
                bRerollRef.OnHovered += HoverReroll;
                if (mainNav != null) mainNav.Add("util:reroll", bRerollRef, 1, uCol++, canReroll, colReroll);
                bRerollRef.SetVisibility(claimed ? ESlateVisibility.Collapsed : ESlateVisibility.Visible);
                AddH(utilRow, bRerollRef, 10f);
            }
            var colSkip = Ui.Color(0.22f, 0.22f, 0.28f, 1f);
            bSkipRef = WithSounds(Ui.Button(tree, "跳过选卡", 19));
            if (bSkipRef != null)
            {
                bSkipRef.OnClicked += ClickSkip;
                bSkipRef.OnHovered += HoverSkip;
                if (mainNav != null) mainNav.Add("util:skip", bSkipRef, 1, uCol++, !claimed, colSkip);
                bSkipRef.SetVisibility(claimed ? ESlateVisibility.Collapsed : ESlateVisibility.Visible);
                AddH(utilRow, bSkipRef, 10f);
            }

            bool canBandage = mod == null || mod.CanUseMerchantBandage();
            var colBandage = Ui.Color(0.14f, 0.38f, 0.24f, 1f);
            var bBandage = WithSounds(Ui.Button(tree, "包扎(1片)", 19));
            if (bBandage != null)
            {
                bBandage.OnClicked += ClickBandage;
                bBandage.OnHovered += HoverBandage;
                if (mainNav != null) mainNav.Add("util:bandage", bBandage, 1, uCol++, canBandage, colBandage);
                AddH(utilRow, bBandage, 10f);
            }

            bool canImprove = mod == null || mod.CanUseMerchantImprove();
            var colImprove = Ui.Color(0.42f, 0.28f, 0.10f, 1f);
            var bImprove = WithSounds(Ui.Button(tree, "升阶武器(3片)", 19));
            if (bImprove != null)
            {
                bImprove.OnClicked += ClickImprove;
                bImprove.OnHovered += HoverImprove;
                if (mainNav != null) mainNav.Add("util:improve", bImprove, 1, uCol++, canImprove, colImprove);
                AddH(utilRow, bImprove, 10f);
            }

            bool canPet = mod == null || mod.CanUseMerchantPet();
            var colWolf = Ui.Color(0.22f, 0.34f, 0.48f, 1f);
            var bWolf = WithSounds(Ui.Button(tree, "战狼(2片)", 19));
            if (bWolf != null)
            {
                bWolf.OnClicked += ClickEquipWolf;
                bWolf.OnHovered += HoverWolf;
                if (mainNav != null) mainNav.Add("util:wolf", bWolf, 1, uCol++, canPet, colWolf);
                AddH(utilRow, bWolf, 10f);
            }

            var colGolem = Ui.Color(0.36f, 0.30f, 0.20f, 1f);
            var bGolem = WithSounds(Ui.Button(tree, "铁傀儡(2片)", 19));
            if (bGolem != null)
            {
                bGolem.OnClicked += ClickEquipGolem;
                bGolem.OnHovered += HoverGolem;
                if (mainNav != null) mainNav.Add("util:golem", bGolem, 1, uCol++, canPet, colGolem);
                AddH(utilRow, bGolem, 10f);
            }

            var colCmp = Ui.Color(0.20f, 0.32f, 0.56f, 1f);
            var bCompare = WithSounds(Ui.Button(tree, "装备对比", 19));
            if (bCompare != null)
            {
                bCompare.OnClicked += ClickOpenCompare;
                bCompare.OnHovered += HoverCompare;
                if (mainNav != null) mainNav.Add("util:compare", bCompare, 1, uCol++, true, colCmp);
                AddH(utilRow, bCompare, 0f);
            }

            AddV(col, utilRow, 12f, EHorizontalAlignment.HAlign_Center);
        }

        // Inline expandable Compare / Exit-Confirm box (NO full-screen lockout overlay!)
        inlineInfoBox = BuildInlineInfoPanel(tree);
        if (inlineInfoBox != null)
        {
            AddV(col, inlineInfoBox, 12f, EHorizontalAlignment.HAlign_Fill);
        }

        AddV(col, MakeWrappedText(tree, "二、选择下一关裂隙门（独立深渊维度房间）", 21, Ui.Color(0.50f, 0.90f, 1.0f, 1f), topWrap, ETextJustify.Center), 8f, EHorizontalAlignment.HAlign_Fill);
        var doorsRow = Ui.Row(tree);
        if (doorsRow != null)
        {
            var colLeft = Ui.Color(0.14f, 0.36f, 0.52f, 1f);
            UButton bdLeft;
            AddH(doorsRow, BuildDoorCard(
                tree, dRight == "" ? "首领裂隙门" : "左侧裂隙门 · 稳健路线", dLeft, "踏入左门 →",
                Ui.Color(0.08f, 0.18f, 0.26f, 0.96f), Ui.Color(0.45f, 0.86f, 1.0f, 1f), colLeft,
                out bdLeft), dRight == "" ? 0f : 24f);
            if (bdLeft != null)
            {
                if (mainNav != null) mainNav.Add("door:0", bdLeft, 2, 0, true, colLeft);
                bdLeft.OnClicked += ClickGoLeft;
                bdLeft.OnHovered += HoverDoorLeft;
            }

            if (dRight != "")
            {
                var colRight = Ui.Color(0.50f, 0.18f, 0.30f, 1f);
                UButton bdRight;
                AddH(doorsRow, BuildDoorCard(
                    tree, "右侧裂隙门 · 高危高回报", dRight, "踏入右门 →",
                    Ui.Color(0.26f, 0.09f, 0.16f, 0.96f), Ui.Color(1.0f, 0.56f, 0.68f, 1f), colRight,
                    out bdRight), 0f);
                if (bdRight != null)
                {
                    if (mainNav != null) mainNav.Add("door:1", bdRight, 2, 1, true, colRight);
                    bdRight.OnClicked += ClickGoRight;
                    bdRight.OnHovered += HoverDoorRight;
                }
            }

            AddV(col, doorsRow, 20f, EHorizontalAlignment.HAlign_Center);
        }

        var colExit = Ui.Color(0.28f, 0.12f, 0.15f, 1f);
        var bExit = MakeLabeledButton(tree, "结束本次远征并返回主世界（手柄 B 唤起确认）", 23, colExit, out exitBtnLabel);
        if (bExit != null)
        {
            bExit.OnClicked += ClickExit;
            bExit.OnHovered += HoverExit;
            if (mainNav != null) mainNav.Add("exit", bExit, 3, 0, true, colExit);
            var exitBox = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
            if (exitBox != null)
            {
                exitBox.SetWidthOverride(640f);
                exitBox.AddChild(bExit);
                AddV(col, exitBox, 4f, EHorizontalAlignment.HAlign_Center);
            }
            else
            {
                AddV(col, bExit, 4f, EHorizontalAlignment.HAlign_Center);
            }
        }

        if (mainNav != null)
        {
            mainNav.BuildGridNavigation(false);
            string initialKey = mod != null ? mod.GetPendingRewardFocusKey() : "";
            if (string.IsNullOrEmpty(initialKey)) initialKey = claimed ? "door:0" : "card:0";
            mainNav.GetDesiredFocusButton(initialKey);
        }

        var panel = Ui.Panel(tree, col, Ui.Color(0.03f, 0.03f, 0.08f, 0.95f), 26f);
        return Ui.Center(tree, panel, PanelWidth);
    }

    void AddV(UVerticalBox col, UWidget child, float bottomPad, EHorizontalAlignment align)
    {
        if (col == null || child == null) return;
        var slot = col.AddChildToVerticalBox(child);
        if (slot != null)
        {
            slot.SetPadding(new FMargin { Left = 0f, Top = 0f, Right = 0f, Bottom = bottomPad });
            slot.SetHorizontalAlignment(align);
        }
    }

    void AddH(UHorizontalBox row, UWidget child, float rightPad)
    {
        if (row == null || child == null) return;
        var slot = row.AddChildToHorizontalBox(child);
        if (slot != null)
        {
            slot.SetPadding(new FMargin { Left = 0f, Top = 0f, Right = rightPad, Bottom = 0f });
            slot.SetVerticalAlignment(EVerticalAlignment.VAlign_Fill);
        }
    }

    bool IsBlockedByBackBleed()
    {
        double now = World.RealTime(this);
        if (backConsumeUntil > 0.0 && (now == backConsumeAt || now < backConsumeUntil))
        {
            duplicateBlockedCount++;
            return true;
        }
        return false;
    }

    bool CanAcceptMainButton(string key, bool commitsMenu)
    {
        if (IsBlockedByBackBleed()) return false;
        double now = World.RealTime(this);
        if (leavingBlockedUntil > 0.0 && (now == leavingBlockedUntil - 0.35 || now < leavingBlockedUntil))
        {
            duplicateBlockedCount++;
            return false;
        }
        if (claimedAtBuild && (key == "card:0" || key == "card:1" || key == "card:2" || key == "util:skip" || key == "util:reroll"))
        {
            duplicateBlockedCount++;
            return false;
        }
        if (!string.IsNullOrEmpty(activeModal))
        {
            // Never trap main buttons behind an open inline info box: auto-collapse it and continue cleanly!
            CloseModalSilent();
        }
        if (mainNav != null && !mainNav.IsKeyEnabled(key))
        {
            disabledBlockedCount++;
            return false;
        }
        if (!commitsMenu && lastActionAt > 0.0 && now > lastActionAt && (now - lastActionAt) < 0.14)
        {
            duplicateBlockedCount++;
            return false;
        }
        lastActionAt = now;
        if (commitsMenu) leavingBlockedUntil = now + 0.35;
        return true;
    }

    public void RefreshAllInPlace(string preferredFocusKey)
    {
        var mod = FindMod();
        if (mod == null) return;

        claimedAtBuild = mod.IsCardClaimedThisRoom();
        if (statusLine != null) statusLine.SetText(mod.GetRewardSummaryText());

        string armoryLine = mod.GetArmorySummaryText();
        if (armoryLineText != null)
        {
            armoryLineText.SetText(armoryLine);
            armoryLineText.SetVisibility(string.IsNullOrEmpty(armoryLine) ? ESlateVisibility.Collapsed : ESlateVisibility.Visible);
        }

        if (!claimedAtBuild)
        {
            string n1; string d1;
            string n2; string d2;
            string n3; string d3;
            SplitCardLabel("选卡 1", mod.GetCardLabel(1), out n1, out d1);
            SplitCardLabel("选卡 2", mod.GetCardLabel(2), out n2, out d2);
            SplitCardLabel("选卡 3", mod.GetCardLabel(3), out n3, out d3);
            if (cardTitle1 != null) cardTitle1.SetText(n1);
            if (cardBody1 != null) cardBody1.SetText(d1);
            if (cardTitle2 != null) cardTitle2.SetText(n2);
            if (cardBody2 != null) cardBody2.SetText(d2);
            if (cardTitle3 != null) cardTitle3.SetText(n3);
            if (cardBody3 != null) cardBody3.SetText(d3);

            if (cardsHeaderText != null) cardsHeaderText.SetVisibility(ESlateVisibility.Visible);
            if (cardsRowBox != null) cardsRowBox.SetVisibility(ESlateVisibility.Visible);
            if (claimedBannerBox != null) claimedBannerBox.SetVisibility(ESlateVisibility.Collapsed);
            if (bRerollRef != null) bRerollRef.SetVisibility(ESlateVisibility.Visible);
            if (bSkipRef != null) bSkipRef.SetVisibility(ESlateVisibility.Visible);
        }
        else
        {
            if (cardsHeaderText != null) cardsHeaderText.SetVisibility(ESlateVisibility.Collapsed);
            if (cardsRowBox != null) cardsRowBox.SetVisibility(ESlateVisibility.Collapsed);
            if (claimedBannerText != null) claimedBannerText.SetText(mod.GetClaimedCardBannerText());
            if (claimedBannerBox != null) claimedBannerBox.SetVisibility(ESlateVisibility.Visible);
            if (bRerollRef != null) bRerollRef.SetVisibility(ESlateVisibility.Collapsed);
            if (bSkipRef != null) bSkipRef.SetVisibility(ESlateVisibility.Collapsed);
        }

        if (mainNav != null)
        {
            mainNav.SetEnabled("card:0", !claimedAtBuild);
            mainNav.SetEnabled("card:1", !claimedAtBuild);
            mainNav.SetEnabled("card:2", !claimedAtBuild);
            mainNav.SetEnabled("util:reroll", !claimedAtBuild && mod.CanUseReroll());
            mainNav.SetEnabled("util:skip", !claimedAtBuild);
            mainNav.SetEnabled("util:bandage", mod.CanUseMerchantBandage());
            mainNav.SetEnabled("util:improve", mod.CanUseMerchantImprove());
            bool canPet = mod.CanUseMerchantPet();
            mainNav.SetEnabled("util:wolf", canPet);
            mainNav.SetEnabled("util:golem", canPet);
            mainNav.BuildGridNavigation(false);

            string target = !string.IsNullOrEmpty(preferredFocusKey) ? preferredFocusKey : (claimedAtBuild ? "door:0" : "card:0");
            string resolved = mainNav.ResolveValidKey(target);
            mod.SetPendingRewardFocusKey(resolved);
            mainNav.FocusKeyImmediate(World.PlayerController(this), resolved, false);
        }
    }

    void OpenComparePanel(int cardIndex)
    {
        if (IsBlockedByBackBleed()) return;
        var mod = FindMod();
        modalReturnFocusKey = (mainNav != null && !string.IsNullOrEmpty(mainNav.FocusedKey)) ? mainNav.FocusedKey : "util:compare";
        activeModal = "compare";
        if (inlineInfoTitle != null) inlineInfoTitle.SetText("局内装备与强化卡对比");
        if (inlineInfoBody != null)
        {
            inlineInfoBody.SetText(mod != null ? mod.GetEquipmentCompareText(cardIndex) : "当前无装备对比数据");
        }
        ConfigureInlineButtons(true);
        if (inlineInfoBox != null) inlineInfoBox.SetVisibility(ESlateVisibility.Visible);
        // NEVER disable mainNav layer: main doors/exit/cards remain safely clickable even if focus shifts
        if (modalNav != null)
        {
            modalNav.SetLayerInteractive(true);
            modalNav.FocusKeyImmediate(World.PlayerController(this), "modal:cancel", false);
        }
    }

    void OpenExitConfirmPanel()
    {
        if (IsBlockedByBackBleed()) return;
        var mod = FindMod();
        modalReturnFocusKey = (mainNav != null && !string.IsNullOrEmpty(mainNav.FocusedKey)) ? mainNav.FocusedKey : "exit";
        activeModal = "exit";
        if (inlineInfoTitle != null) inlineInfoTitle.SetText("确认结束本次裂隙远征？");
        if (inlineInfoBody != null)
        {
            string sum = mod != null ? mod.GetRewardSummaryText() : "";
            inlineInfoBody.SetText("退出后将立刻还原主世界原装、清除临时裂隙物品并送回营地。当前进度：" + sum + "（默认焦点在【返回】，防误触退出）");
        }
        ConfigureInlineButtons(false);
        if (inlineInfoBox != null) inlineInfoBox.SetVisibility(ESlateVisibility.Visible);
        // NEVER disable mainNav layer: main doors/exit/cards remain safely clickable
        if (modalNav != null)
        {
            modalNav.SetLayerInteractive(true);
            modalNav.FocusKeyImmediate(World.PlayerController(this), "modal:cancel", false);
        }
    }

    void CloseModalSilent()
    {
        if (string.IsNullOrEmpty(activeModal)) return;
        activeModal = "";
        if (modalNav != null) modalNav.SetLayerInteractive(false);
        if (inlineInfoBox != null) inlineInfoBox.SetVisibility(ESlateVisibility.Collapsed);
    }

    void ConfigureInlineButtons(bool isCompare)
    {
        if (modalNav == null) return;
        modalNav.Reset();

        bool showCards = isCompare && !claimedAtBuild;
        SetSubBtnVisibility(bModalCompare1, showCards);
        SetSubBtnVisibility(bModalCompare2, showCards);
        SetSubBtnVisibility(bModalCompare3, showCards);
        SetSubBtnVisibility(bModalCancel, true);
        SetSubBtnVisibility(bModalConfirmExit, !isCompare);

        int col = 0;
        if (showCards)
        {
            if (bModalCompare1 != null) modalNav.Add("modal:cmp1", bModalCompare1, 0, col++, true, Ui.Color(0.24f, 0.22f, 0.48f, 1f));
            if (bModalCompare2 != null) modalNav.Add("modal:cmp2", bModalCompare2, 0, col++, true, Ui.Color(0.16f, 0.34f, 0.42f, 1f));
            if (bModalCompare3 != null) modalNav.Add("modal:cmp3", bModalCompare3, 0, col++, true, Ui.Color(0.42f, 0.24f, 0.16f, 1f));
        }
        if (bModalCancel != null) modalNav.Add("modal:cancel", bModalCancel, 0, col++, true, Ui.Color(0.18f, 0.38f, 0.26f, 1f));
        if (!isCompare && bModalConfirmExit != null)
        {
            modalNav.Add("modal:confirm", bModalConfirmExit, 0, col++, true, Ui.Color(0.52f, 0.16f, 0.16f, 1f));
        }
        modalNav.BuildGridNavigation(false);
    }

    void SetSubBtnVisibility(UButton btn, bool visible)
    {
        if (btn == null) return;
        btn.SetVisibility(visible ? ESlateVisibility.Visible : ESlateVisibility.Collapsed);
        btn.SetIsEnabled(visible);
        btn.IsFocusable = visible;
    }

    public void CloseModal()
    {
        if (string.IsNullOrEmpty(activeModal)) return;
        activeModal = "";
        modalBackCount++;
        double now = World.RealTime(this);
        backConsumeAt = now;
        backConsumeUntil = now + 0.18;

        if (modalNav != null) modalNav.SetLayerInteractive(false);
        if (inlineInfoBox != null) inlineInfoBox.SetVisibility(ESlateVisibility.Collapsed);
        if (mainNav != null)
        {
            string restoreKey = !string.IsNullOrEmpty(modalReturnFocusKey) ? modalReturnFocusKey : (claimedAtBuild ? "door:0" : "card:0");
            mainNav.FocusKeyImmediate(World.PlayerController(this), restoreKey, false);
        }
    }

    void UpdateCompareBody(int cardIndex)
    {
        if (activeModal != "compare") return;
        var mod = FindMod();
        if (inlineInfoBody != null && mod != null) inlineInfoBody.SetText(mod.GetEquipmentCompareText(cardIndex));
    }

    void HoverCard1() { if (mainNav != null) mainNav.NotifyHovered("card:0", World.PlayerController(this), false); }
    void HoverCard2() { if (mainNav != null) mainNav.NotifyHovered("card:1", World.PlayerController(this), false); }
    void HoverCard3() { if (mainNav != null) mainNav.NotifyHovered("card:2", World.PlayerController(this), false); }
    void HoverReroll() { if (mainNav != null) mainNav.NotifyHovered("util:reroll", World.PlayerController(this), false); }
    void HoverSkip() { if (mainNav != null) mainNav.NotifyHovered("util:skip", World.PlayerController(this), false); }
    void HoverBandage() { if (mainNav != null) mainNav.NotifyHovered("util:bandage", World.PlayerController(this), false); }
    void HoverImprove() { if (mainNav != null) mainNav.NotifyHovered("util:improve", World.PlayerController(this), false); }
    void HoverWolf() { if (mainNav != null) mainNav.NotifyHovered("util:wolf", World.PlayerController(this), false); }
    void HoverGolem() { if (mainNav != null) mainNav.NotifyHovered("util:golem", World.PlayerController(this), false); }
    void HoverCompare() { if (mainNav != null) mainNav.NotifyHovered("util:compare", World.PlayerController(this), false); }
    void HoverDoorLeft() { if (mainNav != null) mainNav.NotifyHovered("door:0", World.PlayerController(this), false); }
    void HoverDoorRight() { if (mainNav != null) mainNav.NotifyHovered("door:1", World.PlayerController(this), false); }
    void HoverExit() { if (mainNav != null) mainNav.NotifyHovered("exit", World.PlayerController(this), false); }

    void HoverModalCompare1() { if (modalNav != null) modalNav.NotifyHovered("modal:cmp1", World.PlayerController(this), false); }
    void HoverModalCompare2() { if (modalNav != null) modalNav.NotifyHovered("modal:cmp2", World.PlayerController(this), false); }
    void HoverModalCompare3() { if (modalNav != null) modalNav.NotifyHovered("modal:cmp3", World.PlayerController(this), false); }
    void HoverModalCancel() { if (modalNav != null) modalNav.NotifyHovered("modal:cancel", World.PlayerController(this), false); }
    void HoverModalConfirmExit() { if (modalNav != null) modalNav.NotifyHovered("modal:confirm", World.PlayerController(this), false); }

    void ClickModalCompare1() { UpdateCompareBody(1); }
    void ClickModalCompare2() { UpdateCompareBody(2); }
    void ClickModalCompare3() { UpdateCompareBody(3); }
    void ClickModalCancel() { CloseModal(); }
    void ClickModalConfirmExit()
    {
        if (activeModal != "exit") return;
        double now = World.RealTime(this);
        if (leavingBlockedUntil > 0.0 && (now == leavingBlockedUntil - 0.35 || now < leavingBlockedUntil)) return;
        leavingBlockedUntil = now + 0.35;
        activeModal = "";
        var m = FindMod();
        Close();
        if (m != null) m.OnButtonPressed("ExitRift");
    }

    // All reward-page state mutations refresh IN PLACE without closing/reopening CommonUI stack!
    void ClickCard1() { if (!CanAcceptMainButton("card:0", false)) return; var m = FindMod(); if (m != null) { m.OnButtonPressed("PickCard1"); RefreshAllInPlace("door:0"); } }
    void ClickCard2() { if (!CanAcceptMainButton("card:1", false)) return; var m = FindMod(); if (m != null) { m.OnButtonPressed("PickCard2"); RefreshAllInPlace("door:0"); } }
    void ClickCard3() { if (!CanAcceptMainButton("card:2", false)) return; var m = FindMod(); if (m != null) { m.OnButtonPressed("PickCard3"); RefreshAllInPlace("door:0"); } }
    void ClickSkip() { if (!CanAcceptMainButton("util:skip", false)) return; var m = FindMod(); if (m != null) { m.OnButtonPressed("SkipCards"); RefreshAllInPlace("door:0"); } }
    void ClickReroll() { if (!CanAcceptMainButton("util:reroll", false)) return; var m = FindMod(); if (m != null) { m.OnButtonPressed("RerollCards"); RefreshAllInPlace("card:0"); } }
    void ClickBandage() { if (!CanAcceptMainButton("util:bandage", false)) return; var m = FindMod(); if (m != null) { m.OnButtonPressed("MerchantBandage"); RefreshAllInPlace("util:bandage"); } }
    void ClickImprove() { if (!CanAcceptMainButton("util:improve", false)) return; var m = FindMod(); if (m != null) { m.OnButtonPressed("MerchantImprove"); RefreshAllInPlace("util:improve"); } }
    void ClickEquipWolf() { if (!CanAcceptMainButton("util:wolf", false)) return; var m = FindMod(); if (m != null) { m.OnButtonPressed("MerchantPetWolf"); RefreshAllInPlace("util:wolf"); } }
    void ClickEquipGolem() { if (!CanAcceptMainButton("util:golem", false)) return; var m = FindMod(); if (m != null) { m.OnButtonPressed("MerchantPetGolem"); RefreshAllInPlace("util:golem"); } }
    void ClickOpenCompare() { if (!CanAcceptMainButton("util:compare", false)) return; OpenComparePanel(claimedAtBuild ? 0 : 1); }
    void ClickGoLeft() { if (!CanAcceptMainButton("door:0", true)) return; var m = FindMod(); Close(); if (m != null) m.ProceedFromRewardMenu(0); }
    void ClickGoRight() { if (!CanAcceptMainButton("door:1", true)) return; var m = FindMod(); Close(); if (m != null) m.ProceedFromRewardMenu(1); }
    void ClickExit() { if (!CanAcceptMainButton("exit", false)) return; OpenExitConfirmPanel(); }
}

/// <summary>
/// Standalone Enlarged External Control Hub UI for Endless Rift (detached from Settings -> Mods).
/// ZERO modal lockout overlays: diagnostics render directly inline, dangerous actions use safe 2-step confirm,
/// and Close / Esc / Gamepad B / F8 ALWAYS close cleanly and restore gameplay control!
/// </summary>
public class RiftControlMenu : ModMenu
{
    public const float PanelWidth = 1480f;

    UTextBlock statusText;

    UButton bTopClose;
    UButton bEnterLoadout;
    UButton bDirectEnter;
    UButton bOpenReward;
    UButton bToggleEndless;
    UButton bToggleHudDebug;
    UButton bToggleMute;
    UButton bExitRift;
    UButton bStopRift;
    UButton bCloseHub;

    UTextBlock tEndless;
    UTextBlock tHudDebug;
    UTextBlock tMute;
    UTextBlock tExitRift;

    RiftPadNav mainNav;

    bool confirmExitArmed;
    double commitBlockedUntil;
    double lastActionAt;
    int duplicateBlockedCount;
    int disabledBlockedCount;

    public RiftPadNav MainNav { get { return mainNav; } }
    public bool ConfirmExitArmed { get { return confirmExitArmed; } }
    public int DuplicateBlockedCount { get { return duplicateBlockedCount; } }
    public int DisabledBlockedCount { get { return disabledBlockedCount; } }

    public void EnsureFocus(APlayerController pc)
    {
        if (mainNav == null) return;
        double now = World.RealTime(this);
        if (commitBlockedUntil > 0.0 && now < commitBlockedUntil) return;
        mainNav.EnsureFocus(pc, "hub:loadout", false);
    }

    protected override UWidget BP_GetDesiredFocusTarget()
    {
        if (mainNav != null)
        {
            var btn = mainNav.GetDesiredFocusButton("hub:loadout");
            if (btn != null) return btn;
        }
        return this;
    }

    protected override bool BP_OnHandleBackAction()
    {
        CloseHubUnconditional();
        return true;
    }

    public override FEventReply OnPreviewKeyDown(FGeometry MyGeometry, FKeyEvent InKeyEvent)
    {
        var key = UKismetInputLibrary.GetKey(InKeyEvent).KeyName;
        if (key == "Escape" || key == "Gamepad_FaceButton_Right" || key == "F8")
        {
            CloseHubUnconditional();
            return UWidgetBlueprintLibrary.Handled();
        }
        return UWidgetBlueprintLibrary.Unhandled();
    }

    public override FEventReply OnKeyDown(FGeometry MyGeometry, FKeyEvent InKeyEvent)
    {
        var key = UKismetInputLibrary.GetKey(InKeyEvent).KeyName;
        if (key == "Escape" || key == "Gamepad_FaceButton_Right" || key == "F8")
        {
            CloseHubUnconditional();
            return UWidgetBlueprintLibrary.Handled();
        }
        return UWidgetBlueprintLibrary.Unhandled();
    }

    ModActor FindMod()
    {
        List<AActor> list;
        UGameplayStatics.GetAllActorsOfClass(this, Unreal.ClassOf<ModActor>(), out list);
        if (list != null)
        {
            foreach (var a in list)
            {
                var m = a as ModActor;
                if (m != null && UKismetSystemLibrary.IsValid(m)) return m;
            }
        }
        return null;
    }

    UTextBlock MakeControlWrappedText(UWidgetTree tree, string text, int size, FLinearColor col, float wrapWidth, ETextJustify justify)
    {
        var tb = Ui.Text(tree, text, size, col);
        if (tb != null)
        {
            tb.SetAutoWrapText(true);
            tb.WrapTextAt = wrapWidth;
            tb.LineHeightPercentage = 1.18f;
            tb.SetJustification(justify);
        }
        return tb;
    }

    UButton MakeLabeledButton(UWidgetTree tree, string label, int fontSize, FLinearColor bgCol, out UTextBlock outLabel)
    {
        outLabel = null;
        var btn = UGameplayStatics.SpawnObject(Unreal.ClassOf<UButton>(), tree) as UButton;
        if (btn == null) return null;
        btn.SetBackgroundColor(bgCol);
        var txt = Ui.Text(tree, label, fontSize, Ui.Color(1f, 1f, 1f, 1f));
        if (txt != null)
        {
            txt.SetJustification(ETextJustify.Center);
            btn.AddChild(txt);
            outLabel = txt;
        }
        return WithSounds(btn);
    }

    protected override UWidget Build(UWidgetTree tree)
    {
        confirmExitArmed = false;
        commitBlockedUntil = -10.0;
        lastActionAt = -10.0;
        duplicateBlockedCount = 0;
        disabledBlockedCount = 0;

        mainNav = UGameplayStatics.SpawnObject(Unreal.ClassOf<RiftPadNav>(), this) as RiftPadNav;
        if (mainNav != null) mainNav.Reset();

        var mod = FindMod();
        var col = Ui.Column(tree);
        if (col == null) return null;

        // Clean top header bar with always-visible Close button
        var headerRow = Ui.Row(tree);
        if (headerRow != null)
        {
            AddH(headerRow, Ui.Text(tree, "《无尽裂隙》控制中心（0.4.9）", 36, Ui.Color(0.94f, 0.80f, 1.0f, 1f)), 44f);
            UTextBlock tmpTopC;
            var colTopClose = Ui.Color(0.55f, 0.16f, 0.20f, 1f);
            bTopClose = MakeLabeledButton(tree, "× 关闭面板 (Esc / B)", 21, colTopClose, out tmpTopC);
            if (bTopClose != null)
            {
                bTopClose.OnClicked += ClickCloseHub;
                bTopClose.IsFocusable = true;
                AddH(headerRow, WrapBox(tree, bTopClose, 310f), 0f);
            }
            AddV(col, headerRow, 10f, EHorizontalAlignment.HAlign_Center);
        }

        float topWrap = PanelWidth - 110f;
        AddV(col, MakeControlWrappedText(tree, "随时按 [F8] 或手柄 [L3 / 视图键] 开关 · 无需进入设置菜单", 19, Ui.Color(0.70f, 0.95f, 0.88f, 1f), topWrap, ETextJustify.Center), 10f, EHorizontalAlignment.HAlign_Fill);

        string summary = mod != null ? mod.GetControlSummaryText() : "主世界待机  |  标准8关  |  隔离保护已开启";
        statusText = MakeControlWrappedText(tree, summary, 20, Ui.Color(0.92f, 0.96f, 1.0f, 1f), topWrap - 36f, ETextJustify.Center);
        AddV(col, Ui.Panel(tree, statusText, Ui.Color(0.06f, 0.08f, 0.16f, 0.96f), 14f), 20f, EHorizontalAlignment.HAlign_Fill);

        bool canEnter = mod == null || mod.CanEnterRiftFromControl();
        bool canReward = mod != null && mod.CanOpenRewardMenuFromControl();
        bool canExit = mod != null && mod.CanExitRiftFromControl();
        bool canStop = mod != null && mod.CanStopRiftFromControl();

        // Row 0: Primary Rift Launch & Reward UI
        var row0 = Ui.Row(tree);
        if (row0 != null)
        {
            UTextBlock tmp;
            var colLoad = Ui.Color(0.48f, 0.22f, 0.62f, 1f);
            bEnterLoadout = MakeLabeledButton(tree, "选择开局流派并进入", 25, colLoad, out tmp);
            if (bEnterLoadout != null)
            {
                bEnterLoadout.OnClicked += ClickOpenLoadout;
                bEnterLoadout.OnHovered += HoverLoadout;
                if (mainNav != null) mainNav.Add("hub:loadout", bEnterLoadout, 0, 0, canEnter, colLoad);
                AddH(row0, WrapBox(tree, bEnterLoadout, 440f), 18f);
            }

            var colDir = Ui.Color(0.18f, 0.38f, 0.62f, 1f);
            bDirectEnter = MakeLabeledButton(tree, "复制自带装备直入", 25, colDir, out tmp);
            if (bDirectEnter != null)
            {
                bDirectEnter.OnClicked += ClickDirectEnter;
                bDirectEnter.OnHovered += HoverDirect;
                if (mainNav != null) mainNav.Add("hub:direct", bDirectEnter, 0, 1, canEnter, colDir);
                AddH(row0, WrapBox(tree, bDirectEnter, 430f), 18f);
            }

            var colRew = Ui.Color(0.16f, 0.46f, 0.30f, 1f);
            bOpenReward = MakeLabeledButton(tree, "打开过关选卡/选门", 25, colRew, out tmp);
            if (bOpenReward != null)
            {
                bOpenReward.OnClicked += ClickOpenReward;
                bOpenReward.OnHovered += HoverReward;
                if (mainNav != null) mainNav.Add("hub:reward", bOpenReward, 0, 2, canReward, colRew);
                AddH(row0, WrapBox(tree, bOpenReward, 430f), 0f);
            }
            AddV(col, row0, 18f, EHorizontalAlignment.HAlign_Center);
        }

        // Row 1: Mode & Display Toggles (3 clean symmetrical buttons)
        var row1 = Ui.Row(tree);
        if (row1 != null)
        {
            var colEnd = Ui.Color(0.28f, 0.25f, 0.46f, 1f);
            string endLabel = (mod != null && mod.IsEndlessModeEnabled()) ? "无尽模式：已开启" : "无尽模式：标准8关";
            bToggleEndless = MakeLabeledButton(tree, endLabel, 23, colEnd, out tEndless);
            if (bToggleEndless != null)
            {
                bToggleEndless.OnClicked += ClickToggleEndless;
                bToggleEndless.OnHovered += HoverEndless;
                if (mainNav != null) mainNav.Add("hub:endless", bToggleEndless, 1, 0, true, colEnd);
                AddH(row1, WrapBox(tree, bToggleEndless, 440f), 18f);
            }

            var colHud = Ui.Color(0.20f, 0.32f, 0.40f, 1f);
            string hudLabel = (mod != null && mod.IsHudDebugEnabled()) ? "HUD 调试：显示" : "HUD 调试：隐藏";
            bToggleHudDebug = MakeLabeledButton(tree, hudLabel, 23, colHud, out tHudDebug);
            if (bToggleHudDebug != null)
            {
                bToggleHudDebug.OnClicked += ClickToggleHudDebug;
                bToggleHudDebug.OnHovered += HoverHudDebug;
                if (mainNav != null) mainNav.Add("hub:hud", bToggleHudDebug, 1, 1, true, colHud);
                AddH(row1, WrapBox(tree, bToggleHudDebug, 430f), 18f);
            }

            var colMute = Ui.Color(0.36f, 0.28f, 0.18f, 1f);
            string muteLabel = (mod != null && mod.IsFeedbackMuted()) ? "裂隙音效：静音" : "裂隙音效：开启";
            bToggleMute = MakeLabeledButton(tree, muteLabel, 23, colMute, out tMute);
            if (bToggleMute != null)
            {
                bToggleMute.OnClicked += ClickToggleMute;
                bToggleMute.OnHovered += HoverMute;
                if (mainNav != null) mainNav.Add("hub:mute", bToggleMute, 1, 2, true, colMute);
                AddH(row1, WrapBox(tree, bToggleMute, 430f), 0f);
            }
            AddV(col, row1, 18f, EHorizontalAlignment.HAlign_Center);
        }

        // Row 2: In-Rift Exit / Stop + Always-Enabled Bottom Close
        var row2 = Ui.Row(tree);
        if (row2 != null)
        {
            var colExit = Ui.Color(0.48f, 0.16f, 0.18f, 1f);
            bExitRift = MakeLabeledButton(tree, "安全退出并返回主世界", 23, colExit, out tExitRift);
            if (bExitRift != null)
            {
                bExitRift.OnClicked += ClickExitRift;
                bExitRift.OnHovered += HoverExit;
                if (mainNav != null) mainNav.Add("hub:exit", bExitRift, 2, 0, canExit, colExit);
                AddH(row2, WrapBox(tree, bExitRift, 440f), 18f);
            }

            UTextBlock tmpS;
            var colStop = Ui.Color(0.38f, 0.22f, 0.14f, 1f);
            bStopRift = MakeLabeledButton(tree, "停止当前裂隙并清怪", 23, colStop, out tmpS);
            if (bStopRift != null)
            {
                bStopRift.OnClicked += ClickStopRift;
                bStopRift.OnHovered += HoverStop;
                if (mainNav != null) mainNav.Add("hub:stop", bStopRift, 2, 1, canStop, colStop);
                AddH(row2, WrapBox(tree, bStopRift, 430f), 18f);
            }

            UTextBlock tmpC;
            var colClose = Ui.Color(0.22f, 0.26f, 0.38f, 1f);
            bCloseHub = MakeLabeledButton(tree, "关闭面板（Esc / 手柄 B）", 23, colClose, out tmpC);
            if (bCloseHub != null)
            {
                bCloseHub.OnClicked += ClickCloseHub;
                bCloseHub.OnHovered += HoverClose;
                if (mainNav != null) mainNav.Add("hub:close", bCloseHub, 2, 2, true, colClose);
                AddH(row2, WrapBox(tree, bCloseHub, 430f), 0f);
            }
            AddV(col, row2, 4f, EHorizontalAlignment.HAlign_Center);
        }

        if (mainNav != null)
        {
            mainNav.BuildGridNavigation(false);
            string initKey = canEnter ? "hub:loadout" : (canReward ? "hub:reward" : "hub:close");
            mainNav.GetDesiredFocusButton(initKey);
        }

        var panel = Ui.Panel(tree, col, Ui.Color(0.03f, 0.03f, 0.08f, 0.96f), 32f);
        return Ui.Center(tree, panel, PanelWidth);
    }

    UWidget WrapBox(UWidgetTree tree, UWidget child, float width)
    {
        var box = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
        if (box != null && child != null)
        {
            box.SetWidthOverride(width);
            box.AddChild(child);
            return box;
        }
        return child;
    }

    void AddV(UVerticalBox col, UWidget child, float bottomPad, EHorizontalAlignment align)
    {
        if (col == null || child == null) return;
        var slot = col.AddChildToVerticalBox(child);
        if (slot != null)
        {
            slot.SetPadding(new FMargin { Left = 0f, Top = 0f, Right = 0f, Bottom = bottomPad });
            slot.SetHorizontalAlignment(align);
        }
    }

    void AddH(UHorizontalBox row, UWidget child, float rightPad)
    {
        if (row == null || child == null) return;
        var slot = row.AddChildToHorizontalBox(child);
        if (slot != null)
        {
            slot.SetPadding(new FMargin { Left = 0f, Top = 0f, Right = rightPad, Bottom = 0f });
            slot.SetVerticalAlignment(EVerticalAlignment.VAlign_Fill);
        }
    }

    bool CanAccept(string key, bool commitsMenu)
    {
        double now = World.RealTime(this);
        if (commitBlockedUntil > 0.0 && (now == commitBlockedUntil - 0.35 || now < commitBlockedUntil))
        {
            duplicateBlockedCount++;
            return false;
        }
        if (mainNav != null && !mainNav.IsKeyEnabled(key))
        {
            disabledBlockedCount++;
            return false;
        }
        if (!commitsMenu && lastActionAt > 0.0 && now > lastActionAt && (now - lastActionAt) < 0.14)
        {
            duplicateBlockedCount++;
            return false;
        }
        lastActionAt = now;
        if (commitsMenu) commitBlockedUntil = now + 0.35;
        return true;
    }

    void RefreshLightState(ModActor mod, string focusAfter)
    {
        if (mod == null) return;
        if (statusText != null) statusText.SetText(mod.GetControlSummaryText());
        if (tEndless != null) tEndless.SetText(mod.IsEndlessModeEnabled() ? "无尽模式：已开启" : "无尽模式：标准8关");
        if (tHudDebug != null) tHudDebug.SetText(mod.IsHudDebugEnabled() ? "HUD 调试：显示" : "HUD 调试：隐藏");
        if (tMute != null) tMute.SetText(mod.IsFeedbackMuted() ? "裂隙音效：静音" : "裂隙音效：开启");
        if (!confirmExitArmed && tExitRift != null) tExitRift.SetText("安全退出并返回主世界");

        if (mainNav != null)
        {
            mainNav.SetEnabled("hub:loadout", mod.CanEnterRiftFromControl());
            mainNav.SetEnabled("hub:direct", mod.CanEnterRiftFromControl());
            mainNav.SetEnabled("hub:reward", mod.CanOpenRewardMenuFromControl());
            mainNav.SetEnabled("hub:exit", mod.CanExitRiftFromControl());
            mainNav.SetEnabled("hub:stop", mod.CanStopRiftFromControl());
            mainNav.SetEnabled("hub:close", true);
            mainNav.BuildGridNavigation(false);
            if (!string.IsNullOrEmpty(focusAfter))
            {
                mainNav.FocusKeyImmediate(World.PlayerController(this), mainNav.ResolveValidKey(focusAfter), false);
            }
        }
    }

    void CloseHubUnconditional()
    {
        var m = FindMod();
        Close();
        if (m != null) m.NotifyControlMenuClosed();
    }

    void HoverLoadout() { if (mainNav != null) mainNav.NotifyHovered("hub:loadout", World.PlayerController(this), false); }
    void HoverDirect() { if (mainNav != null) mainNav.NotifyHovered("hub:direct", World.PlayerController(this), false); }
    void HoverReward() { if (mainNav != null) mainNav.NotifyHovered("hub:reward", World.PlayerController(this), false); }
    void HoverEndless() { if (mainNav != null) mainNav.NotifyHovered("hub:endless", World.PlayerController(this), false); }
    void HoverHudDebug() { if (mainNav != null) mainNav.NotifyHovered("hub:hud", World.PlayerController(this), false); }
    void HoverMute() { if (mainNav != null) mainNav.NotifyHovered("hub:mute", World.PlayerController(this), false); }
    void HoverExit() { if (mainNav != null) mainNav.NotifyHovered("hub:exit", World.PlayerController(this), false); }
    void HoverStop() { if (mainNav != null) mainNav.NotifyHovered("hub:stop", World.PlayerController(this), false); }
    void HoverClose() { if (mainNav != null) mainNav.NotifyHovered("hub:close", World.PlayerController(this), false); }

    void ClickOpenLoadout() { if (!CanAccept("hub:loadout", true)) return; var m = FindMod(); Close(); if (m != null) m.OpenLoadoutFromControl(); }
    void ClickDirectEnter() { if (!CanAccept("hub:direct", true)) return; var m = FindMod(); Close(); if (m != null) m.DirectEnterFromControl(); }
    void ClickOpenReward() { if (!CanAccept("hub:reward", true)) return; var m = FindMod(); Close(); if (m != null) m.OpenRewardFromControl(); }
    void ClickToggleEndless() { if (!CanAccept("hub:endless", false)) return; var m = FindMod(); if (m != null) { m.OnButtonPressed("ToggleEndlessMode"); RefreshLightState(m, "hub:endless"); } }
    void ClickToggleHudDebug() { if (!CanAccept("hub:hud", false)) return; var m = FindMod(); if (m != null) { m.OnButtonPressed("ToggleHudDebug"); RefreshLightState(m, "hub:hud"); } }
    void ClickToggleMute() { if (!CanAccept("hub:mute", false)) return; var m = FindMod(); if (m != null) { m.OnButtonPressed("ToggleFeedbackMute"); RefreshLightState(m, "hub:mute"); } }
    void ClickExitRift()
    {
        if (!CanAccept("hub:exit", false)) return;
        var m = FindMod();
        if (m == null) return;
        if (!confirmExitArmed)
        {
            confirmExitArmed = true;
            if (tExitRift != null) tExitRift.SetText("【再次点击确认退出主世界】");
            if (mainNav != null) mainNav.SetNormalColor("hub:exit", Ui.Color(0.80f, 0.16f, 0.16f, 1f));
            return;
        }
        commitBlockedUntil = World.RealTime(this) + 0.35;
        Close();
        m.OnButtonPressed("ExitRift");
    }
    void ClickStopRift() { if (!CanAccept("hub:stop", true)) return; var m = FindMod(); Close(); if (m != null) m.OnButtonPressed("BossStop"); }
    void ClickCloseHub() { CloseHubUnconditional(); }
}
