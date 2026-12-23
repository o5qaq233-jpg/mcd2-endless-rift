using System.Collections.Generic;
using NeoRune;
using UE.CoreUObject;
using UE.Engine;
using UE.GameplayAbilities;
using UE.GameplayMessageRuntime;
using UE.GameplayTags;
using UE.SWCoreGAS;
using UE.SWCoreGameplay;
using UE.Dungeons;
using UE.SlateCore;
using UE.UMG;

namespace EndlessRiftStageF;

/// <summary>
/// One native spawn request = one ticket = one tracked enemy. Each ticket binds its own callbacks to itself,
/// so callbacks may arrive in any order without ambiguity. It forwards to ModActor with its own identity.
/// </summary>
public class RiftSpawnTicket : UActorSpawnResponseObjectDelegates
{
    public ModActor Owner;
    public int FloorIndex;
    public int Slot;
    public FGameplayTag SpawnTag;
    public AActor ResolvedActor;
    public AActor ConstructedActor;
    public bool ConstructSeen;
    public bool SetupComplete;
    public bool Ready;
    public bool Failed;
    public bool Defeated;
    public bool SawHealthy;
    public float LastHealth;
    public double SpawnedAt;

    public void Bind(ModActor owner, int floorIndex, int slot, FGameplayTag tag)
    {
        Owner = owner;
        FloorIndex = floorIndex;
        Slot = slot;
        SpawnTag = tag;
        LastHealth = -1f;
        this.OnPostConstruct += OnOwnConstructed;
        this.OnPostSpawn += OnOwnSpawned;
        this.OnFailedSpawn += OnOwnFailedSpawn;
    }

    void OnOwnConstructed(AActor actor)
    {
        if (Owner != null) Owner.HandleConstructed(this, actor);
    }

    void OnOwnSpawned(AActor actor)
    {
        if (Owner != null) Owner.HandleSpawned(this, actor);
    }

    void OnOwnFailedSpawn(TSoftClassPtr<AActor> actorClass, AActor constructedActor)
    {
        if (Owner != null) Owner.HandleFailedSpawn(this);
    }

    public void Unbind()
    {
        this.OnPostConstruct -= OnOwnConstructed;
        this.OnPostSpawn -= OnOwnSpawned;
        this.OnFailedSpawn -= OnOwnFailedSpawn;
        Owner = null;
    }
}

/// <summary>Mod-defined empty GE class for the first supply gate (run-only temporary boon).</summary>
public class RiftBoonEffect : UGameplayEffect
{
}

/// <summary>Separate mod-defined empty GE class for the second gate, avoiding same-class stacking ambiguity.</summary>
public class RiftBoonEffectTier2 : UGameplayEffect
{
}

/// <summary>Mod-defined empty GE class for the first-boss reward gate (gate 2, R6).</summary>
public class RiftBoonEffectBoss : UGameplayEffect
{
}

/// <summary>Mod-defined empty GE class for the second-chapter supply gate (gate 3, R10).</summary>
public class RiftBoonEffectTier3 : UGameplayEffect
{
}

/// <summary>Persistent on-screen status. UnderGameUI keeps it visible during normal play.</summary>
public class StageFRunHud : ScreenWidget
{
    UTextBlock body;

    public static StageFRunHud Open(UObject context)
    {
        var widget = UWidgetBlueprintLibrary.Create(context, Unreal.ClassOf<StageFRunHud>(), World.PlayerController(context)) as StageFRunHud;
        if (widget == null || !widget.Build()) return null;
        widget.ShowAt(new FVector2D { X = 0, Y = 92 }, new FVector2D { X = 0.5f, Y = 0 }, ScreenWidget.UnderGameUI);
        return widget;
    }

    bool Build()
    {
        var tree = WidgetTree;
        if (tree == null)
        {
            tree = UGameplayStatics.SpawnObject(Unreal.ClassOf<UWidgetTree>(), this) as UWidgetTree;
            WidgetTree = tree;
        }
        var frame = UGameplayStatics.SpawnObject(Unreal.ClassOf<UBorder>(), tree) as UBorder;
        body = UGameplayStatics.SpawnObject(Unreal.ClassOf<UTextBlock>(), tree) as UTextBlock;
        if (tree == null || frame == null || body == null) return false;
        var font = body.Font;
        font.Size = 16;
        body.SetFont(font);
        body.SetColorAndOpacity(new FSlateColor
        {
            SpecifiedColor = new FLinearColor { R = 0.95f, G = 0.9f, B = 0.62f, A = 1 },
            ColorUseRule = ESlateColorStylingMode.UseColor_Specified,
        });
        frame.SetBrushColor(new FLinearColor { R = 0, G = 0, B = 0, A = 0.80f });
        frame.SetPadding(new FMargin { Left = 14, Top = 9, Right = 14, Bottom = 9 });
        frame.AddChild(body);
        tree.RootWidget = frame;
        return true;
    }

    public void SetStatus(string text)
    {
        if (body != null) body.SetText(text);
    }
}

// StageF UI note: a single RiftChoiceMenu read mutable static PendingGroup/PendingMode from managed state
// and the compiled ModMenu kept showing the default group on later gates. We now build one hard-coded
// ModMenu subclass per gate/decision so the visible cards cannot drift from what ChooseOffered applies.
// Each menu still has its own instance Owner assigned after GameUI.Open and before the user can click.

public class RiftGateZeroMenu : ModMenu
{
    public ModActor Owner;
    protected override UWidget Build(UWidgetTree tree)
    {
        var column = Ui.Column(tree); if (column == null) return null;
        Add(column, Ui.Text(tree, "无尽裂隙 · 补给抉择 I", 30, Ui.Color(1f, 0.86f, 0.45f, 1f)));
        Add(column, Ui.Text(tree, "从三项中选一项临时祝福。它只作用于本次离线远征，结算/死亡/退出时移除。", 17));
        Add(column, Ui.Text(tree, "祝福与模拟收据不写背包、货币、任务或永久存档；这里不是原版商人或真实发奖。", 16, Ui.Color(0.8f, 0.84f, 0.88f, 1f)));
        Add(column, Ui.Text(tree, "点选一张卡片。若窗口被 Esc 关闭，可按 F6 / F7 / F8 选择。", 16, Ui.Color(0.72f, 0.9f, 0.8f, 1f)));
        var first = Ui.Button(tree, "余烬·狂怒  |  近战伤害倍率 +0.20  [F6]", 21);
        var second = Ui.Button(tree, "余烬·坚壁  |  护甲倍率 +0.30  [F7]", 21);
        var third = Ui.Button(tree, "余烬·疾风  |  移动速度倍率 +0.20  [F8]", 21);
        if (first == null || second == null || third == null) return null;
        first.OnClicked += PickZero; second.OnClicked += PickOne; third.OnClicked += PickTwo;
        Add(column, first); Add(column, second); Add(column, third);
        Add(column, Ui.Text(tree, "当前原型只验证『两章层表 + 真实临时属性祝福 + 模拟结算』，不含真实装备、货币或永久奖励。", 15, Ui.Color(0.8f, 0.8f, 0.8f, 1f)));
        return Ui.Center(tree, Ui.Panel(tree, column, Ui.Color(0.025f, 0.045f, 0.065f, 0.97f), 26), 900);
    }
    static void Add(UVerticalBox column, UWidget child) { if (child != null) column.AddChild(child); }
    void PickZero() { var owner = Owner; if (owner != null) owner.ChooseOffered(0, "menu"); }
    void PickOne() { var owner = Owner; if (owner != null) owner.ChooseOffered(1, "menu"); }
    void PickTwo() { var owner = Owner; if (owner != null) owner.ChooseOffered(2, "menu"); }
}

public class RiftGateOneMenu : ModMenu
{
    public ModActor Owner;
    protected override UWidget Build(UWidgetTree tree)
    {
        var column = Ui.Column(tree); if (column == null) return null;
        Add(column, Ui.Text(tree, "无尽裂隙 · 补给抉择 II", 30, Ui.Color(1f, 0.86f, 0.45f, 1f)));
        Add(column, Ui.Text(tree, "从三项中选一项临时祝福。它只作用于本次离线远征，结算/死亡/退出时移除。", 17));
        Add(column, Ui.Text(tree, "祝福与模拟收据不写背包、货币、任务或永久存档；这里不是原版商人或真实发奖。", 16, Ui.Color(0.8f, 0.84f, 0.88f, 1f)));
        Add(column, Ui.Text(tree, "点选一张卡片。若窗口被 Esc 关闭，可按 F6 / F7 / F8 选择。", 16, Ui.Color(0.72f, 0.9f, 0.8f, 1f)));
        var first = Ui.Button(tree, "超频·狂怒  |  近战伤害倍率 +0.25  [F6]", 21);
        var second = Ui.Button(tree, "超频·迅击  |  近战攻击速度 +0.15  [F7]", 21);
        var third = Ui.Button(tree, "超频·回春  |  被动生命恢复 +0.05  [F8]", 21);
        if (first == null || second == null || third == null) return null;
        first.OnClicked += PickZero; second.OnClicked += PickOne; third.OnClicked += PickTwo;
        Add(column, first); Add(column, second); Add(column, third);
        Add(column, Ui.Text(tree, "当前原型只验证『两章层表 + 真实临时属性祝福 + 模拟结算』，不含真实装备、货币或永久奖励。", 15, Ui.Color(0.8f, 0.8f, 0.8f, 1f)));
        return Ui.Center(tree, Ui.Panel(tree, column, Ui.Color(0.025f, 0.045f, 0.065f, 0.97f), 26), 900);
    }
    static void Add(UVerticalBox column, UWidget child) { if (child != null) column.AddChild(child); }
    void PickZero() { var owner = Owner; if (owner != null) owner.ChooseOffered(0, "menu"); }
    void PickOne() { var owner = Owner; if (owner != null) owner.ChooseOffered(1, "menu"); }
    void PickTwo() { var owner = Owner; if (owner != null) owner.ChooseOffered(2, "menu"); }
}

public class RiftBossRewardMenu : ModMenu
{
    public ModActor Owner;
    protected override UWidget Build(UWidgetTree tree)
    {
        var column = Ui.Column(tree); if (column == null) return null;
        Add(column, Ui.Text(tree, "无尽裂隙 · 首领赐福", 30, Ui.Color(1f, 0.86f, 0.45f, 1f)));
        Add(column, Ui.Text(tree, "第一位首领倒下。从三项更强的临时祝福中选一项，带着它决定继续还是撤离。", 17));
        Add(column, Ui.Text(tree, "祝福与模拟收据不写背包、货币、任务或永久存档；这里不是原版商人或真实发奖。", 16, Ui.Color(0.8f, 0.84f, 0.88f, 1f)));
        Add(column, Ui.Text(tree, "点选一张卡片。若窗口被 Esc 关闭，可按 F6 / F7 / F8 选择。", 16, Ui.Color(0.72f, 0.9f, 0.8f, 1f)));
        var first = Ui.Button(tree, "裂隙·狂怒  |  近战伤害倍率 +0.35  [F6]", 21);
        var second = Ui.Button(tree, "裂隙·疾风  |  移动速度倍率 +0.25  [F7]", 21);
        var third = Ui.Button(tree, "裂隙·磐石  |  护甲倍率 +0.40  [F8]", 21);
        if (first == null || second == null || third == null) return null;
        first.OnClicked += PickZero; second.OnClicked += PickOne; third.OnClicked += PickTwo;
        Add(column, first); Add(column, second); Add(column, third);
        Add(column, Ui.Text(tree, "当前原型只验证『两章层表 + 真实临时属性祝福 + 模拟结算』，不含真实装备、货币或永久奖励。", 15, Ui.Color(0.8f, 0.8f, 0.8f, 1f)));
        return Ui.Center(tree, Ui.Panel(tree, column, Ui.Color(0.025f, 0.045f, 0.065f, 0.97f), 26), 900);
    }
    static void Add(UVerticalBox column, UWidget child) { if (child != null) column.AddChild(child); }
    void PickZero() { var owner = Owner; if (owner != null) owner.ChooseOffered(0, "menu"); }
    void PickOne() { var owner = Owner; if (owner != null) owner.ChooseOffered(1, "menu"); }
    void PickTwo() { var owner = Owner; if (owner != null) owner.ChooseOffered(2, "menu"); }
}

public class RiftGateThreeMenu : ModMenu
{
    public ModActor Owner;
    protected override UWidget Build(UWidgetTree tree)
    {
        var column = Ui.Column(tree); if (column == null) return null;
        Add(column, Ui.Text(tree, "无尽裂隙 · 回响补给 III", 30, Ui.Color(1f, 0.86f, 0.45f, 1f)));
        Add(column, Ui.Text(tree, "从三项中选一项临时祝福。它只作用于本次离线远征，结算/死亡/退出时移除。", 17));
        Add(column, Ui.Text(tree, "祝福与模拟收据不写背包、货币、任务或永久存档；这里不是原版商人或真实发奖。", 16, Ui.Color(0.8f, 0.84f, 0.88f, 1f)));
        Add(column, Ui.Text(tree, "点选一张卡片。若窗口被 Esc 关闭，可按 F6 / F7 / F8 选择。", 16, Ui.Color(0.72f, 0.9f, 0.8f, 1f)));
        var first = Ui.Button(tree, "回响·狂怒  |  近战伤害倍率 +0.30  [F6]", 21);
        var second = Ui.Button(tree, "回响·迅击  |  近战攻击速度 +0.20  [F7]", 21);
        var third = Ui.Button(tree, "回响·回春  |  被动生命恢复 +0.06  [F8]", 21);
        if (first == null || second == null || third == null) return null;
        first.OnClicked += PickZero; second.OnClicked += PickOne; third.OnClicked += PickTwo;
        Add(column, first); Add(column, second); Add(column, third);
        Add(column, Ui.Text(tree, "当前原型只验证『两章层表 + 真实临时属性祝福 + 模拟结算』，不含真实装备、货币或永久奖励。", 15, Ui.Color(0.8f, 0.8f, 0.8f, 1f)));
        return Ui.Center(tree, Ui.Panel(tree, column, Ui.Color(0.025f, 0.045f, 0.065f, 0.97f), 26), 900);
    }
    static void Add(UVerticalBox column, UWidget child) { if (child != null) column.AddChild(child); }
    void PickZero() { var owner = Owner; if (owner != null) owner.ChooseOffered(0, "menu"); }
    void PickOne() { var owner = Owner; if (owner != null) owner.ChooseOffered(1, "menu"); }
    void PickTwo() { var owner = Owner; if (owner != null) owner.ChooseOffered(2, "menu"); }
}

public class RiftDecisionMenu : ModMenu
{
    public ModActor Owner;
    protected override UWidget Build(UWidgetTree tree)
    {
        var column = Ui.Column(tree); if (column == null) return null;
        Add(column, Ui.Text(tree, "无尽裂隙 · 岔口抉择", 30, Ui.Color(1f, 0.86f, 0.45f, 1f)));
        Add(column, Ui.Text(tree, "第一位首领的模拟收据仅在本局内存中显示：印记 +5（不入账、不写存档）。", 17));
        Add(column, Ui.Text(tree, "继续：进入第 2 章，还有 18 只敌人与更强压力，但未封存进度会随中断丢失。", 16, Ui.Color(0.95f, 0.8f, 0.75f, 1f)));
        Add(column, Ui.Text(tree, "撤离：立即结算，保住当前模拟收据，不再生成敌人。", 16, Ui.Color(0.72f, 0.9f, 0.8f, 1f)));
        var go = Ui.Button(tree, "继续深入 · 进入第 2 章  [F6]", 22);
        var leave = Ui.Button(tree, "带着模拟收据撤离（仅内存，不入账）  [F7]", 22);
        if (go == null || leave == null) return null;
        go.OnClicked += PickZero;
        leave.OnClicked += PickOne;
        Add(column, go);
        Add(column, leave);
        Add(column, Ui.Text(tree, "使用鼠标点按钮；Esc 关闭此窗口后也可按 F6 / F7。", 15, Ui.Color(0.8f, 0.84f, 0.88f, 1f)));
        return Ui.Center(tree, Ui.Panel(tree, column, Ui.Color(0.025f, 0.045f, 0.065f, 0.97f), 26), 900);
    }
    static void Add(UVerticalBox column, UWidget child) { if (child != null) column.AddChild(child); }
    void PickZero() { var owner = Owner; if (owner != null) owner.ChooseOffered(0, "menu"); }
    void PickOne() { var owner = Owner; if (owner != null) owner.ChooseOffered(1, "menu"); }
}

/// <summary>
/// Stage-F offline test-hero prototype: a two-chapter, 14-row single-scene expedition with native Zombie
/// encounters, four one-per-gate additive GAS boons, multi-wave floors, an after-boss continue/extract
/// decision and a purely in-memory simulated receipt. Boss floors are explicitly boss-pressure placeholders.
/// No inventory, quest, emerald, currency, save-game or permanent reward writes.
/// </summary>
[ModSetting.Heading("无限裂隙 · 两章远征原型")]
[ModSetting.Text("仅限离线测试英雄。两章原创单场景远征：第一章8只→首领赐福→继续或撤离；继续后再打18只（含两波层）通关。首领仍是压力占位。祝福/模拟收据仅本局内存，不入账，不写背包/存档/货币。")]
[ModSetting.EventButton("StageFStart", "开始两章远征", ButtonText = "开始两章远征")]
public class ModActor : AActor, IModSettings
{
    const string MobTag = "SW.Mob.Zombie";
    const string AliveTag = "SW.State.Life.Alive";
    const string StartButtonId = "StageFStart";
    const int TotalEnemies = 26;
    const int FloorCount = 14;
    const double EntrySeconds = 1.5;
    const double IntermissionSeconds = 1.5;
    const double SupplyPauseSeconds = 1.2;
    const double SpawnTimeoutSeconds = 6.0;
    const double PollSeconds = 0.25;
    const float BoonDurationSeconds = 600f;

    const int KindEntry = 0;
    const int KindCombat = 1;
    const int KindSupply = 2;
    const int KindBoss = 3;
    const int KindBossReward = 4;
    const int KindDecision = 5;

    const int Waiting = 0;
    const int Entry = 1;
    const int SpawnRequest = 2;
    const int Fighting = 3;
    const int Advance = 4;
    const int Offering = 5;
    const int Completed = 6;
    const int Failed = 7;
    const int Interrupted = 8;
    const int Extracted = 9;

    // Explicit original 14-row layer table, stored as primitive lookups so every field is Unreal-weavable.
    // First chapter is identical to StageE. Second chapter has two-wave floors; R5/R13 are pressure placeholders.
    string FloorId(int index)
    {
        if (index == 0) return "R0";
        if (index == 1) return "R1";
        if (index == 2) return "R2";
        if (index == 3) return "R3";
        if (index == 4) return "R4";
        if (index == 5) return "R5";
        if (index == 6) return "R6";
        if (index == 7) return "R7";
        if (index == 8) return "R8";
        if (index == 9) return "R9";
        if (index == 10) return "R10";
        if (index == 11) return "R11";
        if (index == 12) return "R12";
        if (index == 13) return "R13";
        return "?";
    }

    string FloorName(int index)
    {
        if (index == 0) return "余烬门厅";
        if (index == 1) return "斜风栈道";
        if (index == 2) return "拾光驿";
        if (index == 3) return "锈钟回廊";
        if (index == 4) return "逆潮铸台";
        if (index == 5) return "裂隙之核";
        if (index == 6) return "首领赐福";
        if (index == 7) return "岔口抉择";
        if (index == 8) return "灰烬前庭";
        if (index == 9) return "回响栈道";
        if (index == 10) return "静默工坊";
        if (index == 11) return "深井钟楼";
        if (index == 12) return "断誓高台";
        if (index == 13) return "终末之核";
        return "?";
    }

    int FloorKind(int index)
    {
        if (index == 0) return KindEntry;
        if (index == 1) return KindCombat;
        if (index == 2) return KindSupply;
        if (index == 3) return KindCombat;
        if (index == 4) return KindSupply;
        if (index == 5) return KindBoss;
        if (index == 6) return KindBossReward;
        if (index == 7) return KindDecision;
        if (index == 8) return KindEntry;
        if (index == 9) return KindCombat;
        if (index == 10) return KindSupply;
        if (index == 11) return KindCombat;
        if (index == 12) return KindCombat;
        if (index == 13) return KindBoss;
        return KindEntry;
    }

    int FloorEnemyCount(int index)
    {
        if (index == 1) return 2;
        if (index == 3) return 3;
        if (index == 5) return 3;
        if (index == 9) return 2;
        if (index == 11) return 2;
        if (index == 12) return 2;
        if (index == 13) return 3;
        return 0;
    }

    // Number of waves on a combat floor. The second chapter alternates two waves; every wave is <=3 enemies.
    int FloorWaves(int index)
    {
        if (index == 9 || index == 11 || index == 12 || index == 13) return 2;
        if (index == 1 || index == 3 || index == 5) return 1;
        return 0;
    }

    int FloorChapter(int index)
    {
        if (index >= 8) return 2;
        return 1;
    }

    // Numbered floor within a chapter (1..5); R0/R6/R7/R8 are interstitial nodes.
    int FloorSlot(int index)
    {
        if (index == 1 || index == 9) return 1;
        if (index == 2 || index == 10) return 2;
        if (index == 3 || index == 11) return 3;
        if (index == 4 || index == 12) return 4;
        if (index == 5 || index == 13) return 5;
        return 0;
    }

    // Gate 0=R2 supply, 1=R4 supply, 2=R6 boss reward, 3=R10 second-chapter supply.
    int FloorOfferGroup(int index)
    {
        if (index == 2) return 0;
        if (index == 4) return 1;
        if (index == 6) return 2;
        if (index == 10) return 3;
        return -1;
    }

    // One ticket per requested enemy in the current combat floor. Rebuilt at floor start and unbound at end/fail.
    List<RiftSpawnTicket> members = new List<RiftSpawnTicket>();
    // Strong ownership record for every actor this run constructed or spawned (all floors, up to 26).
    List<AActor> ownedActors = new List<AActor>();
    int state = Waiting;
    int floorIndex = -1;
    int waveIndex;
    int waveSize;
    int completed;
    int waveKilled;
    int spawnedCount;
    int aliveCount;
    int failedCount;
    double waitCheckAt;
    double nextFloorAt;
    bool advanceToNextWave;
    double waveDeadline;
    double nextCombatPoll;
    double lastPlayerSample;
    double missingPlayerSince;
    StageFRunHud hud;
    UAsyncAction_ListenForGameplayMessage deathListener;
    float lastPlayerHealth = -1f;
    bool heroHealthySeen;
    bool heroAliveTagSeen;
    bool stopped;
    bool armed;
    string endReason = "";
    double runStartAt;
    int sealedBosses;
    int sealedMarks;

    // At most four real GAS effects, one per gate, each in its own mod-defined class.
    UGameplayEffect[] boonEffects = new UGameplayEffect[4];
    FActiveGameplayEffectHandle[] boonHandles = new FActiveGameplayEffectHandle[4];
    int activeBoonCount;
    string boonPickedText = "";

    ModMenu choiceMenu;
    KeyListener keyChoiceA;
    KeyListener keyChoiceB;
    KeyListener keyChoiceC;

    protected override void ReceiveBeginPlay()
    {
        waitCheckAt = 0.0;
        EnsureDeathListener();
    }

    public static string OfferLabel(int gate, int index)
    {
        if (gate == 0)
        {
            if (index == 0) return "余烬·狂怒  |  近战伤害倍率 +0.20  [F6]";
            if (index == 1) return "余烬·坚壁  |  护甲倍率 +0.30  [F7]";
            if (index == 2) return "余烬·疾风  |  移动速度倍率 +0.20  [F8]";
        }
        if (gate == 1)
        {
            if (index == 0) return "超频·狂怒  |  近战伤害倍率 +0.25  [F6]";
            if (index == 1) return "超频·迅击  |  近战攻击速度 +0.15  [F7]";
            if (index == 2) return "超频·回春  |  被动生命恢复 +0.05  [F8]";
        }
        if (gate == 2)
        {
            if (index == 0) return "裂隙·狂怒  |  近战伤害倍率 +0.35  [F6]";
            if (index == 1) return "裂隙·疾风  |  移动速度倍率 +0.25  [F7]";
            if (index == 2) return "裂隙·磐石  |  护甲倍率 +0.40  [F8]";
        }
        if (gate == 3)
        {
            if (index == 0) return "回响·狂怒  |  近战伤害倍率 +0.30  [F6]";
            if (index == 1) return "回响·迅击  |  近战攻击速度 +0.20  [F7]";
            if (index == 2) return "回响·回春  |  被动生命恢复 +0.06  [F8]";
        }
        return "";
    }

    static string ShortBoonName(int gate, int index)
    {
        if (gate == 0)
        {
            if (index == 0) return "FURY";
            if (index == 1) return "WARD";
            if (index == 2) return "FLEET";
        }
        if (gate == 1)
        {
            if (index == 0) return "FURY-II";
            if (index == 1) return "TEMPO";
            if (index == 2) return "MEND";
        }
        if (gate == 2)
        {
            if (index == 0) return "RIFT-FURY";
            if (index == 1) return "RIFT-FLEET";
            if (index == 2) return "RIFT-ROCK";
        }
        if (gate == 3)
        {
            if (index == 0) return "ECHO-FURY";
            if (index == 1) return "ECHO-TEMPO";
            if (index == 2) return "ECHO-MEND";
        }
        return "?";
    }

    static string BoonAttribute(int gate, int index)
    {
        if (gate == 0)
        {
            if (index == 0) return "MeleeDamageMultiplier";
            if (index == 1) return "ArmorMultiplier";
            if (index == 2) return "MovementSpeedMultiplier";
        }
        if (gate == 1)
        {
            if (index == 0) return "MeleeDamageMultiplier";
            if (index == 1) return "MeleeAttackSpeed";
            if (index == 2) return "PassiveHealingPercentage";
        }
        if (gate == 2)
        {
            if (index == 0) return "MeleeDamageMultiplier";
            if (index == 1) return "MovementSpeedMultiplier";
            if (index == 2) return "ArmorMultiplier";
        }
        if (gate == 3)
        {
            if (index == 0) return "MeleeDamageMultiplier";
            if (index == 1) return "MeleeAttackSpeed";
            if (index == 2) return "PassiveHealingPercentage";
        }
        return "";
    }

    static float BoonMagnitude(int gate, int index)
    {
        if (gate == 0)
        {
            if (index == 0) return 0.20f;
            if (index == 1) return 0.30f;
            if (index == 2) return 0.20f;
        }
        if (gate == 1)
        {
            if (index == 0) return 0.25f;
            if (index == 1) return 0.15f;
            if (index == 2) return 0.05f;
        }
        if (gate == 2)
        {
            if (index == 0) return 0.35f;
            if (index == 1) return 0.25f;
            if (index == 2) return 0.40f;
        }
        if (gate == 3)
        {
            if (index == 0) return 0.30f;
            if (index == 1) return 0.20f;
            if (index == 2) return 0.06f;
        }
        return 0f;
    }

    string KindShort(int kind)
    {
        if (kind == KindEntry) return "ENTRY";
        if (kind == KindCombat) return "COMBAT";
        if (kind == KindSupply) return "SUPPLY";
        if (kind == KindBoss) return "BOSS-PROTOTYPE";
        if (kind == KindBossReward) return "BOSS-REWARD";
        if (kind == KindDecision) return "DECISION";
        return "?";
    }

    string CurrentFloorId()
    {
        if (floorIndex >= 0 && floorIndex < FloorCount) return FloorId(floorIndex);
        return "R0";
    }

    string StateName()
    {
        if (state == Waiting) return "Waiting";
        if (state == Entry) return "Entry";
        if (state == SpawnRequest) return "SpawnRequest";
        if (state == Fighting) return "Fighting";
        if (state == Advance) return "Advance";
        if (state == Offering) return "Offering";
        if (state == Completed) return "Completed";
        if (state == Failed) return "Failed";
        if (state == Interrupted) return "Interrupted";
        if (state == Extracted) return "Extracted";
        return "Unknown";
    }

    string StateLabel()
    {
        if (state == Waiting) return "READY - open Mods page and click the StageF button";
        if (state == Entry) return "ENTRY - opening the next gate";
        if (state == SpawnRequest) return "SPAWNING - waiting for every native callback and setup";
        if (state == Fighting) return "FIGHTING - clear all native Zombies in this wave";
        if (state == Advance) return advanceToNextWave ? "WAVE CLEARED - next wave in 1.5s" : "FLOOR CLEARED - next in 1.5s";
        if (state == Offering)
        {
            int offeringKind = FloorKind(floorIndex >= 0 && floorIndex < FloorCount ? floorIndex : 0);
            if (offeringKind == KindDecision) return "CHOICE OPEN - continue to Chapter 2 or extract; click a mouse button (F6 / F7 fallback)";
            if (offeringKind == KindBossReward) return "CHOICE OPEN - pick one boss boon with the mouse (F6 / F7 / F8 fallback)";
            return "CHOICE OPEN - click a card, or F6 / F7 / F8 if the modal is closed";
        }
        if (state == Completed) return "COMPLETED - two chapters, 26 native Zombies; boons removed; simulated receipt only";
        if (state == Extracted) return "EXTRACTED - left after the first boss; simulated receipt only; no item rewards";
        if (state == Failed) return "FAILED - " + endReason;
        if (state == Interrupted) return "INTERRUPTED - " + endReason;
        return "UNKNOWN";
    }

    string HudText()
    {
        int shownIndex = (floorIndex >= 0 && floorIndex < FloorCount) ? floorIndex : 0;
        int shownKind = FloorKind(shownIndex);
        int shownSlot = FloorSlot(shownIndex);
        string s = "INFINITE RIFT / TWO-CHAPTER EXPEDITION  v0.7.0\n";
        s += "CH " + UKismetStringLibrary.Conv_IntToString(FloorChapter(shownIndex)) + "/2  ";
        if (shownSlot > 0)
            s += "FLOOR " + UKismetStringLibrary.Conv_IntToString(shownSlot) + "/5  ";
        s += FloorId(shownIndex) + " " + KindShort(shownKind) + " - " + FloorName(shownIndex) + "\n";
        s += "TOTAL KILLS " + UKismetStringLibrary.Conv_IntToString(completed) + "/" + UKismetStringLibrary.Conv_IntToString(TotalEnemies) + "   ";
        if (shownKind == KindCombat || shownKind == KindBoss)
        {
            s += "WAVE " + UKismetStringLibrary.Conv_IntToString(waveIndex + 1) + "/" + UKismetStringLibrary.Conv_IntToString(FloorWaves(shownIndex))
                + "  SPAWNED " + UKismetStringLibrary.Conv_IntToString(spawnedCount)
                + "  ALIVE " + UKismetStringLibrary.Conv_IntToString(aliveCount)
                + "  DEFEATED " + UKismetStringLibrary.Conv_IntToString(waveKilled) + "\n";
        }
        else if (shownKind == KindSupply || shownKind == KindBossReward)
        {
            s += "TEMP BOONS - choose 1 of 3; run-only\n";
        }
        else if (shownKind == KindDecision)
        {
            s += "CONTINUE OR EXTRACT - choice does not spawn enemies\n";
        }
        else
        {
            s += "ENTRY GATE - no enemies\n";
        }

        s += "BOONS: " + (boonPickedText != "" ? boonPickedText : "none");
        if (activeBoonCount == 0 && boonPickedText != "") s += " (cleared)";
        s += "\n";

        var hero = World.Player(this) as ABaseCharacter;
        var asc = hero != null ? hero.AbilitySystemComponent : null;
        if (asc != null)
        {
            s += "READBACK DMG " + AttrText(asc, "MeleeDamageMultiplier")
                + "  ASPD " + AttrText(asc, "MeleeAttackSpeed")
                + "  MOVE " + AttrText(asc, "MovementSpeedMultiplier")
                + "  ARMOR " + AttrText(asc, "ArmorMultiplier")
                + "  REGEN " + AttrText(asc, "PassiveHealingPercentage")
                + "  HP " + AttrText(asc, "Health") + "\n";
        }
        else
        {
            s += "READBACK: hero unavailable\n";
        }
        s += "RECEIPT(memory only; NOT saved/credited): sealed bosses " + UKismetStringLibrary.Conv_IntToString(sealedBosses)
            + ", marks " + UKismetStringLibrary.Conv_IntToString(sealedMarks) + " | unsealed: ";
        if (state == Completed || state == Extracted) s += "none";
        else if (sealedBosses > 0) s += "progress after first boss (lost on interrupt)";
        else s += "all current progress (lost on interrupt)";
        s += "\n";
        double elapsed = runStartAt > 0.0 ? World.RealTime(this) - runStartAt : 0.0;
        if (elapsed < 0.0) elapsed = 0.0;
        int elapsedTotal = (int)elapsed;
        string timeText = UKismetStringLibrary.Conv_IntToString(elapsedTotal / 60) + ":"
            + (elapsedTotal % 60 < 10 ? "0" : "") + UKismetStringLibrary.Conv_IntToString(elapsedTotal % 60);
        if (state == Completed || state == Extracted || state == Failed || state == Interrupted) s += "\n";
        if (state == Completed)
            s += "RESULT: COMPLETED - CH 2/2, bosses 2/2, kills " + UKismetStringLibrary.Conv_IntToString(completed) + "/26, time " + timeText;
        else if (state == Extracted)
            s += "RESULT: EXTRACTED - CH 1/2, bosses 1/2, marks +5 (memory only), time " + timeText;
        else if (state == Failed || state == Interrupted)
            s += "RESULT: " + StateName() + " at " + timeText + " | sealed in memory: " + UKismetStringLibrary.Conv_IntToString(sealedMarks)
                + " marks; unsealed run progress is lost (no save)";
        if (state == Completed || state == Extracted || state == Failed || state == Interrupted) s += "\n";
        s += "STATUS: " + StateLabel();
        return s;
    }

    void UpdateHud()
    {
        if (hud == null) hud = StageFRunHud.Open(this);
        if (hud != null) hud.SetStatus(HudText());
    }

    void CloseHud()
    {
        if (hud == null) return;
        hud.Hide();
        hud = null;
    }

    bool IsActiveRun()
    {
        return state == Entry || state == SpawnRequest || state == Fighting || state == Advance || state == Offering;
    }

    void Say(string message, float seconds)
    {
        GameUI.Toast(this, "StageF: " + message, seconds);
    }

    // Swaps the subscription every time a fresh run is armed; no persisted armed value exists.
    void EnsureDeathListener()
    {
        if (deathListener != null || stopped) return;
        deathListener = GameEvents.Listen(this, GameChannels.UIPlayerDied, null, false);
        if (deathListener != null) deathListener.OnMessageReceived += OnPlayerDiedMessage;
    }

    void StopDeathListener()
    {
        if (deathListener == null) return;
        deathListener.OnMessageReceived -= OnPlayerDiedMessage;
        GameEvents.Stop(deathListener);
        deathListener = null;
    }

    void OnPlayerDiedMessage(UAsyncAction_ListenForGameplayMessage message, FGameplayTag channel)
    {
        if (stopped || !IsActiveRun()) return;
        Interrupt("player-died-game-message");
    }

    bool IsTerminalState()
    {
        return state == Completed || state == Extracted || state == Failed || state == Interrupted;
    }

    void ResetForNewRun()
    {
        UnbindMembers();
        CloseChoiceMenu();
        StopChoiceKeys();
        StopDeathListener();
        ClearActiveBoons("new-run-reset", false);
        int oldCleaned = CleanupOwnedActors();
        ownedActors.Clear();
        members.Clear();
        for (int i = 0; i < 4; i++)
        {
            boonEffects[i] = null;
            boonHandles[i] = new FActiveGameplayEffectHandle();
        }
        activeBoonCount = 0;
        boonPickedText = "";
        sealedBosses = 0;
        sealedMarks = 0;
        runStartAt = 0.0;
        completed = 0;
        waveKilled = 0;
        spawnedCount = 0;
        aliveCount = 0;
        failedCount = 0;
        waveSize = 0;
        waveIndex = 0;
        floorIndex = 0;
        state = Waiting;
        armed = false;
        advanceToNextWave = false;
        nextFloorAt = 0.0;
        waveDeadline = 0.0;
        nextCombatPoll = 0.0;
        lastPlayerSample = 0.0;
        missingPlayerSince = 0.0;
        lastPlayerHealth = -1f;
        heroHealthySeen = false;
        heroAliveTagSeen = false;
        waitCheckAt = 0.0;
        endReason = oldCleaned > 0 ? "previous-run-cleanup=" + UKismetStringLibrary.Conv_IntToString(oldCleaned) : "";
    }

    public void OnButtonPressed(string id)
    {
        if (id != StartButtonId) return;
        if (stopped) return;
        if (state == Waiting)
        {
            if (armed)
            {
                Say("button ignored (state=" + StateName() + ", kills=" + UKismetStringLibrary.Conv_IntToString(completed)
                    + "/" + UKismetStringLibrary.Conv_IntToString(TotalEnemies) + ")", 8f);
                return;
            }
            armed = true;
            waitCheckAt = 0.0;
            Say("armed in this level instance only - click again is ignored", 7f);
            UpdateHud();
            return;
        }
        if (IsTerminalState())
        {
            var hero = World.Player(this) as ABaseCharacter;
            if (armed || hero == null || hero.WorldState != ECharacterWorldState.InWorld || AliveTagCount(hero) <= 0)
            {
                Say("button ignored (new run waits for a living local hero; state=" + StateName() + ")", 8f);
                return;
            }
            ResetForNewRun();
            armed = true;
            waitCheckAt = 0.0;
            Say("previous run cleared in memory - new run armed in this level instance only", 8f);
            UpdateHud();
            return;
        }
        Say("button ignored (state=" + StateName() + ", kills=" + UKismetStringLibrary.Conv_IntToString(completed)
            + "/" + UKismetStringLibrary.Conv_IntToString(TotalEnemies) + ")", 8f);
    }

    // Optional Blueprint Loader lifecycle event. ReceiveEndPlay is the guaranteed local cleanup path.
    public void OnDisabled()
    {
        Interrupt("disabled");
    }

    float HealthOf(ABaseCharacter character)
    {
        if (character == null) return -1f;
        var asc = character.AbilitySystemComponent;
        if (asc == null) return -1f;
        return asc.GetGameplayAttributeCurrentValue(Unreal.ClassOf<USWAttributeSet>(), "Health");
    }

    int AliveTagCount(ABaseCharacter character)
    {
        if (character == null) return 0;
        var asc = character.AbilitySystemComponent;
        if (asc == null) return 0;
        return asc.GetGameplayTagCount(GameUI.Tag(AliveTag));
    }

    bool HeroIsAlive(double now)
    {
        var hero = World.Player(this) as ABaseCharacter;
        bool paused = UGameplayStatics.IsGamePaused(this);
        if (hero == null)
        {
            if (paused) return true;
            if (missingPlayerSince <= 0.0) missingPlayerSince = now;
            if (now - missingPlayerSince >= 0.75)
            {
                Interrupt("hero-pawn-unavailable");
                return false;
            }
            return true;
        }
        missingPlayerSince = 0.0;

        int aliveTags = AliveTagCount(hero);
        if (aliveTags > 0) heroAliveTagSeen = true;
        else if (heroAliveTagSeen)
        {
            Interrupt("hero-alive-tag-cleared");
            return false;
        }

        float hp = HealthOf(hero);
        if (hp > 0f)
        {
            heroHealthySeen = true;
            if (hp != lastPlayerHealth && now - lastPlayerSample >= 0.5)
            {
                lastPlayerSample = now;
                lastPlayerHealth = hp;
                UpdateHud();
            }
        }
        if (hero.WorldState != ECharacterWorldState.InWorld || (heroHealthySeen && hp <= 0f))
        {
            Interrupt("hero-dead-or-downed");
            return false;
        }
        return true;
    }

    bool IsMemberActive(RiftSpawnTicket member)
    {
        if (member == null || members == null) return false;
        for (int i = 0; i < members.Count; i++)
            if (members[i] == member) return true;
        return false;
    }

    bool IsActorAlreadyInWave(AActor actor)
    {
        for (int i = 0; i < members.Count; i++)
            if (members[i].ResolvedActor == actor) return true;
        return false;
    }

    // Record only actors delivered to this run's own ticket callbacks; never scan world actors.
    void TrackOwnedActor(AActor actor)
    {
        if (actor == null || actor == this || actor == World.Player(this)) return;
        for (int i = 0; i < ownedActors.Count; i++)
            if (ownedActors[i] == actor) return;
        ownedActors.Add(actor);
    }

    // Reverse the native actor setup, then destroy while still valid.
    int CleanupOwnedActors()
    {
        int issued = 0;
        var hero = World.Player(this);
        for (int i = 0; i < ownedActors.Count; i++)
        {
            var actor = ownedActors[i];
            if (actor == null || actor == this || actor == hero) continue;
            if (!UKismetSystemLibrary.IsValid(actor)) continue;
            USWGameplayUtil.DeprecatedActorTeardown(actor);
            if (UKismetSystemLibrary.IsValid(actor)) actor.K2_DestroyActor();
            issued++;
        }
        ownedActors.Clear();
        return issued;
    }

    bool AnyMemberFailed()
    {
        for (int i = 0; i < members.Count; i++)
            if (members[i].Failed) return true;
        return false;
    }

    bool AllMembersReady()
    {
        if (members.Count != waveSize || spawnedCount != waveSize) return false;
        for (int i = 0; i < members.Count; i++)
        {
            var member = members[i];
            if (!member.Ready || !member.SetupComplete || member.Failed) return false;
        }
        return true;
    }

    void UnbindMembers()
    {
        for (int i = 0; i < members.Count; i++)
        {
            if (members[i] != null) members[i].Unbind();
        }
        members.Clear();
    }

    // Called by a ticket's own OnPostConstruct subscription; callback order across tickets is irrelevant.
    public void HandleConstructed(RiftSpawnTicket member, AActor actor)
    {
        if (stopped || state != SpawnRequest || member == null || actor == null || !IsMemberActive(member)) return;
        if (member.FloorIndex != floorIndex || member.ConstructSeen || member.Failed) return;
        member.ConstructSeen = true;
        member.ConstructedActor = actor;
        TrackOwnedActor(actor);
        string id = CurrentFloorId();
        Say(id + " slot " + UKismetStringLibrary.Conv_IntToString(member.Slot)
            + "/" + UKismetStringLibrary.Conv_IntToString(waveSize) + " post-construct " + UKismetSystemLibrary.GetObjectName(actor), 4f);
        USWGameplayUtil.DeprecatedActorSetup(actor, member.SpawnTag);
        if (stopped || state != SpawnRequest || !IsMemberActive(member)) return;
        member.SetupComplete = true;
        Say(id + " slot " + UKismetStringLibrary.Conv_IntToString(member.Slot)
            + "/" + UKismetStringLibrary.Conv_IntToString(waveSize) + " native setup returned", 4f);
    }

    // Called by a ticket's own OnPostSpawn subscription. Records exactly one actor for that ticket.
    public void HandleSpawned(RiftSpawnTicket member, AActor actor)
    {
        if (stopped || state != SpawnRequest || member == null || actor == null || !IsMemberActive(member)) return;
        if (member.FloorIndex != floorIndex || member.Ready || member.Failed) return;
        if (IsActorAlreadyInWave(actor))
        {
            member.Failed = true;
            failedCount++;
            Say("duplicate actor callback ignored on " + CurrentFloorId() + " slot "
                + UKismetStringLibrary.Conv_IntToString(member.Slot), 7f);
            return;
        }
        TrackOwnedActor(actor);
        member.ResolvedActor = actor;
        member.Ready = true;
        member.SpawnedAt = World.RealTime(this);
        spawnedCount++;
        aliveCount++;
        Say(CurrentFloorId() + " slot " + UKismetStringLibrary.Conv_IntToString(member.Slot)
            + "/" + UKismetStringLibrary.Conv_IntToString(waveSize) + " spawned " + UKismetSystemLibrary.GetObjectName(actor)
            + " (" + UKismetStringLibrary.Conv_IntToString(spawnedCount) + "/" + UKismetStringLibrary.Conv_IntToString(waveSize) + ")", 4f);
        UpdateHud();
    }

    // Called by a ticket's own OnFailedSpawn subscription. Marking only; next tick fails the whole floor.
    public void HandleFailedSpawn(RiftSpawnTicket member)
    {
        if (stopped || state != SpawnRequest || member == null || !IsMemberActive(member)) return;
        if (member.FloorIndex != floorIndex || member.Ready || member.Failed) return;
        member.Failed = true;
        failedCount++;
        Say("native spawn FAILED on " + CurrentFloorId() + " slot " + UKismetStringLibrary.Conv_IntToString(member.Slot), 7f);
        UpdateHud();
    }

    void StartRunIfReady(double now)
    {
        if (state != Waiting || stopped || !armed) return;
        if (World.Player(this) == null || World.PlayerController(this) == null) return;
        armed = false;
        floorIndex = 0;
        waveIndex = 0;
        waveSize = 0;
        completed = 0;
        waveKilled = 0;
        spawnedCount = 0;
        aliveCount = 0;
        failedCount = 0;
        missingPlayerSince = 0.0;
        heroHealthySeen = false;
        heroAliveTagSeen = false;
        lastPlayerHealth = -1f;
        lastPlayerSample = 0.0;
        endReason = "";
        sealedBosses = 0;
        sealedMarks = 0;
        advanceToNextWave = false;
        runStartAt = now;
        boonPickedText = "";
        activeBoonCount = 0;
        ownedActors.Clear();
        EnsureDeathListener();
        state = Entry;
        nextFloorAt = now + EntrySeconds;
        Say("in-memory armed run consumed - R0 ENTRY, opening first gate", 6f);
        UpdateHud();
    }

    void EnterFloor(int index)
    {
        if (stopped) return;
        if (index < 0 || index >= FloorCount)
        {
            Fail("invalid-floor-index-" + UKismetStringLibrary.Conv_IntToString(index));
            return;
        }
        int kind = FloorKind(index);
        string id = FloorId(index);
        string name = FloorName(index);
        floorIndex = index;
        waveIndex = 0;
        advanceToNextWave = false;
        waveSize = 0;
        waveKilled = 0;
        spawnedCount = 0;
        aliveCount = 0;
        failedCount = 0;
        endReason = "";

        if (kind == KindEntry)
        {
            state = Entry;
            nextFloorAt = World.RealTime(this) + EntrySeconds;
            Say(id + " ENTRY - " + name + "; no enemies on this floor", 5f);
            UpdateHud();
            return;
        }
        if (kind == KindSupply || kind == KindBossReward || kind == KindDecision)
        {
            BeginChoice(index);
            return;
        }
        BeginCombat(index, 0);
    }

    void BeginCombat(int fIndex, int waveNumber)
    {
        if (stopped) return;
        string id = FloorId(fIndex);
        UnbindMembers();
        waveIndex = waveNumber;
        waveSize = FloorEnemyCount(fIndex);
        waveKilled = 0;
        spawnedCount = 0;
        aliveCount = 0;
        failedCount = 0;
        endReason = "";
        state = SpawnRequest;
        waveDeadline = World.RealTime(this) + SpawnTimeoutSeconds;
        nextCombatPoll = 0.0;
        UpdateHud();

        var spawn = USubsystemBlueprintLibrary.GetWorldSubsystem(this, Unreal.ClassOf<UActorSpawnSubsystem>()) as UActorSpawnSubsystem;
        if (spawn == null)
        {
            Fail("spawn-subsystem-null");
            return;
        }
        var player = World.Player(this);
        if (player == null)
        {
            Fail("player-pawn-null");
            return;
        }
        var origin = player.K2_GetActorLocation();
        var forward = player.GetActorForwardVector();
        var right = new FVector { X = -forward.Y, Y = forward.X, Z = 0f };
        FGameplayTag tag = GameUI.Tag(MobTag);
        // Issue all requests in the same tick; none waits for an earlier callback. Each gets its own ticket.
        for (int slot = 1; slot <= waveSize; slot++)
        {
            var member = UGameplayStatics.SpawnObject(Unreal.ClassOf<RiftSpawnTicket>(), this) as RiftSpawnTicket;
            if (member == null)
            {
                Fail("response-object-null");
                return;
            }
            members.Add(member);
            member.Bind(this, fIndex, slot, tag);

            float ahead = 180f;
            float sideways = 0f;
            if (waveSize == 2)
            {
                if (slot == 1) sideways = -75f;
                else sideways = 75f;
            }
            else if (waveSize == 3)
            {
                if (slot == 1)
                {
                    ahead = 205f;
                }
                else if (slot == 2)
                {
                    ahead = 150f;
                    sideways = -95f;
                }
                else
                {
                    ahead = 150f;
                    sideways = 95f;
                }
            }
            var at = new FVector
            {
                X = origin.X + forward.X * ahead + right.X * sideways,
                Y = origin.Y + forward.Y * ahead + right.Y * sideways,
                Z = origin.Z,
            };
            var transform = UKismetMathLibrary.MakeTransform(at, new FRotator(), new FVector { X = 1f, Y = 1f, Z = 1f });
            Say("requesting " + id + " wave " + UKismetStringLibrary.Conv_IntToString(waveNumber + 1)
                + "/" + UKismetStringLibrary.Conv_IntToString(FloorWaves(fIndex)) + " slot "
                + UKismetStringLibrary.Conv_IntToString(slot)
                + "/" + UKismetStringLibrary.Conv_IntToString(waveSize) + " (all requests issued together)", 4f);
            spawn.RequestSpawnActorBP(tag, transform, EActorSpawnPriority.EPriority_Normal, this, null,
                ESpawnActorCollisionHandlingMethod.AlwaysSpawn, member, null);
        }
    }

    bool TryAttribute(UAbilitySystemComponent asc, string name, out FGameplayAttribute attribute)
    {
        attribute = new FGameplayAttribute();
        if (asc == null) return false;
        return USWCoreGASUtil.TryGetAttributeSlow(asc, name, out attribute);
    }

    string AttrText(UAbilitySystemComponent asc, string name)
    {
        if (asc == null) return "?";
        FGameplayAttribute attribute;
        if (!TryAttribute(asc, name, out attribute)) return "?";
        bool found = false;
        float value = asc.GetGameplayAttributeValue(attribute, out found);
        if (!found) return "?";
        return UKismetStringLibrary.Conv_DoubleToString(value);
    }

    void EnsureChoiceKeys()
    {
        if (stopped) return;
        if (keyChoiceA == null)
        {
            keyChoiceA = Input.OnKey(this, "F6");
            if (keyChoiceA != null) keyChoiceA.Pressed += ChooseKeyZero;
        }
        if (keyChoiceB == null)
        {
            keyChoiceB = Input.OnKey(this, "F7");
            if (keyChoiceB != null) keyChoiceB.Pressed += ChooseKeyOne;
        }
        if (keyChoiceC == null)
        {
            keyChoiceC = Input.OnKey(this, "F8");
            if (keyChoiceC != null) keyChoiceC.Pressed += ChooseKeyTwo;
        }
    }

    void StopChoiceKeys()
    {
        if (keyChoiceA != null) { keyChoiceA.Stop(); keyChoiceA = null; }
        if (keyChoiceB != null) { keyChoiceB.Stop(); keyChoiceB = null; }
        if (keyChoiceC != null) { keyChoiceC.Stop(); keyChoiceC = null; }
    }

    void ChooseKeyZero() { ChooseOffered(0, "key-F6"); }
    void ChooseKeyOne() { ChooseOffered(1, "key-F7"); }
    void ChooseKeyTwo() { ChooseOffered(2, "key-F8"); }

    void CloseChoiceMenu()
    {
        var menu = choiceMenu;
        choiceMenu = null;
        if (menu == null) return;
        if (UKismetSystemLibrary.IsValid(menu) && menu.IsActivated()) GameUI.Close(menu);
    }

    void BeginChoice(int fIndex)
    {
        state = Offering;
        EnsureChoiceKeys();
        EnsureDeathListener();
        int kind = FloorKind(fIndex);
        string id = FloorId(fIndex);
        ModMenu menu = null;
        if (kind == KindDecision)
        {
            var m = GameUI.Open(this, GameLayers.InGameMenu, Unreal.ClassOf<RiftDecisionMenu>()) as RiftDecisionMenu;
            if (m != null) { m.Owner = this; menu = m; }
        }
        else if (kind == KindBossReward)
        {
            var m = GameUI.Open(this, GameLayers.InGameMenu, Unreal.ClassOf<RiftBossRewardMenu>()) as RiftBossRewardMenu;
            if (m != null) { m.Owner = this; menu = m; }
        }
        else if (FloorOfferGroup(fIndex) == 0)
        {
            var m = GameUI.Open(this, GameLayers.InGameMenu, Unreal.ClassOf<RiftGateZeroMenu>()) as RiftGateZeroMenu;
            if (m != null) { m.Owner = this; menu = m; }
        }
        else if (FloorOfferGroup(fIndex) == 1)
        {
            var m = GameUI.Open(this, GameLayers.InGameMenu, Unreal.ClassOf<RiftGateOneMenu>()) as RiftGateOneMenu;
            if (m != null) { m.Owner = this; menu = m; }
        }
        else
        {
            var m = GameUI.Open(this, GameLayers.InGameMenu, Unreal.ClassOf<RiftGateThreeMenu>()) as RiftGateThreeMenu;
            if (m != null) { m.Owner = this; menu = m; }
        }
        if (menu != null)
        {
            choiceMenu = menu;
            if (kind == KindDecision) Say(id + " DECISION - continue into Chapter 2 or extract with simulated receipt?", 8f);
            else if (kind == KindBossReward) Say(id + " BOSS REWARD - choose one of three stronger temporary boons", 8f);
            else Say(id + " SUPPLY - choose one of three temporary boons", 7f);
        }
        else
        {
            if (kind == KindDecision) Say(id + " DECISION - modal unavailable; press F6 to continue or F7 to extract", 10f);
            else Say(id + " CHOICE - modal unavailable; press F6 / F7 / F8", 9f);
        }
        UpdateHud();
    }

    bool ApplyBoon(int gate, int index)
    {
        var hero = World.Player(this) as ABaseCharacter;
        var asc = hero != null ? hero.AbilitySystemComponent : null;
        if (hero == null || asc == null)
        {
            Say("no local playable hero - boon not applied", 7f);
            return false;
        }
        if (activeBoonCount < 0 || activeBoonCount >= 4)
        {
            Say("boon slots full - offer rejected", 7f);
            return false;
        }

        string attrName = BoonAttribute(gate, index);
        FGameplayAttribute attribute;
        if (attrName == "" || !TryAttribute(asc, attrName, out attribute))
        {
            Say("attribute not found: " + attrName + " - boon not applied", 8f);
            return false;
        }

        UGameplayEffect effect = null;
        if (gate == 0)
            effect = UGameplayStatics.SpawnObject(Unreal.ClassOf<RiftBoonEffect>(), this) as RiftBoonEffect;
        else if (gate == 1)
            effect = UGameplayStatics.SpawnObject(Unreal.ClassOf<RiftBoonEffectTier2>(), this) as RiftBoonEffectTier2;
        else if (gate == 2)
            effect = UGameplayStatics.SpawnObject(Unreal.ClassOf<RiftBoonEffectBoss>(), this) as RiftBoonEffectBoss;
        else
            effect = UGameplayStatics.SpawnObject(Unreal.ClassOf<RiftBoonEffectTier3>(), this) as RiftBoonEffectTier3;
        if (effect == null)
        {
            Say("could not create runtime effect - boon not applied", 8f);
            return false;
        }

        effect.DurationPolicy = EGameplayEffectDurationType.HasDuration;
        effect.DurationMagnitude = new FGameplayEffectModifierMagnitude
        {
            MagnitudeCalculationType = EGameplayEffectMagnitudeCalculation.ScalableFloat,
            ScalableFloatMagnitude = new FScalableFloat { Value = BoonDurationSeconds },
        };
        effect.ChanceToApplyToTarget = new FScalableFloat { Value = 1f };
        effect.Modifiers = new List<FGameplayModifierInfo>
        {
            new FGameplayModifierInfo
            {
                Attribute = attribute,
                // Live 0.1.0 probe showed MultiplyAdditive(+0.2) read back as 0.2 on a 1.0 baseline.
                // The 0.1.1 additive probe read back 1.2. Use the live-verified additive path here.
                ModifierOp = EGameplayModOp.Additive,
                ModifierMagnitude = new FGameplayEffectModifierMagnitude
                {
                    MagnitudeCalculationType = EGameplayEffectMagnitudeCalculation.ScalableFloat,
                    ScalableFloatMagnitude = new FScalableFloat { Value = BoonMagnitude(gate, index) },
                },
            },
        };

        var spec = UAbilitySystemBlueprintLibrary.MakeSpecHandle(effect, hero, hero, 1f);
        spec = UAbilitySystemBlueprintLibrary.SetDuration(spec, BoonDurationSeconds);
        var handle = asc.BP_ApplyGameplayEffectSpecToSelf(spec);
        if (handle.Handle == 0)
        {
            Say("boon apply failed (invalid handle) - still offered", 8f);
            return false;
        }
        int slot = activeBoonCount;
        boonEffects[slot] = effect;
        boonHandles[slot] = handle;
        activeBoonCount++;
        Say("APPLIED " + ShortBoonName(gate, index) + " / " + attrName + " +"
            + UKismetStringLibrary.Conv_DoubleToString(BoonMagnitude(gate, index)) + " Additive; run-only", 8f);
        return true;
    }

    public void ChooseOffered(int index, string source)
    {
        if (stopped || state != Offering) return;
        if (floorIndex < 0 || floorIndex >= FloorCount) return;
        if (index < 0 || index >= 3) return;
        int kind = FloorKind(floorIndex);
        if (kind == KindDecision)
        {
            if (index == 0)
            {
                CloseChoiceMenu();
                state = Advance;
                advanceToNextWave = false;
                nextFloorAt = World.RealTime(this) + SupplyPauseSeconds;
                Say("CHOSE CONTINUE via " + source + " - descending into Chapter 2; unsealed progress remains at risk", 9f);
                UpdateHud();
            }
            else if (index == 1)
            {
                ExtractRun("extract-after-first-boss");
            }
            return;
        }
        if (kind != KindSupply && kind != KindBossReward) return;
        int gate = FloorOfferGroup(floorIndex);
        if (!ApplyBoon(gate, index))
        {
            UpdateHud();
            return;
        }
        string chosen = ShortBoonName(gate, index);
        if (boonPickedText != "") boonPickedText += " + ";
        boonPickedText += chosen;
        CloseChoiceMenu();
        state = Advance;
        advanceToNextWave = false;
        nextFloorAt = World.RealTime(this) + SupplyPauseSeconds;
        Say("CHOSE " + chosen + " via " + source + " - " + CurrentFloorId() + " gate cleared; next node soon", 8f);
        UpdateHud();
    }

    void ClearActiveBoons(string reason, bool notify)
    {
        var hero = World.Player(this) as ABaseCharacter;
        var asc = hero != null ? hero.AbilitySystemComponent : null;
        bool had = activeBoonCount > 0;
        if (asc != null)
        {
            for (int i = 0; i < activeBoonCount; i++)
                asc.RemoveActiveGameplayEffect(boonHandles[i], 1);
            if (had)
            {
                // Fallback for stale handles. Remove only this mod's four dedicated GE classes.
                asc.RemoveActiveGameplayEffectBySourceEffect(Unreal.ClassOf<RiftBoonEffect>(), asc, 1);
                asc.RemoveActiveGameplayEffectBySourceEffect(Unreal.ClassOf<RiftBoonEffectTier2>(), asc, 1);
                asc.RemoveActiveGameplayEffectBySourceEffect(Unreal.ClassOf<RiftBoonEffectBoss>(), asc, 1);
                asc.RemoveActiveGameplayEffectBySourceEffect(Unreal.ClassOf<RiftBoonEffectTier3>(), asc, 1);
            }
        }
        for (int i = 0; i < 4; i++)
        {
            boonEffects[i] = null;
            boonHandles[i] = new FActiveGameplayEffectHandle();
        }
        activeBoonCount = 0;
        if (had && notify) Say("run-only boons cleared (" + reason + "); attribute effects removed", 7f);
    }

    void MarkDefeated(RiftSpawnTicket member, string reason)
    {
        if (member == null || member.Defeated) return;
        member.Defeated = true;
        waveKilled++;
        completed++;
        if (aliveCount > 0) aliveCount--;
        Say(CurrentFloorId() + " wave " + UKismetStringLibrary.Conv_IntToString(waveIndex + 1) + "/"
            + UKismetStringLibrary.Conv_IntToString(FloorWaves(floorIndex)) + " slot " + UKismetStringLibrary.Conv_IntToString(member.Slot)
            + "/" + UKismetStringLibrary.Conv_IntToString(waveSize) + " killed (" + reason + ") - floor "
            + UKismetStringLibrary.Conv_IntToString(waveKilled) + "/" + UKismetStringLibrary.Conv_IntToString(waveSize)
            + ", total kills " + UKismetStringLibrary.Conv_IntToString(completed) + "/" + UKismetStringLibrary.Conv_IntToString(TotalEnemies), 5f);
    }

    void CompleteRun()
    {
        sealedBosses = 2;
        sealedMarks = 15;
        state = Completed;
        armed = false;
        endReason = "both-chapters-cleared";
        StopDeathListener();
        StopChoiceKeys();
        CloseChoiceMenu();
        // Simulated receipt only: remove every run-only effect and do not give any item/currency/XP.
        ClearActiveBoons("completed", false);
        ownedActors.Clear();
        Say("COMPLETED - two chapters, 26 native Zombies cleared; total kills "
            + UKismetStringLibrary.Conv_IntToString(completed) + "/" + UKismetStringLibrary.Conv_IntToString(TotalEnemies)
            + "; simulated receipt +15 marks is MEMORY ONLY / NOT credited; boons removed; NO item rewards", 15f);
        UpdateHud();
    }

    void ExtractRun(string reason)
    {
        if (state == Completed || state == Extracted || state == Failed || state == Interrupted) return;
        UnbindMembers();
        state = Extracted;
        armed = false;
        endReason = reason;
        StopDeathListener();
        StopChoiceKeys();
        CloseChoiceMenu();
        ClearActiveBoons("extracted", false);
        ownedActors.Clear();
        Say("EXTRACTED - simulated receipt +5 marks (MEMORY ONLY, not saved/credited); boons removed; NO item rewards", 15f);
        UpdateHud();
    }

    void CompleteFloorIfEmpty(double now)
    {
        if (state != Fighting || waveSize <= 0) return;
        if (spawnedCount != waveSize || waveKilled != waveSize || aliveCount != 0) return;
        UnbindMembers();
        if (waveIndex + 1 < FloorWaves(floorIndex))
        {
            int clearedWave = waveIndex + 1;
            waveIndex++;
            state = Advance;
            advanceToNextWave = true;
            nextFloorAt = now + IntermissionSeconds;
            Say(CurrentFloorId() + " wave " + UKismetStringLibrary.Conv_IntToString(clearedWave) + "/"
                + UKismetStringLibrary.Conv_IntToString(FloorWaves(floorIndex)) + " cleared ("
                + UKismetStringLibrary.Conv_IntToString(waveKilled) + "/" + UKismetStringLibrary.Conv_IntToString(waveSize)
                + ", total " + UKismetStringLibrary.Conv_IntToString(completed) + "/" + UKismetStringLibrary.Conv_IntToString(TotalEnemies)
                + ") - next wave in 1.5s", 6f);
            UpdateHud();
            return;
        }
        if (floorIndex == 5)
        {
            sealedBosses = 1;
            sealedMarks = 5;
            Say("BOSS 1 sealed (MEMORY ONLY, not saved/credited): simulated marks +5; no items; unsealed progress stays at risk", 11f);
        }
        if (floorIndex >= FloorCount - 1)
        {
            CompleteRun();
            return;
        }
        state = Advance;
        advanceToNextWave = false;
        nextFloorAt = now + IntermissionSeconds;
        Say(CurrentFloorId() + " cleared (" + UKismetStringLibrary.Conv_IntToString(waveKilled)
            + "/" + UKismetStringLibrary.Conv_IntToString(waveSize) + ", total " + UKismetStringLibrary.Conv_IntToString(completed)
            + "/" + UKismetStringLibrary.Conv_IntToString(TotalEnemies) + ") - next floor in 1.5s", 6f);
        UpdateHud();
    }

    void Fail(string reason)
    {
        if (state == Completed || state == Extracted || state == Failed || state == Interrupted) return;
        UnbindMembers();
        state = Failed;
        armed = false;
        failedCount++;
        StopDeathListener();
        StopChoiceKeys();
        CloseChoiceMenu();
        ClearActiveBoons("failed", false);
        int cleaned = CleanupOwnedActors();
        endReason = reason + " / owned-cleanup-issued=" + UKismetStringLibrary.Conv_IntToString(cleaned);
        Say("FAILED: " + reason + " - owned cleanup issued=" + UKismetStringLibrary.Conv_IntToString(cleaned) + " (floor "
            + CurrentFloorId() + ", spawned " + UKismetStringLibrary.Conv_IntToString(spawnedCount) + "/"
            + UKismetStringLibrary.Conv_IntToString(waveSize) + ", alive " + UKismetStringLibrary.Conv_IntToString(aliveCount) + ")", 12f);
        UpdateHud();
    }

    void Interrupt(string reason)
    {
        if (state == Completed || state == Extracted || state == Failed || state == Interrupted) return;
        bool wasActive = IsActiveRun();
        UnbindMembers();
        state = Interrupted;
        armed = false;
        StopDeathListener();
        StopChoiceKeys();
        CloseChoiceMenu();
        ClearActiveBoons(reason, wasActive);
        int cleaned = CleanupOwnedActors();
        endReason = reason + " / owned-cleanup-issued=" + UKismetStringLibrary.Conv_IntToString(cleaned);
        if (wasActive) Say("INTERRUPTED: " + reason + " - no further requests; owned cleanup issued="
            + UKismetStringLibrary.Conv_IntToString(cleaned), 11f);
        UpdateHud();
    }

    public override void ReceiveTick(float deltaSeconds)
    {
        if (stopped) return;
        double now = World.RealTime(this);

        if (state == Waiting)
        {
            if (now < waitCheckAt) return;
            waitCheckAt = now + 0.2;
            if (armed && World.Player(this) != null && World.PlayerController(this) != null)
                StartRunIfReady(now);
            return;
        }
        if (!IsActiveRun()) return;
        if (!HeroIsAlive(now)) return;

        if (state == Entry)
        {
            if (now >= nextFloorAt) EnterFloor(floorIndex + 1);
            return;
        }
        if (state == Advance)
        {
            if (now >= nextFloorAt)
            {
                if (advanceToNextWave) BeginCombat(floorIndex, waveIndex);
                else EnterFloor(floorIndex + 1);
            }
            return;
        }
        if (state == Offering) return;

        if (state == SpawnRequest)
        {
            if (AnyMemberFailed())
            {
                Fail("native-spawn-failed-" + CurrentFloorId());
                return;
            }
            if (AllMembersReady())
            {
                state = Fighting;
                nextCombatPoll = now;
                Say(CurrentFloorId() + " wave " + UKismetStringLibrary.Conv_IntToString(waveIndex + 1) + "/"
                    + UKismetStringLibrary.Conv_IntToString(FloorWaves(floorIndex)) + " ALL "
                    + UKismetStringLibrary.Conv_IntToString(waveSize) + " enemies spawned and set up - FIGHTING", 6f);
                UpdateHud();
                return;
            }
            if (now >= waveDeadline)
            {
                Fail("spawn-timeout-" + CurrentFloorId() + "-spawned-" + UKismetStringLibrary.Conv_IntToString(spawnedCount)
                    + "/" + UKismetStringLibrary.Conv_IntToString(waveSize));
            }
            return;
        }

        if (state == Fighting)
        {
            if (now < nextCombatPoll) return;
            nextCombatPoll = now + PollSeconds;
            bool anyNewlyDefeated = false;
            // Only this floor's Ready, not-yet-defeated members participate in end-of-floor evaluation.
            for (int i = 0; i < members.Count; i++)
            {
                var member = members[i];
                if (member == null || !member.Ready || member.Defeated || member.Failed) continue;
                bool valid = UKismetSystemLibrary.IsValid(member.ResolvedActor);
                if (!valid)
                {
                    MarkDefeated(member, "actor-invalid");
                    anyNewlyDefeated = true;
                    continue;
                }
                var character = member.ResolvedActor as ABaseCharacter;
                float hp = HealthOf(character);
                if (hp > 0f && !member.SawHealthy)
                {
                    member.SawHealthy = true;
                    member.LastHealth = hp;
                    Say(CurrentFloorId() + " slot " + UKismetStringLibrary.Conv_IntToString(member.Slot)
                        + " enemy hp=" + UKismetStringLibrary.Conv_DoubleToString(hp), 4f);
                }
                if (member.SawHealthy && hp != member.LastHealth && hp >= 0f)
                    member.LastHealth = hp;
                var worldState = character != null ? character.WorldState : ECharacterWorldState.InWorld;
                if (now - member.SpawnedAt >= 1.0 && ((member.SawHealthy && hp <= 0f) || worldState != ECharacterWorldState.InWorld))
                {
                    MarkDefeated(member, member.SawHealthy && hp <= 0f ? "health-zero" : "world-state");
                    anyNewlyDefeated = true;
                }
            }
            if (anyNewlyDefeated)
            {
                UpdateHud();
                CompleteFloorIfEmpty(now);
            }
        }
    }

    protected override void ReceiveEndPlay(EEndPlayReason EndPlayReason)
    {
        stopped = true;
        UnbindMembers();
        armed = false;
        StopDeathListener();
        StopChoiceKeys();
        choiceMenu = null;
        ClearActiveBoons("level-end-play", false);
        int cleaned = 0;
        if (EndPlayReason == EEndPlayReason.Destroyed)
            cleaned = CleanupOwnedActors();
        else
            ownedActors.Clear();
        if (IsActiveRun())
        {
            state = Interrupted;
            endReason = "level-end-play / owned-cleanup-issued=" + UKismetStringLibrary.Conv_IntToString(cleaned);
        }
        CloseHud();
    }
}
