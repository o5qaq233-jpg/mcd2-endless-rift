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

namespace RiftBossProbe;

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
        var frame = UGameplayStatics.SpawnObject(Unreal.ClassOf<UBorder>(), tree) as UBorder;
        body = UGameplayStatics.SpawnObject(Unreal.ClassOf<UTextBlock>(), tree) as UTextBlock;
        if (tree == null || frame == null || body == null) return false;
        var font = body.Font;
        font.Size = 14;
        body.SetFont(font);
        body.SetColorAndOpacity(new FSlateColor
        {
            SpecifiedColor = new FLinearColor { R = 1f, G = 0.78f, B = 0.5f, A = 1 },
            ColorUseRule = ESlateColorStylingMode.UseColor_Specified,
        });
        frame.SetBrushColor(new FLinearColor { R = 0, G = 0, B = 0, A = 0.82f });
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

/// <summary>
/// Offline-only native Boss candidate probe. It arms one request from the Mods page, uses the same verified
/// RequestSpawnActorBP -> OnPostConstruct -> DeprecatedActorSetup -> OnPostSpawn path, observes the actor for
/// targetability/hostility/health/real damage to the hero, then tears down the exact actor it requested.
/// It never attacks, damages, loots, changes inventory, or claims rewards.
/// </summary>
[ModSetting.Heading("Rift Boss Probe - 原生 Boss 标签离线探针")]
[ModSetting.Text("仅离线单人测试英雄。自动预检约 3 秒，失败不生成。请立即关闭菜单，远离目标。首次测到掉血或满 5 秒清理请求目标。禁止攻击。")]
[ModSetting.EventButton("DryRun", "仅自检（不生成）", ButtonText = "仅自检（不生成）")]
[ModSetting.EventButton("BossSoulWitch", "自动测试 1 次：Soul Witch", ButtonText = "自动测试 1 次：Soul Witch")]
[ModSetting.EventButton("BossReview", "复看本关上次摘要（不生成）", ButtonText = "复看本关上次摘要（不生成）")]
[ModSetting.EventButton("BossClear", "结束并清理当前测试 Boss", ButtonText = "结束并清理当前测试 Boss")]
public class ModActor : AActor, IModSettings
{
    const int Idle = 0;
    const int WaitingForPlayer = 1;
    const int SpawnRequest = 2;
    const int Observing = 3;
    const int Finished = 4;
    const int Failed = 5;

    const double SpawnTimeoutSeconds = 8.0;
    const double ObserveForSeconds = 5.0;
    const double PollSeconds = 0.25;

    RiftBossTicket ticket;
    AActor enemy;
    RiftBossProbeHud hud;
    UAsyncAction_ListenForGameplayMessage deathListener;
    string selectedTag = "";
    string selectedLabel = "";
    string stateText = "IDLE - choose one candidate";
    string resultText = "";
    string enemyText = "-";
    string targetText = "?";
    string hostileText = "?";
    int state = Idle;
    double observeDeadline;
    double spawnedAt;
    double nextPoll;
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

    protected override void ReceiveBeginPlay()
    {
        state = Idle;
        EnsureDeathListener();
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
        if (state == WaitingForPlayer) { FailProbe("pre-death"); return; }
        if (state == SpawnRequest) { pendingStop = "pending-death"; return; }
        if (state != Observing) return;
        resultText = "hero-death";
        // Death message is independent of sampled health.
        Say("REAL HERO DEATH MESSAGE after candidate spawn; stopping and cleaning target", 10f);
        UpdateHud();
        FinishObservation(resultText);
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

    void UpdateHud()
    {
        if (stopped) return;
        if (hud == null) hud = RiftBossProbeHud.Open(this);
        if (hud == null) return;
        if (state == Finished && saved != "")
        {
            hud.SetStatus(saved);
            return;
        }
        string s = "RIFT 0.1.4 / OFFLINE\n";
        s += "CANDIDATE: " + (selectedLabel != "" ? selectedLabel : "-") + "\n";
        s += "TAG: " + (selectedTag != "" ? selectedTag : "-") + "\n";
        s += "STATE: " + stateText + "\n";
        s += "ENEMY: " + enemyText + "   TARGETABLE: " + targetText + "   HOSTILE: " + hostileText + "\n";
        s += "B HP: " + HpText(lastEnemyHealth) + " " + bossRead + "\n";
        s += "H " + heroRead + "\n";
        s += "t=" + elapsed + " HERO HP: " + (lastHeroHealth >= 0f ? UKismetStringLibrary.Conv_DoubleToString(lastHeroHealth) : "?") + "\n";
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
    string targetEver;
    string hostileEver;
    string firstDrop;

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
        string line = "RIFT 0.1.4   " + selectedTag + "   samples=" + UKismetStringLibrary.Conv_IntToString(frames);
        line += "\nBOSS HP first / low / last   " + HpText(bFirst) + " / " + HpText(bLow) + " / " + HpText(bLast) + "   valid=" + UKismetStringLibrary.Conv_IntToString(bCount);
        line += "\nHERO HP first / low / last   " + HpText(hFirst) + " / " + HpText(hLow) + " / " + HpText(hLast) + "   valid=" + UKismetStringLibrary.Conv_IntToString(hCount);
        line += "\nEVER   TARGETABLE " + targetEver + "   HOSTILE " + hostileEver;
        line += "\nDROP " + firstDrop + "   END " + reason;
        line += "\nB " + bossRead + "\nH " + heroRead;
        line += "\nCleanup issued=" + UKismetStringLibrary.Conv_IntToString(issued) + "   adds unknown";
        return line;
    }

    void Sample(double age)
    {
        elapsed = UKismetStringLibrary.Conv_IntToString((int)age);
        stateText = "BASELINE / NO ATTACK / 5s";
        var unit = enemy as ABaseCharacter;
        var hero = World.Player(this) as ABaseCharacter;
        if (!UKismetSystemLibrary.IsValid(hero)) hero = null;
        targetText = unit == null ? "?" : (unit.IsTargetable() ? "YES" : "NO");
        hostileText = unit == null || hero == null ? "?" : (unit.IsHostileTowards(hero) ? "YES" : "NO");
        float hp = ReadHp(unit, true);
        float heroHp = ReadHp(hero, false);
        Record(hp, heroHp);
        if (hp > 0f) sawHealthy = true;
        if (lastEnemyHealth >= 0f && hp >= 0f && hp != lastEnemyHealth)
            Say("Boss HP " + HpText(lastEnemyHealth) + " -> " + HpText(hp), 5f);
        if (heroSampleSeen && heroHp >= 0f && heroHp < previousHeroHealth - 0.05f && !sawHeroDamage)
        {
            sawHeroDamage = true;
            resultText = "Hero HP " + HpText(previousHeroHealth) + " -> " + HpText(heroHp);
            firstDrop = resultText;
            Say(resultText, 6f);
        }
        lastEnemyHealth = hp;
        lastHeroHealth = heroHp;
        previousHeroHealth = heroHp;
        heroSampleSeen = heroHp >= 0f;
        UpdateHud();
    }

    string TagFor(string id)
    {
        if (id == "BossSoulWitch") return "SW.Mob.Witch.Type3";
        if (id == "BossSupremeEvoker") return "SW.Mob.SupremeEvoker";
        if (id == "BossRedstone") return "SW.Mob.Monstrosity.RedStone";
        if (id == "BossWitch") return "SW.Mob.Witch";
        if (id == "BossEvoker") return "SW.Mob.Evoker";
        return "";
    }

    string LabelFor(string id)
    {
        if (id == "BossSoulWitch") return "Soul Witch / SW.Mob.Witch.Type3";
        if (id == "BossSupremeEvoker") return "Supreme Evoker / SW.Mob.SupremeEvoker";
        if (id == "BossRedstone") return "Redstone Monstrosity / SW.Mob.Monstrosity.RedStone";
        if (id == "BossWitch") return "control / SW.Mob.Witch";
        if (id == "BossEvoker") return "control / SW.Mob.Evoker";
        return "";
    }

    bool IsActive()
    {
        return state == WaitingForPlayer || state == SpawnRequest || state == Observing;
    }

    int CleanupTrackedTarget()
    {
        if (ticket != null)
        {
            ticket.Unbind();
            ticket = null;
        }
        int issued = 0;
        if (enemy != null && enemy != this && enemy != World.Player(this) && UKismetSystemLibrary.IsValid(enemy))
        {
            USWGameplayUtil.DeprecatedActorTeardown(enemy);
            if (UKismetSystemLibrary.IsValid(enemy)) enemy.K2_DestroyActor();
            issued++;
        }
        enemy = null;
        return issued;
    }

    void FinishObservation(string result)
    {
        if (state == Finished || state == Failed) return;
        if (state == Observing) durationMs = (int)((World.RealTime(this) - spawnedAt) * 1000.0);
        state = Finished;
        stateText = "FINISHED - observation ended";
        resultText = result;
        tracked = enemy;
        int cleaned = CleanupTrackedTarget();
        issuedCount = cleaned;
        endReason = result;
        auditPending = cleaned > 0;
        auditAt = World.RealTime(this) + 1.0;
        ExportMarker("end");
        saved = Summary(result, cleaned) + "\nExport " + exportStatus + "  pre HP " + HpText(baseline);
        StopDeathListener();
        Say("ended: " + result + "; tracked-target cleanup issued=" + UKismetStringLibrary.Conv_IntToString(cleaned), 11f);
        UpdateHud();
    }

    void FailProbe(string reason)
    {
        if (state == Finished || state == Failed) return;
        endReason = reason;
        ExportMarker("fail");
        state = Failed;
        stateText = "FAILED - " + reason;
        resultText = reason + " export=" + exportStatus;
        StopDeathListener();
        ticket?.Unbind();
        ticket = null;
        enemy = null;
        Say("FAILED: " + reason, 11f);
        UpdateHud();
    }

    public void OnButtonPressed(string id)
    {
        if (stopped) return;
        if (id == "BossReview")
        {
            if (IsActive() || saved == "") { Say("No finished summary available yet", 4f); return; }
            state = Finished;
            HideHud();
            UpdateHud();
            return;
        }
        if (id == "BossClear")
        {
            if (state == Finished || state == Failed || state == Idle)
            {
                int issued0 = CleanupTrackedTarget();
                resultText = "manual-clear issued=" + UKismetStringLibrary.Conv_IntToString(issued0);
                state = Finished;
                stateText = "STOPPED - manual clear";
                Say("no active observation; clear issued=" + UKismetStringLibrary.Conv_IntToString(issued0), 6f);
                UpdateHud();
                return;
            }
            if (state == SpawnRequest) { pendingStop = "manual-clear"; return; }
            FinishObservation("manual-clear");
            return;
        }
        if (auditPending || (id != "BossSoulWitch" && id != "DryRun")) return;
        if (!LocalOnly()) { Say("Offline single player only", 5f); return; }
        string tag = id == "DryRun" ? "SELF" : TagFor(id);
        if (tag == "")
        {
            Say("unknown button ignored: " + id, 5f);
            return;
        }
        if (IsActive())
        {
            Say("busy: finish/clear current test first (" + stateText + ")", 8f);
            return;
        }
        int issued = CleanupTrackedTarget();
        ResetStats();
        selectedTag = tag;
        dryRun = id == "DryRun";
        selectedLabel = dryRun ? "Self-check" : LabelFor(id);
        runKey = UKismetGuidLibrary.Conv_GuidToString(UKismetGuidLibrary.NewGuid());
        checks = 0;
        pendingStop = "";
        durationMs = 0;
        baseline = -1f;
        issuedCount = 0;
        endReason = "none";
        heroLookup = "NA";
        bossLookup = "NA";
        nextPoll = World.RealTime(this);
        readyAt = nextPoll + 3.0;
        EnsureDeathListener();
        state = WaitingForPlayer;
        stateText = "ARMED - waiting for local player (old cleanup=" + UKismetStringLibrary.Conv_IntToString(issued) + ")";
        enemyText = "-";
        targetText = "?";
        hostileText = "?";
        resultText = "armed; click another candidate only after this test ends";
        lastEnemyHealth = -1f;
        lastHeroHealth = -1f;
        previousHeroHealth = -1f;
        heroSampleSeen = false;
        sawHealthy = false;
        sawHeroDamage = false;
        bossRead = "-";
        heroRead = "-";
        elapsed = "-";
        Say("armed candidate " + selectedLabel, 8f);
        UpdateHud();
    }

    string runKey = "";
    bool dryRun;
    string pendingStop = "";
    int durationMs;
    int checks;
    float baseline;
    double readyAt;
    double auditAt;
    bool auditPending;
    AActor tracked;
    ABaseCharacter subject;
    string exportStatus = "-";
    int issuedCount;
    string endReason = "none";
    string heroLookup = "NA";
    string bossLookup = "NA";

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
        string name = "RGP014_" + runKey + "_" + phase + "_" + endReason;
        name += "_" + Metric(baseline) + "_" + Num(frames);
        name += "_" + Metric(bFirst) + "_" + Metric(bLow) + "_" + Metric(bLast) + "_" + Num(bCount);
        name += "_" + Metric(hFirst) + "_" + Metric(hLow) + "_" + Metric(hLast) + "_" + Num(hCount);
        name += "_" + (targetEver == "?" ? "NA" : targetEver) + "_" + (hostileEver == "?" ? "NA" : hostileEver);
        name += "_" + Num(issuedCount) + "_" + heroLookup + "_" + bossLookup;
        return name + "_" + Num(durationMs) + ".png";
    }

    bool ExportMarker(string phase)
    {
        if (runKey == "") return false;
        string path = UKismetSystemLibrary.GetProjectSavedDirectory() + "Logs";
        string file = Marker(phase);
        exportStatus = "failed";
        if (!UBlueprintPathsLibrary.DirectoryExists(path) || UBlueprintPathsLibrary.FileExists(path + "/" + file)) return false;
        var blank = UKismetRenderingLibrary.CreateRenderTarget2D(this, 2, 2, ETextureRenderTargetFormat.RTF_RGBA8,
            new FLinearColor { R = 0f, G = 0f, B = 0f, A = 1f }, false, false);
        if (blank == null) return false;
        UKismetRenderingLibrary.ExportRenderTarget(this, blank, path, file);
        UKismetRenderingLibrary.ReleaseRenderTarget2D(blank);
        if (!UBlueprintPathsLibrary.FileExists(path + "/" + file)) return false;
        exportStatus = phase;
        return true;
    }

    void Preflight(double now)
    {
        if (now < nextPoll) return;
        nextPoll = now + PollSeconds;
        if (!LocalOnly()) { FailProbe("not-offline"); return; }
        var hero = World.Player(this) as ABaseCharacter;
        if (hero == null || !UKismetSystemLibrary.IsValid(hero) || World.PlayerController(this) == null)
        { FailProbe("no-player"); return; }
        if (checks == 0) subject = hero;
        if (subject != hero) { FailProbe("player-changed"); return; }
        float hp = ReadHp(hero, false);
        if (checks == 0) baseline = hp;
        if (!(hp > 0f)) { FailProbe("hero-hp-invalid"); return; }
        if (checks > 0 && hp < lastHeroHealth - 0.05f) { FailProbe("unsafe-drop"); return; }
        checks++;
        lastHeroHealth = hp;
        if (now > readyAt + 3.0) { FailProbe("stale"); return; }
        if (now < readyAt || checks < 4) { UpdateHud(); return; }
        baseline = hp;
        if (dryRun) { FinishObservation("self-check"); return; }
        if (!ExportMarker("ready")) { FailProbe("no-export"); return; }
        previousHeroHealth = hp;
        heroSampleSeen = true;
        BeginRequest(now);
    }

    void BeginRequest(double now)
    {
        var spawn = USubsystemBlueprintLibrary.GetWorldSubsystem(this, Unreal.ClassOf<UActorSpawnSubsystem>()) as UActorSpawnSubsystem;
        if (spawn == null) { FailProbe("spawn-subsystem-null"); return; }
        var player = World.Player(this);
        if (player == null || player != subject) { FailProbe("player-changed"); return; }
        ticket = UGameplayStatics.SpawnObject(Unreal.ClassOf<RiftBossTicket>(), this) as RiftBossTicket;
        if (ticket == null) { FailProbe("ticket-null"); return; }
        FGameplayTag tag = GameUI.Tag(selectedTag);
        ticket.Bind(this, tag);
        var origin = player.K2_GetActorLocation();
        var forward = player.GetActorForwardVector();
        var right = new FVector { X = -forward.Y, Y = forward.X, Z = 0f };
        var at = new FVector
        {
            X = origin.X + forward.X * 320f + right.X * 45f,
            Y = origin.Y + forward.Y * 320f + right.Y * 45f,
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
        if (stopped || state != SpawnRequest || sender == null || sender != ticket || actor == null || sender.ConstructSeen) return;
        sender.ConstructSeen = true;
        sender.ConstructedActor = actor;
        Say("post-construct " + UKismetSystemLibrary.GetObjectName(actor), 8f);
        USWGameplayUtil.DeprecatedActorSetup(actor, sender.SpawnTag);
        sender.SetupComplete = true;
        Say("native setup returned", 8f);
    }

    public void HandleSpawned(RiftBossTicket sender, AActor actor)
    {
        if (stopped || state != SpawnRequest || sender == null || sender != ticket || actor == null || sender.Ready) return;
        sender.ResolvedActor = actor;
        sender.Ready = true;
        enemy = actor;
        state = Observing;
        stateText = "OBSERVING - do not attack; waiting for real behavior";
        spawnedAt = World.RealTime(this);
        observeDeadline = spawnedAt + ObserveForSeconds;
        enemyText = UKismetSystemLibrary.GetObjectName(actor);
        nextPoll = spawnedAt + PollSeconds;
        resultText = "no damage inference";
        if (pendingStop != "") { FinishObservation(pendingStop); return; }
        if (!LocalOnly() || World.Player(this) != subject) { FinishObservation("context-change"); return; }
        Sample(0.0);
        Say("B=" + HpText(lastEnemyHealth) + " H=" + HpText(lastHeroHealth) + " T=" + targetText + " hostile=" + hostileText, 8f);
        Say("spawned " + enemyText + " - observe only, no attack", 9f);
        UpdateHud();
    }

    public void HandleFailed(RiftBossTicket sender)
    {
        if (stopped || sender == null || sender != ticket || state != SpawnRequest) return;
        sender.Failed = true;
        FailProbe("native-spawn-failed");
    }

    public void OnDisabled()
    {
        if (IsActive()) FinishObservation("disabled");
        else state = Finished;
        StopDeathListener();
        stopped = true;
        HideHud();
    }

    public override void ReceiveTick(float deltaSeconds)
    {
        if (stopped) return;
        double now = World.RealTime(this);

        if (auditPending && now >= auditAt)
        {
            auditPending = false;
            string status = UKismetSystemLibrary.IsValid(tracked) ? "valid" : "invalid";
            tracked = null;
            ExportMarker(status);
            saved += "\nTarget at +1s: " + status + "  export=" + exportStatus;
            UpdateHud();
        }
        if (state == WaitingForPlayer)
        {
            Preflight(now);
            return;
        }
        if (state == SpawnRequest)
        {
            if (pendingStop == "" && (!LocalOnly() || World.Player(this) != subject)) pendingStop = "context-change";
            if (ticket != null && ticket.Failed) { FailProbe("native-spawn-failed"); return; }
            if (ticket != null && ticket.Ready) return; // HandleSpawned changes state synchronously; defensive.
            if (now >= observeDeadline) FailProbe("spawn-timeout-8s");
            return;
        }
        if (state != Observing) return;
        if (sawHeroDamage) { FinishObservation("hero-drop"); return; }
        if (now < nextPoll) return;
        nextPoll = now + PollSeconds;

        if (!UKismetSystemLibrary.IsValid(enemy))
        {
            FinishObservation(sawHealthy ? "enemy-actor-invalid-after-health" : "enemy-actor-invalid-before-health");
            return;
        }
        if (!LocalOnly() || World.Player(this) != subject) { FinishObservation("context-change"); return; }
        Sample(now - spawnedAt);
        if (sawHeroDamage) FinishObservation("hero-drop");
        else if (lastHeroHealth <= 0f || (frames >= 4 && !sawHealthy)) FinishObservation("bad-reading");
        else if (now >= observeDeadline) FinishObservation("timeout");
    }

    protected override void ReceiveEndPlay(EEndPlayReason EndPlayReason)
    {
        stopped = true;
        StopDeathListener();
        if (ticket != null) ticket.Unbind();
        ticket = null;
        if (EndPlayReason == EEndPlayReason.Destroyed) CleanupTrackedTarget();
        enemy = null;
        HideHud();
    }
}




