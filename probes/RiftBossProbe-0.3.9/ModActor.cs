using NeoRune;
using System.Collections.Generic;
using UE.EnhancedInput;
using UE.AngelscriptEnhancedInput;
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
using UE.SWCoreTypes;
using UE.WorldStateSystem;

namespace RiftBossProbe;

public struct RiftProfileSave
{
    public int Sigils;
    public int TotalBossKills;
    public int TotalNormalKills;
    public int BestRoom;
    public int ExchangedItems;
    public string LastOpening;
}

/// <summary>Per-request response object; callbacks are bound to this ticket, never looked up by scene scan.</summary>
public class RiftBossTicket : UActorSpawnResponseObjectDelegates
{
    public ModActor Owner;
    public FGameplayTag SpawnTag;
    public AActor ResolvedActor;
    public AActor ConstructedActor;
    public bool Ready;
    public bool Failed;
    public bool ConstructSeen;
    public bool SetupComplete;

    public void Bind(ModActor owner, FGameplayTag tag)
    {
        Owner = owner;
        SpawnTag = tag;
        OnPostConstruct += OnOwnConstructed;
        OnPostSpawn += OnOwnSpawned;
        OnFailedSpawn += OnOwnFailed;
    }

    void OnOwnConstructed(AActor actor)
    {
        if (Owner != null) Owner.HandleConstructed(this, actor);
    }

    void OnOwnSpawned(AActor actor)
    {
        if (Owner != null) Owner.HandleSpawned(this, actor);
    }

    void OnOwnFailed(TSoftClassPtr<AActor> actorClass, AActor constructedActor)
    {
        if (Owner != null) Owner.HandleFailed(this);
    }

    public void Unbind()
    {
        OnPostConstruct -= OnOwnConstructed;
        OnPostSpawn -= OnOwnSpawned;
        OnFailedSpawn -= OnOwnFailed;
        Owner = null;
    }
}

public class RiftBossProbeHud : ScreenWidget
{
    UTextBlock body;
    UBorder frame;

    public static RiftBossProbeHud Open(UObject context)
    {
        var widget = UWidgetBlueprintLibrary.Create(context, Unreal.ClassOf<RiftBossProbeHud>(), World.PlayerController(context)) as RiftBossProbeHud;
        if (widget == null || !widget.Build()) return null;
        widget.ShowAt(new FVector2D { X = 0, Y = 112 }, new FVector2D { X = 0.5f, Y = 0 }, ScreenWidget.UnderGameUI);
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
        frame = UGameplayStatics.SpawnObject(Unreal.ClassOf<UBorder>(), tree) as UBorder;
        body = UGameplayStatics.SpawnObject(Unreal.ClassOf<UTextBlock>(), tree) as UTextBlock;
        if (tree == null || frame == null || body == null) return false;
        var font = body.Font;
        font.Size = 13;
        body.SetFont(font);
        SetAccent(1f, 0.78f, 0.5f);
        frame.SetBrushColor(new FLinearColor { R = 0.05f, G = 0.07f, B = 0.11f, A = 0.86f });
        frame.SetPadding(new FMargin { Left = 16, Top = 10, Right = 16, Bottom = 10 });
        frame.AddChild(body);
        tree.RootWidget = frame;
        return true;
    }

    public void SetAccent(float r, float g, float b)
    {
        if (body == null) return;
        body.SetColorAndOpacity(new FSlateColor
        {
            SpecifiedColor = new FLinearColor { R = r, G = g, B = b, A = 1f },
            ColorUseRule = ESlateColorStylingMode.UseColor_Specified,
        });
    }

    public void SetStatus(string text)
    {
        if (body != null) body.SetText(text);
    }
}

/// <summary>Full-screen dark-violet Rift portal loading curtain that hides level streaming & teleport transitions.</summary>
public class RiftTransitionOverlay : ScreenWidget
{
    UTextBlock caption;

    public static RiftTransitionOverlay Open(UObject context, string message)
    {
        var w = UWidgetBlueprintLibrary.Create(context, Unreal.ClassOf<RiftTransitionOverlay>(), World.PlayerController(context)) as RiftTransitionOverlay;
        if (w == null || !w.Build(message)) return null;
        w.ShowAt(new FVector2D { X = 0, Y = 0 }, new FVector2D { X = 0.5f, Y = 0.5f }, ScreenWidget.UnderGameUI + 50);
        return w;
    }

    bool Build(string message)
    {
        var tree = WidgetTree;
        if (tree == null)
        {
            tree = UGameplayStatics.SpawnObject(Unreal.ClassOf<UWidgetTree>(), this) as UWidgetTree;
            WidgetTree = tree;
        }
        var bg = UGameplayStatics.SpawnObject(Unreal.ClassOf<UBorder>(), tree) as UBorder;
        caption = UGameplayStatics.SpawnObject(Unreal.ClassOf<UTextBlock>(), tree) as UTextBlock;
        if (tree == null || bg == null || caption == null) return false;
        var font = caption.Font;
        font.Size = 24;
        caption.SetFont(font);
        caption.SetColorAndOpacity(new FSlateColor
        {
            SpecifiedColor = new FLinearColor { R = 0.85f, G = 0.68f, B = 1.0f, A = 1f },
            ColorUseRule = ESlateColorStylingMode.UseColor_Specified,
        });
        caption.SetText(message);
        bg.SetBrushColor(new FLinearColor { R = 0.04f, G = 0.02f, B = 0.09f, A = 0.98f });
        bg.SetPadding(new FMargin { Left = 1920, Top = 1080, Right = 1920, Bottom = 1080 });
        bg.AddChild(caption);
        tree.RootWidget = bg;
        return true;
    }

    public void SetMessage(string text)
    {
        if (caption != null) caption.SetText(text);
    }
}

/// <summary>
/// Offline-only, unattended native Boss probe. It detects a stable local in-game world without input,
/// runs one guarded native melee action in a single round: native Soul Witch request -> sample targetability/hostility/HP ->
/// stop on first hero HP drop or five seconds -> tear down the exact owned actor -> audit at +1s ->
/// quarantine the hero for four more seconds. A persistent diagnostic marker prevents repeats
/// across level reloads.
/// It never sends OS input, damages an actor directly, loots, claims rewards or writes inventory/quests.
/// </summary>
[ModSetting.Heading("Rift Boss Probe 0.3.9 - 《无尽裂隙》全实装版（真实制式套/强化卡增伤 + 回血图腾 + 物理硬空气墙 + 存档持久化）")]
[ModSetting.Text("专用于离线测试角色（绝不触碰其他角色）。制式套、三选一强化卡、首领卡、商人包扎与强化武器、图腾残血复活全部真实生效；局外印记与战绩持久化至独立模组存档槽。")]
[ModSetting.EventButton("EnterRift", "英雄远征：进入无限裂隙（自带2.5x裂隙战力校准）", ButtonText = "英雄远征")]
[ModSetting.EventButton("DirectEnterRift", "直接进入（空手1.0x，不自动发装）", ButtonText = "直接进入")]
[ModSetting.EventButton("ToggleEndlessMode", "切换无尽模式（打通8关后继续进入第2+区段）", ButtonText = "切换无尽模式")]
[ModSetting.EventButton("ChooseDoorLeft", "选择左门进入下一关", ButtonText = "选左门")]
[ModSetting.EventButton("ChooseDoorRight", "选择右门进入下一关（风险2波次+1碎片）", ButtonText = "选右门")]
[ModSetting.EventButton("PickCard1", "强化三选一：选择第 1 张卡（真实增伤）", ButtonText = "选卡1")]
[ModSetting.EventButton("PickCard2", "强化三选一：选择第 2 张卡（真实增伤）", ButtonText = "选卡2")]
[ModSetting.EventButton("PickCard3", "强化三选一：选择第 3 张卡（真实增伤）", ButtonText = "选卡3")]
[ModSetting.EventButton("SkipCards", "跳过本关三选一（不发额外货币）", ButtonText = "跳过选卡")]
[ModSetting.EventButton("RerollCards", "重抽本关三选一（3碎片，每关最多1次）", ButtonText = "重抽(3片)")]
[ModSetting.EventButton("PresetVanguard", "制式套：破阵者（3.5x近战真实增伤）", ButtonText = "破阵者(3.5x)")]
[ModSetting.EventButton("PresetRanger", "制式套：巡林客（3.5x远程/2.5x近战）", ButtonText = "巡林客(3.5x)")]
[ModSetting.EventButton("PresetStorm", "制式套：引雷师（3.0x全伤害真实增伤）", ButtonText = "引雷师(3.0x)")]
[ModSetting.EventButton("PresetKeeper", "制式套：兽群守望者（3.0x近战真实增伤）", ButtonText = "守望者(3.0x)")]
[ModSetting.EventButton("MerchantBandage", "商人服务：包扎真实回血（1碎片回复20%HP）", ButtonText = "包扎回血(1片)")]
[ModSetting.EventButton("MerchantImprove", "商人服务：武器真实强化+10%（3碎片，上限2次）", ButtonText = "强化+10%(3片)")]
[ModSetting.EventButton("RefillTotem", "首领后抉择：免费补回图腾（空缺时）", ButtonText = "补回图腾")]
[ModSetting.EventButton("ExchangeSigils60", "营地兑换：60印记定向部位（写入模组存档）", ButtonText = "60印记兑换")]
[ModSetting.EventButton("ExitRift", "退出无限裂隙、恢复原属性并安全回主世界", ButtonText = "退出并回滚")]
[ModSetting.EventButton("BossStop", "停止当前裂隙并清理目标", ButtonText = "停止并清理")]

public class ModActor : AActor, IModSettings
{
    const int Detecting = 0;
    const int PreflightState = 1;
    const int SpawnRequest = 2;
    const int Observing = 3;
    const int Auditing = 4;
    const int Quarantine = 5;
    const int Completed = 6;
    const int Halted = 7;

    const int MaxRounds = 8;
    const int RoomsPerSector = 8;
    const int EndlessMaxRounds = 32;
    const double DetectDwellSeconds = 1.0;
    const double SpawnTimeoutSeconds = 8.0;
    const double ObserveForSeconds = 5.0;
    const double RiftCombatSeconds = 60.0;
    const float RiftMapZ = 50000f;
    const double PollSeconds = 0.25;
    const double AuditSeconds = 1.0;
    const double QuarantineSeconds = 4.0;
    const float MinHeroFraction = 0.5f;

    RiftBossTicket ticket;
    AActor enemy;
    RiftBossProbeHud hud;
    UAsyncAction_ListenForGameplayMessage deathListener;
    string selectedTag = "";
    string selectedLabel = "";
    string stateText = "SCANNING - local in-game world with valid hero";
    string resultText = "";
    string enemyText = "-";
    string targetText = "?";
    string hostileText = "?";
    int state = Detecting;
    double observeDeadline;
    double spawnedAt;
    double nextPoll;
    double detectSince = -1;
    double detectNextPoll;
    double auditAt;
    double quarantineDeadline;
    double quarantineNextPoll;
    string bossRead = "-";
    string heroRead = "-";
    string elapsed = "-";
    float lastEnemyHealth = -1f;
    float lastHeroHealth = -1f;
    float previousHeroHealth = -1f;
    bool heroSampleSeen;
    bool sawHealthy;
    bool sawHeroDamage;
    bool stopped;

    string saved = "";
    int frames;
    int bCount;
    int hCount;
    float bFirst;
    float hFirst;
    float bLast;
    float hLast;
    float bLow;
    float hLow;
    string targetEver = "?";
    string hostileEver = "?";
    string firstDrop = "-";

    string pendingStop = "";
    int durationMs;
    int checks;
    float baseline = -1f;
    string exportStatus = "-";
    int issuedCount;
    string endReason = "none";
    string heroLookup = "NA";
    string bossLookup = "NA";
    bool auditPending;
    AActor tracked;

    string sessionKey = "";
    int roundNo;
    int completedRounds;
    int runNumber = 1;
    int normalKills;
    int bossKills;
    int clearedRooms;
    int virtualScore;
    bool roomKillConfirmed;
    bool allowMultiRun;
    // 0.3.9: real in-game Procedural combat/boss tile + physical RiftCage hard air-walls + full-screen transition curtain.
    ULevelStreamingDynamic riftLevel;
    ULevelStreamingDynamic realTileLevel;
    ULevelStreamingDynamic cageLevel;
    RiftTransitionOverlay transitionCurtain;
    double transitionUntil = -1.0;
    double returnHoldUntil = -1.0;
    bool returnAnchorPending;
    int loadedRealTileRoom = -1;
    bool riftMapRequested;
    bool riftMapReady;
    bool realTileReady;
    bool heroInRiftMap;
    string activeMapSource = "overworld";
    bool hasReturnAnchor;
    FVector heroReturnLocation;
    FRotator heroReturnRotation;
    FVector roomSafeFloorLocation;
    double lastRescueAt = -10.0;
    int fallRescues;

    string startMode = "hero";
    string selectedPreset = "snapshot";
    string previousOpening = "";
    string currentOpening = "";
    int totemCount = 1;
    double totemGraceUntil = -1;
    int shards;
    int weaponImproveStacks;
    int powerBonusPct;
    bool rerollUsedThisRoom;
    int sealedBossCount;
    int sealedGroups;
    int sigils;
    int merchantUses;
    int exchangedItems;
    // 0.3.9: Two-door route selection + non-conflicting modifiers + 15-tile pool.
    string doorLeftBiome = "surface";
    string doorRightBiome = "edge";
    string doorLeftTile = "/Game/Spicewood/Maps/Procedural/meadow_anchor_002/MW_FIGHT_003";
    string doorRightTile = "/Game/Spicewood/Maps/Procedural/meadow_anchor_001/OS_MW_ANC_001";
    string doorLeftMod = "none";
    string doorRightMod = "none";
    bool doorRightRisk;
    int chosenDoor;
    string activeBiome = "surface";
    string activeMod = "none";
    bool belowOffered;
    bool siftOffered;
    // 0.3.9: 3-card reward offers (normal + boss mechanism cards), multi-wave risk rooms, RAM checkpoint stage.
    bool cardOfferOpen;
    bool cardClaimedThisRoom;
    bool cardIsBossOffer;
    string cardChoice0 = "";
    string cardChoice1 = "";
    string cardChoice2 = "";
    int cardsPickedTotal;
    int waveIndex = 1;
    int wavesInRoom = 1;
    int waveKillsTotal;
    string checkpointStage = "start";
    // 0.3.9: Real in-game combat stat application & isolated ModSave persistence (test character only).
    bool endlessMode;
    int sectorIndex = 1;
    int sectorHpScalePct = 100;
    int sectorDmgScalePct = 100;
    bool heroBuffApplied;
    float savedBaseMeleeMul = 1f;
    float currentAppliedMul = 1f;
    int bestRoomEver;
    int totalBossKillsEver;
    int totalNormalKillsEver;
    float sessionInitialHp = -1f;
    float quarantineRefHp = -1f;
    string lastAudit = "NA";
    int detectGood;
    bool autoEnabled = true;
    bool manualStopRequested;
    ABaseCharacter subject;

    protected override void ReceiveBeginPlay()
    {
        stopped = false;
        sessionKey = NewKey();
        roundNo = 0;
        completedRounds = 0;
        runNumber = 1;
        normalKills = 0;
        bossKills = 0;
        clearedRooms = 0;
        virtualScore = 0;
        roomKillConfirmed = false;
        allowMultiRun = false;
        heroBuffApplied = false;
        savedBaseMeleeMul = 1f;
        currentAppliedMul = 1f;
        sessionInitialHp = -1f;
        LoadRiftProfile();
        autoEnabled = true;
        manualStopRequested = false;
        detectSince = -1;
        detectNextPoll = 0;
        detectGood = 0;
        ticket = null;
        enemy = null;
        tracked = null;
        ResetStats();
        ResetRoundFields();
        state = Detecting;
        stateText = "SCANNING - local in-game world with valid hero";
        EnsureDeathListener();
        UpdateHud();
    }

    string NewKey()
    {
        return UKismetGuidLibrary.Conv_GuidToString(UKismetGuidLibrary.NewGuid());
    }

    void LoadRiftProfile()
    {
        RiftProfileSave profile;
        if (ModSave.Load("RiftProfile", out profile))
        {
            sigils = profile.Sigils;
            exchangedItems = profile.ExchangedItems;
            bestRoomEver = profile.BestRoom;
            totalBossKillsEver = profile.TotalBossKills;
            totalNormalKillsEver = profile.TotalNormalKills;
            if (!string.IsNullOrEmpty(profile.LastOpening)) previousOpening = profile.LastOpening;
        }
    }

    void SaveRiftProfile()
    {
        var profile = new RiftProfileSave
        {
            Sigils = sigils,
            TotalBossKills = totalBossKillsEver,
            TotalNormalKills = totalNormalKillsEver,
            BestRoom = bestRoomEver,
            ExchangedItems = exchangedItems,
            LastOpening = currentOpening != "" ? currentOpening : previousOpening,
        };
        ModSave.Save("RiftProfile", profile);
    }

    float ComputePresetBaseMultiplier()
    {
        if (selectedPreset == "vanguard") return 3.5f;
        if (selectedPreset == "ranger") return 2.5f;
        if (selectedPreset == "storm") return 3.0f;
        if (selectedPreset == "keeper") return 3.0f;
        if (selectedPreset == "none") return 1.0f;
        return 2.5f; // hero expedition baseline calibration
    }

    void ApplyRiftCombatBuffs()
    {
        if (!heroInRiftMap) return;
        var hero = World.Player(this) as ABaseCharacter;
        if (hero == null || !UKismetSystemLibrary.IsValid(hero)) return;
        var asc = hero.AbilitySystemComponent;
        if (asc == null || !UKismetSystemLibrary.IsValid(asc)) return;
        FGameplayAttribute meleeAttr;
        if (USWCoreGASUtil.TryGetAttributeSlow(asc, "MeleeDamageMultiplier", out meleeAttr))
        {
            bool found = false;
            float cur = asc.GetGameplayAttributeValue(meleeAttr, out found);
            if (!heroBuffApplied && found && cur > 0f)
            {
                savedBaseMeleeMul = cur;
                heroBuffApplied = true;
            }
            float targetMul = savedBaseMeleeMul * (ComputePresetBaseMultiplier() + (powerBonusPct / 100f));
            currentAppliedMul = targetMul;
            USWCoreGASUtil.SetNumericAttributeBase(asc, meleeAttr, targetMul);
        }
        FGameplayAttribute rangedAttr;
        if (USWCoreGASUtil.TryGetAttributeSlow(asc, "RangedDamageMultiplier", out rangedAttr))
        {
            float rangedBase = selectedPreset == "ranger" ? 3.5f : ComputePresetBaseMultiplier();
            USWCoreGASUtil.SetNumericAttributeBase(asc, rangedAttr, rangedBase + (powerBonusPct / 100f));
        }
    }

    void RestoreHeroBaseAttributes()
    {
        if (!heroBuffApplied) return;
        var hero = World.Player(this) as ABaseCharacter;
        if (hero != null && UKismetSystemLibrary.IsValid(hero))
        {
            var asc = hero.AbilitySystemComponent;
            if (asc != null && UKismetSystemLibrary.IsValid(asc))
            {
                FGameplayAttribute meleeAttr;
                if (USWCoreGASUtil.TryGetAttributeSlow(asc, "MeleeDamageMultiplier", out meleeAttr))
                    USWCoreGASUtil.SetNumericAttributeBase(asc, meleeAttr, savedBaseMeleeMul);
                FGameplayAttribute rangedAttr;
                if (USWCoreGASUtil.TryGetAttributeSlow(asc, "RangedDamageMultiplier", out rangedAttr))
                    USWCoreGASUtil.SetNumericAttributeBase(asc, rangedAttr, 1f);
            }
        }
        heroBuffApplied = false;
        currentAppliedMul = 1f;
    }

    void HealHeroPct(float pct, bool setAbsoluteHalf = false)
    {
        var hero = World.Player(this) as ABaseCharacter;
        if (hero == null || !UKismetSystemLibrary.IsValid(hero)) return;
        var asc = hero.AbilitySystemComponent;
        if (asc == null || !UKismetSystemLibrary.IsValid(asc)) return;
        FGameplayAttribute hpAttr;
        if (!USWCoreGASUtil.TryGetAttributeSlow(asc, "Health", out hpAttr)) return;
        bool found = false;
        float cur = asc.GetGameplayAttributeValue(hpAttr, out found);
        if (!found) return;
        float maxHp = sessionInitialHp > 0f ? sessionInitialHp : (cur > 0f ? cur : 100f);
        float nextHp = setAbsoluteHalf ? (maxHp * 0.5f) : (cur + maxHp * pct);
        if (nextHp > maxHp) nextHp = maxHp;
        if (nextHp > cur)
        {
            USWCoreGASUtil.SetNumericAttributeBase(asc, hpAttr, nextHp);
            lastHeroHealth = nextHp;
        }
    }

    void EnsureDeathListener()
    {
        if (deathListener != null || stopped) return;
        deathListener = GameEvents.Listen(this, GameChannels.UIPlayerDied, null, false);
        if (deathListener != null) deathListener.OnMessageReceived += OnPlayerDied;
    }

    void OnPlayerDied(UAsyncAction_ListenForGameplayMessage message, FGameplayTag channel)
    {
        if (stopped) return;
        if (state == Detecting) return;
        if (state == PreflightState) { FailRound("pre-death"); return; }
        if (state == SpawnRequest) { pendingStop = "pending-death"; return; }
        if (state == Observing)
        {
            double now = World.RealTime(this);
            if (totemGraceUntil > now) return;
            if (heroInRiftMap && totemCount > 0)
            {
                totemCount = 0;
                totemGraceUntil = now + 3.0;
                HealHeroPct(0.5f, true);
                Say("图腾保命触发！已为你回复 50% 生命并开启 3 秒保护！", 8f);
                WriteLedgerMarker();
                UpdateHud();
                return;
            }
            resultText = "hero-death";
            // Death message is independent of sampled health.
            Say("REAL HERO DEATH MESSAGE after candidate spawn; stopping and cleaning target", 10f);
            UpdateHud();
            FinishObservation("hero-death");
            return;
        }
        if (state == Auditing || state == Quarantine)
        {
            FinishSession("hero-death-after-cleanup", false);
        }
    }

    void StopDeathListener()
    {
        if (deathListener == null) return;
        deathListener.OnMessageReceived -= OnPlayerDied;
        GameEvents.Stop(deathListener);
        deathListener = null;
    }

    void Say(string message, float seconds)
    {
        GameUI.Toast(this, "RiftBossProbe: " + message, seconds);
    }

    string EnvironmentShort()
    {
        string issue = GateIssue();
        if (issue == "") return "OK";
        if (issue == "not-ingame") return "WAIT-CUTSCENE";
        return issue;
    }

    void UpdateHud()
    {
        if (stopped) return;
        if (hud == null) hud = RiftBossProbeHud.Open(this);
        if (hud == null) return;
        if ((state == Completed || state == Halted) && saved != "")
        {
            hud.SetStatus(saved);
            return;
        }
        ApplyHudBiomeAccent();
        string s = "ENDLESS RIFT 0.3.9  RUN#" + Num(runNumber) + " [SEC " + Num(sectorIndex) + (endlessMode ? "/ENDLESS" : "/STD") + "]  " + RoomName(roundNo) + " (" + activeBiome + "/" + activeMod + ")  R" + Num(roundNo) + "/" + Num(ActiveRoomLimit()) + " W" + Num(waveIndex) + "/" + Num(wavesInRoom) + "\n";
        s += "MAP: " + activeMapSource + " | SCALE: HP=" + Num(sectorHpScalePct) + "% DMG=" + Num(sectorDmgScalePct) + "% | DOORS: L[" + doorLeftBiome + "] R[" + doorRightBiome + (doorRightRisk ? "+RISK" : "") + "] (B=" + (belowOffered ? "Y" : "N") + "/S=" + (siftOffered ? "Y" : "N") + ") | STAGE=" + checkpointStage + "\n";
        s += "TOTEM=" + Num(totemCount) + "/1 SHARDS=" + Num(shards) + " SIGILS(SAVED)=" + Num(sigils) + " ATK=" + HpText(currentAppliedMul) + "x CARDS=" + Num(cardsPickedTotal) + (cardOfferOpen ? " [3-CARD: 1=" + cardChoice0 + " 2=" + cardChoice1 + " 3=" + cardChoice2 + "]" : " [MERCHANT: Bandage(1) Retune(2) Improve(3," + Num(weaponImproveStacks) + "/2) Exch(60)]") + "\n";
        s += "KILLS: N=" + Num(normalKills) + "/6  B=" + Num(bossKills) + "/2  CLEARED=" + Num(clearedRooms) + "  SCORE(RAM)=" + Num(virtualScore) + "\n";
        s += "GATE: " + EnvironmentShort() + "  AUDIT: " + lastAudit + "\n";
        s += "STATE: " + stateText + "\n";
        s += "CANDIDATE: " + (selectedLabel != "" ? selectedLabel : "-") + "\n";
        s += "ENEMY: " + enemyText + "   TARGETABLE: " + targetText + "   HOSTILE: " + hostileText + "\n";
        s += "B HP: " + HpText(lastEnemyHealth) + " " + bossRead + "\n";
        s += "H " + heroRead + "\n";
        s += "t=" + elapsed + " HERO HP: " + (lastHeroHealth >= 0f ? UKismetStringLibrary.Conv_DoubleToString(lastHeroHealth) : "?") + "  CLEANED: " + Num(issuedCount) + "\n";
        s += "RESULT: " + (resultText != "" ? resultText : "-");
        hud.SetStatus(s);
    }

    void HideHud()
    {
        if (hud == null) return;
        hud.Hide();
        hud = null;
    }

    float LegacyHealth(ABaseCharacter character)
    {
        if (character == null) return -1f;
        var asc = character.AbilitySystemComponent;
        if (asc == null) return -1f;
        return asc.GetGameplayAttributeCurrentValue(Unreal.ClassOf<USWAttributeSet>(), "Health");
    }

    string HpText(float value)
    {
        return value >= 0f ? UKismetStringLibrary.Conv_DoubleToString(value) : "?";
    }

    float ReadHp(ABaseCharacter unit, bool boss)
    {
        float hp = -1f;
        string lookup = "unit";
        string info = "no character";
        if (unit != null)
        {
            var asc = unit.AbilitySystemComponent;
            lookup = "asc";
            info = "no ASC";
            if (asc != null && UKismetSystemLibrary.IsValid(asc))
            {
                info = UKismetSystemLibrary.GetClassDisplayName(UGameplayStatics.GetObjectClass(asc));
                lookup = "attr";
                FGameplayAttribute attr;
                if (USWCoreGASUtil.TryGetAttributeSlow(asc, "Health", out attr))
                {
                    bool found = false;
                    float value = asc.GetGameplayAttributeValue(attr, out found);
                    info += found ? " try=Y found=Y" : " try=Y found=N";
                    lookup = found ? "invalid" : "missing";
                    if (found && value >= 0f) { hp = value; lookup = "ok"; }
                }
                else info += " try=N found=-";
                info += " old=" + UKismetStringLibrary.Conv_DoubleToString(LegacyHealth(unit));
            }
        }
        if (boss) bossLookup = lookup;
        else heroLookup = lookup;
        if (boss) bossRead = info;
        else heroRead = info;
        return hp;
    }

    void ResetStats()
    {
        frames = 0;
        bCount = 0;
        hCount = 0;
        bFirst = -1f;
        hFirst = -1f;
        bLast = -1f;
        hLast = -1f;
        bLow = -1f;
        hLow = -1f;
        targetEver = "?";
        hostileEver = "?";
        firstDrop = "-";
    }

    void ResetRoundFields()
    {
        pendingStop = "";
        durationMs = 0;
        checks = 0;
        baseline = -1f;
        auditPending = false;
        tracked = null;
        issuedCount = 0;
        endReason = "none";
        heroLookup = "NA";
        bossLookup = "NA";
        quarantineRefHp = -1f;
        postCount = 0;
        postLast = -1f;
        postMin = -1f;
        postPeak = -1f;
        dropFrom = -1f;
        dropTo = -1f;
        dropMs = -1;
        postGap = false;
        previousHeroHealth = -1f;
        lastHeroHealth = -1f;
        lastEnemyHealth = -1f;
        heroSampleSeen = false;
        sawHealthy = false;
        sawHeroDamage = false;
        bossRead = "-";
        heroRead = "-";
        elapsed = "-";
        enemyText = "-";
        targetText = "?";
        hostileText = "?";
        resultText = "";
        saved = "";
        manualStopRequested = false;
        diagKeys = -1; diagCtx = -1; diagInst = -1; diagHasInst = -1; diagTrig0 = -1;
        diagTrigMask = 0; diagValAny = 0; diagInjAny = 0; diagMontageAny = 0; diagTicks = 0;
        diagUntil = -1; diagDone = false;
        diagAnimAny = 0; diagYawSeen = false; diagYaw0 = 0; diagCtrlYaw0 = -999.0; diagCtrlSeen = false; diagYawMaxDelta = 0;
        diagPcValAny = 0; diagHeroEic = -1; diagPcEic = -1; diagHeroInput = -1; diagPcInput = -1;
        diagActType = -1; diagMappings = -1; diagCtxData = -1;
        sent = false; activationAttempted = false; lowerFrames = 0; beforeStrike = -1f; hitMin = -1f;
        actionResult = "not-sent"; meleeAbilityName = ""; meleeScore = -1;
        bossKillConfirmed = false; bossDeathSource = "none"; teardownIssued = false; bossZeroFrames = 0;
        roomKillConfirmed = false;
        rerollUsedThisRoom = false;
        cardOfferOpen = false; cardClaimedThisRoom = false; cardIsBossOffer = false;
        cardChoice0 = ""; cardChoice1 = ""; cardChoice2 = "";
        waveIndex = 1; wavesInRoom = 1;
        ownedSummons.Clear(); trackedSummons.Clear();
        summonOwnedCount = 0; summonCleanedCount = 0; unownedSkippedCount = 0; summonAuditAlive = 0;
    }

    string Seen(string oldValue, string current)
    {
        if (oldValue == "YES" || current == "YES") return "YES";
        if (oldValue == "NO" || current == "NO") return "NO";
        return "?";
    }

    void Record(float b, float h)
    {
        frames++;
        targetEver = Seen(targetEver, targetText);
        hostileEver = Seen(hostileEver, hostileText);
        if (b >= 0f)
        {
            if (bCount == 0) bFirst = b;
            if (bCount == 0 || b < bLow) bLow = b;
            bLast = b;
            bCount++;
        }
        if (h >= 0f)
        {
            if (hCount == 0) hFirst = h;
            if (hCount == 0 || h < hLow) hLow = h;
            hLast = h;
            hCount++;
        }
    }

    string Summary(string reason, int issued)
    {
        string line = "RIFT 0.3.9 AUTO R" + Num(roundNo) + "/" + Num(MaxRounds) + "   " + selectedTag + "   samples=" + Num(frames);
        line += "\nBOSS HP first / low / last   " + HpText(bFirst) + " / " + HpText(bLow) + " / " + HpText(bLast) + "   valid=" + Num(bCount);
        line += "\nHERO HP first / low / last   " + HpText(hFirst) + " / " + HpText(hLow) + " / " + HpText(hLast) + "   valid=" + Num(hCount);
        line += "\nEVER   TARGETABLE " + targetEver + "   HOSTILE " + hostileEver;
        line += "\nDROP " + firstDrop + "   END " + reason + "   AUDIT " + lastAudit;
        line += "\nB " + bossRead + "\nH " + heroRead;
        line += "\nCleanup issued=" + Num(issued) + "   adds unknown";
        return line;
    }

    string SessionSummary(string reason, bool complete)
    {
        string head = "RIFT 0.3.9 AUTO SESSION   R" + Num(roundNo) + "/" + Num(MaxRounds) + " confirmed=" + Num(completedRounds);
        head += "\nSESSION " + sessionKey;
        head += "\nRESULT " + (complete ? "COMPLETED" : "HALTED") + "   reason=" + reason + "   lastAudit=" + lastAudit;
        head += "\n" + Summary(endReason, issuedCount);
        return head;
    }

    void Sample(double age)
    {
        elapsed = UKismetStringLibrary.Conv_IntToString((int)age);
        stateText = "AUTO MELEE / ONE PULSE / 5s";
        var unit = enemy as ABaseCharacter;
        var hero = World.Player(this) as ABaseCharacter;
        if (!UKismetSystemLibrary.IsValid(hero)) hero = null;
        targetText = unit == null ? "?" : (unit.IsTargetable() ? "YES" : "NO");
        hostileText = unit == null || hero == null ? "?" : (unit.IsHostileTowards(hero) ? "YES" : "NO");
        float hp = ReadHp(unit, true);
        float heroHp = ReadHp(hero, false);
        Record(hp, heroHp);
        if (hp > 0f) sawHealthy = true;
        if (!teardownIssued && sawHealthy && bossLookup == "ok" && hp >= 0f && hp <= 0.01f)
        {
            bossZeroFrames++;
            bossKillConfirmed = true;
            bossDeathSource = "hp-zero";
        }
        if (lastEnemyHealth >= 0f && hp >= 0f && hp != lastEnemyHealth)
            Say("Boss HP " + HpText(lastEnemyHealth) + " -> " + HpText(hp), 5f);
        CollectOwnedSummons();
        if (heroSampleSeen && heroHp >= 0f && heroHp < previousHeroHealth - 0.05f && !sawHeroDamage)
        {
            sawHeroDamage = true;
            resultText = "Hero HP " + HpText(previousHeroHealth) + " -> " + HpText(heroHp);
            firstDrop = resultText;
            Say(resultText, 6f);
        }
        // Real in-game Totem low-HP trigger (<= 15% HP) inside Rift
        if (heroInRiftMap && totemCount > 0 && sessionInitialHp > 0f && heroHp > 0f && heroHp <= sessionInitialHp * 0.15f && World.RealTime(this) > totemGraceUntil)
        {
            totemCount = 0;
            totemGraceUntil = World.RealTime(this) + 3.0;
            HealHeroPct(0.5f, true);
            Say("图腾保命触发！生命已回复至 50% 并开启 3 秒保护！", 7f);
            WriteLedgerMarker();
        }
        lastEnemyHealth = hp;
        lastHeroHealth = heroHp;
        previousHeroHealth = heroHp;
        heroSampleSeen = heroHp >= 0f;
        UpdateHud();
    }

    bool IsActive()
    {
        return state == Detecting || state == PreflightState || state == SpawnRequest || state == Observing || state == Auditing || state == Quarantine;
    }

    int DestroyTracked(AActor actor)
    {
        int issued = 0;
        if (actor != null && actor != this && actor != World.Player(this) && UKismetSystemLibrary.IsValid(actor))
        {
            USWGameplayUtil.DeprecatedActorTeardown(actor);
            if (UKismetSystemLibrary.IsValid(actor)) actor.K2_DestroyActor();
            issued++;
        }
        return issued;
    }

    // 0.3.9: Strict provenance-based summon/hazard ownership tracking.
    // Never destroys any actor whose Owner/Instigator chain cannot be proven to originate from our spawned target.
    List<AActor> ownedSummons = new List<AActor>();
    List<AActor> trackedSummons = new List<AActor>();
    int summonOwnedCount;
    int summonCleanedCount;
    int unownedSkippedCount;
    int summonAuditAlive;

    bool IsOwnedByTarget(AActor candidate, AActor root)
    {
        if (candidate == null || root == null) return false;
        if (candidate == this || candidate == root || candidate == World.Player(this) || candidate == World.PlayerController(this)) return false;
        if (!UKismetSystemLibrary.IsValid(candidate)) return false;
        var owner = candidate.GetOwner();
        var inst = candidate.GetInstigator();
        if (owner == root || inst == root) return true;
        if (owner != null && ownedSummons.Contains(owner)) return true;
        if (inst != null && ownedSummons.Contains(inst)) return true;
        return false;
    }

    void CollectOwnedSummons()
    {
        if (enemy == null || !UKismetSystemLibrary.IsValid(enemy)) return;
        List<AActor> allActors;
        UGameplayStatics.GetAllActorsOfClass(this, Unreal.ClassOf<AActor>(), out allActors);
        if (allActors == null) return;
        int skippedThisPass = 0;
        for (int pass = 0; pass < 2; pass++)
        {
            foreach (var actor in allActors)
            {
                if (actor == null || actor == this || actor == enemy || actor == World.Player(this) || actor == World.PlayerController(this)) continue;
                if (!UKismetSystemLibrary.IsValid(actor)) continue;
                if (ownedSummons.Contains(actor)) continue;
                if (IsOwnedByTarget(actor, enemy))
                {
                    ownedSummons.Add(actor);
                    summonOwnedCount = ownedSummons.Count;
                }
                else if (pass == 1)
                {
                    skippedThisPass++;
                }
            }
        }
        if (skippedThisPass > unownedSkippedCount) unownedSkippedCount = skippedThisPass;
    }

    int CleanupTrackedTarget()
    {
        teardownIssued = true;
        CollectOwnedSummons();
        trackedSummons.Clear();
        int summonCleaned = 0;
        foreach (var s in ownedSummons)
        {
            if (s != null)
            {
                trackedSummons.Add(s);
                summonCleaned += DestroyTracked(s);
            }
        }
        summonCleanedCount = summonCleaned;
        ownedSummons.Clear();
        if (ticket != null)
        {
            ticket.Unbind();
            ticket = null;
        }
        int issued = DestroyTracked(enemy);
        enemy = null;
        return issued;
    }

    int ActiveRoomLimit()
    {
        return endlessMode ? EndlessMaxRounds : MaxRounds;
    }

    int RoomSlotInSector(int room)
    {
        if (room <= 0) return 0;
        return ((room - 1) % RoomsPerSector) + 1;
    }

    void UpdateSectorScaling(int room)
    {
        if (room <= 0) { sectorIndex = 1; sectorHpScalePct = 100; sectorDmgScalePct = 100; return; }
        sectorIndex = ((room - 1) / RoomsPerSector) + 1;
        sectorHpScalePct = 100 + (sectorIndex - 1) * 10;
        int rawDmg = 100 + (sectorIndex - 1) * 4;
        sectorDmgScalePct = rawDmg > 150 ? 150 : rawDmg;
    }

    void ApplyHudBiomeAccent()
    {
        if (hud == null) return;
        if (activeBiome == "boss") hud.SetAccent(0.97f, 0.32f, 0.29f);
        else if (activeBiome == "sift") hud.SetAccent(0.66f, 0.33f, 0.97f);
        else if (activeBiome == "below") hud.SetAccent(0.22f, 0.74f, 0.97f);
        else if (activeBiome == "edge") hud.SetAccent(0.82f, 0.60f, 0.13f);
        else hud.SetAccent(0.25f, 0.73f, 0.31f);
    }

    bool IsBossRoom(int room)
    {
        int slot = RoomSlotInSector(room);
        return slot == 4 || slot == 8;
    }

    string RoomKind(int room)
    {
        return IsBossRoom(room) ? "boss" : "normal";
    }

    string RoomName(int room)
    {
        int slot = RoomSlotInSector(room);
        if (slot == 1) return previousOpening == "R1-MeadowFight" ? "R1-MeadowAnchor" : "R1-MeadowFight";
        if (slot == 2) return previousOpening == "R1-MeadowFight" ? "R2-MeadowFight" : "R2-MeadowAnchor";
        if (slot == 3) return "R3-RavinesEdge";
        if (slot == 4) return "R4-MeadowBoss";
        if (slot == 5) return "R5-SpiderCave";
        if (slot == 6) return "R6-IceCave";
        if (slot == 7) return "R7-DeepDark";
        if (slot == 8) return "R8-LushBoss";
        return "R0-Hall";
    }

    void PrepareDoorsForRoom(int room)
    {
        int slot = RoomSlotInSector(room);
        UpdateSectorScaling(room);
        doorRightRisk = false;
        if (slot == 1)
        {
            doorLeftBiome = "surface"; doorRightBiome = "surface";
            doorLeftMod = "none"; doorRightMod = "none";
            if (previousOpening == "R1-MeadowFight")
            {
                doorLeftTile = "/Game/Spicewood/Maps/Procedural/meadow_anchor_001/OS_MW_ANC_001";
                doorRightTile = "/Game/Spicewood/Maps/Procedural/meadow_anchor_002/MW_FIGHT_003";
            }
            else
            {
                doorLeftTile = "/Game/Spicewood/Maps/Procedural/meadow_anchor_002/MW_FIGHT_003";
                doorRightTile = "/Game/Spicewood/Maps/Procedural/meadow_anchor_001/OS_MW_ANC_001";
            }
        }
        else if (slot == 2)
        {
            doorLeftBiome = "surface"; doorRightBiome = "edge";
            doorLeftTile = "/Game/Spicewood/Maps/Procedural/meadow_anchor_001/OS_MW_ANC_002";
            doorRightTile = "/Game/Spicewood/Maps/Procedural/ravines_anchor_001/OS_RA_ANC_005";
            doorLeftMod = "none"; doorRightMod = "shields"; doorRightRisk = true;
        }
        else if (slot == 3)
        {
            // Guarantee below (underground) offered by Room 3
            doorLeftBiome = "edge"; doorRightBiome = "below"; belowOffered = true;
            doorLeftTile = "/Game/Spicewood/Maps/Procedural/ravines_anchor_001/OS_RA_ANC_006";
            doorRightTile = "/Game/Spicewood/Maps/Procedural/foresta1_spidercaves/SpiderCaveV2";
            doorLeftMod = "mist"; doorRightMod = "shields"; doorRightRisk = true;
        }
        else if (slot == 4)
        {
            doorLeftBiome = "boss"; doorRightBiome = "boss";
            doorLeftTile = "/Game/Spicewood/Maps/Procedural/meadow_anchor_boss/Meadow_Anchor_Boss";
            doorRightTile = "/Game/Spicewood/Maps/Procedural/ravines_anchor_boss/BOSS_ANC_RA";
            doorLeftMod = "shields"; doorRightMod = "reinforcements";
        }
        else if (slot == 5)
        {
            doorLeftBiome = "below"; doorRightBiome = "edge"; belowOffered = true;
            doorLeftTile = "/Game/Spicewood/Maps/Procedural/foresta1_spidercaves/SpiderCaveV3";
            doorRightTile = "/Game/Spicewood/Maps/Procedural/deserta1_icecaves/IceCaveV1";
            doorLeftMod = "volatile"; doorRightMod = "shields"; doorRightRisk = true;
        }
        else if (slot == 6)
        {
            // Sift unlocked ONLY after first boss clear, paired with a different biome
            doorLeftBiome = bossKills > 0 ? "sift" : "below";
            if (bossKills > 0) siftOffered = true;
            doorRightBiome = "edge";
            doorLeftTile = "/Game/Spicewood/Maps/Procedural/deepdarka1/DDA1_ANC_003";
            doorRightTile = "/Game/Spicewood/Maps/Procedural/deserta1_icecaves/IceCaveV2";
            doorLeftMod = "mist"; doorRightMod = "reinforcements"; doorRightRisk = true;
        }
        else if (slot == 7)
        {
            doorLeftBiome = "below";
            doorRightBiome = bossKills > 0 ? "sift" : "surface";
            if (bossKills > 0) siftOffered = true;
            doorLeftTile = "/Game/Spicewood/Maps/Procedural/deep_dark_anchor_001/DD_ANC_003";
            doorRightTile = "/Game/Spicewood/Maps/Procedural/DeepDarkA2/DDA2_ANC_002";
            doorLeftMod = "shields"; doorRightMod = "volatile"; doorRightRisk = true;
        }
        else
        {
            doorLeftBiome = "boss"; doorRightBiome = "boss";
            doorLeftTile = "/Game/Spicewood/Maps/Procedural/lush_anchor_boss/Lush_Anchor_Boss";
            doorRightTile = "/Game/Spicewood/Maps/Procedural/meadow_anchor_boss/Meadow_Anchor_Boss";
            doorLeftMod = "reinforcements"; doorRightMod = "shields";
        }
        // Enforce v1.1 modifier conflict rule: mist & volatile never paired on the same room
        activeBiome = chosenDoor == 1 ? doorRightBiome : doorLeftBiome;
        activeMod = chosenDoor == 1 ? doorRightMod : doorLeftMod;
    }

    string RealTilePath(int room)
    {
        PrepareDoorsForRoom(room);
        return chosenDoor == 1 ? doorRightTile : doorLeftTile;
    }

    float RoomEntryX(int room)
    {
        int slot = RoomSlotInSector(room);
        if (slot == 1) return -1480f;
        if (slot == 2) return 2920f;
        if (slot == 3) return 7320f;
        if (slot == 4) return 11720f;
        if (slot == 5) return 17120f;
        if (slot == 6) return 21520f;
        if (slot == 7) return 25920f;
        if (slot == 8) return 30320f;
        return -1480f;
    }

    void EnsureRiftMapLoaded(ABaseCharacter hero)
    {
        if (hero != null && !hasReturnAnchor && !heroInRiftMap)
        {
            heroReturnLocation = hero.K2_GetActorLocation();
            heroReturnRotation = hero.K2_GetActorRotation();
            hasReturnAnchor = true;
        }
        if (roundNo == 1 && currentOpening == "") currentOpening = RoomName(1);
        // 1. Stream the real in-game Procedural combat/boss tile for the current room.
        if (loadedRealTileRoom != roundNo)
        {
            if (realTileLevel != null && UKismetSystemLibrary.IsValid(realTileLevel))
                realTileLevel.SetIsRequestingUnloadAndRemoval(true);
            realTileLevel = null;
            realTileReady = false;
            loadedRealTileRoom = roundNo;
            bool realOk = false;
            realTileLevel = ULevelStreamingDynamic.LoadLevelInstance(
                this,
                RealTilePath(roundNo),
                new FVector { X = 0f, Y = 0f, Z = RiftMapZ },
                new FRotator { Pitch = 0, Yaw = 0, Roll = 0 },
                out realOk,
                "EndlessRiftRealR" + Num(roundNo) + "_" + Num(runNumber),
                null,
                false
            );
            if (realOk && realTileLevel != null)
            {
                realTileLevel.SetShouldBeLoaded(true);
                realTileLevel.SetShouldBeVisible(true);
            }
        }
        if (realTileLevel != null && UKismetSystemLibrary.IsValid(realTileLevel) && (realTileLevel.IsLevelLoaded() || realTileLevel.IsLevelVisible()))
            realTileReady = true;

        // 2. Also prepare cooked RiftCircuit8 whitebox as automatic safe fallback.
        if (!riftMapRequested)
        {
            riftMapRequested = true;
            bool ok = false;
            riftLevel = ULevelStreamingDynamic.LoadLevelInstance(
                this,
                "/Game/Mods/RiftLab/Maps/RiftCircuit8",
                new FVector { X = 0f, Y = 0f, Z = RiftMapZ - 10000f },
                new FRotator { Pitch = 0, Yaw = 0, Roll = 0 },
                out ok,
                "EndlessRiftCircuit8",
                null,
                false
            );
            if (ok && riftLevel != null)
            {
                riftLevel.SetShouldBeLoaded(true);
                riftLevel.SetShouldBeVisible(true);
            }
        }
        if (riftLevel != null && UKismetSystemLibrary.IsValid(riftLevel) && (riftLevel.IsLevelLoaded() || riftLevel.IsLevelVisible()))
            riftMapReady = true;
    }

    void ShowTransitionCurtain(string msg, double seconds)
    {
        double now = World.RealTime(this);
        if (transitionCurtain == null) transitionCurtain = RiftTransitionOverlay.Open(this, msg);
        else transitionCurtain.SetMessage(msg);
        double target = now + seconds;
        if (target > transitionUntil) transitionUntil = target;
    }

    void HideTransitionCurtain()
    {
        if (transitionCurtain != null)
        {
            transitionCurtain.Hide();
            transitionCurtain = null;
        }
        transitionUntil = -1.0;
    }

    void TickTransitionAndReturn(double now)
    {
        if (returnAnchorPending)
        {
            var hero = World.Player(this) as ABaseCharacter;
            if (hero != null && UKismetSystemLibrary.IsValid(hero))
            {
                FHitResult retHit;
                var safeRet = new FVector { X = heroReturnLocation.X, Y = heroReturnLocation.Y, Z = heroReturnLocation.Z + 120f };
                hero.K2_SetActorLocationAndRotation(safeRet, heroReturnRotation, false, out retHit, true);
            }
            if (now >= returnHoldUntil)
            {
                if (hero != null && UKismetSystemLibrary.IsValid(hero))
                {
                    FHitResult finalHit;
                    hero.K2_SetActorLocationAndRotation(heroReturnLocation, heroReturnRotation, false, out finalHit, true);
                }
                returnAnchorPending = false;
                returnHoldUntil = -1.0;
                hasReturnAnchor = false;
                HideTransitionCurtain();
            }
            return;
        }
        if (transitionCurtain != null && transitionUntil > 0 && now >= transitionUntil)
        {
            HideTransitionCurtain();
        }
    }

    bool TraceFloorAt(float x, float y, float baseZ, out FVector hitLoc)
    {
        hitLoc = new FVector();
        var start = new FVector { X = x, Y = y, Z = baseZ + 4000f };
        var end = new FVector { X = x, Y = y, Z = baseZ - 4000f };
        FHitResult hit;
        bool ok = UKismetSystemLibrary.LineTraceSingle(
            this, start, end, ETraceTypeQuery.TraceTypeQuery1, false, new List<AActor>(),
            EDrawDebugTrace.None, out hit, true,
            new FLinearColor { R = 0f, G = 1f, B = 0f, A = 1f },
            new FLinearColor { R = 1f, G = 0f, B = 0f, A = 1f },
            0f
        );
        if (ok && hit.bBlockingHit)
        {
            hitLoc = new FVector { X = (float)hit.Location.X, Y = (float)hit.Location.Y, Z = (float)hit.Location.Z };
            return true;
        }
        return false;
    }

    bool FindSafeFloorInTile(float baseX, float baseY, float baseZ, out FVector landing)
    {
        landing = new FVector { X = baseX, Y = baseY, Z = baseZ + 160f };
        float[] offsets = { 0f, 1000f, -1000f, 2000f, -2000f };
        for (int ix = 0; ix < 5; ix++)
        {
            for (int iy = 0; iy < 5; iy++)
            {
                FVector center;
                if (!TraceFloorAt(baseX + offsets[ix], baseY + offsets[iy], baseZ, out center)) continue;
                // Require at least 2 adjacent flat floor hits within 140cm Z to avoid tiny ledges/roofs
                int flatNeighbors = 0;
                float[] nx = { 220f, -220f, 0f, 0f };
                float[] ny = { 0f, 0f, 220f, -220f };
                for (int k = 0; k < 4; k++)
                {
                    FVector nb;
                    if (TraceFloorAt((float)center.X + nx[k], (float)center.Y + ny[k], baseZ, out nb))
                    {
                        double dz = nb.Z - center.Z;
                        if (dz < 0.0) dz = -dz;
                        if (dz <= 140.0) flatNeighbors++;
                    }
                }
                if (flatNeighbors >= 2)
                {
                    landing = new FVector { X = (float)center.X, Y = (float)center.Y, Z = (float)center.Z + 160f };
                    return true;
                }
            }
        }
        return false;
    }

    void SpawnPhysicalHardCage(FVector floorCenter)
    {
        if (cageLevel != null && UKismetSystemLibrary.IsValid(cageLevel))
            cageLevel.SetIsRequestingUnloadAndRemoval(true);
        cageLevel = null;
        bool cageOk = false;
        var cageOrigin = new FVector { X = floorCenter.X, Y = floorCenter.Y, Z = floorCenter.Z - 160f };
        cageLevel = ULevelStreamingDynamic.LoadLevelInstance(
            this,
            "/Game/Mods/RiftLab/Maps/RiftCage",
            cageOrigin,
            new FRotator { Pitch = 0, Yaw = 0, Roll = 0 },
            out cageOk,
            "EndlessRiftHardCageR" + Num(roundNo) + "_" + Num(runNumber),
            null,
            false
        );
        if (cageOk && cageLevel != null)
        {
            cageLevel.SetShouldBeLoaded(true);
            cageLevel.SetShouldBeVisible(true);
        }
    }

    void TeleportHeroToRoom(ABaseCharacter hero, int room)
    {
        bool tpOk = false;
        activeMapSource = "overworld";
        if (hero != null && UKismetSystemLibrary.IsValid(hero))
        {
            FVector realFloor;
            FHitResult tpHit;
            var faceRot = new FRotator { Pitch = 0, Yaw = 0, Roll = 0 };
            if (realTileReady && FindSafeFloorInTile(0f, 0f, RiftMapZ, out realFloor))
            {
                ShowTransitionCurtain("《无尽裂隙》裂隙传送门开启中…\n正在进入 " + RoomName(room) + "（实体硬空气墙保护已启用）", 1.8);
                SpawnPhysicalHardCage(realFloor);
                tpOk = hero.K2_SetActorLocationAndRotation(realFloor, faceRot, false, out tpHit, true);
                if (tpOk) { heroInRiftMap = true; activeMapSource = "real"; roomSafeFloorLocation = realFloor; ApplyRiftCombatBuffs(); }
            }
            else if (riftMapReady)
            {
                ShowTransitionCurtain("《无尽裂隙》裂隙传送门开启中…\n正在进入 " + RoomName(room) + "（封闭战斗空间）", 1.8);
                var dest = new FVector { X = RoomEntryX(room), Y = 0f, Z = (RiftMapZ - 10000f) + 160f };
                tpOk = hero.K2_SetActorLocationAndRotation(dest, faceRot, false, out tpHit, true);
                if (tpOk) { heroInRiftMap = true; activeMapSource = "whitebox"; roomSafeFloorLocation = dest; ApplyRiftCombatBuffs(); }
            }
        }
        bool anyLoaded = realTileReady || riftMapReady;
        WriteFile("RGW039_" + sessionKey + "_" + Num(runNumber) + "_r" + Num(room) + "_" + activeMapSource + "_" + (anyLoaded ? "1" : "0") + "_" + (tpOk ? "1" : "0") + ".png");
        WriteFile("RGDR039_" + sessionKey + "_" + Num(runNumber) + "_r" + Num(room) + "_L" + doorLeftBiome + "-" + doorLeftMod + "_R" + doorRightBiome + "-" + doorRightMod + "_c" + Num(chosenDoor) + ".png");
        WriteFile("RGE039_" + sessionKey + "_" + Num(runNumber) + "_sec" + Num(sectorIndex) + "_r" + Num(room) + "_hp" + Num(sectorHpScalePct) + "_dmg" + Num(sectorDmgScalePct) + "_e" + (endlessMode ? "1" : "0") + ".png");
    }

    void WriteLedgerMarker()
    {
        if (sessionKey == "") return;
        WriteFile("RGLD039_" + sessionKey + "_" + Num(runNumber) + "_m" + startMode + "_p" + selectedPreset + "_t" + Num(totemCount) + "_sh" + Num(shards) + "_sg" + Num(sigils) + "_bg" + Num(sealedGroups) + ".png");
    }

    void OpenCardOffer(bool bossOffer)
    {
        cardOfferOpen = true;
        cardClaimedThisRoom = false;
        cardIsBossOffer = bossOffer;
        checkpointStage = "reward";
        if (bossOffer)
        {
            cardChoice0 = "SplitArrow35";
            cardChoice1 = "MoveRootStrike";
            cardChoice2 = "BossAttack10";
        }
        else
        {
            cardChoice0 = "GearSwap";
            cardChoice1 = "SynergyPulse";
            cardChoice2 = "AttackBoost5";
        }
    }

    void ClaimCard(int pick)
    {
        if (!cardOfferOpen || cardClaimedThisRoom) { Say("No open card offer or already claimed", 4f); return; }
        cardClaimedThisRoom = true;
        cardOfferOpen = false;
        string cardId = "skip";
        if (pick == 1) { cardId = cardChoice0; cardsPickedTotal++; powerBonusPct += (cardIsBossOffer ? 10 : 5); ApplyRiftCombatBuffs(); }
        else if (pick == 2) { cardId = cardChoice1; cardsPickedTotal++; powerBonusPct += (cardIsBossOffer ? 10 : 5); ApplyRiftCombatBuffs(); }
        else if (pick == 3) { cardId = cardChoice2; cardsPickedTotal++; powerBonusPct += (cardIsBossOffer ? 10 : 5); ApplyRiftCombatBuffs(); }
        WriteFile("RGC039_" + sessionKey + "_" + Num(runNumber) + "_r" + Num(roundNo) + "_" + (cardIsBossOffer ? "boss" : "normal") + "_p" + Num(pick) + "_" + cardId + "_rr" + (rerollUsedThisRoom ? "1" : "0") + ".png");
        WriteLedgerMarker();
        Say(pick == 0 ? "Skipped 3-card offer" : ("Picked card #" + Num(pick) + ": " + cardId), 5f);
        UpdateHud();
    }

    void SealBossPayout()
    {
        sealedBossCount++;
        sealedGroups = (sealedBossCount + 2) / 3;
        int cyclePos = sealedBossCount % 3;
        if (cyclePos == 1) sigils += 5;
        else if (cyclePos == 2) sigils += 10;
        else sigils += 15;
        SaveRiftProfile();
    }

    void TickFallGuard(double now)
    {
        if (!heroInRiftMap) return;
        var hero = World.Player(this) as ABaseCharacter;
        if (hero == null || !UKismetSystemLibrary.IsValid(hero)) return;
        var pos = hero.K2_GetActorLocation();
        // RiftCage provides physical BlockAll hard walls (1600x1600) + safety sub-floor;
        // TickFallGuard stays only as an emergency anti-void backstop if Z ever drops >320cm below floor!
        if (pos.Z < roomSafeFloorLocation.Z - 320f)
        {
            FHitResult rescueHit;
            hero.K2_SetActorLocationAndRotation(roomSafeFloorLocation, hero.K2_GetActorRotation(), false, out rescueHit, true);
            fallRescues++;
            if (now - lastRescueAt >= 1.5)
            {
                lastRescueAt = now;
                Say("裂隙安全托底：已拉回安全战斗地面", 4f);
            }
        }
    }

    void UnloadRiftMapAndReturn()
    {
        RestoreHeroBaseAttributes();
        SaveRiftProfile();
        if (heroInRiftMap && hasReturnAnchor)
        {
            var hero = World.Player(this) as ABaseCharacter;
            if (hero != null && UKismetSystemLibrary.IsValid(hero))
            {
                ShowTransitionCurtain("《无尽裂隙》正在通过传送门返回主世界…\n正在恢复主世界地面，请稍候…", 1.8);
                FHitResult retHit;
                var safeRet = new FVector { X = heroReturnLocation.X, Y = heroReturnLocation.Y, Z = heroReturnLocation.Z + 120f };
                hero.K2_SetActorLocationAndRotation(safeRet, heroReturnRotation, false, out retHit, true);
                returnAnchorPending = true;
                returnHoldUntil = World.RealTime(this) + 1.8;
            }
        }
        heroInRiftMap = false;
        activeMapSource = "overworld";
        if (cageLevel != null && UKismetSystemLibrary.IsValid(cageLevel))
            cageLevel.SetIsRequestingUnloadAndRemoval(true);
        cageLevel = null;
        if (realTileLevel != null && UKismetSystemLibrary.IsValid(realTileLevel))
            realTileLevel.SetIsRequestingUnloadAndRemoval(true);
        realTileLevel = null;
        loadedRealTileRoom = -1;
        realTileReady = false;
        if (riftLevel != null && UKismetSystemLibrary.IsValid(riftLevel))
            riftLevel.SetIsRequestingUnloadAndRemoval(true);
        riftLevel = null;
        riftMapRequested = false;
        riftMapReady = false;
        if (!returnAnchorPending) hasReturnAnchor = false;
    }

    void FinishObservation(string result)
    {
        if (state == Completed || state == Halted || state == Auditing || state == Quarantine) return;
        if (state == Observing) durationMs = (int)((World.RealTime(this) - spawnedAt) * 1000.0);
        if (sent && actionResult == "activated" && lowerFrames == 0 && !bossKillConfirmed)
            actionResult = "activated-no-hit";
        roomKillConfirmed = (!teardownIssued && bossKillConfirmed);
        if (roomKillConfirmed)
        {
            clearedRooms++;
            waveKillsTotal++;
            if (roundNo > bestRoomEver) bestRoomEver = roundNo;
            powerBonusPct += 5;
            ApplyRiftCombatBuffs();
            checkpointStage = "clear";
            if (IsBossRoom(roundNo))
            {
                bossKills++;
                totalBossKillsEver++;
                virtualScore += 500;
                shards += 2;
                SealBossPayout();
                OpenCardOffer(true);
            }
            else
            {
                normalKills++;
                totalNormalKillsEver++;
                virtualScore += 100;
                shards += (chosenDoor == 1 && doorRightRisk) ? 2 : 1;
                OpenCardOffer(false);
                SaveRiftProfile();
            }
            WriteLedgerMarker();
        }
        state = Auditing;
        stateText = "AUDITING - cleanup issued; target check at +1s";
        resultText = result;
        tracked = enemy;
        int cleaned = CleanupTrackedTarget();
        issuedCount = cleaned;
        endReason = result;
        auditPending = true;
        cleanupTime = World.RealTime(this);
        postPeak = lastHeroHealth;
        checkAt = cleanupTime + PollSeconds;
        auditAt = cleanupTime + AuditSeconds;
        lastAudit = "NA";
        ExportMarker("end");
        WriteFile("RGA039_" + sessionKey + "_" + actionResult + "_" + Metric(beforeStrike) + "_" + Metric(hitMin) + "_" + Num(lowerFrames) + ".png");
        WriteFile("RGD039_" + sessionKey + "_" + Num(roundNo) + "_" + (bossKillConfirmed ? "1" : "0") + "_" + bossDeathSource + "_" + Metric(bFirst) + "_" + Metric(bLast) + ".png");
        WriteFile("RGR039_" + sessionKey + "_" + Num(runNumber) + "_r" + Num(roundNo) + "_" + RoomKind(roundNo) + "_" + (roomKillConfirmed ? "1" : "0") + "_nk" + Num(normalKills) + "_bk" + Num(bossKills) + "_s" + Num(virtualScore) + ".png");
        WriteFile(DiagMarker());
        ReadEffects("end");
        saved = Summary(result, cleaned) + "\nExport " + exportStatus + "  pre HP " + HpText(baseline);
        Say("ended: " + result + "; tracked-target cleanup issued=" + Num(cleaned), 11f);
        UpdateHud();
    }

    void FailRound(string reason)
    {
        if (state == Completed || state == Halted || state == Auditing || state == Quarantine) return;
        endReason = reason;
        resultText = reason;
        autoEnabled = false;
        state = Halted;
        stateText = "HALTED - " + reason;
        ExportMarker("fail");
        saved = SessionSummary(reason, false);
        Say("HALTED: " + reason, 11f);
        UpdateHud();
    }

    void FinishSession(string reason, bool complete)
    {
        if (state == Completed || state == Halted) return;
        endReason = reason;
        resultText = reason;
        autoEnabled = false;
        state = complete ? Completed : Halted;
        stateText = complete ? "COMPLETED - automatic rounds finished" : "HALTED - " + reason;
        ExportMarker(complete ? "done" : "halt");
        if (reason == "post-audit-drop") ReadEffects("drop");
        checkpointStage = "end";
        UnloadRiftMapAndReturn();
        saved = SessionSummary(reason, complete);
        Say(complete ? "AUTO COMPLETED " + Num(completedRounds) + " rounds" : "AUTO HALTED: " + reason, 12f);
        UpdateHud();
    }

    void ArmRound(double now)
    {
        if (ticket != null || enemy != null || auditPending || lastAudit == "valid")
        {
            FinishSession("not-safe-to-arm", false);
            return;
        }
        roundNo++;
        if (roundNo > ActiveRoomLimit())
        {
            FinishSession("round-limit", true);
            return;
        }
        UpdateSectorScaling(roundNo);
        ResetStats();
        ResetRoundFields();
        selectedTag = "SW.Mob.Witch.Type3";
        selectedLabel = "Soul Witch / SW.Mob.Witch.Type3";
        subject = null;
        nextPoll = now;
        readyAt = now + 3.0;
        state = PreflightState;
        stateText = "AUTO PREFLIGHT - stable offline + valid hero HP";
        EnsureDeathListener();
        Say("AUTO round " + Num(roundNo) + "/" + Num(MaxRounds) + " armed", 8f);
        UpdateHud();
    }

    double readyAt;

    double cleanupTime;
    double checkAt;
    int postCount;
    int dropMs = -1;
    float postLast = -1f;
    float postMin = -1f;
    float postPeak = -1f;
    float dropFrom = -1f;
    float dropTo = -1f;
    bool postGap;

    void RecordPost(double now, float hp)
    {
        if (!(hp > 0f)) { postGap = true; return; }
        postCount++;
        postLast = hp;
        if (postMin < 0f || hp < postMin) postMin = hp;
        if (dropMs < 0 && hp < postPeak - 0.05f)
        {
            dropMs = (int)((now - cleanupTime) * 1000.0);
            dropFrom = postPeak;
            dropTo = hp;
        }
        if (hp > postPeak) postPeak = hp;
    }

    void SampleAuditGap(double now)
    {
        if (state != Auditing || !auditPending || now < checkAt || now >= auditAt) return;
        checkAt = now + PollSeconds;
        if (GateIssue() != "" || subject == null || World.Player(this) != subject)
        {
            postGap = true;
            return;
        }
        RecordPost(now, ReadHp(subject, false));
    }

    void TickAudit(double now)
    {
        if (!auditPending || now < auditAt) return;
        auditPending = false;
        string status = UKismetSystemLibrary.IsValid(tracked) ? "valid" : "invalid";
        int aliveSummons = 0;
        foreach (var s in trackedSummons)
        {
            if (s != null && UKismetSystemLibrary.IsValid(s)) aliveSummons++;
        }
        summonAuditAlive = aliveSummons;
        if (aliveSummons > 0) status = "valid";
        lastAudit = status;
        ExportMarker(status);
        WriteFile("RGS039_" + sessionKey + "_" + Num(roundNo) + "_o" + Num(summonOwnedCount) + "_c" + Num(summonCleanedCount) + "_u" + Num(unownedSkippedCount) + "_a" + Num(summonAuditAlive) + ".png");
        saved += "\nTarget at +1s: " + status + "  summonsAlive=" + Num(aliveSummons) + "  export=" + exportStatus;
        if (status == "valid")
        {
            int retried = DestroyTracked(tracked);
            foreach (var s in trackedSummons)
            {
                if (s != null && UKismetSystemLibrary.IsValid(s)) retried += DestroyTracked(s);
            }
            issuedCount += retried;
            tracked = null;
            trackedSummons.Clear();
            saved += "\nPost-audit cleanup retry issued=" + Num(retried);
            autoEnabled = false;
            if (state == Auditing) FinishSession("cleanup-still-valid", false);
            UpdateHud();
            return;
        }
        tracked = null;
        trackedSummons.Clear();
        if (state != Auditing)
        {
            UpdateHud();
            return;
        }
        if (issuedCount > 0 && autoEnabled)
        {
            completedRounds = roundNo;
            state = Quarantine;
            stateText = "QUARANTINE - post-cleanup hero check " + Num((int)QuarantineSeconds) + "s";
            quarantineDeadline = now + QuarantineSeconds;
            quarantineNextPoll = now;
            quarantineRefHp = lastHeroHealth;
            Say("target invalid; quarantine " + Num((int)QuarantineSeconds) + "s before next round", 8f);
        }
        else
        {
            autoEnabled = false;
            FinishSession(manualStopRequested ? "manual-stop" : (issuedCount > 0 ? "auto-disabled" : "cleanup-not-issued"), false);
            return;
        }
        UpdateHud();
    }

    void TickQuarantine(double now)
    {
        if (state != Quarantine) return;
        if (now < quarantineNextPoll) return;
        quarantineNextPoll = now + PollSeconds;
        if (!autoEnabled)
        {
            FinishSession("manual-stop", false);
            return;
        }
        string issue = GateIssue();
        if (issue != "" || World.Player(this) != subject)
        {
            FinishSession(issue != "" ? "post-audit-" + issue : "context-change", false);
            return;
        }
        var hero = World.Player(this) as ABaseCharacter;
        float hp = ReadHp(hero, false);
        RecordPost(now, hp);
        lastHeroHealth = hp;
        if (!(hp > 0f))
        {
            FinishSession("post-audit-hero-hp-invalid", false);
            return;
        }
        if (postGap) { FinishSession("audit-sample-gap", false); return; }
        if (dropMs >= 0 || hp < quarantineRefHp - 0.05f)
        {
            sawHeroDamage = true;
            FinishSession("post-audit-drop", false);
            return;
        }
        if (hp > quarantineRefHp) quarantineRefHp = hp;
        float floor = sessionInitialHp > 0f ? sessionInitialHp * MinHeroFraction : 1f;
        if (hp < floor)
        {
            FinishSession("hero-hp-low", false);
            return;
        }
        if (now < quarantineDeadline)
        {
            UpdateHud();
            return;
        }
        if (!roomKillConfirmed)
        {
            FinishSession("rounds-complete", true);
            return;
        }
        if (completedRounds >= ActiveRoomLimit())
        {
            FinishSession("rift-run-complete", true);
            return;
        }
        ArmRound(now);
    }

    void TickDetecting(double now)
    {
        if (!autoEnabled) return;
        if (detectSince < 0)
        {
            detectSince = now;
            detectNextPoll = now;
            detectGood = 0;
        }
        if (now < detectNextPoll)
        {
            UpdateHud();
            return;
        }
        detectNextPoll = now + PollSeconds;
        string issue = GateIssue();
        var hero = World.Player(this) as ABaseCharacter;
        if (issue != "" || hero == null || !UKismetSystemLibrary.IsValid(hero))
        {
            detectGood = 0;
            detectSince = now;
            stateText = "WAITING - " + (issue != "" ? issue : "no-hero");
            UpdateHud();
            return;
        }
        float hp = ReadHp(hero, false);
        if (!(hp > 0f))
        {
            detectGood = 0;
            detectSince = now;
            lastHeroHealth = hp;
            stateText = "WAITING - hero-hp-invalid";
            UpdateHud();
            return;
        }
        if (detectGood > 0 && hp < lastHeroHealth - 0.05f)
        {
            detectGood = 1;
            detectSince = now;
        }
        else detectGood++;
        lastHeroHealth = hp;
        stateText = "WAITING - stable " + Num(detectGood) + " / offline in-game";
        if (now - detectSince >= DetectDwellSeconds && detectGood >= 4)
        {
            ArmRound(now);
            return;
        }
        UpdateHud();
    }

    string GateIssue()
    {
        if (!LocalOnly()) return "not-offline";
        if (World.PlayerController(this) == null) return "no-controller";
        var worldState = USubsystemBlueprintLibrary.GetWorldSubsystem(this, Unreal.ClassOf<UWorldStateSubsystem>()) as UWorldStateSubsystem;
        if (worldState == null) return "no-worldstate";
        if (worldState.GetCurrentState() != EWorldState.InGame) return "not-ingame";
        string level = World.LevelName(this);
        if (string.IsNullOrEmpty(level)) return "no-level";
        if (level.StartsWith("Menu")) return "menu-level";
        return "";
    }

    bool LocalOnly()
    {
        return UKismetSystemLibrary.IsStandalone(this) && !UKismetSystemLibrary.IsSplitScreen(this);
    }

    string Num(int n) { return UKismetStringLibrary.Conv_IntToString(n); }

    // Numeric fields only. No level names, player data, render of the world or save slot.
    string Metric(float value)
    {
        if (value < 0f) return "x";
        return UKismetStringLibrary.Conv_DoubleToString(value);
    }

    string Marker(string phase)
    {
        string name = "RGP039_" + sessionKey + "_" + Num(roundNo) + "_" + phase + "_" + endReason;
        name += "_" + Metric(baseline) + "_" + Num(frames);
        name += "_" + Metric(bFirst) + "_" + Metric(bLow) + "_" + Metric(bLast) + "_" + Num(bCount);
        name += "_" + Metric(hFirst) + "_" + Metric(hLow) + "_" + Metric(hLast) + "_" + Num(hCount);
        name += "_" + (targetEver == "?" ? "NA" : targetEver) + "_" + (hostileEver == "?" ? "NA" : hostileEver);
        name += "_" + Num(issuedCount) + "_" + heroLookup + "_" + bossLookup;
        name += "_" + Num(durationMs) + "_" + Num(postCount) + "_" + Metric(postMin) + "_" + Metric(postLast);
        name += "_" + (dropMs < 0 ? "x" : Num(dropMs)) + "_" + Metric(dropFrom) + "_" + Metric(dropTo);
        return name + "_" + (postGap ? "1" : "0") + ".png";
    }

    // Read effect definitions only. Never consume, dispel or change an effect.
    string FxToken(string s)
    {
        string text = "";
        int length = UKismetStringLibrary.Len(s);
        for (int i = 0; i < length && i < 46; i++)
        {
            int c = UKismetStringLibrary.GetCharacterAsNumber(s, i);
            if ((c >= 65 && c <= 90) || (c >= 97 && c <= 122) || (c >= 48 && c <= 57) || c == 45)
                text += UKismetStringLibrary.GetSubstring(s, i, 1);
            else if (c == 95) text += "~";
            else text += "!";
        }
        if (length > 46) text += "+";
        return text == "" ? "unknown" : text;
    }

    void ReadEffects(string phase)
    {
        if (sessionKey == "" || subject == null || !UKismetSystemLibrary.IsValid(subject) || World.Player(this) != subject || !LocalOnly()) return;
        var asc = subject.AbilitySystemComponent;
        if (asc == null || !UKismetSystemLibrary.IsValid(asc)) return;
        var list = asc.GetActiveEffects(new FGameplayEffectQuery());
        if (list == null) return;
        string prefix = "RGFX039_" + sessionKey + "_" + Num(roundNo) + "_" + phase + "_" + Num(list.Count);
        string names = "";
        int part = 0;
        int n = 0;
        for (int i = 0; i < list.Count && i < 12; i++)
        {
            var effect = UAbilitySystemBlueprintLibrary.GetGameplayEffectFromActiveEffectHandle(list[i]);
            string label = "unknown";
            if (effect != null && UKismetSystemLibrary.IsValid(effect))
                label = FxToken(UKismetSystemLibrary.GetClassDisplayName(UGameplayStatics.GetObjectClass(effect)));
            names += "_" + label;
            n++;
            if (n == 2)
            {
                if (!WriteFile(prefix + "_" + Num(part) + names + ".png")) return;
                part++;
                names = "";
                n = 0;
            }
        }
        if (n > 0 || list.Count == 0) WriteFile(prefix + "_" + Num(part) + names + ".png");
    }

    bool ExportMarker(string phase)
    {
        if (sessionKey == "") return false;
        bool ok = WriteFile(Marker(phase));
        exportStatus = ok ? phase : "failed";
        return ok;
    }

    bool WriteFile(string file)
    {
        string path = UKismetSystemLibrary.GetProjectSavedDirectory() + "Logs";
        if (!UBlueprintPathsLibrary.DirectoryExists(path) || UBlueprintPathsLibrary.FileExists(path + "/" + file)) return false;
        var blank = UKismetRenderingLibrary.CreateRenderTarget2D(this, 2, 2, ETextureRenderTargetFormat.RTF_RGBA8,
            new FLinearColor { R = 0f, G = 0f, B = 0f, A = 1f }, false, false);
        if (blank == null) return false;
        UKismetRenderingLibrary.ExportRenderTarget(this, blank, path, file);
        UKismetRenderingLibrary.ReleaseRenderTarget2D(blank);
        if (!UBlueprintPathsLibrary.FileExists(path + "/" + file)) return false;
        return true;
    }

    void Preflight(double now)
    {
        if (now < nextPoll) return;
        nextPoll = now + PollSeconds;
        string issue = GateIssue();
        if (issue != "")
        {
            FailRound("env-" + issue);
            return;
        }
        var hero = World.Player(this) as ABaseCharacter;
        if (hero == null || !UKismetSystemLibrary.IsValid(hero))
        {
            FailRound("no-player");
            return;
        }
        if (checks == 0) subject = hero;
        if (subject != hero)
        {
            FailRound("player-changed");
            return;
        }
        float hp = ReadHp(hero, false);
        if (checks == 0)
        {
            baseline = hp;
            if (sessionInitialHp <= 0f) sessionInitialHp = hp;
        }
        if (!(hp > 0f))
        {
            FailRound("hero-hp-invalid");
            return;
        }
        if (checks > 0 && hp < lastHeroHealth - 0.05f)
        {
            FailRound("unsafe-drop");
            return;
        }
        float floor = sessionInitialHp > 0f ? sessionInitialHp * MinHeroFraction : 1f;
        if (hp < floor)
        {
            FailRound("hero-hp-low");
            return;
        }
        checks++;
        lastHeroHealth = hp;
        EnsureRiftMapLoaded(hero);
        if (now > readyAt + 3.0)
        {
            FailRound("stale");
            return;
        }
        if (now < readyAt || checks < 4)
        {
            UpdateHud();
            return;
        }
        baseline = hp;
        if (!ExportMarker("ready"))
        {
            FailRound("no-export");
            return;
        }
        string guard = PrepareAction();
        if (guard != "") { FailRound("guard-" + guard); return; }
        ReadEffects("pre");
        previousHeroHealth = hp;
        heroSampleSeen = true;
        BeginRequest(now);
    }

    bool sent;
    bool activationAttempted;
    int lowerFrames;
    float beforeStrike = -1f;
    float hitMin = -1f;
    // 0.3.9: independent Boss death proof; teardown/K2_DestroyActor is never counted as a kill.
    bool bossKillConfirmed;
    string bossDeathSource = "none";
    bool teardownIssued;
    int bossZeroFrames;

    // 0.2.0 read-only EnhancedInput diagnostics. No extra input is sent.
    int diagKeys = -1;
    int diagCtx = -1;
    int diagInst = -1;
    int diagHasInst = -1;
    int diagTrig0 = -1;
    int diagTrigMask;
    int diagValAny;
    int diagInjAny;
    int diagMontageAny;
    int diagTicks;
    double diagUntil = -1;
    bool diagDone;
    int diagAnimAny;
    bool diagYawSeen;
    double diagYaw0;
    double diagCtrlYaw0 = -999.0;
    bool diagCtrlSeen;
    double diagYawMaxDelta;
    // 0.3.9 read-only binding-chain diagnostics: which actor holds the EnhancedInput binding,
    // what value type the action expects, and whether any active mapping context exists.
    int diagPcValAny;
    int diagHeroEic;
    int diagPcEic;
    int diagHeroInput;
    int diagPcInput;
    int diagActType;
    int diagMappings;
    int diagCtxData;

    string actionResult = "not-sent";
    UEnhancedInputLocalPlayerSubsystem input;
    UInputAction melee;
    // 0.3.9: native GAS melee candidate and its granted spec handle. Selection is read-only;
    // activation uses AbilitySystemComponent.TryActivateAbility once, with remote activation disabled.
    FGameplayAbilitySpecHandle meleeHandle;
    string meleeAbilityName = "";
    int meleeScore = -1;

    // 0.2.2: IA_Gamepad_MeleeAttack is not instantiated for keyboard/mouse play (0.2.0/0.2.1 diagnostics).
    // Pick the live action object by name from ActionInstanceData; no asset path guess.
    UInputAction FindInputAction(string name)
    {
        if (input == null || !UKismetSystemLibrary.IsValid(input)) return null;
        var pi = UEnhancedInputLocalPlayerSubsystemScriptMixinLibrary.GetPlayerInput(input);
        if (pi == null || !UKismetSystemLibrary.IsValid(pi)) return null;
        var inst = pi.ActionInstanceData;
        if (inst == null) return null;
        foreach (var kv in inst)
        {
            var act = kv.Key;
            if (act == null) continue;
            if (UKismetSystemLibrary.GetObjectName(act) == name) return act;
        }
        return null;
    }

    // 0.3.9: score one granted melee ability candidate from exposed GAS fields only.
    // Read-only scan; no GiveAbility, no attribute writes, no actor/class guesses.
    bool FindMeleeAbility()
    {
        bool found = false;
        int best = 0;
        FGameplayAbilitySpecHandle bestHandle = new FGameplayAbilitySpecHandle();
        string bestName = "";
        if (subject != null && UKismetSystemLibrary.IsValid(subject))
        {
            var asc = subject.AbilitySystemComponent;
            if (asc != null)
            {
                var specs = asc.ActivatableAbilities.Items;
                if (specs != null)
                {
                    foreach (var spec in specs)
                    {
                        if (spec.Ability == null) continue;
                        string name = UKismetSystemLibrary.GetObjectName(spec.Ability);
                        string blob = name.ToLowerInvariant();
                        var tags = spec.DynamicAbilityTags.GameplayTags;
                        if (tags != null)
                        {
                            foreach (var tag in tags)
                            {
                                blob += " " + tag.TagName.ToString().ToLowerInvariant();
                            }
                        }
                        int score = 0;
                        if (blob.Contains("melee")) score += 10;
                        if (blob.Contains("attack")) score += 5;
                        if (blob.Contains("primary")) score += 3;
                        if (blob.Contains("ranged") || blob.Contains("throw") || blob.Contains("dodge") || blob.Contains("artifact") || blob.Contains("potion") || blob.Contains("jump") || blob.Contains("teleport") || blob.Contains("emote") || blob.Contains("ui")) score -= 20;
                        if (spec.InputID > 0) score += 2;
                        if (score > best)
                        {
                            best = score;
                            bestHandle = spec.Handle;
                            bestName = name;
                            found = true;
                        }
                    }
                }
            }
        }
        string marker = "RGM039_" + sessionKey + "_" + Num(roundNo) + "_s" + Num(found ? best : 0) + "_" + (found ? Tok(bestName, 30) : "none") + ".png";
        WriteFile(marker);
        if (!found) return false;
        meleeHandle = bestHandle;
        meleeAbilityName = bestName;
        meleeScore = best;
        return true;
    }

    // Returns "" when the single melee request may be issued, otherwise a short reason token.
    // 0.2.0 keeps the 0.1.9 split of the former merged "action-guard" into distinct reason codes; no gate is relaxed.
    string PrepareAction()
    {
        var pc = World.PlayerController(this);
        if (pc == null || subject == null || World.Player(this) != subject) return "no-pc";
        var asc = subject.AbilitySystemComponent;
        if (asc == null) return "no-asc";
        FGameplayAttribute attr;
        if (!USWCoreGASUtil.TryGetAttributeSlow(asc,"MeleeDamageMultiplier",out attr)) return "attr-missing";
        bool found = false;
        float mul = asc.GetGameplayAttributeValue(attr,out found);
        if (!found) return "attr-notfound";
        if (roundNo == 1 && !allowMultiRun && !heroBuffApplied && !(mul > 0f && mul <= 1.05f)) return "attr-range";
        input = USubsystemBlueprintLibrary.GetLocalPlayerSubSystemFromPlayerController(pc,Unreal.ClassOf<UEnhancedInputLocalPlayerSubsystem>()) as UEnhancedInputLocalPlayerSubsystem;
        if (input == null) return "no-input";
        melee = FindInputAction("IA_KBM_PrimaryAction");
        if (melee == null && roundNo == 1 && !allowMultiRun) return "no-action";
        if (roundNo == 1 && !allowMultiRun)
        {
            if (UBlueprintPathsLibrary.FileExists(UKismetSystemLibrary.GetProjectSavedDirectory() + "Logs/RG039_single_used.png")) return "marker-used";
            if (!WriteFile("RG039_single_used.png")) return "marker-write";
        }
        return "";
    }

    string ActToken(string s)
    {
        string text = "";
        int length = UKismetStringLibrary.Len(s);
        for (int i = 0; i < length && i < 40; i++)
        {
            int c = UKismetStringLibrary.GetCharacterAsNumber(s, i);
            if ((c >= 65 && c <= 90) || (c >= 97 && c <= 122) || (c >= 48 && c <= 57) || c == 45) text += UKismetStringLibrary.GetSubstring(s, i, 1);
            else if (c == 95) text += "~";
            else text += "!";
        }
        if (length > 40) text += "=";
        return text == "" ? "unknown" : text;
    }

    string Tok(string s, int limit)
    {
        if (s == null) return "null";
        string text = "";
        int length = UKismetStringLibrary.Len(s);
        for (int i = 0; i < length && i < limit; i++)
        {
            int c = UKismetStringLibrary.GetCharacterAsNumber(s, i);
            if ((c >= 65 && c <= 90) || (c >= 97 && c <= 122) || (c >= 48 && c <= 57) || c == 45) text += UKismetStringLibrary.GetSubstring(s, i, 1);
            else if (c == 95) text += "~";
            else text += "!";
        }
        if (length > limit) text += "=";
        return text == "" ? "unknown" : text;
    }

    // Read-only: enumerate abilities granted to the hero. No activation and no mutation.
    void WriteAbilityList()
    {
        if (sessionKey == "" || subject == null || !UKismetSystemLibrary.IsValid(subject)) return;
        var asc = subject.AbilitySystemComponent;
        if (asc == null) { WriteFile("RGK039_" + sessionKey + "_" + Num(roundNo) + "_n0_p0_noasc.png"); return; }
        var specs = asc.ActivatableAbilities.Items;
        int total = specs == null ? 0 : specs.Count;
        string prefix = "RGK039_" + sessionKey + "_" + Num(roundNo) + "_n" + Num(total) + "_p";
        string items = "";
        int n = 0;
        int part = 0;
        if (specs != null)
        {
            foreach (var spec in specs)
            {
                string nm = spec.Ability == null ? "null" : UKismetSystemLibrary.GetObjectName(spec.Ability);
                string tag = "x";
                var tags = spec.DynamicAbilityTags.GameplayTags;
                if (tags != null && tags.Count > 0) tag = Tok(tags[0].TagName.ToString(), 16);
                items += "_" + Tok(nm, 26) + "+" + Num(spec.Level) + "+" + Num(spec.InputID) + "+" + Num(spec.ActiveCount) + "+" + tag;
                n++;
                if (n == 2)
                {
                    if (!WriteFile(prefix + Num(part) + items + ".png")) return;
                    part++;
                    items = "";
                    n = 0;
                }
            }
        }
        if (n > 0 || total == 0) WriteFile(prefix + Num(part) + items + ".png");
    }

    // Read-only: names of actions that currently have input instance data, with mapped-key count.
    void WriteActionList()
    {
        if (sessionKey == "" || input == null || !UKismetSystemLibrary.IsValid(input)) return;
        var pi = UEnhancedInputLocalPlayerSubsystemScriptMixinLibrary.GetPlayerInput(input);
        if (pi == null || !UKismetSystemLibrary.IsValid(pi)) return;
        var inst = pi.ActionInstanceData;
        if (inst == null) return;
        int total = inst.Count;
        string prefix = "RGL039_" + sessionKey + "_" + Num(roundNo) + "_n" + Num(total) + "_p";
        string items = "";
        int n = 0;
        int part = 0;
        foreach (var kv in inst)
        {
            var act = kv.Key;
            string nm = act == null ? "null" : UKismetSystemLibrary.GetObjectName(act);
            int kc = -1;
            if (act != null)
            {
                var ks = UEnhancedInputLocalPlayerSubsystemScriptMixinLibrary.QueryKeysMappedToAction(input, act);
                if (ks != null) kc = ks.Count;
            }
            items += "_" + ActToken(nm) + "+" + DNum(kc);
            n++;
            if (n == 3)
            {
                if (!WriteFile(prefix + Num(part) + items + ".png")) return;
                part++;
                items = "";
                n = 0;
            }
        }
        if (n > 0 || total == 0) WriteFile(prefix + Num(part) + items + ".png");
    }

    void DiagPre()
    {
        diagKeys = -1; diagCtx = -1; diagInst = -1; diagHasInst = -1; diagTrig0 = -1;
        diagTrigMask = 0; diagValAny = 0; diagInjAny = 0; diagMontageAny = 0; diagTicks = 0; diagDone = false;
        diagPcValAny = 0; diagHeroEic = -1; diagPcEic = -1; diagHeroInput = -1; diagPcInput = -1;
        diagActType = -1; diagMappings = -1; diagCtxData = -1;
        if (input != null && UKismetSystemLibrary.IsValid(input) && melee != null && UKismetSystemLibrary.IsValid(melee))
        {
            var keys = UEnhancedInputLocalPlayerSubsystemScriptMixinLibrary.QueryKeysMappedToAction(input, melee);
            if (keys != null) diagKeys = keys.Count;
            diagActType = (int)melee.ValueType;
            var pi = UEnhancedInputLocalPlayerSubsystemScriptMixinLibrary.GetPlayerInput(input);
            if (pi != null && UKismetSystemLibrary.IsValid(pi))
            {
                var ctx = pi.AppliedInputContexts;
                if (ctx != null) diagCtx = ctx.Count;
                var maps = pi.EnhancedActionMappings;
                if (maps != null) diagMappings = maps.Count;
                var ctxData = pi.AppliedInputContextData;
                if (ctxData != null) diagCtxData = ctxData.Count;
                var inst = pi.ActionInstanceData;
                if (inst != null)
                {
                    diagInst = inst.Count;
                    FInputActionInstance ai;
                    if (inst.TryGetValue(melee, out ai)) { diagHasInst = 1; diagTrig0 = (int)ai.TriggerEvent; }
                    else diagHasInst = 0;
                }
            }
        }
        WriteActionList();
        WriteAbilityList();
        FindMeleeAbility();
        diagAnimAny = 0; diagYawSeen = false; diagYaw0 = 0; diagCtrlYaw0 = -999.0; diagCtrlSeen = false; diagYawMaxDelta = 0;
        if (subject != null && UKismetSystemLibrary.IsValid(subject))
        {
            diagYaw0 = subject.K2_GetActorRotation().Yaw;
            diagYawSeen = true;
            diagHeroInput = subject.InputComponent != null ? 1 : 0;
            diagHeroEic = subject.GetComponentByClass(Unreal.ClassOf<UEnhancedInputComponent>()) != null ? 1 : 0;
        }
        var pctrl = World.PlayerController(this);
        if (pctrl != null)
        {
            diagCtrlYaw0 = pctrl.GetControlRotation().Yaw;
            diagCtrlSeen = true;
            diagPcInput = pctrl.InputComponent != null ? 1 : 0;
            diagPcEic = pctrl.GetComponentByClass(Unreal.ClassOf<UEnhancedInputComponent>()) != null ? 1 : 0;
        }
        diagUntil = World.RealTime(this) + 1.0;
    }

    void DiagTick()
    {
        if (diagDone || diagUntil < 0) return;
        if (World.RealTime(this) > diagUntil) { diagDone = true; return; }
        diagTicks++;
        if (input == null || melee == null || !UKismetSystemLibrary.IsValid(input) || !UKismetSystemLibrary.IsValid(melee)) return;
        var pi = UEnhancedInputLocalPlayerSubsystemScriptMixinLibrary.GetPlayerInput(input);
        if (pi != null && UKismetSystemLibrary.IsValid(pi))
        {
            var inst = pi.ActionInstanceData;
            FInputActionInstance ai;
            if (inst != null && inst.TryGetValue(melee, out ai)) diagTrigMask |= (int)ai.TriggerEvent;
            var last = pi.LastInjectedActions;
            if (last != null && last.Contains(melee)) diagInjAny = 1;
        }
        var pcDiag = World.PlayerController(this);
        if (pcDiag != null && UKismetSystemLibrary.IsValid(pcDiag))
        {
            var vp = UEnhancedInputLibrary.GetBoundActionValue(pcDiag, melee);
            if (UEnhancedInputLibrary.Conv_InputActionValueToBool(vp)) diagPcValAny = 1;
        }
        if (subject != null && UKismetSystemLibrary.IsValid(subject))
        {
            var v = UEnhancedInputLibrary.GetBoundActionValue(subject, melee);
            if (UEnhancedInputLibrary.Conv_InputActionValueToBool(v)) diagValAny = 1;
            if (subject.GetCurrentMontage() != null) diagMontageAny = 1;
            var anim = subject.GetAnimInstance();
            if (anim != null && UKismetSystemLibrary.IsValid(anim) && anim.IsAnyMontagePlaying()) diagAnimAny = 1;
            if (diagYawSeen)
            {
                double d = subject.K2_GetActorRotation().Yaw - diagYaw0;
                while (d > 180.0) d -= 360.0;
                while (d < -180.0) d += 360.0;
                if (d < 0) d = -d;
                if (d > diagYawMaxDelta) diagYawMaxDelta = d;
            }
        }
    }

    string DNum(int v) { return v < 0 ? "x" : Num(v); }

    string DiagMarker()
    {
        string name = "RGI039_" + sessionKey + "_" + Num(roundNo);
        name += "_" + DNum(diagKeys) + "_" + DNum(diagCtx) + "_" + DNum(diagInst) + "_" + DNum(diagHasInst) + "_" + DNum(diagTrig0);
        name += "_" + Num(diagTrigMask) + "_" + Num(diagValAny) + "_" + Num(diagInjAny) + "_" + Num(diagMontageAny) + "_" + Num(diagTicks);
        name += "_" + Num(diagAnimAny) + "_" + (diagYawSeen ? Num((int)diagYaw0) : "x") + "_" + (diagCtrlSeen ? Num((int)diagCtrlYaw0) : "x");
        name += "_" + (diagYawSeen ? Num((int)diagYawMaxDelta) : "x");
        name += "_" + Num(diagPcValAny) + "_" + DNum(diagHeroEic) + "_" + DNum(diagPcEic) + "_" + DNum(diagHeroInput) + "_" + DNum(diagPcInput);
        name += "_" + DNum(diagActType) + "_" + DNum(diagMappings) + "_" + DNum(diagCtxData);
        return name + ".png";
    }

    void StrikeTick(double now)
    {
        if (!teardownIssued && bossKillConfirmed && state == Observing)
        {
            if (waveIndex < wavesInRoom)
            {
                // Multi-wave risk room: clean Wave 1 owned adds/foe, then spawn next wave in same real combat tile!
                waveKillsTotal++;
                CleanupTrackedTarget();
                waveIndex++;
                bossKillConfirmed = false;
                bossDeathSource = "none";
                teardownIssued = false;
                bossZeroFrames = 0;
                sent = false;
                activationAttempted = false;
                lowerFrames = 0;
                sawHealthy = false;
                bCount = 0;
                bFirst = -1f;
                bLow = -1f;
                bLast = -1f;
                lastEnemyHealth = -1f;
                Say("Wave " + Num(waveIndex - 1) + " cleared -> spawning wave " + Num(waveIndex) + "/" + Num(wavesInRoom), 6f);
                BeginWaveSpawn(now);
                return;
            }
            if (hitMin < 0f || 0f < hitMin) hitMin = 0f;
            actionResult = "killed";
            FinishObservation("boss-killed");
            return;
        }
        if (sent)
        {
            if (lastEnemyHealth > 0f && lastEnemyHealth < beforeStrike - 0.05f)
            {
                lowerFrames++;
                if (hitMin < 0f || lastEnemyHealth < hitMin) hitMin = lastEnemyHealth;
                actionResult = "lower";
                if (!heroInRiftMap && lowerFrames >= 2) FinishObservation("boss-drop");
            }
            return;
        }
        if (activationAttempted) return;
        if (now - spawnedAt < 0.25 || now - spawnedAt > 1.0 || state != Observing) return;
        if (targetText != "YES" || hostileText != "YES" || !(lastEnemyHealth >= 950f && lastHeroHealth >= 75f)) return;
        if (bCount < 2 || bLow < bFirst - 0.05f || (!allowMultiRun && !UKismetSystemLibrary.IsValid(melee)) || !UKismetSystemLibrary.IsValid(input)) return;
        var a = subject.K2_GetActorLocation();
        var b = enemy.K2_GetActorLocation();
        var f = subject.GetActorForwardVector();
        double dx = b.X - a.X;
        double dy = b.Y - a.Y;
        if (dx*dx + dy*dy > 250.0*250.0 || dx*f.X+dy*f.Y < 30.0 || b.Z-a.Z > 110.0 || a.Z-b.Z > 110.0) return;
        activationAttempted = true;
        beforeStrike = lastEnemyHealth;
        DiagPre();

        if (meleeAbilityName == "" || meleeScore <= 0)
        {
            actionResult = "activate-no-candidate";
            WriteFile("RGN039_" + sessionKey + "_" + Num(roundNo) + "_0_none.png");
            return;
        }
        var asc = subject.AbilitySystemComponent;
        if (asc == null)
        {
            actionResult = "activate-no-asc";
            WriteFile("RGN039_" + sessionKey + "_" + Num(roundNo) + "_0_noasc.png");
            return;
        }
        bool activated = asc.TryActivateAbility(meleeHandle, false);
        WriteFile("RGN039_" + sessionKey + "_" + Num(roundNo) + "_" + (activated ? "1" : "0") + "_" + Tok(meleeAbilityName, 30) + ".png");
        if (!activated)
        {
            actionResult = "activate-failed";
            return;
        }
        sent = true;
        actionResult = "activated";
    }

    void BeginRequest(double now)
    {
        checkpointStage = "enter";
        TeleportHeroToRoom(subject, roundNo);
        wavesInRoom = (heroInRiftMap && chosenDoor == 1 && doorRightRisk && !IsBossRoom(roundNo)) ? 2 : 1;
        waveIndex = 1;
        BeginWaveSpawn(now);
    }

    void BeginWaveSpawn(double now)
    {
        var spawn = USubsystemBlueprintLibrary.GetWorldSubsystem(this, Unreal.ClassOf<UActorSpawnSubsystem>()) as UActorSpawnSubsystem;
        if (spawn == null)
        {
            FailRound("spawn-subsystem-null");
            return;
        }
        var player = World.Player(this);
        if (player == null || player != subject)
        {
            FailRound("player-changed");
            return;
        }
        ticket = UGameplayStatics.SpawnObject(Unreal.ClassOf<RiftBossTicket>(), this) as RiftBossTicket;
        if (ticket == null)
        {
            FailRound("ticket-null");
            return;
        }
        FGameplayTag tag = GameUI.Tag(selectedTag);
        ticket.Bind(this, tag);
        var origin = player.K2_GetActorLocation();
        var forward = player.GetActorForwardVector();
        var right = new FVector { X = -forward.Y, Y = forward.X, Z = 0f };
        var at = new FVector
        {
            X = origin.X + forward.X * 165f + right.X * 0f,
            Y = origin.Y + forward.Y * 165f + right.Y * 0f,
            Z = origin.Z,
        };
        var transform = UKismetMathLibrary.MakeTransform(at, new FRotator(), new FVector { X = 1f, Y = 1f, Z = 1f });
        state = SpawnRequest;
        stateText = "SPAWNING - waiting for callbacks";
        observeDeadline = now + SpawnTimeoutSeconds;
        Say("requesting native tag " + selectedTag, 8f);
        UpdateHud();
        spawn.RequestSpawnActorBP(tag, transform, EActorSpawnPriority.EPriority_Normal, this, null,
            ESpawnActorCollisionHandlingMethod.AlwaysSpawn, ticket, null);
    }

    public void HandleConstructed(RiftBossTicket sender, AActor actor)
    {
        if (stopped || sender == null || sender != ticket || actor == null || sender.ConstructSeen) return;
        sender.ConstructSeen = true;
        sender.ConstructedActor = actor;
        if (state == SpawnRequest) Say("post-construct " + UKismetSystemLibrary.GetObjectName(actor), 8f);
        USWGameplayUtil.DeprecatedActorSetup(actor, sender.SpawnTag);
        sender.SetupComplete = true;
        if (state == SpawnRequest) Say("native setup returned", 8f);
    }

    public void HandleSpawned(RiftBossTicket sender, AActor actor)
    {
        if (stopped || sender == null || sender != ticket || actor == null || sender.Ready) return;
        sender.ResolvedActor = actor;
        sender.Ready = true;
        if (state != SpawnRequest)
        {
            // A late callback after timeout/halt: keep the ticket bound and tear this exact actor down.
            int late = DestroyTracked(actor);
            issuedCount += late;
            saved += "\nLate spawn cleanup attempted=" + Num(late);
            Say("late spawn cleanup attempted=" + Num(late), 10f);
            UpdateHud();
            return;
        }
        enemy = actor;
        // Calibrate Normal Room (250 HP) vs Boss Room (1000 HP) scaled by Sector inside Rift
        if (heroInRiftMap)
        {
            var foeChar = enemy as ABaseCharacter;
            if (foeChar != null && foeChar.AbilitySystemComponent != null)
            {
                FGameplayAttribute foeHpAttr;
                if (USWCoreGASUtil.TryGetAttributeSlow(foeChar.AbilitySystemComponent, "Health", out foeHpAttr))
                {
                    float baseHp = IsBossRoom(roundNo) ? 1000f : 250f;
                    float scaledHp = baseHp * (sectorHpScalePct / 100f);
                    USWCoreGASUtil.SetNumericAttributeBase(foeChar.AbilitySystemComponent, foeHpAttr, scaledHp);
                }
            }
        }
        state = Observing;
        stateText = "OBSERVING - do not attack; waiting for real behavior";
        spawnedAt = World.RealTime(this);
        observeDeadline = spawnedAt + (heroInRiftMap ? RiftCombatSeconds : ObserveForSeconds);
        enemyText = UKismetSystemLibrary.GetObjectName(actor);
        nextPoll = spawnedAt + PollSeconds;
        resultText = "no damage inference";
        if (pendingStop != "")
        {
            FinishObservation(pendingStop);
            return;
        }
        if (GateIssue() != "" || World.Player(this) != subject)
        {
            FinishObservation("context-change");
            return;
        }
        Sample(0.0);
        Say("B=" + HpText(lastEnemyHealth) + " H=" + HpText(lastHeroHealth) + " T=" + targetText + " hostile=" + hostileText, 8f);
        Say("spawned " + enemyText + " - one guarded melee action", 9f);
        UpdateHud();
    }

    public void HandleFailed(RiftBossTicket sender)
    {
        if (stopped || sender == null || sender != ticket) return;
        sender.Failed = true;
        if (state == SpawnRequest) FailRound("native-spawn-failed");
    }

    void RequestStop()
    {
        if (state == Completed || state == Halted)
        {
            Say("session already stopped", 4f);
            return;
        }
        manualStopRequested = true;
        if (state == Detecting)
        {
            FinishSession("manual-stop", false);
            return;
        }
        if (state == PreflightState)
        {
            FailRound("manual-stop");
            return;
        }
        if (state == SpawnRequest)
        {
            pendingStop = "manual-stop";
            Say("manual stop queued until spawn callback", 8f);
            return;
        }
        if (state == Observing)
        {
            FinishObservation("manual-stop");
            return;
        }
        if (state == Auditing)
        {
            autoEnabled = false;
            Say("manual stop queued for target audit", 8f);
            return;
        }
        if (state == Quarantine) FinishSession("manual-stop", false);
    }

    void RequestRestart()
    {
        if (state != Completed && state != Halted && state != Detecting)
        {
            Say("无限裂隙正在运行中，如需重开请先点退出并回滚", 5f);
            return;
        }
        if (auditPending || ticket != null || lastAudit == "valid" || UKismetSystemLibrary.IsValid(enemy) || UKismetSystemLibrary.IsValid(tracked))
        {
            Say("上一轮清理复查尚未完成，请稍候 1 秒再试", 6f);
            UpdateHud();
            return;
        }
        // Do NOT reject button presses while the Mods/Pause menu is open; arm Detecting immediately
        // so closing the Mods menu enters the Endless Rift automatically!
        sessionKey = NewKey();
        if (currentOpening != "") previousOpening = currentOpening;
        currentOpening = "";
        runNumber++;
        allowMultiRun = true;
        roundNo = 0;
        completedRounds = 0;
        normalKills = 0;
        bossKills = 0;
        clearedRooms = 0;
        virtualScore = 0;
        totemCount = 1;
        totemGraceUntil = -1;
        shards = 0;
        weaponImproveStacks = 0;
        powerBonusPct = 0;
        rerollUsedThisRoom = false;
        sealedBossCount = 0;
        sealedGroups = 0;
        chosenDoor = 0;
        belowOffered = false;
        siftOffered = false;
        cardsPickedTotal = 0;
        waveKillsTotal = 0;
        checkpointStage = "start";
        sessionInitialHp = -1f;
        autoEnabled = true;
        manualStopRequested = false;
        detectSince = -1;
        detectNextPoll = 0;
        detectGood = 0;
        selectedTag = "";
        selectedLabel = "";
        lastAudit = "NA";
        endReason = "none";
        subject = null;
        enemy = null;
        tracked = null;
        ResetStats();
        ResetRoundFields();
        state = Detecting;
        stateText = "ARMED - close Mods menu to enter Endless Rift";
        Say("已预约进入无限裂隙！关闭菜单回到画面后 1 秒自动传送进图", 8f);
        UpdateHud();
    }

    public void OnButtonPressed(string id)
    {
        if (stopped) return;
        if (id == "BossStop" || id == "ExitRift") { RequestStop(); return; }
        if (id == "BossRestart" || id == "EnterRift") { startMode = "hero"; selectedPreset = "snapshot"; RequestRestart(); return; }
        if (id == "DirectEnterRift") { startMode = "expedition"; selectedPreset = "none"; RequestRestart(); return; }
        if (id == "ToggleEndlessMode") { endlessMode = !endlessMode; Say("Endless Mode: " + (endlessMode ? "ON (up to 32 rooms / 4 sectors)" : "OFF (8 rooms)"), 5f); UpdateHud(); return; }
        if (id == "ChooseDoorLeft") { chosenDoor = 0; Say("Next room door: LEFT (" + doorLeftBiome + ")", 4f); UpdateHud(); return; }
        if (id == "ChooseDoorRight") { chosenDoor = 1; Say("Next room door: RIGHT (" + doorRightBiome + ")", 4f); UpdateHud(); return; }
        if (id == "PickCard1") { ClaimCard(1); return; }
        if (id == "PickCard2") { ClaimCard(2); return; }
        if (id == "PickCard3") { ClaimCard(3); return; }
        if (id == "SkipCards") { ClaimCard(0); return; }
        if (id == "ExchangeSigils60")
        {
            if (sigils < 60) { Say("兑换需要 60 印记（当前 " + Num(sigils) + "）", 4f); return; }
            sigils -= 60;
            exchangedItems++;
            powerBonusPct += 15;
            ApplyRiftCombatBuffs();
            SaveRiftProfile();
            WriteFile("RGX039_" + sessionKey + "_" + Num(runNumber) + "_melee_" + Num(sigils) + "_" + Num(exchangedItems) + ".png");
            WriteLedgerMarker();
            Say("60 印记兑换成功！已永久记录并获得 +15% 裂隙战力加成！", 6f);
            UpdateHud();
            return;
        }
        if (id == "PresetVanguard") { startMode = "expedition"; selectedPreset = "vanguard"; ApplyRiftCombatBuffs(); Say("已装备【破阵者】制式套（近战3.5x真实增伤）！点英雄远征/直接进入开始", 6f); UpdateHud(); return; }
        if (id == "PresetRanger") { startMode = "expedition"; selectedPreset = "ranger"; ApplyRiftCombatBuffs(); Say("已装备【巡林客】制式套（远程3.5x/近战2.5x真实增伤）！", 6f); UpdateHud(); return; }
        if (id == "PresetStorm") { startMode = "expedition"; selectedPreset = "storm"; ApplyRiftCombatBuffs(); Say("已装备【引雷师】制式套（全伤3.0x真实增伤）！", 6f); UpdateHud(); return; }
        if (id == "PresetKeeper") { startMode = "expedition"; selectedPreset = "keeper"; ApplyRiftCombatBuffs(); Say("已装备【兽群守望者】制式套（近战3.0x真实增伤）！", 6f); UpdateHud(); return; }
        if (id == "MerchantBandage")
        {
            if (shards < 1 || (sessionInitialHp > 0f && lastHeroHealth >= sessionInitialHp - 0.5f)) { Say("包扎不可用（满血或碎片不足1）", 4f); return; }
            shards -= 1; merchantUses++;
            HealHeroPct(bossKills > 0 ? 0.30f : 0.20f, false);
            WriteLedgerMarker(); Say("商人包扎生效！已为你真实回复生命（剩余碎片=" + Num(shards) + "）", 5f); UpdateHud(); return;
        }
        if (id == "MerchantRetune")
        {
            if (shards < 2) { Say("Retune unavailable (shards < 2)", 4f); return; }
            shards -= 2; merchantUses++; powerBonusPct += 5; ApplyRiftCombatBuffs(); WriteLedgerMarker(); Say("词条重整生效 +5%（剩余碎片=" + Num(shards) + "）", 5f); UpdateHud(); return;
        }
        if (id == "MerchantImprove")
        {
            if (shards < 3 || weaponImproveStacks >= 2) { Say("武器强化不可用（碎片不足3或已达上限2次）", 4f); return; }
            shards -= 3; weaponImproveStacks++; powerBonusPct += 10; merchantUses++; ApplyRiftCombatBuffs(); WriteLedgerMarker(); Say("武器真实强化 +10% 生效！（" + Num(weaponImproveStacks) + "/2）", 5f); UpdateHud(); return;
        }
        if (id == "RerollCards")
        {
            if (!cardOfferOpen || cardClaimedThisRoom || shards < 3 || rerollUsedThisRoom) { Say("Reroll unavailable", 4f); return; }
            shards -= 3; rerollUsedThisRoom = true; merchantUses++;
            if (cardIsBossOffer) { cardChoice0 = "ChainSparkB"; cardChoice1 = "CounterBreakB"; cardChoice2 = "BossAttack10B"; }
            else { cardChoice0 = "GearSwapB"; cardChoice1 = "SynergyGuardB"; cardChoice2 = "AttackBoost5B"; }
            WriteLedgerMarker(); Say("Cards rerolled (RAM ledger)", 5f); UpdateHud(); return;
        }
        if (id == "RefillTotem")
        {
            if (totemCount >= 1 || bossKills <= 0) { Say("Totem refill requires Boss clear and empty totem", 4f); return; }
            totemCount = 1; WriteLedgerMarker(); Say("Totem refilled (1/1)", 5f); UpdateHud(); return;
        }
        if (id == "BossPowerBonus")
        {
            if (bossKills <= 0) { Say("Requires Boss clear", 4f); return; }
            powerBonusPct += 5; WriteLedgerMarker(); Say("Boss Power Bonus +5% (RAM ledger)", 5f); UpdateHud(); return;
        }
        Say("unknown button ignored: " + id, 5f);
    }

    public void OnDisabled()
    {
        if (state == Observing) FinishObservation("disabled");
        else if (state == Detecting || state == PreflightState || state == SpawnRequest || state == Auditing || state == Quarantine)
        {
            autoEnabled = false;
            state = Halted;
            endReason = "disabled";
            ExportMarker("halt");
        }
        StopDeathListener();
        if (ticket != null)
        {
            if (ticket.ResolvedActor != null) DestroyTracked(ticket.ResolvedActor);
            else if (ticket.ConstructedActor != null) DestroyTracked(ticket.ConstructedActor);
            ticket.Unbind();
            ticket = null;
        }
        CleanupTrackedTarget();
        UnloadRiftMapAndReturn();
        HideTransitionCurtain();
        enemy = null;
        tracked = null;
        pendingStop = "";
        stopped = true;
        HideHud();
    }

    public override void ReceiveTick(float deltaSeconds)
    {
        if (stopped) return;
        double now = World.RealTime(this);
        TickTransitionAndReturn(now);
        TickFallGuard(now);
        SampleAuditGap(now);
        TickAudit(now);
        if (state == Detecting)
        {
            TickDetecting(now);
            return;
        }
        if (state == PreflightState)
        {
            Preflight(now);
            return;
        }
        if (state == SpawnRequest)
        {
            if (pendingStop == "" && (GateIssue() != "" || World.Player(this) != subject)) pendingStop = "context-change";
            if (ticket != null && ticket.Failed)
            {
                FailRound("native-spawn-failed");
                return;
            }
            if (ticket != null && ticket.Ready) return;
            if (now >= observeDeadline) FailRound("spawn-timeout-8s");
            return;
        }
        if (state == Observing)
        {
            if (!heroInRiftMap && sawHeroDamage)
            {
                FinishObservation("hero-drop");
                return;
            }
            if (sent) DiagTick();
            if (now < nextPoll) return;
            nextPoll = now + 0.10;
            if (!UKismetSystemLibrary.IsValid(enemy))
            {
                FinishObservation(sawHealthy ? "enemy-actor-invalid-after-health" : "enemy-actor-invalid-before-health");
                return;
            }
            if (GateIssue() != "" || World.Player(this) != subject)
            {
                FinishObservation("context-change");
                return;
            }
            Sample(now - spawnedAt);
            if (!heroInRiftMap && sawHeroDamage) FinishObservation("hero-drop");
            else if (lastHeroHealth <= 0f || (frames >= 4 && !sawHealthy)) FinishObservation("bad-reading");
            else if (now >= observeDeadline) FinishObservation("timeout");
            else StrikeTick(now);
            return;
        }
        if (state == Quarantine)
        {
            TickQuarantine(now);
            return;
        }
    }

    protected override void ReceiveEndPlay(EEndPlayReason EndPlayReason)
    {
        stopped = true;
        StopDeathListener();
        if (ticket != null)
        {
            if (ticket.ResolvedActor != null) DestroyTracked(ticket.ResolvedActor);
            else if (ticket.ConstructedActor != null) DestroyTracked(ticket.ConstructedActor);
            ticket.Unbind();
            ticket = null;
        }
        CleanupTrackedTarget();
        UnloadRiftMapAndReturn();
        HideTransitionCurtain();
        enemy = null;
        tracked = null;
        pendingStop = "";
        HideHud();
    }
}






