using NeoRune;
using System.Collections.Generic;
using UE.AIModule;
using UE.CommonUI;
using UE.CoreUObject;
using UE.Dungeons;
using UE.Engine;
using UE.GameplayAbilities;
using UE.GameplayMessageRuntime;
using UE.GameplayTags;
using UE.NavigationSystem;
using UE.SlateCore;
using UE.SpicewoodGAS;
using UE.SWCoreGAS;
using UE.SWCoreGameplay;
using UE.SWCoreTypes;
using UE.UMG;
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
        Owner = owner; SpawnTag = tag; TagString = tagStr; SlotIndex = slotIndex;
        OnPostConstruct += OnOwnConstructed; OnPostSpawn += OnOwnSpawned; OnFailedSpawn += OnOwnFailed;
    }

    void OnOwnConstructed(AActor actor) { Owner?.HandleConstructed(this, actor); }
    void OnOwnSpawned(AActor actor)
    {
        if (DiscardOnSpawn) { if (Owner != null && UKismetSystemLibrary.IsValid(Owner)) Owner.DiscardLateSpawn(actor); Unbind(); return; }
        Owner?.HandleSpawned(this, actor);
    }
    void OnOwnFailed(TSoftClassPtr<AActor> cls, AActor a) { if (DiscardOnSpawn) { Unbind(); return; } Owner?.HandleFailed(this); }
    public void Unbind() { OnPostConstruct -= OnOwnConstructed; OnPostSpawn -= OnOwnSpawned; OnFailedSpawn -= OnOwnFailed; Owner = null; }
}

public class RiftBossProbeHud : ScreenWidget
{
    UTextBlock body;
    UBorder frame;

    public static RiftBossProbeHud Open(UObject ctx)
    {
        var w = UWidgetBlueprintLibrary.Create(ctx, Unreal.ClassOf<RiftBossProbeHud>(), World.PlayerController(ctx)) as RiftBossProbeHud;
        if (w == null || !w.Build()) return null;
        w.ShowAt(new FVector2D { X = 0, Y = 88 }, new FVector2D { X = 0.5f, Y = 0 }, ScreenWidget.UnderGameUI);
        return w;
    }

    bool Build()
    {
        var tree = WidgetTree ?? (WidgetTree = UGameplayStatics.SpawnObject(Unreal.ClassOf<UWidgetTree>(), this) as UWidgetTree);
        frame = UGameplayStatics.SpawnObject(Unreal.ClassOf<UBorder>(), tree) as UBorder;
        body = UGameplayStatics.SpawnObject(Unreal.ClassOf<UTextBlock>(), tree) as UTextBlock;
        if (tree == null || frame == null || body == null) return false;
        var f = body.Font; f.Size = 20; body.SetFont(f);
        SetAccent(1f, 0.86f, 0.56f);
        frame.SetBrushColor(new FLinearColor { R = 0.04f, G = 0.05f, B = 0.09f, A = 0.90f });
        frame.SetPadding(new FMargin { Left = 28, Top = 14, Right = 28, Bottom = 14 });
        frame.AddChild(body);
        tree.RootWidget = frame;
        return true;
    }

    public void SetAccent(float r, float g, float b)
    {
        body?.SetColorAndOpacity(new FSlateColor { SpecifiedColor = new FLinearColor { R = r, G = g, B = b, A = 1f }, ColorUseRule = ESlateColorStylingMode.UseColor_Specified });
    }

    public void SetStatus(string text) { body?.SetText(text); }
}

[ModSetting.Heading("Endless Rift 0.5.0 - 《无尽裂隙》独立控制中心")]
[ModSetting.Text("按键盘 [F8] 或手柄 [L3 / 视图键] 开关独立总控台（含测试角色清包仅留普通剑、恢复音量、流派进图）。仅限测试角色。")]
[ModSetting.EventButton("OpenControlMenu", "备用入口：打开《无尽裂隙》独立外部控制面板", ButtonText = "打开独立总控 UI")]
public partial class ModActor : AActor, IModSettings
{
    const int Detecting = 0, PreflightState = 1, SpawnRequest = 2, Observing = 3, Auditing = 4, Quarantine = 5, Completed = 6, Halted = 7, LoadoutWait = 8, RewardWait = 9;
    const int MaxRounds = 8, RoomsPerSector = 8, EndlessMaxRounds = 32;
    const double DetectDwellSeconds = 1.0, SpawnTimeoutSeconds = 8.0, PollSeconds = 0.25, AuditSeconds = 1.0, QuarantineSeconds = 1.5, MinRiftKillDwellSeconds = 0.20, AiChasePollSeconds = 0.75;
    const float RiftDimX = 0f, RiftDimY = 0f, RiftDimZ = 9500f, HeroFloorOffsetZ = 96f, KillVolumeDepthOffsetZ = 480f, KillzoneFallOffsetZ = 420f, CatastrophicVoidOffsetZ = 2600f;

    RiftBossTicket ticket;
    AActor enemy;
    List<RiftBossTicket> activeTickets = new List<RiftBossTicket>();
    List<AActor> activeEnemies = new List<AActor>();
    List<AActor> deadEnemies = new List<AActor>();
    List<AActor> healthySeenEnemies = new List<AActor>();
    Dictionary<AActor, string> enemyTagMap = new Dictionary<AActor, string>();
    List<FVector> activeWaveSpawnPoints;

    RiftBossProbeHud hud;
    UCommonActivatableWidget activeMenu;
    UAsyncAction_ListenForGameplayMessage deathListener;
    RiftArmory armory;
    RiftArenaBuilder arenaBuilder;
    RiftLootGuard lootGuard;
    RiftEnemyRoster enemyRoster;
    RiftFinalBoss finalBoss;
    RiftAtmosphereGuard atmosphereGuard;
    RiftHudFormatter hudFormatter;
    RiftFeedbackDirector feedbackDirector;

    // 0.5.0 Bug #3 Fix: Strictly defer death processing out of UIPlayerDied callback stack!
    bool pendingHeroDeath;
    double pendingHeroDeathAt = -1.0;

    // 0.5.0 Bug #5 Fix: Temporary invisible Overworld streaming safety pad so hero never falls or swaps gear inside Rift!
    AStaticMeshActor returnSafetyPad;
    bool returnStreamWakeSent;
    double returnHoldUntil = -1.0;
    double delayedPadDestroyAt = -1.0;
    bool returnAnchorPending;
    bool retryReturn;
    int returnAttempts;
    ABaseCharacter anchorOwner;
    bool hasReturnAnchor;
    FVector heroReturnLocation;
    FRotator heroReturnRotation;
    FVector roomSafeFloorLocation;

    AStaticMeshActor pendingBossDropActor;
    FVector pendingBossDropLoc;
    string pendingBossDropTag = "", pendingBossDropName = "";
    bool pendingBossDropActive, pendingBossDropPromptShown;
    double nextBossDropCheckAt;
    KeyListener dropKeyF, dropKeyGamepad, loadoutHotkeyF8, hubHotkeyPadL3, hubHotkeyPadView;

    AKillBlockVolume roomKillVolume;
    bool nativeRiftCueActive;
    AActor nativeRiftCueTarget;
    double nativeRiftCueUntil = -1.0;
    int nativeRiftCueCount;
    bool cameraLagRestorePending;
    double cameraLagRestoreAt = -1.0;
    bool savedCameraLag, savedCameraRotLag;
    int cameraSnapCount;
    bool navMeshReady;
    int navBoundsRefreshCount, aiChaseOrdersIssued, aggroConfiguredCount, nativeStateTreeActiveCount, detourOrdersIssued, enemyContainmentRescues, fallRescues, nativeKillzoneEvents, safePositionsSeedCount, nativeMobSpawnFxCount;
    double nextAiChasePoll, lastKillzoneEventAt = -10.0, lastRescueAt = -10.0, nextLootScanAt;
    bool dimensionLightingActive, armoryRecoveryChecked, heroInRiftMap, riftMapReady;
    string activeMapSource = "overworld", activeCompositionId = "none", lastRenderedHudText = "";

    int state = Detecting, roundNo, completedRounds, runNumber = 1, normalKills, bossKills, clearedRooms, virtualScore;
    int expectedWaveSpawnCount, waveSpawnedCount, waveFailedCount, waveKilledCount, waveIndex = 1, wavesInRoom = 1, waveKillsTotal, waveSeedCounter;
    bool bossFallbackUsed, r8TargetBossPassed, r8FallbackUsed, roomKillConfirmed, allowMultiRun, stopped, autoEnabled = true, manualStopRequested;
    bool bossKillConfirmed, teardownIssued, sawHealthy, heroBuffApplied, endlessMode;
    double observeDeadline, spawnedAt, nextPoll, detectSince = -1, detectNextPoll, auditAt, quarantineDeadline, quarantineNextPoll, readyAt;
    int detectGood, checks, issuedCount, gameplayControlRestoreCount;
    float lastHeroHealth = -1f, sessionInitialHp = -1f, currentAppliedMul = 1f;
    string sessionKey = "", selectedTag = "", selectedLabel = "", stateText = "READY", resultText = "", endReason = "none", pendingStop = "", saved = "", lastClaimedCardBanner = "", pendingRewardFocusKey = "";
    ABaseCharacter subject;

    string startMode = "hero", selectedPreset = "copy", doorLeftBiome = "surface", doorRightBiome = "edge", activeBiome = "surface";
    bool doorRightRisk, cardOfferOpen, cardClaimedThisRoom, cardIsBossOffer, rerollUsedThisRoom, loadoutMenuPending, pendingOpenLoadoutFromHub, pendingOpenRewardFromHub, rewardMenuOpen, rewardMissingNoticeShown;
    string cardChoice0 = "", cardChoice1 = "", cardChoice2 = "";
    int chosenDoor, totemCount = 1, shards, weaponImproveStacks, powerBonusPct, sealedBossCount, sealedGroups, sigils, cardsPickedTotal, sectorIndex = 1, sectorHpScalePct = 100, sectorDmgScalePct = 100;
    double totemGraceUntil = -1.0;

    // Nav trace fields (025)
    double navStartedAt;
    int firstReadyMs, longestStallMs, navChanges, navSamples, stallX, stallY;
    bool firstProjection, navReportOpen;

    protected override void ReceiveBeginPlay()
    {
        stopped = false;
        sessionKey = NewKey();
        roundNo = 0; completedRounds = 0; runNumber = 1;
        state = Detecting; allowMultiRun = false; autoEnabled = false;
        stateText = "READY - press F8 or Gamepad L3 / View";
        loadoutHotkeyF8 = Input.OnKey(this, "F8"); if (loadoutHotkeyF8 != null) loadoutHotkeyF8.Pressed += OpenControlMenuUi;
        hubHotkeyPadL3 = Input.OnKey(this, "Gamepad_LeftThumbstick"); if (hubHotkeyPadL3 != null) hubHotkeyPadL3.Pressed += OpenControlMenuUi;
        hubHotkeyPadView = Input.OnKey(this, "Gamepad_Special_Left"); if (hubHotkeyPadView != null) hubHotkeyPadView.Pressed += OpenControlMenuUi;
        LoadRiftProfile();
        ResetRoundFields();
        EnsureArmory(); EnsureArenaBuilder(); EnsureDeathListener();
        UpdateHud();
    }

    RiftArmory EnsureArmory() { if (armory == null || !UKismetSystemLibrary.IsValid(armory)) armory = UGameplayStatics.SpawnObject(Unreal.ClassOf<RiftArmory>(), this) as RiftArmory; armory?.EnsureLists(); return armory; }
    RiftArenaBuilder EnsureArenaBuilder() { if (arenaBuilder == null || !UKismetSystemLibrary.IsValid(arenaBuilder)) arenaBuilder = UGameplayStatics.SpawnObject(Unreal.ClassOf<RiftArenaBuilder>(), this) as RiftArenaBuilder; arenaBuilder?.EnsureLists(); return arenaBuilder; }
    RiftLootGuard EnsureLootGuard() { if (lootGuard == null || !UKismetSystemLibrary.IsValid(lootGuard)) lootGuard = UGameplayStatics.SpawnObject(Unreal.ClassOf<RiftLootGuard>(), this) as RiftLootGuard; lootGuard?.EnsureLists(); return lootGuard; }
    RiftEnemyRoster EnsureEnemyRoster() { if (enemyRoster == null || !UKismetSystemLibrary.IsValid(enemyRoster)) enemyRoster = UGameplayStatics.SpawnObject(Unreal.ClassOf<RiftEnemyRoster>(), this) as RiftEnemyRoster; enemyRoster?.EnsureLists(); return enemyRoster; }
    RiftFinalBoss EnsureFinalBoss() { if (finalBoss == null || !UKismetSystemLibrary.IsValid(finalBoss)) finalBoss = UGameplayStatics.SpawnObject(Unreal.ClassOf<RiftFinalBoss>(), this) as RiftFinalBoss; finalBoss?.EnsureLists(); return finalBoss; }
    RiftAtmosphereGuard EnsureAtmosphereGuard() { if (atmosphereGuard == null || !UKismetSystemLibrary.IsValid(atmosphereGuard)) atmosphereGuard = UGameplayStatics.SpawnObject(Unreal.ClassOf<RiftAtmosphereGuard>(), this) as RiftAtmosphereGuard; return atmosphereGuard; }
    RiftHudFormatter EnsureHudFormatter() { if (hudFormatter == null || !UKismetSystemLibrary.IsValid(hudFormatter)) hudFormatter = UGameplayStatics.SpawnObject(Unreal.ClassOf<RiftHudFormatter>(), this) as RiftHudFormatter; return hudFormatter; }
    RiftFeedbackDirector EnsureFeedbackDirector() { if (feedbackDirector == null || !UKismetSystemLibrary.IsValid(feedbackDirector)) feedbackDirector = UGameplayStatics.SpawnObject(Unreal.ClassOf<RiftFeedbackDirector>(), this) as RiftFeedbackDirector; return feedbackDirector; }

    void GetActiveRoomHalfExtents(out double hw, out double hd)
    {
        if (arenaBuilder != null && arenaBuilder.HalfWidth > 0 && arenaBuilder.HalfDepth > 0) { hw = arenaBuilder.HalfWidth; hd = arenaBuilder.HalfDepth; return; }
        int s = RoomSlotInSector(roundNo);
        hw = s == 8 ? 2600 : (s == 4 ? 2300 : 1800);
        hd = s == 8 ? 2000 : (s == 4 ? 1800 : 1400);
    }

    List<AActor> GetArenaIgnoredActors()
    {
        var ig = new List<AActor>();
        if (arenaBuilder != null && arenaBuilder.SpawnedActors != null) ig.AddRange(arenaBuilder.SpawnedActors);
        if (pendingBossDropActor != null) ig.Add(pendingBossDropActor);
        if (returnSafetyPad != null) ig.Add(returnSafetyPad);
        return ig;
    }

    void SyncLootGuardAuthorizedUids(RiftArmory arm, ABaseCharacter hero)
    {
        var lg = EnsureLootGuard();
        if (lg != null && lg.SessionActive && arm != null && arm.RiftOwnedUids != null) lg.SyncAuthorizedRiftUids(arm.RiftOwnedUids, hero);
    }

    string NewKey() { int ms = (int)(World.RealTime(this) * 1000.0); return "s" + Num(ms < 0 ? -ms : ms); }

    // ---- UI Data Getters & Actions ----
    public string GetLoadoutSummaryText() { return "第 " + Num(runNumber) + " 局 | 图腾 " + Num(totemCount) + "/1 | 独立装备库隔离"; }
    public bool IsCardClaimedThisRoom() { return cardClaimedThisRoom; }
    public string GetPendingRewardFocusKey() { return pendingRewardFocusKey ?? ""; }
    public void SetPendingRewardFocusKey(string k) { pendingRewardFocusKey = k ?? ""; }
    public bool CanUseReroll() { return !cardClaimedThisRoom && !rerollUsedThisRoom && shards >= 3; }
    public bool CanUseMerchantBandage() { return shards >= 1; }
    public bool CanUseMerchantImprove() { return shards >= 3 && weaponImproveStacks < 2; }
    public bool CanUseMerchantPet() { return shards >= 2; }
    public string GetArmorySummaryText() { return armory != null ? armory.GetSummaryText() : ""; }
    public string GetClaimedCardBannerText() { return lastClaimedCardBanner ?? ""; }
    public string GetRewardTitleText() { return "第 " + Num(roundNo) + " 关肃清！选择强化卡与下一关路线"; }
    public string GetRewardSummaryText() { return "碎片：" + Num(shards) + " | 图腾：" + Num(totemCount) + "/1 | 战力：" + HpText(currentAppliedMul) + "x | 选卡：" + (cardClaimedThisRoom ? "已领" : "待选"); }
    public string GetCardLabel(int i) { return CardText(CardAt(i)); }
    public int VisibleDoorCount() { return IsBossRoom(roundNo + 1) ? 1 : 2; }
    public bool CanEnterRiftFromControl() { return !heroInRiftMap && !retryReturn && !returnAnchorPending; }
    public bool CanOpenRewardMenuFromControl() { return heroInRiftMap && (state == RewardWait || cardOfferOpen); }
    public bool CanExitRiftFromControl() { return heroInRiftMap || retryReturn || returnAnchorPending; }
    public bool CanStopRiftFromControl() { return autoEnabled || heroInRiftMap || state == LoadoutWait || state == RewardWait || state == Observing || state == SpawnRequest; }
    public bool IsEndlessModeEnabled() { return endlessMode; }
    public bool IsHudDebugEnabled() { var f = EnsureHudFormatter(); return f != null && f.ShowDebugInfo; }
    public bool IsFeedbackMuted() { var f = EnsureFeedbackDirector(); return f != null && f.MuteAudio; }

    public string GetControlSummaryText()
    {
        return (heroInRiftMap ? ("当前在裂隙第 " + Num(roundNo) + "/" + Num(ActiveRoomLimit()) + " 房") : "当前在主世界") + " | 碎片 " + Num(shards) + " | 战力 " + HpText(currentAppliedMul) + "x | 状态：" + stateText;
    }

    public string GetLightControlDiagLine()
    {
        var arm = EnsureArmory();
        string p = arm != null ? arm.DescribePendingState(this) : "none";
        return p != "none" ? ("待恢复锁：" + p + "（进图自动安全处理）") : "隔离状态正常（退图先确认落地再还原装备与清裂隙包）";
    }

    public string GetEquipmentCompareText(int cardIndex)
    {
        string cid = CardAt(cardIndex);
        return "【对比卡 " + Num(cardIndex) + "】" + (string.IsNullOrEmpty(cid) ? "本关选卡已锁定" : CardText(cid)) + "\n【当前面板】倍率 " + HpText(currentAppliedMul) + "x | 攻击 +" + Num(powerBonusPct) + "% | 升阶 " + Num(weaponImproveStacks) + "/2 | 碎片 " + Num(shards);
    }

    string CardAt(int i) { return i == 1 ? cardChoice0 : (i == 2 ? cardChoice1 : (i == 3 ? cardChoice2 : "")); }

    int PickSeed(string key, int room, int stream)
    {
        int len = string.IsNullOrEmpty(key) ? 0 : key.Length;
        int h = room * 73856093 ^ stream * 19349663 ^ runNumber * 83492791 ^ (len * 26544357);
        return h & 0x7fffffff;
    }

    void DealCards(bool reroll)
    {
        var pool = Pool(cardIsBossOffer);
        int seed = PickSeed(sessionKey, roundNo, reroll ? 11 : 7);
        var picks = new List<string>();
        while (picks.Count < 3 && pool.Count > 0)
        {
            int idx = seed % pool.Count;
            picks.Add(pool[idx]);
            pool.RemoveAt(idx);
            seed = (seed * 1103515245 + 12345) & 0x7fffffff;
        }
        cardChoice0 = picks.Count > 0 ? picks[0] : "";
        cardChoice1 = picks.Count > 1 ? picks[1] : "";
        cardChoice2 = picks.Count > 2 ? picks[2] : "";
        if (reroll) rerollUsedThisRoom = true;
    }

    public string GetDoorLabel(int side)
    {
        if (IsBossRoom(roundNo + 1)) return side == 0 ? ("首领房 · " + Num(ClearShards(true, false)) + " 碎片") : "";
        bool risk = side == 1;
        return BiomeLabel(risk ? doorRightBiome : doorLeftBiome) + (risk ? " · 3 波 · " : " · 2 波 · ") + Num(ClearShards(false, risk)) + " 碎片";
    }

    string BiomeLabel(string b) { return b == "boss" ? "首领" : (b == "sift" ? "裂隙深层" : (b == "below" ? "幽暗地底" : (b == "edge" ? "烈焰边缘" : "余烬表层"))); }

    // ---- Bug #2 & #4 Fixed Menu Opening / Focus / Audio Control ----
    void RestoreGameplayControl()
    {
        var pc = World.PlayerController(this);
        if (pc != null && UKismetSystemLibrary.IsValid(pc)) UWidgetBlueprintLibrary.SetInputMode_GameOnly(pc, true);
        UWidgetBlueprintLibrary.SetFocusToGameViewport();
        gameplayControlRestoreCount++;
    }

    void ActivateMenuInputMode(UWidget focusTarget)
    {
        var pc = World.PlayerController(this);
        if (pc != null && UKismetSystemLibrary.IsValid(pc))
        {
            UWidgetBlueprintLibrary.SetInputMode_GameAndUIEx(pc, focusTarget, EMouseLockMode.DoNotLock, false, false);
        }
    }

    public void RestoreGameAudioFromControl()
    {
        Sounds.Play(this, Sounds.MenuCloseTag);
        Say("已发送系统菜单解除压低信号，游戏音量应已恢复正常！", 5f);
    }

    public void ResetTestCharacterFromControl()
    {
        if (heroInRiftMap) { Say("请先退出裂隙回到主世界，再清理测试角色背包。", 6f); return; }
        var hero = World.Player(this) as ABaseCharacter;
        var arm = EnsureArmory();
        if (hero == null || arm == null) { Say("未找到有效玩家角色。", 5f); return; }
        int removed; string kept;
        if (arm.ResetTestCharacterToPlainSword(this, hero, out removed, out kept))
        {
            WriteFile("RGCLN050_" + sessionKey + "_rm" + Num(removed) + "_ok.png");
            Say("测试角色清理完成！已移除 " + Num(removed) + " 件历史/上锁装备，当前仅保留 1 把普通剑（" + kept + "）！", 8f);
        }
        else
        {
            Say("背包清理失败 [" + arm.LastFailReason + "]，未造成损坏。", 8f);
        }
        UpdateHud();
    }

    void CloseActiveMenu()
    {
        bool had = activeMenu != null || rewardMenuOpen;
        if (activeMenu != null) { GameUI.Close(activeMenu); activeMenu = null; }
        rewardMenuOpen = false;
        if (had) RestoreGameplayControl();
    }

    void OpenControlMenuUi()
    {
        if (stopped || retryReturn || returnAnchorPending) return;
        if (activeMenu is RiftControlMenu && UKismetSystemLibrary.IsValid(activeMenu)) { CloseActiveMenu(); return; }
        if (activeMenu != null && UKismetSystemLibrary.IsValid(activeMenu)) return;
        var opened = GameUI.Open(this, GameLayers.Modal, Unreal.ClassOf<RiftControlMenu>());
        if (opened == null) opened = GameUI.Open(this, GameLayers.InGameMenu, Unreal.ClassOf<RiftControlMenu>());
        if (opened == null) { Say("独立总控界面创建失败，请重试按 F8 或手柄 L3", 6f); return; }
        activeMenu = opened;
        var hub = opened as RiftControlMenu;
        ActivateMenuInputMode(hub != null && hub.MainNav != null ? (UWidget)hub.MainNav.GetButton(hub.MainNav.FocusedKey) : opened);
        if (hub != null) hub.EnsureFocus(World.PlayerController(this));
    }

    void OpenLoadoutMenuUi()
    {
        CloseActiveMenu();
        loadoutMenuPending = false;
        var opened = GameUI.Open(this, GameLayers.Modal, Unreal.ClassOf<RiftLoadoutMenu>());
        if (opened == null) opened = GameUI.Open(this, GameLayers.InGameMenu, Unreal.ClassOf<RiftLoadoutMenu>());
        if (opened == null) { state = Halted; autoEnabled = false; UpdateHud(); return; }
        state = LoadoutWait; stateText = "LOADOUT UI"; activeMenu = opened;
        var lo = opened as RiftLoadoutMenu;
        ActivateMenuInputMode(lo != null && lo.Nav != null ? (UWidget)lo.Nav.GetButton("preset:vanguard") : opened);
        if (lo != null) lo.EnsureFocus(World.PlayerController(this));
        UpdateHud();
    }

    // FIX #4: Open Reward Menu on GameLayers.Modal FIRST, detach Boss drop gamepad key listener, and force UI input + focus!
    void OpenRewardMenuUi()
    {
        PreviewDoors(roundNo + 1);
        state = RewardWait;
        rewardMenuOpen = true;
        rewardMissingNoticeShown = false;
        pendingRewardFocusKey = cardClaimedThisRoom ? "door:0" : "card:0";
        stateText = "REWARD UI";
        DetachBossDropKeys();
        var existing = activeMenu as RiftRewardMenu;
        if (existing != null && UKismetSystemLibrary.IsValid(existing))
        {
            existing.RefreshAllInPlace(pendingRewardFocusKey);
            ActivateMenuInputMode(existing.MainNav != null ? (UWidget)existing.MainNav.GetButton(pendingRewardFocusKey) : existing);
            UpdateHud();
            return;
        }
        CloseActiveMenu();
        rewardMenuOpen = true;
        activeMenu = GameUI.Open(this, GameLayers.Modal, Unreal.ClassOf<RiftRewardMenu>());
        var reward = activeMenu as RiftRewardMenu;
        if (reward != null)
        {
            ActivateMenuInputMode(reward.MainNav != null ? (UWidget)reward.MainNav.GetButton(pendingRewardFocusKey) : reward);
            reward.EnsureFocus(World.PlayerController(this));
        }
        UpdateHud();
    }

    public void NotifyControlMenuClosed() { activeMenu = null; RestoreGameplayControl(); }
    public void OpenLoadoutFromControl() { activeMenu = null; if (!CanEnterRiftFromControl()) { RestoreGameplayControl(); return; } startMode = "hero"; selectedPreset = "copy"; pendingOpenLoadoutFromHub = true; }
    public void DirectEnterFromControl() { activeMenu = null; if (!CanEnterRiftFromControl()) { RestoreGameplayControl(); return; } RestoreGameplayControl(); startMode = "hero"; selectedPreset = "copy"; RequestRestart(false); }
    public void OpenRewardFromControl() { activeMenu = null; if (!CanOpenRewardMenuFromControl()) { RestoreGameplayControl(); return; } pendingOpenRewardFromHub = true; }
    public void ConfirmLoadoutFromUi(string mode, string preset) { if (state != LoadoutWait) return; activeMenu = null; loadoutMenuPending = false; RestoreGameplayControl(); startMode = mode; selectedPreset = preset; RequestRestart(false); Say("已选定武装【" + preset + "】，开启裂隙传送门！", 6f); }
    public void CancelLoadoutUi() { if (state != LoadoutWait) return; activeMenu = null; loadoutMenuPending = false; RestoreGameplayControl(); state = Halted; autoEnabled = false; UpdateHud(); }

    public void ProceedFromRewardMenu(int doorChoice)
    {
        if (state != RewardWait || !rewardMenuOpen || doorChoice < 0 || doorChoice >= VisibleDoorCount()) return;
        if (!cardClaimedThisRoom) ClaimCard(0);
        activeMenu = null; rewardMenuOpen = false; pendingRewardFocusKey = "";
        RestoreGameplayControl();
        chosenDoor = doorChoice == 1 ? 1 : 0;
        ArmRound(World.RealTime(this));
    }

    void LoadRiftProfile()
    {
        RiftProfileSave p;
        if (ModSave.Load("RiftProfile", out p)) sigils = p.Sigils;
    }

    void ApplyRiftCombatBuffs()
    {
        if (!heroInRiftMap) return;
        var hero = World.Player(this) as ABaseCharacter;
        RiftBaseline start;
        if (hero == null || armory == null || !armory.SessionActive || !armory.Matches(this, hero) || !ModSave.Load(BaselineSlot, out start) || start.Owner != armory.Owner) return;
        currentAppliedMul = 1.0f + (powerBonusPct / 100f);
        heroBuffApplied = true;
        SetGrowth(hero, start, currentAppliedMul);
    }

    void SetGrowth(ABaseCharacter hero, RiftBaseline start, float factor)
    {
        var asc = hero != null ? hero.AbilitySystemComponent : null;
        if (asc == null) return;
        FGameplayAttribute attr;
        if (start.Melee >= 0f && USWCoreGASUtil.TryGetAttributeSlow(asc, "MeleeDamageMultiplier", out attr)) USWCoreGASUtil.SetNumericAttributeBase(asc, attr, start.Melee * factor);
        if (start.Ranged >= 0f && USWCoreGASUtil.TryGetAttributeSlow(asc, "RangedDamageMultiplier", out attr)) USWCoreGASUtil.SetNumericAttributeBase(asc, attr, start.Ranged * factor);
    }

    public void RestoreGrowth(ABaseCharacter hero, RiftBaseline start)
    {
        if (hero != World.Player(this) || string.IsNullOrEmpty(start.Owner) || start.Owner != ActiveOwner()) return;
        SetGrowth(hero, start, 1f);
        heroBuffApplied = false; currentAppliedMul = 1f;
    }

    void HealHeroPct(float pct, bool absHalf)
    {
        var hero = World.Player(this) as ABaseCharacter;
        if (hero == null || !UKismetSystemLibrary.IsValid(hero) || hero.AbilitySystemComponent == null) return;
        FGameplayAttribute attr;
        if (!USWCoreGASUtil.TryGetAttributeSlow(hero.AbilitySystemComponent, "Health", out attr)) return;
        bool found; float cur = hero.AbilitySystemComponent.GetGameplayAttributeValue(attr, out found);
        if (!found) return;
        float maxHp = sessionInitialHp > 0f ? sessionInitialHp : (cur > 0f ? cur : 100f);
        float next = absHalf ? (maxHp * 0.5f) : (cur + maxHp * pct);
        if (next > maxHp) next = maxHp;
        if (next > cur) { USWCoreGASUtil.SetNumericAttributeBase(hero.AbilitySystemComponent, attr, next); lastHeroHealth = next; }
    }

    void EnsureDeathListener()
    {
        if (deathListener != null || stopped) return;
        deathListener = GameEvents.Listen(this, GameChannels.UIPlayerDied, null, false);
        if (deathListener != null) deathListener.OnMessageReceived += OnPlayerDied;
    }

    void StopDeathListener()
    {
        if (deathListener == null) return;
        deathListener.OnMessageReceived -= OnPlayerDied;
        GameEvents.Stop(deathListener);
        deathListener = null;
    }

    // FIX #3 (Creeper explosion crash 0x5d): NEVER destroy/teardown/heal synchronously inside UIPlayerDied!
    // Defer all handling to ReceiveTick after the native explosion & death call stack completely unwinds.
    void OnPlayerDied(UAsyncAction_ListenForGameplayMessage message, FGameplayTag channel)
    {
        if (stopped || state == Detecting || state == LoadoutWait || state == RewardWait) return;
        if (state == PreflightState) { pendingStop = "pre-death"; return; }
        if (state == SpawnRequest) { pendingStop = "pending-death"; return; }
        if (pendingHeroDeath) return;
        pendingHeroDeath = true;
        pendingHeroDeathAt = World.RealTime(this) + 0.25;
    }

    void ProcessDeferredHeroDeath(double now)
    {
        if (!pendingHeroDeath || now < pendingHeroDeathAt) return;
        pendingHeroDeath = false;
        pendingHeroDeathAt = -1.0;
        if (stopped) return;
        if (state == Observing)
        {
            if (totemGraceUntil > now) return;
            resultText = "hero-death";
            Say("英雄阵亡，正在安全清理裂隙并传回主世界…", 8f);
            FinishObservation("hero-death");
        }
        else if (state == Auditing || state == Quarantine)
        {
            FinishSession("hero-death-after-cleanup", false);
        }
    }

    void Say(string msg, float sec) { GameUI.Toast(this, "EndlessRift: " + msg, sec); }
    void HideHud() { if (hud != null && UKismetSystemLibrary.IsValid(hud)) hud.Hide(); hud = null; lastRenderedHudText = ""; hudFormatter?.RecordPanelClosed(); }

    void UpdateHud()
    {
        if (stopped) return;
        var fmt = EnsureHudFormatter();
        if (hud == null || !UKismetSystemLibrary.IsValid(hud)) { hud = RiftBossProbeHud.Open(this); if (hud != null && fmt != null) fmt.RecordPanelOpened(); }
        if (hud == null) return;
        if ((state == Completed || state == Halted) && saved != "") { hud.SetStatus(RiftHudFormatter.ClampText(saved, RiftHudFormatter.MaxLineChars)); return; }
        if (activeBiome == "boss") hud.SetAccent(0.97f, 0.32f, 0.29f);
        else if (activeBiome == "sift") hud.SetAccent(0.66f, 0.33f, 0.97f);
        else if (activeBiome == "below") hud.SetAccent(0.22f, 0.74f, 0.97f);
        else if (activeBiome == "edge") hud.SetAccent(0.82f, 0.60f, 0.13f);
        else hud.SetAccent(0.25f, 0.73f, 0.31f);

        string text = (heroInRiftMap || allowMultiRun) && fmt != null
            ? fmt.FormatCombatHud(roundNo, ActiveRoomLimit(), RoomSlotInSector(roundNo), RoomName(roundNo), IsBossRoom(roundNo), false, -1, state == LoadoutWait, state == RewardWait, waveIndex, wavesInRoom, activeEnemies.Count, expectedWaveSpawnCount, shards, totemCount, currentAppliedMul, clearedRooms, r8FallbackUsed, activeCompositionId, stateText, feedbackDirector != null ? feedbackDirector.LastVisualCue : "")
            : RiftHudFormatter.ClampText("《无尽裂隙》0.5.0 · 按 [F8] 或手柄 [L3 / 视图键] 打开独立总控台", RiftHudFormatter.MaxLineChars);
        if (text != lastRenderedHudText) { lastRenderedHudText = text; hud.SetStatus(text); }
    }

    float ReadActorHpQuiet(AActor actor)
    {
        var ch = actor as ABaseCharacter;
        if (ch == null || !UKismetSystemLibrary.IsValid(ch) || ch.AbilitySystemComponent == null) return -1f;
        FGameplayAttribute attr;
        if (!USWCoreGASUtil.TryGetAttributeSlow(ch.AbilitySystemComponent, "Health", out attr)) return -1f;
        bool found; float val = ch.AbilitySystemComponent.GetGameplayAttributeValue(attr, out found);
        return found ? val : -1f;
    }

    void ResetRoundFields()
    {
        pendingStop = ""; checks = 0; issuedCount = 0; endReason = "none"; resultText = ""; saved = ""; manualStopRequested = false;
        bossKillConfirmed = false; teardownIssued = false; sawHealthy = false; roomKillConfirmed = false;
        rerollUsedThisRoom = false; cardOfferOpen = false; cardClaimedThisRoom = false; cardIsBossOffer = false;
        cardChoice0 = ""; cardChoice1 = ""; cardChoice2 = ""; lastClaimedCardBanner = "";
        waveIndex = 1; wavesInRoom = 1; expectedWaveSpawnCount = 0; waveSpawnedCount = 0; waveFailedCount = 0; waveKilledCount = 0;
        bossFallbackUsed = false; r8TargetBossPassed = false; r8FallbackUsed = false; activeCompositionId = "none";
        pendingHeroDeath = false; pendingHeroDeathAt = -1.0;
        activeTickets.Clear(); activeEnemies.Clear(); deadEnemies.Clear(); healthySeenEnemies.Clear(); enemyTagMap.Clear();
        activeWaveSpawnPoints?.Clear();
        finalBoss?.EndEncounter();
        ClearPendingBossDrop();
    }

    void UpdateActiveEnemyGroup()
    {
        if (activeEnemies.Count == 0) return;
        var dead = new List<AActor>();
        foreach (var foe in activeEnemies)
        {
            if (foe == null) { dead.Add(foe); continue; }
            if (!UKismetSystemLibrary.IsValid(foe))
            {
                if (!teardownIssued && healthySeenEnemies.Contains(foe))
                {
                    waveKilledCount++;
                    EnsureFeedbackDirector()?.TriggerKill(this, roomSafeFloorLocation, IsBossRoom(roundNo), "r" + Num(roundNo) + "_w" + Num(waveIndex) + "_k" + Num(waveKilledCount), World.RealTime(this));
                }
                dead.Add(foe);
                continue;
            }
            float fhp = ReadActorHpQuiet(foe);
            if (fhp > 0.01f) { if (!healthySeenEnemies.Contains(foe)) healthySeenEnemies.Add(foe); }
            else if (!teardownIssued && healthySeenEnemies.Contains(foe) && fhp >= 0f && fhp <= 0.01f)
            {
                waveKilledCount++;
                EnsureFeedbackDirector()?.TriggerKill(this, foe.K2_GetActorLocation(), IsBossRoom(roundNo), "r" + Num(roundNo) + "_w" + Num(waveIndex) + "_k" + Num(waveKilledCount), World.RealTime(this));
                dead.Add(foe);
            }
        }
        foreach (var d in dead) { activeEnemies.Remove(d); if (d != null && !deadEnemies.Contains(d)) deadEnemies.Add(d); }
        if (activeEnemies.Count > 0 && (enemy == null || !activeEnemies.Contains(enemy))) enemy = activeEnemies[0];
    }

    void Sample(double age)
    {
        int prevKills = waveKilledCount;
        stateText = "COMBAT R" + Num(roundNo) + " W" + Num(waveIndex) + "/" + Num(wavesInRoom) + " (" + Num(activeEnemies.Count) + " left)";
        UpdateActiveEnemyGroup();
        var hero = World.Player(this) as ABaseCharacter;
        if (!UKismetSystemLibrary.IsValid(hero)) hero = null;
        float hp = (enemy != null && UKismetSystemLibrary.IsValid(enemy)) ? ReadActorHpQuiet(enemy) : (activeEnemies.Count == 0 && waveKilledCount > 0 ? 0f : -1f);
        float heroHp = ReadActorHpQuiet(hero);
        if (hp > 0f) sawHealthy = true;

        bool allDone = expectedWaveSpawnCount > 0 && waveSpawnedCount > 0 && (waveSpawnedCount + waveFailedCount) >= expectedWaveSpawnCount;
        bool wiped = allDone && activeEnemies.Count == 0 && waveKilledCount >= waveSpawnedCount;
        bool lastZero = allDone && hp >= 0f && hp <= 0.01f && activeEnemies.Count <= 1 && (waveKilledCount + activeEnemies.Count) >= waveSpawnedCount;
        if (!teardownIssued && sawHealthy && (wiped || lastZero) && age >= MinRiftKillDwellSeconds) bossKillConfirmed = true;

        double now = World.RealTime(this);
        bool hadKill = waveKilledCount > prevKills;
        if (heroInRiftMap)
        {
            double hw, hd; GetActiveRoomHalfExtents(out hw, out hd);
            var lg = EnsureLootGuard();
            if (lg != null && lg.SessionActive && (hadKill || now >= nextLootScanAt))
            {
                nextLootScanAt = now + 0.15;
                lg.InterceptArenaDeathPointDrops(this, hero, roomSafeFloorLocation, hw, hd, GetArenaIgnoredActors());
            }
            if (hadKill && armory != null && armory.SessionActive) armory.ClampExperienceToBaseline(hero);
            if (RoomSlotInSector(roundNo) == 8 && finalBoss != null && finalBoss.EncounterActive)
                finalBoss.ObserveTick(this, enemy, roomSafeFloorLocation, hw, hd, hero, activeEnemies, lg);
        }
        // Pre-death totem trigger safely inside ReceiveTick (while hero is still alive >0 HP, never mid-death!)
        if (heroInRiftMap && totemCount > 0 && sessionInitialHp > 0f && heroHp > 0f && heroHp <= sessionInitialHp * 0.18f && now > totemGraceUntil)
        {
            totemCount = 0; totemGraceUntil = now + 3.0;
            HealHeroPct(0.55f, true);
            Say("保命图腾触发！生命已回复并开启 3 秒保护！", 7f);
            WriteLedgerMarker();
        }
        lastHeroHealth = heroHp;
        UpdateHud();
    }

    public void DiscardLateSpawn(AActor actor) { DestroyTracked(actor); }

    // FIX #3 Guard: Never call DeprecatedActorTeardown on invalid/already-dead/exploding actors!
    int DestroyTracked(AActor actor)
    {
        if (actor == null || actor == this || actor == World.Player(this) || !UKismetSystemLibrary.IsValid(actor)) return 0;
        float ahp = ReadActorHpQuiet(actor);
        if (ahp > 0.01f) USWGameplayUtil.DeprecatedActorTeardown(actor);
        if (UKismetSystemLibrary.IsValid(actor)) actor.K2_DestroyActor();
        return 1;
    }

    int CleanupTrackedTarget()
    {
        teardownIssued = true;
        foreach (var t in activeTickets)
        {
            if (t == null || t.DiscardOnSpawn) continue;
            if (!t.Ready && !t.Failed) { t.DiscardOnSpawn = true; RecordSpawn(t, "cancel"); } else t.Unbind();
        }
        activeTickets.Clear();
        if (ticket != null) { if (!ticket.DiscardOnSpawn) ticket.Unbind(); ticket = null; }
        int issued = 0;
        foreach (var f in activeEnemies) issued += DestroyTracked(f);
        foreach (var d in deadEnemies) if (d != null && UKismetSystemLibrary.IsValid(d)) issued += DestroyTracked(d);
        if (enemy != null && UKismetSystemLibrary.IsValid(enemy)) issued += DestroyTracked(enemy);
        if (issued == 0 && waveKilledCount > 0) issued = waveKilledCount;
        activeEnemies.Clear(); deadEnemies.Clear(); healthySeenEnemies.Clear(); enemy = null;
        return issued;
    }

    int ActiveRoomLimit() { return endlessMode ? EndlessMaxRounds : MaxRounds; }
    int RoomSlotInSector(int r) { return r <= 0 ? 0 : (((r - 1) % RoomsPerSector) + 1); }
    bool IsBossRoom(int r) { int s = RoomSlotInSector(r); return s == 4 || s == 8; }
    string RoomName(int r) { string[] ns = { "R0", "R1-EmberGate", "R2-AshChannel", "R3-CinderVault", "R4-MidBossSluice", "R5-ScorchedBridge", "R6-SlagBasin", "R7-ObsidianWeir", "R8-FinalBossCore" }; int s = RoomSlotInSector(r); return s >= 1 && s <= 8 ? ns[s] : "R0"; }
    float RoomCenterX(int r) { float[] xs = { 0, 0, 4400, 8800, 13700, 18600, 23000, 27400, 32600 }; int s = RoomSlotInSector(r); return s >= 1 && s <= 8 ? xs[s] : 0; }
    float RoomEntryX(int r) { float[] xs = { -1480, RiftArenaBuilder.EntryX, 2920, 7320, 11720, 17120, 21520, 25920, 30320 }; int s = RoomSlotInSector(r); return s >= 1 && s <= 8 ? xs[s] : -1480; }

    void UpdateSectorScaling(int r)
    {
        sectorIndex = r <= 0 ? 1 : (((r - 1) / RoomsPerSector) + 1);
        sectorHpScalePct = 100 + (sectorIndex - 1) * 10;
        int dmg = 100 + (sectorIndex - 1) * 4;
        sectorDmgScalePct = dmg > 150 ? 150 : dmg;
    }

    void PreviewDoors(int room)
    {
        int s = RoomSlotInSector(room);
        if (IsBossRoom(room)) { doorLeftBiome = "boss"; doorRightBiome = "none"; return; }
        doorLeftBiome = s <= 2 ? "surface" : (s == 3 ? "edge" : "below");
        doorRightBiome = s == 3 ? "below" : (s >= 6 && bossKills > 0 ? "sift" : "edge");
        if (s > 1 && PickSeed(sessionKey, room, 3) % 2 == 1) { string t = doorLeftBiome; doorLeftBiome = doorRightBiome; doorRightBiome = t; }
    }

    void PrepareDoorsForRoom(int room)
    {
        PreviewDoors(room);
        doorRightRisk = !IsBossRoom(room) && RoomSlotInSector(room) != 1;
        if (!doorRightRisk) chosenDoor = 0;
        activeBiome = chosenDoor == 1 ? doorRightBiome : doorLeftBiome;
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
        if (allowMultiRun) { EnsureArenaBuilder(); riftMapReady = true; }
    }

    void BeginNativeRiftCue(AActor target, double sec)
    {
        if (target == null || !UKismetSystemLibrary.IsValid(target)) return;
        EndNativeRiftCue();
        var tag = GameUI.Tag("GameplayCue.SW.Ability.ContemplateTeleport");
        var p = new FGameplayCueParameters { OriginalTag = tag };
        UGameplayCueFunctionLibrary.AddGameplayCueOnActor(target, tag, p);
        UGameplayCueFunctionLibrary.ExecuteGameplayCueOnActor(target, tag, p);
        nativeRiftCueActive = true; nativeRiftCueTarget = target; nativeRiftCueUntil = World.RealTime(this) + sec; nativeRiftCueCount++;
    }

    void EndNativeRiftCue()
    {
        if (!nativeRiftCueActive) return;
        if (nativeRiftCueTarget != null && UKismetSystemLibrary.IsValid(nativeRiftCueTarget))
        {
            var tag = GameUI.Tag("GameplayCue.SW.Ability.ContemplateTeleport");
            UGameplayCueFunctionLibrary.RemoveGameplayCueOnActor(nativeRiftCueTarget, tag, new FGameplayCueParameters { OriginalTag = tag });
        }
        nativeRiftCueActive = false; nativeRiftCueTarget = null; nativeRiftCueUntil = -1.0;
    }

    bool TeleportHeroWithCameraSnap(ABaseCharacter hero, FVector dest, FRotator rot)
    {
        if (hero == null || !UKismetSystemLibrary.IsValid(hero)) return false;
        var pc = hero as APlayerCharacter;
        var arm = pc != null ? pc.CameraSpringArm : null;
        if (arm != null && UKismetSystemLibrary.IsValid(arm))
        {
            if (!cameraLagRestorePending) { savedCameraLag = arm.bEnableCameraLag; savedCameraRotLag = arm.bEnableCameraRotationLag; }
            arm.bEnableCameraLag = false; arm.bEnableCameraRotationLag = false;
            cameraLagRestorePending = true; cameraLagRestoreAt = World.RealTime(this) + 0.08;
        }
        bool ok = hero.K2_TeleportTo(dest, rot);
        if (!ok) { FHitResult h; ok = hero.K2_SetActorLocationAndRotation(dest, rot, false, out h, true); }
        if (pc != null && UKismetSystemLibrary.IsValid(pc)) pc.OnLocalPlayerTeleported();
        if (arm != null && UKismetSystemLibrary.IsValid(arm)) { arm.Reinitialize(); arm.ResetDesiredArmLength(); }
        var cam = UGameplayStatics.GetPlayerCameraManager(this, 0);
        if (cam != null && UKismetSystemLibrary.IsValid(cam)) cam.SetGameCameraCutThisFrame();
        cameraSnapCount++;
        return ok;
    }

    void SeedHeroSafePositions(ABaseCharacter hero, FVector spot)
    {
        var pc = hero as APlayerCharacter;
        if (pc == null || !UKismetSystemLibrary.IsValid(pc) || pc.KnownSafePositions == null) return;
        pc.KnownSafePositions.Clear();
        pc.KnownSafePositions.Add(new FVector { X = spot.X, Y = spot.Y, Z = spot.Z });
        safePositionsSeedCount++;
    }

    void DestroyRoomKillBlockVolume() { if (roomKillVolume != null && UKismetSystemLibrary.IsValid(roomKillVolume)) roomKillVolume.K2_DestroyActor(); roomKillVolume = null; }

    void SpawnRoomKillBlockVolume(FVector center)
    {
        DestroyRoomKillBlockVolume();
        roomKillVolume = World.Spawn(this, Unreal.ClassOf<AKillBlockVolume>(), new FVector { X = center.X, Y = center.Y, Z = center.Z - KillVolumeDepthOffsetZ }) as AKillBlockVolume;
        if (roomKillVolume != null && roomKillVolume.KillVolume != null) roomKillVolume.KillVolume.SetBoxExtent(new FVector { X = 4500f, Y = 4500f, Z = 300f }, true);
    }

    void ActivateRiftNavigation(ABaseCharacter hero, FVector center)
    {
        var nav = UNavigationSystemV1.GetNavigationSystem(this);
        if (nav != null && UKismetSystemLibrary.IsValid(nav))
        {
            nav.bInitialBuildingLocked = false;
            nav.SetGeometryGatheringMode(ENavDataGatheringModeConfig.Instant);
            if (nav.MainNavData != null) { nav.MainNavData.RuntimeGeneration = ERuntimeGenerationType.Dynamic; nav.MainNavData.bRebuildAtRuntime = true; }
            if (nav.NavDataSet != null) foreach (var nd in nav.NavDataSet) if (nd != null) { nd.RuntimeGeneration = ERuntimeGenerationType.Dynamic; nd.bRebuildAtRuntime = true; }
            var vols = World.FindAll(this, Unreal.ClassOf<ANavMeshBoundsVolume>());
            if (vols != null) foreach (var a in vols) { var v = a as ANavMeshBoundsVolume; if (v != null) { nav.OnNavigationBoundsUpdated(v); navBoundsRefreshCount++; } }
            if (hero != null) nav.RegisterNavigationInvoker(hero, 6000f, 8000f);
            nav.RegisterNavigationInvoker(this, 6000f, 8000f);
        }
        FVector proj;
        navMeshReady = UNavigationSystemV1.K2_ProjectPointToNavigation(this, center, out proj, null, null, new FVector { X = 600, Y = 600, Z = 600 });
    }

    void ConfigureRiftMobPerceptionAndAggro(AActor foe, ABaseCharacter hero)
    {
        if (foe == null || !UKismetSystemLibrary.IsValid(foe)) return;
        var fc = foe as ABaseCharacter;
        if (fc != null && fc.AbilitySystemComponent != null)
        {
            FGameplayAttribute a;
            if (USWCoreGASUtil.TryGetAttributeSlow(fc.AbilitySystemComponent, "SightPerceptionRadius", out a)) USWCoreGASUtil.SetNumericAttributeBase(fc.AbilitySystemComponent, a, 5000f);
            if (USWCoreGASUtil.TryGetAttributeSlow(fc.AbilitySystemComponent, "AggroEventRadius", out a)) USWCoreGASUtil.SetNumericAttributeBase(fc.AbilitySystemComponent, a, 5000f);
            if (USWCoreGASUtil.TryGetAttributeSlow(fc.AbilitySystemComponent, "LineOfSightDirectionalCone", out a)) USWCoreGASUtil.SetNumericAttributeBase(fc.AbilitySystemComponent, a, 360f);
            if (USWCoreGASUtil.TryGetAttributeSlow(fc.AbilitySystemComponent, "PerceptionDelayUntilIdle", out a)) USWCoreGASUtil.SetNumericAttributeBase(fc.AbilitySystemComponent, a, 60f);
        }
        var swAi = UAIBlueprintHelperLibrary.GetAIController(foe) as ASWAIController;
        if (swAi != null && swAi.SWPerceptionComponent != null)
        {
            var p = swAi.SWPerceptionComponent;
            if (hero != null) { if (p.AdditionalHostiles == null) p.AdditionalHostiles = new List<AActor>(); if (!p.AdditionalHostiles.Contains(hero)) p.AdditionalHostiles.Add(hero); }
            if (p.SensesConfig != null) foreach (var c in p.SensesConfig) { var s = c as UAISenseConfig_Sight; if (s != null) { s.SightRadius = 5500f; s.LoseSightRadius = 6500f; s.PeripheralVisionAngleDegrees = 180f; s.AutoSuccessRangeFromLastSeenLocation = 5500f; } }
            p.RequestStimuliListenerUpdate();
        }
        if (hero != null) UAISense_Hearing.ReportNoiseEvent(this, hero.K2_GetActorLocation(), 1f, hero, 6000f, "RiftAggro");
        aggroConfiguredCount++;
    }

    void StartNavReport() { navStartedAt = World.RealTime(this); firstProjection = navMeshReady; firstReadyMs = navMeshReady ? 0 : -1; nextAiChasePoll = navStartedAt; navSamples = 0; navChanges = 0; longestStallMs = 0; stallX = 0; stallY = 0; aiChaseOrdersIssued = 0; nativeStateTreeActiveCount = 0; enemyContainmentRescues = 0; aggroConfiguredCount = 0; detourOrdersIssued = 0; navReportOpen = true; }
    void FinishNavReport() { if (!navReportOpen) return; navReportOpen = false; WriteFile("RGNAV046_" + sessionKey + "_" + Num(runNumber) + "_r" + Num(roundNo) + "_start" + (firstProjection ? "1" : "0") + "_readyMs" + Num(firstReadyMs) + "_samples" + Num(navSamples) + "_changes" + Num(navChanges) + "_native" + Num(nativeStateTreeActiveCount) + "_orders" + Num(aiChaseOrdersIssued) + "_det" + Num(detourOrdersIssued) + "_rescue" + Num(enemyContainmentRescues) + "_stillMs" + Num(longestStallMs) + "_x" + Num(stallX) + "_y" + Num(stallY) + ".png"); }

    void TickEnemyAiMovement(double now)
    {
        if (!heroInRiftMap || state != Observing || activeEnemies.Count == 0 || now < nextAiChasePoll) return;
        nextAiChasePoll = now + AiChasePollSeconds;
        var hero = World.Player(this) as ABaseCharacter;
        if (hero == null || !UKismetSystemLibrary.IsValid(hero)) return;
        var hPos = hero.K2_GetActorLocation();
        bool prev = navMeshReady;
        FVector proj;
        navMeshReady = UNavigationSystemV1.K2_ProjectPointToNavigation(this, hPos, out proj, null, null, new FVector { X = 600, Y = 600, Z = 600 });
        if (prev != navMeshReady) navChanges++;
        navSamples++;
        if (navMeshReady && firstReadyMs < 0) firstReadyMs = (int)((now - navStartedAt) * 1000.0);

        if (navMeshReady)
        {
            nativeStateTreeActiveCount++;
            UAISense_Hearing.ReportNoiseEvent(this, hPos, 0.8f, hero, 6000f, "RiftAggro");
            foreach (var foe in activeEnemies)
            {
                if (foe == null || !UKismetSystemLibrary.IsValid(foe)) continue;
                var st = foe.GetComponentByClass(Unreal.ClassOf<UAIStateComponent>()) as UAIStateComponent;
                if (st != null && st.GetPreferredHostileTarget() == null) ConfigureRiftMobPerceptionAndAggro(foe, hero);
            }
            return;
        }
        var arena = EnsureArenaBuilder();
        var roster = EnsureEnemyRoster();
        foreach (var foe in activeEnemies)
        {
            if (foe == null || !UKismetSystemLibrary.IsValid(foe)) continue;
            var ai = UAIBlueprintHelperLibrary.GetAIController(foe);
            if (ai == null || !UKismetSystemLibrary.IsValid(ai)) continue;
            var fp = foe.K2_GetActorLocation();
            string tag = ""; enemyTagMap.TryGetValue(foe, out tag);
            bool ranged = roster != null && roster.IsRangedOrCaster(tag);
            double distSq = (hPos.X - fp.X) * (hPos.X - fp.X) + (hPos.Y - fp.Y) * (hPos.Y - fp.Y);
            if (distSq > (ranged ? 520 * 520 : 145 * 145) || ai.GetMoveStatus() == EPathFollowingStatus.Idle)
            {
                double wx, wy;
                if (arena != null && arena.TryComputeDetourWaypoint(fp.X, fp.Y, hPos.X, hPos.Y, out wx, out wy))
                { ai.MoveToLocation(new FVector { X = wx, Y = wy, Z = fp.Z }, 60f, true, false, false, true, null, true); detourOrdersIssued++; }
                else ai.MoveToActor(hero, ranged ? 420f : 105f, true, false, true, null, true);
                aiChaseOrdersIssued++;
            }
        }
    }

    void PlayNativeMobSpawnFx(AActor mob, FVector loc, bool isBoss)
    {
        var fb = EnsureFeedbackDirector();
        if (fb != null && fb.TriggerSpawn(this, mob, loc, isBoss, "r" + Num(roundNo) + "_w" + Num(waveIndex) + "_m" + Num(nativeMobSpawnFxCount), World.RealTime(this))) nativeMobSpawnFxCount++;
    }

    FVector FindSafeEnemySpawnLocation(int slotIdx, int totalCount, AActor player, string mobTag)
    {
        var center = new FVector { X = RiftDimX + RoomCenterX(roundNo), Y = RiftDimY, Z = RiftDimZ + HeroFloorOffsetZ };
        double hw, hd; GetActiveRoomHalfExtents(out hw, out hd);
        if (activeWaveSpawnPoints == null) activeWaveSpawnPoints = new List<FVector>();
        var empty = new List<double>();
        var r = EnsureEnemyRoster();
        var a = arenaBuilder;
        var chosen = r != null
            ? r.PickSafeSpawnLocation(center, hw, hd, a?.ObsMinX ?? empty, a?.ObsMaxX ?? empty, a?.ObsMinY ?? empty, a?.ObsMaxY ?? empty, player != null ? player.K2_GetActorLocation() : roomSafeFloorLocation, activeWaveSpawnPoints, mobTag, RoomSlotInSector(roundNo), waveIndex, slotIdx)
            : new FVector { X = center.X + 350f, Y = center.Y, Z = center.Z };
        if (a != null && !a.ClearLanding(chosen.X, chosen.Y)) chosen = roomSafeFloorLocation;
        activeWaveSpawnPoints.Add(chosen);
        return chosen;
    }

    void SpawnBossGroundDrop(FVector dropLoc, int room, bool isFinal)
    {
        ClearPendingBossDrop();
        var arm = EnsureArmory();
        if (arm == null || !arm.SessionActive) return;
        string itemName;
        string itemTag = arm.ChooseBossGroundDrop(room, sectorIndex, isFinal, out itemName);
        if (string.IsNullOrEmpty(itemTag)) return;
        var loc = new FVector { X = dropLoc.X, Y = dropLoc.Y, Z = roomSafeFloorLocation.Z + 45.0 };
        var act = World.Spawn(this, Unreal.ClassOf<AStaticMeshActor>(), loc) as AStaticMeshActor;
        if (act != null && act.StaticMeshComponent != null)
        {
            act.SetMobility(EComponentMobility.Movable); act.StaticMeshComponent.SetMobility(EComponentMobility.Movable);
            var cube = Unreal.ObjectAt<UStaticMesh>("/Engine/BasicShapes/Cube.Cube");
            var mat = Unreal.ObjectAt<UMaterialInterface>("/Game/Spicewood/Art/Blueprints/Rift/Materials/MI_RiftPortal.MI_RiftPortal") ?? Unreal.ObjectAt<UMaterialInterface>("/Engine/BasicShapes/BasicShapeMaterial.BasicShapeMaterial");
            if (cube != null) act.StaticMeshComponent.SetStaticMesh(cube);
            if (mat != null) act.StaticMeshComponent.SetMaterial(0, mat);
            act.StaticMeshComponent.SetCollisionEnabled(ECollisionEnabled.NoCollision);
            act.SetActorScale3D(new FVector { X = 0.72, Y = 0.72, Z = 0.72 });
        }
        pendingBossDropActor = act; pendingBossDropLoc = loc; pendingBossDropTag = itemTag; pendingBossDropName = itemName; pendingBossDropActive = true; pendingBossDropPromptShown = false;
        dropKeyF = Input.OnKey(this, "F"); if (dropKeyF != null) dropKeyF.Pressed += OnTryPickupBossDrop;
        dropKeyGamepad = Input.OnKey(this, "Gamepad_FaceButton_Bottom"); if (dropKeyGamepad != null) dropKeyGamepad.Pressed += OnTryPickupBossDrop;
        EnsureFeedbackDirector()?.TriggerUpgrade(this, loc, "首领掉落：" + itemName, "bossdrop_r" + Num(room) + "_" + Num(runNumber), World.RealTime(this));
        Say("首领掉落【" + itemName + "】，走近按 F（或手柄 A）拾取进背包（退图自动清理）", 7f);
    }

    void DetachBossDropKeys()
    {
        if (dropKeyF != null && UKismetSystemLibrary.IsValid(dropKeyF)) dropKeyF.Stop(); dropKeyF = null;
        if (dropKeyGamepad != null && UKismetSystemLibrary.IsValid(dropKeyGamepad)) dropKeyGamepad.Stop(); dropKeyGamepad = null;
    }

    void ClearPendingBossDrop()
    {
        DetachBossDropKeys();
        if (pendingBossDropActor != null && UKismetSystemLibrary.IsValid(pendingBossDropActor)) pendingBossDropActor.K2_DestroyActor();
        pendingBossDropActor = null; pendingBossDropTag = ""; pendingBossDropName = ""; pendingBossDropActive = false; pendingBossDropPromptShown = false;
    }

    void OnTryPickupBossDrop()
    {
        if (!pendingBossDropActive || !heroInRiftMap || stopped || state == LoadoutWait || state == RewardWait || activeMenu != null) return;
        var hero = World.Player(this) as ABaseCharacter;
        if (hero == null || !UKismetSystemLibrary.IsValid(hero)) return;
        var hp = hero.K2_GetActorLocation();
        if ((hp.X - pendingBossDropLoc.X) * (hp.X - pendingBossDropLoc.X) + (hp.Y - pendingBossDropLoc.Y) * (hp.Y - pendingBossDropLoc.Y) > 240 * 240) return;
        string name = pendingBossDropName, tag = pendingBossDropTag;
        ClearPendingBossDrop();
        var arm = EnsureArmory();
        if (arm != null && arm.SessionActive && arm.GrantSpecificToBag(this, hero, tag) != "")
        {
            SyncLootGuardAuthorizedUids(arm, hero);
            EnsureFeedbackDirector()?.TriggerUpgrade(this, hp, "拾取：" + name, "bosspick_r" + Num(roundNo) + "_" + Num(runNumber), World.RealTime(this));
            Say("已拾取首领掉落【" + name + "】至背包（退图自动清理）", 6f);
        }
    }

    void TeleportHeroToRoom(ABaseCharacter hero, int room)
    {
        ClearPendingBossDrop();
        var arm = EnsureArmory();
        var arena = EnsureArenaBuilder();
        if (hero == null || !UKismetSystemLibrary.IsValid(hero) || !allowMultiRun || arena == null) return;
        int slot = RoomSlotInSector(room);
        double cx = RiftDimX + RoomCenterX(room), cy = RiftDimY;
        if (!arena.BuildRoom(this, slot, cx, cy, RiftDimZ)) return;
        if (arm == null || (arm.SessionActive && (!heroInRiftMap || !arm.Matches(this, hero)))) return;
        if (!arm.SessionActive)
        {
            if (!arm.BeginSession(this, hero, selectedPreset))
            {
                Say("角色基线未通过核对 [" + arm.LastFailReason + "]，已暂停进入。", 9f);
                return;
            }
            var lg = EnsureLootGuard();
            if (lg != null) { lg.BeginRiftSession(this, hero); SyncLootGuardAuthorizedUids(arm, hero); }
        }
        BeginNativeRiftCue(hero, 1.2);
        var entrySpot = new FVector { X = RiftDimX + RoomEntryX(room), Y = RiftDimY, Z = RiftDimZ + HeroFloorOffsetZ };
        var roomCenter = new FVector { X = cx, Y = cy, Z = RiftDimZ + HeroFloorOffsetZ };
        SpawnRoomKillBlockVolume(roomCenter);
        roomSafeFloorLocation = roomCenter;
        SeedHeroSafePositions(hero, entrySpot);
        if (!TeleportHeroWithCameraSnap(hero, entrySpot, new FRotator())) return;
        heroInRiftMap = true; activeMapSource = "whitebox";
        var fb = EnsureFeedbackDirector();
        if (fb != null) { fb.StopAllFeedback(this); fb.TriggerTeleport(this, entrySpot, true, "enter_r" + Num(room) + "_" + Num(runNumber), World.RealTime(this)); }
        var atm = EnsureAtmosphereGuard();
        dimensionLightingActive = atm != null && atm.ApplyLighting(this, roomCenter, slot);
        ActivateRiftNavigation(hero, roomCenter);
        StartNavReport();
        ApplyRiftCombatBuffs();
        arm.ClampExperienceToBaseline(hero);
        if (slot == 4 || slot == 8)
        {
            float chp = ReadActorHpQuiet(hero), mhp = sessionInitialHp > 0f ? sessionInitialHp : 100f;
            if (chp > 0f && chp < mhp * 0.65f) { HealHeroPct(0.65f - (chp / mhp), false); Say("裂隙泉水已为你恢复至 65% 生命，准备迎战首领！", 5f); }
        }
    }

    void WriteLedgerMarker() { if (sessionKey != "") WriteFile("RGLD050_" + sessionKey + "_" + Num(runNumber) + "_m" + startMode + "_p" + selectedPreset + "_t" + Num(totemCount) + "_sh" + Num(shards) + ".png"); }
    void OpenCardOffer(bool boss) { cardOfferOpen = true; cardClaimedThisRoom = false; cardIsBossOffer = boss; DealCards(false); }

    void ClaimCard(int pick)
    {
        if (pick < 0 || pick > 3 || (pick > 0 && CardText(CardAt(pick)) == "")) return;
        if (!cardOfferOpen || cardClaimedThisRoom) return;
        cardClaimedThisRoom = true; cardOfferOpen = false;
        float before = currentAppliedMul;
        string gear = "";
        var hero = World.Player(this) as ABaseCharacter;
        if (pick > 0)
        {
            cardsPickedTotal++;
            gear = ApplyCard(CardAt(pick));
            SyncLootGuardAuthorizedUids(EnsureArmory(), hero);
            ApplyRiftCombatBuffs();
            EnsureFeedbackDirector()?.TriggerUpgrade(this, hero != null ? hero.K2_GetActorLocation() : roomSafeFloorLocation, GetCardLabel(pick), "card_r" + Num(roundNo) + "_p" + Num(pick), World.RealTime(this));
        }
        lastClaimedCardBanner = pick == 0 ? ("已跳过本关三选一（倍率 " + HpText(currentAppliedMul) + "x）") : ("已领取：" + GetCardLabel(pick) + (gear != "" ? (" + [" + gear + "]") : "") + "（" + HpText(before) + "x → " + HpText(currentAppliedMul) + "x）");
        WriteLedgerMarker(); Say(lastClaimedCardBanner, 5f); UpdateHud();
    }

    void TickArenaContainment(double now)
    {
        if (!heroInRiftMap || returnAnchorPending || retryReturn) return;
        var hero = World.Player(this) as ABaseCharacter;
        if (hero != null && UKismetSystemLibrary.IsValid(hero))
        {
            var pos = hero.K2_GetActorLocation();
            if (pos.Z < roomSafeFloorLocation.Z - KillzoneFallOffsetZ)
            {
                if (now - lastKillzoneEventAt >= 2.2)
                {
                    var swAsc = (hero.AbilitySystemComponent as USWAbilitySystemComponent) ?? USWAbilitySystemComponent.GetASC(hero);
                    if (swAsc != null && UKismetSystemLibrary.IsValid(swAsc)) { swAsc.SendSimpleGameplayEvent(GameUI.Tag("SW.Event.HandleKillzone")); nativeKillzoneEvents++; fallRescues++; lastKillzoneEventAt = now; }
                }
                else if (pos.Z < roomSafeFloorLocation.Z - CatastrophicVoidOffsetZ && now - lastRescueAt >= 2.5)
                { lastRescueAt = now; TeleportHeroWithCameraSnap(hero, roomSafeFloorLocation, hero.K2_GetActorRotation()); }
            }
        }
        var b = arenaBuilder;
        if (b == null || b.BuiltRoomSlot == 0) return;
        foreach (var foe in activeEnemies)
        {
            if (foe == null || !UKismetSystemLibrary.IsValid(foe)) continue;
            var fp = foe.K2_GetActorLocation();
            double edx = fp.X - roomSafeFloorLocation.X, edy = fp.Y - roomSafeFloorLocation.Y;
            if (fp.Z < roomSafeFloorLocation.Z - 380f || b.OutsideNotch(fp.X, fp.Y) || edx < -b.HalfWidth || edx > b.HalfWidth || edy < -b.HalfDepth || edy > b.HalfDepth)
            {
                FVector safe; FHitResult hit;
                if (b.FindLanding(roomSafeFloorLocation, fp, out safe) && foe.K2_SetActorLocationAndRotation(safe, foe.K2_GetActorRotation(), false, out hit, true)) enemyContainmentRescues++;
            }
        }
    }

    // FIX #5 (Room 8 return & gear swap): NEVER call armory.EndSession() while still inside the Rift!
    // First safely return to Overworld (with temporary streaming safety pad so hero never falls back to Rift),
    // and ONLY restore Overworld gear + delete RiftOwnedUids AFTER confirmed arrival in Overworld!
    void UnloadRiftMapAndReturn()
    {
        FinishNavReport();
        CloseActiveMenu();
        var heroNow = World.Player(this) as ABaseCharacter;
        if (anchorOwner != null && heroNow != anchorOwner) return;
        if (finalBoss != null) finalBoss.EndEncounter();
        ClearPendingBossDrop();
        EndNativeRiftCue();
        if (heroInRiftMap && hasReturnAnchor)
        {
            returnAttempts = 0;
            returnStreamWakeSent = false;
            TryReturn(World.RealTime(this));
            return;
        }
        CompleteOverworldRestoreAndRelease(heroNow);
    }

    void DestroyReturnSafetyPad()
    {
        if (returnSafetyPad != null && UKismetSystemLibrary.IsValid(returnSafetyPad)) returnSafetyPad.K2_DestroyActor();
        returnSafetyPad = null;
    }

    void CompleteOverworldRestoreAndRelease(ABaseCharacter heroNow, bool keepPadTemporarily = false)
    {
        if (!keepPadTemporarily) DestroyReturnSafetyPad();
        if (armory != null && armory.SessionActive && !armory.EndSession(this, heroNow))
            Say("装备还原校验有提示，已清理本局裂隙物品并保留诊断记录。", 8f);
        if (lootGuard != null && lootGuard.SessionActive) lootGuard.EndRiftSession();
        if (heroNow != null) AuditBaseline(heroNow, "exit");
        ReleaseRoom(keepPadTemporarily);
    }

    void ReleaseRoom(bool keepPadTemporarily = false)
    {
        if (!keepPadTemporarily) DestroyReturnSafetyPad();
        EndNativeRiftCue();
        if (atmosphereGuard != null && UKismetSystemLibrary.IsValid(atmosphereGuard)) atmosphereGuard.ClearAllLighting(true);
        dimensionLightingActive = false;
        DestroyRoomKillBlockVolume();
        arenaBuilder?.ClearArena();
        lootGuard?.EndRiftSession();
        finalBoss?.EndEncounter();
        ClearPendingBossDrop();
        feedbackDirector?.StopAllFeedback(this);
        HideHud();
        heroInRiftMap = false; activeMapSource = "overworld"; riftMapReady = false;
        hasReturnAnchor = false; returnAnchorPending = false; retryReturn = false; returnStreamWakeSent = false; anchorOwner = null;
    }

    bool GroundNearRealTerrain(ABaseCharacter hero, FVector anchor, out double hitZ)
    {
        hitZ = anchor.Z;
        var ignore = new List<AActor>();
        if (hero != null) ignore.Add(hero);
        if (returnSafetyPad != null && UKismetSystemLibrary.IsValid(returnSafetyPad)) ignore.Add(returnSafetyPad);
        FHitResult hit;
        var start = new FVector { X = anchor.X, Y = anchor.Y, Z = anchor.Z + 120.0 };
        var end = new FVector { X = anchor.X, Y = anchor.Y, Z = anchor.Z - 360.0 };
        bool ok = UKismetSystemLibrary.LineTraceSingle(this, start, end, ETraceTypeQuery.TraceTypeQuery1, false, ignore, EDrawDebugTrace.None, out hit, true, new FLinearColor(), new FLinearColor(), 0f) && hit.bBlockingHit;
        if (ok) hitZ = hit.Location.Z;
        return ok;
    }

    void TryReturn(double now)
    {
        var hero = World.Player(this) as ABaseCharacter;
        returnAnchorPending = false;
        if (!hasReturnAnchor || hero == null || hero != anchorOwner || !UKismetSystemLibrary.IsValid(hero)) return;
        returnAttempts++;

        // Clear Rift lighting immediately when leaving Rift so Overworld sky/terrain renders cleanly while streaming
        if (dimensionLightingActive && atmosphereGuard != null) { atmosphereGuard.ClearAllLighting(false); dimensionLightingActive = false; }

        // Spawn temporary invisible safety pad directly under Overworld anchor + redirect KnownSafePositions to Overworld
        // so hero NEVER falls into void or gets yanked back to the Rift while World Partition streams the Overworld tile!
        if (returnSafetyPad == null || !UKismetSystemLibrary.IsValid(returnSafetyPad))
        {
            returnSafetyPad = EnsureArenaBuilder()?.SpawnReturnSafetyPad(this, heroReturnLocation);
        }
        SeedHeroSafePositions(hero, heroReturnLocation);

        double groundZ;
        bool ground = GroundNearRealTerrain(hero, heroReturnLocation, out groundZ);
        if (!ground && returnAttempts < 14)
        {
            if (!returnStreamWakeSent || returnAttempts % 3 == 1)
            {
                returnStreamWakeSent = true;
                TeleportHeroWithCameraSnap(hero, new FVector { X = heroReturnLocation.X, Y = heroReturnLocation.Y, Z = heroReturnLocation.Z + 35.0 }, heroReturnRotation);
            }
            returnHoldUntil = now + 0.45;
            returnAnchorPending = true;
            return;
        }

        // Hard Overworld geometric verification: NEVER swap Overworld gear while hero is still inside the Rift (X ≈ 250000)!
        var curPos = hero.K2_GetActorLocation();
        double dx = curPos.X - heroReturnLocation.X, dy = curPos.Y - heroReturnLocation.Y;
        bool nearOverworld = (dx * dx + dy * dy) < (3500.0 * 3500.0);
        if (!ground && !nearOverworld)
        {
            DestroyReturnSafetyPad();
            returnAnchorPending = false;
            retryReturn = false;
            Say("回城落点流式加载超时，已保留当前裂隙装备防止穿帮；请按 F8 / 手柄 L3 再点一次【退出裂隙】重试回城。", 10f);
            UpdateHud();
            return;
        }

        // Land cleanly on real Overworld terrain (if terrain collision is still catching up at Overworld coords, keep safety pad 3s)
        var finalSpot = ground ? new FVector { X = heroReturnLocation.X, Y = heroReturnLocation.Y, Z = groundZ + HeroFloorOffsetZ } : heroReturnLocation;
        TeleportHeroWithCameraSnap(hero, finalSpot, heroReturnRotation);
        SeedHeroSafePositions(hero, finalSpot);
        EnsureFeedbackDirector()?.TriggerTeleport(this, finalSpot, false, "return_" + Num(runNumber) + "_" + Num(returnAttempts), now);
        bool keepPad = !ground;
        if (keepPad) delayedPadDestroyAt = now + 3.0;
        // ONLY NOW (confirmed in Overworld!) delete Rift gear & restore Overworld gear!
        CompleteOverworldRestoreAndRelease(hero, keepPad);
        AuditBaseline(hero, "cleanup");
        Say("已安全返回主世界并还原原装备！", 6f);
    }

    void FinishObservation(string result)
    {
        if (state == Completed || state == Halted || state == Auditing || state == Quarantine) return;
        FinishNavReport();
        roomKillConfirmed = !teardownIssued && bossKillConfirmed;
        if (roomKillConfirmed)
        {
            var hero = World.Player(this) as ABaseCharacter;
            var lg = EnsureLootGuard();
            double hw, hd; GetActiveRoomHalfExtents(out hw, out hd);
            if (heroInRiftMap && RoomSlotInSector(roundNo) == 8 && finalBoss != null && finalBoss.EncounterActive)
            {
                if (finalBoss.SettleBossDeathOnce(this, enemy, roomSafeFloorLocation, hw, hd, hero, activeEnemies, lg))
                {
                    r8TargetBossPassed = finalBoss.TargetBossPassed; r8FallbackUsed = finalBoss.FallbackUsed;
                    WriteFile(finalBoss.BuildTelemetryMarker(sessionKey, runNumber));
                }
            }
            if (heroInRiftMap && lg != null && lg.SessionActive)
            {
                var auth = armory?.RiftOwnedUids ?? new List<ulong>();
                WriteFile(lg.AuditMobKill(sessionKey, runNumber, roundNo, waveIndex, hero, activeEnemies, IsBossRoom(roundNo) ? "boss" : "normal", selectedTag, auth) + ".png");
            }
            clearedRooms++; waveKillsTotal++; powerBonusPct += 5; ApplyRiftCombatBuffs();
            if (IsBossRoom(roundNo))
            {
                if (!(RoomSlotInSector(roundNo) == 8 && r8FallbackUsed)) bossKills++;
                virtualScore += 500; shards += ClearShards(true, false); sealedBossCount++; sealedGroups = (sealedBossCount + 2) / 3;
                var anchor = (enemy != null && UKismetSystemLibrary.IsValid(enemy)) ? enemy.K2_GetActorLocation() : roomSafeFloorLocation;
                if (RoomSlotInSector(roundNo) < 8 || endlessMode) SpawnBossGroundDrop(anchor, roundNo, RoomSlotInSector(roundNo) == 8);
                armory?.ClampExperienceToBaseline(hero);
                OpenCardOffer(true);
            }
            else
            {
                normalKills++; virtualScore += 100; shards += ClearShards(false, chosenDoor == 1 && doorRightRisk);
                OpenCardOffer(false);
            }
            WriteLedgerMarker();
        }
        state = Auditing; stateText = "AUDITING"; resultText = result; endReason = result;
        issuedCount = CleanupTrackedTarget();
        auditAt = World.RealTime(this) + AuditSeconds;
        UpdateHud();
    }

    void FailRound(string reason)
    {
        if (state == Completed || state == Halted || state == Auditing || state == Quarantine) return;
        endReason = reason; resultText = reason; autoEnabled = false; state = Halted; stateText = "HALTED - " + reason;
        foreach (var t in activeTickets) if (t != null && !t.DiscardOnSpawn) { if (t.Failed || t.Ready) t.Unbind(); else t.DiscardOnSpawn = true; }
        activeTickets.Clear(); ticket = null;
        if (heroInRiftMap) UnloadRiftMapAndReturn();
        Say("裂隙中止：" + reason, 8f);
        UpdateHud();
    }

    void FinishSession(string reason, bool complete)
    {
        if (state == Completed || state == Halted) return;
        endReason = reason; resultText = reason; autoEnabled = false; state = complete ? Completed : Halted;
        stateText = complete ? "COMPLETED" : ("HALTED - " + reason);
        UnloadRiftMapAndReturn();
        saved = complete ? ("裂隙远征完成！共通过 " + Num(completedRounds) + " 关") : ("裂隙结束：" + reason);
        Say(saved, 10f);
        UpdateHud();
    }

    void ArmRound(double now)
    {
        if (activeTickets.Count > 0 || ticket != null || enemy != null) { FinishSession("not-safe-to-arm", false); return; }
        roundNo++;
        if (roundNo > ActiveRoomLimit()) { FinishSession("round-limit", true); return; }
        UpdateSectorScaling(roundNo);
        ResetRoundFields();
        PrepareDoorsForRoom(roundNo);
        wavesInRoom = IsBossRoom(roundNo) ? 1 : (RoomSlotInSector(roundNo) == 1 ? 1 : ((chosenDoor == 1 && doorRightRisk) ? 3 : 2));
        state = PreflightState; stateText = "PREFLIGHT R" + Num(roundNo);
        readyAt = now + 0.5; nextPoll = now;
        UpdateHud();
    }

    void TickAudit(double now)
    {
        if (state != Auditing || now < auditAt) return;
        if (issuedCount > 0 && autoEnabled)
        {
            if (roomKillConfirmed) completedRounds = roundNo;
            state = Quarantine; stateText = "TRANSITION";
            quarantineDeadline = now + QuarantineSeconds; quarantineNextPoll = now;
        }
        else FinishSession(manualStopRequested ? "manual-stop" : endReason, false);
        UpdateHud();
    }

    void TickQuarantine(double now)
    {
        if (state != Quarantine || now < quarantineNextPoll) return;
        quarantineNextPoll = now + PollSeconds;
        if (!autoEnabled) { FinishSession("manual-stop", false); return; }
        var hero = World.Player(this) as ABaseCharacter;
        if (heroInRiftMap && lootGuard != null && lootGuard.SessionActive)
        { double hw, hd; GetActiveRoomHalfExtents(out hw, out hd); lootGuard.InterceptArenaDeathPointDrops(this, hero, roomSafeFloorLocation, hw, hd, GetArenaIgnoredActors()); }
        if (now < quarantineDeadline) return;
        if (!roomKillConfirmed) { FinishSession(endReason, false); return; }
        if (completedRounds >= ActiveRoomLimit()) { FinishSession(r8FallbackUsed ? "rift-run-complete-r8-fallback" : "rift-run-complete", true); return; }
        if (heroInRiftMap && cardOfferOpen) { OpenRewardMenuUi(); return; }
        ArmRound(now);
    }

    void TickDetecting(double now)
    {
        if (!autoEnabled) return;
        if (detectSince < 0) { detectSince = now; detectNextPoll = now; detectGood = 0; }
        if (now < detectNextPoll) return;
        detectNextPoll = now + PollSeconds;
        var hero = World.Player(this) as ABaseCharacter;
        if (GateIssue() != "" || hero == null || !UKismetSystemLibrary.IsValid(hero)) { detectGood = 0; detectSince = now; return; }
        if (!armoryRecoveryChecked)
        {
            armoryRecoveryChecked = true;
            AuditBaseline(hero, "reload");
            var arm = EnsureArmory();
            if (arm != null && arm.RecoverIfNeeded(this, hero)) Say("检测到上次异常退出，已自动恢复原装备和绿宝石。", 6f);
            else if (arm != null && arm.Pending() && !arm.SessionActive) arm.ClearStaleRecoveryLock();
        }
        float hp = ReadActorHpQuiet(hero);
        if (hp <= 0f) { detectGood = 0; detectSince = now; return; }
        detectGood++; lastHeroHealth = hp;
        if (now - detectSince >= DetectDwellSeconds && detectGood >= 3)
        {
            if (loadoutMenuPending) { OpenLoadoutMenuUi(); return; }
            ArmRound(now);
        }
    }

    void Preflight(double now)
    {
        if (now < nextPoll) return;
        nextPoll = now + PollSeconds;
        var hero = World.Player(this) as ABaseCharacter;
        if (GateIssue() != "" || hero == null || !UKismetSystemLibrary.IsValid(hero)) { FailRound("env-invalid"); return; }
        if (checks == 0) subject = hero;
        if (subject != hero) { FailRound("player-changed"); return; }
        float hp = ReadActorHpQuiet(hero);
        if (hp <= 0f) { FailRound("hero-hp-invalid"); return; }
        if (checks == 0 && sessionInitialHp <= 0f) sessionInitialHp = hp;
        checks++; lastHeroHealth = hp;
        EnsureRiftMapLoaded(hero);
        if (now < readyAt || checks < 2) { UpdateHud(); return; }
        TeleportHeroToRoom(subject, roundNo);
        if (allowMultiRun && !heroInRiftMap) { FinishSession("room-entry-failed", false); return; }
        BeginWaveSpawn(now);
    }

    void RequestStop()
    {
        if (retryReturn || returnAnchorPending) { TryReturn(World.RealTime(this)); return; }
        manualStopRequested = true; autoEnabled = false;
        CloseActiveMenu();
        if (state == Detecting || state == LoadoutWait || state == RewardWait || state == Completed || state == Halted)
        {
            if (heroInRiftMap) UnloadRiftMapAndReturn();
            state = Halted; stateText = "HALTED - manual-stop"; Say("裂隙会话已停止", 4f); UpdateHud();
            return;
        }
        if (state == PreflightState) { FailRound("manual-stop"); return; }
        if (state == SpawnRequest) { pendingStop = "manual-stop"; return; }
        if (state == Observing) { FinishObservation("manual-stop"); return; }
        FinishSession("manual-stop", false);
    }

    void RequestRestart(bool openLoadout)
    {
        if (retryReturn || returnAnchorPending || (heroInRiftMap && hasReturnAnchor)) { Say("请先完成回城", 4f); return; }
        CloseActiveMenu();
        runNumber++; sessionKey = NewKey(); roundNo = 0; completedRounds = 0;
        normalKills = 0; bossKills = 0; clearedRooms = 0; virtualScore = 0;
        shards = 0; weaponImproveStacks = 0; powerBonusPct = 0; totemCount = 1; totemGraceUntil = -1;
        currentAppliedMul = 1f; sessionInitialHp = -1f; allowMultiRun = true; autoEnabled = true;
        loadoutMenuPending = openLoadout; state = Detecting; detectSince = -1; detectGood = 0;
        ResetRoundFields();
        if (openLoadout && GateIssue() == "") OpenLoadoutMenuUi();
        UpdateHud();
    }

    public void OnButtonPressed(string id)
    {
        if (stopped) return;
        if (id == "OpenControlMenu") { OpenControlMenuUi(); return; }
        if (id == "ExitRift" || id == "BossStop") { RequestStop(); return; }
        if (id == "ToggleEndlessMode") { endlessMode = !endlessMode; Say("无尽循环：" + (endlessMode ? "开启" : "关闭"), 4f); UpdateHud(); return; }
        if (id == "ToggleHudDebug") { var f = EnsureHudFormatter(); if (f != null) { f.ShowDebugInfo = !f.ShowDebugInfo; UpdateHud(); } return; }
        if (id == "ToggleFeedbackMute") { var f = EnsureFeedbackDirector(); if (f != null) { f.MuteAudio = !f.MuteAudio; Say("裂隙音效：" + (f.MuteAudio ? "静音" : "开启"), 4f); } return; }
        if (id == "PickCard1") { ClaimCard(1); return; }
        if (id == "PickCard2") { ClaimCard(2); return; }
        if (id == "PickCard3") { ClaimCard(3); return; }
        if (id == "SkipCards") { ClaimCard(0); return; }
        if (id == "RerollCards") { if (CanUseReroll()) { shards -= 3; DealCards(true); WriteLedgerMarker(); Say("三选一已重抽！", 4f); UpdateHud(); } return; }
        if (id == "MerchantBandage") { if (CanUseMerchantBandage()) { shards -= 1; HealHeroPct(bossKills > 0 ? 0.30f : 0.20f, false); WriteLedgerMarker(); Say("包扎回复生命！", 4f); UpdateHud(); } return; }
        if (id == "MerchantImprove") { if (CanUseMerchantImprove()) { shards -= 3; weaponImproveStacks++; powerBonusPct += 10; var h = World.Player(this) as ABaseCharacter; var arm = EnsureArmory(); if (arm != null) arm.ImproveRiftWeapon(this, h, RiftArmory.ComputeBalancedRewardPower(roundNo, sectorIndex, false, weaponImproveStacks)); ApplyRiftCombatBuffs(); WriteLedgerMarker(); Say("裂隙武器已升阶！", 4f); UpdateHud(); } return; }
        if (id == "MerchantPetWolf" || id == "MerchantPetGolem")
        {
            if (!CanUseMerchantPet()) return;
            var h = World.Player(this) as ABaseCharacter;
            string tag = id == "MerchantPetWolf" ? "SW.Item.Talisman.Wolf" : "SW.Item.Talisman.IronGolem";
            var arm = EnsureArmory();
            if (arm != null && arm.SwapRiftItem(this, h, "SW.ItemSlot.Equipment.Talisman.Slot1", tag))
            { shards -= 2; SyncLootGuardAuthorizedUids(armory, h); WriteLedgerMarker(); Say("已装备裂隙宠物护符（退图自动清理）", 5f); UpdateHud(); }
        }
    }

    string GateIssue()
    {
        if (!LocalOnly()) return "not-offline";
        if (World.PlayerController(this) == null) return "no-controller";
        var ws = USubsystemBlueprintLibrary.GetWorldSubsystem(this, Unreal.ClassOf<UWorldStateSubsystem>()) as UWorldStateSubsystem;
        if (ws == null || ws.GetCurrentState() != EWorldState.InGame) return "not-ingame";
        string lvl = World.LevelName(this);
        return (string.IsNullOrEmpty(lvl) || lvl.StartsWith("Menu")) ? "menu-level" : "";
    }

    bool LocalOnly() { return UKismetSystemLibrary.IsStandalone(this) && !UKismetSystemLibrary.IsSplitScreen(this); }
    string Num(int n) { return UKismetStringLibrary.Conv_IntToString(n); }
    string HpText(float v) { return v >= 0f ? UKismetStringLibrary.Conv_DoubleToString(v) : "?"; }
    string Metric(float v) { return v < 0f ? "na" : Num((int)(v * 100f)); }

    bool WriteFile(string file)
    {
        string path = UKismetSystemLibrary.GetProjectSavedDirectory() + "Logs";
        if (!UBlueprintPathsLibrary.DirectoryExists(path) || UBlueprintPathsLibrary.FileExists(path + "/" + file)) return false;
        var rt = UKismetRenderingLibrary.CreateRenderTarget2D(this, 2, 2, ETextureRenderTargetFormat.RTF_RGBA8, new FLinearColor { A = 1f }, false, false);
        if (rt == null) return false;
        UKismetRenderingLibrary.ExportRenderTarget(this, rt, path, file);
        UKismetRenderingLibrary.ReleaseRenderTarget2D(rt);
        return UBlueprintPathsLibrary.FileExists(path + "/" + file);
    }

    public override void ReceiveTick(float dt)
    {
        if (stopped) return;
        double now = World.RealTime(this);
        if (delayedPadDestroyAt > 0.0 && now >= delayedPadDestroyAt) { delayedPadDestroyAt = -1.0; DestroyReturnSafetyPad(); }
        if (cameraLagRestorePending && now >= cameraLagRestoreAt)
        {
            var arm = (World.Player(this) as APlayerCharacter)?.CameraSpringArm;
            if (arm != null && UKismetSystemLibrary.IsValid(arm)) { arm.bEnableCameraLag = savedCameraLag; arm.bEnableCameraRotationLag = savedCameraRotLag; }
            cameraLagRestorePending = false; cameraLagRestoreAt = -1.0;
        }
        if (nativeRiftCueActive && nativeRiftCueUntil > 0 && now >= nativeRiftCueUntil) EndNativeRiftCue();
        if (returnAnchorPending && now >= returnHoldUntil) { TryReturn(now); return; }
        if (returnAnchorPending || retryReturn) return;

        ProcessDeferredHeroDeath(now);
        TickArenaContainment(now);
        if (state == SpawnRequest || state == Observing) ExpireWave(now);
        TickEnemyAiMovement(now);
        TickAudit(now);

        if (pendingOpenLoadoutFromHub) { pendingOpenLoadoutFromHub = false; if (CanEnterRiftFromControl()) OpenLoadoutMenuUi(); return; }
        if (pendingOpenRewardFromHub) { pendingOpenRewardFromHub = false; if (CanOpenRewardMenuFromControl()) OpenRewardMenuUi(); return; }
        if (activeMenu is RiftControlMenu hub && UKismetSystemLibrary.IsValid(hub)) hub.EnsureFocus(World.PlayerController(this));

        if (state == Detecting) { TickDetecting(now); return; }
        if (state == LoadoutWait || state == RewardWait)
        {
            var pc = World.PlayerController(this);
            if (state == LoadoutWait)
            {
                var lo = activeMenu as RiftLoadoutMenu;
                if (lo != null && UKismetSystemLibrary.IsValid(lo)) lo.EnsureFocus(pc);
                else { activeMenu = null; state = Halted; autoEnabled = false; RestoreGameplayControl(); UpdateHud(); }
            }
            else
            {
                var rw = activeMenu as RiftRewardMenu;
                if (rw != null && UKismetSystemLibrary.IsValid(rw)) { rewardMissingNoticeShown = false; rw.EnsureFocus(pc); }
                else if (!rewardMissingNoticeShown) { activeMenu = null; rewardMissingNoticeShown = true; RestoreGameplayControl(); Say("过关奖励界面已关闭，按 F8 / L3 可重新打开。", 8f); }
            }
            return;
        }
        if (state == PreflightState) { Preflight(now); return; }
        if (state == SpawnRequest) { if (waveSpawnedCount == 0 && waveFailedCount >= expectedWaveSpawnCount && expectedWaveSpawnCount > 0) FailRound("native-spawn-failed"); return; }
        if (state == Observing)
        {
            if (now < nextPoll) return;
            nextPoll = now + PollSeconds;
            if (GateIssue() != "" || World.Player(this) != subject) { FinishObservation("context-change"); return; }
            Sample(now - spawnedAt);
            if (bossKillConfirmed)
            {
                if (heroInRiftMap && waveIndex < wavesInRoom)
                {
                    waveIndex++; bossKillConfirmed = false; sawHealthy = false;
                    CleanupTrackedTarget(); teardownIssued = false;
                    Say("第 " + Num(waveIndex - 1) + " 波肃清 → 刷出第 " + Num(waveIndex) + "/" + Num(wavesInRoom) + " 波！", 5f);
                    BeginWaveSpawn(now);
                    return;
                }
                FinishObservation("boss-killed");
            }
            return;
        }
        if (state == Quarantine) TickQuarantine(now);
    }

    public void OnDisabled() { CloseActiveMenu(); StopDeathListener(); CleanupTrackedTarget(); UnloadRiftMapAndReturn(); stopped = true; HideHud(); }
    protected override void ReceiveEndPlay(EEndPlayReason r) { ClearPendingBossDrop(); CloseActiveMenu(); StopDeathListener(); CleanupTrackedTarget(); UnloadRiftMapAndReturn(); stopped = true; HideHud(); }
}
