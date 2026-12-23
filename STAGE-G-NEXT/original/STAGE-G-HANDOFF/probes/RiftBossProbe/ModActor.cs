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
        font.Size = 17;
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
[ModSetting.Text("仅限离线测试英雄。进入可战斗关卡后打开 Mods 页，依次测试候选标签。每次只生成 1 个，观察是否可选中/敌对/造成真实伤害；随后自动 teardown 并销毁该实测目标。不要攻击，不领奖励。")]
[ModSetting.EventButton("BossSoulWitch", "测试 1：Soul Witch（SW.Mob.Witch.Type3）", ButtonText = "测试 1：Soul Witch（SW.Mob.Witch.Type3）")]
[ModSetting.EventButton("BossSupremeEvoker", "测试 2：Supreme Evoker（SW.Mob.SupremeEvoker）", ButtonText = "测试 2：Supreme Evoker（SW.Mob.SupremeEvoker）")]
[ModSetting.EventButton("BossRedstone", "测试 3：Redstone Monstrosity（SW.Mob.Monstrosity.RedStone）", ButtonText = "测试 3：Redstone Monstrosity（SW.Mob.Monstrosity.RedStone）")]
[ModSetting.EventButton("BossWitch", "对照：SW.Mob.Witch", ButtonText = "对照：SW.Mob.Witch")]
[ModSetting.EventButton("BossEvoker", "对照：SW.Mob.Evoker", ButtonText = "对照：SW.Mob.Evoker")]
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
    const double ObserveForSeconds = 3.5;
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
    double cleanupAt;
    float lastEnemyHealth = -1f;
    float lastHeroHealth = -1f;
    float previousHeroHealth = -1f;
    bool heroSampleSeen;
    bool sawHealthy;
    bool sawTargetable;
    bool sawHostile;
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
        if (stopped || state != Observing) return;
        sawHeroDamage = true;
        resultText = "player-died-game-message-after-candidate-spawn";
        lastHeroHealth = 0f;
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
        string s = "RIFT BOSS PROBE / OFFLINE\n";
        s += "CANDIDATE: " + (selectedLabel != "" ? selectedLabel : "-") + "\n";
        s += "TAG: " + (selectedTag != "" ? selectedTag : "-") + "\n";
        s += "STATE: " + stateText + "\n";
        s += "ENEMY: " + enemyText + "   TARGETABLE: " + targetText + "   HOSTILE: " + hostileText + "\n";
        s += "HERO HP: " + (lastHeroHealth >= 0f ? UKismetStringLibrary.Conv_DoubleToString(lastHeroHealth) : "?") + "\n";
        s += "RESULT: " + (resultText != "" ? resultText : "-");
        hud.SetStatus(s);
    }

    void HideHud()
    {
        if (hud == null) return;
        hud.Hide();
        hud = null;
    }

    float HealthOf(ABaseCharacter character)
    {
        if (character == null) return -1f;
        var asc = character.AbilitySystemComponent;
        if (asc == null) return -1f;
        return asc.GetGameplayAttributeCurrentValue(Unreal.ClassOf<USWAttributeSet>(), "Health");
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
        state = Finished;
        stateText = "FINISHED - observation ended";
        resultText = result;
        int cleaned = CleanupTrackedTarget();
        StopDeathListener();
        Say("ended: " + result + "; tracked-target cleanup issued=" + UKismetStringLibrary.Conv_IntToString(cleaned), 11f);
        UpdateHud();
    }

    void FailProbe(string reason)
    {
        if (state == Finished || state == Failed) return;
        state = Failed;
        stateText = "FAILED - " + reason;
        resultText = reason;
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
            FinishObservation("manual-clear");
            return;
        }
        string tag = TagFor(id);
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
        selectedTag = tag;
        selectedLabel = LabelFor(id);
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
        sawTargetable = false;
        sawHostile = false;
        sawHeroDamage = false;
        cleanupAt = 0.0;
        Say("armed candidate " + selectedLabel, 8f);
        UpdateHud();
    }

    void BeginRequest(double now)
    {
        var spawn = USubsystemBlueprintLibrary.GetWorldSubsystem(this, Unreal.ClassOf<UActorSpawnSubsystem>()) as UActorSpawnSubsystem;
        if (spawn == null) { FailProbe("spawn-subsystem-null"); return; }
        var player = World.Player(this);
        if (player == null) return;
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
        nextPoll = spawnedAt;
        enemyText = UKismetSystemLibrary.GetObjectName(actor);
        // Capture target facts synchronously: a real boss can deal lethal damage before the next delayed poll.
        var character = actor as ABaseCharacter;
        var hero = World.Player(this) as ABaseCharacter;
        float hp = HealthOf(character);
        float heroHp = HealthOf(hero);
        if (heroHp >= 0f)
        {
            previousHeroHealth = heroHp;
            heroSampleSeen = true;
            lastHeroHealth = heroHp;
        }
        if (hp > 0f)
        {
            sawHealthy = true;
            lastEnemyHealth = hp;
            sawTargetable = character != null && character.IsTargetable();
            sawHostile = character != null && hero != null && character.IsHostileTowards(hero);
            targetText = sawTargetable ? "YES" : "NO";
            hostileText = sawHostile ? "YES" : "NO";
            enemyText += " HP " + UKismetStringLibrary.Conv_DoubleToString(hp);
            Say("enemy healthy hp=" + UKismetStringLibrary.Conv_DoubleToString(hp) + " targetable=" + targetText + " hostile=" + hostileText, 10f);
        }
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

        if (state == WaitingForPlayer)
        {
            if (World.Player(this) != null && World.PlayerController(this) != null) BeginRequest(now);
            return;
        }
        if (state == SpawnRequest)
        {
            if (ticket != null && ticket.Failed) { FailProbe("native-spawn-failed"); return; }
            if (ticket != null && ticket.Ready) return; // HandleSpawned changes state synchronously; defensive.
            if (now >= observeDeadline) FailProbe("spawn-timeout-8s");
            return;
        }
        if (state != Observing) return;
        if (now < nextPoll) return;
        nextPoll = now + PollSeconds;

        if (!UKismetSystemLibrary.IsValid(enemy))
        {
            FinishObservation(sawHealthy ? "enemy-actor-invalid-after-health" : "enemy-actor-invalid-before-health");
            return;
        }
        var character = enemy as ABaseCharacter;
        float hp = HealthOf(character);
        var hero = World.Player(this) as ABaseCharacter;
        float heroHp = HealthOf(hero);

        if (hp > 0f && !sawHealthy)
        {
            sawHealthy = true;
            lastEnemyHealth = hp;
            sawTargetable = character != null && character.IsTargetable();
            sawHostile = character != null && hero != null && character.IsHostileTowards(hero);
            targetText = sawTargetable ? "YES" : "NO";
            hostileText = sawHostile ? "YES" : "NO";
            enemyText = UKismetSystemLibrary.GetObjectName(enemy) + " HP " + UKismetStringLibrary.Conv_DoubleToString(hp);
            Say("enemy healthy hp=" + UKismetStringLibrary.Conv_DoubleToString(hp) + " targetable=" + targetText + " hostile=" + hostileText, 10f);
            UpdateHud();
        }
        else if (sawHealthy && hp >= 0f && hp != lastEnemyHealth)
        {
            lastEnemyHealth = hp;
            enemyText = UKismetSystemLibrary.GetObjectName(enemy) + " HP " + UKismetStringLibrary.Conv_DoubleToString(hp);
            Say("enemy hp changed to " + UKismetStringLibrary.Conv_DoubleToString(hp), 7f);
            UpdateHud();
        }

        if (sawHealthy && hp <= 0f)
        {
            state = Finished;
            stateText = "FINISHED - enemy health reached zero";
            resultText = "enemy-died-naturally-without-probe-attack";
            ticket?.Unbind();
            ticket = null;
            enemy = null;
            Say("ended: enemy hp reached zero; no reward action taken", 10f);
            UpdateHud();
            return;
        }

        if (heroHp >= 0f)
        {
            if (heroSampleSeen && !sawHeroDamage && heroHp < previousHeroHealth - 0.05f)
            {
                sawHeroDamage = true;
                resultText = "hero-damage-observed " + UKismetStringLibrary.Conv_DoubleToString(previousHeroHealth)
                    + " -> " + UKismetStringLibrary.Conv_DoubleToString(heroHp);
                Say("REAL DAMAGE OBSERVED: hero HP " + UKismetStringLibrary.Conv_DoubleToString(previousHeroHealth)
                    + " -> " + UKismetStringLibrary.Conv_DoubleToString(heroHp) + "; stopping and cleaning target", 11f);
                lastHeroHealth = heroHp;
                UpdateHud();
                FinishObservation(resultText);
                return;
            }
            previousHeroHealth = heroHp;
            heroSampleSeen = true;
            lastHeroHealth = heroHp;
        }

        if (now >= observeDeadline)
            FinishObservation(sawHeroDamage ? "hero-took-damage-from-candidate" : "no-hero-damage-observed-3.5s");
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
