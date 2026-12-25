using NeoRune;
using System.Collections.Generic;
using UE.CoreUObject;
using UE.Engine;
using UE.SlateCore;
using UE.UMG;

namespace RiftBossProbe;

/// <summary>
/// Interactive in-game Loadout selection screen opened on GameLayers.InGameMenu when entering Endless Rift.
/// 0.4.2: Connects directly to the independent RiftArmory (4 full entity preset kits with Pet Talisman slots
/// + Copy-In External Gear mode keeping Overworld gear 100% isolated).
/// </summary>
public class RiftLoadoutMenu : ModMenu
{
    public const float PanelWidth = 1160f;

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

        string sub = mod != null ? mod.GetLoadoutSummaryText() : "选择独立实体制式套，或复制自带装备进入无限裂隙（里外完全隔离）";
        AddRow(col, Ui.Text(tree, "《无尽裂隙》独立装备库 · 开局整备", 34, Ui.Color(0.86f, 0.72f, 1.0f, 1f)), 12f);
        AddRow(col, Ui.Text(tree, sub, 21, Ui.Color(0.82f, 0.88f, 0.96f, 1f)), 20f);

        var b1 = WithSounds(Ui.Button(tree, "【破阵者】大斧 + 坚毅重甲 + 蘑菇/号角 + 铁傀儡护符（实体换装）", 24));
        if (b1 != null) { b1.SetBackgroundColor(Ui.Color(0.45f, 0.16f, 0.14f, 1f)); b1.OnClicked += PickVanguard; AddRow(col, b1, 13f); }

        var b2 = WithSounds(Ui.Button(tree, "【巡林客】长弓 + 拾荒轻甲 + 雷电/烟花箭袋 + 战狼护符（实体换装）", 24));
        if (b2 != null) { b2.SetBackgroundColor(Ui.Color(0.14f, 0.36f, 0.22f, 1f)); b2.OnClicked += PickRanger; AddRow(col, b2, 13f); }

        var b3 = WithSounds(Ui.Button(tree, "【引雷师】战杖 + 唤魔套 + 雷霆法杖/暴雪 + 战狼护符（实体换装）", 24));
        if (b3 != null) { b3.SetBackgroundColor(Ui.Color(0.16f, 0.28f, 0.48f, 1f)); b3.OnClicked += PickStorm; AddRow(col, b3, 13f); }

        var b4 = WithSounds(Ui.Button(tree, "【兽群守望者】长戟 + 狼爪套 + 战狼&铁傀儡双宠物护符（实体换装）", 24));
        if (b4 != null) { b4.SetBackgroundColor(Ui.Color(0.36f, 0.28f, 0.12f, 1f)); b4.OnClicked += PickKeeper; AddRow(col, b4, 13f); }

        var b5 = WithSounds(Ui.Button(tree, "【带入自带装备】完整复制主世界装备与宠物护符进裂隙（独立副本不改原装）", 24));
        if (b5 != null) { b5.SetBackgroundColor(Ui.Color(0.24f, 0.24f, 0.30f, 1f)); b5.OnClicked += PickCopy; AddRow(col, b5, 18f); }

        var bCancel = WithSounds(Ui.Button(tree, "暂不进入（Esc 关闭）", 22));
        if (bCancel != null) { bCancel.SetBackgroundColor(Ui.Color(0.12f, 0.12f, 0.15f, 1f)); bCancel.OnClicked += CancelMenu; AddRow(col, bCancel, 6f); }

        var panel = Ui.Panel(tree, col, Ui.Color(0.04f, 0.03f, 0.09f, 0.94f), 38f);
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
    void PickCopy() { var m = FindMod(); Close(); if (m != null) m.ConfirmLoadoutFromUi("hero", "copy"); }
    void CancelMenu() { var m = FindMod(); Close(); if (m != null) m.CancelLoadoutUi(); }
}

/// <summary>
/// Interactive in-game Post-Room Reward, 3-Card Choice (STRICT 1-pick lock with UI rebuild!),
/// Independent Armory Merchant/Pet Talisman swap, and Two-Door Route menu.
/// </summary>
public class RiftRewardMenu : ModMenu
{
    public const float PanelWidth = 1200f;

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
        string armoryLine = mod != null ? mod.GetArmorySummaryText() : "";
        bool claimed = mod != null && mod.IsCardClaimedThisRoom();
        string claimedText = mod != null ? mod.GetClaimedCardBannerText() : "";
        string dLeft = mod != null ? mod.GetDoorLabel(0) : "左门（2波次常规）";
        string dRight = mod != null ? mod.GetDoorLabel(1) : "右门（3波次风险 +1碎片）";

        AddRow(col, Ui.Text(tree, title, 32, Ui.Color(0.98f, 0.82f, 0.38f, 1f)), 8f);
        statusLine = Ui.Text(tree, summary, 20, Ui.Color(0.84f, 0.90f, 0.96f, 1f));
        AddRow(col, statusLine, 6f);
        if (!string.IsNullOrEmpty(armoryLine))
        {
            AddRow(col, Ui.Text(tree, armoryLine, 18, Ui.Color(0.62f, 0.92f, 0.84f, 1f)), 16f);
        }

        if (!claimed)
        {
            string c1 = mod != null ? mod.GetCardLabel(1) : "强化卡 1";
            string c2 = mod != null ? mod.GetCardLabel(2) : "强化卡 2";
            string c3 = mod != null ? mod.GetCardLabel(3) : "强化卡 3";

            AddRow(col, Ui.Text(tree, "一、三选一裂隙强化（每关严格限选 1 张，选后锁定）", 23, Ui.Color(0.76f, 0.65f, 1.0f, 1f)), 10f);
            var b1 = WithSounds(Ui.Button(tree, "选卡 1：" + c1, 23));
            if (b1 != null) { b1.SetBackgroundColor(Ui.Color(0.20f, 0.18f, 0.36f, 1f)); b1.OnClicked += ClickCard1; AddRow(col, b1, 10f); }

            var b2 = WithSounds(Ui.Button(tree, "选卡 2：" + c2, 23));
            if (b2 != null) { b2.SetBackgroundColor(Ui.Color(0.18f, 0.28f, 0.34f, 1f)); b2.OnClicked += ClickCard2; AddRow(col, b2, 10f); }

            var b3 = WithSounds(Ui.Button(tree, "选卡 3：" + c3, 23));
            if (b3 != null) { b3.SetBackgroundColor(Ui.Color(0.32f, 0.20f, 0.16f, 1f)); b3.OnClicked += ClickCard3; AddRow(col, b3, 12f); }
        }
        else
        {
            // Hard lock: once picked, all 3 card buttons are removed and replaced by a clear confirmation banner!
            AddRow(col, Ui.Text(tree, claimedText, 24, Ui.Color(0.38f, 0.96f, 0.56f, 1f)), 16f);
        }

        var utilRow = Ui.Row(tree);
        if (utilRow != null)
        {
            if (!claimed)
            {
                var bReroll = WithSounds(Ui.Button(tree, "重抽卡牌(3片)", 19));
                if (bReroll != null) { bReroll.SetBackgroundColor(Ui.Color(0.26f, 0.20f, 0.32f, 1f)); bReroll.OnClicked += ClickReroll; AddCol(utilRow, bReroll, 10f); }
                var bSkip = WithSounds(Ui.Button(tree, "跳过选卡", 19));
                if (bSkip != null) { bSkip.SetBackgroundColor(Ui.Color(0.18f, 0.18f, 0.22f, 1f)); bSkip.OnClicked += ClickSkip; AddCol(utilRow, bSkip, 10f); }
            }
            var bBandage = WithSounds(Ui.Button(tree, "包扎回血(1片)", 19));
            if (bBandage != null) { bBandage.SetBackgroundColor(Ui.Color(0.14f, 0.34f, 0.20f, 1f)); bBandage.OnClicked += ClickBandage; AddCol(utilRow, bBandage, 10f); }
            var bImprove = WithSounds(Ui.Button(tree, "裂隙武器强化(3片)", 19));
            if (bImprove != null) { bImprove.SetBackgroundColor(Ui.Color(0.38f, 0.24f, 0.10f, 1f)); bImprove.OnClicked += ClickImprove; AddCol(utilRow, bImprove, 10f); }
            var bWolf = WithSounds(Ui.Button(tree, "战狼护符(2片)", 19));
            if (bWolf != null) { bWolf.SetBackgroundColor(Ui.Color(0.22f, 0.30f, 0.42f, 1f)); bWolf.OnClicked += ClickEquipWolf; AddCol(utilRow, bWolf, 10f); }
            var bGolem = WithSounds(Ui.Button(tree, "铁傀儡护符(2片)", 19));
            if (bGolem != null) { bGolem.SetBackgroundColor(Ui.Color(0.32f, 0.28f, 0.22f, 1f)); bGolem.OnClicked += ClickEquipGolem; AddCol(utilRow, bGolem, 0f); }
            AddRow(col, utilRow, 18f);
        }

        AddRow(col, Ui.Text(tree, "二、选择下一关裂隙传送门（RiftCircuit8 独立房间）", 23, Ui.Color(0.45f, 0.85f, 0.98f, 1f)), 10f);
        var bLeft = WithSounds(Ui.Button(tree, "踏入左门 → " + dLeft, 24));
        if (bLeft != null) { bLeft.SetBackgroundColor(Ui.Color(0.14f, 0.30f, 0.42f, 1f)); bLeft.OnClicked += ClickGoLeft; AddRow(col, bLeft, 10f); }

        var bRight = WithSounds(Ui.Button(tree, "踏入右门 → " + dRight, 24));
        if (bRight != null) { bRight.SetBackgroundColor(Ui.Color(0.42f, 0.16f, 0.26f, 1f)); bRight.OnClicked += ClickGoRight; AddRow(col, bRight, 14f); }

        var bExit = WithSounds(Ui.Button(tree, "结束本次远征并无损还原主世界装备", 22));
        if (bExit != null) { bExit.SetBackgroundColor(Ui.Color(0.20f, 0.12f, 0.12f, 1f)); bExit.OnClicked += ClickExit; AddRow(col, bExit, 4f); }

        var panel = Ui.Panel(tree, col, Ui.Color(0.04f, 0.04f, 0.10f, 0.94f), 34f);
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

    // Reopen menu after claiming/skipping a card so the 3 card buttons immediately vanish and show the locked banner!
    void ClickCard1() { var m = FindMod(); if (m != null) { m.OnButtonPressed("PickCard1"); Close(); m.ReopenRewardMenuFromUi(); } }
    void ClickCard2() { var m = FindMod(); if (m != null) { m.OnButtonPressed("PickCard2"); Close(); m.ReopenRewardMenuFromUi(); } }
    void ClickCard3() { var m = FindMod(); if (m != null) { m.OnButtonPressed("PickCard3"); Close(); m.ReopenRewardMenuFromUi(); } }
    void ClickSkip() { var m = FindMod(); if (m != null) { m.OnButtonPressed("SkipCards"); Close(); m.ReopenRewardMenuFromUi(); } }
    void ClickReroll() { var m = FindMod(); if (m != null) { m.OnButtonPressed("RerollCards"); Close(); m.ReopenRewardMenuFromUi(); } }
    void ClickBandage() { var m = FindMod(); if (m != null) { m.OnButtonPressed("MerchantBandage"); RefreshLine(m); } }
    void ClickImprove() { var m = FindMod(); if (m != null) { m.OnButtonPressed("MerchantImprove"); RefreshLine(m); } }
    void ClickEquipWolf() { var m = FindMod(); if (m != null) { m.OnButtonPressed("MerchantPetWolf"); Close(); m.ReopenRewardMenuFromUi(); } }
    void ClickEquipGolem() { var m = FindMod(); if (m != null) { m.OnButtonPressed("MerchantPetGolem"); Close(); m.ReopenRewardMenuFromUi(); } }
    void ClickGoLeft() { var m = FindMod(); Close(); if (m != null) m.ProceedFromRewardMenu(0); }
    void ClickGoRight() { var m = FindMod(); Close(); if (m != null) m.ProceedFromRewardMenu(1); }
    void ClickExit() { var m = FindMod(); Close(); if (m != null) m.OnButtonPressed("ExitRift"); }
}
