using NeoRune;
using System.Collections.Generic;
using UE.CoreUObject;
using UE.Engine;
using UE.SlateCore;
using UE.UMG;

namespace RiftBossProbe;

/// <summary>
/// 0.4.6 Horizontal Card-Tile Loadout Selection Screen (5 cards left-to-right).
/// Reflects MCD1-Tower-style lean 3-piece starter kits (1.0x vanilla baseline, grow stronger room by room!).
/// </summary>
public class RiftLoadoutMenu : ModMenu
{
    public const float PanelWidth = 1420f;
    public const float CardWidth = 252f;
    public const float CardHeight = 336f;

    List<UButton> controls;
    UButton remembered;

    public void EnsureFocus(APlayerController pc)
    {
        if (pc == null || controls == null || controls.Count == 0) return;
        foreach (var button in controls)
        {
            if (button.HasUserFocus(pc)) { remembered = button; return; }
        }
        if (remembered == null) remembered = controls[0];
        remembered.SetUserFocus(pc);
    }

    void LinkControls(UButton cancel)
    {
        int n = controls.Count;
        if (n == 0 || cancel == null) return;
        cancel.IsFocusable = true;
        for (int i=0; i<n; i++)
        {
            var button = controls[i];
            button.IsFocusable = true;
            button.SetNavigationRuleExplicit(EUINavigation.Left, controls[(i+n-1)%n]);
            button.SetNavigationRuleExplicit(EUINavigation.Right, controls[(i+1)%n]);
            button.SetNavigationRuleExplicit(EUINavigation.Down, cancel);
            button.SetNavigationRuleExplicit(EUINavigation.Up, cancel);
        }
        cancel.SetNavigationRuleExplicit(EUINavigation.Up, controls[0]);
        cancel.SetNavigationRuleExplicit(EUINavigation.Down, controls[0]);
        controls.Add(cancel);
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

        AddV(inner, Ui.Text(tree, roleTag, 17, accentCol), 6f, EHorizontalAlignment.HAlign_Center);
        AddV(inner, Ui.Text(tree, name, 28, Ui.Color(1f, 1f, 1f, 1f)), 14f, EHorizontalAlignment.HAlign_Center);
        AddV(inner, Ui.Text(tree, weaponLine, 17, Ui.Color(0.88f, 0.91f, 0.96f, 1f)), 8f, EHorizontalAlignment.HAlign_Fill);
        AddV(inner, Ui.Text(tree, artifactLine, 17, Ui.Color(0.80f, 0.86f, 0.94f, 1f)), 8f, EHorizontalAlignment.HAlign_Fill);
        AddV(inner, Ui.Text(tree, growthLine, 16, Ui.Color(0.70f, 0.95f, 0.82f, 1f)), 22f, EHorizontalAlignment.HAlign_Fill);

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
        var mod = FindMod();
        var rootCol = Ui.Column(tree);
        if (rootCol == null) return null;

        string sub = mod != null ? mod.GetLoadoutSummaryText() : "0.4.7 测试版 · 仅限测试角色，退出后请核对装备、掉落隔离与绿宝石";
        AddV(rootCol, Ui.Text(tree, "《无尽裂隙》选择开局流派卡牌（0.4.7）", 34, Ui.Color(0.92f, 0.78f, 1.0f, 1f)), 8f, EHorizontalAlignment.HAlign_Center);
        AddV(rootCol, Ui.Text(tree, sub, 18, Ui.Color(0.82f, 0.88f, 0.96f, 1f)), 22f, EHorizontalAlignment.HAlign_Center);

        controls = new List<UButton>();
        remembered = null;
        var cardRow = Ui.Row(tree);
        if (cardRow != null)
        {
            UButton bVan;
            AddH(cardRow, BuildLoadoutCard(
                tree, "破阵者", "近战基础起手 (3件)",
                "起手：单手斧 + 坚毅胸甲",
                "法器：死帽蘑菇",
                "成长：补重甲 / 大斧 / 铁傀儡",
                "选择【破阵者】",
                Ui.Color(0.24f, 0.08f, 0.08f, 0.96f),
                Ui.Color(1.0f, 0.56f, 0.48f, 1f),
                Ui.Color(0.58f, 0.18f, 0.15f, 1f),
                out bVan), 14f);
            if (bVan != null) { controls.Add(bVan); bVan.OnClicked += PickVanguard; }

            UButton bRan;
            AddH(cardRow, BuildLoadoutCard(
                tree, "巡林客", "远程基础起手 (3件)",
                "起手：基础长弓 + 拾荒胸甲",
                "法器：基础箭袋",
                "成长：补轻甲 / 雷箭 / 战狼",
                "选择【巡林客】",
                Ui.Color(0.08f, 0.22f, 0.13f, 0.96f),
                Ui.Color(0.46f, 0.94f, 0.62f, 1f),
                Ui.Color(0.16f, 0.44f, 0.25f, 1f),
                out bRan), 14f);
            if (bRan != null) { controls.Add(bRan); bRan.OnClicked += PickRanger; }

            UButton bSto;
            AddH(cardRow, BuildLoadoutCard(
                tree, "引雷师", "法术基础起手 (3件)",
                "起手：基础战杖 + 唤魔胸甲",
                "法器：雷霆杖",
                "成长：补法袍 / 暴雪杖 / 战狼",
                "选择【引雷师】",
                Ui.Color(0.08f, 0.15f, 0.28f, 0.96f),
                Ui.Color(0.50f, 0.80f, 1.0f, 1f),
                Ui.Color(0.18f, 0.34f, 0.60f, 1f),
                out bSto), 14f);
            if (bSto != null) { controls.Add(bSto); bSto.OnClicked += PickStorm; }

            UButton bKee;
            AddH(cardRow, BuildLoadoutCard(
                tree, "兽群守望者", "召唤基础起手 (3件)",
                "起手：基础长戟 + 狼爪胸甲",
                "护符：战狼宠物护符",
                "成长：补狼甲 / 回血图腾 / 傀儡",
                "选择【守望者】",
                Ui.Color(0.23f, 0.17f, 0.07f, 0.96f),
                Ui.Color(1.0f, 0.82f, 0.42f, 1f),
                Ui.Color(0.48f, 0.35f, 0.12f, 1f),
                out bKee), 14f);
            if (bKee != null) { controls.Add(bKee); bKee.OnClicked += PickKeeper; }

            UButton bCop;
            AddH(cardRow, BuildLoadoutCard(
                tree, "自带装备", "原装独立复制",
                "起手：复制主世界原装",
                "隔离：原装封存零改动",
                "成长：局内可补法器与护符",
                "复制并进入",
                Ui.Color(0.14f, 0.14f, 0.20f, 0.96f),
                Ui.Color(0.78f, 0.82f, 0.92f, 1f),
                Ui.Color(0.28f, 0.30f, 0.42f, 1f),
                out bCop), 0f);
            if (bCop != null) { controls.Add(bCop); bCop.OnClicked += PickCopy; }

            AddV(rootCol, cardRow, 22f, EHorizontalAlignment.HAlign_Center);
        }

        var bCancel = WithSounds(Ui.Button(tree, "暂不进入（Esc 关闭）", 20));
        if (bCancel != null)
        {
            bCancel.SetBackgroundColor(Ui.Color(0.14f, 0.14f, 0.18f, 1f));
            bCancel.OnClicked += CancelMenu;
            LinkControls(bCancel);
            var cancelBox = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
            if (cancelBox != null)
            {
                cancelBox.SetWidthOverride(340f);
                cancelBox.AddChild(bCancel);
                AddV(rootCol, cancelBox, 2f, EHorizontalAlignment.HAlign_Center);
            }
            else
            {
                AddV(rootCol, bCancel, 2f, EHorizontalAlignment.HAlign_Center);
            }
        }

        var panel = Ui.Panel(tree, rootCol, Ui.Color(0.03f, 0.03f, 0.07f, 0.94f), 32f);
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

    void PickVanguard() { var m = FindMod(); Close(); if (m != null) m.ConfirmLoadoutFromUi("expedition", "vanguard"); }
    void PickRanger() { var m = FindMod(); Close(); if (m != null) m.ConfirmLoadoutFromUi("expedition", "ranger"); }
    void PickStorm() { var m = FindMod(); Close(); if (m != null) m.ConfirmLoadoutFromUi("expedition", "storm"); }
    void PickKeeper() { var m = FindMod(); Close(); if (m != null) m.ConfirmLoadoutFromUi("expedition", "keeper"); }
    void PickCopy() { var m = FindMod(); Close(); if (m != null) m.ConfirmLoadoutFromUi("hero", "copy"); }
    void CancelMenu() { var m = FindMod(); Close(); if (m != null) m.CancelLoadoutUi(); }
}

/// <summary>
/// 0.4.6 Horizontal Card-Style Reward & Next-Room Door Selection Screen.
/// </summary>
public class RiftRewardMenu : ModMenu
{
    public const float PanelWidth = 1320f;
    public const float RewardCardWidth = 395f;
    public const float RewardCardHeight = 175f;
    public const float DoorCardWidth = 595f;
    public const float DoorCardHeight = 128f;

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

    UWidget BuildUpgradeCard(UWidgetTree tree, string indexLabel, string fullDesc, FLinearColor bgCol, FLinearColor btnCol, out UButton outBtn)
    {
        outBtn = null;
        var inner = Ui.Column(tree);
        if (inner == null) return null;
        AddV(inner, Ui.Text(tree, indexLabel, 17, Ui.Color(0.82f, 0.74f, 1.0f, 1f)), 6f, EHorizontalAlignment.HAlign_Center);
        AddV(inner, Ui.Text(tree, fullDesc, 20, Ui.Color(1f, 1f, 1f, 1f)), 18f, EHorizontalAlignment.HAlign_Center);
        var btn = WithSounds(Ui.Button(tree, indexLabel + " · 选择此卡", 20));
        if (btn != null)
        {
            btn.SetBackgroundColor(btnCol);
            outBtn = btn;
            AddV(inner, btn, 0f, EHorizontalAlignment.HAlign_Fill);
        }
        var card = Ui.Panel(tree, inner, bgCol, 16f);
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
        AddV(inner, Ui.Text(tree, tagLabel, 17, accentCol), 4f, EHorizontalAlignment.HAlign_Center);
        AddV(inner, Ui.Text(tree, doorDesc, 20, Ui.Color(0.95f, 0.97f, 1.0f, 1f)), 12f, EHorizontalAlignment.HAlign_Center);
        var btn = WithSounds(Ui.Button(tree, btnText, 21));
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

    protected override UWidget Build(UWidgetTree tree)
    {
        var mod = FindMod();
        var col = Ui.Column(tree);
        if (col == null) return null;

        string title = mod != null ? mod.GetRewardTitleText() : "本关肃清！选择强化卡与下一关";
        string summary = mod != null ? mod.GetRewardSummaryText() : "";
        string armoryLine = mod != null ? mod.GetArmorySummaryText() : "";
        bool claimed = mod != null && mod.IsCardClaimedThisRoom();
        string claimedText = mod != null ? mod.GetClaimedCardBannerText() : "";
        string dLeft = mod != null ? mod.GetDoorLabel(0) : "左门（2波次常规）";
        string dRight = mod != null ? mod.GetDoorLabel(1) : "右门（3波次风险 +1碎片）";

        AddV(col, Ui.Text(tree, title, 32, Ui.Color(0.98f, 0.84f, 0.40f, 1f)), 6f, EHorizontalAlignment.HAlign_Center);
        statusLine = Ui.Text(tree, summary, 19, Ui.Color(0.86f, 0.92f, 0.98f, 1f));
        AddV(col, statusLine, 4f, EHorizontalAlignment.HAlign_Center);
        if (!string.IsNullOrEmpty(armoryLine))
        {
            AddV(col, Ui.Text(tree, armoryLine, 17, Ui.Color(0.62f, 0.94f, 0.84f, 1f)), 16f, EHorizontalAlignment.HAlign_Center);
        }

        if (!claimed)
        {
            string c1 = mod != null ? mod.GetCardLabel(1) : "强化卡 1";
            string c2 = mod != null ? mod.GetCardLabel(2) : "强化卡 2";
            string c3 = mod != null ? mod.GetCardLabel(3) : "强化卡 3";

            AddV(col, Ui.Text(tree, "一、三选一裂隙成长卡（每关限选 1 张）", 21, Ui.Color(0.80f, 0.70f, 1.0f, 1f)), 10f, EHorizontalAlignment.HAlign_Center);
            var cardsRow = Ui.Row(tree);
            if (cardsRow != null)
            {
                UButton bc1;
                AddH(cardsRow, BuildUpgradeCard(tree, "选卡 1", c1, Ui.Color(0.14f, 0.12f, 0.26f, 0.96f), Ui.Color(0.28f, 0.24f, 0.52f, 1f), out bc1), 16f);
                if (bc1 != null) bc1.OnClicked += ClickCard1;

                UButton bc2;
                AddH(cardsRow, BuildUpgradeCard(tree, "选卡 2", c2, Ui.Color(0.10f, 0.20f, 0.24f, 0.96f), Ui.Color(0.18f, 0.38f, 0.46f, 1f), out bc2), 16f);
                if (bc2 != null) bc2.OnClicked += ClickCard2;

                UButton bc3;
                AddH(cardsRow, BuildUpgradeCard(tree, "选卡 3", c3, Ui.Color(0.24f, 0.14f, 0.10f, 0.96f), Ui.Color(0.46f, 0.26f, 0.18f, 1f), out bc3), 0f);
                if (bc3 != null) bc3.OnClicked += ClickCard3;

                AddV(col, cardsRow, 16f, EHorizontalAlignment.HAlign_Center);
            }
        }
        else
        {
            var bannerPanel = Ui.Panel(tree, Ui.Text(tree, claimedText, 23, Ui.Color(0.42f, 0.98f, 0.58f, 1f)), Ui.Color(0.07f, 0.20f, 0.12f, 0.95f), 16f);
            AddV(col, bannerPanel, 18f, EHorizontalAlignment.HAlign_Center);
        }

        var utilRow = Ui.Row(tree);
        if (utilRow != null)
        {
            if (!claimed)
            {
                var bReroll = WithSounds(Ui.Button(tree, "重抽卡牌(3片)", 18));
                if (bReroll != null) { bReroll.SetBackgroundColor(Ui.Color(0.28f, 0.20f, 0.36f, 1f)); bReroll.OnClicked += ClickReroll; AddH(utilRow, bReroll, 10f); }
                var bSkip = WithSounds(Ui.Button(tree, "跳过选卡", 18));
                if (bSkip != null) { bSkip.SetBackgroundColor(Ui.Color(0.20f, 0.20f, 0.24f, 1f)); bSkip.OnClicked += ClickSkip; AddH(utilRow, bSkip, 10f); }
            }
            var bBandage = WithSounds(Ui.Button(tree, "包扎回血(1片)", 18));
            if (bBandage != null) { bBandage.SetBackgroundColor(Ui.Color(0.14f, 0.36f, 0.22f, 1f)); bBandage.OnClicked += ClickBandage; AddH(utilRow, bBandage, 10f); }
            var bImprove = WithSounds(Ui.Button(tree, "铁匠升阶武器(3片)", 18));
            if (bImprove != null) { bImprove.SetBackgroundColor(Ui.Color(0.40f, 0.26f, 0.10f, 1f)); bImprove.OnClicked += ClickImprove; AddH(utilRow, bImprove, 10f); }
            var bWolf = WithSounds(Ui.Button(tree, "战狼护符(2片)", 18));
            if (bWolf != null) { bWolf.SetBackgroundColor(Ui.Color(0.22f, 0.32f, 0.46f, 1f)); bWolf.OnClicked += ClickEquipWolf; AddH(utilRow, bWolf, 10f); }
            var bGolem = WithSounds(Ui.Button(tree, "铁傀儡护符(2片)", 18));
            if (bGolem != null) { bGolem.SetBackgroundColor(Ui.Color(0.34f, 0.28f, 0.20f, 1f)); bGolem.OnClicked += ClickEquipGolem; AddH(utilRow, bGolem, 0f); }
            AddV(col, utilRow, 20f, EHorizontalAlignment.HAlign_Center);
        }

        AddV(col, Ui.Text(tree, "二、选择下一关裂隙门（独立深渊维度房间）", 21, Ui.Color(0.48f, 0.88f, 1.0f, 1f)), 10f, EHorizontalAlignment.HAlign_Center);
        var doorsRow = Ui.Row(tree);
        if (doorsRow != null)
        {
            UButton bdLeft;
            AddH(doorsRow, BuildDoorCard(
                tree, dRight == "" ? "首领裂隙门" : "左侧裂隙门 · 稳健路线", dLeft, "踏入左门 →",
                Ui.Color(0.08f, 0.18f, 0.26f, 0.96f), Ui.Color(0.45f, 0.86f, 1.0f, 1f), Ui.Color(0.14f, 0.34f, 0.48f, 1f),
                out bdLeft), 20f);
            if (bdLeft != null) bdLeft.OnClicked += ClickGoLeft;

            if (dRight != "")
            {
            UButton bdRight;
            AddH(doorsRow, BuildDoorCard(
                tree, "右侧裂隙门 · 高危高回报", dRight, "踏入右门 →",
                Ui.Color(0.26f, 0.09f, 0.16f, 0.96f), Ui.Color(1.0f, 0.56f, 0.68f, 1f), Ui.Color(0.48f, 0.18f, 0.28f, 1f),
                out bdRight), 0f);
            if (bdRight != null) bdRight.OnClicked += ClickGoRight;
            }

            AddV(col, doorsRow, 18f, EHorizontalAlignment.HAlign_Center);
        }

        var bExit = WithSounds(Ui.Button(tree, "结束本次远征并返回主世界", 19));
        if (bExit != null)
        {
            bExit.SetBackgroundColor(Ui.Color(0.24f, 0.12f, 0.12f, 1f));
            bExit.OnClicked += ClickExit;
            var exitBox = UGameplayStatics.SpawnObject(Unreal.ClassOf<USizeBox>(), tree) as USizeBox;
            if (exitBox != null)
            {
                exitBox.SetWidthOverride(480f);
                exitBox.AddChild(bExit);
                AddV(col, exitBox, 2f, EHorizontalAlignment.HAlign_Center);
            }
            else
            {
                AddV(col, bExit, 2f, EHorizontalAlignment.HAlign_Center);
            }
        }

        var panel = Ui.Panel(tree, col, Ui.Color(0.03f, 0.03f, 0.08f, 0.94f), 30f);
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

    void RefreshLine(ModActor mod)
    {
        if (statusLine != null && mod != null) statusLine.SetText(mod.GetRewardSummaryText());
    }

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
