using NeoRune;
using System.Collections.Generic;
using UE.CoreUObject;
using UE.Engine;
using UE.SlateCore;
using UE.UMG;

namespace RiftBossProbe;

/// <summary>
/// Interactive in-game Loadout selection screen opened on GameLayers.InGameMenu when entering Endless Rift.
/// 0.4.1: Enlarged to 1120px width and 22-34pt fonts for comfortable readability; MCD2 visual restyle deferred to next phase.
/// </summary>
public class RiftLoadoutMenu : ModMenu
{
    public const float PanelWidth = 1120f;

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

    protected override UWidget Build(UWidgetTree tree)
    {
        var mod = FindMod();
        var col = Ui.Column(tree);
        if (col == null) return null;

        string sub = mod != null ? mod.GetLoadoutSummaryText() : "选择开局制式武装，或空手直接进入无限裂隙";
        AddRow(col, Ui.Text(tree, "《无尽裂隙》开局武装整备", 34, Ui.Color(0.86f, 0.72f, 1.0f, 1f)), 14f);
        AddRow(col, Ui.Text(tree, sub, 22, Ui.Color(0.82f, 0.88f, 0.96f, 1f)), 22f);

        var b1 = WithSounds(Ui.Button(tree, "【破阵者】重甲近战 · 近战伤害 3.5x", 26));
        if (b1 != null) { b1.SetBackgroundColor(Ui.Color(0.45f, 0.16f, 0.14f, 1f)); b1.OnClicked += PickVanguard; AddRow(col, b1, 14f); }

        var b2 = WithSounds(Ui.Button(tree, "【巡林客】游击箭术 · 远程 3.5x / 近战 2.5x", 26));
        if (b2 != null) { b2.SetBackgroundColor(Ui.Color(0.14f, 0.36f, 0.22f, 1f)); b2.OnClicked += PickRanger; AddRow(col, b2, 14f); }

        var b3 = WithSounds(Ui.Button(tree, "【引雷师】雷霆法术 · 全伤害 3.0x", 26));
        if (b3 != null) { b3.SetBackgroundColor(Ui.Color(0.16f, 0.28f, 0.48f, 1f)); b3.OnClicked += PickStorm; AddRow(col, b3, 14f); }

        var b4 = WithSounds(Ui.Button(tree, "【兽群守望者】野性协同 · 近战 3.0x", 26));
        if (b4 != null) { b4.SetBackgroundColor(Ui.Color(0.36f, 0.28f, 0.12f, 1f)); b4.OnClicked += PickKeeper; AddRow(col, b4, 14f); }

        var b5 = WithSounds(Ui.Button(tree, "【直接进入】空手 1.0x 原汁原味挑战（不发装）", 26));
        if (b5 != null) { b5.SetBackgroundColor(Ui.Color(0.24f, 0.24f, 0.28f, 1f)); b5.OnClicked += PickDirect; AddRow(col, b5, 18f); }

        var bCancel = WithSounds(Ui.Button(tree, "暂不进入（Esc 关闭）", 22));
        if (bCancel != null) { bCancel.SetBackgroundColor(Ui.Color(0.12f, 0.12f, 0.15f, 1f)); bCancel.OnClicked += CancelMenu; AddRow(col, bCancel, 6f); }

        var panel = Ui.Panel(tree, col, Ui.Color(0.04f, 0.03f, 0.09f, 0.94f), 40f);
        return Ui.Center(tree, panel, PanelWidth);
    }

    void AddRow(UVerticalBox col, UWidget child, float bottomPad)
    {
        if (col == null || child == null) return;
        var slot = col.AddChildToVerticalBox(child);
        if (slot != null)
        {
            slot.SetPadding(new FMargin { Left = 0f, Top = 0f, Right = 0f, Bottom = bottomPad });
            slot.SetHorizontalAlignment(EHorizontalAlignment.HAlign_Fill);
        }
    }

    void PickVanguard() { var m = FindMod(); Close(); if (m != null) m.ConfirmLoadoutFromUi("expedition", "vanguard"); }
    void PickRanger() { var m = FindMod(); Close(); if (m != null) m.ConfirmLoadoutFromUi("expedition", "ranger"); }
    void PickStorm() { var m = FindMod(); Close(); if (m != null) m.ConfirmLoadoutFromUi("expedition", "storm"); }
    void PickKeeper() { var m = FindMod(); Close(); if (m != null) m.ConfirmLoadoutFromUi("expedition", "keeper"); }
    void PickDirect() { var m = FindMod(); Close(); if (m != null) m.ConfirmLoadoutFromUi("expedition", "none"); }
    void CancelMenu() { var m = FindMod(); Close(); if (m != null) m.CancelLoadoutUi(); }
}

/// <summary>
/// Interactive in-game Post-Room Reward, 3-Card Choice, Merchant Service, and Two-Door Route menu.
/// 0.4.1: Enlarged to 1180px width and 20-32pt fonts; only opens after verified real combat wave clear.
/// </summary>
public class RiftRewardMenu : ModMenu
{
    public const float PanelWidth = 1180f;

    UTextBlock statusLine;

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

    protected override UWidget Build(UWidgetTree tree)
    {
        var mod = FindMod();
        var col = Ui.Column(tree);
        if (col == null) return null;

        string title = mod != null ? mod.GetRewardTitleText() : "本关肃清！选择强化卡与下一关传送门";
        string summary = mod != null ? mod.GetRewardSummaryText() : "";
        string c1 = mod != null ? mod.GetCardLabel(1) : "强化卡 1";
        string c2 = mod != null ? mod.GetCardLabel(2) : "强化卡 2";
        string c3 = mod != null ? mod.GetCardLabel(3) : "强化卡 3";
        string dLeft = mod != null ? mod.GetDoorLabel(0) : "左门（常规路线）";
        string dRight = mod != null ? mod.GetDoorLabel(1) : "右门（风险双波次 +1碎片）";

        AddRow(col, Ui.Text(tree, title, 32, Ui.Color(0.98f, 0.82f, 0.38f, 1f)), 10f);
        statusLine = Ui.Text(tree, summary, 20, Ui.Color(0.84f, 0.90f, 0.96f, 1f));
        AddRow(col, statusLine, 18f);

        AddRow(col, Ui.Text(tree, "一、三选一裂隙强化（真实生效）", 24, Ui.Color(0.76f, 0.65f, 1.0f, 1f)), 10f);
        var b1 = WithSounds(Ui.Button(tree, "选卡 1：" + c1, 24));
        if (b1 != null) { b1.SetBackgroundColor(Ui.Color(0.20f, 0.18f, 0.36f, 1f)); b1.OnClicked += ClickCard1; AddRow(col, b1, 12f); }

        var b2 = WithSounds(Ui.Button(tree, "选卡 2：" + c2, 24));
        if (b2 != null) { b2.SetBackgroundColor(Ui.Color(0.18f, 0.28f, 0.34f, 1f)); b2.OnClicked += ClickCard2; AddRow(col, b2, 12f); }

        var b3 = WithSounds(Ui.Button(tree, "选卡 3：" + c3, 24));
        if (b3 != null) { b3.SetBackgroundColor(Ui.Color(0.32f, 0.20f, 0.16f, 1f)); b3.OnClicked += ClickCard3; AddRow(col, b3, 14f); }

        var utilRow = Ui.Row(tree);
        if (utilRow != null)
        {
            var bReroll = WithSounds(Ui.Button(tree, "重抽卡牌(3碎片)", 20));
            if (bReroll != null) { bReroll.SetBackgroundColor(Ui.Color(0.26f, 0.20f, 0.32f, 1f)); bReroll.OnClicked += ClickReroll; AddCol(utilRow, bReroll, 12f); }
            var bSkip = WithSounds(Ui.Button(tree, "跳过选卡", 20));
            if (bSkip != null) { bSkip.SetBackgroundColor(Ui.Color(0.18f, 0.18f, 0.22f, 1f)); bSkip.OnClicked += ClickSkip; AddCol(utilRow, bSkip, 12f); }
            var bBandage = WithSounds(Ui.Button(tree, "商人包扎回血(1片)", 20));
            if (bBandage != null) { bBandage.SetBackgroundColor(Ui.Color(0.14f, 0.34f, 0.20f, 1f)); bBandage.OnClicked += ClickBandage; AddCol(utilRow, bBandage, 12f); }
            var bImprove = WithSounds(Ui.Button(tree, "武器强化+10%(3片)", 20));
            if (bImprove != null) { bImprove.SetBackgroundColor(Ui.Color(0.38f, 0.24f, 0.10f, 1f)); bImprove.OnClicked += ClickImprove; AddCol(utilRow, bImprove, 0f); }
            AddRow(col, utilRow, 18f);
        }

        AddRow(col, Ui.Text(tree, "二、选择下一关裂隙传送门并立即出发", 24, Ui.Color(0.45f, 0.85f, 0.98f, 1f)), 10f);
        var bLeft = WithSounds(Ui.Button(tree, "踏入左门 → " + dLeft, 25));
        if (bLeft != null) { bLeft.SetBackgroundColor(Ui.Color(0.14f, 0.30f, 0.42f, 1f)); bLeft.OnClicked += ClickGoLeft; AddRow(col, bLeft, 12f); }

        var bRight = WithSounds(Ui.Button(tree, "踏入右门 → " + dRight, 25));
        if (bRight != null) { bRight.SetBackgroundColor(Ui.Color(0.42f, 0.16f, 0.26f, 1f)); bRight.OnClicked += ClickGoRight; AddRow(col, bRight, 16f); }

        var bExit = WithSounds(Ui.Button(tree, "结束本次远征并返回主世界", 22));
        if (bExit != null) { bExit.SetBackgroundColor(Ui.Color(0.20f, 0.12f, 0.12f, 1f)); bExit.OnClicked += ClickExit; AddRow(col, bExit, 4f); }

        var panel = Ui.Panel(tree, col, Ui.Color(0.04f, 0.04f, 0.10f, 0.94f), 36f);
        return Ui.Center(tree, panel, PanelWidth);
    }

    void AddRow(UVerticalBox col, UWidget child, float bottomPad)
    {
        if (col == null || child == null) return;
        var slot = col.AddChildToVerticalBox(child);
        if (slot != null)
        {
            slot.SetPadding(new FMargin { Left = 0f, Top = 0f, Right = 0f, Bottom = bottomPad });
            slot.SetHorizontalAlignment(EHorizontalAlignment.HAlign_Fill);
        }
    }

    void AddCol(UHorizontalBox row, UWidget child, float rightPad)
    {
        if (row == null || child == null) return;
        var slot = row.AddChildToHorizontalBox(child);
        if (slot != null)
        {
            slot.SetPadding(new FMargin { Left = 0f, Top = 0f, Right = rightPad, Bottom = 0f });
        }
    }

    void RefreshLine(ModActor mod)
    {
        if (statusLine != null && mod != null) statusLine.SetText(mod.GetRewardSummaryText());
    }

    void ClickCard1() { var m = FindMod(); if (m != null) { m.OnButtonPressed("PickCard1"); RefreshLine(m); } }
    void ClickCard2() { var m = FindMod(); if (m != null) { m.OnButtonPressed("PickCard2"); RefreshLine(m); } }
    void ClickCard3() { var m = FindMod(); if (m != null) { m.OnButtonPressed("PickCard3"); RefreshLine(m); } }
    void ClickSkip() { var m = FindMod(); if (m != null) { m.OnButtonPressed("SkipCards"); RefreshLine(m); } }
    void ClickReroll() { var m = FindMod(); if (m != null) { m.OnButtonPressed("RerollCards"); Close(); m.ReopenRewardMenuFromUi(); } }
    void ClickBandage() { var m = FindMod(); if (m != null) { m.OnButtonPressed("MerchantBandage"); RefreshLine(m); } }
    void ClickImprove() { var m = FindMod(); if (m != null) { m.OnButtonPressed("MerchantImprove"); RefreshLine(m); } }
    void ClickGoLeft() { var m = FindMod(); Close(); if (m != null) m.ProceedFromRewardMenu(0); }
    void ClickGoRight() { var m = FindMod(); Close(); if (m != null) m.ProceedFromRewardMenu(1); }
    void ClickExit() { var m = FindMod(); Close(); if (m != null) m.OnButtonPressed("ExitRift"); }
}
