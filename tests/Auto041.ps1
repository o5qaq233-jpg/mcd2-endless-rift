$ErrorActionPreference = 'Stop'
$srcMod = Get-Content -LiteralPath "$PSScriptRoot/../probes/RiftBossProbe-0.4.1/ModActor.cs" -Raw -Encoding UTF8
$srcMenus = Get-Content -LiteralPath "$PSScriptRoot/../probes/RiftBossProbe-0.4.1/RiftMenus.cs" -Raw -Encoding UTF8
$src = $srcMod + "`n" + $srcMenus
$src = $src -replace '(?m)^using .*\r?\n', ''
$src = $src -replace '(?m)^namespace RiftBossProbe;\r?\n', ''
$src = $src -replace '(?m)^\[ModSetting\..*\]\r?\n', ''

$stubs = @'
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

public class FGameplayAttribute { public string name; }
public class UEnhancedInputLocalPlayerSubsystem {}
public class UInputAction { public string Name = "IA_Test"; public EInputActionValueType ValueType = EInputActionValueType.Boolean; }
public class UInputModifier {}
public class UInputTrigger {}
public class UInputMappingContext {}
public class FKey {}
public class FInputActionValue {}
public enum ETriggerEvent { None=0, Triggered=1, Started=2, Ongoing=4, Canceled=8, Completed=16 }
public struct FInputActionInstance { public UInputAction SourceAction; public ETriggerEvent TriggerEvent; }
public class UEnhancedPlayerInput
{
    public Dictionary<UInputMappingContext,int> AppliedInputContexts = new Dictionary<UInputMappingContext,int>();
    public Dictionary<UInputMappingContext,int> AppliedInputContextData = new Dictionary<UInputMappingContext,int>();
    public Dictionary<string,int> EnhancedActionMappings = new Dictionary<string,int>();
    public Dictionary<UInputAction,FInputActionInstance> ActionInstanceData = new Dictionary<UInputAction,FInputActionInstance>();
    public HashSet<UInputAction> LastInjectedActions = new HashSet<UInputAction>();
}
public enum EInputActionValueType { Boolean=0, Axis1D=1, Axis2D=2, Axis3D=3 }
public class UActorComponent {}
public class UEnhancedInputComponent : UActorComponent {}
public static class UEnhancedInputLibrary
{
    public static double MakeInputActionValueOfType(double x,double y,double z,EInputActionValueType t){return x;}
    public static FInputActionValue GetBoundActionValue(object actor, UInputAction action){ AutoWorld.LastBoundActor = actor; return new FInputActionValue(); }
    public static bool Conv_InputActionValueToBool(FInputActionValue v){ return ReferenceEquals(AutoWorld.LastBoundActor, AutoWorld.PlayerControllerStub) ? AutoWorld.BoundPcTrue : AutoWorld.BoundTrue; }
}
public static class UEnhancedInputLocalPlayerSubsystemScriptMixinLibrary
{
    public static int calls;
    public static void InjectInputForAction(object o,object a,double v,List<UInputModifier> m,List<UInputTrigger> t){}
    public static UEnhancedPlayerInput GetPlayerInput(object s){ return AutoWorld.PlayerInput; }
    public static List<FKey> QueryKeysMappedToAction(object s, object a){ return AutoWorld.MappedKeys; }
}
public class USWAttributeSet {}
public interface IModSettings {}
public class FName { public string Value = ""; public override string ToString(){return Value;} }
public class FGameplayTag { public string Value = ""; public FName TagName = new FName(); }
public struct FGameplayCueParameters { public FGameplayTag OriginalTag; }
public static class UGameplayCueFunctionLibrary
{
    public static List<string> AddedCues = new List<string>();
    public static List<string> ExecutedCues = new List<string>();
    public static List<string> RemovedCues = new List<string>();
    public static void AddGameplayCueOnActor(AActor target, FGameplayTag tag, FGameplayCueParameters p) { AddedCues.Add(tag.Value); }
    public static void ExecuteGameplayCueOnActor(AActor target, FGameplayTag tag, FGameplayCueParameters p) { ExecutedCues.Add(tag.Value); }
    public static void RemoveGameplayCueOnActor(AActor target, FGameplayTag tag, FGameplayCueParameters p) { RemovedCues.Add(tag.Value); }
}
public class UGameplayAbility { public string Name = ""; }
public class FGameplayTagContainerStub { public List<FGameplayTag> GameplayTags = new List<FGameplayTag>(); }
public class FGameplayAbilitySpecHandle { public int Handle; }
public struct FGameplayAbilitySpecStub { public FGameplayAbilitySpecHandle Handle; public UGameplayAbility Ability; public int Level; public int InputID; public int ActiveCount; public FGameplayTagContainerStub DynamicAbilityTags; }
public class FGameplayAbilitySpecContainerStub { public List<FGameplayAbilitySpecStub> Items = new List<FGameplayAbilitySpecStub>(); }
public class TSoftClassPtr<T> {}
public enum EWorldState { InGame = 0, InCutscene = 1, Invalid = 2 }
public enum ESlateColorStylingMode { UseColor_Specified = 0 }
public enum ETextureRenderTargetFormat { RTF_RGBA8 = 0 }
public enum EActorSpawnPriority { EPriority_Normal = 0 }
public enum ESpawnActorCollisionHandlingMethod { AlwaysSpawn = 0 }
public enum EEndPlayReason { Destroyed = 0 }
public enum ETraceTypeQuery { TraceTypeQuery1 = 0 }
public enum EDrawDebugTrace { None = 0 }
public enum EHorizontalAlignment { HAlign_Fill = 0, HAlign_Center = 1 }
public enum EVerticalAlignment { VAlign_Fill = 0, VAlign_Center = 1 }
public struct FHitResult { public bool bBlockingHit; public FVector Location; public FVector ImpactPoint; public float Distance; }
public class FVector { public double X, Y, Z; }
public class FRotator { public double Pitch, Yaw, Roll; }
public class UAnimInstance { public bool Playing; public bool IsAnyMontagePlaying(){ return Playing; } }
public class APlayerController : AActor { public FRotator ControlRotation = new FRotator(); public FRotator GetControlRotation(){ return ControlRotation; } }
public class APlayerCameraManager : AActor
{
    public int FadeInCalls;
    public int FadeOutCalls;
    public int CameraCutCalls;
    public void SetGameCameraCutThisFrame() { CameraCutCalls++; }
    public void StartCameraFade(float fromA, float toA, float dur, FLinearColor col, bool fadeAudio, bool hold)
    {
        if (toA > fromA) FadeInCalls++; else FadeOutCalls++;
    }
}
public class USpringArmComponent : UObject
{
    public bool bEnableCameraLag = true;
    public bool bEnableCameraRotationLag = true;
}
public class ULovikaSpringArmComponent : USpringArmComponent
{
    public int ReinitCalls;
    public int ResetArmCalls;
    public void Reinitialize() { ReinitCalls++; }
    public void ResetDesiredArmLength() { ResetArmCalls++; }
}
public class UKillVolumeComponent : UObject
{
    public FVector BoxExtent = new FVector();
    public int SetExtentCalls;
    public void SetBoxExtent(FVector ext, bool updateOverlaps) { BoxExtent = ext; SetExtentCalls++; }
}
public class AKillBlockVolume : AActor
{
    public UKillVolumeComponent KillVolume = new UKillVolumeComponent();
}
public class AWorldSettings : AActor
{
    public float KillZ = -10000f;
    public bool bEnableWorldBoundsChecks = true;
}
public class FVector2D { public float X, Y; }
public class FTransform { public FVector Location = new FVector(); }
public class FLinearColor { public float R, G, B, A; }
public class FSlateColor { public FLinearColor SpecifiedColor = new FLinearColor(); public ESlateColorStylingMode ColorUseRule; }
public struct FSlateFontInfo { public int Size; }
public struct FMargin { public float Left, Top, Right, Bottom; }

public class UObject {}
public class AActor : UObject
{
    public string Name = "";
    public bool Alive = true;
    public bool Sticky = false;
    public FVector Location = new FVector();
    public FVector Forward = new FVector { X = 1 };
    public object CurrentMontage = null;
    public object GetCurrentMontage() { return CurrentMontage; }
    public FRotator Rotation = new FRotator();
    public FRotator K2_GetActorRotation() { return Rotation; }
    public UAnimInstance AnimInst = null;
    public UAnimInstance GetAnimInstance() { return AnimInst; }
    public FVector K2_GetActorLocation() { return Location; }
    public FVector GetActorForwardVector() { return Forward; }
    public object InputComponent;
    public AActor Owner;
    public AActor Instigator;
    public AActor GetOwner() { return Owner; }
    public AActor GetInstigator() { return Instigator; }
    public int TeleportToCalls;
    public bool LagWasDisabledDuringTeleport;
    public bool K2_TeleportTo(FVector dest, FRotator rot)
    {
        TeleportToCalls++;
        var pc = this as APlayerCharacter;
        if (pc != null && pc.CameraSpringArm != null && !pc.CameraSpringArm.bEnableCameraLag) LagWasDisabledDuringTeleport = true;
        Location = new FVector { X = dest.X, Y = dest.Y, Z = dest.Z };
        Rotation = new FRotator { Pitch = rot.Pitch, Yaw = rot.Yaw, Roll = rot.Roll };
        return true;
    }
    public bool K2_SetActorLocationAndRotation(FVector dest, FRotator rot, bool sweep, out FHitResult hit, bool tp) { hit = new FHitResult(); Location = new FVector { X = dest.X, Y = dest.Y, Z = dest.Z }; Rotation = new FRotator { Pitch = rot.Pitch, Yaw = rot.Yaw, Roll = rot.Roll }; return true; }
    public object GetComponentByClass(Type cls) { return ReferenceEquals(this, AutoWorld.Hero) ? (AutoWorld.HeroEic ? new UEnhancedInputComponent() : null) : (AutoWorld.PcEic ? new UEnhancedInputComponent() : null); }
    public void K2_DestroyActor() { if (!Sticky) Alive = false; }
    protected virtual void ReceiveBeginPlay() {}
    public virtual void ReceiveTick(float deltaSeconds) {}
    protected virtual void ReceiveEndPlay(EEndPlayReason EndPlayReason) {}
}
public class FGameplayEffectQuery {}
public class DummyEffect {}
public static class UAbilitySystemBlueprintLibrary { public static object GetGameplayEffectFromActiveEffectHandle(int id){return new DummyEffect();} }
public class USWAbilitySystemComponent : UObject
{
    public List<int> GetActiveEffects(FGameplayEffectQuery query){return hp<99f ? new List<int>{1} : new List<int>();}
    public bool lookup = true;
    public bool ok = true;
    public bool lookupMelee = true;
    public bool okMelee = true;
    public bool Alive = true;
    public float mul=1f; public float rangedMul=1f; public float hp = 100f; public float hpMax = 100f;
    public float Legacy = 0f;
    public bool ActivateOk = true;
    public int ActivateCalls;
    public List<string> SimpleEvents = new List<string>();
    public FGameplayAbilitySpecContainerStub ActivatableAbilities = new FGameplayAbilitySpecContainerStub();
    public bool TryActivateAbility(FGameplayAbilitySpecHandle h, bool remote) { ActivateCalls++; if(ActivateOk && AutoWorld.Hero!=null && AutoWorld.Hero.AnimInst!=null) AutoWorld.Hero.AnimInst.Playing=true; return ActivateOk; }
    public float GetGameplayAttributeValue(FGameplayAttribute attr, out bool found)
    {
        found = attr.name=="MeleeDamageMultiplier"?okMelee:ok;
        if (attr.name == "MeleeDamageMultiplier") return mul;
        if (attr.name == "RangedDamageMultiplier") return rangedMul;
        if (attr.name == "HealthMax") return hpMax;
        return hp;
    }
    public float GetGameplayAttributeCurrentValue(Type cls, string name) { return Legacy; }
    public void SendSimpleGameplayEvent(FGameplayTag tag)
    {
        SimpleEvents.Add(tag.Value);
        // Simulate native GA_HandleKillzone -> small HP damage + GA_TeleportToSafePoint to KnownSafePositions!
        if (tag.Value == "SW.Event.HandleKillzone" && AutoWorld.Hero != null)
        {
            AutoWorld.Hero.AbilitySystemComponent.hp = Math.Max(1f, AutoWorld.Hero.AbilitySystemComponent.hp - 10f);
            if (AutoWorld.Hero.KnownSafePositions != null && AutoWorld.Hero.KnownSafePositions.Count > 0)
            {
                var safe = AutoWorld.Hero.KnownSafePositions[AutoWorld.Hero.KnownSafePositions.Count - 1];
                AutoWorld.Hero.Location = new FVector { X = safe.X, Y = safe.Y, Z = safe.Z };
            }
        }
    }
    public static USWAbilitySystemComponent GetASC(AActor actor) { var ch = actor as ABaseCharacter; return ch != null ? ch.AbilitySystemComponent : null; }
}
public class ABaseCharacter : AActor
{
    public USWAbilitySystemComponent AbilitySystemComponent = new USWAbilitySystemComponent();
    public bool Targetable = true;
    public bool Hostile = true;
    public bool IsTargetable() { return Targetable; }
    public bool IsHostileTowards(ABaseCharacter hero) { return Hostile; }
}
public class APlayerCharacter : ABaseCharacter
{
    public ULovikaSpringArmComponent CameraSpringArm = new ULovikaSpringArmComponent();
    public List<FVector> KnownSafePositions = new List<FVector>();
    public int TeleportedCallbacks;
    public void OnLocalPlayerTeleported() { TeleportedCallbacks++; }
}
public class ULevelStreamingDynamic : UObject
{
    public string LevelPath;
    public FVector Offset;
    public bool Loaded = true;
    public bool Visible;
    public bool UnloadRequested;
    public bool IsLevelLoaded() { return Loaded; }
    public bool IsLevelVisible() { return Visible; }
    public void SetShouldBeLoaded(bool v) { Loaded = v; }
    public void SetShouldBeVisible(bool v) { Visible = v; }
    public void SetIsRequestingUnloadAndRemoval(bool v) { UnloadRequested = v; }
    public static ULevelStreamingDynamic LoadLevelInstance(object ctx, string levelName, FVector loc, FRotator rot, out bool ok, string overrideName, object cls, bool tempPkg)
    {
        ok = AutoWorld.MapLoadOk;
        if (!ok) return null;
        var lvl = new ULevelStreamingDynamic { LevelPath = levelName, Offset = loc, Loaded = true };
        AutoWorld.StreamedLevels.Add(lvl);
        AutoWorld.LastStreamedLevel = lvl;
        return lvl;
    }
}
public class UWorldSubsystem {}
public class PendingSpawnReq { public RiftBossTicket Ticket; public string Tag; public FVector Location; }
public class UActorSpawnSubsystem : UWorldSubsystem
{
    public void RequestSpawnActorBP(FGameplayTag tag, FTransform at, EActorSpawnPriority priority, UObject owner, object instigator,
        ESpawnActorCollisionHandlingMethod collision, RiftBossTicket ticket, object extra)
    {
        AutoWorld.Requests++;
        AutoWorld.LastTicket = ticket;
        AutoWorld.LastTicketFired = false;
        AutoWorld.LastSpawnTag = tag.Value;
        AutoWorld.PendingSpawns.Add(new PendingSpawnReq { Ticket = ticket, Tag = tag.Value, Location = at.Location });
    }
}
public class UWorldStateSubsystem : UWorldSubsystem { public EWorldState GetCurrentState() { return AutoWorld.State; } }
public class UAsyncAction_ListenForGameplayMessage
{
    public delegate void AsyncGameplayMessageDelegate(UAsyncAction_ListenForGameplayMessage message, FGameplayTag channel);
    public AsyncGameplayMessageDelegate OnMessageReceived;
}
public class ActorSpawnFuncCall
{
    private readonly List<Action<AActor>> calls = new List<Action<AActor>>();
    public static ActorSpawnFuncCall operator +(ActorSpawnFuncCall a, Action<AActor> b) { a.calls.Add(b); return a; }
    public static ActorSpawnFuncCall operator -(ActorSpawnFuncCall a, Action<AActor> b) { a.calls.Remove(b); return a; }
    public void Invoke(AActor actor) { foreach (var c in calls.ToArray()) c(actor); }
}
public class ActorSoftClassFuncCall
{
    private readonly List<Action<TSoftClassPtr<AActor>, AActor>> calls = new List<Action<TSoftClassPtr<AActor>, AActor>>();
    public static ActorSoftClassFuncCall operator +(ActorSoftClassFuncCall a, Action<TSoftClassPtr<AActor>, AActor> b) { a.calls.Add(b); return a; }
    public static ActorSoftClassFuncCall operator -(ActorSoftClassFuncCall a, Action<TSoftClassPtr<AActor>, AActor> b) { a.calls.Remove(b); return a; }
    public void Invoke(TSoftClassPtr<AActor> cls, AActor actor) { foreach (var c in calls.ToArray()) c(cls, actor); }
}
public class UActorSpawnResponseObjectDelegates
{
    public ActorSpawnFuncCall OnPostConstruct = new ActorSpawnFuncCall();
    public ActorSpawnFuncCall OnPostSpawn = new ActorSpawnFuncCall();
    public ActorSoftClassFuncCall OnFailedSpawn = new ActorSoftClassFuncCall();
}

public class UWidget : UObject {}
public class UWidgetTree : UObject { public object RootWidget; }
public class UTextBlock : UWidget
{
    public string Text = "";
    public FSlateFontInfo Font;
    public void SetFont(FSlateFontInfo font) { Font = font; }
    public void SetColorAndOpacity(FSlateColor color) {}
    public void SetText(string text) { Text = text; }
}
public class UBorder : UWidget
{
    public object Child;
    public float PaddingAll;
    public void SetBrushColor(FLinearColor color) {}
    public void SetPadding(FMargin margin) { PaddingAll = margin.Left; }
    public void AddChild(object child) { Child = child; }
}
public class UPanelSlot { public void SetPadding(FMargin m){} public void SetHorizontalAlignment(EHorizontalAlignment h){} public void SetVerticalAlignment(EVerticalAlignment v){} }
public class UVerticalBox : UWidget
{
    public List<UWidget> Children = new List<UWidget>();
    public UPanelSlot AddChildToVerticalBox(UWidget c) { if (c != null) Children.Add(c); return new UPanelSlot(); }
}
public class UHorizontalBox : UWidget
{
    public List<UWidget> Children = new List<UWidget>();
    public UPanelSlot AddChildToHorizontalBox(UWidget c) { if (c != null) Children.Add(c); return new UPanelSlot(); }
}
public class UOverlay : UWidget
{
    public float CenterWidth;
    public List<UWidget> Children = new List<UWidget>();
    public UPanelSlot AddChildToOverlay(UWidget c) { if (c != null) Children.Add(c); return new UPanelSlot(); }
}
public class ButtonClickEvent
{
    private readonly List<Action> handlers = new List<Action>();
    public static ButtonClickEvent operator +(ButtonClickEvent e, Action a) { e.handlers.Add(a); return e; }
    public static ButtonClickEvent operator -(ButtonClickEvent e, Action a) { e.handlers.Remove(a); return e; }
    public void Click() { foreach (var h in handlers.ToArray()) h(); }
}
public class UButton : UWidget
{
    public string Label = "";
    public int FontSize;
    public ButtonClickEvent OnClicked = new ButtonClickEvent();
    public ButtonClickEvent OnHovered = new ButtonClickEvent();
    public void SetBackgroundColor(FLinearColor c) {}
    public void AddChild(UTextBlock t) { if (t != null) { Label = t.Text; FontSize = t.Font.Size; } }
}
public class UCommonActivatableWidget : UWidget
{
    public bool Closed;
    public UWidgetTree WidgetTree = new UWidgetTree();
}
public abstract class ModMenu : UCommonActivatableWidget
{
    public List<UButton> Buttons = new List<UButton>();
    public float BuiltWidth;
    public void InitMenu()
    {
        WidgetTree.RootWidget = Build(WidgetTree);
        var ov = WidgetTree.RootWidget as UOverlay;
        if (ov != null) BuiltWidth = ov.CenterWidth;
    }
    protected abstract UWidget Build(UWidgetTree tree);
    protected UButton WithSounds(UButton b) { if (b != null) Buttons.Add(b); return b; }
    public void Close() { Closed = true; AutoWorld.OpenedMenus.Remove(this); }
}
public static class Ui
{
    public static FLinearColor Color(float r, float g, float b, float a) { return new FLinearColor { R = r, G = g, B = b, A = a }; }
    public static UVerticalBox Column(UWidgetTree t) { return new UVerticalBox(); }
    public static UHorizontalBox Row(UWidgetTree t) { return new UHorizontalBox(); }
    public static UTextBlock Text(UWidgetTree t, string s, int sz, FLinearColor c) { return new UTextBlock { Text = s, Font = new FSlateFontInfo { Size = sz } }; }
    public static UButton Button(UWidgetTree t, string s, int sz) { return new UButton { Label = s, FontSize = sz }; }
    public static UBorder Panel(UWidgetTree t, UWidget c, FLinearColor bg, float pad) { var b = new UBorder { PaddingAll = pad }; b.AddChild(c); return b; }
    public static UOverlay Center(UWidgetTree t, UWidget c, float w) { var o = new UOverlay { CenterWidth = w }; o.AddChildToOverlay(c); return o; }
}
public static class GameLayers { public const string InGameMenu = "SW.UI.Layer.InGameMenu"; }

public static class AutoWorld
{
    public static double Now;
    public static bool Offline = true, Split = false, HasController = true, CanExport = true;
    public static bool NoInput = false, NoAction = false, FailSingleWrite = false;
    public static string Level = "Adventure";
    public static EWorldState State = EWorldState.InGame;
    public static APlayerCharacter Hero;
    public static ModActor ActiveMod;
    public static APlayerCameraManager CameraManager;
    public static AWorldSettings WorldSettingsStub;
    public static UActorSpawnSubsystem Spawn;
    public static UWorldStateSubsystem WorldState;
    public static RiftBossTicket LastTicket;
    public static bool LastTicketFired;
    public static string LastSpawnTag = "";
    public static List<PendingSpawnReq> PendingSpawns = new List<PendingSpawnReq>();
    public static List<ModMenu> OpenedMenus = new List<ModMenu>();
    public static List<ULevelStreamingDynamic> StreamedLevels = new List<ULevelStreamingDynamic>();
    public static List<AKillBlockVolume> SpawnedKillVolumes = new List<AKillBlockVolume>();
    public static int Requests, Cleanups, Setups;
    public static List<string> Toasts = new List<string>();
    public static List<string> Exports = new List<string>();
    public static List<string> AllExports = new List<string>();
    public static UAsyncAction_ListenForGameplayMessage DeathAction;
    public static UEnhancedPlayerInput PlayerInput;
    public static APlayerController PlayerControllerStub;
    public static List<FKey> MappedKeys;
    public static bool BoundTrue, BoundPcTrue;
    public static object LastBoundActor;
    public static bool HeroEic, PcEic;
    public static List<AActor> WorldActors = new List<AActor>();
    public static bool MapLoadOk = false;
    public static bool FloorTraceHit = true;
    public static ULevelStreamingDynamic LastStreamedLevel;

    public static void Reset()
    {
        Now = 0; Offline = true; Split = false; HasController = true; CanExport = true; NoInput = false; NoAction = false; FailSingleWrite = false; Level = "Adventure"; State = EWorldState.InGame;
        Hero = new APlayerCharacter { Name = "MockHero" }; Hero.AbilitySystemComponent.hp = 100f; Hero.AbilitySystemComponent.hpMax = 100f; Hero.InputComponent = new object();
        Hero.KnownSafePositions.Add(new FVector { X = 1234, Y = -567, Z = 212 }); // Stale overworld position
        Hero.AbilitySystemComponent.ActivateOk = true; Hero.AbilitySystemComponent.ActivateCalls = 0;
        Hero.AbilitySystemComponent.ActivatableAbilities.Items.Clear();
        Hero.AbilitySystemComponent.ActivatableAbilities.Items.Add(new FGameplayAbilitySpecStub { Handle = new FGameplayAbilitySpecHandle { Handle = 1 }, Ability = new UGameplayAbility { Name = "GA_Melee" }, Level = 1, InputID = 1, ActiveCount = 0, DynamicAbilityTags = new FGameplayTagContainerStub { GameplayTags = new List<FGameplayTag> { new FGameplayTag { Value = "Ability.Melee", TagName = new FName { Value = "Ability.Melee" } } } } });
        Hero.AbilitySystemComponent.ActivatableAbilities.Items.Add(new FGameplayAbilitySpecStub { Handle = new FGameplayAbilitySpecHandle { Handle = 2 }, Ability = new UGameplayAbility { Name = "GA_Ranged" }, Level = 2, InputID = 2, ActiveCount = 1, DynamicAbilityTags = new FGameplayTagContainerStub { GameplayTags = new List<FGameplayTag> { new FGameplayTag { Value = "Ability.Ranged", TagName = new FName { Value = "Ability.Ranged" } } } } });
        CameraManager = new APlayerCameraManager();
        WorldSettingsStub = new AWorldSettings { KillZ = -10000f, bEnableWorldBoundsChecks = true };
        Spawn = new UActorSpawnSubsystem(); WorldState = new UWorldStateSubsystem();
        LastTicket = null; LastTicketFired = false; LastSpawnTag = ""; Requests = 0; Cleanups = 0; Setups = 0;
        PendingSpawns.Clear(); OpenedMenus.Clear(); StreamedLevels.Clear(); SpawnedKillVolumes.Clear();
        UGameplayCueFunctionLibrary.AddedCues.Clear(); UGameplayCueFunctionLibrary.ExecutedCues.Clear(); UGameplayCueFunctionLibrary.RemovedCues.Clear();
        Toasts.Clear(); Exports.Clear(); WorldActors.Clear(); ModSave.Store.Clear(); MapLoadOk = false; FloorTraceHit = true; LastStreamedLevel = null; DeathAction = new UAsyncAction_ListenForGameplayMessage();
        PlayerControllerStub = new APlayerController(); PlayerInput = new UEnhancedPlayerInput(); PlayerInput.AppliedInputContexts[new UInputMappingContext()] = 0; PlayerInput.ActionInstanceData[new UInputAction{Name="IA_KBM_PrimaryAction"}] = new FInputActionInstance(); MappedKeys = new List<FKey>{ new FKey() }; BoundTrue = false; BoundPcTrue = false; LastBoundActor = null; HeroEic = false; PcEic = true; PlayerControllerStub.InputComponent = new object(); PlayerInput.EnhancedActionMappings["IA_KBM_PrimaryAction"] = 1;
    }
    public static ABaseCharacter NewBoss(float hp = 1000f, string name = "MockBoss")
    {
        var b = new ABaseCharacter { Name = name }; b.AbilitySystemComponent.hpMax = hp; b.AbilitySystemComponent.hp = hp; return b;
    }
    public static void FireSpawn(ABaseCharacter boss)
    {
        if (LastTicket == null || LastTicketFired) throw new Exception("no unfired request ticket");
        LastTicketFired = true;
        LastTicket.OnPostConstruct.Invoke(boss);
        LastTicket.OnPostSpawn.Invoke(boss);
    }
    public static List<ABaseCharacter> FireAllPendingSpawns(float nativeStartMaxHp = 8f)
    {
        var list = new List<ABaseCharacter>();
        var batch = PendingSpawns.ToList();
        PendingSpawns.Clear();
        foreach (var req in batch)
        {
            // Realistic MCD2 native mob start: normal mobs start with HealthMax=8 (or 1000 for Witch.Type3)
            float startMax = req.Tag.Contains("Witch.Type3") || req.Tag.Contains("SupremeEvoker") ? 1000f : nativeStartMaxHp;
            var foe = NewBoss(startMax, "Foe_" + req.Tag.Replace(".", "_"));
            foe.Location = new FVector { X = req.Location.X, Y = req.Location.Y, Z = req.Location.Z };
            // Realistic UE5 KillZ check! If spawned below WorldSettings.KillZ, engine instantly kills foe!
            if (WorldSettingsStub.bEnableWorldBoundsChecks && foe.Location.Z < WorldSettingsStub.KillZ)
            {
                foe.AbilitySystemComponent.hp = 0f;
            }
            WorldActors.Add(foe);
            req.Ticket.OnPostConstruct.Invoke(foe);
            req.Ticket.OnPostSpawn.Invoke(foe);
            list.Add(foe);
        }
        return list;
    }
    public static void FireSpawnFailure()
    {
        if (LastTicket == null || LastTicketFired) throw new Exception("no unfired request ticket");
        LastTicketFired = true;
        LastTicket.OnFailedSpawn.Invoke(new TSoftClassPtr<AActor>(), null);
    }
    public static void FireDeath() { if (DeathAction.OnMessageReceived != null) DeathAction.OnMessageReceived(null, new FGameplayTag()); }
}
public static class World
{
    public static ABaseCharacter Player(object context) { return AutoWorld.Hero; }
    public static APlayerController PlayerController(object context) { return AutoWorld.HasController ? AutoWorld.PlayerControllerStub : null; }
    public static string LevelName(object context) { return AutoWorld.Level; }
    public static double RealTime(object context) { return AutoWorld.Now; }
    public static List<AActor> FindAll(object context, Type cls)
    {
        if (cls == typeof(AWorldSettings)) return new List<AActor> { AutoWorld.WorldSettingsStub };
        return new List<AActor>(AutoWorld.WorldActors);
    }
    public static AActor Spawn(object context, Type cls, FVector location)
    {
        var a = Activator.CreateInstance(cls) as AActor;
        if (a != null)
        {
            a.Location = new FVector { X = location.X, Y = location.Y, Z = location.Z };
            AutoWorld.WorldActors.Add(a);
            var kv = a as AKillBlockVolume;
            if (kv != null) AutoWorld.SpawnedKillVolumes.Add(kv);
        }
        return a;
    }
}
public static class Unreal { public static T ObjectAt<T>(string path) where T:new(){return AutoWorld.NoAction ? default(T) : new T();} public static Type ClassOf<T>() { return typeof(T); } }
public static class UKismetSystemLibrary
{
    public static bool IsStandalone(object context) { return AutoWorld.Offline; }
    public static bool IsSplitScreen(object context) { return AutoWorld.Split; }
    public static bool IsValid(object value)
    {
        if (value == null) return false;
        var actor = value as AActor;
        if (actor != null) return actor.Alive;
        var asc = value as USWAbilitySystemComponent;
        if (asc != null) return asc.Alive;
        return true;
    }
    public static string GetClassDisplayName(object value) { return object.Equals(value,typeof(DummyEffect))?"GE_Dot":"MockASC"; }
    public static string GetObjectName(object o) { var a = o as AActor; if (a != null) return a.Name; var u = o as UInputAction; if (u != null) return u.Name; var g = o as UGameplayAbility; return g != null ? g.Name : ""; }
    public static string GetProjectSavedDirectory() { return Environment.GetEnvironmentVariable("RGP041_TEST_SAVED") ?? (Path.GetTempPath() + "RGP041\\"); }
    public static bool LineTraceSingle(object ctx, FVector start, FVector end, ETraceTypeQuery ch, bool complex, List<AActor> ignore, EDrawDebugTrace dbg, out FHitResult hit, bool ignoreSelf, FLinearColor c1, FLinearColor c2, float dt)
    {
        hit = new FHitResult();
        if (!AutoWorld.FloorTraceHit) return false;
        hit.bBlockingHit = true;
        double floorZ = (start.Z + end.Z) * 0.5;
        hit.Location = new FVector { X = start.X, Y = start.Y, Z = floorZ };
        hit.ImpactPoint = hit.Location;
        return true;
    }
}
public static class UKismetStringLibrary
{
    public static int Len(string s){return s.Length;}
    public static int GetCharacterAsNumber(string s,int i){return s[i];}
    public static string GetSubstring(string s,int i,int n){return s.Substring(i,n);}
    public static string Conv_IntToString(int value) { return value.ToString(System.Globalization.CultureInfo.InvariantCulture); }
    public static string Conv_DoubleToString(double value) { return value.ToString(System.Globalization.CultureInfo.InvariantCulture); }
}
public static class UKismetGuidLibrary
{
    public static Guid NewGuid() { return Guid.NewGuid(); }
    public static string Conv_GuidToString(Guid value) { return value.ToString("N"); }
}
public static class USWCoreGASUtil
{
    public static bool TryGetAttributeSlow(USWAbilitySystemComponent asc, string name, out FGameplayAttribute attr)
    {
        attr = new FGameplayAttribute { name = name }; return asc != null && asc.lookup && (name != "MeleeDamageMultiplier" || asc.lookupMelee);
    }
    public static void SetNumericAttributeBase(USWAbilitySystemComponent asc, FGameplayAttribute attr, float val)
    {
        if (asc == null || attr == null) return;
        if (attr.name == "MeleeDamageMultiplier") asc.mul = val;
        else if (attr.name == "RangedDamageMultiplier") asc.rangedMul = val;
        else if (attr.name == "HealthMax") asc.hpMax = val;
        // Realistic UE GAS PreAttributeBaseChange clamping: Health is ALWAYS clamped to HealthMax!
        else if (attr.name == "Health") asc.hp = Math.Min(val, asc.hpMax);
    }
}
public static class ModSave
{
    public static Dictionary<string, object> Store = new Dictionary<string, object>();
    public static bool Load<T>(string name, out T data) where T : struct
    {
        object v;
        if (Store.TryGetValue(name, out v) && v is T) { data = (T)v; return true; }
        data = default(T);
        return false;
    }
    public static bool Save<T>(string name, T data) where T : struct { Store[name] = data; return true; }
}
public static class USWGameplayUtil
{
    public static void DeprecatedActorSetup(AActor actor, FGameplayTag tag) { AutoWorld.Setups++; }
    public static void DeprecatedActorTeardown(AActor actor) { AutoWorld.Cleanups++; }
}
public static class UGameplayStatics
{
    public static object SpawnObject(Type cls, UObject owner) { return Activator.CreateInstance(cls); }
    public static object GetObjectClass(object value) { return value == null ? null : value.GetType(); }
    public static APlayerCameraManager GetPlayerCameraManager(object ctx, int idx) { return AutoWorld.CameraManager; }
    public static void GetAllActorsOfClass(object ctx, Type cls, out List<AActor> outActors)
    {
        if (cls == typeof(ModActor)) { outActors = AutoWorld.ActiveMod != null ? new List<AActor> { AutoWorld.ActiveMod } : new List<AActor>(); return; }
        outActors = new List<AActor>(AutoWorld.WorldActors);
    }
}
public static class USubsystemBlueprintLibrary
{
    public static object GetLocalPlayerSubSystemFromPlayerController(object controller,Type type){return AutoWorld.NoInput ? null : new UEnhancedInputLocalPlayerSubsystem();}
    public static object GetWorldSubsystem(object context, Type cls)
    {
        if (cls == typeof(UActorSpawnSubsystem)) return AutoWorld.Spawn;
        if (cls == typeof(UWorldStateSubsystem)) return AutoWorld.WorldState;
        return null;
    }
}
public static class GameChannels { public const string UIPlayerDied = "death"; }
public static class GameEvents
{
    public static UAsyncAction_ListenForGameplayMessage Listen(object owner, string channel, object payload, bool once) { return AutoWorld.DeathAction; }
    public static void Stop(UAsyncAction_ListenForGameplayMessage action) {}
}
public static class GameUI
{
    public static FGameplayTag Tag(string value) { return new FGameplayTag { Value = value, TagName = new FName { Value = value } }; }
    public static void Toast(object owner, string message, float seconds) { AutoWorld.Toasts.Add(message); }
    public static UCommonActivatableWidget Open(object ctx, string layer, Type menuClass)
    {
        var m = Activator.CreateInstance(menuClass) as ModMenu;
        if (m != null) { m.InitMenu(); AutoWorld.OpenedMenus.Add(m); }
        return m;
    }
    public static void Close(UCommonActivatableWidget w)
    {
        if (w != null) { w.Closed = true; var m = w as ModMenu; if (m != null) AutoWorld.OpenedMenus.Remove(m); }
    }
}
public class UWidgetBlueprintLibrary { public static object Create(UObject context, Type cls, object controller) { return Activator.CreateInstance(cls); } }
public class ScreenWidget : UObject
{
    public UWidgetTree WidgetTree;
    public const int UnderGameUI = 0;
    public void ShowAt(FVector2D position, FVector2D anchor, int layer) {}
    public void Hide() {}
}
public static class UKismetMathLibrary
{
    public static FTransform MakeTransform(FVector at, FRotator rotation, FVector scale) { return new FTransform { Location = new FVector { X = at.X, Y = at.Y, Z = at.Z } }; }
}
public static class UBlueprintPathsLibrary
{
    public static bool DirectoryExists(string path) { return AutoWorld.CanExport && Directory.Exists(path); }
    public static bool FileExists(string path) { return path.EndsWith("RG041_single_used.png") ? AutoWorld.Exports.Contains("RG041_single_used.png") : File.Exists(path); }
}
public static class UKismetRenderingLibrary
{
    public static object CreateRenderTarget2D(object context, int width, int height, ETextureRenderTargetFormat format, FLinearColor color, bool a, bool b) { return new object(); }
    public static void ExportRenderTarget(object context, object target, string path, string file)
    {
        if (file == "RG041_single_used.png" && AutoWorld.FailSingleWrite) return;
        File.WriteAllText(Path.Combine(path, file), "mock");
        AutoWorld.Exports.Add(file);
        if (!AutoWorld.AllExports.Contains(file)) AutoWorld.AllExports.Add(file);
    }
    public static void ReleaseRenderTarget2D(object target) {}
}
'@

$tail = @'
public class TestActor : ModActor
{
    public void Boot() { AutoWorld.ActiveMod = this; ReceiveBeginPlay(); }
    public void TickAt(double now) { AutoWorld.Now = now; ReceiveTick(0.25f); }
    public void Shutdown() { ReceiveEndPlay(EEndPlayReason.Destroyed); }
}

public class AutoCheck
{
    static void Check(bool ok, string name) { if (!ok) throw new Exception("FAIL " + name); Console.WriteLine("PASS " + name); }
    static T Field<T>(TestActor a, string name)
    {
        var f = typeof(ModActor).GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        if (f == null) throw new Exception("missing field " + name);
        return (T)f.GetValue(a);
    }
    static TestActor Fresh() { AutoWorld.Reset(); var a = new TestActor(); a.Boot(); return a; }
    static int Markers(string phase, int round = -1)
    {
        return AutoWorld.Exports.Count(n => { var p = n.Split('_'); return p[0] == "RGP041" && p[3] == phase && (round < 0 || int.Parse(p[2]) == round); });
    }
    static TestActor ReachRequest()
    {
        var a = Fresh(); double t = 0;
        while (AutoWorld.Requests == 0 && t < 12) { t += 0.25; a.TickAt(t); }
        if (AutoWorld.Requests != 1) throw new Exception("no automatic request");
        return a;
    }

    public static string Run()
    {
        AutoWorld.AllExports.Clear();

        // === PART 1: Preserve all core Overworld probe safety gates & native GAS activation ===
        var a = Fresh(); double t = 0;
        while (AutoWorld.Requests == 0 && t < 10) { t += 0.25; a.TickAt(t); }
        Check(AutoWorld.Requests == 1 && Field<int>(a, "state") == 2 && Markers("ready") == 1, "auto request after stable world without Mods click");
        Check(AutoWorld.LastSpawnTag == "SW.Mob.Witch.Type3" && Markers("ready", 1) == 1, "overworld probe requests Soul Witch and exports ready");

        foreach (var gate in new[] { "offline", "split", "cutscene", "menu", "controller", "hero", "hp" })
        {
            a = Fresh();
            if (gate == "offline") AutoWorld.Offline = false;
            if (gate == "split") AutoWorld.Split = true;
            if (gate == "cutscene") AutoWorld.State = EWorldState.InCutscene;
            if (gate == "menu") AutoWorld.Level = "Menu_Spicewood";
            if (gate == "controller") AutoWorld.HasController = false;
            if (gate == "hero") AutoWorld.Hero = null;
            if (gate == "hp") AutoWorld.Hero.AbilitySystemComponent.hp = -1f;
            for (double tt = 0; tt <= 6; tt += 0.25) a.TickAt(tt);
            Check(AutoWorld.Requests == 0 && Field<int>(a, "state") == 0, "gate blocks " + gate);
        }

        a = Fresh(); AutoWorld.CanExport = false;
        for (double tt = 0; tt <= 6; tt += 0.25) a.TickAt(tt);
        Check(AutoWorld.Requests == 0 && Field<int>(a, "state") == 7 && Field<string>(a, "endReason") == "no-export", "missing export blocks before spawn");

        foreach (string g in new[] { "attr-missing", "attr-notfound", "no-input", "no-action", "marker-used", "marker-write" })
        {
            a = Fresh();
            if (g == "attr-missing") AutoWorld.Hero.AbilitySystemComponent.lookupMelee = false;
            if (g == "attr-notfound") AutoWorld.Hero.AbilitySystemComponent.okMelee = false;
            if (g == "no-input") AutoWorld.NoInput = true;
            if (g == "no-action") AutoWorld.PlayerInput.ActionInstanceData.Clear();
            if (g == "marker-used") AutoWorld.Exports.Add("RG041_single_used.png");
            if (g == "marker-write") AutoWorld.FailSingleWrite = true;
            for (t = 0; t < 8; t += 0.25) a.TickAt(t);
            Check(AutoWorld.Requests == 0 && Field<string>(a, "endReason") == ("guard-" + g), "guard reason " + g);
        }

        // Owned summon + transitive poison cloud cleanup
        a = ReachRequest(); t = AutoWorld.Now;
        var sumBoss = AutoWorld.NewBoss(1000f); sumBoss.Location.X = 160; AutoWorld.Hero.AnimInst = new UAnimInstance();
        var minion = new AActor { Name = "BP_WitchMinion", Owner = sumBoss };
        var cloud = new AActor { Name = "BP_PoisonCloud", Instigator = minion };
        var bystander = new AActor { Name = "BP_TownNpc" };
        AutoWorld.WorldActors.Add(sumBoss); AutoWorld.WorldActors.Add(minion); AutoWorld.WorldActors.Add(cloud); AutoWorld.WorldActors.Add(bystander);
        AutoWorld.FireSpawn(sumBoss);
        a.TickAt(t + 0.25); a.TickAt(t + 0.5);
        sumBoss.AbilitySystemComponent.hp = 970; a.TickAt(t + 0.75); a.TickAt(t + 1.0);
        for (double tt = t + 1.25; tt < t + 8; tt += 0.25) a.TickAt(tt);
        Check(!minion.Alive && !cloud.Alive && bystander.Alive, "owned minion & transitive poison cloud cleaned while unowned bystander preserved");

        // === PART 2: 0.4.1 Negative Regression Test — Instant <0.5s Mob Vanish MUST NEVER Clear Room or Pop RewardMenu! ===
        a = Fresh(); AutoWorld.MapLoadOk = true; AutoWorld.FloorTraceHit = true;
        a.OnButtonPressed("DirectEnterRift");
        t = 0;
        while (AutoWorld.PendingSpawns.Count == 0 && t < 15) { t += 0.25; a.TickAt(t); }
        var vanishFoes = AutoWorld.FireAllPendingSpawns(8f);
        // Simulate 256ms instant death (like legacy KillZ bug): drop all HP to 0 at t+0.25s (< MinRiftKillDwellSeconds=0.5s)
        foreach (var f in vanishFoes) f.AbilitySystemComponent.hp = 0f;
        t += 0.25; a.TickAt(t);
        for (int k = 0; k < 20; k++) { t += 0.25; a.TickAt(t); }
        Check(Field<string>(a, "endReason") == "abnormal-early-mob-death" || !Field<bool>(a, "roomKillConfirmed"), "0.25s abnormal instant mob death is rejected and NEVER counted as room clear");
        Check(AutoWorld.OpenedMenus.OfType<RiftRewardMenu>().Count() == 0, "0.25s abnormal instant mob death NEVER pops RiftRewardMenu");

        // === PART 3: 0.4.1 Full 8-Room Rift Run (Enlarged UI + Native Rift Cue + 3-Step Camera Snap + Positive-Z KillZ Safe + NO RiftCage + Official HandleKillzone + HealthMax-First) ===
        a = Fresh(); AutoWorld.MapLoadOk = true; AutoWorld.FloorTraceHit = true;
        AutoWorld.Hero.Location = new FVector { X = 1234, Y = -567, Z = 212 };
        t = 0;

        a.OnButtonPressed("EnterRift");
        for (int k = 0; k < 12; k++) { t += 0.25; a.TickAt(t); }
        Check(Field<int>(a, "state") == 8, "EnterRift opens LoadoutWait state");
        var loadoutMenu = AutoWorld.OpenedMenus.OfType<RiftLoadoutMenu>().FirstOrDefault();
        Check(loadoutMenu != null && loadoutMenu.Buttons.Count == 6, "RiftLoadoutMenu opened with 5 loadouts + cancel");
        Check(loadoutMenu.BuiltWidth >= 1100f && loadoutMenu.Buttons[0].FontSize >= 24, "RiftLoadoutMenu enlarged to 1120px width and >=24pt button font");

        loadoutMenu.Buttons.First(b => b.Label.Contains("破阵者")).OnClicked.Click();
        Check(loadoutMenu.Closed && Field<string>(a, "selectedPreset") == "vanguard", "Clicking Vanguard button closes LoadoutMenu and arms vanguard preset");

        for (int room = 1; room <= 8; room++)
        {
            double limit = t + 25.0;
            while (AutoWorld.PendingSpawns.Count == 0 && t < limit) { t += 0.25; a.TickAt(t); }
            Check(AutoWorld.PendingSpawns.Count > 0, "R" + room + " spawned wave requests");

            // 1. Verify positive-Z KillZ-safe coordinates (+18000, strictly above WorldSettings.KillZ=-10000) & ZERO RiftCage!
            var realLvl = AutoWorld.StreamedLevels.LastOrDefault(l => l.LevelPath.Contains("/Procedural/"));
            Check(realLvl != null && realLvl.Offset.Z == 18000.0 && realLvl.Offset.X == -600000.0, "R" + room + " streams real tile at positive-Z KillZ-safe dimension (-600000,-600000,+18000)");
            Check(AutoWorld.StreamedLevels.All(l => !l.LevelPath.Contains("RiftCage")), "R" + room + " spawns ZERO RiftCage air walls");

            // 2. Verify ZERO fake StartCameraFade & native GameplayCue.SW.Ability.ContemplateTeleport fired!
            Check(AutoWorld.CameraManager.FadeInCalls == 0 && AutoWorld.CameraManager.FadeOutCalls == 0, "R" + room + " calls ZERO fake StartCameraFade");
            Check(UGameplayCueFunctionLibrary.AddedCues.Count >= room && UGameplayCueFunctionLibrary.AddedCues.All(c => c == "GameplayCue.SW.Ability.ContemplateTeleport"), "R" + room + " triggers native GameplayCue.SW.Ability.ContemplateTeleport");

            // 3. Verify 3-step native camera snap (CameraLag disabled during K2_TeleportTo, OnLocalPlayerTeleported, Reinitialize, SetGameCameraCutThisFrame)
            Check(AutoWorld.Hero.TeleportToCalls >= room && AutoWorld.Hero.LagWasDisabledDuringTeleport, "R" + room + " disables LovikaSpringArm CameraLag before K2_TeleportTo");
            Check(AutoWorld.Hero.TeleportedCallbacks >= room && AutoWorld.Hero.CameraSpringArm.ReinitCalls >= room && AutoWorld.CameraManager.CameraCutCalls >= room, "R" + room + " executes OnLocalPlayerTeleported + CameraSpringArm.Reinitialize + SetGameCameraCutThisFrame");
            Check(Math.Abs(AutoWorld.Hero.Location.Z - 18096.0) < 5.0, "R" + room + " hero landed cleanly at grounded floor offset Z=18096 (+96cm)");

            // 4. Verify official AKillBlockVolume underneath room & KnownSafePositions seeded (no stale Overworld point!)
            var latestKv = AutoWorld.SpawnedKillVolumes.LastOrDefault();
            Check(latestKv != null && latestKv.Alive && latestKv.KillVolume.BoxExtent.X >= 4500.0 && Math.Abs(latestKv.Location.Z - (18096.0 - 480.0)) < 10.0, "R" + room + " spawns official AKillBlockVolume slab underneath room");
            Check(AutoWorld.Hero.KnownSafePositions.Count >= 1 && Math.Abs(AutoWorld.Hero.KnownSafePositions[0].Z - 18096.0) < 10.0, "R" + room + " seeds APlayerCharacter.KnownSafePositions with current Rift floor (cleared stale Overworld)");

            // 5. Verify R8 SupremeEvoker fallback
            if (room == 8)
            {
                Check(AutoWorld.PendingSpawns.Count == 1 && AutoWorld.PendingSpawns[0].Tag == "SW.Mob.SupremeEvoker", "R8 Final Boss requests SW.Mob.SupremeEvoker");
                var evReq = AutoWorld.PendingSpawns[0];
                AutoWorld.PendingSpawns.Clear();
                evReq.Ticket.OnFailedSpawn.Invoke(new TSoftClassPtr<AActor>(), null);
                Check(AutoWorld.PendingSpawns.Count == 1 && AutoWorld.PendingSpawns[0].Tag == "SW.Mob.Witch.Type3", "R8 SupremeEvoker failure falls back to Witch.Type3");
            }

            // Fire all wave spawns (normal mobs start with native HealthMax=8f!)
            var foes = AutoWorld.FireAllPendingSpawns(8f);
            t += 0.25; a.TickAt(t);
            // Verify CameraLag restored cleanly after 0.08s!
            Check(AutoWorld.Hero.CameraSpringArm.bEnableCameraLag && AutoWorld.Hero.CameraSpringArm.bEnableCameraRotationLag, "R" + room + " restores CameraSpringArm CameraLag after snap window");

            // 6. Verify HealthMax was set BEFORE Health so normal mobs reach full 120 HP instead of clamped 8 HP!
            float expHp = room == 8 ? 1200f : (room == 4 ? 1000f : 120f);
            Check(Math.Abs(foes[0].AbilitySystemComponent.hpMax - expHp) < 5f && Math.Abs(foes[0].AbilitySystemComponent.hp - expHp) < 5f, "R" + room + " HealthMax & Health both calibrated to " + expHp + " (not clamped to 8)");

            // 7. Room 1 special checks: free horizontal walking (NO 7.6m pull-back!) + official SW.Event.HandleKillzone fall respawn + cue cleanup!
            if (room == 1)
            {
                var safeCenter = Field<FVector>(a, "roomSafeFloorLocation");
                // Walk 1,500cm (15m!) horizontally on flat ground -> MUST NOT be pulled back!
                AutoWorld.Hero.Location = new FVector { X = safeCenter.X + 1500.0, Y = safeCenter.Y, Z = safeCenter.Z };
                t += 0.25; a.TickAt(t);
                Check(Math.Abs(AutoWorld.Hero.Location.X - (safeCenter.X + 1500.0)) < 1.0, "R1 hero can freely walk 15m horizontally with ZERO pull-back to origin");

                // Now walk off the map edge and fall below Z - 420 -> MUST dispatch native SW.Event.HandleKillzone (damage + respawn to Rift KnownSafePositions)!
                float hpBeforeFall = AutoWorld.Hero.AbilitySystemComponent.hp;
                AutoWorld.Hero.Location = new FVector { X = safeCenter.X + 2000.0, Y = safeCenter.Y, Z = safeCenter.Z - 460.0 };
                t += 0.25; a.TickAt(t);
                Check(AutoWorld.Hero.AbilitySystemComponent.SimpleEvents.Contains("SW.Event.HandleKillzone"), "R1 falling off map edge dispatches native SW.Event.HandleKillzone");
                Check(AutoWorld.Hero.AbilitySystemComponent.hp < hpBeforeFall && Math.Abs(AutoWorld.Hero.Location.Z - safeCenter.Z) < 10.0, "R1 native HandleKillzone deals fall damage and respawns hero on Rift safe floor");

                // Advance past 1.4s -> verify ContemplateTeleport cue cleanly removed
                t += 1.5; a.TickAt(t);
                Check(UGameplayCueFunctionLibrary.RemovedCues.Contains("GameplayCue.SW.Ability.ContemplateTeleport"), "R1 native ContemplateTeleport cue cleanly removed after transition");
            }
            else
            {
                // Advance past MinRiftKillDwellSeconds (0.5s) before normal combat kills
                t += 0.5; a.TickAt(t);
            }

            if (room == 3)
            {
                AutoWorld.FireDeath();
                Check(Field<int>(a, "totemCount") == 0 && Field<int>(a, "state") == 3, "Totem absorbs fatal hit in R3");
            }

            if (foes.Count > 1)
            {
                foes[0].AbilitySystemComponent.hp = 0f;
                t += 0.25; a.TickAt(t);
                Check(Field<int>(a, "state") == 3, "R" + room + " stays in combat after partial wave kill");
            }

            foreach (var f in foes) f.AbilitySystemComponent.hp = 0f;
            t += 0.25; a.TickAt(t);

            int waves = Field<int>(a, "wavesInRoom");
            if (waves == 2)
            {
                Check(AutoWorld.PendingSpawns.Count > 0, "R" + room + " risk door spawns Wave 2");
                var foes2 = AutoWorld.FireAllPendingSpawns(8f);
                t += 0.75; a.TickAt(t);
                foreach (var f in foes2) f.AbilitySystemComponent.hp = 0f;
                t += 0.25; a.TickAt(t);
            }

            for (int q = 0; q < 20; q++) { t += 0.25; a.TickAt(t); }

            if (room < 8)
            {
                Check(Field<int>(a, "state") == 9, "R" + room + " clear opens RewardWait state");
                var rewardMenu = AutoWorld.OpenedMenus.OfType<RiftRewardMenu>().FirstOrDefault();
                Check(rewardMenu != null && rewardMenu.Buttons.Count >= 9, "R" + room + " clear pops RiftRewardMenu");
                Check(rewardMenu.BuiltWidth >= 1150f && rewardMenu.Buttons[0].FontSize >= 22, "R" + room + " RiftRewardMenu enlarged to 1180px width and >=22pt font");

                rewardMenu.Buttons.First(b => b.Label.StartsWith("选卡 1")).OnClicked.Click();
                Check(Field<bool>(a, "cardClaimedThisRoom"), "R" + room + " Card 1 claimed");

                if (room == 2) rewardMenu.Buttons.First(b => b.Label.StartsWith("踏入右门")).OnClicked.Click();
                else rewardMenu.Buttons.First(b => b.Label.StartsWith("踏入左门")).OnClicked.Click();
                Check(rewardMenu.Closed && Field<int>(a, "state") == 1, "R" + room + " door button arms next room");
            }
            else
            {
                for (int r = 0; r < 12; r++) { t += 0.25; a.TickAt(t); }
                Check(Field<int>(a, "state") == 6 && Field<string>(a, "endReason") == "rift-run-complete", "R8 Final Boss clear completes 8-room Rift run");
                Check(Math.Abs(AutoWorld.Hero.Location.X - 1234.0) < 5.0 && Math.Abs(AutoWorld.Hero.Location.Z - 212.0) < 5.0, "Hero returned to Overworld anchor (1234,-567,212)");
                Check(AutoWorld.SpawnedKillVolumes.All(kv => !kv.Alive), "All AKillBlockVolumes cleanly destroyed on Rift exit");
                Check(Math.Abs(AutoWorld.Hero.AbilitySystemComponent.mul - 1.0f) < 0.05f, "Hero MeleeDamageMultiplier restored to 1.0x");
                Check(ModSave.Store.ContainsKey("RiftProfile") && Field<int>(a, "sigils") >= 15, "ModSave persisted RiftProfile with Boss sigils");
            }
        }

        // === PART 4: DirectEnterRift + Endless Mode + Whitebox +8000 fallback ===
        AutoWorld.FloorTraceHit = false;
        a.OnButtonPressed("ToggleEndlessMode");
        a.OnButtonPressed("DirectEnterRift");
        Check(Field<string>(a, "selectedPreset") == "none" && Field<bool>(a, "endlessMode"), "DirectEnterRift sets preset=none and EndlessMode ON");
        double lim2 = t + 20.0;
        while (AutoWorld.PendingSpawns.Count == 0 && t < lim2) { t += 0.25; a.TickAt(t); }
        Check(Field<string>(a, "activeMapSource") == "whitebox" && Math.Abs(AutoWorld.Hero.Location.Z - 8096.0) < 5.0, "Whitebox fallback lands at positive-Z KillZ-safe Z=8096");
        AutoWorld.FireAllPendingSpawns(8f);
        t += 0.25; a.TickAt(t);
        a.OnButtonPressed("ExitRift");
        for (int e = 0; e < 16; e++) { t += 0.25; a.TickAt(t); }
        Check(Field<int>(a, "state") == 7 && !Field<bool>(a, "heroInRiftMap"), "ExitRift cleanly unloads dimension map and returns hero");

        foreach (var fn in AutoWorld.AllExports) Console.WriteLine("MARKER " + fn);
        return "AUTO_041_OK";
    }
}
'@

$tmpDir = Join-Path $env:TEMP ('rgp041-auto-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path (Join-Path $tmpDir 'Logs') -Force | Out-Null
$env:RGP041_TEST_SAVED = $tmpDir + '\'
$code = $stubs + "`n" + $src + "`n" + $tail
Add-Type -TypeDefinition $code -Language CSharp -IgnoreWarnings
$res = [AutoCheck]::Run()
Write-Output $res
Remove-Item -LiteralPath $tmpDir -Recurse -Force -ErrorAction SilentlyContinue
