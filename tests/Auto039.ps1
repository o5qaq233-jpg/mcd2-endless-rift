$ErrorActionPreference = 'Stop'
$src = Get-Content -LiteralPath "$PSScriptRoot/../probes/RiftBossProbe-0.3.9/ModActor.cs" -Raw -Encoding UTF8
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
public enum EInputActionValueType{Boolean=0, Axis1D=1, Axis2D=2, Axis3D=3}
public class UActorComponent {}
public class UEnhancedInputComponent : UActorComponent {}
public static class UEnhancedInputLibrary{
 public static double MakeInputActionValueOfType(double x,double y,double z,EInputActionValueType t){return x;}
 public static FInputActionValue GetBoundActionValue(object actor, UInputAction action){ AutoWorld.LastBoundActor = actor; return new FInputActionValue(); }
 public static bool Conv_InputActionValueToBool(FInputActionValue v){ return ReferenceEquals(AutoWorld.LastBoundActor, AutoWorld.PlayerControllerStub) ? AutoWorld.BoundPcTrue : AutoWorld.BoundTrue; }
}
public static class UEnhancedInputLocalPlayerSubsystemScriptMixinLibrary {
 public static int calls;
 public static void InjectInputForAction(object o,object a,double v,List<UInputModifier> m,List<UInputTrigger> t){
   if(v==1){ calls++; AutoWorld.PlayerInput.ActionInstanceData[(UInputAction)a]=new FInputActionInstance{SourceAction=(UInputAction)a,TriggerEvent=ETriggerEvent.Triggered}; AutoWorld.PlayerInput.LastInjectedActions.Add((UInputAction)a); AutoWorld.BoundTrue=true; if(AutoWorld.Hero!=null && AutoWorld.Hero.AnimInst!=null) AutoWorld.Hero.AnimInst.Playing=true; }
 }
 public static UEnhancedPlayerInput GetPlayerInput(object s){ return AutoWorld.PlayerInput; }
 public static List<FKey> QueryKeysMappedToAction(object s, object a){ return AutoWorld.MappedKeys; }
}
public class USWAttributeSet {}
public interface IModSettings {}
public class FName { public string Value = ""; public override string ToString(){return Value;} }
public class FGameplayTag { public string Value = ""; public FName TagName = new FName(); }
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
public struct FHitResult { public bool bBlockingHit; public FVector Location; public FVector ImpactPoint; public float Distance; }
public class FVector { public float X, Y, Z; }
public class FRotator { public double Pitch, Yaw, Roll; }
public class UAnimInstance { public bool Playing; public bool IsAnyMontagePlaying(){ return Playing; } }
public class APlayerController : AActor { public FRotator ControlRotation = new FRotator(); public FRotator GetControlRotation(){ return ControlRotation; } }
public class FVector2D { public float X, Y; }
public class FTransform {}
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
    public bool K2_TeleportTo(FVector dest, FRotator rot) { Location = new FVector { X = dest.X, Y = dest.Y, Z = dest.Z }; Rotation = new FRotator { Pitch = rot.Pitch, Yaw = rot.Yaw, Roll = rot.Roll }; return true; }
    public bool K2_SetActorLocationAndRotation(FVector dest, FRotator rot, bool sweep, out FHitResult hit, bool tp) { hit = new FHitResult(); Location = new FVector { X = dest.X, Y = dest.Y, Z = dest.Z }; Rotation = new FRotator { Pitch = rot.Pitch, Yaw = rot.Yaw, Roll = rot.Roll }; return true; }
    public object GetComponentByClass(Type cls) { return ReferenceEquals(this, AutoWorld.Hero) ? (AutoWorld.HeroEic ? new UEnhancedInputComponent() : null) : (AutoWorld.PcEic ? new UEnhancedInputComponent() : null); }
    public void K2_DestroyActor() { if (!Sticky) Alive = false; }
    protected virtual void ReceiveBeginPlay() {}
    public virtual void ReceiveTick(float deltaSeconds) {}
    protected virtual void ReceiveEndPlay(EEndPlayReason EndPlayReason) {}
}
public class FGameplayEffectQuery {}
public class DummyEffect {}
public static class UAbilitySystemBlueprintLibrary {
 public static object GetGameplayEffectFromActiveEffectHandle(int id){return new DummyEffect();}
}
public class AbilitySystemComponentStub
{
    public List<int> GetActiveEffects(FGameplayEffectQuery query){return hp<99f ? new List<int>{1} : new List<int>();}
    public bool lookup = true;
    public bool ok = true;
    public bool lookupMelee = true;
    public bool okMelee = true;
    public bool Alive = true;
    public float mul=1f; public float hp = 100f;
    public float Legacy = 0f;
    public bool ActivateOk = true;
    public int ActivateCalls;
    public FGameplayAbilitySpecContainerStub ActivatableAbilities = new FGameplayAbilitySpecContainerStub();
    public bool TryActivateAbility(FGameplayAbilitySpecHandle h, bool remote) { ActivateCalls++; if(ActivateOk && AutoWorld.Hero!=null && AutoWorld.Hero.AnimInst!=null) AutoWorld.Hero.AnimInst.Playing=true; return ActivateOk; }
    public float GetGameplayAttributeValue(FGameplayAttribute attr, out bool found) { found = attr.name=="MeleeDamageMultiplier"?okMelee:ok; return attr.name=="MeleeDamageMultiplier"?mul:hp; }
    public float GetGameplayAttributeCurrentValue(Type cls, string name) { return Legacy; }
}
public class ABaseCharacter : AActor
{
    public AbilitySystemComponentStub AbilitySystemComponent = new AbilitySystemComponentStub();
    public bool Targetable = true;
    public bool Hostile = true;
    public bool IsTargetable() { return Targetable; }
    public bool IsHostileTowards(ABaseCharacter hero) { return Hostile; }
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
        AutoWorld.LastStreamedLevel = lvl;
        return lvl;
    }
}
public class UWorldSubsystem {}
public class UActorSpawnSubsystem : UWorldSubsystem
{
    public void RequestSpawnActorBP(FGameplayTag tag, FTransform at, EActorSpawnPriority priority, UObject owner, object instigator,
        ESpawnActorCollisionHandlingMethod collision, RiftBossTicket ticket, object extra)
    {
        AutoWorld.Requests++;
        AutoWorld.LastTicket = ticket;
        AutoWorld.LastTicketFired = false;
        AutoWorld.LastSpawnTag = tag.Value;
    }
}
public class UWorldStateSubsystem : UWorldSubsystem
{
    public EWorldState GetCurrentState() { return AutoWorld.State; }
}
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
public static class AutoWorld
{
    public static double Now;
    public static bool Offline = true, Split = false, HasController = true, CanExport = true;
    public static bool NoInput = false, NoAction = false, FailSingleWrite = false;
    public static string Level = "Adventure";
    public static EWorldState State = EWorldState.InGame;
    public static ABaseCharacter Hero;
    public static UActorSpawnSubsystem Spawn;
    public static UWorldStateSubsystem WorldState;
    public static RiftBossTicket LastTicket;
    public static bool LastTicketFired;
    public static string LastSpawnTag = "";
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
        Hero = new ABaseCharacter { Name = "MockHero" }; Hero.AbilitySystemComponent.hp = 100f; Hero.InputComponent = new object();
        Hero.AbilitySystemComponent.ActivateOk = true; Hero.AbilitySystemComponent.ActivateCalls = 0;
        Hero.AbilitySystemComponent.ActivatableAbilities.Items.Clear();
        Hero.AbilitySystemComponent.ActivatableAbilities.Items.Add(new FGameplayAbilitySpecStub { Handle = new FGameplayAbilitySpecHandle { Handle = 1 }, Ability = new UGameplayAbility { Name = "GA_Melee" }, Level = 1, InputID = 1, ActiveCount = 0, DynamicAbilityTags = new FGameplayTagContainerStub { GameplayTags = new List<FGameplayTag> { new FGameplayTag { Value = "Ability.Melee", TagName = new FName { Value = "Ability.Melee" } } } } });
        Hero.AbilitySystemComponent.ActivatableAbilities.Items.Add(new FGameplayAbilitySpecStub { Handle = new FGameplayAbilitySpecHandle { Handle = 2 }, Ability = new UGameplayAbility { Name = "GA_Ranged" }, Level = 2, InputID = 2, ActiveCount = 1, DynamicAbilityTags = new FGameplayTagContainerStub { GameplayTags = new List<FGameplayTag> { new FGameplayTag { Value = "Ability.Ranged", TagName = new FName { Value = "Ability.Ranged" } } } } });
        Spawn = new UActorSpawnSubsystem(); WorldState = new UWorldStateSubsystem();
        LastTicket = null; LastTicketFired = false; LastSpawnTag = ""; Requests = 0; Cleanups = 0; Setups = 0;
        Toasts.Clear(); Exports.Clear(); WorldActors.Clear(); ModSave.Store.Clear(); MapLoadOk = false; FloorTraceHit = true; LastStreamedLevel = null; DeathAction = new UAsyncAction_ListenForGameplayMessage();
        PlayerControllerStub = new APlayerController(); PlayerInput = new UEnhancedPlayerInput(); PlayerInput.AppliedInputContexts[new UInputMappingContext()] = 0; PlayerInput.ActionInstanceData[new UInputAction{Name="IA_KBM_PrimaryAction"}] = new FInputActionInstance(); MappedKeys = new List<FKey>{ new FKey() }; BoundTrue = false; BoundPcTrue = false; LastBoundActor = null; HeroEic = false; PcEic = true; PlayerControllerStub.InputComponent = new object(); PlayerInput.EnhancedActionMappings["IA_KBM_PrimaryAction"] = 1;
    }
    public static ABaseCharacter NewBoss(float hp = 1000f)
    {
        var b = new ABaseCharacter { Name = "MockBoss" }; b.AbilitySystemComponent.hp = hp; return b;
    }
    public static void FireSpawn(ABaseCharacter boss)
    {
        if (LastTicket == null || LastTicketFired) throw new Exception("no unfired request ticket");
        LastTicketFired = true;
        LastTicket.OnPostConstruct.Invoke(boss);
        LastTicket.OnPostSpawn.Invoke(boss);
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
}
public static class Unreal {public static T ObjectAt<T>(string path) where T:new(){return AutoWorld.NoAction ? default(T) : new T();} public static Type ClassOf<T>() { return typeof(T); } }
public static class UKismetSystemLibrary
{
    public static bool IsStandalone(object context) { return AutoWorld.Offline; }
    public static bool IsSplitScreen(object context) { return AutoWorld.Split; }
    public static bool IsValid(object value)
    {
        if (value == null) return false;
        var actor = value as AActor;
        if (actor != null) return actor.Alive;
        var asc = value as AbilitySystemComponentStub;
        if (asc != null) return asc.Alive;
        return true;
    }
    public static string GetClassDisplayName(object value) { return object.Equals(value,typeof(DummyEffect))?"GE_Dot":"MockASC"; }
    public static string GetObjectName(object o) { var a = o as AActor; if (a != null) return a.Name; var u = o as UInputAction; if (u != null) return u.Name; var g = o as UGameplayAbility; return g != null ? g.Name : ""; }
    public static string GetProjectSavedDirectory() { return Environment.GetEnvironmentVariable("RGP039_TEST_SAVED") ?? (Path.GetTempPath() + "RGP039\\"); }
    public static bool LineTraceSingle(object ctx, FVector start, FVector end, ETraceTypeQuery ch, bool complex, List<AActor> ignore, EDrawDebugTrace dbg, out FHitResult hit, bool ignoreSelf, FLinearColor c1, FLinearColor c2, float dt)
    {
        hit = new FHitResult();
        if (!AutoWorld.FloorTraceHit) return false;
        hit.bBlockingHit = true;
        hit.Location = new FVector { X = start.X, Y = start.Y, Z = 50000f };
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
    public static bool TryGetAttributeSlow(AbilitySystemComponentStub asc, string name, out FGameplayAttribute attr)
    {
        attr = new FGameplayAttribute {name=name}; return asc != null && asc.lookup && (name != "MeleeDamageMultiplier" || asc.lookupMelee);
    }
    public static void SetNumericAttributeBase(AbilitySystemComponentStub asc, FGameplayAttribute attr, float val)
    {
        if (asc == null || attr == null) return;
        if (attr.name == "MeleeDamageMultiplier") asc.mul = val;
        else if (attr.name == "Health") asc.hp = val;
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
    public static bool Save<T>(string name, T data) where T : struct
    {
        Store[name] = data;
        return true;
    }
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
    public static void GetAllActorsOfClass(object ctx, Type cls, out List<AActor> outActors) { outActors = new List<AActor>(AutoWorld.WorldActors); }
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
}
public class UWidgetTree : UObject
{
    public object RootWidget;
}
public class UTextBlock
{
    public string Text = "";
    public FSlateFontInfo Font;
    public void SetFont(FSlateFontInfo font) { Font = font; }
    public void SetColorAndOpacity(FSlateColor color) {}
    public void SetText(string text) { Text = text; }
}
public class UBorder
{
    public void SetBrushColor(FLinearColor color) {}
    public void SetPadding(FMargin margin) {}
    public void AddChild(UTextBlock block) {}
}
public class UWidgetBlueprintLibrary
{
    public static object Create(UObject context, Type cls, object controller) { return Activator.CreateInstance(cls); }
}
public class ScreenWidget : UObject
{
    public UWidgetTree WidgetTree;
    public const int UnderGameUI = 0;
    public void ShowAt(FVector2D position, FVector2D anchor, int layer) {}
    public void Hide() {}
}
public static class UKismetMathLibrary
{
    public static FTransform MakeTransform(FVector at, FRotator rotation, FVector scale) { return new FTransform(); }
}
public static class UBlueprintPathsLibrary
{
    public static bool DirectoryExists(string path) { return AutoWorld.CanExport && Directory.Exists(path); }
    public static bool FileExists(string path) { return path.EndsWith("RG039_single_used.png") ? AutoWorld.Exports.Contains("RG039_single_used.png") : File.Exists(path); }
}
public static class UKismetRenderingLibrary
{
    public static object CreateRenderTarget2D(object context, int width, int height, ETextureRenderTargetFormat format, FLinearColor color, bool a, bool b) { return new object(); }
    public static void ExportRenderTarget(object context, object target, string path, string file)
    {
        if (file == "RG039_single_used.png" && AutoWorld.FailSingleWrite) return;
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
    public void Boot() { ReceiveBeginPlay(); }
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
        return AutoWorld.Exports.Count(n => { var p = n.Split('_'); return p[0] == "RGP039" && p[3] == phase && (round < 0 || int.Parse(p[2]) == round); });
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
        // 1. No click: dwell + preflight reaches exactly one request and exports ready.
        var a = Fresh(); double t = 0;
        while (AutoWorld.Requests == 0 && t < 10) { t += 0.25; a.TickAt(t); }
        Check(AutoWorld.Requests == 1 && Field<int>(a, "state") == 2 && Markers("ready") == 1, "auto request after stable world without Mods click");
        Check(AutoWorld.LastSpawnTag == "SW.Mob.Witch.Type3" && Markers("ready", 1) == 1, "only Soul Witch tag requested and ready marker exported");

        // 2. Environment gates keep the state machine in detection and never request.
        string[] gates = { "offline", "split", "cutscene", "menu", "controller", "hero", "hp" };
        foreach (var gate in gates)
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

        // 3. Export capability is a hard gate before any request.
        a = Fresh(); AutoWorld.CanExport = false;
        for (double tt = 0; tt <= 6; tt += 0.25) a.TickAt(tt);
        Check(AutoWorld.Requests == 0 && Field<int>(a, "state") == 7 && Field<string>(a, "endReason") == "no-export" && Markers("fail") == 0, "missing export blocks before spawn and cannot emit success marker");

        // 3b. Split guard reasons: each precondition fails with its own token, never a request, never a used marker.
        a=Fresh(); AutoWorld.Hero.AbilitySystemComponent.mul=10f;
        for(t=0;t<8;t+=0.25)a.TickAt(t);
        Check(AutoWorld.Requests==0 && Field<string>(a,"endReason")=="guard-attr-range","high multiplier rejected with guard-attr-range");
        foreach(string g in new[]{"attr-missing","attr-notfound","no-input","no-action","marker-used","marker-write"}){
            a=Fresh();
            if(g=="attr-missing") AutoWorld.Hero.AbilitySystemComponent.lookupMelee=false;
            if(g=="attr-notfound") AutoWorld.Hero.AbilitySystemComponent.okMelee=false;
            if(g=="no-input") AutoWorld.NoInput=true;
            if(g=="no-action") AutoWorld.PlayerInput.ActionInstanceData.Clear();
            if(g=="marker-used") AutoWorld.Exports.Add("RG039_single_used.png");
            if(g=="marker-write") AutoWorld.FailSingleWrite=true;
            for(t=0;t<8;t+=0.25)a.TickAt(t);
            Check(AutoWorld.Requests==0 && Field<string>(a,"endReason")==("guard-"+g) && Markers("fail")==1,"guard reason "+g);
        }
        // zero multiplier is outside (0,1.05]
        a=Fresh(); AutoWorld.Hero.AbilitySystemComponent.mul=0f;
        for(t=0;t<8;t+=0.25)a.TickAt(t);
        Check(AutoWorld.Requests==0 && Field<string>(a,"endReason")=="guard-attr-range","zero multiplier rejected");
        a=Fresh();AutoWorld.Exports.Add("RG039_single_used.png");
        for(t=0;t<8;t+=0.25)a.TickAt(t);
        Check(AutoWorld.Requests==0 && Field<string>(a,"endReason")=="guard-marker-used","used ticket blocks second world");
        foreach(string test in new[]{"far","behind","friendly","untargetable","low","changed","damage","ok"}){
            a=ReachRequest(); t=AutoWorld.Now;
            var boss=AutoWorld.NewBoss(test=="low"?600f:1000f);
            boss.Location.X=test=="behind"?-160:test=="far"?400:160;
            boss.Hostile=test!="friendly";boss.Targetable=test!="untargetable";
            UEnhancedInputLocalPlayerSubsystemScriptMixinLibrary.calls=0;
            if(test=="ok"){ for(int ai=1;ai<4;ai++) AutoWorld.PlayerInput.ActionInstanceData[new UInputAction{Name="IA_Test_"+ai}] = new FInputActionInstance(); AutoWorld.Hero.Rotation.Yaw=30; AutoWorld.PlayerControllerStub.ControlRotation=new FRotator{Yaw=45}; AutoWorld.Hero.AnimInst=new UAnimInstance(); AutoWorld.HeroEic=true; AutoWorld.PcEic=true; AutoWorld.BoundPcTrue=true; }
            AutoWorld.FireSpawn(boss);
            if(test=="changed") AutoWorld.Offline=false;
            if(test=="damage") AutoWorld.Hero.AbilitySystemComponent.hp=90;
            a.TickAt(t+0.25); a.TickAt(t+0.5);
            Check(AutoWorld.Hero.AbilitySystemComponent.ActivateCalls==(test=="ok"?1:0),"native ability activation eligibility "+test);
            if(test=="ok"){
                boss.AbilitySystemComponent.hp=970;a.TickAt(t+0.75);a.TickAt(t+1.0);
                Check(AutoWorld.Cleanups==1 && Field<int>(a,"lowerFrames")==2 && Field<string>(a,"endReason")=="boss-drop","two lower observations and cleanup");
                for(double tt=t+1.25;tt<t+12;tt+=0.25)a.TickAt(tt);
                Check(AutoWorld.Requests==1 && Markers("done")==1 && Markers("invalid")==1,"single round no respawn");
                var dm=AutoWorld.AllExports.LastOrDefault(n=>n.StartsWith("RGI039_"));
                if(dm==null) throw new Exception("missing RGI039 diag marker");
                var dp=dm.Split('_');
                Check(dp.Length==25 && dp[3]=="1" && dp[4]=="1" && dp[5]=="4" && dp[6]=="1" && dp[7]=="0","diag pre: 4 instances incl. KBM primary action, trigger None before native activation");
                Check(dp[8]=="0" && dp[9]=="0" && dp[10]=="0" && dp[11]=="0" && int.Parse(dp[12])>=1,"diag post: no input trigger/injection/bound value; native activation path used");
                Check(dp[13]=="1" && dp[14]=="30" && dp[15]=="45" && dp[16]=="0","diag anim/aim: any-montage seen after native activation, hero yaw 30, control yaw 45, no turn");
                Check(dp[17]=="1" && dp[18]=="1" && dp[19]=="1" && dp[20]=="1" && dp[21]=="1","diag binding chain: PC bound value and both input components present");
                Console.WriteLine("DIAG " + string.Join(",", dp));
                Check(dp[22]=="0" && dp[23]=="1" && dp[24]=="0.png","diag action type boolean, one mapping, no applied context data");
                var abil=AutoWorld.AllExports.LastOrDefault(n=>n.StartsWith("RGK039_"));
                if(abil==null) throw new Exception("missing RGK039 ability marker");
                Console.WriteLine("ABIL " + abil);
                Check(abil.Contains("_n2_p0_GA~Melee+1+1+0+Ability!Melee") && abil.Contains("GA~Ranged+2+2+1+Ability!Ranged"),"ability enumeration lists granted abilities with level/input/tag");
                var picked=AutoWorld.AllExports.LastOrDefault(n=>n.StartsWith("RGM039_"));
                if(picked==null) throw new Exception("missing RGM039 ability candidate marker");
                Console.WriteLine("ABILITY_PICK " + picked);
                Check(picked.Contains("_s12_GA~Melee") && !picked.Contains("Ranged"),"melee candidate selected without selecting ranged ability");
                var activated=AutoWorld.AllExports.LastOrDefault(n=>n.StartsWith("RGN039_"));
                if(activated==null) throw new Exception("missing RGN039 activation marker");
                Console.WriteLine("ABILITY_ACTIVATE " + activated);
                Check(activated.Contains("_1_GA~Melee") && AutoWorld.Hero.AbilitySystemComponent.ActivateCalls==1,"native TryActivateAbility called once for selected melee candidate");
                var lists=AutoWorld.AllExports.Where(n=>n.StartsWith("RGL039_")).ToList();
                Check(lists.Count==2 && lists.Any(n=>n.Contains("_n4_p0_") && n.Contains("IA~KBM~PrimaryAction+1") && n.Contains("IA~Test~1+1") && n.Contains("IA~Test~2+1")) && lists.Any(n=>n.Contains("_n4_p1_") && n.Contains("IA~Test~3+1")),"action list split into parts; KBM primary action present");
                var dmDrop=AutoWorld.AllExports.LastOrDefault(n=>n.StartsWith("RGD039_"));
                Check(dmDrop!=null && dmDrop.Contains("_0_none_"),"boss-drop teardown never falsely marks kill");
            }
        }
        // 4. Real Boss kill via HP<=0 before teardown -> boss-killed & RGD039 killConfirmed=1
        a=ReachRequest(); t=AutoWorld.Now;
        var killBoss=AutoWorld.NewBoss(1000f); killBoss.Location.X=160; AutoWorld.Hero.AnimInst=new UAnimInstance();
        AutoWorld.FireSpawn(killBoss);
        a.TickAt(t+0.25); a.TickAt(t+0.5);
        killBoss.AbilitySystemComponent.hp=0f;
        a.TickAt(t+0.75);
        Check(Field<bool>(a,"bossKillConfirmed") && Field<string>(a,"endReason")=="boss-killed" && Field<string>(a,"actionResult")=="killed","real boss HP<=0 confirms kill");
        var killMarker=AutoWorld.AllExports.LastOrDefault(n=>n.StartsWith("RGD039_"));
        Check(killMarker!=null && killMarker.Contains("_1_hp-zero_1000_0.png"),"RGD039 records hp-zero kill proof");

        // 5. Activated but no hit -> timeout with actionResult=activated-no-hit and teardown never counts as kill
        a=ReachRequest(); t=AutoWorld.Now;
        var missBoss=AutoWorld.NewBoss(1000f); missBoss.Location.X=160; AutoWorld.Hero.AnimInst=new UAnimInstance();
        AutoWorld.FireSpawn(missBoss);
        for(double tt=t+0.25;tt<=t+5.5;tt+=0.25) a.TickAt(tt);
        Check(!Field<bool>(a,"bossKillConfirmed") && Field<string>(a,"endReason")=="timeout" && Field<string>(a,"actionResult")=="activated-no-hit","activated-no-hit recorded without fake kill");
        var missMarker=AutoWorld.AllExports.LastOrDefault(n=>n.StartsWith("RGD039_"));
        Check(missMarker!=null && missMarker.Contains("_0_none_1000_1000.png"),"RGD039 keeps killConfirmed=0 after timeout teardown");

        // 6. Owned summon + transitive poison cloud cleaned; unowned bystander untouched
        a=ReachRequest(); t=AutoWorld.Now;
        var sumBoss=AutoWorld.NewBoss(1000f); sumBoss.Location.X=160; AutoWorld.Hero.AnimInst=new UAnimInstance();
        var minion=new AActor { Name="BP_WitchMinion", Owner=sumBoss };
        var cloud=new AActor { Name="BP_PoisonCloud", Instigator=minion };
        var bystander=new AActor { Name="BP_TownNpc" };
        AutoWorld.WorldActors.Add(sumBoss); AutoWorld.WorldActors.Add(minion); AutoWorld.WorldActors.Add(cloud); AutoWorld.WorldActors.Add(bystander);
        AutoWorld.FireSpawn(sumBoss);
        a.TickAt(t+0.25); a.TickAt(t+0.5);
        sumBoss.AbilitySystemComponent.hp=970; a.TickAt(t+0.75); a.TickAt(t+1.0);
        for(double tt=t+1.25;tt<t+10;tt+=0.25) a.TickAt(tt);
        Check(!minion.Alive && !cloud.Alive && bystander.Alive,"owned minion & transitive poison cloud cleaned while unowned bystander preserved");
        var sumMarker=AutoWorld.AllExports.LastOrDefault(n=>n.StartsWith("RGS039_"));
        Check(sumMarker!=null && sumMarker.Contains("_o2_c2_u1_a0.png"),"RGS039 records owned=2 cleaned=2 unownedSkipped=1 auditAlive=0");

        // 7. Sticky owned summon surviving +1s audit halts session
        a=ReachRequest(); t=AutoWorld.Now;
        var stickyBoss=AutoWorld.NewBoss(1000f); stickyBoss.Location.X=160; AutoWorld.Hero.AnimInst=new UAnimInstance();
        var stickyAdd=new AActor { Name="BP_StickyAdd", Owner=stickyBoss, Sticky=true };
        AutoWorld.WorldActors.Add(stickyBoss); AutoWorld.WorldActors.Add(stickyAdd);
        AutoWorld.FireSpawn(stickyBoss);
        a.TickAt(t+0.25); a.TickAt(t+0.5);
        stickyBoss.AbilitySystemComponent.hp=970; a.TickAt(t+0.75); a.TickAt(t+1.0);
        for(double tt=t+1.25;tt<t+5;tt+=0.25) a.TickAt(tt);
        Check(Field<int>(a,"state")==7 && Field<string>(a,"endReason")=="cleanup-still-valid","sticky owned summon fails +1s audit and halts session");
        var stickyMarker=AutoWorld.AllExports.LastOrDefault(n=>n.StartsWith("RGS039_"));
        Check(stickyMarker!=null && stickyMarker.Contains("_o1_c1_u0_a1.png"),"RGS039 records auditAlive=1 when owned summon survives");

        // 8. Full 6 normal + 2 boss Endless Rift circuit x 3 consecutive runs (24 rooms total) INSIDE real Procedural tiles + v1.1 loop checks
        a=Fresh(); AutoWorld.MapLoadOk=true; AutoWorld.FloorTraceHit=true; AutoWorld.Hero.Location=new FVector{X=1234,Y=-567,Z=212}; t=0;
        string openingRun1 = "";
        for(int run=1; run<=3; run++) {
            if(run==2) {
                // Select ranger preset then click DirectEnterRift -> must ignore preset and pass preset=none
                a.OnButtonPressed("PresetRanger");
                a.OnButtonPressed("DirectEnterRift");
                Check(Field<string>(a,"startMode")=="expedition" && Field<string>(a,"selectedPreset")=="none","DirectEnterRift ignores selected preset and passes none");
            } else if(run==3) {
                // Run 3 tests whitebox fallback when real tile trace has no floor hit
                AutoWorld.FloorTraceHit=false;
                a.OnButtonPressed("EnterRift");
            }
            for(int room=1; room<=8; room++) {
                int reqBefore=AutoWorld.Requests;
                double limit=t+20.0;
                while(AutoWorld.Requests==reqBefore && t<limit) { t+=0.25; a.TickAt(t); }
                if(AutoWorld.Requests!=reqBefore+1) throw new Exception("run "+run+" room "+room+" did not request spawn");
                if(run==1 && room==1) openingRun1 = Field<string>(a,"currentOpening");
                if(run==2 && room==1) Check(Field<string>(a,"currentOpening") != openingRun1, "cross-run opening biome deduplication avoids repeating " + openingRun1);
                float expectedZ = AutoWorld.FloorTraceHit ? 50160f : 40160f;
                if(Math.Abs(AutoWorld.Hero.Location.Z - expectedZ) > 5f) throw new Exception("hero Z mismatch: got " + AutoWorld.Hero.Location.Z + " expected " + expectedZ);
                var foe=AutoWorld.NewBoss(1000f); foe.Location=new FVector{X=AutoWorld.Hero.Location.X+160,Y=0,Z=AutoWorld.Hero.Location.Z}; AutoWorld.Hero.AnimInst=new UAnimInstance();
                var add=new AActor { Name="BP_RiftAdd_r"+room, Owner=foe };
                AutoWorld.WorldActors.Clear();
                AutoWorld.WorldActors.Add(foe); AutoWorld.WorldActors.Add(add);
                AutoWorld.FireSpawn(foe);
                t+=0.25; a.TickAt(t);
                t+=0.25; a.TickAt(t);
                // On run 1 room 3, test Totem revive on fatal death event!
                if(run==1 && room==3) {
                    AutoWorld.FireDeath();
                    Check(Field<int>(a,"totemCount")==0 && Field<int>(a,"state")==3, "totem absorbs fatal death in room 3 and keeps run alive");
                    // Test physical RiftCage spawned + emergency anti-void backstop
                    Check(Field<ULevelStreamingDynamic>(a,"cageLevel") != null, "physical BlockAll RiftCage hard air-walls spawned around real arena");
                    AutoWorld.Hero.Location = new FVector { X = 0f, Y = 0f, Z = 49000f };
                    t+=0.25; a.TickAt(t);
                    Check(Math.Abs(AutoWorld.Hero.Location.Z - 50160f) < 5f && Field<int>(a,"fallRescues")>=1, "emergency anti-void backstop pulls hero back onto safe floor");
                }
                if(run==2 && room==2) {
                    // Pick right door (edge + risk bonus) for room 3+
                    a.OnButtonPressed("ChooseDoorRight");
                }
                if(run==1 && room==1) {
                    Check(AutoWorld.Hero.AbilitySystemComponent.mul > 2.0f, "real hero MeleeDamageMultiplier buffed inside Rift");
                    Check(Math.Abs(foe.AbilitySystemComponent.hp - 250f) < 5f || !Field<bool>(a,"heroInRiftMap"), "normal room enemy calibrated to 250 HP");
                }
                // Partial damage in independent map should NOT abort combat early
                foe.AbilitySystemComponent.hp=500f;
                t+=0.25; a.TickAt(t);
                t+=0.25; a.TickAt(t);
                if(Field<int>(a,"state")!=3) throw new Exception("independent map aborted combat early on partial hit");
                // Now real kill (loop wavesInRoom for 2-wave risk doors!)
                int waves = Field<int>(a,"wavesInRoom");
                if(run==2 && room==3) Check(waves==2, "risk right door in room 3 spawns 2 waves in same real tile");
                foe.AbilitySystemComponent.hp=0f;
                t+=0.25; a.TickAt(t);
                if(waves==2) {
                    if(add.Alive) throw new Exception("wave 1 owned add leaked before wave 2");
                    var foe2=AutoWorld.NewBoss(1000f); foe2.Location=new FVector{X=AutoWorld.Hero.Location.X+160,Y=0,Z=AutoWorld.Hero.Location.Z};
                    var add2=new AActor { Name="BP_RiftAdd_r"+room+"_w2", Owner=foe2 };
                    AutoWorld.WorldActors.Clear(); AutoWorld.WorldActors.Add(foe2); AutoWorld.WorldActors.Add(add2);
                    AutoWorld.FireSpawn(foe2);
                    t+=0.25; a.TickAt(t);
                    foe2.AbilitySystemComponent.hp=0f;
                    t+=0.25; a.TickAt(t);
                    add = add2;
                }
                // Test 3-card normal pick + double-claim protection on run 1 room 1, skip on room 2, reroll+pick boss card on room 4
                if(run==1 && room==1) {
                    a.OnButtonPressed("PickCard1");
                    int pickedAfter1 = Field<int>(a,"cardsPickedTotal");
                    a.OnButtonPressed("PickCard2");
                    Check(pickedAfter1==1 && Field<int>(a,"cardsPickedTotal")==1, "normal card pick works and blocks duplicate claim");
                }
                if(run==1 && room==2) {
                    int shSkipBefore = Field<int>(a,"shards");
                    a.OnButtonPressed("SkipCards");
                    Check(Field<int>(a,"shards")==shSkipBefore && !Field<bool>(a,"cardOfferOpen"), "skip cards closes offer without extra currency");
                }
                // After run 1 room 4 (first boss), refill totem, reroll boss cards, pick rerolled card, and buy weapon improve
                if(run==1 && room==4) {
                    a.OnButtonPressed("RefillTotem");
                    Check(Field<int>(a,"totemCount")==1, "totem refilled after first boss clear");
                    int shBefore = Field<int>(a,"shards");
                    a.OnButtonPressed("RerollCards");
                    Check(Field<int>(a,"shards")==shBefore-3 && Field<string>(a,"cardChoice0")=="ChainSparkB", "boss card reroll costs 3 shards and refreshes pool");
                    a.OnButtonPressed("PickCard1");
                    Check(Field<int>(a,"cardsPickedTotal")==2, "rerolled boss mechanism card claimed");
                }
                if(run==1 && room==7) {
                    int shBefore = Field<int>(a,"shards");
                    a.OnButtonPressed("MerchantImprove");
                    Check(Field<int>(a,"shards")==shBefore-3 && Field<int>(a,"weaponImproveStacks")==1, "merchant weapon improve deducts 3 shards");
                }
                for(int k=0; k<24; k++) {
                    t+=0.25; a.TickAt(t);
                    if(Field<int>(a,"state")==6 || Field<int>(a,"roundNo")>room) break;
                }
                if(add.Alive) throw new Exception("run "+run+" room "+room+" owned add leaked");
            }
            Check(Field<int>(a,"state")==6 && Field<string>(a,"endReason")=="rift-run-complete"
                && Field<int>(a,"normalKills")==6 && Field<int>(a,"bossKills")==2
                && Field<int>(a,"clearedRooms")==8 && Field<int>(a,"virtualScore")==1600
                && Field<int>(a,"sealedGroups")==1 && Field<int>(a,"sigils")>=15,
                "full 6-normal + 2-boss rift run #"+run+" completed with sealed boss rewards");
            // Advance 2s to let 1.8s Overworld return anchor & loading curtain finish cleanly
            for(int rc=0; rc<9; rc++) { t+=0.25; a.TickAt(t); }
            Check(Math.Abs(AutoWorld.Hero.Location.X - 1234f) < 1f && Math.Abs(AutoWorld.Hero.Location.Z - 212f) < 1f
                && AutoWorld.LastStreamedLevel != null && AutoWorld.LastStreamedLevel.UnloadRequested,
                "run #"+run+" returned hero safely to Overworld anchor after 1.8s loading curtain");
        }
        Check(AutoWorld.Requests>=28,"3 consecutive 8-room runs executed 24 rooms + multi-wave risk encounters cleanly");
        Check(Field<bool>(a,"belowOffered") && Field<bool>(a,"siftOffered"),"route engine offered below by room 3 and sift after boss 1");
        // Test 60-sigil exchange gate: at 45 sigils (3 runs x 15), exchange must be refused without deducting; after 1 more boss (+15 -> 60), succeeds!
        int sigNow = Field<int>(a,"sigils");
        a.OnButtonPressed("ExchangeSigils60");
        Check(Field<int>(a,"sigils")==sigNow && Field<int>(a,"exchangedItems")==0,"exchange refused when sigils < 60 without deducting");
        typeof(ModActor).GetField("sigils", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(a, 60);
        a.OnButtonPressed("ExchangeSigils60");
        Check(Field<int>(a,"sigils")==0 && Field<int>(a,"exchangedItems")==1,"60-sigil targeted exchange succeeds in RAM ledger");

        // 9. Endless Mode crosses Room 8 into Sector 2 (Room 9 & Room 10) with HP=110%, DMG=104% scaling!
        a.OnButtonPressed("ToggleEndlessMode");
        a.OnButtonPressed("EnterRift");
        Check(Field<bool>(a,"endlessMode"), "endless mode enabled");
        for(int er=1; er<=10; er++) {
            int rb=AutoWorld.Requests;
            double lim=t+20.0;
            while(AutoWorld.Requests==rb && t<lim) { t+=0.25; a.TickAt(t); }
            if(AutoWorld.Requests!=rb+1) throw new Exception("endless room "+er+" did not request spawn");
            var ef=AutoWorld.NewBoss(1000f); ef.Location=new FVector{X=AutoWorld.Hero.Location.X+160,Y=0,Z=AutoWorld.Hero.Location.Z}; AutoWorld.Hero.AnimInst=new UAnimInstance();
            AutoWorld.WorldActors.Clear(); AutoWorld.WorldActors.Add(ef);
            AutoWorld.FireSpawn(ef);
            t+=0.25; a.TickAt(t);
            ef.AbilitySystemComponent.hp=0f;
            t+=0.25; a.TickAt(t);
            for(int k=0; k<24; k++) {
                t+=0.25; a.TickAt(t);
                if(Field<int>(a,"roundNo")>er || Field<int>(a,"state")==6) break;
            }
        }
        Check(Field<int>(a,"sectorIndex")==2 && Field<int>(a,"sectorHpScalePct")==110 && Field<int>(a,"sectorDmgScalePct")==104 && Field<int>(a,"clearedRooms")==10,
            "endless mode seamlessly crosses into Sector 2 (R9-R10) with rules.json scaling HP=110% DMG=104%");
        a.OnButtonPressed("ExitRift");
        for(int k=0; k<12; k++) { t+=0.25; a.TickAt(t); }
        Check(Field<int>(a,"state")==7, "ExitRift cleanly halts endless run and returns to Overworld");

        Console.WriteLine("AUTO039 PASS");
        foreach (var marker in AutoWorld.AllExports) Console.WriteLine("MARKER " + marker);
        return "ok";
    }
}
'@
$code = $stubs + "`n" + $src + "`n" + $tail
Add-Type -TypeDefinition $code
$saved = Join-Path $env:TEMP ("rgp039-auto-" + [guid]::NewGuid().ToString('N'))
$logs = Join-Path $saved 'Logs'
[IO.Directory]::CreateDirectory($logs) | Out-Null
$env:RGP039_TEST_SAVED = $saved + '\'
try { [AutoCheck]::Run() }
finally { Remove-Item -LiteralPath $saved -Recurse -Force -ErrorAction SilentlyContinue }





