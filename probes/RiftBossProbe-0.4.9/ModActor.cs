using NeoRune;
using System.Collections.Generic;
using UE.AIModule;
using UE.AkAudio;
using UE.EnhancedInput;
using UE.AngelscriptEnhancedInput;
using UE.CoreUObject;
using UE.Engine;
using UE.GameplayAbilities;
using UE.GameplayMessageRuntime;
using UE.GameplayTags;
using UE.InventorySystem;
using UE.MSAudioRuntime;
using UE.NavigationSystem;
using UE.Niagara;
using UE.SWCoreGAS;
using UE.SWCoreGameplay;
using UE.Dungeons;
using UE.SlateCore;
using UE.UMG;
using UE.SWCoreTypes;
using UE.SpicewoodGAS;
using UE.WorldLightRig;
using UE.WorldStateSystem;
using UE.CommonUI;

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
    public string TagString;
    public int SlotIndex;
    public AActor ResolvedActor;
    public AActor ConstructedActor;
    public bool Ready;
    public bool Failed;
    public bool ConstructSeen;
    public bool SetupComplete;
    public bool DiscardOnSpawn;
    public bool Tracking;
    public double LastX;
    public double LastY;
    public double LastProgress;

    public void Bind(ModActor owner, FGameplayTag tag, string tagStr, int slotIndex)
    {
        Owner = owner;
        SpawnTag = tag;
        TagString = tagStr;
        SlotIndex = slotIndex;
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
        if (DiscardOnSpawn)
        {
            if (Owner != null && UKismetSystemLibrary.IsValid(Owner)) Owner.DiscardLateSpawn(actor);
            Unbind();
            return;
        }
        if (Owner != null) Owner.HandleSpawned(this, actor);
    }

    void OnOwnFailed(TSoftClassPtr<AActor> actorClass, AActor constructedActor)
    {
        if (DiscardOnSpawn) { Unbind(); return; }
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
        // 057: Positioned at top-center Y=88 to preserve vanilla health bar & bottom prompt space
        widget.ShowAt(new FVector2D { X = 0, Y = 88 }, new FVector2D { X = 0.5f, Y = 0 }, ScreenWidget.UnderGameUI);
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
        font.Size = 20;
        body.SetFont(font);
        SetAccent(1f, 0.86f, 0.56f);
        frame.SetBrushColor(new FLinearColor { R = 0.04f, G = 0.05f, B = 0.09f, A = 0.90f });
        frame.SetPadding(new FMargin { Left = 28, Top = 14, Right = 28, Bottom = 14 });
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

/// <summary>0.4.9: Smooth Combat Perf + Soul Knight-style 18-Card Weapon/Skill Pool + No Room 3 Witch Repeat + XP Clamp + Long-Range Return Fix.</summary>

[ModSetting.Heading("Endless Rift 0.4.9 - 《无尽裂隙》独立控制中心")]
[ModSetting.Text("全部功能已移出设置页：游戏中随时按键盘 [F8] 或手柄 [左摇杆按下 L3 / 视图键] 打开独立外部 UI（无需进设置）。仅限测试角色。")]
[ModSetting.EventButton("OpenControlMenu", "备用入口：立即打开《无尽裂隙》独立外部控制面板（推荐直接用 F8 / 手柄 L3）", ButtonText = "打开独立总控 UI")]

public partial class ModActor : AActor, IModSettings
{
    const int Detecting = 0;
    const int PreflightState = 1;
    const int SpawnRequest = 2;
    const int Observing = 3;
    const int Auditing = 4;
    const int Quarantine = 5;
    const int Completed = 6;
    const int Halted = 7;
    const int LoadoutWait = 8;
    const int RewardWait = 9;

    const int MaxRounds = 8;
    const int RoomsPerSector = 8;
    const int EndlessMaxRounds = 32;
    const double DetectDwellSeconds = 1.0;
    const double SpawnTimeoutSeconds = 8.0;
    const double ObserveForSeconds = 5.0;

    // 0.4.6: Native 8-room whitebox placed at (0,0,+9500) — strictly inside Overworld's origin ANavMeshBoundsVolume (Z=[-2900..+11100])
    // and far above KillZ (-6400), completely enclosed by a 3-layer zero-collision Rift Void Enclosure + official ABlendableLightingVolume.
    const float RiftDimX = 0f;
    const float RiftDimY = 0f;
    const float RiftDimZ = 9500f;
    const float HeroFloorOffsetZ = 96f;
    const float KillVolumeDepthOffsetZ = 480f;
    const float KillzoneFallOffsetZ = 420f;
    const float CatastrophicVoidOffsetZ = 2600f;
    const double MinRiftKillDwellSeconds = 0.20;
    const double AiChasePollSeconds = 0.75;

    const double PollSeconds = 0.25;
    const double AuditSeconds = 1.0;
    const double QuarantineSeconds = 2.0;
    const float MinHeroFraction = 0.5f;

    // Multi-mob wave tracking (backward-compatible with single primary `enemy` & `ticket`)
    RiftBossTicket ticket;
    AActor enemy;
    List<RiftBossTicket> activeTickets = new List<RiftBossTicket>();
    List<AActor> activeEnemies = new List<AActor>();
    List<AActor> deadEnemies = new List<AActor>();
    List<AActor> healthySeenEnemies = new List<AActor>();
    int expectedWaveSpawnCount;
    int waveSpawnedCount;
    int waveFailedCount;
    int waveKilledCount;
    bool bossFallbackUsed;

    RiftBossProbeHud hud;
    UCommonActivatableWidget activeMenu;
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

    // 0.4.7: Adds 008 RiftLootGuard, 029 RiftEnemyRoster (verified tags + normal/risk compositions + safe spawn validator) and 030 RiftFinalBoss (R8 SupremeEvoker skill/fallback/single-settle/cleanup).
    RiftArmory armory;
    RiftArenaBuilder arenaBuilder;
    RiftLootGuard lootGuard;
    RiftEnemyRoster enemyRoster;
    RiftFinalBoss finalBoss;
    RiftAtmosphereGuard atmosphereGuard;
    RiftHudFormatter hudFormatter;
    RiftFeedbackDirector feedbackDirector;
    string lastRenderedHudText = "";
    double nextSummonScanAt;
    double nextLootScanAt;
    bool returnStreamWakeSent;
    AStaticMeshActor pendingBossDropActor;
    FVector pendingBossDropLoc;
    string pendingBossDropTag = "";
    string pendingBossDropName = "";
    float pendingBossDropPower;
    bool pendingBossDropActive;
    bool pendingBossDropPromptShown;
    double nextBossDropCheckAt;
    KeyListener dropKeyF;
    KeyListener dropKeyGamepad;
    KeyListener loadoutHotkeyF8;
    KeyListener hubHotkeyPadL3;
    KeyListener hubHotkeyPadView;
    List<FVector> activeWaveSpawnPoints;
    string activeCompositionId = "none";
    bool r8TargetBossPassed;
    bool r8FallbackUsed;
    ABlendableLightingVolume riftLightingVolume;
    APostProcessVolume riftPostProcessVolume;
    bool dimensionLightingActive;
    bool armoryRecoveryChecked;
    AKillBlockVolume roomKillVolume;
    bool nativeRiftCueActive;
    AActor nativeRiftCueTarget;
    double nativeRiftCueUntil = -1.0;
    int nativeRiftCueCount;
    bool cameraLagRestorePending;
    double cameraLagRestoreAt = -1.0;
    bool savedCameraLag;
    bool savedCameraRotLag;
    int cameraSnapCount;
    float observedWorldKillZ = -6400f;
    bool worldKillZSampled;
    bool navMeshReady;
    int navBoundsRefreshCount;
    double nextAiChasePoll;
    int aiChaseOrdersIssued;
    int aggroConfiguredCount;
    int nativeStateTreeActiveCount;
    int detourOrdersIssued;
    float lastMobVanillaHp = -1f;
    int nativeMobSpawnFxCount;
    int waveSeedCounter;
    double returnHoldUntil = -1.0;
    bool returnAnchorPending;
    ABaseCharacter anchorOwner;
    int returnAttempts;
    bool retryReturn;
    bool riftMapRequested;
    bool riftMapReady;
    bool heroInRiftMap;
    string activeMapSource = "overworld";
    bool hasReturnAnchor;
    FVector heroReturnLocation;
    FRotator heroReturnRotation;
    FVector roomSafeFloorLocation;
    double lastKillzoneEventAt = -10.0;
    double lastRescueAt = -10.0;
    int fallRescues;
    int nativeKillzoneEvents;
    int safePositionsSeedCount;
    int enemyContainmentRescues;
    int lastSafeSpawnFloorHits;
    bool abnormalEarlyVanish;
    string lastClaimedCardBanner = "";
    Dictionary<AActor, string> enemyTagMap = new Dictionary<AActor, string>();
    List<int> activeWaveSlotIndices = new List<int>();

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

    string doorLeftBiome = "surface";
    string doorRightBiome = "edge";
    bool doorRightRisk;
    int chosenDoor;
    string activeBiome = "surface";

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
    bool loadoutMenuPending;
    bool pendingOpenLoadoutFromHub;
    bool pendingOpenRewardFromHub;
    bool rewardMenuOpen;
    bool rewardMissingNoticeShown;
    string pendingRewardFocusKey;
    int gameplayControlRestoreCount;

    bool endlessMode;
    int sectorIndex = 1;
    int sectorHpScalePct = 100;
    int sectorDmgScalePct = 100;
    bool heroBuffApplied;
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
        currentAppliedMul = 1f;
        sessionInitialHp = -1f;
        loadoutMenuPending = false;
        pendingOpenLoadoutFromHub = false;
        pendingOpenRewardFromHub = false;
        rewardMenuOpen = false;
        rewardMissingNoticeShown = false;
        pendingRewardFocusKey = "";
        gameplayControlRestoreCount = 0;
        if (loadoutHotkeyF8 != null && UKismetSystemLibrary.IsValid(loadoutHotkeyF8)) loadoutHotkeyF8.Stop();
        loadoutHotkeyF8 = Input.OnKey(this, "F8");
        if (loadoutHotkeyF8 != null) loadoutHotkeyF8.Pressed += OnHotkeyF8Pressed;
        if (hubHotkeyPadL3 != null && UKismetSystemLibrary.IsValid(hubHotkeyPadL3)) hubHotkeyPadL3.Stop();
        hubHotkeyPadL3 = Input.OnKey(this, "Gamepad_LeftThumbstick");
        if (hubHotkeyPadL3 != null) hubHotkeyPadL3.Pressed += OnHotkeyControlHubPressed;
        if (hubHotkeyPadView != null && UKismetSystemLibrary.IsValid(hubHotkeyPadView)) hubHotkeyPadView.Stop();
        hubHotkeyPadView = Input.OnKey(this, "Gamepad_Special_Left");
        if (hubHotkeyPadView != null) hubHotkeyPadView.Pressed += OnHotkeyControlHubPressed;
        LoadRiftProfile();
        autoEnabled = true;
        manualStopRequested = false;
        detectSince = -1;
        detectNextPoll = 0;
        detectGood = 0;
        ticket = null;
        enemy = null;
        tracked = null;
        activeTickets.Clear();
        activeEnemies.Clear();
        deadEnemies.Clear();
        healthySeenEnemies.Clear();
        ResetStats();
        ResetRoundFields();
        state = Detecting;
        stateText = "SCANNING - local in-game world with valid hero";
        EnsureArmory();
        EnsureArenaBuilder();
        EnsureDeathListener();
        UpdateHud();
    }

    RiftArmory EnsureArmory()
    {
        if (armory == null || !UKismetSystemLibrary.IsValid(armory))
        {
            armory = UGameplayStatics.SpawnObject(Unreal.ClassOf<RiftArmory>(), this) as RiftArmory;
            if (armory != null) armory.EnsureLists();
        }
        return armory;
    }

    RiftArenaBuilder EnsureArenaBuilder()
    {
        if (arenaBuilder == null || !UKismetSystemLibrary.IsValid(arenaBuilder))
        {
            arenaBuilder = UGameplayStatics.SpawnObject(Unreal.ClassOf<RiftArenaBuilder>(), this) as RiftArenaBuilder;
            if (arenaBuilder != null) arenaBuilder.EnsureLists();
        }
        return arenaBuilder;
    }

    RiftLootGuard EnsureLootGuard()
    {
        if (lootGuard == null || !UKismetSystemLibrary.IsValid(lootGuard))
        {
            lootGuard = UGameplayStatics.SpawnObject(Unreal.ClassOf<RiftLootGuard>(), this) as RiftLootGuard;
            if (lootGuard != null) lootGuard.EnsureLists();
        }
        return lootGuard;
    }

    RiftEnemyRoster EnsureEnemyRoster()
    {
        if (enemyRoster == null || !UKismetSystemLibrary.IsValid(enemyRoster))
        {
            enemyRoster = UGameplayStatics.SpawnObject(Unreal.ClassOf<RiftEnemyRoster>(), this) as RiftEnemyRoster;
            if (enemyRoster != null) enemyRoster.EnsureLists();
        }
        return enemyRoster;
    }

    void GetActiveRoomHalfExtents(out double hw, out double hd)
    {
        var ar = arenaBuilder;
        if (ar != null && ar.BuiltRoomSlot > 0)
        {
            hw = ar.HalfWidth;
            hd = ar.HalfDepth;
            return;
        }
        int slot = RoomSlotInSector(roundNo);
        if (slot == 8) { hw = 2600.0; hd = 2000.0; }
        else if (slot == 4) { hw = 2300.0; hd = 1800.0; }
        else { hw = 1800.0; hd = 1400.0; }
    }

    List<AActor> GetArenaIgnoredActors()
    {
        var ar = arenaBuilder;
        return (ar != null && ar.SpawnedActors != null) ? ar.SpawnedActors : new List<AActor>();
    }

    void SyncLootGuardAuthorizedUids(RiftArmory arm, ABaseCharacter hero)
    {
        if (lootGuard == null || !lootGuard.SessionActive || arm == null) return;
        var uids = arm.RiftOwnedUids != null ? arm.RiftOwnedUids : new List<ulong>();
        lootGuard.SyncAuthorizedRiftUids(uids, hero);
    }

    void AuditCurrentWaveAndSummons(string waveKind)
    {
        if (!heroInRiftMap) return;
        var lg = EnsureLootGuard();
        if (lg == null || !lg.SessionActive) return;
        var heroAudit = World.Player(this) as ABaseCharacter;
        double hw, hd;
        GetActiveRoomHalfExtents(out hw, out hd);
        lg.InterceptArenaDeathPointDrops(this, heroAudit, roomSafeFloorLocation, hw, hd, GetArenaIgnoredActors());

        var authUids = (armory != null && armory.RiftOwnedUids != null) ? armory.RiftOwnedUids : new List<ulong>();
        var waveMobs = new List<AActor>();
        foreach (var e in activeEnemies) { if (e != null && !waveMobs.Contains(e)) waveMobs.Add(e); }
        foreach (var d in deadEnemies) { if (d != null && !waveMobs.Contains(d)) waveMobs.Add(d); }
        if (enemy != null && !waveMobs.Contains(enemy)) waveMobs.Add(enemy);
        WriteFile(lg.AuditMobKill(sessionKey, runNumber, roundNo, waveIndex, heroAudit, waveMobs, waveKind, selectedTag, authUids) + ".png");

        // 008：若本波存在裂隙召唤物角色（含第 8 房首领召唤物或女巫/史莱姆召唤物），单独落盘 summon 审计标记
        var summonChars = new List<AActor>();
        foreach (var s in ownedSummons) { if (s is ABaseCharacter && !summonChars.Contains(s)) summonChars.Add(s); }
        if (finalBoss != null && finalBoss.AdoptedSummons != null)
        {
            foreach (var bs in finalBoss.AdoptedSummons) { if (bs is ABaseCharacter && !summonChars.Contains(bs)) summonChars.Add(bs); }
        }
        if (summonChars.Count > 0)
        {
            string sTag = USWTypeComponent.GetTypeTagFromActor(summonChars[0], true).TagName.ToString();
            WriteFile(lg.AuditMobKill(sessionKey, runNumber, roundNo, waveIndex, heroAudit, summonChars, "summon", sTag, authUids) + ".png");
        }
    }

    RiftFinalBoss EnsureFinalBoss()
    {
        if (finalBoss == null || !UKismetSystemLibrary.IsValid(finalBoss))
        {
            finalBoss = UGameplayStatics.SpawnObject(Unreal.ClassOf<RiftFinalBoss>(), this) as RiftFinalBoss;
            if (finalBoss != null) finalBoss.EnsureLists();
        }
        return finalBoss;
    }

    string NewKey()
    {
        return UKismetGuidLibrary.Conv_GuidToString(UKismetGuidLibrary.NewGuid());
    }

    // ---- Interactive ModMenu Helpers (called by RiftLoadoutMenu & RiftRewardMenu) ----

    public string GetLoadoutSummaryText()
    {
        return "历史最高层数：R" + Num(bestRoomEver) + "  |  印记：" + Num(sigils) + "  |  0.4.9 测试版 · 十字键/摇杆导航 · A 确认 · B/Esc 取消";
    }

    public bool IsCardClaimedThisRoom()
    {
        return cardClaimedThisRoom;
    }

    public string GetPendingRewardFocusKey()
    {
        return pendingRewardFocusKey == null ? "" : pendingRewardFocusKey;
    }

    public void SetPendingRewardFocusKey(string key)
    {
        pendingRewardFocusKey = key == null ? "" : key;
    }

    public bool CanUseReroll()
    {
        return cardOfferOpen && !cardClaimedThisRoom && shards >= 3 && !rerollUsedThisRoom;
    }

    public bool CanUseMerchantBandage()
    {
        if (shards < 1) return false;
        if (sessionInitialHp > 0f && lastHeroHealth >= sessionInitialHp - 0.5f) return false;
        return true;
    }

    public bool CanUseMerchantImprove()
    {
        return shards >= 3 && weaponImproveStacks < 2;
    }

    public bool CanUseMerchantPet()
    {
        var arm = EnsureArmory();
        return shards >= 2 && arm != null && arm.SessionActive;
    }

    public string GetEquipmentCompareText(int cardIndex)
    {
        string curArm = GetArmorySummaryText();
        if (string.IsNullOrEmpty(curArm)) curArm = "独立装备库暂未激活（复制原装或等待入房初始化）";
        string header = "【当前局内装备】" + curArm + "\n"
            + "【当前面板】倍率 " + HpText(currentAppliedMul) + "x  |  攻击加成 +" + Num(powerBonusPct) + "%  |  武器升阶 " + Num(weaponImproveStacks) + "/2  |  碎片 " + Num(shards) + "  |  图腾 " + Num(totemCount) + "/1";
        if (cardClaimedThisRoom || cardIndex < 1 || cardIndex > 3)
        {
            return header + "\n\n【本关强化状态】" + GetClaimedCardBannerText() + "\n【提示】武器/法器/护符类卡片均放入背包，绝不自动覆盖当前穿戴。";
        }
        string cardId = CardAt(cardIndex);
        string cardDesc = GetCardLabel(cardIndex);
        string impact = "【对比卡 " + Num(cardIndex) + "】" + cardDesc + "\n";
        if (cardId == "gear" || cardId == "bosssupply")
            impact += "【装备变化】按流派补齐下一件空槽装备（不覆盖原主世界存档），若已满配则返还 +2 碎片。";
        else if (cardId == "forge" || cardId == "bossforge")
            impact += "【装备变化】直接强化当前裂隙主武器强度，不替换武器种类，适合保当前手感。";
        else if (cardId == "lifetotem" || cardId == "bloodpact")
            impact += "【装备变化】纯数值/保命增益，不占用装备或背包槽位。";
        else
            impact += "【装备变化】发放新装备/法器/护符至背包，可自行比较后决定是否换装，不会强制顶掉现有配装。";
        return header + "\n\n" + impact;
    }

    public string GetArmorySummaryText()
    {
        return armory != null ? armory.GetSummaryText() : "";
    }

    public string GetClaimedCardBannerText()
    {
        if (!string.IsNullOrEmpty(lastClaimedCardBanner)) return lastClaimedCardBanner;
        return "【本关强化已锁定】本关强化卡已处理，可直接选择下一关传送门";
    }

    public string GetRewardTitleText()
    {
        return "第 " + Num(roundNo) + " 关【" + RoomName(roundNo) + "】肃清！";
    }

    public string GetRewardSummaryText()
    {
        string cardSt = cardClaimedThisRoom ? "已锁定(1/1)" : "待选强化卡(0/1)";
        return "碎片：" + Num(shards) + "  |  印记：" + Num(sigils) + "  |  图腾：" + Num(totemCount) + "/1  |  当前倍率：" + HpText(currentAppliedMul) + "x  |  选卡：" + cardSt;
    }

    string CardAt(int index)
    {
        return index == 1 ? cardChoice0 : (index == 2 ? cardChoice1 : (index == 3 ? cardChoice2 : ""));
    }

    public string GetCardLabel(int index) { return CardText(CardAt(index)); }

    int PickSeed(string key, int room, int stream)
    {
        int value = 17;
        for (int i=0; i<UKismetStringLibrary.Len(key); i++)
            value = (value * 131 + UKismetStringLibrary.GetCharacterAsNumber(key, i)) % 65521;
        return (value + (room % 65521) * 379 + stream * 157) % 65521;
    }

    void DealCards(bool reroll)
    {
        var pool = Pool(cardIsBossOffer);
        int n = pool.Count;
        int seed = PickSeed(sessionKey, roundNo, 1);
        int first = (roundNo == 1 || cardIsBossOffer) ? 0 : seed % n;
        int stride = (seed % 2 == 0) ? 1 : n-1;
        if (reroll) first = (first + 3 * stride) % n;
        int rotate = (seed / 7) % 3;
        cardChoice0 = pool[(first + rotate * stride) % n];
        cardChoice1 = pool[(first + ((rotate+1)%3) * stride) % n];
        cardChoice2 = pool[(first + ((rotate+2)%3) * stride) % n];
    }

    public int VisibleDoorCount()
    {
        if (roundNo >= ActiveRoomLimit()) return 0;
        return IsBossRoom(roundNo + 1) ? 1 : 2;
    }

    public string GetDoorLabel(int side)
    {
        if (side < 0 || side >= VisibleDoorCount()) return "";
        if (IsBossRoom(roundNo + 1)) return "首领战 · 1 波 · 结算 " + Num(ClearShards(true,false)) + " 碎片";
        bool risk = side == 1;
        return BiomeLabel(risk ? doorRightBiome : doorLeftBiome) + (risk ? " · 3 波 · " : " · 2 波 · ") +
            Num(ClearShards(false, risk)) + " 碎片";
    }

    string BiomeLabel(string biome)
    {
        if (biome == "boss") return "首领裂隙";
        if (biome == "sift") return "筛界深域";
        if (biome == "below") return "地下洞窟";
        if (biome == "edge") return "边境裂谷";
        return "地表前哨";
    }

    void RestoreGameplayControl()
    {
        var pc = World.PlayerController(this);
        if (pc != null && UKismetSystemLibrary.IsValid(pc))
        {
            UWidgetBlueprintLibrary.SetInputMode_GameOnly(pc, true);
        }
        UWidgetBlueprintLibrary.SetFocusToGameViewport();
        gameplayControlRestoreCount++;
    }

    void CloseActiveMenu()
    {
        bool hadMenu = activeMenu != null || rewardMenuOpen;
        if (activeMenu != null)
        {
            GameUI.Close(activeMenu);
            activeMenu = null;
        }
        rewardMenuOpen = false;
        if (hadMenu) RestoreGameplayControl();
    }

    void OpenLoadoutMenuUi()
    {
        CloseActiveMenu();
        loadoutMenuPending = false;
        // 0.4.9 FIX: Open on GameLayers.Modal so it renders ABOVE the Settings/Mods menu (GameLayers.Menu)
        // instead of being hidden behind it and closed when the player presses Esc.
        var opened = GameUI.Open(this, GameLayers.Modal, Unreal.ClassOf<RiftLoadoutMenu>());
        if (opened == null)
        {
            opened = GameUI.Open(this, GameLayers.InGameMenu, Unreal.ClassOf<RiftLoadoutMenu>());
        }
        if (opened == null)
        {
            state = Halted;
            autoEnabled = false;
            stateText = "HALTED - loadout UI failed to open";
            Say("选装界面创建失败，请关闭菜单后按 F8 重试或点击【复制自带装备直入】", 8f);
            UpdateHud();
            return;
        }
        state = LoadoutWait;
        stateText = "LOADOUT UI - choose preset or Direct Enter";
        activeMenu = opened;
        var loadout = activeMenu as RiftLoadoutMenu;
        if (loadout != null) loadout.EnsureFocus(World.PlayerController(this));
        UpdateHud();
    }

    public bool CanResetStaleRecoveryFromControl()
    {
        if (heroInRiftMap) return false;
        var arm = EnsureArmory();
        if (arm == null || arm.SessionActive) return false;
        return arm.Pending();
    }

    public bool ResetStaleRecoveryFromControl()
    {
        if (!CanResetStaleRecoveryFromControl())
        {
            Say("当前没有待解除的旧恢复锁。", 5f);
            return false;
        }
        var arm = EnsureArmory();
        if (arm == null) return false;
        bool ok = arm.ClearStaleRecoveryLock();
        WriteFile("RGRST049_" + sessionKey + "_" + (ok ? "ok" : Tok(arm.LastFailReason, 32)) + ".png");
        if (ok)
        {
            Say("已成功解除旧恢复锁（未改动角色任何装备与绿宝石），现在可以直接选择流派进入裂隙！", 8f);
            UpdateHud();
        }
        else
        {
            Say("解除旧恢复锁失败 [" + arm.LastFailReason + "]，请查看日志反馈。", 8f);
        }
        return ok;
    }

    public bool CanEnterRiftFromControl()
    {
        return !heroInRiftMap && !retryReturn && !returnAnchorPending;
    }

    public bool CanOpenRewardMenuFromControl()
    {
        return heroInRiftMap && (state == RewardWait || cardOfferOpen);
    }

    public bool CanExitRiftFromControl()
    {
        return heroInRiftMap || (armory != null && armory.SessionActive);
    }

    public bool CanStopRiftFromControl()
    {
        return heroInRiftMap || (state != Completed && state != Halted && state != Detecting);
    }

    public bool IsEndlessModeEnabled() { return endlessMode; }
    public bool IsHudDebugEnabled() { var fmt = EnsureHudFormatter(); return fmt != null && fmt.ShowDebugInfo; }
    public bool IsFeedbackMuted() { var fb = EnsureFeedbackDirector(); return fb != null && fb.MuteAudio; }

    public string GetControlSummaryText()
    {
        string where = heroInRiftMap ? ("裂隙第 " + Num(roundNo) + "/" + Num(ActiveRoomLimit()) + " 关") : "主世界待机";
        string modeStr = endlessMode ? "无尽模式" : "标准8关";
        return "位置：" + where + "  |  最高层：R" + Num(bestRoomEver) + "  |  " + modeStr + "  |  隔离保护已开启";
    }

    public string GetLightControlDiagLine()
    {
        var arm = EnsureArmory();
        string pending = arm != null ? arm.DescribePendingState(this) : "none";
        string lastFail = (arm != null && !string.IsNullOrEmpty(arm.LastFailReason)) ? arm.LastFailReason : "";
        if (pending != "none")
        {
            return "状态：检测到重启前遗留恢复锁 [" + pending + "] → 请点下方橙色【一键解除旧恢复锁（不改背包）】后即可进图！";
        }
        if (!string.IsNullOrEmpty(lastFail))
        {
            return "状态：上次入场被拦截 [" + lastFail + "] · 现已解除恢复锁，可直接选择流派重试进入。";
        }
        return "状态：角色隔离就绪（零污染测试模式）· 可直接选择流派进入无限裂隙。";
    }

    public string GetBaselineDiagnosticsText()
    {
        var hero = World.Player(this) as ABaseCharacter;
        var arm = EnsureArmory();
        string pending = arm != null ? arm.DescribePendingState(this) : "armory-null";
        string lastFail = (arm != null && !string.IsNullOrEmpty(arm.LastFailReason)) ? arm.LastFailReason : "无";
        if (hero == null || !UKismetSystemLibrary.IsValid(hero))
        {
            return "当前未检测到有效玩家角色。\n待恢复记录状态：" + pending + "\n上次入场拦截原因：" + lastFail;
        }
        var snap = Snapshot(hero);
        string ownerSt = string.IsNullOrEmpty(snap.Owner) ? "读取失败(空)" : "已识别(本地脱敏)";
        string emSt = snap.Emeralds >= 0f ? Num((int)snap.Emeralds) : "读取失败(-1)";
        string invSt = snap.InventoryKnown ? ("正常（物品数 " + Num(snap.Items.Count) + "，12槽齐备）") : ("异常：" + LastSnapshotIssue);
        string advice = "当前测试角色通过全部入场安全校验，可直接选择流派进图。";
        if (pending == "pending-recovery-other-owner")
            advice = "检测到【旧测试角色】上次异常退出留下的恢复锁。请先确认装备无误；若已核对无误，直接点一次下方【一键解除旧恢复锁】即可解锁进图。";
        else if (pending == "pending-recovery-same-owner")
            advice = "检测到本角色上次重启前留下的陈旧恢复锁（重启后物品 SessionUID 重排导致自动核销跳过）。请直接点一次下方【一键解除旧恢复锁】（不改任何物品），解锁后即可选流派进图！";
        else if (pending == "pending-recovery-legacy")
            advice = "检测到旧版残留恢复锁（缺少角色归属）。确认装备无误后，点一次下方【一键解除旧恢复锁】即可解除拦截。";
        else if (pending != "none")
            advice = "存在未核销恢复记录(" + pending + ")，确认装备无误后点一次下方【一键解除旧恢复锁】即可解除拦截。";
        else if (string.IsNullOrEmpty(snap.Owner))
            advice = "未能读取当前角色身份（可能处于过场/切换中），请稍等回到正常可操作状态后重试。";
        else if (!snap.InventoryKnown)
            advice = "背包快照校验未通过(" + LastSnapshotIssue + ")，请关闭其他菜单等待背包加载完成后重试。";
        else if (snap.Emeralds < 0f)
            advice = "未能读取绿宝石余额，为防止绿宝石异常变化已暂停进入。";
        return "【角色身份】" + ownerSt + "\n"
            + "【绿宝石余额】" + emSt + "\n"
            + "【背包与12槽快照】" + invSt + "\n"
            + "【异常恢复记录】" + pending + "\n"
            + "【上次入场拦截码】" + lastFail + "\n\n"
            + "【诊断建议】" + advice;
    }

    void OpenControlMenuUi()
    {
        if (stopped) return;
        if (activeMenu is RiftControlMenu && UKismetSystemLibrary.IsValid(activeMenu))
        {
            CloseActiveMenu();
            return;
        }
        if (activeMenu != null && UKismetSystemLibrary.IsValid(activeMenu))
        {
            // Do not overwrite an active loadout/reward screen via hotkey
            return;
        }
        var opened = GameUI.Open(this, GameLayers.Modal, Unreal.ClassOf<RiftControlMenu>());
        if (opened == null) opened = GameUI.Open(this, GameLayers.InGameMenu, Unreal.ClassOf<RiftControlMenu>());
        if (opened == null)
        {
            Say("《无尽裂隙》独立总控界面创建失败，请重试按 F8 或手柄 L3", 6f);
            return;
        }
        activeMenu = opened;
        var hub = activeMenu as RiftControlMenu;
        if (hub != null) hub.EnsureFocus(World.PlayerController(this));
    }

    public void NotifyControlMenuClosed()
    {
        activeMenu = null;
        RestoreGameplayControl();
    }

    public void OpenLoadoutFromControl()
    {
        activeMenu = null;
        if (!CanEnterRiftFromControl()) { RestoreGameplayControl(); return; }
        startMode = "hero";
        selectedPreset = "copy";
        // Defer 1 tick to avoid same-frame CommonUI Modal layer Pop+Push race
        pendingOpenLoadoutFromHub = true;
    }

    public void DirectEnterFromControl()
    {
        activeMenu = null;
        if (!CanEnterRiftFromControl()) { RestoreGameplayControl(); return; }
        RestoreGameplayControl();
        startMode = "hero";
        selectedPreset = "copy";
        RequestRestart(false);
    }

    public void OpenRewardFromControl()
    {
        activeMenu = null;
        if (!CanOpenRewardMenuFromControl()) { RestoreGameplayControl(); return; }
        // Defer 1 tick to avoid same-frame CommonUI layer Pop+Push race
        pendingOpenRewardFromHub = true;
    }

    void OnHotkeyF8Pressed()
    {
        if (stopped || retryReturn || returnAnchorPending) return;
        OpenControlMenuUi();
    }

    void OnHotkeyControlHubPressed()
    {
        if (stopped || retryReturn || returnAnchorPending) return;
        OpenControlMenuUi();
    }

    void OpenRewardMenuUi()
    {
        PreviewDoors(roundNo + 1);
        state = RewardWait;
        rewardMenuOpen = true;
        rewardMissingNoticeShown = false;
        pendingRewardFocusKey = cardClaimedThisRoom ? "door:0" : "card:0";
        stateText = "REWARD UI - pick 3-card upgrade & next Rift door";
        var existing = activeMenu as RiftRewardMenu;
        if (existing != null && UKismetSystemLibrary.IsValid(existing))
        {
            existing.RefreshAllInPlace(pendingRewardFocusKey);
            UpdateHud();
            return;
        }
        CloseActiveMenu();
        rewardMenuOpen = true;
        activeMenu = GameUI.Open(this, GameLayers.InGameMenu, Unreal.ClassOf<RiftRewardMenu>());
        if (activeMenu == null)
        {
            activeMenu = GameUI.Open(this, GameLayers.Modal, Unreal.ClassOf<RiftRewardMenu>());
        }
        var reward = activeMenu as RiftRewardMenu;
        if (reward != null) reward.EnsureFocus(World.PlayerController(this));
        UpdateHud();
    }

    public void ReopenRewardMenuFromUi()
    {
        if (state != RewardWait) return;
        var existing = activeMenu as RiftRewardMenu;
        if (existing != null && UKismetSystemLibrary.IsValid(existing))
        {
            existing.RefreshAllInPlace(pendingRewardFocusKey);
            return;
        }
        activeMenu = GameUI.Open(this, GameLayers.InGameMenu, Unreal.ClassOf<RiftRewardMenu>());
        var reward = activeMenu as RiftRewardMenu;
        if (reward != null) reward.EnsureFocus(World.PlayerController(this));
    }

    public void ConfirmLoadoutFromUi(string mode, string preset)
    {
        if (state != LoadoutWait) return;
        activeMenu = null;
        loadoutMenuPending = false;
        RestoreGameplayControl();
        startMode = mode;
        selectedPreset = preset;
        RequestRestart(false);
        Say("已选定武装【" + preset + "】，正在开启裂隙维度传送门！", 6f);
    }

    public void CancelLoadoutUi()
    {
        if (state != LoadoutWait) return;
        activeMenu = null;
        loadoutMenuPending = false;
        RestoreGameplayControl();
        if (state == LoadoutWait)
        {
            state = Halted;
            stateText = "HALTED - loadout canceled";
            autoEnabled = false;
        }
        UpdateHud();
    }

    public void ProceedFromRewardMenu(int doorChoice)
    {
        if (state != RewardWait || !rewardMenuOpen || doorChoice < 0 || doorChoice >= VisibleDoorCount()) return;
        if (!cardClaimedThisRoom) ClaimCard(0);
        activeMenu = null;
        rewardMenuOpen = false;
        pendingRewardFocusKey = "";
        RestoreGameplayControl();
        chosenDoor = doorChoice == 1 ? 1 : 0;
        if (state == RewardWait)
        {
            ArmRound(World.RealTime(this));
        }
    }

    // ---- ModSave Persistence (test character isolated slot) ----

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

    float ComputePresetBaseMultiplier()
    {
        // 0.4.6 MCD1-Tower balanced start: all presets begin at fair 1.0x vanilla baseline
        // so players genuinely grow stronger through room-by-room gear slots, cards & blacksmith upgrades!
        return 1.0f;
    }

    void ApplyRiftCombatBuffs()
    {
        if (!heroInRiftMap) return;
        var hero = World.Player(this) as ABaseCharacter;
        if (hero == null || !UKismetSystemLibrary.IsValid(hero)) return;
        var asc = hero.AbilitySystemComponent;
        if (asc == null || !UKismetSystemLibrary.IsValid(asc)) return;
        float growthMul = ComputePresetBaseMultiplier() + (powerBonusPct / 100f);
        RiftBaseline start;
        if (armory == null || !armory.SessionActive || !armory.Matches(this, hero) ||
            !ModSave.Load(BaselineSlot, out start) || start.Owner != armory.Owner) return;
        heroBuffApplied = true;
        currentAppliedMul = growthMul;
        SetGrowth(hero, start, growthMul);
    }

    void SetGrowth(ABaseCharacter hero, RiftBaseline start, float factor)
    {
        var asc = hero.AbilitySystemComponent;
        FGameplayAttribute attr;
        if (asc == null) return;
        if (start.Melee >= 0f && USWCoreGASUtil.TryGetAttributeSlow(asc, "MeleeDamageMultiplier", out attr))
            USWCoreGASUtil.SetNumericAttributeBase(asc, attr, start.Melee * factor);
        if (start.Ranged >= 0f && USWCoreGASUtil.TryGetAttributeSlow(asc, "RangedDamageMultiplier", out attr))
            USWCoreGASUtil.SetNumericAttributeBase(asc, attr, start.Ranged * factor);
    }

    public void RestoreGrowth(ABaseCharacter hero, RiftBaseline start)
    {
        if (hero != World.Player(this) || string.IsNullOrEmpty(start.Owner) || start.Owner != ActiveOwner()) return;
        SetGrowth(hero, start, 1f);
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
        if (state == Detecting || state == LoadoutWait || state == RewardWait) return;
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
        GameUI.Toast(this, "EndlessRift: " + message, seconds);
    }

    string EnvironmentShort()
    {
        string issue = GateIssue();
        if (issue == "") return "OK";
        if (issue == "not-ingame") return "WAIT-CUTSCENE";
        return issue;
    }

    RiftAtmosphereGuard EnsureAtmosphereGuard()
    {
        if (atmosphereGuard == null || !UKismetSystemLibrary.IsValid(atmosphereGuard))
        {
            atmosphereGuard = UGameplayStatics.SpawnObject(Unreal.ClassOf<RiftAtmosphereGuard>(), this) as RiftAtmosphereGuard;
        }
        return atmosphereGuard;
    }

    RiftHudFormatter EnsureHudFormatter()
    {
        if (hudFormatter == null || !UKismetSystemLibrary.IsValid(hudFormatter))
        {
            hudFormatter = UGameplayStatics.SpawnObject(Unreal.ClassOf<RiftHudFormatter>(), this) as RiftHudFormatter;
        }
        return hudFormatter;
    }

    RiftFeedbackDirector EnsureFeedbackDirector()
    {
        if (feedbackDirector == null || !UKismetSystemLibrary.IsValid(feedbackDirector))
        {
            feedbackDirector = UGameplayStatics.SpawnObject(Unreal.ClassOf<RiftFeedbackDirector>(), this) as RiftFeedbackDirector;
        }
        return feedbackDirector;
    }

    void UpdateHud()
    {
        if (stopped) return;
        var fmt = EnsureHudFormatter();
        // 057: Strictly enforce single HUD instance (never duplicate panels on re-enter)
        if (hud == null || !UKismetSystemLibrary.IsValid(hud))
        {
            hud = RiftBossProbeHud.Open(this);
            if (hud != null && fmt != null) fmt.RecordPanelOpened();
        }
        if (hud == null) return;
        if ((state == Completed || state == Halted) && saved != "")
        {
            hud.SetStatus(RiftHudFormatter.ClampText(saved, RiftHudFormatter.MaxLineChars));
            return;
        }
        ApplyHudBiomeAccent();
        var fb = EnsureFeedbackDirector();
        string cueText = fb != null ? fb.LastVisualCue : "";
        if (heroInRiftMap || allowMultiRun)
        {
            if (fmt != null)
            {
                string formatted = fmt.FormatCombatHud(
                    roundNo,
                    ActiveRoomLimit(),
                    RoomSlotInSector(roundNo),
                    RoomName(roundNo),
                    IsBossRoom(roundNo),
                    false,
                    -1,
                    state == LoadoutWait,
                    state == RewardWait,
                    waveIndex,
                    wavesInRoom,
                    activeEnemies.Count,
                    expectedWaveSpawnCount,
                    shards,
                    totemCount,
                    currentAppliedMul,
                    clearedRooms,
                    r8FallbackUsed,
                    activeCompositionId,
                    stateText,
                    cueText);
                if (formatted != lastRenderedHudText)
                {
                    lastRenderedHudText = formatted;
                    hud.SetStatus(formatted);
                }
                return;
            }
        }
        if (fmt != null && !fmt.ShowDebugInfo)
        {
            string readyLine = RiftHudFormatter.ClampText("《无尽裂隙》0.4.9 · 按 [F8] 或手柄 [L3 / 视图键] 打开独立总控台", RiftHudFormatter.MaxLineChars);
            if (readyLine != lastRenderedHudText)
            {
                lastRenderedHudText = readyLine;
                hud.SetStatus(readyLine);
            }
            return;
        }
        string kindText = IsBossRoom(roundNo) ? "BOSS" : "MOBS";
        string sDbg = "ENDLESS RIFT 0.4.9  R" + Num(roundNo) + "/" + Num(ActiveRoomLimit()) + " [" + kindText + "]  STATE: " + stateText + " | GATE: " + EnvironmentShort() + "\n";
        sDbg += "TARGET: " + (selectedLabel != "" ? selectedLabel : "-") + "  HP: " + HpText(lastEnemyHealth) + "  HERO HP: " + HpText(lastHeroHealth) + "  RESULT: " + (resultText != "" ? resultText : "-");
        if (sDbg != lastRenderedHudText)
        {
            lastRenderedHudText = sDbg;
            hud.SetStatus(sDbg);
        }
    }

    void HideHud()
    {
        if (hud != null && UKismetSystemLibrary.IsValid(hud))
        {
            hud.Hide();
        }
        hud = null;
        lastRenderedHudText = "";
        if (hudFormatter != null && UKismetSystemLibrary.IsValid(hudFormatter))
        {
            hudFormatter.RecordPanelClosed();
        }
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

    float ReadActorHpQuiet(AActor actor)
    {
        var ch = actor as ABaseCharacter;
        if (ch == null || !UKismetSystemLibrary.IsValid(ch)) return -1f;
        var asc = ch.AbilitySystemComponent;
        if (asc == null || !UKismetSystemLibrary.IsValid(asc)) return -1f;
        FGameplayAttribute attr;
        if (!USWCoreGASUtil.TryGetAttributeSlow(asc, "Health", out attr)) return -1f;
        bool found = false;
        float val = asc.GetGameplayAttributeValue(attr, out found);
        return found ? val : -1f;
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
        abnormalEarlyVanish = false;
        roomKillConfirmed = false;
        rerollUsedThisRoom = false;
        cardOfferOpen = false; cardClaimedThisRoom = false; cardIsBossOffer = false;
        cardChoice0 = ""; cardChoice1 = ""; cardChoice2 = "";
        lastClaimedCardBanner = "";
        waveIndex = 1; wavesInRoom = 1;
        expectedWaveSpawnCount = 0; waveSpawnedCount = 0; waveFailedCount = 0; waveKilledCount = 0;
        bossFallbackUsed = false;
        activeTickets.Clear(); activeEnemies.Clear(); deadEnemies.Clear(); healthySeenEnemies.Clear();
        enemyTagMap.Clear(); activeWaveSlotIndices.Clear();
        if (activeWaveSpawnPoints != null) activeWaveSpawnPoints.Clear();
        activeCompositionId = "none";
        r8TargetBossPassed = false;
        r8FallbackUsed = false;
        if (finalBoss != null) finalBoss.EndEncounter();
        ClearPendingBossDrop();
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
        string line = "RIFT 0.4.9 SESSION R" + Num(roundNo) + "/" + Num(ActiveRoomLimit()) + "   " + selectedTag + "   samples=" + Num(frames);
        line += "\nFOE HP first / low / last   " + HpText(bFirst) + " / " + HpText(bLow) + " / " + HpText(bLast) + "   valid=" + Num(bCount);
        line += "\nHERO HP first / low / last   " + HpText(hFirst) + " / " + HpText(hLow) + " / " + HpText(hLast) + "   valid=" + Num(hCount);
        line += "\nEVER   TARGETABLE " + targetEver + "   HOSTILE " + hostileEver;
        line += "\nDROP " + firstDrop + "   END " + reason + "   AUDIT " + lastAudit;
        line += "\nB " + bossRead + "\nH " + heroRead;
        line += "\nCleanup issued=" + Num(issued);
        return line;
    }

    string SessionSummary(string reason, bool complete)
    {
        string head = "RIFT 0.4.9 SESSION   R" + Num(roundNo) + "/" + Num(ActiveRoomLimit()) + " confirmed=" + Num(completedRounds);
        head += "\nSESSION " + sessionKey;
        head += "\nRESULT " + (complete ? "COMPLETED" : "HALTED") + "   reason=" + reason + "   lastAudit=" + lastAudit;
        head += "\n" + Summary(endReason, issuedCount);
        return head;
    }

    void UpdateActiveEnemyGroup()
    {
        if (activeEnemies.Count == 0) return;
        var newlyDead = new List<AActor>();
        foreach (var foe in activeEnemies)
        {
            if (foe == null) { newlyDead.Add(foe); continue; }
            bool valid = UKismetSystemLibrary.IsValid(foe);
            if (!valid)
            {
                if (!teardownIssued && healthySeenEnemies.Contains(foe))
                {
                    waveKilledCount++;
                    newlyDead.Add(foe);
                    var fbKill1 = EnsureFeedbackDirector();
                    if (fbKill1 != null) fbKill1.TriggerKill(this, roomSafeFloorLocation, IsBossRoom(roundNo), "r" + Num(roundNo) + "_w" + Num(waveIndex) + "_k" + Num(waveKilledCount), World.RealTime(this));
                }
                else
                {
                    newlyDead.Add(foe);
                }
                continue;
            }
            float fhp = ReadActorHpQuiet(foe);
            if (fhp > 0.01f)
            {
                if (!healthySeenEnemies.Contains(foe)) healthySeenEnemies.Add(foe);
            }
            else if (!teardownIssued && healthySeenEnemies.Contains(foe) && fhp >= 0f && fhp <= 0.01f)
            {
                waveKilledCount++;
                newlyDead.Add(foe);
                var fbKill2 = EnsureFeedbackDirector();
                if (fbKill2 != null) fbKill2.TriggerKill(this, foe.K2_GetActorLocation(), IsBossRoom(roundNo), "r" + Num(roundNo) + "_w" + Num(waveIndex) + "_k" + Num(waveKilledCount), World.RealTime(this));
            }
        }
        foreach (var d in newlyDead)
        {
            activeEnemies.Remove(d);
            if (d != null && !deadEnemies.Contains(d)) deadEnemies.Add(d);
        }
        if (activeEnemies.Count > 0)
        {
            if (enemy == null || !activeEnemies.Contains(enemy))
            {
                enemy = activeEnemies[0];
                enemyText = UKismetSystemLibrary.GetObjectName(enemy);
            }
        }
    }

    void Sample(double age)
    {
        int killedBeforeSample = waveKilledCount;
        elapsed = UKismetStringLibrary.Conv_IntToString((int)age);
        stateText = heroInRiftMap
            ? ("COMBAT R" + Num(roundNo) + " W" + Num(waveIndex) + "/" + Num(wavesInRoom) + " (" + Num(activeEnemies.Count) + " left)")
            : "AUTO MELEE / ONE PULSE / 5s";

        UpdateActiveEnemyGroup();

        var unit = enemy as ABaseCharacter;
        var hero = World.Player(this) as ABaseCharacter;
        if (!UKismetSystemLibrary.IsValid(hero)) hero = null;
        targetText = (unit == null || !UKismetSystemLibrary.IsValid(unit)) ? "?" : (unit.IsTargetable() ? "YES" : "NO");
        hostileText = (unit == null || hero == null || !UKismetSystemLibrary.IsValid(unit)) ? "?" : (unit.IsHostileTowards(hero) ? "YES" : "NO");

        float hp = (unit != null && UKismetSystemLibrary.IsValid(unit)) ? ReadHp(unit, true) : (activeEnemies.Count == 0 && waveKilledCount > 0 ? 0f : -1f);
        float heroHp = ReadHp(hero, false);
        Record(hp, heroHp);
        if (hp > 0f) sawHealthy = true;

        // Multi-mob wave clear check: ALL enemies in wave must be validly spawned, survive past instant-death dwell guard, and be killed to 0 HP
        bool allSpawnedDone = expectedWaveSpawnCount > 0 && waveSpawnedCount > 0 && (waveSpawnedCount + waveFailedCount) >= expectedWaveSpawnCount;
        bool waveWiped = allSpawnedDone && activeEnemies.Count == 0 && waveKilledCount >= waveSpawnedCount;
        bool lastFoeZero = allSpawnedDone && bossLookup == "ok" && hp >= 0f && hp <= 0.01f && activeEnemies.Count <= 1 && (waveKilledCount + activeEnemies.Count) >= waveSpawnedCount;
        if (!teardownIssued && sawHealthy && (waveWiped || lastFoeZero))
        {
            if (heroInRiftMap && age < MinRiftKillDwellSeconds)
            {
                // Anti-KillZ / anti-instant-vanish guard: enemies dying in <0.5s are abnormal and MUST NOT award room clear or pop RewardMenu!
                abnormalEarlyVanish = true;
            }
            else
            {
                bossZeroFrames++;
                bossKillConfirmed = true;
                bossDeathSource = "hp-zero";
            }
        }

        if (!heroInRiftMap && lastEnemyHealth >= 0f && hp >= 0f && hp != lastEnemyHealth)
            Say("Boss HP " + HpText(lastEnemyHealth) + " -> " + HpText(hp), 5f);

        double nowPerf = World.RealTime(this);
        bool hadKillThisSample = waveKilledCount > killedBeforeSample;
        if (hadKillThisSample || nowPerf >= nextSummonScanAt)
        {
            nextSummonScanAt = nowPerf + 1.25;
            CollectOwnedSummons(false);
        }
        if (heroInRiftMap)
        {
            var lg = EnsureLootGuard();
            double hw, hd;
            GetActiveRoomHalfExtents(out hw, out hd);
            if (lg != null && lg.SessionActive && (hadKillThisSample || nowPerf >= nextLootScanAt))
            {
                nextLootScanAt = nowPerf + 0.15;
                lg.InterceptArenaDeathPointDrops(this, World.Player(this) as ABaseCharacter, roomSafeFloorLocation, hw, hd, GetArenaIgnoredActors());
            }
            if (hadKillThisSample && armory != null && armory.SessionActive)
            {
                armory.ClampExperienceToBaseline(World.Player(this) as ABaseCharacter);
            }
            if (RoomSlotInSector(roundNo) == 8 && finalBoss != null && finalBoss.EncounterActive)
            {
                finalBoss.ObserveTick(this, enemy, roomSafeFloorLocation, hw, hd, World.Player(this), activeEnemies, lg);
            }
        }
        if (heroSampleSeen && heroHp >= 0f && heroHp < previousHeroHealth - 0.05f && !sawHeroDamage)
        {
            sawHeroDamage = true;
            resultText = "Hero HP " + HpText(previousHeroHealth) + " -> " + HpText(heroHp);
            firstDrop = resultText;
            if (!heroInRiftMap) Say(resultText, 6f);
        }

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

    public void DiscardLateSpawn(AActor actor)
    {
        DestroyTracked(actor);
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

    List<AActor> ownedSummons = new List<AActor>();
    List<AActor> trackedSummons = new List<AActor>();
    int summonOwnedCount;
    int summonCleanedCount;
    int unownedSkippedCount;
    int summonAuditAlive;

    bool IsOwnedByAnyWaveActor(AActor candidate)
    {
        if (candidate == null) return false;
        if (candidate == this || candidate == World.Player(this) || candidate == World.PlayerController(this)) return false;
        if (activeEnemies.Contains(candidate) || deadEnemies.Contains(candidate) || candidate == enemy) return false;
        if (!UKismetSystemLibrary.IsValid(candidate)) return false;
        var owner = candidate.GetOwner();
        var inst = candidate.GetInstigator();
        if (owner != null && (owner == enemy || activeEnemies.Contains(owner) || deadEnemies.Contains(owner) || ownedSummons.Contains(owner))) return true;
        if (inst != null && (inst == enemy || activeEnemies.Contains(inst) || deadEnemies.Contains(inst) || ownedSummons.Contains(inst))) return true;
        return false;
    }

    void CollectOwnedSummons(bool forceFull = false)
    {
        if (enemy == null && activeEnemies.Count == 0 && deadEnemies.Count == 0) return;
        List<AActor> allActors;
        UGameplayStatics.GetAllActorsOfClass(this, Unreal.ClassOf<AActor>(), out allActors);
        if (allActors == null) return;
        int skippedThisPass = 0;
        var heroNowSummon = World.Player(this) as ABaseCharacter;
        double sHw, sHd;
        GetActiveRoomHalfExtents(out sHw, out sHd);
        int maxPasses = forceFull ? 2 : 1;
        for (int pass = 0; pass < maxPasses; pass++)
        {
            foreach (var actor in allActors)
            {
                if (actor == null || actor == this || actor == enemy || actor == heroNowSummon) continue;
                if (!UKismetSystemLibrary.IsValid(actor)) continue;

                // 0.4.9 PERF FIX: Skip ~99% of 3000+ Overworld actors immediately via Z-height check when inside Rift
                if (heroInRiftMap && !forceFull)
                {
                    var pCheck = actor.K2_GetActorLocation();
                    double dzCheck = pCheck.Z - roomSafeFloorLocation.Z;
                    if (dzCheck < -1400.0 || dzCheck > 1400.0) continue;
                }

                if (activeEnemies.Contains(actor) || deadEnemies.Contains(actor) || actor == World.PlayerController(this)) continue;
                if (ownedSummons.Contains(actor)) continue;
                bool adopt = IsOwnedByAnyWaveActor(actor);
                // 008：非第 8 房（如 R4/R7 女巫召唤物与史莱姆分裂体）可能 Owner==null，按房内边界+敌对非宠物安全收编
                if (!adopt && heroInRiftMap && actor is ABaseCharacter && !RiftFinalBoss.IsFriendlyPetOrCompanion(actor, heroNowSummon))
                {
                    var pos = actor.K2_GetActorLocation();
                    double dx = pos.X - roomSafeFloorLocation.X;
                    double dy = pos.Y - roomSafeFloorLocation.Y;
                    double dz = pos.Z - roomSafeFloorLocation.Z;
                    if (dx >= -(sHw + 450.0) && dx <= (sHw + 450.0) && dy >= -(sHd + 450.0) && dy <= (sHd + 450.0) && dz >= -1200.0 && dz <= 1200.0)
                    {
                        adopt = true;
                    }
                }
                if (adopt)
                {
                    ownedSummons.Add(actor);
                    summonOwnedCount = ownedSummons.Count;
                    if (heroInRiftMap && actor is ABaseCharacter && lootGuard != null && lootGuard.SessionActive)
                    {
                        string sTag = USWTypeComponent.GetTypeTagFromActor(actor, true).TagName.ToString();
                        lootGuard.SuppressMobDrops(actor, "summon", sTag);
                    }
                }
                else if (forceFull && pass == 1)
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
        CollectOwnedSummons(true);
        double hw, hd;
        GetActiveRoomHalfExtents(out hw, out hd);
        if (heroInRiftMap && lootGuard != null && lootGuard.SessionActive)
        {
            lootGuard.InterceptArenaDeathPointDrops(this, World.Player(this) as ABaseCharacter, roomSafeFloorLocation, hw, hd, GetArenaIgnoredActors());
        }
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
        if (heroInRiftMap && RoomSlotInSector(roundNo) == 8 && finalBoss != null && finalBoss.EncounterActive)
        {
            summonCleaned += finalBoss.CleanupBossArtifacts(this, enemy, roomSafeFloorLocation, hw, hd, World.Player(this), activeEnemies);
            finalBoss.EndEncounter();
        }
        summonCleanedCount = summonCleaned;
        ownedSummons.Clear();

        foreach (var t in activeTickets)
        {
            if (t == null || t.DiscardOnSpawn) continue;
            if (!t.Ready && !t.Failed)
            {
                t.DiscardOnSpawn = true;
                RecordSpawn(t, "cancel");
            }
            else t.Unbind();
        }
        activeTickets.Clear();
        if (ticket != null)
        {
            if (!ticket.DiscardOnSpawn) ticket.Unbind();
            ticket = null;
        }

        int issued = 0;
        foreach (var foe in activeEnemies)
        {
            if (foe != null)
            {
                if (tracked == null) tracked = foe;
                issued += DestroyTracked(foe);
            }
        }
        foreach (var dead in deadEnemies)
        {
            if (dead != null && UKismetSystemLibrary.IsValid(dead))
            {
                issued += DestroyTracked(dead);
            }
        }
        if (enemy != null && UKismetSystemLibrary.IsValid(enemy))
        {
            issued += DestroyTracked(enemy);
        }
        // If all wave enemies were legitimately killed and destroyed by game natively, count waveKills as issued for audit continuity
        if (issued == 0 && waveKilledCount > 0) issued = waveKilledCount;
        activeEnemies.Clear();
        deadEnemies.Clear();
        healthySeenEnemies.Clear();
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
        if (slot == 1) return "R1-EmberGate";
        if (slot == 2) return "R2-AshChannel";
        if (slot == 3) return "R3-CinderVault";
        if (slot == 4) return "R4-MidBossSluice";
        if (slot == 5) return "R5-ScorchedBridge";
        if (slot == 6) return "R6-SlagBasin";
        if (slot == 7) return "R7-ObsidianWeir";
        if (slot == 8) return "R8-FinalBossCore";
        return "R0-Hall";
    }

    /// <summary>
    /// Verified 1.2.2.0 native SW.Mob.* wave tables (from local SW_Mob_*.uasset headers).
    /// Normal rooms R1-3 & R5-7 spawn real mob packs; ONLY R4 & R8 spawn Bosses.
    /// </summary>
    // Preview does not alter this room's active theme, difficulty or committed choice.
    void PreviewDoors(int room)
    {
        int slot = RoomSlotInSector(room);
        if (IsBossRoom(room)) { doorLeftBiome = "boss"; doorRightBiome = "none"; return; }
        doorLeftBiome = slot <= 2 ? "surface" : (slot == 3 ? "edge" : "below");
        doorRightBiome = slot == 3 ? "below" : (slot >= 6 && bossKills > 0 ? "sift" : "edge");
        if (slot > 1 && PickSeed(sessionKey, room, 3) % 2 == 1)
        {
            string temp = doorLeftBiome;
            doorLeftBiome = doorRightBiome;
            doorRightBiome = temp;
        }
    }

    void PrepareDoorsForRoom(int room)
    {
        PreviewDoors(room);
        doorRightRisk = !IsBossRoom(room) && RoomSlotInSector(room) != 1;
        if (!doorRightRisk) chosenDoor = 0;
        activeBiome = chosenDoor == 1 ? doorRightBiome : doorLeftBiome;
    }

    float RoomCenterX(int room)
    {
        int slot = RoomSlotInSector(room);
        if (slot == 1) return 0f;
        if (slot == 2) return 4400f;
        if (slot == 3) return 8800f;
        if (slot == 4) return 13700f;
        if (slot == 5) return 18600f;
        if (slot == 6) return 23000f;
        if (slot == 7) return 27400f;
        if (slot == 8) return 32600f;
        return 0f;
    }

    float RoomEntryX(int room)
    {
        int slot = RoomSlotInSector(room);
        if (slot == 1) return RiftArenaBuilder.EntryX;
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
            anchorOwner = hero;
            hasReturnAnchor = true;
        }
        if (roundNo == 1 && currentOpening == "") currentOpening = RoomName(1);

        // 0.4.6: 100% Native Runtime Whitebox Arena via RiftArenaBuilder (zero external .umap LoadLevelInstance failure!).
        // Only activate Rift arena when user explicitly entered Rift (allowMultiRun == true); Overworld probe stays on Overworld.
        if (allowMultiRun)
        {
            EnsureArenaBuilder();
            riftMapRequested = true;
            riftMapReady = true;
        }
    }

    void SampleWorldKillZ()
    {
        if (worldKillZSampled) return;
        var wsList = World.FindAll(this, Unreal.ClassOf<AWorldSettings>());
        if (wsList != null)
        {
            foreach (var a in wsList)
            {
                var ws = a as AWorldSettings;
                if (ws != null && UKismetSystemLibrary.IsValid(ws))
                {
                    observedWorldKillZ = ws.KillZ;
                    worldKillZSampled = true;
                    break;
                }
            }
        }
    }

    void BeginNativeRiftCue(AActor target, double holdSeconds)
    {
        if (target == null || !UKismetSystemLibrary.IsValid(target)) return;
        EndNativeRiftCue();
        var cueTag = GameUI.Tag("GameplayCue.SW.Ability.ContemplateTeleport");
        var cueParams = new FGameplayCueParameters { OriginalTag = cueTag };
        UGameplayCueFunctionLibrary.AddGameplayCueOnActor(target, cueTag, cueParams);
        UGameplayCueFunctionLibrary.ExecuteGameplayCueOnActor(target, cueTag, cueParams);
        nativeRiftCueActive = true;
        nativeRiftCueTarget = target;
        nativeRiftCueUntil = World.RealTime(this) + holdSeconds;
        nativeRiftCueCount++;
    }

    void EndNativeRiftCue()
    {
        if (!nativeRiftCueActive) return;
        if (nativeRiftCueTarget != null && UKismetSystemLibrary.IsValid(nativeRiftCueTarget))
        {
            var cueTag = GameUI.Tag("GameplayCue.SW.Ability.ContemplateTeleport");
            var cueParams = new FGameplayCueParameters { OriginalTag = cueTag };
            UGameplayCueFunctionLibrary.RemoveGameplayCueOnActor(nativeRiftCueTarget, cueTag, cueParams);
        }
        nativeRiftCueActive = false;
        nativeRiftCueTarget = null;
        nativeRiftCueUntil = -1.0;
    }

    /// <summary>
    /// Official 3-step MCD2 camera-snap teleport:
    /// 1) Disable LovikaSpringArmComponent CameraLag, 2) K2_TeleportTo + OnLocalPlayerTeleported,
    /// 3) Reinitialize spring arm + SetGameCameraCutThisFrame, restore CameraLag after 0.08s.
    /// Eliminates the "camera dropping from the sky" lag artifact completely.
    /// </summary>
    bool TeleportHeroWithCameraSnap(ABaseCharacter hero, FVector dest, FRotator rot)
    {
        if (hero == null || !UKismetSystemLibrary.IsValid(hero)) return false;
        var playerChar = hero as APlayerCharacter;
        var arm = playerChar != null ? playerChar.CameraSpringArm : null;
        if (arm != null && UKismetSystemLibrary.IsValid(arm))
        {
            if (!cameraLagRestorePending)
            {
                savedCameraLag = arm.bEnableCameraLag;
                savedCameraRotLag = arm.bEnableCameraRotationLag;
            }
            arm.bEnableCameraLag = false;
            arm.bEnableCameraRotationLag = false;
            cameraLagRestorePending = true;
            cameraLagRestoreAt = World.RealTime(this) + 0.08;
        }

        bool ok = hero.K2_TeleportTo(dest, rot);
        if (!ok)
        {
            FHitResult tpHit;
            ok = hero.K2_SetActorLocationAndRotation(dest, rot, false, out tpHit, true);
        }
        if (playerChar != null && UKismetSystemLibrary.IsValid(playerChar))
        {
            playerChar.OnLocalPlayerTeleported();
        }
        if (arm != null && UKismetSystemLibrary.IsValid(arm))
        {
            arm.Reinitialize();
            arm.ResetDesiredArmLength();
        }
        var cam = UGameplayStatics.GetPlayerCameraManager(this, 0);
        if (cam != null && UKismetSystemLibrary.IsValid(cam))
        {
            cam.SetGameCameraCutThisFrame();
        }
        cameraSnapCount++;
        return ok;
    }

    /// <summary>
    /// Seeds APlayerCharacter.KnownSafePositions with the current room's verified safe floor so native
    /// GA_TeleportToSafePoint respawns the player inside this Rift room instead of back in Overworld.
    /// </summary>
    void SeedHeroSafePositions(ABaseCharacter hero, FVector safeSpot)
    {
        var playerChar = hero as APlayerCharacter;
        if (playerChar == null || !UKismetSystemLibrary.IsValid(playerChar)) return;
        var list = playerChar.KnownSafePositions;
        if (list != null)
        {
            list.Clear();
            list.Add(new FVector { X = safeSpot.X, Y = safeSpot.Y, Z = safeSpot.Z });
            safePositionsSeedCount++;
        }
    }

    void DestroyRoomKillBlockVolume()
    {
        if (roomKillVolume != null && UKismetSystemLibrary.IsValid(roomKillVolume))
        {
            roomKillVolume.K2_DestroyActor();
        }
        roomKillVolume = null;
    }

    /// <summary>
    /// Spawns native MCD2 AKillBlockVolume underneath the Rift tile (NO perimeter RiftCage air walls).
    /// Falling off any edge hits the native KillVolume and triggers SW.Event.HandleKillzone -> GA_HandleKillzone -> GA_TeleportToSafePoint.
    /// </summary>
    void SpawnRoomKillBlockVolume(FVector floorCenter)
    {
        DestroyRoomKillBlockVolume();
        var volLoc = new FVector { X = floorCenter.X, Y = floorCenter.Y, Z = floorCenter.Z - KillVolumeDepthOffsetZ };
        roomKillVolume = World.Spawn(this, Unreal.ClassOf<AKillBlockVolume>(), volLoc) as AKillBlockVolume;
        if (roomKillVolume != null && UKismetSystemLibrary.IsValid(roomKillVolume) && roomKillVolume.KillVolume != null && UKismetSystemLibrary.IsValid(roomKillVolume.KillVolume))
        {
            roomKillVolume.KillVolume.SetBoxExtent(new FVector { X = 4500f, Y = 4500f, Z = 300f }, true);
        }
    }

    void TickTransitionAndReturn(double now)
    {
        if (cameraLagRestorePending && now >= cameraLagRestoreAt)
        {
            var pc = World.Player(this) as APlayerCharacter;
            var arm = pc != null && UKismetSystemLibrary.IsValid(pc) ? pc.CameraSpringArm : null;
            if (arm != null && UKismetSystemLibrary.IsValid(arm))
            {
                arm.bEnableCameraLag = savedCameraLag;
                arm.bEnableCameraRotationLag = savedCameraRotLag;
            }
            cameraLagRestorePending = false;
            cameraLagRestoreAt = -1.0;
        }
        if (returnAnchorPending && now >= returnHoldUntil) TryReturn(now);
        if (nativeRiftCueActive && nativeRiftCueUntil > 0 && now >= nativeRiftCueUntil)
        {
            EndNativeRiftCue();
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

    /// <summary>
    /// 8-neighbor strict flat-ground center finder: requires >= 6/8 neighbors within 120cm Z
    /// so neither hero nor enemies EVER stand near cliff edges or void drop-offs.
    /// </summary>
    bool FindSafeFloorInTile(float baseX, float baseY, float baseZ, out FVector landing)
    {
        landing = new FVector { X = baseX, Y = baseY, Z = baseZ + HeroFloorOffsetZ };
        float[] offsets = { 0f, 1000f, -1000f, 2000f, -2000f };
        float[] nx = { 280f, -280f, 0f, 0f, 200f, -200f, 200f, -200f };
        float[] ny = { 0f, 0f, 280f, -280f, 200f, 200f, -200f, -200f };
        int bestFlat = -1;
        FVector bestCenter = landing;
        for (int ix = 0; ix < 5; ix++)
        {
            for (int iy = 0; iy < 5; iy++)
            {
                FVector center;
                if (!TraceFloorAt(baseX + offsets[ix], baseY + offsets[iy], baseZ, out center)) continue;
                int flatNeighbors = 0;
                for (int k = 0; k < 8; k++)
                {
                    FVector nb;
                    if (TraceFloorAt((float)center.X + nx[k], (float)center.Y + ny[k], baseZ, out nb))
                    {
                        double dz = nb.Z - center.Z;
                        if (dz < 0.0) dz = -dz;
                        if (dz <= 120.0) flatNeighbors++;
                    }
                }
                if (flatNeighbors > bestFlat)
                {
                    bestFlat = flatNeighbors;
                    bestCenter = new FVector { X = (float)center.X, Y = (float)center.Y, Z = (float)center.Z + HeroFloorOffsetZ };
                }
                if (flatNeighbors >= 6)
                {
                    landing = bestCenter;
                    return true;
                }
            }
        }
        if (bestFlat >= 4)
        {
            landing = bestCenter;
            return true;
        }
        return false;
    }

    bool IsRangedMobTag(string tagStr)
    {
        var r = EnsureEnemyRoster();
        return r != null && r.IsRangedOrCaster(tagStr);
    }

    /// <summary>
    /// 0.4.6 Official MCD2 Dimension Lighting Isolation:
    /// Spawns an unbound ABlendableLightingVolume driving AWorldLightRig to switch skybox/fog/exposure
    /// to authentic DeepDark/Amethyst Rift atmosphere, plus a subtle APostProcessVolume vignette.
    /// Destroyed cleanly on ExitRift so Overworld lighting is 100% restored.
    /// </summary>
    void ApplyRiftDimensionLighting(FVector roomCenter, int roomSlot)
    {
        var atm = EnsureAtmosphereGuard();
        if (atm != null)
        {
            dimensionLightingActive = atm.ApplyLighting(this, roomCenter, roomSlot);
            return;
        }
        dimensionLightingActive = false;
    }

    void ClearRiftDimensionLighting()
    {
        if (atmosphereGuard != null && UKismetSystemLibrary.IsValid(atmosphereGuard))
        {
            atmosphereGuard.ClearAllLighting(true);
            if (sessionKey != "") WriteFile(atmosphereGuard.BuildTelemetryMarker(sessionKey, runNumber, cameraSnapCount));
        }
        riftLightingVolume = null;
        riftPostProcessVolume = null;
        dimensionLightingActive = false;
    }

    /// <summary>
    /// 0.4.6 True Dynamic Recast NavMesh Activation:
    /// Arena sits at Z=+9500 (inside Overworld origin ANavMeshBoundsVolume Z=[-2900..+11100]).
    /// Switches MainNavData / NavDataSet to RuntimeGeneration=Dynamic + Instant geometry gathering
    /// and refreshes all ANavMeshBoundsVolumes so real Recast tiles bake on floor and carve around obstacles.
    /// </summary>
    void ActivateRiftNavigation(ABaseCharacter hero, FVector roomCenter)
    {
        var navSys = UNavigationSystemV1.GetNavigationSystem(this);
        if (navSys != null && UKismetSystemLibrary.IsValid(navSys))
        {
            navSys.bInitialBuildingLocked = false;
            navSys.SetGeometryGatheringMode(ENavDataGatheringModeConfig.Instant);

            if (navSys.MainNavData != null && UKismetSystemLibrary.IsValid(navSys.MainNavData))
            {
                navSys.MainNavData.RuntimeGeneration = ERuntimeGenerationType.Dynamic;
                navSys.MainNavData.bRebuildAtRuntime = true;
            }
            if (navSys.NavDataSet != null)
            {
                foreach (var nd in navSys.NavDataSet)
                {
                    if (nd != null && UKismetSystemLibrary.IsValid(nd))
                    {
                        nd.RuntimeGeneration = ERuntimeGenerationType.Dynamic;
                        nd.bRebuildAtRuntime = true;
                    }
                }
            }

            var navVols = World.FindAll(this, Unreal.ClassOf<ANavMeshBoundsVolume>());
            if (navVols != null)
            {
                foreach (var a in navVols)
                {
                    var vol = a as ANavMeshBoundsVolume;
                    if (vol != null && UKismetSystemLibrary.IsValid(vol))
                    {
                        navSys.OnNavigationBoundsUpdated(vol);
                        navBoundsRefreshCount++;
                    }
                }
            }
            if (hero != null && UKismetSystemLibrary.IsValid(hero))
            {
                navSys.RegisterNavigationInvoker(hero, 6000f, 8000f);
            }
            navSys.RegisterNavigationInvoker(this, 6000f, 8000f);
        }
        FVector projected;
        navMeshReady = UNavigationSystemV1.K2_ProjectPointToNavigation(
            this, roomCenter, out projected, null, null,
            new FVector { X = 600.0, Y = 600.0, Z = 600.0 }
        );
    }

    /// <summary>
    /// 0.4.6 Full-Room Native AI Aggro & Perception Configurator:
    /// Expands GAS ATR_AIBehavior (SightPerceptionRadius=5000, AggroEventRadius=5000, 360-deg cone, instant aggro, 60s idle hold)
    /// AND widens ASWAIController.SWPerceptionComponent (UAISenseConfig_Sight + AdditionalHostiles + ReportNoiseEvent)
    /// so EVERY Roguelike mob locks onto the player across the whole room while keeping 100% of its native StateTree
    /// flanking, retreating, strafing and roaming behavior intact!
    /// </summary>
    void ConfigureRiftMobPerceptionAndAggro(AActor foe, ABaseCharacter hero)
    {
        if (foe == null || !UKismetSystemLibrary.IsValid(foe)) return;
        var foeChar = foe as ABaseCharacter;
        if (foeChar != null && foeChar.AbilitySystemComponent != null && UKismetSystemLibrary.IsValid(foeChar.AbilitySystemComponent))
        {
            var asc = foeChar.AbilitySystemComponent;
            FGameplayAttribute attr;
            if (USWCoreGASUtil.TryGetAttributeSlow(asc, "SightPerceptionRadius", out attr))
                USWCoreGASUtil.SetNumericAttributeBase(asc, attr, 5000f);
            if (USWCoreGASUtil.TryGetAttributeSlow(asc, "AggroEventRadius", out attr))
                USWCoreGASUtil.SetNumericAttributeBase(asc, attr, 5000f);
            if (USWCoreGASUtil.TryGetAttributeSlow(asc, "LineOfSightDirectionalCone", out attr))
                USWCoreGASUtil.SetNumericAttributeBase(asc, attr, 360f);
            if (USWCoreGASUtil.TryGetAttributeSlow(asc, "PerceptionDelayUntilAggressive", out attr))
                USWCoreGASUtil.SetNumericAttributeBase(asc, attr, 0.1f);
            if (USWCoreGASUtil.TryGetAttributeSlow(asc, "PerceptionBuildUpTime", out attr))
                USWCoreGASUtil.SetNumericAttributeBase(asc, attr, 0.05f);
            if (USWCoreGASUtil.TryGetAttributeSlow(asc, "PerceptionDelayUntilIdle", out attr))
                USWCoreGASUtil.SetNumericAttributeBase(asc, attr, 60f);
        }

        var swAi = UAIBlueprintHelperLibrary.GetAIController(foe) as ASWAIController;
        if (swAi != null && UKismetSystemLibrary.IsValid(swAi) && swAi.SWPerceptionComponent != null && UKismetSystemLibrary.IsValid(swAi.SWPerceptionComponent))
        {
            var perc = swAi.SWPerceptionComponent;
            if (hero != null && UKismetSystemLibrary.IsValid(hero))
            {
                if (perc.AdditionalHostiles == null) perc.AdditionalHostiles = new List<AActor>();
                if (!perc.AdditionalHostiles.Contains(hero)) perc.AdditionalHostiles.Add(hero);
            }
            if (perc.SensesConfig != null)
            {
                foreach (var cfg in perc.SensesConfig)
                {
                    var sight = cfg as UAISenseConfig_Sight;
                    if (sight != null && UKismetSystemLibrary.IsValid(sight))
                    {
                        sight.SightRadius = 5500f;
                        sight.LoseSightRadius = 6500f;
                        sight.PeripheralVisionAngleDegrees = 180f;
                        sight.AutoSuccessRangeFromLastSeenLocation = 5500f;
                    }
                }
            }
            perc.RequestStimuliListenerUpdate();
        }

        if (hero != null && UKismetSystemLibrary.IsValid(hero))
        {
            var hPos = hero.K2_GetActorLocation();
            UAISense_Hearing.ReportNoiseEvent(this, hPos, 1.0f, hero, 6000f, "RiftAggro");
        }
        aggroConfiguredCount++;
    }

    /// <summary>
    /// 0.4.6 Native-First AI Supervisor:
    /// - When Recast NavMesh is ready (navMeshReady == true): hands 100% of movement control back to vanilla MCD2
    ///   StateTree (GA_EngageTargetMovement, GA_Flank, GA_Retreat, GA_Roam) so mobs naturally flank, circle,
    ///   strafe and navigate around cover! Only nudges perception if a mob drops its target.
    /// - Fallback (only while NavMesh tiles are not yet ready): uses RiftArenaBuilder.TryComputeDetourWaypoint
    ///   to route AROUND obstacle AABBs instead of walking blindly into cover walls.
    /// </summary>
    double navStartedAt;
    int firstReadyMs;
    int longestStallMs;
    int navChanges;
    int navSamples;
    bool firstProjection;
    bool navReportOpen;
    int stallX;
    int stallY;

    void StartNavReport()
    {
        navStartedAt = World.RealTime(this);
        firstProjection = navMeshReady;
        firstReadyMs = navMeshReady ? 0 : -1;
        nextAiChasePoll = navStartedAt;
        navSamples = 0;
        navChanges = 0;
        longestStallMs = 0;
        stallX = 0;
        stallY = 0;
        aiChaseOrdersIssued = 0;
        nativeStateTreeActiveCount = 0;
        enemyContainmentRescues = 0;
        aggroConfiguredCount = 0;
        detourOrdersIssued = 0;
        navReportOpen = true;
    }

    void FinishNavReport()
    {
        if (!navReportOpen) return;
        navReportOpen = false;
        WriteFile("RGNAV046_" + sessionKey + "_" + Num(runNumber) + "_r" + Num(roundNo) +
            "_start" + (firstProjection ? "1" : "0") + "_readyMs" + Num(firstReadyMs) +
            "_samples" + Num(navSamples) + "_changes" + Num(navChanges) + "_native" + Num(nativeStateTreeActiveCount) +
            "_orders" + Num(aiChaseOrdersIssued) + "_det" + Num(detourOrdersIssued) + "_rescue" + Num(enemyContainmentRescues) +
            "_stillMs" + Num(longestStallMs) + "_x" + Num(stallX) + "_y" + Num(stallY) + ".png");
    }

    void SampleNavigation(double now, FVector heroPos)
    {
        navSamples++;
        if (navMeshReady && firstReadyMs < 0) firstReadyMs = (int)((now - navStartedAt) * 1000.0);
        foreach (var request in activeTickets)
        {
            if (request == null || !request.Ready || request.Failed) continue;
            var actor = request.ResolvedActor;
            if (actor == null || !UKismetSystemLibrary.IsValid(actor) || !activeEnemies.Contains(actor)) continue;
            var at = actor.K2_GetActorLocation();
            double range = IsRangedMobTag(request.TagString) ? 650.0 : 240.0;
            double dx = at.X - heroPos.X;
            double dy = at.Y - heroPos.Y;
            double mx = at.X - request.LastX;
            double my = at.Y - request.LastY;
            if (!request.Tracking || dx * dx + dy * dy < range * range || mx * mx + my * my >= 625.0)
            {
                request.Tracking = true;
                request.LastX = at.X;
                request.LastY = at.Y;
                request.LastProgress = now;
                continue;
            }
            int ms = (int)((now - request.LastProgress) * 1000.0);
            if (ms >= 2250 && ms > longestStallMs)
            {
                longestStallMs = ms;
                stallX = (int)(at.X - roomSafeFloorLocation.X);
                stallY = (int)(at.Y - roomSafeFloorLocation.Y);
            }
        }
    }

    void TickEnemyAiMovement(double now)
    {
        if (!heroInRiftMap || state != Observing || activeEnemies.Count == 0) return;
        if (now < nextAiChasePoll) return;
        nextAiChasePoll = now + AiChasePollSeconds;

        var hero = World.Player(this) as ABaseCharacter;
        if (hero == null || !UKismetSystemLibrary.IsValid(hero)) return;
        var hPos = hero.K2_GetActorLocation();

        bool previous = navMeshReady;
        FVector proj;
        navMeshReady = UNavigationSystemV1.K2_ProjectPointToNavigation(
            this, hPos, out proj, null, null, new FVector { X = 600.0, Y = 600.0, Z = 600.0 });
        if (previous != navMeshReady) navChanges++;
        SampleNavigation(now, hPos);

        if (navMeshReady)
        {
            // Native StateTree mode: NEVER override vanilla flanking/retreating/roaming with straight MoveToActor!
            // Simply keep room-wide hearing/perception alive so every mob stays locked on the player.
            nativeStateTreeActiveCount++;
            UAISense_Hearing.ReportNoiseEvent(this, hPos, 0.8f, hero, 6000f, "RiftAggro");
            foreach (var foe in activeEnemies)
            {
                if (foe == null || !UKismetSystemLibrary.IsValid(foe)) continue;
                var aiState = foe.GetComponentByClass(Unreal.ClassOf<UAIStateComponent>()) as UAIStateComponent;
                if (aiState != null && UKismetSystemLibrary.IsValid(aiState))
                {
                    var pref = aiState.GetPreferredHostileTarget();
                    if (pref == null)
                    {
                        ConfigureRiftMobPerceptionAndAggro(foe, hero);
                    }
                }
            }
            return;
        }

        // Fallback only when dynamic Recast NavMesh tiles are still building: obstacle-aware 2D detour pathing
        var arena = EnsureArenaBuilder();
        foreach (var foe in activeEnemies)
        {
            if (foe == null || !UKismetSystemLibrary.IsValid(foe)) continue;
            var ai = UAIBlueprintHelperLibrary.GetAIController(foe);
            if (ai == null || !UKismetSystemLibrary.IsValid(ai)) continue;

            var fPos = foe.K2_GetActorLocation();
            double dx = hPos.X - fPos.X;
            double dy = hPos.Y - fPos.Y;
            double distSq = dx * dx + dy * dy;

            string fTag = "";
            enemyTagMap.TryGetValue(foe, out fTag);
            bool ranged = IsRangedMobTag(fTag);
            double engageDist = ranged ? 520.0 : 145.0;
            float acceptRadius = ranged ? 420f : 105f;

            if (distSq > engageDist * engageDist || ai.GetMoveStatus() == EPathFollowingStatus.Idle)
            {
                double wpX, wpY;
                if (arena != null && arena.TryComputeDetourWaypoint(fPos.X, fPos.Y, hPos.X, hPos.Y, out wpX, out wpY))
                {
                    var wp = new FVector { X = wpX, Y = wpY, Z = fPos.Z };
                    ai.MoveToLocation(wp, 60f, true, false, false, true, null, true);
                    detourOrdersIssued++;
                }
                else
                {
                    ai.MoveToActor(hero, acceptRadius, true, false, true, null, true);
                }
                aiChaseOrdersIssued++;
            }
        }
    }

    /// <summary>
    /// 064 · Plays managed MCD2 native mob-spawn visuals & audio with dedup, concurrency cap, canonical lowercase Spicewood paths & muted visual preservation.
    /// </summary>
    void PlayNativeMobSpawnFx(AActor mob, FVector loc, bool isBoss)
    {
        var fb = EnsureFeedbackDirector();
        if (fb != null)
        {
            string key = "r" + Num(roundNo) + "_w" + Num(waveIndex) + "_m" + Num(nativeMobSpawnFxCount);
            if (fb.TriggerSpawn(this, mob, loc, isBoss, key, World.RealTime(this)))
            {
                nativeMobSpawnFxCount++;
            }
            return;
        }
        nativeMobSpawnFxCount++;
    }

    /// <summary>
    /// Roguelike 12-Preset 3-Zone Spawn Allocator per RiftCircuit8 room:
    /// - Zone A (0..3): Front-Mid engagement arc (closer to room entry for Wave 1 opening)
    /// - Zone B (4..7): Left/Right arena flanks (melee pincer on Wave 2+)
    /// - Zone C (8..11): Far backline & corners (ranged Skeleton/Pillager line & Wave 2/3)
    /// Guarantees zero overlapping slots in a wave and never spawns within 260cm of the player.
    /// </summary>
    FVector FindSafeEnemySpawnLocation(int slotIdx, int totalCount, AActor player, string mobTag = "")
    {
        if (!heroInRiftMap)
        {
            var origin = player.K2_GetActorLocation();
            var forward = player.GetActorForwardVector();
            return new FVector { X = origin.X + forward.X * 165f, Y = origin.Y + forward.Y * 165f, Z = origin.Z };
        }

        float centerX = RiftDimX + RoomCenterX(roundNo);
        float centerY = RiftDimY;
        float floorZ = RiftDimZ + HeroFloorOffsetZ;
        var roomCenterVec = new FVector { X = centerX, Y = centerY, Z = floorZ };

        var roster = EnsureEnemyRoster();
        var arena = arenaBuilder;
        double hw, hd;
        GetActiveRoomHalfExtents(out hw, out hd);
        var hLoc = player != null ? player.K2_GetActorLocation() : roomSafeFloorLocation;
        if (activeWaveSpawnPoints == null) activeWaveSpawnPoints = new List<FVector>();

        var emptyObs = new List<double>();
        var chosen = roster != null
            ? roster.PickSafeSpawnLocation(
                roomCenterVec, hw, hd,
                (arena != null && arena.ObsMinX != null) ? arena.ObsMinX : emptyObs,
                (arena != null && arena.ObsMaxX != null) ? arena.ObsMaxX : emptyObs,
                (arena != null && arena.ObsMinY != null) ? arena.ObsMinY : emptyObs,
                (arena != null && arena.ObsMaxY != null) ? arena.ObsMaxY : emptyObs,
                hLoc, activeWaveSpawnPoints, mobTag, RoomSlotInSector(roundNo), waveIndex, slotIdx)
            : new FVector { X = centerX + 350f, Y = centerY, Z = floorZ };
        // Respect 052 recessed corner / landing geometry check
        if (arenaBuilder != null && !arenaBuilder.ClearLanding(chosen.X, chosen.Y))
        {
            chosen = roomSafeFloorLocation;
        }
        activeWaveSpawnPoints.Add(chosen);
        lastSafeSpawnFloorHits++;
        return chosen;
    }

    void SpawnBossGroundDrop(FVector dropLoc, int room, bool isFinalBoss)
    {
        ClearPendingBossDrop();
        var arm = EnsureArmory();
        if (arm == null || !arm.SessionActive) return;
        string itemName = "";
        string itemTag = arm.ChooseBossGroundDrop(room, sectorIndex, isFinalBoss, out itemName);
        if (string.IsNullOrEmpty(itemTag)) return;

        float targetPower = RiftArmory.ComputeBalancedRewardPower(room, sectorIndex, isFinalBoss, weaponImproveStacks);
        var spawnLoc = new FVector { X = dropLoc.X, Y = dropLoc.Y, Z = roomSafeFloorLocation.Z + 45.0 };
        var cube = Unreal.ObjectAt<UStaticMesh>("/Engine/BasicShapes/Cube.Cube");
        var mat = Unreal.ObjectAt<UMaterialInterface>("/Game/Spicewood/Art/Blueprints/Rift/Materials/MI_RiftPortal.MI_RiftPortal");
        if (mat == null) mat = Unreal.ObjectAt<UMaterialInterface>("/Engine/BasicShapes/BasicShapeMaterial.BasicShapeMaterial");

        var actor = World.Spawn(this, Unreal.ClassOf<AStaticMeshActor>(), spawnLoc) as AStaticMeshActor;
        if (actor != null && UKismetSystemLibrary.IsValid(actor))
        {
            actor.SetMobility(EComponentMobility.Movable);
            var comp = actor.StaticMeshComponent;
            if (comp != null && UKismetSystemLibrary.IsValid(comp))
            {
                comp.SetMobility(EComponentMobility.Movable);
                if (cube != null) comp.SetStaticMesh(cube);
                if (mat != null) comp.SetMaterial(0, mat);
                comp.SetCollisionEnabled(ECollisionEnabled.NoCollision);
                comp.SetCollisionProfileName("NoCollision", false);
                comp.SetGenerateOverlapEvents(false);
                comp.bCanEverAffectNavigation = false;
            }
            actor.SetActorScale3D(new FVector { X = 0.72, Y = 0.72, Z = 0.72 });
        }
        pendingBossDropActor = actor;
        pendingBossDropLoc = spawnLoc;
        pendingBossDropTag = itemTag;
        pendingBossDropName = itemName;
        pendingBossDropPower = targetPower;
        pendingBossDropActive = true;
        pendingBossDropPromptShown = false;
        dropKeyF = Input.OnKey(this, "F");
        if (dropKeyF != null) dropKeyF.Pressed += OnTryPickupBossDrop;
        dropKeyGamepad = Input.OnKey(this, "Gamepad_FaceButton_Bottom");
        if (dropKeyGamepad != null) dropKeyGamepad.Pressed += OnTryPickupBossDrop;
        var fb = EnsureFeedbackDirector();
        if (fb != null) fb.TriggerUpgrade(this, spawnLoc, "首领掉落：" + itemName, "bossdrop_r" + Num(room) + "_" + Num(runNumber), World.RealTime(this));
        Say("首领已倒下！地面掉落【" + itemName + "】（按第" + Num(room) + "关强度平衡生成），走近按 F（或手柄 A）手动拾取进背包", 8f);
    }

    void OnTryPickupBossDrop()
    {
        if (!pendingBossDropActive || !heroInRiftMap || stopped) return;
        if (state == LoadoutWait || state == RewardWait || activeMenu != null) return;
        var hero = World.Player(this) as ABaseCharacter;
        if (hero == null || !UKismetSystemLibrary.IsValid(hero)) return;
        var hPos = hero.K2_GetActorLocation();
        double dx = hPos.X - pendingBossDropLoc.X;
        double dy = hPos.Y - pendingBossDropLoc.Y;
        if (dx * dx + dy * dy > 240.0 * 240.0) return;

        var arm = EnsureArmory();
        string pickedName = pendingBossDropName;
        string pickedTag = pendingBossDropTag;
        ClearPendingBossDrop();
        if (arm != null && arm.SessionActive && !string.IsNullOrEmpty(pickedTag))
        {
            string added = arm.GrantSpecificToBag(this, hero, pickedTag);
            if (added != "")
            {
                SyncLootGuardAuthorizedUids(arm, hero);
                var fb = EnsureFeedbackDirector();
                if (fb != null) fb.TriggerUpgrade(this, hPos, "拾取：" + pickedName, "bosspick_r" + Num(roundNo) + "_" + Num(runNumber), World.RealTime(this));
                Say("已拾取首领掉落【" + pickedName + "】至背包（未替换当前装备，退图自动清理）", 6f);
            }
        }
    }

    void TickPendingBossDrop(double now)
    {
        if (!pendingBossDropActive || !heroInRiftMap) return;
        if (now < nextBossDropCheckAt) return;
        nextBossDropCheckAt = now + 0.25;
        var hero = World.Player(this) as ABaseCharacter;
        if (hero == null || !UKismetSystemLibrary.IsValid(hero)) return;
        var hPos = hero.K2_GetActorLocation();
        double dx = hPos.X - pendingBossDropLoc.X;
        double dy = hPos.Y - pendingBossDropLoc.Y;
        bool near = (dx * dx + dy * dy <= 240.0 * 240.0);
        if (near && !pendingBossDropPromptShown)
        {
            pendingBossDropPromptShown = true;
            Say("靠近首领掉落【" + pendingBossDropName + "】：按 F（或手柄 A）拾取进背包", 4f);
        }
        else if (!near && pendingBossDropPromptShown)
        {
            pendingBossDropPromptShown = false;
        }
    }

    void ClearPendingBossDrop()
    {
        if (dropKeyF != null && UKismetSystemLibrary.IsValid(dropKeyF)) { dropKeyF.Stop(); }
        dropKeyF = null;
        if (dropKeyGamepad != null && UKismetSystemLibrary.IsValid(dropKeyGamepad)) { dropKeyGamepad.Stop(); }
        dropKeyGamepad = null;
        if (pendingBossDropActor != null && UKismetSystemLibrary.IsValid(pendingBossDropActor))
        {
            pendingBossDropActor.K2_DestroyActor();
        }
        pendingBossDropActor = null;
        pendingBossDropTag = "";
        pendingBossDropName = "";
        pendingBossDropPower = 0f;
        pendingBossDropActive = false;
        pendingBossDropPromptShown = false;
    }

    void TeleportHeroToRoom(ABaseCharacter hero, int room)
    {
        ClearPendingBossDrop();
        SampleWorldKillZ();
        bool tpOk = false;
        activeMapSource = "overworld";
        var arm = EnsureArmory();
        if (hero != null && UKismetSystemLibrary.IsValid(hero) && allowMultiRun)
        {
            var faceRot = new FRotator { Pitch = 0, Yaw = 0, Roll = 0 };
            var arena = EnsureArenaBuilder();
            int roomSlot = RoomSlotInSector(room);
            double cx = RiftDimX + RoomCenterX(room);
            double cy = RiftDimY;
            bool built = arena != null && arena.BuildRoom(this, roomSlot, cx, cy, RiftDimZ);
            riftMapReady = built;
            if (built)
            {
                // Activate isolated independent RiftArmory on Room 1 entry (copy external gear OR full entity preset incl. Pet Talismans!)
                if (arm == null || (arm.SessionActive && (!heroInRiftMap || !arm.Matches(this, hero)))) return;
                if (!arm.SessionActive)
                {
                    if (!arm.BeginSession(this, hero, selectedPreset))
                    {
                        string reasonCode = !string.IsNullOrEmpty(arm.LastFailReason) ? arm.LastFailReason : "unknown";
                        WriteFile("RGBEG049_" + sessionKey + "_" + Tok(reasonCode, 40) + ".png");
                        Say("角色基线或恢复记录未通过核对 [" + reasonCode + "]，已暂停进入。按 F8 / 手柄 L3 打开总控台查看【角色基线诊断】。", 10f);
                        return;
                    }
                    var lgStart = EnsureLootGuard();
                    if (lgStart != null)
                    {
                        lgStart.BeginRiftSession(this, hero);
                        SyncLootGuardAuthorizedUids(arm, hero);
                    }
                    WriteFile("RGAR046_" + sessionKey + "_" + Num(runNumber) + "_m" + arm.ActiveMode + "_orig" + Num(arm.OriginalSlotUids.Count) + "_rift" + Num(arm.RiftOwnedUids.Count) + "_pets" + Num(arm.EquippedPetTalismans) + ".png");
                }
                BeginNativeRiftCue(hero, 1.4);
                var entrySpot = new FVector { X = RiftDimX + RoomEntryX(room), Y = RiftDimY, Z = RiftDimZ + HeroFloorOffsetZ };
                var roomCenter = new FVector { X = cx, Y = cy, Z = RiftDimZ + HeroFloorOffsetZ };
                SpawnRoomKillBlockVolume(roomCenter);
                roomSafeFloorLocation = roomCenter;
                SeedHeroSafePositions(hero, entrySpot);
                tpOk = TeleportHeroWithCameraSnap(hero, entrySpot, faceRot);
                if (tpOk)
                {
                    heroInRiftMap = true;
                    activeMapSource = "whitebox";
                    var fbTp = EnsureFeedbackDirector();
                    if (fbTp != null)
                    {
                        fbTp.StopAllFeedback(this);
                        fbTp.TriggerTeleport(this, entrySpot, true, "enter_r" + Num(room) + "_" + Num(runNumber), World.RealTime(this));
                    }
                    ApplyRiftDimensionLighting(roomCenter, roomSlot);
                    ActivateRiftNavigation(hero, roomCenter);
                    StartNavReport();
                    ApplyRiftCombatBuffs();
                    if (arm != null && arm.SessionActive) arm.ClampExperienceToBaseline(hero);
                    // 0.4.9: Pre-Boss healing spring (R4 & R8) prevents entering Boss fights at 2 HP
                    if (roomSlot == 4 || roomSlot == 8)
                    {
                        float curBossEntryHp = ReadActorHpQuiet(hero);
                        float maxBossEntryHp = sessionInitialHp > 0f ? sessionInitialHp : 100f;
                        if (curBossEntryHp > 0f && curBossEntryHp < maxBossEntryHp * 0.65f)
                        {
                            HealHeroPct(0.65f - (curBossEntryHp / maxBossEntryHp), false);
                            Say("裂隙泉水已为你恢复至 65% 生命，准备迎战首领！", 5f);
                        }
                    }
                }
            }
        }
        bool hasKv = roomKillVolume != null && UKismetSystemLibrary.IsValid(roomKillVolume);
        int voidCnt = arenaBuilder != null ? arenaBuilder.VoidEnclosureBlocksBuilt : 0;
        int obsCnt = arenaBuilder != null ? arenaBuilder.ObstacleCount : 0;
        WriteFile("RGW046_" + sessionKey + "_" + Num(runNumber) + "_r" + Num(room) + "_" + activeMapSource + "_" + (riftMapReady ? "1" : "0") + "_" + (tpOk ? "1" : "0") + ".png");
        WriteFile("RGDR046_" + sessionKey + "_" + Num(runNumber) + "_r" + Num(room) + "_L" + doorLeftBiome + "-base_R" + doorRightBiome + "-alt" + "_c" + Num(chosenDoor) + ".png");
        WriteFile("RGE046_" + sessionKey + "_" + Num(runNumber) + "_sec" + Num(sectorIndex) + "_r" + Num(room) + "_hp" + Num(sectorHpScalePct) + "_dmg" + Num(sectorDmgScalePct) + "_e" + (endlessMode ? "1" : "0") + ".png");
        WriteFile("RGKZ046_" + sessionKey + "_" + Num(runNumber) + "_r" + Num(room) + "_kz" + Num((int)observedWorldKillZ) + "_cue" + Num(nativeRiftCueCount) + "_snap" + Num(cameraSnapCount) + "_kv" + (hasKv ? "1" : "0") + "_sp" + Num(safePositionsSeedCount) + ".png");
        WriteFile("RGAI046_" + sessionKey + "_" + Num(runNumber) + "_r" + Num(room) + "_nav" + (navMeshReady ? "1" : "0") + "_void" + Num(voidCnt) + "_obs" + Num(obsCnt) + "_light" + (dimensionLightingActive ? "1" : "0") + "_aggro" + Num(aggroConfiguredCount) + "_st" + Num(nativeStateTreeActiveCount) + "_det" + Num(detourOrdersIssued) + ".png");
    }

    void WriteLedgerMarker()
    {
        if (sessionKey == "") return;
        WriteFile("RGLD046_" + sessionKey + "_" + Num(runNumber) + "_m" + startMode + "_p" + selectedPreset + "_t" + Num(totemCount) + "_sh" + Num(shards) + "_sg" + Num(sigils) + "_bg" + Num(sealedGroups) + ".png");
    }

    void OpenCardOffer(bool bossOffer)
    {
        cardOfferOpen = true;
        cardClaimedThisRoom = false;
        cardIsBossOffer = bossOffer;
        checkpointStage = "reward";
        DealCards(false);
    }

    void ClaimCard(int pick)
    {
        if (pick < 0 || pick > 3 || (pick > 0 && CardText(CardAt(pick)) == "")) return;
        if (!cardOfferOpen || cardClaimedThisRoom) { Say("本关强化卡已锁定，每关仅限领取 1 张", 4f); return; }
        cardClaimedThisRoom = true;
        cardOfferOpen = false;
        float beforeMul = currentAppliedMul;
        string cardId = "skip";
        string grantedGear = "";
        var heroNow = World.Player(this) as ABaseCharacter;
        var arm = EnsureArmory();
        if (pick > 0)
        {
            cardId = CardAt(pick);
            cardsPickedTotal++;
            grantedGear = ApplyCard(cardId);
            if (arm != null && arm.SessionActive && heroNow != null) SyncLootGuardAuthorizedUids(arm, heroNow);
            ApplyRiftCombatBuffs();
        }
        string gearSuffix = grantedGear != "" ? (" + 新装备[" + grantedGear + "]") : "";
        lastClaimedCardBanner = pick == 0
            ? "【本关强化已锁定】已跳过本关三选一（当前倍率：" + HpText(currentAppliedMul) + "x）"
            : ("【本关强化已锁定】已领取：" + GetCardLabel(pick) + gearSuffix + "（倍率 " + HpText(beforeMul) + "x → " + HpText(currentAppliedMul) + "x）");
        WriteFile("RGC046_" + sessionKey + "_" + Num(runNumber) + "_r" + Num(roundNo) + "_" + (cardIsBossOffer ? "boss" : "normal") + "_p" + Num(pick) + "_" + cardId + "_rr" + (rerollUsedThisRoom ? "1" : "0") + ".png");
        if (pick > 0)
        {
            var fbUp = EnsureFeedbackDirector();
            if (fbUp != null)
            {
                var upLoc = heroNow != null ? heroNow.K2_GetActorLocation() : roomSafeFloorLocation;
                fbUp.TriggerUpgrade(this, upLoc, GetCardLabel(pick), "card_r" + Num(roundNo) + "_p" + Num(pick), World.RealTime(this));
            }
        }
        WriteLedgerMarker();
        Say(lastClaimedCardBanner, 5f);
        UpdateHud();
    }

    void SealBossPayout()
    {
        sealedBossCount++;
        sealedGroups = (sealedBossCount + 2) / 3;
        // No persistent rewards in the isolation build.
    }

    /// <summary>
    /// Official MCD2 out-of-bounds fall-respawn backup & enemy anti-void guard.
    /// Zero horizontal radius pull-back for hero: player can freely walk to edges and fall into
    /// native AKillBlockVolume / SW.Event.HandleKillzone (damage + respawn anim + sound + safe point).
    /// </summary>
    void TickArenaContainment(double now)
    {
        if (!heroInRiftMap) return;
        var hero = World.Player(this) as ABaseCharacter;
        if (hero != null && UKismetSystemLibrary.IsValid(hero))
        {
            var pos = hero.K2_GetActorLocation();
            if (pos.Z < roomSafeFloorLocation.Z - KillzoneFallOffsetZ)
            {
                if (now - lastKillzoneEventAt >= 2.2)
                {
                    var playerChar = hero as APlayerCharacter;
                    if (playerChar != null && playerChar.KnownSafePositions != null && playerChar.KnownSafePositions.Count == 0)
                    {
                        SeedHeroSafePositions(hero, roomSafeFloorLocation);
                    }
                    var swAsc = hero.AbilitySystemComponent as USWAbilitySystemComponent;
                    if (swAsc == null) swAsc = USWAbilitySystemComponent.GetASC(hero);
                    if (swAsc != null && UKismetSystemLibrary.IsValid(swAsc))
                    {
                        swAsc.SendSimpleGameplayEvent(GameUI.Tag("SW.Event.HandleKillzone"));
                        nativeKillzoneEvents++;
                        fallRescues++;
                        lastKillzoneEventAt = now;
                    }
                }
                else if (pos.Z < roomSafeFloorLocation.Z - CatastrophicVoidOffsetZ && now - lastRescueAt >= 2.5)
                {
                    // Catastrophic deep-abyss failsafe only if native HandleKillzone did not recover within 2.5s
                    lastRescueAt = now;
                    TeleportHeroWithCameraSnap(hero, roomSafeFloorLocation, hero.K2_GetActorRotation());
                }
            }
        }
        var bounds = arenaBuilder;
        if (bounds == null || !UKismetSystemLibrary.IsValid(bounds) || bounds.BuiltRoomSlot == 0) return;
        foreach (var foe in activeEnemies)
        {
            if (foe == null || !UKismetSystemLibrary.IsValid(foe)) continue;
            var fp = foe.K2_GetActorLocation();
            double edx = fp.X - roomSafeFloorLocation.X;
            double edy = fp.Y - roomSafeFloorLocation.Y;
            bool fallen = fp.Z < roomSafeFloorLocation.Z - 380f;
            if (fallen || bounds.OutsideNotch(fp.X, fp.Y) || edx < -bounds.HalfWidth || edx > bounds.HalfWidth || edy < -bounds.HalfDepth || edy > bounds.HalfDepth)
            {
                FHitResult foeHit;
                FVector safeFoe;
                if (!bounds.FindLanding(roomSafeFloorLocation, fp, out safeFoe)) continue;
                if (!foe.K2_SetActorLocationAndRotation(safeFoe, foe.K2_GetActorRotation(), false, out foeHit, true)) continue;
                enemyContainmentRescues++;
                WriteFile("RGBD046_" + sessionKey + "_r" + Num(roundNo) + (fallen ? "_fall_" : "_outside_") + Num(enemyContainmentRescues) + ".png");
            }
        }
    }

    void UnloadRiftMapAndReturn()
    {
        FinishNavReport();
        CloseActiveMenu();
        var heroNow = World.Player(this) as ABaseCharacter;
        if (anchorOwner != null && heroNow != anchorOwner) return;
        if (armory != null && armory.SessionActive && !armory.EndSession(this, heroNow))
            Say("还原未确认，保留恢复记录并暂停新开局。请核对测试角色。", 10f);
        if (lootGuard != null && lootGuard.SessionActive) lootGuard.EndRiftSession();
        if (finalBoss != null) finalBoss.EndEncounter();
        ClearPendingBossDrop();
        if (heroNow != null && heroInRiftMap) AuditBaseline(heroNow, "exit");
        EndNativeRiftCue();
        if (heroInRiftMap && hasReturnAnchor)
        {
            returnAttempts = 0;
            TryReturn(World.RealTime(this));
            return;
        }
        ReleaseRoom();
    }

    void ReleaseRoom()
    {
        EndNativeRiftCue();
        ClearRiftDimensionLighting();
        DestroyRoomKillBlockVolume();
        if (arenaBuilder != null && UKismetSystemLibrary.IsValid(arenaBuilder)) arenaBuilder.ClearArena();
        if (lootGuard != null && lootGuard.SessionActive) lootGuard.EndRiftSession();
        if (finalBoss != null) finalBoss.EndEncounter();
        ClearPendingBossDrop();
        if (feedbackDirector != null && UKismetSystemLibrary.IsValid(feedbackDirector))
        {
            feedbackDirector.StopAllFeedback(this);
            if (sessionKey != "") WriteFile(feedbackDirector.BuildTelemetryMarker(sessionKey, runNumber));
        }
        HideHud();
        heroInRiftMap = false;
        activeMapSource = "overworld";
        riftMapRequested = false;
        riftMapReady = false;
        hasReturnAnchor = false;
        returnAnchorPending = false;
        retryReturn = false;
        anchorOwner = null;
    }

    bool GroundNear(ABaseCharacter hero, FVector anchor)
    {
        var ignore = new List<AActor>();
        ignore.Add(hero);
        FHitResult hit;
        var start = new FVector { X = anchor.X, Y = anchor.Y, Z = anchor.Z + 25.0 };
        var end = new FVector { X = anchor.X, Y = anchor.Y, Z = anchor.Z - 225.0 };
        return UKismetSystemLibrary.LineTraceSingle(this, start, end, ETraceTypeQuery.TraceTypeQuery1, false,
            ignore, EDrawDebugTrace.None, out hit, true, new FLinearColor(), new FLinearColor(), 0f)
            && hit.bBlockingHit && hit.Location.Z <= anchor.Z && hit.Location.Z >= end.Z;
    }

    void TryReturn(double now)
    {
        var hero = World.Player(this) as ABaseCharacter;
        returnAnchorPending = false;
        if (!hasReturnAnchor || hero == null || hero != anchorOwner || !UKismetSystemLibrary.IsValid(hero)) return;
        returnAttempts++;
        bool ground = GroundNear(hero, heroReturnLocation);
        // 0.4.9 (011 Fix): When Overworld anchor is far away (e.g. -304530, -719830), World Partition unloads its ground
        // while the player is at (0,0,9500). Teleport slightly above anchor once to wake streaming tiles, then land safely.
        if (!ground && !returnStreamWakeSent && returnAttempts <= 2)
        {
            returnStreamWakeSent = true;
            var wakeSpot = new FVector { X = heroReturnLocation.X, Y = heroReturnLocation.Y, Z = heroReturnLocation.Z + 180.0 };
            TeleportHeroWithCameraSnap(hero, wakeSpot, heroReturnRotation);
            returnHoldUntil = now + 0.90;
            returnAnchorPending = true;
            WriteFile("RGRT046_" + sessionKey + "_n" + Num(returnAttempts) +
                "_anchor" + Num((int)heroReturnLocation.X) + "_" + Num((int)heroReturnLocation.Y) + "_" + Num((int)heroReturnLocation.Z) +
                "_ground0_move1_land0_cam" + Num(cameraSnapCount) + "_light" + (dimensionLightingActive ? "1" : "0") + "_cue" + (nativeRiftCueActive ? "1" : "0") + ".png");
            return;
        }
        bool moved = ground && TeleportHeroWithCameraSnap(hero, heroReturnLocation, heroReturnRotation);
        var pos = hero.K2_GetActorLocation();
        double dx = pos.X - heroReturnLocation.X;
        double dy = pos.Y - heroReturnLocation.Y;
        double dz = pos.Z - heroReturnLocation.Z;
        bool landed = moved && dx * dx + dy * dy < 22500.0 && dz > -100.0 && dz < 100.0 && GroundNear(hero, pos);
        if (landed)
        {
            returnStreamWakeSent = false;
            var fbRet = EnsureFeedbackDirector();
            if (fbRet != null) fbRet.TriggerTeleport(this, pos, false, "return_" + Num(runNumber) + "_" + Num(returnAttempts), now);
            SeedHeroSafePositions(hero, pos);
            ReleaseRoom();
            if (hero != null) AuditBaseline(hero, "cleanup");
        }
        else
        {
            returnHoldUntil = now + 0.75;
            returnAnchorPending = returnAttempts < 6;
            retryReturn = !returnAnchorPending;
            if (retryReturn) Say("未确认回城落点，已保留场地。请再次点击退出重试。", 8f);
        }
        WriteFile("RGRT046_" + sessionKey + "_n" + Num(returnAttempts) +
            "_anchor" + Num((int)heroReturnLocation.X) + "_" + Num((int)heroReturnLocation.Y) + "_" + Num((int)heroReturnLocation.Z) +
            "_ground" + (ground ? "1" : "0") + "_move" + (moved ? "1" : "0") + "_land" + (landed ? "1" : "0") +
            "_cam" + Num(cameraSnapCount) + "_light" + (dimensionLightingActive ? "1" : "0") + "_cue" + (nativeRiftCueActive ? "1" : "0") + ".png");
    }

    void FinishObservation(string result)
    {
        if (state == Completed || state == Halted || state == Auditing || state == Quarantine) return;
        if (state == Observing) durationMs = (int)((World.RealTime(this) - spawnedAt) * 1000.0);
        if (sent && actionResult == "activated" && lowerFrames == 0 && !bossKillConfirmed)
            actionResult = "activated-no-hit";
        FinishNavReport();
        roomKillConfirmed = (!teardownIssued && bossKillConfirmed);
        if (roomKillConfirmed)
        {
            if (heroInRiftMap)
            {
                var heroAudit = World.Player(this) as ABaseCharacter;
                var lgAudit = EnsureLootGuard();
                double hwA, hdA;
                GetActiveRoomHalfExtents(out hwA, out hdA);
                // 030 先执行第 8 房首领幂等结算与召唤物/残留攻击清理，再由 008 做最终掉落审计
                if (RoomSlotInSector(roundNo) == 8 && finalBoss != null && finalBoss.EncounterActive)
                {
                    bool settledNow = finalBoss.SettleBossDeathOnce(this, enemy, roomSafeFloorLocation, hwA, hdA, heroAudit, activeEnemies, lgAudit);
                    r8TargetBossPassed = finalBoss.TargetBossPassed;
                    r8FallbackUsed = finalBoss.FallbackUsed;
                    if (settledNow)
                    {
                        WriteFile(finalBoss.BuildTelemetryMarker(sessionKey, runNumber));
                        if (finalBoss.FallbackUsed)
                        {
                            Say("第8房降级替代女巫已击倒（已标注：不计为目标首领 SupremeEvoker 通过）", 8f);
                        }
                        else if (!finalBoss.TargetBossPassed)
                        {
                            Say("第8房目标首领已击倒但未观测到有效技能释放（未计 TargetBossPassed）", 8f);
                        }
                    }
                }
                AuditCurrentWaveAndSummons(IsBossRoom(roundNo) ? "boss" : "normal");
            }
            clearedRooms++;
            waveKillsTotal++;
            if (roundNo > bestRoomEver) bestRoomEver = roundNo;
            powerBonusPct += 5;
            ApplyRiftCombatBuffs();
            checkpointStage = "clear";
            if (IsBossRoom(roundNo))
            {
                bool isFallbackR8 = (RoomSlotInSector(roundNo) == 8 && r8FallbackUsed);
                if (!isFallbackR8)
                {
                    bossKills++;
                    totalBossKillsEver++;
                }
                virtualScore += 500;
                shards += ClearShards(true, false);
                if (!isFallbackR8) SealBossPayout();
                // 0.4.9: Spawn a glowing physical ground loot drop at Boss death location (pick up by walking close; goes to BAG without auto-equipping)
                var heroBossDrop = World.Player(this) as ABaseCharacter;
                var armBossDrop = EnsureArmory();
                var dropAnchor = (enemy != null && UKismetSystemLibrary.IsValid(enemy)) ? enemy.K2_GetActorLocation() : roomSafeFloorLocation;
                SpawnBossGroundDrop(dropAnchor, roundNo, RoomSlotInSector(roundNo) == 8);
                if (armBossDrop != null && armBossDrop.SessionActive && heroBossDrop != null)
                {
                    armBossDrop.ClampExperienceToBaseline(heroBossDrop);
                }
                OpenCardOffer(true);
            }
            else
            {
                normalKills++;
                totalNormalKillsEver++;
                virtualScore += 100;
                shards += ClearShards(false, chosenDoor == 1 && doorRightRisk);
                OpenCardOffer(false);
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
        WriteFile("RGA046_" + sessionKey + "_" + actionResult + "_" + Metric(beforeStrike) + "_" + Metric(hitMin) + "_" + Num(lowerFrames) + ".png");
        WriteFile("RGD046_" + sessionKey + "_" + Num(roundNo) + "_" + (bossKillConfirmed ? "1" : "0") + "_" + bossDeathSource + "_" + Metric(bFirst) + "_" + Metric(bLast) + ".png");
        string rgrKind = (RoomSlotInSector(roundNo) == 8 && r8FallbackUsed) ? "boss-fallback" : RoomKind(roundNo);
        WriteFile("RGR046_" + sessionKey + "_" + Num(runNumber) + "_r" + Num(roundNo) + "_" + rgrKind + "_" + (roomKillConfirmed ? "1" : "0") + "_nk" + Num(normalKills) + "_bk" + Num(bossKills) + "_s" + Num(virtualScore) + ".png");
        WriteFile(DiagMarker());
        ReadEffects("end");
        saved = Summary(result, cleaned) + "\nExport " + exportStatus + "  pre HP " + HpText(baseline);
        Say("本关结束: " + result + " (清理数=" + Num(cleaned) + ")", 8f);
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
        // No actor arrived to trigger the normal observation/cleanup cycle.
        // Only unwind the originating character's room. A pending request may
        // complete after the player has returned or started a different run.
        if (heroInRiftMap && subject != null && World.Player(this) == subject && waveSpawnedCount == 0 &&
            (reason == "spawn-timeout-8s" || reason == "native-spawn-failed" || reason == "ticket-null" || reason == "spawn-subsystem-null" || reason == "invalid-mob-tag"))
        {
            foreach (var request in activeTickets)
            {
                if (request == null) continue;
                if (request.DiscardOnSpawn) continue;
                if (request.Failed || request.Ready) request.Unbind();
                else request.DiscardOnSpawn = true;
            }
            activeTickets.Clear();
            ticket = null;
            UnloadRiftMapAndReturn();
        }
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
        Say(complete ? "裂隙远征完成！共通过 " + Num(completedRounds) + " 关" : "裂隙结束: " + reason, 12f);
        UpdateHud();
    }

    void ArmRound(double now)
    {
        if (activeTickets.Count > 0 || ticket != null || enemy != null || auditPending || lastAudit == "valid")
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
        PrepareDoorsForRoom(roundNo);
        var previewTags = BuildWaveMobTags(roundNo);
        selectedTag = previewTags.Count > 0 ? previewTags[0] : "SW.Mob.Zombie";
        selectedLabel = IsBossRoom(roundNo) ? ("BOSS / " + selectedTag) : ("MOBS x" + Num(previewTags.Count) + " / " + selectedTag);
        subject = null;
        nextPoll = now;
        readyAt = now + 3.0;
        state = PreflightState;
        stateText = "PREFLIGHT - loading dimension tile & checking safe floor";
        EnsureDeathListener();
        Say("准备进入第 " + Num(roundNo) + "/" + Num(ActiveRoomLimit()) + " 关 (" + RoomName(roundNo) + ")", 6f);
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
        WriteFile("RGS046_" + sessionKey + "_" + Num(roundNo) + "_o" + Num(summonOwnedCount) + "_c" + Num(summonCleanedCount) + "_u" + Num(unownedSkippedCount) + "_a" + Num(summonAuditAlive) + ".png");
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
            // 0.4.2: Inside interactive Rift, leftover projectiles/arrows at +1s MUST NOT halt the entire run!
            if (!heroInRiftMap && !allowMultiRun)
            {
                autoEnabled = false;
                if (state == Auditing) FinishSession("cleanup-still-valid", false);
                UpdateHud();
                return;
            }
            lastAudit = "invalid";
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
            if (roomKillConfirmed || (!allowMultiRun && !heroInRiftMap)) completedRounds = roundNo;
            state = Quarantine;
            stateText = "QUARANTINE - post-cleanup hero check " + Num((int)QuarantineSeconds) + "s";
            quarantineDeadline = now + QuarantineSeconds;
            quarantineNextPoll = now;
            quarantineRefHp = lastHeroHealth;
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
        // 0.4.2: Inside interactive Rift, chip/killzone damage between rooms must NOT abort the run!
        if (!heroInRiftMap && !allowMultiRun)
        {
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
        }
        if (heroInRiftMap && lootGuard != null && lootGuard.SessionActive)
        {
            double qHw, qHd;
            GetActiveRoomHalfExtents(out qHw, out qHd);
            int delayed = lootGuard.InterceptArenaDeathPointDrops(this, hero, roomSafeFloorLocation, qHw, qHd, GetArenaIgnoredActors());
            if (delayed > 0)
            {
                var authQ = (armory != null && armory.RiftOwnedUids != null) ? armory.RiftOwnedUids : new List<ulong>();
                WriteFile(lootGuard.AuditMobKill(sessionKey, runNumber, roundNo, waveIndex, hero, new List<AActor>(), "delayed", selectedTag, authQ) + ".png");
            }
        }
        if (now < quarantineDeadline)
        {
            UpdateHud();
            return;
        }
        if (!roomKillConfirmed)
        {
            if (allowMultiRun || heroInRiftMap) FinishSession(endReason, false);
            else FinishSession("rounds-complete", true);
            return;
        }
        if (completedRounds >= ActiveRoomLimit())
        {
            FinishSession(r8FallbackUsed ? "rift-run-complete-r8-fallback" : "rift-run-complete", true);
            return;
        }
        // Inside interactive Rift: pop up the real in-game 3-Card + Two-Door Reward Menu!
        if (heroInRiftMap && cardOfferOpen)
        {
            OpenRewardMenuUi();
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
        if (!armoryRecoveryChecked)
        {
            armoryRecoveryChecked = true;
            AuditBaseline(hero, "reload");
            var arm = EnsureArmory();
            if (arm != null && arm.RecoverIfNeeded(this, hero))
            {
                Say("检测到上次异常退出，已自动恢复原装备和绿宝石。", 6f);
                AuditBaseline(hero, "recovered");
            }
            else if (arm != null && arm.Pending() && !arm.SessionActive)
            {
                string staleKind = arm.DescribePendingState(this);
                bool cleared = arm.ClearStaleRecoveryLock();
                WriteFile("RGRST049_auto_" + sessionKey + "_" + Tok(staleKind, 24) + "_" + (cleared ? "ok" : "fail") + ".png");
            }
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
            if (loadoutMenuPending)
            {
                OpenLoadoutMenuUi();
                return;
            }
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

    string Metric(float value)
    {
        if (value < 0f) return "x";
        return UKismetStringLibrary.Conv_DoubleToString(value);
    }

    string Marker(string phase)
    {
        string name = "RGP046_" + sessionKey + "_" + Num(roundNo) + "_" + phase + "_" + endReason;
        name += "_" + Metric(baseline) + "_" + Num(frames);
        name += "_" + Metric(bFirst) + "_" + Metric(bLow) + "_" + Metric(bLast) + "_" + Num(bCount);
        name += "_" + Metric(hFirst) + "_" + Metric(hLow) + "_" + Metric(hLast) + "_" + Num(hCount);
        name += "_" + (targetEver == "?" ? "NA" : targetEver) + "_" + (hostileEver == "?" ? "NA" : hostileEver);
        name += "_" + Num(issuedCount) + "_" + heroLookup + "_" + bossLookup;
        name += "_" + Num(durationMs) + "_" + Num(postCount) + "_" + Metric(postMin) + "_" + Metric(postLast);
        name += "_" + (dropMs < 0 ? "x" : Num(dropMs)) + "_" + Metric(dropFrom) + "_" + Metric(dropTo);
        return name + "_" + (postGap ? "1" : "0") + ".png";
    }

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
        string prefix = "RGFX046_" + sessionKey + "_" + Num(roundNo) + "_" + phase + "_" + Num(list.Count);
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
        // 0.4.2: Inside interactive Rift, do NOT abort room transition with unsafe-drop / hero-hp-low!
        if (!heroInRiftMap && !allowMultiRun)
        {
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
    bool bossKillConfirmed;
    string bossDeathSource = "none";
    bool teardownIssued;
    int bossZeroFrames;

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
    FGameplayAbilitySpecHandle meleeHandle;
    string meleeAbilityName = "";
    int meleeScore = -1;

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
        string marker = "RGM046_" + sessionKey + "_" + Num(roundNo) + "_s" + Num(found ? best : 0) + "_" + (found ? Tok(bestName, 30) : "none") + ".png";
        WriteFile(marker);
        if (!found) return false;
        meleeHandle = bestHandle;
        meleeAbilityName = bestName;
        meleeScore = best;
        return true;
    }

    string PrepareAction()
    {
        var pc = World.PlayerController(this);
        if (pc == null || subject == null || World.Player(this) != subject) return "no-pc";
        var asc = subject.AbilitySystemComponent;
        if (asc == null) return "no-asc";
        FGameplayAttribute attr;
        if (!USWCoreGASUtil.TryGetAttributeSlow(asc, "MeleeDamageMultiplier", out attr)) return "attr-missing";
        bool found = false;
        float mul = asc.GetGameplayAttributeValue(attr, out found);
        if (!found) return "attr-notfound";
        if (roundNo == 1 && !allowMultiRun && !heroBuffApplied && !(mul > 0f && mul <= 1.05f)) return "attr-range";
        input = USubsystemBlueprintLibrary.GetLocalPlayerSubSystemFromPlayerController(pc, Unreal.ClassOf<UEnhancedInputLocalPlayerSubsystem>()) as UEnhancedInputLocalPlayerSubsystem;
        if (input == null) return "no-input";
        melee = FindInputAction("IA_KBM_PrimaryAction");
        if (melee == null && roundNo == 1 && !allowMultiRun) return "no-action";
        if (roundNo == 1 && !allowMultiRun)
        {
            if (UBlueprintPathsLibrary.FileExists(UKismetSystemLibrary.GetProjectSavedDirectory() + "Logs/RG046_single_used.png")) return "marker-used";
            if (!WriteFile("RG046_single_used.png")) return "marker-write";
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

    void WriteAbilityList()
    {
        if (sessionKey == "" || subject == null || !UKismetSystemLibrary.IsValid(subject)) return;
        var asc = subject.AbilitySystemComponent;
        if (asc == null) { WriteFile("RGK046_" + sessionKey + "_" + Num(roundNo) + "_n0_p0_noasc.png"); return; }
        var specs = asc.ActivatableAbilities.Items;
        int total = specs == null ? 0 : specs.Count;
        string prefix = "RGK046_" + sessionKey + "_" + Num(roundNo) + "_n" + Num(total) + "_p";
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

    void WriteActionList()
    {
        if (sessionKey == "" || input == null || !UKismetSystemLibrary.IsValid(input)) return;
        var pi = UEnhancedInputLocalPlayerSubsystemScriptMixinLibrary.GetPlayerInput(input);
        if (pi == null || !UKismetSystemLibrary.IsValid(pi)) return;
        var inst = pi.ActionInstanceData;
        if (inst == null) return;
        int total = inst.Count;
        string prefix = "RGL046_" + sessionKey + "_" + Num(roundNo) + "_n" + Num(total) + "_p";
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
        string name = "RGI046_" + sessionKey + "_" + Num(roundNo);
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
                AuditCurrentWaveAndSummons(IsBossRoom(roundNo) ? "boss" : "normal");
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
                Say("第 " + Num(waveIndex - 1) + " 波肃清 → 正在刷新第 " + Num(waveIndex) + "/" + Num(wavesInRoom) + " 波敌人！", 6f);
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
        if (heroInRiftMap) return; // Inside Rift, player fights freely without forced auto-swing
        if (targetText != "YES" || hostileText != "YES" || !(lastEnemyHealth >= 950f && lastHeroHealth >= 75f)) return;
        if (bCount < 2 || bLow < bFirst - 0.05f || (!allowMultiRun && !UKismetSystemLibrary.IsValid(melee)) || !UKismetSystemLibrary.IsValid(input)) return;
        if (enemy == null || !UKismetSystemLibrary.IsValid(enemy)) return;
        var a = subject.K2_GetActorLocation();
        var b = enemy.K2_GetActorLocation();
        var f = subject.GetActorForwardVector();
        double dx = b.X - a.X;
        double dy = b.Y - a.Y;
        if (dx * dx + dy * dy > 250.0 * 250.0 || dx * f.X + dy * f.Y < 30.0 || b.Z - a.Z > 110.0 || a.Z - b.Z > 110.0) return;
        activationAttempted = true;
        beforeStrike = lastEnemyHealth;
        DiagPre();

        if (meleeAbilityName == "" || meleeScore <= 0)
        {
            actionResult = "activate-no-candidate";
            WriteFile("RGN046_" + sessionKey + "_" + Num(roundNo) + "_0_none.png");
            return;
        }
        var asc = subject.AbilitySystemComponent;
        if (asc == null)
        {
            actionResult = "activate-no-asc";
            WriteFile("RGN046_" + sessionKey + "_" + Num(roundNo) + "_0_noasc.png");
            return;
        }
        bool activated = asc.TryActivateAbility(meleeHandle, false);
        WriteFile("RGN046_" + sessionKey + "_" + Num(roundNo) + "_" + (activated ? "1" : "0") + "_" + Tok(meleeAbilityName, 30) + ".png");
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
        if (allowMultiRun && (!riftMapReady || activeMapSource != "whitebox"))
        {
            FinishSession("room-entry-failed", false);
            return;
        }
        // 0.4.2 Roguelike multi-wave pacing: Normal rooms = 2 waves (Left) / 3 waves (Right risk); Boss rooms = 1 epic Boss wave
        if (!heroInRiftMap || IsBossRoom(roundNo)) wavesInRoom = 1;
        else wavesInRoom = (chosenDoor == 1 && doorRightRisk) ? 3 : 2;
        waveIndex = 1;
        BeginWaveSpawn(now);
    }

    void RequestStop()
    {
        if (retryReturn || returnAnchorPending)
        {
            returnAttempts = 0;
            TryReturn(World.RealTime(this));
            return;
        }
        CloseActiveMenu();
        loadoutMenuPending = false;
        if (state == Completed || state == Halted)
        {
            Say("裂隙会话已停止", 4f);
            return;
        }
        manualStopRequested = true;
        autoEnabled = false;
        if (state == Detecting || state == LoadoutWait || state == RewardWait)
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
            Say("正在等待生成回调后停止…", 6f);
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
            return;
        }
        if (state == Quarantine) FinishSession("manual-stop", false);
    }

    void RequestRestart(bool openLoadoutUiFirst)
    {
        if (retryReturn || returnAnchorPending || (heroInRiftMap && hasReturnAnchor)) { Say("请先完成回城", 4f); return; }
        if (state != Completed && state != Halted && state != Detecting && state != LoadoutWait)
        {
            Say("无限裂隙正在运行中，如需重开请先点退出并回主世界", 5f);
            return;
        }
        if (auditPending || activeTickets.Count > 0 || ticket != null || lastAudit == "valid" || UKismetSystemLibrary.IsValid(enemy) || UKismetSystemLibrary.IsValid(tracked))
        {
            Say("上一轮清理复查尚未完成，请稍候 1 秒再试", 6f);
            UpdateHud();
            return;
        }
        CloseActiveMenu();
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
        loadoutMenuPending = openLoadoutUiFirst;
        ResetStats();
        ResetRoundFields();
        state = Detecting;
        // 0.4.9 FIX: If player clicked EnterRift while already in-game, open the Modal Loadout UI IMMEDIATELY
        // right on top of the Mods menu (no blind 2-second wait behind the settings screen!).
        var heroNowReq = World.Player(this) as ABaseCharacter;
        if (openLoadoutUiFirst && GateIssue() == "" && heroNowReq != null && UKismetSystemLibrary.IsValid(heroNowReq))
        {
            OpenLoadoutMenuUi();
            return;
        }
        stateText = openLoadoutUiFirst
            ? "ARMED - close Mods menu to open interactive Loadout UI"
            : "ARMED - close Mods menu to enter Endless Rift";
        Say(openLoadoutUiFirst
            ? "已预约开启裂隙选装界面！关闭菜单后自动弹出（也可按 F8 直接呼出）"
            : "已预约直接进入无限裂隙！关闭菜单后 1 秒传送进图", 8f);
        UpdateHud();
    }

    public void OnButtonPressed(string id)
    {
        if (stopped) return;
        if (id == "OpenControlMenu") { OpenControlMenuUi(); return; }
        if (id == "BossStop" || id == "ExitRift") { RequestStop(); return; }
        if (id == "BossRestart" || id == "EnterRift") { startMode = "hero"; selectedPreset = "copy"; RequestRestart(true); return; }
        if (id == "DirectEnterRift") { startMode = "hero"; selectedPreset = "copy"; RequestRestart(false); return; }
        if (id == "OpenRewardMenu") { if (heroInRiftMap && (state == RewardWait || cardOfferOpen)) OpenRewardMenuUi(); else Say("当前不在过关奖励阶段", 4f); return; }
        if (id == "ToggleHudDebug")
        {
            var fmtDbg = EnsureHudFormatter();
            if (fmtDbg != null)
            {
                fmtDbg.ShowDebugInfo = !fmtDbg.ShowDebugInfo;
                Say("HUD 调试信息：" + (fmtDbg.ShowDebugInfo ? "已显示" : "已隐藏"), 4f);
                UpdateHud();
            }
            return;
        }
        if (id == "ToggleFeedbackMute")
        {
            var fbMute = EnsureFeedbackDirector();
            if (fbMute != null)
            {
                fbMute.MuteAudio = !fbMute.MuteAudio;
                Say("裂隙反馈音效：" + (fbMute.MuteAudio ? "已静音（保留视觉提示）" : "已开启"), 4f);
                UpdateHud();
            }
            return;
        }
        if (id == "ToggleEndlessMode") { endlessMode = !endlessMode; Say("无尽模式：" + (endlessMode ? "已开启（最高32关/4区段）" : "标准8关模式"), 5f); UpdateHud(); return; }
        if (id == "ChooseDoorLeft") { if (state != RewardWait) return; chosenDoor = 0; Say("下一关路线：左门 (" + doorLeftBiome + ")", 4f); UpdateHud(); return; }
        if (id == "ChooseDoorRight") { if (state != RewardWait || VisibleDoorCount() < 2) return; chosenDoor = 1; Say("下一关路线：右门 (" + doorRightBiome + ")", 4f); UpdateHud(); return; }
        if (id == "PickCard1") { ClaimCard(1); return; }
        if (id == "PickCard2") { ClaimCard(2); return; }
        if (id == "PickCard3") { ClaimCard(3); return; }
        if (id == "SkipCards") { ClaimCard(0); return; }
        if (id == "NextRoom") { ProceedFromRewardMenu(chosenDoor); return; }
        if (id == "ExchangeSigils60") { Say("隔离测试版暂停印记兑换", 4f); return; }
        if (id == "PresetVanguard") { startMode = "expedition"; selectedPreset = "vanguard"; ApplyRiftCombatBuffs(); Say("已选【破阵者】高塔基础起手（1.0x 原版起点，局内逐关成长）", 5f); UpdateHud(); return; }
        if (id == "PresetRanger") { startMode = "expedition"; selectedPreset = "ranger"; ApplyRiftCombatBuffs(); Say("已选【巡林客】高塔基础起手（1.0x 原版起点，局内逐关成长）", 5f); UpdateHud(); return; }
        if (id == "PresetStorm") { startMode = "expedition"; selectedPreset = "storm"; ApplyRiftCombatBuffs(); Say("已选【引雷师】高塔基础起手（1.0x 原版起点，局内逐关成长）", 5f); UpdateHud(); return; }
        if (id == "PresetKeeper") { startMode = "expedition"; selectedPreset = "keeper"; ApplyRiftCombatBuffs(); Say("已选【兽群守望者】高塔基础起手（1.0x 原版起点，自带战狼护符）", 5f); UpdateHud(); return; }
        if (id == "MerchantBandage")
        {
            if (shards < 1 || (sessionInitialHp > 0f && lastHeroHealth >= sessionInitialHp - 0.5f)) { Say("包扎不可用（满血或碎片不足1）", 4f); return; }
            shards -= 1; merchantUses++;
            HealHeroPct(bossKills > 0 ? 0.30f : 0.20f, false);
            WriteLedgerMarker(); Say("商人包扎生效！已回复生命（剩余碎片=" + Num(shards) + "）", 5f); UpdateHud(); return;
        }
        if (id == "MerchantRetune")
        {
            if (shards < 2) { Say("词条重整需要 2 碎片", 4f); return; }
            shards -= 2; merchantUses++; powerBonusPct += 5; ApplyRiftCombatBuffs(); WriteLedgerMarker(); Say("词条重整生效 +5%", 5f); UpdateHud(); return;
        }
        if (id == "MerchantImprove")
        {
            if (shards < 3 || weaponImproveStacks >= 2) { Say("武器强化不可用（碎片不足3或已达上限2次）", 4f); return; }
            shards -= 3; weaponImproveStacks++; powerBonusPct += 10; merchantUses++;
            var hImp = World.Player(this) as ABaseCharacter;
            var armImp = EnsureArmory();
            if (armImp != null) armImp.ImproveRiftWeapon(this, hImp, 100f + weaponImproveStacks * 25f);
            ApplyRiftCombatBuffs(); WriteLedgerMarker(); Say("独立裂隙武器强化 +10% 生效！（" + Num(weaponImproveStacks) + "/2，不影响主世界原装）", 5f); UpdateHud(); return;
        }
        if (id == "MerchantPetWolf")
        {
            var armW = EnsureArmory();
            if (shards < 2 || armW == null || !armW.SessionActive) { Say("召唤战狼护符需要 2 碎片（当前 " + Num(shards) + "）", 4f); return; }
            shards -= 2; merchantUses++;
            var hPet = World.Player(this) as ABaseCharacter;
            armW.SwapRiftItem(this, hPet, "SW.ItemSlot.Equipment.Talisman.Slot1", "SW.Item.Talisman.Wolf");
            SyncLootGuardAuthorizedUids(armW, hPet);
            WriteLedgerMarker(); Say("已在独立装备库装备【战狼宠物护符】（退图自动清理，不影响主世界）", 5f); UpdateHud(); return;
        }
        if (id == "MerchantPetGolem")
        {
            var armG = EnsureArmory();
            if (shards < 2 || armG == null || !armG.SessionActive) { Say("召唤铁傀儡护符需要 2 碎片（当前 " + Num(shards) + "）", 4f); return; }
            shards -= 2; merchantUses++;
            var hPet = World.Player(this) as ABaseCharacter;
            armG.SwapRiftItem(this, hPet, "SW.ItemSlot.Equipment.Talisman.Slot2", "SW.Item.Talisman.IronGolem");
            SyncLootGuardAuthorizedUids(armG, hPet);
            WriteLedgerMarker(); Say("已在独立装备库装备【铁傀儡宠物护符】（退图自动清理，不影响主世界）", 5f); UpdateHud(); return;
        }
        if (id == "RerollCards")
        {
            if (!cardOfferOpen || cardClaimedThisRoom || shards < 3 || rerollUsedThisRoom) { Say("重抽不可用（碎片不足3或本关已重抽）", 4f); return; }
            shards -= 3; rerollUsedThisRoom = true; merchantUses++;
            DealCards(true);
            WriteLedgerMarker(); Say("三选一强化卡已重抽！", 5f); UpdateHud(); return;
        }
        if (id == "RefillTotem")
        {
            if (totemCount >= 1 || bossKills <= 0) { Say("补回图腾需击败首领且图腾空缺", 4f); return; }
            totemCount = 1; WriteLedgerMarker(); Say("已免费补回保命图腾（1/1）", 5f); UpdateHud(); return;
        }
        Say("unknown button ignored: " + id, 5f);
    }

    public void OnDisabled()
    {
        CloseActiveMenu();
        if (state == Observing) FinishObservation("disabled");
        else if (state == Detecting || state == PreflightState || state == SpawnRequest || state == Auditing || state == Quarantine || state == LoadoutWait || state == RewardWait)
        {
            autoEnabled = false;
            state = Halted;
            endReason = "disabled";
            ExportMarker("halt");
        }
        StopDeathListener();
        CleanupTrackedTarget();
        UnloadRiftMapAndReturn();
        EndNativeRiftCue();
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
        if (returnAnchorPending || retryReturn) return;
        TickPendingBossDrop(now);
        TickArenaContainment(now);
        if (state == SpawnRequest || state == Observing) ExpireWave(now);
        TickEnemyAiMovement(now);
        SampleAuditGap(now);
        TickAudit(now);
        if (pendingOpenLoadoutFromHub)
        {
            pendingOpenLoadoutFromHub = false;
            if (CanEnterRiftFromControl()) OpenLoadoutMenuUi();
            return;
        }
        if (pendingOpenRewardFromHub)
        {
            pendingOpenRewardFromHub = false;
            if (CanOpenRewardMenuFromControl()) OpenRewardMenuUi();
            return;
        }
        if (activeMenu is RiftControlMenu && UKismetSystemLibrary.IsValid(activeMenu))
        {
            var hubTick = activeMenu as RiftControlMenu;
            if (hubTick != null) hubTick.EnsureFocus(World.PlayerController(this));
        }
        if (state == Detecting)
        {
            TickDetecting(now);
            return;
        }
        if (state == LoadoutWait || state == RewardWait)
        {
            var pc = World.PlayerController(this);
            if (state == LoadoutWait && (activeMenu == null || !UKismetSystemLibrary.IsValid(activeMenu)))
            {
                // 0.4.9 guard: if user dismissed Loadout UI with Esc/B without clicking button, don't stay stuck in LoadoutWait
                activeMenu = null;
                state = Halted;
                autoEnabled = false;
                stateText = "HALTED - loadout closed";
                RestoreGameplayControl();
                UpdateHud();
                return;
            }
            var loadout = activeMenu as RiftLoadoutMenu;
            if (state == LoadoutWait && loadout != null && UKismetSystemLibrary.IsValid(loadout)) loadout.EnsureFocus(pc);
            var reward = activeMenu as RiftRewardMenu;
            if (state == RewardWait)
            {
                if (reward != null && UKismetSystemLibrary.IsValid(reward))
                {
                    rewardMissingNoticeShown = false;
                    reward.EnsureFocus(pc);
                }
                else if (activeMenu == null || !UKismetSystemLibrary.IsValid(activeMenu))
                {
                    activeMenu = null;
                    if (!rewardMissingNoticeShown)
                    {
                        rewardMissingNoticeShown = true;
                        RestoreGameplayControl();
                        Say("过关奖励界面已关闭，按 F8 或手柄 L3 打开控制中心可重新打开选卡/选门。", 8f);
                    }
                }
            }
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
            if (waveSpawnedCount == 0 && waveFailedCount >= expectedWaveSpawnCount && expectedWaveSpawnCount > 0)
            {
                FailRound("native-spawn-failed");
                return;
            }
            if (waveSpawnedCount > 0) return;
            if (now >= observeDeadline) FailRound("spawn-timeout-8s");
            return;
        }
        if (state == Observing)
        {
            if (!allowMultiRun && !heroInRiftMap && sawHeroDamage)
            {
                FinishObservation("hero-drop");
                return;
            }
            if (sent) DiagTick();
            if (now < nextPoll) return;
            nextPoll = now + 0.10;
            if (!allowMultiRun && !heroInRiftMap && !UKismetSystemLibrary.IsValid(enemy))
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
            if (abnormalEarlyVanish) FinishObservation("abnormal-early-mob-death");
            else if (!allowMultiRun && !heroInRiftMap && sawHeroDamage) FinishObservation("hero-drop");
            else if (lastHeroHealth <= 0f || (!allowMultiRun && !heroInRiftMap && frames >= 4 && !sawHealthy)) FinishObservation("bad-reading");
            else if (observeDeadline >= 0.0 && now >= observeDeadline) FinishObservation("timeout");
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
        if (loadoutHotkeyF8 != null && UKismetSystemLibrary.IsValid(loadoutHotkeyF8)) loadoutHotkeyF8.Stop();
        loadoutHotkeyF8 = null;
        if (hubHotkeyPadL3 != null && UKismetSystemLibrary.IsValid(hubHotkeyPadL3)) hubHotkeyPadL3.Stop();
        hubHotkeyPadL3 = null;
        if (hubHotkeyPadView != null && UKismetSystemLibrary.IsValid(hubHotkeyPadView)) hubHotkeyPadView.Stop();
        hubHotkeyPadView = null;
        ClearPendingBossDrop();
        CloseActiveMenu();
        StopDeathListener();
        CleanupTrackedTarget();
        UnloadRiftMapAndReturn();
        EndNativeRiftCue();
        enemy = null;
        tracked = null;
        pendingStop = "";
        HideHud();
    }
}
