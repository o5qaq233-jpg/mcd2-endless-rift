$ErrorActionPreference = 'Stop'
$srcArmory = Get-Content -LiteralPath "$PSScriptRoot/../probes/RiftBossProbe-0.4.2/RiftArmory.cs" -Raw -Encoding UTF8
$srcMod = Get-Content -LiteralPath "$PSScriptRoot/../probes/RiftBossProbe-0.4.2/ModActor.cs" -Raw -Encoding UTF8
$srcMenus = Get-Content -LiteralPath "$PSScriptRoot/../probes/RiftBossProbe-0.4.2/RiftMenus.cs" -Raw -Encoding UTF8
$src = $srcArmory + "`n" + $srcMod + "`n" + $srcMenus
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
public enum ENCPoolMethod { None = 0 }
public class UNiagaraSystem : UObject { public string AssetPath = ""; }
public class UNiagaraComponent : UObject {}
public static class UNiagaraFunctionLibrary
{
    public static List<string> SpawnedSystems = new List<string>();
    public static UNiagaraComponent SpawnSystemAtLocation(UObject ctx, UNiagaraSystem sys, FVector loc, FRotator rot, FVector scale, bool autoDestroy, bool autoActivate, ENCPoolMethod pool, bool preCull)
    {
        if (sys != null) SpawnedSystems.Add(sys.AssetPath);
        return new UNiagaraComponent();
    }
}
public class UAkAudioEvent : UObject { public string AssetPath = ""; }
public static class UMSAudioStatics
{
    public static List<string> PostedEvents = new List<string>();
    public static int PostEventAtLocation(UObject ctx, UAkAudioEvent ev, FGameplayTag cat, FVector loc, FRotator rot)
    {
        if (ev != null) PostedEvents.Add(ev.AssetPath);
        return 1;
    }
}
public enum EPathFollowingStatus { Idle = 0, Waiting = 1, Paused = 2, Moving = 3 }
public enum EPathFollowingRequestResult { Failed = 0, AlreadyAtGoal = 1, RequestSuccessful = 2 }
public class AAIController : AActor
{
    public EPathFollowingStatus MoveStatus = EPathFollowingStatus.Idle;
    public int MoveToCalls;
    public float LastAcceptRadius;
    public bool LastUsePathfinding;
    public EPathFollowingStatus GetMoveStatus() { return MoveStatus; }
    public EPathFollowingRequestResult MoveToActor(AActor goal, float acceptRadius, bool stopOnOverlap, bool usePathfinding, bool canStrafe, object filterClass, bool allowPartial)
    {
        MoveToCalls++;
        LastAcceptRadius = acceptRadius;
        LastUsePathfinding = usePathfinding;
        MoveStatus = EPathFollowingStatus.Moving;
        AutoWorld.TotalAiMoveToCalls++;
        return EPathFollowingRequestResult.RequestSuccessful;
    }
}
public static class UAIBlueprintHelperLibrary
{
    public static AAIController GetAIController(AActor actor)
    {
        var ch = actor as ABaseCharacter;
        return ch != null ? ch.AiCtrl : null;
    }
}
public class ANavMeshBoundsVolume : AActor {}
public class UNavigationSystemV1 : UObject
{
    public int BoundsUpdatedCalls;
    public int InvokerCalls;
    public void OnNavigationBoundsUpdated(ANavMeshBoundsVolume vol) { BoundsUpdatedCalls++; }
    public void RegisterNavigationInvoker(AActor invoker, float genRadius, float remRadius) { InvokerCalls++; }
    public static UNavigationSystemV1 GetNavigationSystem(UObject ctx) { return AutoWorld.NavSys; }
    public static bool K2_ProjectPointToNavigation(UObject ctx, FVector pt, out FVector proj, object navData, object filter, FVector extent)
    {
        proj = new FVector { X = pt.X, Y = pt.Y, Z = pt.Z };
        return AutoWorld.MockNavMeshReady;
    }
}

// Inventory / Equipment / Pet Talisman stubs faithfully simulating MCD2 behavior (incl. non-salvageable Pet Talismans & Emerald reward on salvage!)
public struct FSWSessionUID { public ulong UID; }
public enum ESalvageOptions { Enabled = 0, Invalid = 1, Unsalvageable = 2, Locked = 3, Salvaged = 4 }
public struct FItemData
{
    public FGameplayTag TypeTag;
    public FSWSessionUID SessionUID;
    public float Power;
}
public struct FInventoryEntry
{
    public FItemData ItemData;
    public int StackCount;
    public FGameplayTag EquippedSlot;
}
public class UInventoryManagerComponent : UObject
{
    public List<FInventoryEntry> Items = new List<FInventoryEntry>();
    public int UpgradePowerCalls;
    public int SetStackZeroCalls;

    public static UInventoryManagerComponent GetComponent(AActor actor)
    {
        var pc = actor as APlayerCharacter;
        return pc != null ? pc.InventoryManagerComponent : null;
    }
    public List<FInventoryEntry> GetAllItems() { return new List<FInventoryEntry>(Items); }
    public List<FInventoryEntry> GetEquippedItems() { return Items.Where(e => !string.IsNullOrEmpty(e.EquippedSlot.Value)).ToList(); }
    public List<FInventoryEntry> GetEquippedItemsOnSlot(FGameplayTag slot) { return Items.Where(e => e.EquippedSlot.Value == slot.Value).ToList(); }
    public bool UnequipItemFromSlot(FGameplayTag slot)
    {
        bool changed = false;
        for (int i = 0; i < Items.Count; i++)
        {
            if (Items[i].EquippedSlot.Value == slot.Value)
            {
                var e = Items[i]; e.EquippedSlot = GameUI.Tag(""); Items[i] = e; changed = true;
            }
        }
        return changed;
    }
    public bool EquipItem(FGameplayTag slot, FSWSessionUID uid)
    {
        UnequipItemFromSlot(slot);
        for (int i = 0; i < Items.Count; i++)
        {
            if (Items[i].ItemData.SessionUID.UID == uid.UID)
            {
                var e = Items[i]; e.EquippedSlot = slot; Items[i] = e; return true;
            }
        }
        return false;
    }
    public bool UpgradeItemPower(FGameplayTag slot, FSWSessionUID uid, float newPower)
    {
        for (int i = 0; i < Items.Count; i++)
        {
            if (Items[i].ItemData.SessionUID.UID == uid.UID)
            {
                var e = Items[i]; e.ItemData.Power = newPower; Items[i] = e; UpgradePowerCalls++; return true;
            }
        }
        return false;
    }
    public void SetItemStackCount(FSWSessionUID uid, int stackAmount)
    {
        if (stackAmount <= 0)
        {
            SetStackZeroCalls++;
            Items.RemoveAll(e => e.ItemData.SessionUID.UID == uid.UID);
        }
    }
}
public static class UInventoryHelperLibrary
{
    public static int SalvageCalls;
    public static bool CanSalvageItem(UObject ctx, FItemData itemData, out ESalvageOptions opt)
    {
        // Faithfully simulate MCD2: Pet Talismans are UNSALVAGEABLE!
        if (itemData.TypeTag.Value.Contains("Talisman")) { opt = ESalvageOptions.Unsalvageable; return false; }
        opt = ESalvageOptions.Enabled;
        return true;
    }
    public static void TrySalvageItems(AActor player, List<FSWSessionUID> ids)
    {
        SalvageCalls++;
        var inv = UInventoryManagerComponent.GetComponent(player);
        var ch = player as ABaseCharacter;
        if (inv == null || ids == null) return;
        foreach (var id in ids)
        {
            int removed = inv.Items.RemoveAll(e => e.ItemData.SessionUID.UID == id.UID && !e.ItemData.TypeTag.Value.Contains("Talisman"));
            // Faithfully simulate MCD2 awarding 25 Emeralds per salvaged item!
            if (removed > 0 && ch != null) ch.AbilitySystemComponent.emeralds += 25f;
        }
    }
}
public static class UActorUtil
{
    public static ulong NextSpawnedUid = 1000;
    public static int SpawnAndEquipCalls;
    static string InferSlot(UInventoryManagerComponent inv, string itemTag)
    {
        if (itemTag.Contains("Talisman"))
        {
            if (inv.GetEquippedItemsOnSlot(GameUI.Tag("SW.ItemSlot.Equipment.Talisman.Slot1")).Count == 0) return "SW.ItemSlot.Equipment.Talisman.Slot1";
            if (inv.GetEquippedItemsOnSlot(GameUI.Tag("SW.ItemSlot.Equipment.Talisman.Slot2")).Count == 0) return "SW.ItemSlot.Equipment.Talisman.Slot2";
            return "SW.ItemSlot.Equipment.Talisman.Slot3";
        }
        if (itemTag.Contains("Artifact"))
        {
            if (inv.GetEquippedItemsOnSlot(GameUI.Tag("SW.ItemSlot.Equipment.Artifact.Slot1")).Count == 0) return "SW.ItemSlot.Equipment.Artifact.Slot1";
            if (inv.GetEquippedItemsOnSlot(GameUI.Tag("SW.ItemSlot.Equipment.Artifact.Slot2")).Count == 0) return "SW.ItemSlot.Equipment.Artifact.Slot2";
            return "SW.ItemSlot.Equipment.Artifact.Slot3";
        }
        if (itemTag.Contains("Helmet")) return "SW.ItemSlot.Equipment.Armor.Helmet";
        if (itemTag.Contains("Chest")) return "SW.ItemSlot.Equipment.Armor.Chest";
        if (itemTag.Contains("Leggings")) return "SW.ItemSlot.Equipment.Armor.Leggings";
        if (itemTag.Contains("Boots")) return "SW.ItemSlot.Equipment.Armor.Boots";
        if (itemTag.Contains("bow") || itemTag.Contains("Bow")) return "SW.ItemSlot.Equipment.RangedWeapon";
        return "SW.ItemSlot.Equipment.MeleeWeapon";
    }
    public static void SpawnAndEquipItem(AActor character, FGameplayTag itemTag, List<FGameplayTag> additionalTags)
    {
        SpawnAndEquipCalls++;
        var inv = UInventoryManagerComponent.GetComponent(character);
        if (inv == null) return;
        ulong uid = ++NextSpawnedUid;
        string slot = InferSlot(inv, itemTag.Value);
        inv.UnequipItemFromSlot(GameUI.Tag(slot));
        inv.Items.Add(new FInventoryEntry
        {
            ItemData = new FItemData { TypeTag = itemTag, SessionUID = new FSWSessionUID { UID = uid }, Power = 80f },
            StackCount = 1,
            EquippedSlot = GameUI.Tag(slot),
        });
    }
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
    public float KillZ = -6400f;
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
    public float mul=1f; public float rangedMul=1f; public float hp = 100f; public float hpMax = 100f; public float emeralds = 500f;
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
        if (attr.name == "Emeralds") return emeralds;
        return hp;
    }
    public float GetGameplayAttributeCurrentValue(Type cls, string name) { return Legacy; }
    public void SendSimpleGameplayEvent(FGameplayTag tag)
    {
        SimpleEvents.Add(tag.Value);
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
    public AAIController AiCtrl = new AAIController();
    public bool Targetable = true;
    public bool Hostile = true;
    public bool IsTargetable() { return Targetable; }
    public bool IsHostileTowards(ABaseCharacter hero) { return Hostile; }
}
public class APlayerCharacter : ABaseCharacter
{
    public ULovikaSpringArmComponent CameraSpringArm = new ULovikaSpringArmComponent();
    public UInventoryManagerComponent InventoryManagerComponent = new UInventoryManagerComponent();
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
    public static UNavigationSystemV1 NavSys;
    public static ANavMeshBoundsVolume NavVolStub;
    public static bool MockNavMeshReady = false;
    public static int TotalAiMoveToCalls;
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

    public static void SeedOverworldGear(APlayerCharacter hero)
    {
        hero.InventoryManagerComponent.Items.Clear();
        hero.InventoryManagerComponent.Items.Add(new FInventoryEntry { ItemData = new FItemData { TypeTag = GameUI.Tag("SW.Item.Sword"), SessionUID = new FSWSessionUID { UID = 101 }, Power = 40f }, StackCount = 1, EquippedSlot = GameUI.Tag("SW.ItemSlot.Equipment.MeleeWeapon") });
        hero.InventoryManagerComponent.Items.Add(new FInventoryEntry { ItemData = new FItemData { TypeTag = GameUI.Tag("SW.Item.Bow"), SessionUID = new FSWSessionUID { UID = 102 }, Power = 40f }, StackCount = 1, EquippedSlot = GameUI.Tag("SW.ItemSlot.Equipment.RangedWeapon") });
        hero.InventoryManagerComponent.Items.Add(new FInventoryEntry { ItemData = new FItemData { TypeTag = GameUI.Tag("SW.Item.Talisman.Wolf"), SessionUID = new FSWSessionUID { UID = 103 }, Power = 40f }, StackCount = 1, EquippedSlot = GameUI.Tag("SW.ItemSlot.Equipment.Talisman.Slot1") });
        hero.AbilitySystemComponent.emeralds = 500f;
    }

    public static void Reset(bool clearModSave = true)
    {
        Now = 0; Offline = true; Split = false; HasController = true; CanExport = true; NoInput = false; NoAction = false; FailSingleWrite = false; Level = "Adventure"; State = EWorldState.InGame;
        Hero = new APlayerCharacter { Name = "MockHero" }; Hero.AbilitySystemComponent.hp = 100f; Hero.AbilitySystemComponent.hpMax = 100f; Hero.InputComponent = new object();
        SeedOverworldGear(Hero);
        Hero.KnownSafePositions.Add(new FVector { X = 1234, Y = -567, Z = 212 });
        Hero.AbilitySystemComponent.ActivateOk = true; Hero.AbilitySystemComponent.ActivateCalls = 0;
        Hero.AbilitySystemComponent.ActivatableAbilities.Items.Clear();
        Hero.AbilitySystemComponent.ActivatableAbilities.Items.Add(new FGameplayAbilitySpecStub { Handle = new FGameplayAbilitySpecHandle { Handle = 1 }, Ability = new UGameplayAbility { Name = "GA_Melee" }, Level = 1, InputID = 1, ActiveCount = 0, DynamicAbilityTags = new FGameplayTagContainerStub { GameplayTags = new List<FGameplayTag> { new FGameplayTag { Value = "Ability.Melee", TagName = new FName { Value = "Ability.Melee" } } } } });
        CameraManager = new APlayerCameraManager();
        WorldSettingsStub = new AWorldSettings { KillZ = -6400f, bEnableWorldBoundsChecks = true };
        NavSys = new UNavigationSystemV1();
        NavVolStub = new ANavMeshBoundsVolume { Name = "RiftNavigation" };
        MockNavMeshReady = false; TotalAiMoveToCalls = 0;
        Spawn = new UActorSpawnSubsystem(); WorldState = new UWorldStateSubsystem();
        LastTicket = null; LastTicketFired = false; LastSpawnTag = ""; Requests = 0; Cleanups = 0; Setups = 0;
        PendingSpawns.Clear(); OpenedMenus.Clear(); StreamedLevels.Clear(); SpawnedKillVolumes.Clear();
        UGameplayCueFunctionLibrary.AddedCues.Clear(); UGameplayCueFunctionLibrary.ExecutedCues.Clear(); UGameplayCueFunctionLibrary.RemovedCues.Clear();
        UNiagaraFunctionLibrary.SpawnedSystems.Clear(); UMSAudioStatics.PostedEvents.Clear();
        UInventoryHelperLibrary.SalvageCalls = 0; UActorUtil.SpawnAndEquipCalls = 0;
        Toasts.Clear(); Exports.Clear(); WorldActors.Clear(); if (clearModSave) ModSave.Store.Clear(); MapLoadOk = false; FloorTraceHit = true; LastStreamedLevel = null; DeathAction = new UAsyncAction_ListenForGameplayMessage();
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
            float startMax = req.Tag.Contains("Witch.Type3") || req.Tag.Contains("SupremeEvoker") ? 1000f : nativeStartMaxHp;
            var foe = NewBoss(startMax, "Foe_" + req.Tag.Replace(".", "_"));
            foe.Location = new FVector { X = req.Location.X, Y = req.Location.Y, Z = req.Location.Z };
            if (WorldSettingsStub.bEnableWorldBoundsChecks && foe.Location.Z < WorldSettingsStub.KillZ) foe.AbilitySystemComponent.hp = 0f;
            WorldActors.Add(foe);
            req.Ticket.OnPostConstruct.Invoke(foe);
            req.Ticket.OnPostSpawn.Invoke(foe);
            list.Add(foe);
        }
        return list;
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
        if (cls == typeof(ANavMeshBoundsVolume)) return new List<AActor> { AutoWorld.NavVolStub };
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
public static class Unreal
{
    public static T ObjectAt<T>(string path) where T : new()
    {
        if (AutoWorld.NoAction) return default(T);
        var inst = new T();
        var ns = inst as UNiagaraSystem;
        if (ns != null) ns.AssetPath = path;
        var ak = inst as UAkAudioEvent;
        if (ak != null) ak.AssetPath = path;
        return inst;
    }
    public static Type ClassOf<T>() { return typeof(T); }
}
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
    public static string GetProjectSavedDirectory() { return Environment.GetEnvironmentVariable("RGP042_TEST_SAVED") ?? (Path.GetTempPath() + "RGP042\\"); }
    public static bool LineTraceSingle(object ctx, FVector start, FVector end, ETraceTypeQuery ch, bool complex, List<AActor> ignore, EDrawDebugTrace dbg, out FHitResult hit, bool ignoreSelf, FLinearColor c1, FLinearColor c2, float dt)
    {
        hit = new FHitResult();
        if (!AutoWorld.FloorTraceHit) return false;
        hit.bBlockingHit = true;
        hit.Location = new FVector { X = start.X, Y = start.Y, Z = (start.Z + end.Z) * 0.5 };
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
        else if (attr.name == "Health") asc.hp = Math.Min(val, asc.hpMax);
        else if (attr.name == "Emeralds") asc.emeralds = val;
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
    public static bool FileExists(string path) { return path.EndsWith("RG042_single_used.png") ? AutoWorld.Exports.Contains("RG042_single_used.png") : File.Exists(path); }
}
public static class UKismetRenderingLibrary
{
    public static object CreateRenderTarget2D(object context, int width, int height, ETextureRenderTargetFormat format, FLinearColor color, bool a, bool b) { return new object(); }
    public static void ExportRenderTarget(object context, object target, string path, string file)
    {
        if (file == "RG042_single_used.png" && AutoWorld.FailSingleWrite) return;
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
    static void Check(bool ok, string name) { if (!ok) { AutoTrace.Fail(name); throw new Exception("FAIL " + name); } AutoTrace.Pass(name); Console.WriteLine("PASS " + name); }
    static T Field<T>(TestActor a, string name)
    {
        var f = typeof(ModActor).GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        if (f == null) throw new Exception("missing field " + name);
        return (T)f.GetValue(a);
    }
    static TestActor Fresh(bool clearModSave = true) { AutoWorld.Reset(clearModSave); var a = new TestActor(); a.Boot(); return a; }
    static int Markers(string phase, int round = -1)
    {
        return AutoWorld.Exports.Count(n => { var p = n.Split('_'); return p[0] == "RGP042" && p[3] == phase && (round < 0 || int.Parse(p[2]) == round); });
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
        AutoTrace.Reset();
        AutoWorld.AllExports.Clear();

        // === PART 1: Overworld Probe Safety Gates ===
        var a = Fresh(); double t = 0;
        while (AutoWorld.Requests == 0 && t < 10) { t += 0.25; a.TickAt(t); }
        Check(AutoWorld.Requests == 1 && Field<int>(a, "state") == 2 && Markers("ready") == 1, "overworld auto request ready");

        foreach (string g in new[] { "attr-missing", "attr-notfound", "no-input", "no-action", "marker-used", "marker-write" })
        {
            a = Fresh();
            if (g == "attr-missing") AutoWorld.Hero.AbilitySystemComponent.lookupMelee = false;
            if (g == "attr-notfound") AutoWorld.Hero.AbilitySystemComponent.okMelee = false;
            if (g == "no-input") AutoWorld.NoInput = true;
            if (g == "no-action") AutoWorld.PlayerInput.ActionInstanceData.Clear();
            if (g == "marker-used") AutoWorld.Exports.Add("RG042_single_used.png");
            if (g == "marker-write") AutoWorld.FailSingleWrite = true;
            for (t = 0; t < 8; t += 0.25) a.TickAt(t);
            Check(AutoWorld.Requests == 0 && Field<string>(a, "endReason") == ("guard-" + g), "guard reason " + g);
        }

        // Owned summon cleanup in Overworld probe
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
        Check(!minion.Alive && !cloud.Alive && bystander.Alive, "owned summon cleanup preserves bystander");

        // === PART 2: Independent RiftArmory COPY-IN Mode (External Gear + Pet Talisman Cloned & Isolated!) ===
        a = Fresh(); AutoWorld.MapLoadOk = true;
        a.OnButtonPressed("DirectEnterRift"); // Copy-In mode!
        t = 0;
        while (AutoWorld.PendingSpawns.Count == 0 && t < 15) { t += 0.25; a.TickAt(t); }
        var armCopy = Field<RiftArmory>(a, "armory");
        Check(armCopy.SessionActive && armCopy.ActiveMode == "copy", "DirectEnterRift opens independent RiftArmory in copy mode");
        var eqInRift = AutoWorld.Hero.InventoryManagerComponent.GetEquippedItems();
        Check(eqInRift.Count == 3 && eqInRift.All(e => e.ItemData.SessionUID.UID >= 1000), "External Sword/Bow/PetTalisman cloned to independent UIDs (>=1000); originals (101/102/103) untouched");
        Check(eqInRift.Any(e => e.ItemData.TypeTag.Value == "SW.Item.Talisman.Wolf"), "External Pet Talisman SW.Item.Talisman.Wolf cloned into Rift Talisman slot");

        // Upgrade Rift weapon clone -> original UID 101 power MUST remain 40f!
        armCopy.ImproveRiftWeapon(AutoWorld.Hero, 150f);
        var origSword = AutoWorld.Hero.InventoryManagerComponent.Items.First(e => e.ItemData.SessionUID.UID == 101);
        var cloneSword = eqInRift.First(e => e.EquippedSlot.Value == "SW.ItemSlot.Equipment.MeleeWeapon");
        var cloneSwordLive = AutoWorld.Hero.InventoryManagerComponent.Items.First(e => e.ItemData.SessionUID.UID == cloneSword.ItemData.SessionUID.UID);
        Check(origSword.ItemData.Power == 40f && cloneSwordLive.ItemData.Power == 150f, "Upgrading Rift weapon clone mutates ONLY clone (150), leaving Overworld original (40) 100% isolated");

        // Exit Rift -> verify ALL original UIDs (101/102/103) restored, ALL clone UIDs (incl. non-salvageable Pet Talisman!) removed, Emeralds == 500!
        AutoWorld.FireAllPendingSpawns(8f);
        t += 0.25; a.TickAt(t);
        a.OnButtonPressed("ExitRift");
        for (int e = 0; e < 16; e++) { t += 0.25; a.TickAt(t); }
        var finalItems = AutoWorld.Hero.InventoryManagerComponent.Items;
        var finalEq = AutoWorld.Hero.InventoryManagerComponent.GetEquippedItems();
        Check(finalItems.Count == 3 && finalItems.All(x => x.ItemData.SessionUID.UID <= 103), "ExitRift removes ALL Rift clones including non-salvageable Pet Talisman via SetItemStackCount(0)");
        Check(finalEq.Count == 3 && finalEq.Any(x => x.ItemData.SessionUID.UID == 103), "ExitRift restores exact original Overworld Sword/Bow/WolfTalisman (UIDs 101/102/103)");
        Check(Math.Abs(AutoWorld.Hero.AbilitySystemComponent.emeralds - 500f) < 0.01f, "ExitRift snaps ATR_Currency.Emeralds back to 500 (ZERO emerald exploit from TrySalvageItems!)");

        // === PART 3: Crash-Recovery Test (Mid-Rift Crash -> Next Startup Auto-Restores Overworld Gear & Emeralds!) ===
        a = Fresh(); AutoWorld.MapLoadOk = true;
        a.OnButtonPressed("EnterRift");
        t = 0;
        for (int k = 0; k < 12; k++) { t += 0.25; a.TickAt(t); }
        var loadoutMenuCrash = AutoWorld.OpenedMenus.OfType<RiftLoadoutMenu>().FirstOrDefault();
        loadoutMenuCrash.Buttons.First(b => b.Label.Contains("兽群守望者")).OnClicked.Click();
        while (AutoWorld.PendingSpawns.Count == 0 && t < 15) { t += 0.25; a.TickAt(t); }
        // Verify Beast Keeper equipped BOTH Wolf + IronGolem Pet Talismans!
        var eqKeeper = AutoWorld.Hero.InventoryManagerComponent.GetEquippedItems();
        Check(eqKeeper.Count(e => e.ItemData.TypeTag.Value.Contains("Talisman")) == 2, "Beast Keeper preset equips BOTH Wolf & IronGolem Pet Talismans");
        // Simulate sudden crash WITHOUT calling ExitRift/EndSession! Preserve inventory & ModSave!
        var crashedInv = AutoWorld.Hero.InventoryManagerComponent.Items.ToList();
        var bMod = Fresh(false); // keep ModSave recovery journal!
        AutoWorld.Hero.InventoryManagerComponent.Items = crashedInv;
        AutoWorld.Hero.AbilitySystemComponent.emeralds = 777f; // simulated emerald drift
        bMod.TickAt(0.25);
        Check(AutoWorld.Hero.InventoryManagerComponent.Items.Count == 3 && AutoWorld.Hero.InventoryManagerComponent.Items.All(x => x.ItemData.SessionUID.UID <= 103), "Crash recovery auto-removes all orphaned Rift items incl. Pet Talismans on next boot");
        Check(Math.Abs(AutoWorld.Hero.AbilitySystemComponent.emeralds - 500f) < 0.01f, "Crash recovery restores pre-Rift Emeralds (500) cleanly");

        // === PART 4: Full 8-Room RiftCircuit8 Run (NavMesh + AI Chase + 12-Anchor Multi-Wave + Native Spawn VFX + Card Lock + Zero False Mid-Run Halts!) ===
        a = Fresh(); AutoWorld.MapLoadOk = true;
        AutoWorld.Hero.Location = new FVector { X = 1234, Y = -567, Z = 212 };
        t = 0;
        a.OnButtonPressed("EnterRift");
        for (int k = 0; k < 12; k++) { t += 0.25; a.TickAt(t); }
        var loadoutMenu = AutoWorld.OpenedMenus.OfType<RiftLoadoutMenu>().FirstOrDefault();
        Check(loadoutMenu != null && loadoutMenu.BuiltWidth >= 1150f && loadoutMenu.Buttons.Count == 6, "RiftLoadoutMenu opens at 1160px with 4 entity kits + Copy-In + cancel");
        loadoutMenu.Buttons.First(b => b.Label.Contains("破阵者")).OnClicked.Click();
        var arm = Field<RiftArmory>(a, "armory");

        double[] expectedEntryX = { 0, -1480, 2920, 7320, 11720, 17120, 21520, 25920, 30320 };
        for (int room = 1; room <= 8; room++)
        {
            // On Room 2 Preflight, simulate hero taking fall/chip damage -> MUST NOT fail with unsafe-drop!
            double limit = t + 25.0;
            bool injectedChip = false;
            while (AutoWorld.PendingSpawns.Count == 0 && t < limit)
            {
                t += 0.25; a.TickAt(t);
                if (room == 2 && !injectedChip && Field<int>(a, "state") == 1)
                {
                    injectedChip = true;
                    AutoWorld.Hero.AbilitySystemComponent.hp -= 12f;
                }
            }
            Check(AutoWorld.PendingSpawns.Count > 0, "R" + room + " spawned Wave 1 cleanly (zero unsafe-drop halt!)");

            // 1. Verify RiftCircuit8 primary battlefield at (0, 0, +18000) & zero Procedural tiles / zero RiftCage!
            Check(AutoWorld.StreamedLevels.All(l => l.LevelPath.Contains("RiftCircuit8") && l.Offset.X == 0 && l.Offset.Y == 0 && l.Offset.Z == 18000), "R" + room + " runs on RiftCircuit8 at (0,0,+18000) with ZERO Procedural/RiftCage");
            Check(Math.Abs(AutoWorld.Hero.Location.X - expectedEntryX[room]) < 5.0 && Math.Abs(AutoWorld.Hero.Location.Z - 18096.0) < 5.0, "R" + room + " hero teleported to exact RiftCircuit8 Room " + room + " entry X=" + expectedEntryX[room]);
            Check(AutoWorld.NavSys.BoundsUpdatedCalls >= room && AutoWorld.NavSys.InvokerCalls >= room * 2, "R" + room + " refreshed ANavMeshBoundsVolume & registered NavigationInvokers");

            // 2. Verify multi-wave count (Normal Left=2 waves, Normal Right Risk=3 waves, Boss=1 wave)
            int expectedWaves = (room == 4 || room == 8) ? 1 : (room == 3 ? 3 : 2);
            Check(Field<int>(a, "wavesInRoom") == expectedWaves, "R" + room + " configured for " + expectedWaves + " Roguelike waves");

            // [SandboxOrb] 进房帧：英雄落点 + 独立装备库快照
            AutoTrace.CaptureArmory(arm, AutoWorld.Hero);
            AutoTrace.AddFrame(t, room, 0, expectedWaves, null, null, "", null, false);

            for (int w = 1; w <= expectedWaves; w++)
            {
                if (w > 1)
                {
                    Check(AutoWorld.PendingSpawns.Count > 0, "R" + room + " W" + w + " spawned next wave");
                }
                // Check distinct non-overlapping spawn points & >=260cm from player
                var spawnPts = AutoWorld.PendingSpawns.Select(p => p.Location).ToList();
                var distinctPts = spawnPts.Select(p => ((int)p.X) + "," + ((int)p.Y)).Distinct().Count();
                Check(distinctPts == spawnPts.Count, "R" + room + " W" + w + " all " + spawnPts.Count + " mobs use distinct non-overlapping 12-preset anchors");
                if (room == 8)
                {
                    var evReq = AutoWorld.PendingSpawns[0]; AutoWorld.PendingSpawns.Clear();
                    evReq.Ticket.OnFailedSpawn.Invoke(new TSoftClassPtr<AActor>(), null);
                }

                int fxBefore = UNiagaraFunctionLibrary.SpawnedSystems.Count;
                int sfxBefore = UMSAudioStatics.PostedEvents.Count;
                var waveTags = AutoWorld.PendingSpawns.Select(p => AutoTrace.ShortTag(p.Tag)).ToList();
                var foes = AutoWorld.FireAllPendingSpawns(8f);
                Check(UNiagaraFunctionLibrary.SpawnedSystems.Count >= fxBefore + foes.Count && UNiagaraFunctionLibrary.SpawnedSystems.Last().Contains("NS_GenericMobSpawn"), "R" + room + " W" + w + " played native NS_GenericMobSpawn VFX for every mob");
                Check(UMSAudioStatics.PostedEvents.Count >= sfxBefore + foes.Count && UMSAudioStatics.PostedEvents.Last().Contains((room == 4 || room == 8) ? "sfx_mob_spawn_large_Play" : "sfx_mob_spawn_medium_Play"), "R" + room + " W" + w + " played native Wwise mob spawn SFX");
                Check(UGameplayCueFunctionLibrary.ExecutedCues.Contains("GameplayCue.SW.HandleOnSpawnEffects"), "R" + room + " W" + w + " triggered native GameplayCue.SW.HandleOnSpawnEffects");
                AutoTrace.AddFrame(t, room, w, expectedWaves, foes, waveTags, "NS_GenericMobSpawn,HandleOnSpawnEffects", null, false);

                // Tick 0.75s -> verify AI Chase Driver actively issued MoveToActor orders (Zombies & Skeletons actually walk!)
                int moveBefore = AutoWorld.TotalAiMoveToCalls;
                t += 0.25; a.TickAt(t);
                t += 0.25; a.TickAt(t);
                t += 0.25; a.TickAt(t);
                Check(AutoWorld.TotalAiMoveToCalls > moveBefore, "R" + room + " W" + w + " AI chase driver actively issued MoveToActor (mobs walk & chase!)");
                AutoTrace.AddFrame(t, room, w, expectedWaves, foes, waveTags, "MoveToActor", null, AutoWorld.TotalAiMoveToCalls > moveBefore);

                // On R1 W1, simulate a leftover sticky skeleton arrow owned by foe -> verify +1s Audit does NOT halt Rift run!
                if (room == 1 && w == expectedWaves)
                {
                    var stickyArrow = new AActor { Name = "BP_SkeletonArrow", Owner = foes[0], Sticky = true };
                    AutoWorld.WorldActors.Add(stickyArrow);
                }

                // Kill all foes in this wave
                foreach (var f in foes) f.AbilitySystemComponent.hp = 0f;
                t += 0.25; a.TickAt(t);
                AutoTrace.AddFrame(t, room, w, expectedWaves, foes, waveTags, "WaveCleared", "R" + room + " W" + w + " cleared · " + foes.Count + " foes down (hp=0)", false);
            }

            // Advance through Audit (+1s) and Quarantine (2s)
            for (int q = 0; q < 20; q++) { t += 0.25; a.TickAt(t); }

            if (room < 8)
            {
                Check(Field<int>(a, "state") == 9, "R" + room + " clear opens RewardWait (survived sticky arrow audit!)");
                var rewardMenu = AutoWorld.OpenedMenus.OfType<RiftRewardMenu>().FirstOrDefault();
                Check(rewardMenu != null && rewardMenu.Buttons.Any(b => b.Label.StartsWith("选卡 1")), "R" + room + " RiftRewardMenu displays 3 card choices before pick");

                // Click Card 1 -> menu reopens WITHOUT ANY 选卡 buttons (STRICT 1-PICK LOCK!)
                int bonusBefore = Field<int>(a, "powerBonusPct");
                rewardMenu.Buttons.First(b => b.Label.StartsWith("选卡 1")).OnClicked.Click();
                var lockedMenu = AutoWorld.OpenedMenus.OfType<RiftRewardMenu>().FirstOrDefault();
                Check(lockedMenu != null && !lockedMenu.Buttons.Any(b => b.Label.StartsWith("选卡 ")), "R" + room + " after picking Card 1, ALL 3 card buttons immediately vanish (hard locked!)");
                int bonusAfterFirst = Field<int>(a, "powerBonusPct");
                a.OnButtonPressed("PickCard2");
                Check(Field<int>(a, "powerBonusPct") == bonusAfterFirst && bonusAfterFirst > bonusBefore, "R" + room + " duplicate PickCard2 strictly rejected (zero infinite attack stacking!)");

                // On R2, test independent mid-run Pet Talisman swap (Wolf Talisman for 2 shards)
                if (room == 2)
                {
                    lockedMenu.Buttons.First(b => b.Label.Contains("战狼护符")).OnClicked.Click();
                    lockedMenu = AutoWorld.OpenedMenus.OfType<RiftRewardMenu>().FirstOrDefault();
                    Check(AutoWorld.Hero.InventoryManagerComponent.GetEquippedItems().Any(x => x.ItemData.TypeTag.Value == "SW.Item.Talisman.Wolf"), "R2 mid-run Pet Talisman swap equipped Wolf Talisman in independent Armory");
                    AutoTrace.CaptureArmory(arm, AutoWorld.Hero);
                    lockedMenu.Buttons.First(b => b.Label.StartsWith("踏入右门")).OnClicked.Click(); // triggers 3-wave risk room in R3!
                }
                else
                {
                    lockedMenu.Buttons.First(b => b.Label.StartsWith("踏入左门")).OnClicked.Click();
                }
                Check(Field<int>(a, "state") == 1, "R" + room + " door button arms R" + (room + 1));
            }
            else
            {
                for (int r = 0; r < 12; r++) { t += 0.25; a.TickAt(t); }
                Check(Field<int>(a, "state") == 6 && Field<string>(a, "endReason") == "rift-run-complete", "R8 Final Boss completes full 8-room RiftCircuit8 run");
                Check(AutoWorld.Hero.InventoryManagerComponent.Items.Count == 3 && AutoWorld.Hero.InventoryManagerComponent.Items.All(x => x.ItemData.SessionUID.UID <= 103), "Full 8-room run exit restores exact 3 Overworld items & deletes all Rift items incl. Pet Talismans");
                Check(Math.Abs(AutoWorld.Hero.AbilitySystemComponent.emeralds - 500f) < 0.01f, "Full 8-room run exit keeps Overworld Emeralds exact at 500");
                AutoTrace.FinalizeArmory(AutoWorld.Hero);
                AutoTrace.AddFrame(t, 8, 1, 1, null, null, "RiftRunComplete", null, false);
            }
        }

        foreach (var fn in AutoWorld.AllExports) Console.WriteLine("MARKER " + fn);
        return "AUTO_042_OK";
    }
}
'@

$tmpDir = Join-Path $env:TEMP ('rgp042-auto-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path (Join-Path $tmpDir 'Logs') -Force | Out-Null
$env:RGP042_TEST_SAVED = $tmpDir + '\'
$traceSrc = Get-Content -LiteralPath "$PSScriptRoot/../tools/SandboxOrb/SandboxTrace.cs" -Raw -Encoding UTF8
$code = $stubs + "`n" + $src + "`n" + $traceSrc + "`n" + $tail
Add-Type -TypeDefinition $code -Language CSharp -IgnoreWarnings

# [SandboxOrb] 0-Token 回放数据：所有 PASS/FAIL 与 8 房关键帧在 finally 中原子写入 evidence\sandbox-trace-latest.json
[AutoTrace]::Version = '0.4.2'
[AutoTrace]::Source = 'Auto042.ps1'
$tracePath = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\evidence\sandbox-trace-latest.json'))
$runStatus = 'FAIL'
$runExit = 0
$runSw = [System.Diagnostics.Stopwatch]::StartNew()
try {
    $res = [AutoCheck]::Run()
    Write-Output $res
    if ($res -eq 'AUTO_042_OK') { $runStatus = 'PASS' }
} catch {
    $runExit = 1
    Write-Output ("AUTO_042_FAIL " + $_.Exception.Message)
} finally {
    $runSw.Stop()
    try {
        . "$PSScriptRoot/../tools/SandboxOrb/SandboxTrace.ps1"
        [void](Complete-SandboxTrace -TracePath $tracePath -Status $runStatus -DurationMs $runSw.ElapsedMilliseconds -OrbDir (Join-Path $PSScriptRoot '..\tools\SandboxOrb'))
    } catch {
        Write-Output ("TRACE_WRITE_FAIL " + $_.Exception.Message)
    }
    Remove-Item -LiteralPath $tmpDir -Recurse -Force -ErrorAction SilentlyContinue
}
if ($runExit -ne 0) { exit $runExit }
