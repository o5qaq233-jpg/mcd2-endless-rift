$ErrorActionPreference = 'Stop'
$srcArena = Get-Content -LiteralPath "$PSScriptRoot/../probes/RiftBossProbe-0.4.6/RiftArenaBuilder.cs" -Raw -Encoding UTF8
$srcArmory = Get-Content -LiteralPath "$PSScriptRoot/../probes/RiftBossProbe-0.4.6/RiftArmory.cs" -Raw -Encoding UTF8
$srcMod = Get-Content -LiteralPath "$PSScriptRoot/../probes/RiftBossProbe-0.4.6/ModActor.cs" -Raw -Encoding UTF8
$srcMenus = Get-Content -LiteralPath "$PSScriptRoot/../probes/RiftBossProbe-0.4.6/RiftMenus.cs" -Raw -Encoding UTF8
$src = $srcArena + "`n" + $srcArmory + "`n" + $srcMod + "`n" + $srcMenus
$src += "`n" + (Get-Content -LiteralPath "$PSScriptRoot/../probes/RiftBossProbe-0.4.6/RiftWaveDirector.cs" -Raw -Encoding UTF8)
$src += "`n" + (Get-Content -LiteralPath "$PSScriptRoot/../probes/RiftBossProbe-0.4.6/RiftBaseline.cs" -Raw -Encoding UTF8)
$src += "`n" + (Get-Content -LiteralPath "$PSScriptRoot/../probes/RiftBossProbe-0.4.6/RiftSharedRoom.cs" -Raw -Encoding UTF8)
$src += "`n" + (Get-Content -LiteralPath "$PSScriptRoot/../probes/RiftBossProbe-0.4.6/RiftCardPool.cs" -Raw -Encoding UTF8)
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
public class UActorComponent : UObject { public bool bCanEverAffectNavigation; }
public class USceneComponent : UActorComponent {}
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
public enum EComponentMobility { Static = 0, Stationary = 1, Movable = 2 }
public enum ECollisionEnabled { NoCollision = 0, QueryOnly = 1, PhysicsOnly = 2, QueryAndPhysics = 3 }
public enum ECollisionChannel { ECC_WorldStatic = 0, ECC_WorldDynamic = 1, ECC_Pawn = 2, ECC_GameTraceChannel9 = 22 }
public enum ECollisionResponse { ECR_Ignore = 0, ECR_Overlap = 1, ECR_Block = 2 }
public enum ECanBeCharacterBase { ECB_No = 0, ECB_Yes = 1, ECB_Owner = 2 }
public enum EWalkableSlopeBehavior { WalkableSlope_Default = 0, WalkableSlope_Unwalkable = 3 }
public struct FWalkableSlopeOverride { public EWalkableSlopeBehavior WalkableSlopeBehavior; public float WalkableSlopeAngle; }
public class UStaticMesh : UObject { public string AssetPath = ""; }
public class UMaterialInterface : UObject { public string AssetPath = ""; }
public class UMaterialInstanceDynamic : UMaterialInterface
{
    public Dictionary<string, FLinearColor> VectorParams = new Dictionary<string, FLinearColor>();
    public void SetVectorParameterValue(string name, FLinearColor val) { VectorParams[name] = val; }
}
public class UStaticMeshComponent : USceneComponent
{
    public EComponentMobility Mobility = EComponentMobility.Static;
    public UStaticMesh Mesh;
    public UMaterialInterface Mat0;
    public ECollisionEnabled CollisionEnabled = ECollisionEnabled.NoCollision;
    public string CollisionProfile = "";
    public ECollisionChannel CollisionObjectType = ECollisionChannel.ECC_WorldDynamic;
    public ECollisionResponse DefaultResponse = ECollisionResponse.ECR_Ignore;
    public Dictionary<ECollisionChannel, ECollisionResponse> ChannelResponses = new Dictionary<ECollisionChannel, ECollisionResponse>();
    public bool bGenerateOverlapEvents = false;
    public ECanBeCharacterBase CanCharacterStepUpOn = ECanBeCharacterBase.ECB_Yes;
    public FWalkableSlopeOverride WalkableSlope;
    public bool CastShadow = true;
    public bool AffectIndirect = true;
    public bool AffectDistanceField = true;
    public float CullDistance = 10000f;

    public void SetMobility(EComponentMobility m) { Mobility = m; }
    public bool SetStaticMesh(UStaticMesh m) { Mesh = m; return m != null; }
    public void SetMaterial(int idx, UMaterialInterface m) { if (idx == 0) Mat0 = m; }
    public UMaterialInstanceDynamic CreateDynamicMaterialInstance(int idx, UMaterialInterface src, string optName)
    {
        if (string.IsNullOrEmpty(optName)) throw new ArgumentException("empty FName");
        var mid = new UMaterialInstanceDynamic { AssetPath = src != null ? src.AssetPath : optName };
        if (idx == 0) Mat0 = mid;
        return mid;
    }
    public void SetCollisionEnabled(ECollisionEnabled c) { CollisionEnabled = c; }
    public void SetCollisionProfileName(string name, bool upd) { CollisionProfile = name; }
    public void SetCollisionObjectType(ECollisionChannel ch) { CollisionObjectType = ch; }
    public void SetCollisionResponseToAllChannels(ECollisionResponse r) { DefaultResponse = r; }
    public void SetCollisionResponseToChannel(ECollisionChannel ch, ECollisionResponse r) { ChannelResponses[ch] = r; }
    public void SetGenerateOverlapEvents(bool b) { bGenerateOverlapEvents = b; }
    public void SetWalkableSlopeOverride(FWalkableSlopeOverride ov) { WalkableSlope = ov; }
    public void SetCastShadow(bool b) { CastShadow = b; }
    public void SetAffectDynamicIndirectLighting(bool b) { AffectIndirect = b; }
    public void SetAffectDistanceFieldLighting(bool b) { AffectDistanceField = b; }
    public void SetCullDistance(float d) { CullDistance = d; }
}
public class AStaticMeshActor : AActor
{
    public UStaticMeshComponent StaticMeshComponent = new UStaticMeshComponent();
    public EComponentMobility Mobility = EComponentMobility.Static;
    public FVector Scale3D = new FVector { X = 1, Y = 1, Z = 1 };
    public void SetMobility(EComponentMobility m) { Mobility = m; }
    public void SetActorScale3D(FVector s) { Scale3D = s; }
}
public static class UDungeonsNavMeshUtil
{
    public static int NavMeshUpdateCalls;
    public static void UpdateSceneComponentNavMesh(USceneComponent c) { if (c != null) NavMeshUpdateCalls++; }
}
public class UNavArea : UObject {}
public class UNavArea_Null : UNavArea {}
public class UNavModifierComponent : UActorComponent
{
    public Type AreaClass;
    public FVector FailsafeExtent = new FVector();
    public void SetAreaClass(Type cls) { AreaClass = cls; }
}
public class UDungeonsNavModifierComponent : UNavModifierComponent
{
    public int RecalcCalls;
    public void RecalculateBounds() { RecalcCalls++; }
}
public enum ERuntimeGenerationType { Static = 0, DynamicModifiersOnly = 1, Dynamic = 2 }
public enum ENavDataGatheringModeConfig { Invalid = 0, Instant = 1, Lazy = 2 }
public class ANavigationData : AActor
{
    public ERuntimeGenerationType RuntimeGeneration = ERuntimeGenerationType.Static;
    public bool bRebuildAtRuntime = false;
}
public class ARecastNavMesh : ANavigationData {}
public class ABlendableLightingVolume : AActor
{
    public float Priority;
    public float BlendRadius;
    public float BlendWeight;
    public bool bEnabled;
    public bool bUnbound;
    public FGameplayTag AreaPreset = new FGameplayTag();
}
public struct FPostProcessSettings
{
    public bool bOverride_VignetteIntensity;
    public float VignetteIntensity;
}
public class APostProcessVolume : AActor
{
    public FPostProcessSettings Settings;
    public float Priority;
    public float BlendWeight;
    public bool bEnabled;
    public bool bUnbound;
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
public class UAISenseConfig : UObject {}
public class UAISenseConfig_Sight : UAISenseConfig
{
    public float SightRadius = 800f;
    public float LoseSightRadius = 1000f;
    public float PeripheralVisionAngleDegrees = 60f;
    public float AutoSuccessRangeFromLastSeenLocation = 0f;
}
public class UAIPerceptionComponent : UActorComponent
{
    public List<UAISenseConfig> SensesConfig = new List<UAISenseConfig> { new UAISenseConfig_Sight() };
    public int ListenerUpdates;
    public void RequestStimuliListenerUpdate() { ListenerUpdates++; }
}
public class USWAIPerceptionComponent : UAIPerceptionComponent
{
    public List<AActor> AdditionalHostiles = new List<AActor>();
}
public class UAIStateComponent : UActorComponent
{
    public AActor PreferredTarget;
    public AActor GetPreferredHostileTarget() { return PreferredTarget; }
}
public static class UAISense_Hearing
{
    public static int NoiseEventsReported;
    public static void ReportNoiseEvent(UObject ctx, FVector loc, float loudness, AActor instigator, float maxRange, string tag)
    {
        NoiseEventsReported++;
    }
}
public class AAIController : AActor
{
    public EPathFollowingStatus MoveStatus = EPathFollowingStatus.Idle;
    public int MoveToActorCalls;
    public int MoveToLocationCalls;
    public FVector LastMoveLocation;
    public EPathFollowingStatus GetMoveStatus() { return MoveStatus; }
    public EPathFollowingRequestResult MoveToActor(AActor goal, float acceptRadius, bool stopOnOverlap, bool usePathfinding, bool canStrafe, object filterClass, bool allowPartial)
    {
        MoveToActorCalls++; MoveStatus = EPathFollowingStatus.Moving; AutoWorld.TotalAiMoveToActorCalls++; return EPathFollowingRequestResult.RequestSuccessful;
    }
    public EPathFollowingRequestResult MoveToLocation(FVector dest, float acceptRadius, bool stopOnOverlap, bool usePathfinding, bool projDest, bool canStrafe, object filterClass, bool allowPartial)
    {
        MoveToLocationCalls++; LastMoveLocation = dest; MoveStatus = EPathFollowingStatus.Moving; AutoWorld.TotalAiMoveToLocationCalls++; return EPathFollowingRequestResult.RequestSuccessful;
    }
}
public class ASWAIController : AAIController
{
    public USWAIPerceptionComponent SWPerceptionComponent = new USWAIPerceptionComponent();
}
public static class UAIBlueprintHelperLibrary
{
    public static AAIController GetAIController(AActor actor) { var ch = actor as ABaseCharacter; return ch != null ? ch.AiCtrl : null; }
}
public class ANavMeshBoundsVolume : AActor {}
public class UNavigationSystemV1 : UObject
{
    public ANavigationData MainNavData = new ARecastNavMesh();
    public List<ANavigationData> NavDataSet = new List<ANavigationData>();
    public bool bInitialBuildingLocked = true;
    public ENavDataGatheringModeConfig DataGatheringMode = ENavDataGatheringModeConfig.Lazy;
    public int BoundsUpdatedCalls;
    public int InvokerCalls;
    public void SetGeometryGatheringMode(ENavDataGatheringModeConfig m) { DataGatheringMode = m; }
    public void OnNavigationBoundsUpdated(ANavMeshBoundsVolume vol) { BoundsUpdatedCalls++; }
    public void RegisterNavigationInvoker(AActor invoker, float genRadius, float remRadius) { InvokerCalls++; }
    public static UNavigationSystemV1 GetNavigationSystem(UObject ctx) { return AutoWorld.NavSys; }
    public static bool K2_ProjectPointToNavigation(UObject ctx, FVector pt, out FVector proj, object navData, object filter, FVector extent)
    {
        proj = new FVector { X = pt.X, Y = pt.Y, Z = pt.Z };
        // Reflect real Overworld origin ANavMeshBoundsVolume Z range [-2900..+11100]!
        if (!AutoWorld.MockNavMeshReady) return false;
        return pt.Z >= -2900.0 && pt.Z <= 11100.0;
    }
}

public struct FSWSessionUID { public ulong UID; }
public enum ESalvageOptions { Enabled = 0, Invalid = 1, Unsalvageable = 2, Locked = 3, Salvaged = 4 }
public struct FItemData { public FGameplayTag TypeTag; public FSWSessionUID SessionUID; public float Power; }
public struct FInventoryEntry { public FItemData ItemData; public int StackCount; public FGameplayTag EquippedSlot; }
public class UInventoryManagerComponent : UObject
{
    public List<FInventoryEntry> Items = new List<FInventoryEntry>();
    public int UpgradePowerCalls;
    public int SetStackZeroCalls;
    public bool DenyRemove;
    public static UInventoryManagerComponent GetComponent(AActor actor) { var pc = actor as APlayerCharacter; return pc != null ? pc.InventoryManagerComponent : null; }
    public List<FInventoryEntry> GetAllItems() { return new List<FInventoryEntry>(Items); }
    public List<FInventoryEntry> GetEquippedItems() { return Items.Where(e => !string.IsNullOrEmpty(e.EquippedSlot.Value)).ToList(); }
    public List<FInventoryEntry> GetEquippedItemsOnSlot(FGameplayTag slot) { return Items.Where(e => e.EquippedSlot.Value == slot.Value).ToList(); }
    public bool UnequipItemFromSlot(FGameplayTag slot)
    {
        bool changed = false;
        for (int i = 0; i < Items.Count; i++) { if (Items[i].EquippedSlot.Value == slot.Value) { var e = Items[i]; e.EquippedSlot = GameUI.Tag(""); Items[i] = e; changed = true; } }
        return changed;
    }
    public bool EquipItem(FGameplayTag slot, FSWSessionUID uid)
    {
        UnequipItemFromSlot(slot);
        for (int i = 0; i < Items.Count; i++) { if (Items[i].ItemData.SessionUID.UID == uid.UID) { var e = Items[i]; e.EquippedSlot = slot; Items[i] = e; return true; } }
        return false;
    }
    public bool UpgradeItemPower(FGameplayTag slot, FSWSessionUID uid, float newPower)
    {
        for (int i = 0; i < Items.Count; i++) { if (Items[i].ItemData.SessionUID.UID == uid.UID) { var e = Items[i]; e.ItemData.Power = newPower; Items[i] = e; UpgradePowerCalls++; return true; } }
        return false;
    }
    public void SetItemStackCount(FSWSessionUID uid, int stackAmount)
    {
        if (!DenyRemove && stackAmount <= 0) { SetStackZeroCalls++; Items.RemoveAll(e => e.ItemData.SessionUID.UID == uid.UID); }
    }
}
public static class UInventoryHelperLibrary
{
    public static int SalvageCalls;
    public static bool CanSalvageItem(UObject ctx, FItemData itemData, out ESalvageOptions opt)
    {
        if (itemData.TypeTag.Value.Contains("Talisman")) { opt = ESalvageOptions.Unsalvageable; return false; }
        opt = ESalvageOptions.Enabled; return true;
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
        // Deliberately reproduce 0.4.3 live behavior: SpawnAndEquipItem leaves Talisman items unequipped in inventory
        // so RiftArmory.EnsureTalismansEquipped() MUST explicitly equip them into Talisman.Slot1..3!
        if (itemTag.Contains("Talisman")) return "";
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
    public static int InterruptAt;
    public static void SpawnAndEquipItem(AActor character, FGameplayTag itemTag, List<FGameplayTag> additionalTags)
    {
        SpawnAndEquipCalls++;
        if (InterruptAt > 0 && --InterruptAt == 0) throw new System.OperationCanceledException();
        var inv = UInventoryManagerComponent.GetComponent(character);
        if (inv == null) return;
        ulong uid = ++NextSpawnedUid;
        string slot = InferSlot(inv, itemTag.Value);
        if (!string.IsNullOrEmpty(slot)) inv.UnequipItemFromSlot(GameUI.Tag(slot));
        inv.Items.Add(new FInventoryEntry
        {
            ItemData = new FItemData { TypeTag = itemTag, SessionUID = new FSWSessionUID { UID = uid }, Power = 10f },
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
    public void SetBoxExtent(FVector ext, bool updateOverlaps) { BoxExtent = ext; }
}
public class AKillBlockVolume : AActor { public UKillVolumeComponent KillVolume = new UKillVolumeComponent(); }
public class AWorldSettings : AActor { public float KillZ = -6400f; public bool bEnableWorldBoundsChecks = true; }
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
    public List<UActorComponent> AddedComponents = new List<UActorComponent>();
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
    public bool K2_TeleportTo(FVector dest, FRotator rot) { TeleportToCalls++; if (AutoWorld.TeleportDenied) return false; Location = new FVector { X = dest.X, Y = dest.Y, Z = dest.Z }; Rotation = new FRotator { Pitch = rot.Pitch, Yaw = rot.Yaw, Roll = rot.Roll }; return true; }
    public bool K2_SetActorLocationAndRotation(FVector dest, FRotator rot, bool sweep, out FHitResult hit, bool tp) { hit = new FHitResult(); if (AutoWorld.TeleportDenied) return false; Location = new FVector { X = dest.X, Y = dest.Y, Z = dest.Z }; Rotation = new FRotator { Pitch = rot.Pitch, Yaw = rot.Yaw, Roll = rot.Roll }; return true; }
    public UActorComponent AddComponentByClass(Type cls, bool manualAttach, FTransform tf, bool deferred)
    {
        var comp = Activator.CreateInstance(cls) as UActorComponent;
        if (comp != null) AddedComponents.Add(comp);
        return comp;
    }
    public object GetComponentByClass(Type cls)
    {
        if (cls == typeof(UAIStateComponent))
        {
            var ch = this as ABaseCharacter;
            return ch != null ? ch.AiStateComp : null;
        }
        return ReferenceEquals(this, AutoWorld.Hero) ? (AutoWorld.HeroEic ? new UEnhancedInputComponent() : null) : (AutoWorld.PcEic ? new UEnhancedInputComponent() : null);
    }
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
    public bool lookup = true, ok = true, lookupMelee = true, okMelee = true, Alive = true;
    public float mul=1f, rangedMul=1f, hp=100f, hpMax=100f, emeralds=500f, Legacy=0f;
    public Dictionary<string, float> AiBehaviorAttrs = new Dictionary<string, float>();
    public bool ActivateOk = true; public int ActivateCalls;
    public List<string> SimpleEvents = new List<string>();
    public FGameplayAbilitySpecContainerStub ActivatableAbilities = new FGameplayAbilitySpecContainerStub();
    public bool TryActivateAbility(FGameplayAbilitySpecHandle h, bool remote) { ActivateCalls++; if(ActivateOk && AutoWorld.Hero!=null && AutoWorld.Hero.AnimInst!=null) AutoWorld.Hero.AnimInst.Playing=true; return ActivateOk; }
    public float GetGameplayAttributeValue(FGameplayAttribute attr, out bool found)
    {
        found = attr.name=="MeleeDamageMultiplier"?okMelee:ok;
        if (attr.name == "MeleeDamageMultiplier") return mul;
        if (attr.name == "RangedDamageMultiplier") return rangedMul;
        if (attr.name == "XP" || attr.name == "Level") return 1f;
        if (attr.name == "HealthMax") return hpMax;
        if (attr.name == "Emeralds") return emeralds;
        float av; if (AiBehaviorAttrs.TryGetValue(attr.name, out av)) return av;
        return hp;
    }
    public float GetGameplayAttributeCurrentValue(Type cls, string name) { return Legacy; }
    public void SendSimpleGameplayEvent(FGameplayTag tag) { SimpleEvents.Add(tag.Value); }
    public static USWAbilitySystemComponent GetASC(AActor actor) { var ch = actor as ABaseCharacter; return ch != null ? ch.AbilitySystemComponent : null; }
}
public class ABaseCharacter : AActor
{
    public USWAbilitySystemComponent AbilitySystemComponent = new USWAbilitySystemComponent();
    public ASWAIController AiCtrl = new ASWAIController();
    public UAIStateComponent AiStateComp = new UAIStateComponent();
    public bool Targetable = true, Hostile = true;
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
public class UWorldSubsystem {}
public class PendingSpawnReq { public RiftBossTicket Ticket; public string Tag; public FVector Location; }
public class UActorSpawnSubsystem : UWorldSubsystem
{
    public void RequestSpawnActorBP(FGameplayTag tag, FTransform at, EActorSpawnPriority priority, UObject owner, object instigator,
        ESpawnActorCollisionHandlingMethod collision, RiftBossTicket ticket, object extra)
    {
        AutoWorld.Requests++; AutoWorld.LastTicket = ticket; AutoWorld.LastTicketFired = false; AutoWorld.LastSpawnTag = tag.Value;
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

public enum EUINavigation {Left,Right,Up,Down}
public class UWidget : UObject {
 public Dictionary<EUINavigation,UWidget> Nav = new Dictionary<EUINavigation,UWidget>();
 public static UWidget Focus;
 public bool IsFocusable;
 public void SetNavigationRuleExplicit(EUINavigation dir,UWidget target){Nav[dir]=target;}
 public bool HasUserFocus(APlayerController pc){return Focus==this;}
 public void SetUserFocus(APlayerController pc){if(IsFocusable) Focus=this;}
}
public class UWidgetTree : UObject { public object RootWidget; }
public class UTextBlock : UWidget
{
    public string Text = ""; public FSlateFontInfo Font;
    public void SetFont(FSlateFontInfo font) { Font = font; }
    public void SetColorAndOpacity(FSlateColor color) {}
    public void SetText(string text) { Text = text; }
}
public class USizeBox : UWidget
{
    public float WidthOverride, HeightOverride; public UWidget Child;
    public void SetWidthOverride(float w) { WidthOverride = w; }
    public void SetHeightOverride(float h) { HeightOverride = h; }
    public void AddChild(UWidget c) { Child = c; }
}
public class UBorder : UWidget
{
    public object Child; public float PaddingAll;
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
    public string Label = ""; public int FontSize;
    public ButtonClickEvent OnClicked = new ButtonClickEvent();
    public ButtonClickEvent OnHovered = new ButtonClickEvent();
    public void SetBackgroundColor(FLinearColor c) {}
    public void AddChild(UTextBlock t) { if (t != null) { Label = t.Text; FontSize = t.Font.Size; } }
}
public class UCommonActivatableWidget : UWidget { public bool Closed; public UWidgetTree WidgetTree = new UWidgetTree(); }
public abstract class ModMenu : UCommonActivatableWidget
{
    public List<UButton> Buttons = new List<UButton>();
    public float BuiltWidth;
    public int HorizontalRowCardCount;
    public void InitMenu()
    {
        WidgetTree.RootWidget = Build(WidgetTree);
        var ov = WidgetTree.RootWidget as UOverlay;
        if (ov != null)
        {
            BuiltWidth = ov.CenterWidth;
            var panel = ov.Children.FirstOrDefault() as UBorder;
            var rootCol = panel != null ? panel.Child as UVerticalBox : null;
            if (rootCol != null)
            {
                var firstRow = rootCol.Children.OfType<UHorizontalBox>().FirstOrDefault();
                if (firstRow != null) HorizontalRowCardCount = firstRow.Children.Count;
            }
        }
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
    public static string OwnerKey = "test-A";
    public static bool MissingGround, TeleportDenied;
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
    public static bool MockNavMeshReady = true;
    public static int TotalAiMoveToActorCalls;
    public static int TotalAiMoveToLocationCalls;
    public static UActorSpawnSubsystem Spawn;
    public static UWorldStateSubsystem WorldState;
    public static RiftBossTicket LastTicket;
    public static bool LastTicketFired;
    public static string LastSpawnTag = "";
    public static List<PendingSpawnReq> PendingSpawns = new List<PendingSpawnReq>();
    public static List<ModMenu> OpenedMenus = new List<ModMenu>();
    public static List<AStaticMeshActor> SpawnedBlocks = new List<AStaticMeshActor>();
    public static List<AKillBlockVolume> SpawnedKillVolumes = new List<AKillBlockVolume>();
    public static List<ABlendableLightingVolume> SpawnedLightVolumes = new List<ABlendableLightingVolume>();
    public static List<APostProcessVolume> SpawnedPostProcessVolumes = new List<APostProcessVolume>();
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
        NavSys = new UNavigationSystemV1(); NavSys.NavDataSet.Add(NavSys.MainNavData);
        NavVolStub = new ANavMeshBoundsVolume { Name = "NavMeshBoundsVolume_Origin" };
        MockNavMeshReady = true; TotalAiMoveToActorCalls = 0; TotalAiMoveToLocationCalls = 0;
        UDungeonsNavMeshUtil.NavMeshUpdateCalls = 0; UAISense_Hearing.NoiseEventsReported = 0;
        Spawn = new UActorSpawnSubsystem(); WorldState = new UWorldStateSubsystem();
        LastTicket = null; LastTicketFired = false; LastSpawnTag = ""; Requests = 0; Cleanups = 0; Setups = 0;
        PendingSpawns.Clear(); OpenedMenus.Clear(); SpawnedBlocks.Clear(); SpawnedKillVolumes.Clear();
        SpawnedLightVolumes.Clear(); SpawnedPostProcessVolumes.Clear();
        UGameplayCueFunctionLibrary.AddedCues.Clear(); UGameplayCueFunctionLibrary.ExecutedCues.Clear(); UGameplayCueFunctionLibrary.RemovedCues.Clear();
        UNiagaraFunctionLibrary.SpawnedSystems.Clear(); UMSAudioStatics.PostedEvents.Clear();
        Toasts.Clear(); Exports.Clear(); WorldActors.Clear(); if (clearModSave) ModSave.Store.Clear(); DeathAction = new UAsyncAction_ListenForGameplayMessage();
        PlayerControllerStub = new APlayerController(); PlayerInput = new UEnhancedPlayerInput(); PlayerInput.AppliedInputContexts[new UInputMappingContext()] = 0; PlayerInput.ActionInstanceData[new UInputAction{Name="IA_KBM_PrimaryAction"}] = new FInputActionInstance(); MappedKeys = new List<FKey>{ new FKey() }; BoundTrue = false; BoundPcTrue = false; LastBoundActor = null; HeroEic = false; PcEic = true; PlayerControllerStub.InputComponent = new object(); PlayerInput.EnhancedActionMappings["IA_KBM_PrimaryAction"] = 1;
    }

    public static float VanillaHpForTag(string tag)
    {
        if (tag == "SW.Mob.Skeleton" || tag == "SW.Mob.SkeletonStray") return 7f;
        if (tag == "SW.Mob.Zombie" || tag == "SW.Mob.Husk") return 8f;
        if (tag == "SW.Mob.Spider" || tag == "SW.Mob.CaveSpider" || tag == "SW.Mob.Slime") return 15f;
        if (tag == "SW.Mob.Creeper") return 17f;
        if (tag == "SW.Mob.Pillager") return 20f;
        if (tag == "SW.Mob.Vindicator") return 25f;
        if (tag == "SW.Mob.Witch") return 460f;
        if (tag == "SW.Mob.Witch.Type3" || tag == "SW.Mob.SupremeEvoker") return 1000f;
        return 12f;
    }

    public static ABaseCharacter NewBoss(float hp = 1000f, string name = "MockBoss")
    {
        var b = new ABaseCharacter { Name = name }; b.AbilitySystemComponent.hpMax = hp; b.AbilitySystemComponent.hp = hp; return b;
    }

    public static List<ABaseCharacter> FireAllPendingSpawns()
    {
        var list = new List<ABaseCharacter>();
        var batch = PendingSpawns.ToList(); PendingSpawns.Clear();
        foreach (var req in batch)
        {
            float startMax = VanillaHpForTag(req.Tag);
            var foe = NewBoss(startMax, "Foe_" + req.Tag.Replace(".", "_"));
            foe.AiStateComp.PreferredTarget = Hero;
            foe.Location = new FVector { X = req.Location.X, Y = req.Location.Y, Z = req.Location.Z };
            if (WorldSettingsStub.bEnableWorldBoundsChecks && foe.Location.Z < WorldSettingsStub.KillZ) foe.AbilitySystemComponent.hp = 0f;
            WorldActors.Add(foe); req.Ticket.OnPostConstruct.Invoke(foe); req.Ticket.OnPostSpawn.Invoke(foe); list.Add(foe);
        }
        return list;
    }
}
public static class World
{
    public static ABaseCharacter Player(object context) { return AutoWorld.Hero; }
    public static APlayerController PlayerController(object context) { return AutoWorld.HasController ? AutoWorld.PlayerControllerStub : null; }
    public static string LevelName(object context) { return AutoWorld.Level; }
    public static double RealTime(object context) { return AutoWorld.Now; }
    public static List<AActor> FindAll(object context, Type cls)
    {
        if (cls == typeof(AQuestRunner)) return new List<AActor>{new AQuestRunner()};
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
            var sm = a as AStaticMeshActor; if (sm != null) AutoWorld.SpawnedBlocks.Add(sm);
            var kv = a as AKillBlockVolume; if (kv != null) AutoWorld.SpawnedKillVolumes.Add(kv);
            var lv = a as ABlendableLightingVolume; if (lv != null) AutoWorld.SpawnedLightVolumes.Add(lv);
            var pv = a as APostProcessVolume; if (pv != null) AutoWorld.SpawnedPostProcessVolumes.Add(pv);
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
        var ns = inst as UNiagaraSystem; if (ns != null) ns.AssetPath = path;
        var ak = inst as UAkAudioEvent; if (ak != null) ak.AssetPath = path;
        var sm = inst as UStaticMesh; if (sm != null) sm.AssetPath = path;
        var mi = inst as UMaterialInterface; if (mi != null) mi.AssetPath = path;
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
        var actor = value as AActor; if (actor != null) return actor.Alive;
        var asc = value as USWAbilitySystemComponent; if (asc != null) return asc.Alive;
        return true;
    }
    public static string GetClassDisplayName(object value) { return object.Equals(value,typeof(DummyEffect))?"GE_Dot":"MockASC"; }
    public static string GetObjectName(object o) { var a = o as AActor; if (a != null) return a.Name; var u = o as UInputAction; if (u != null) return u.Name; var g = o as UGameplayAbility; return g != null ? g.Name : ""; }
    public static string GetProjectSavedDirectory() { return Environment.GetEnvironmentVariable("RGP046_TEST_SAVED") ?? (Path.GetTempPath() + "RGP046\\"); }
    public static bool LineTraceSingle(object ctx, FVector start, FVector end, ETraceTypeQuery ch, bool complex, List<AActor> ignore, EDrawDebugTrace dbg, out FHitResult hit, bool ignoreSelf, FLinearColor c1, FLinearColor c2, float dt)
    {
        hit = new FHitResult { bBlockingHit = true, Location = new FVector { X = start.X, Y = start.Y, Z = (start.Z + end.Z) * 0.5 } };
        hit.ImpactPoint = hit.Location; return !AutoWorld.MissingGround;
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
public static class UKismetGuidLibrary { public static Guid NewGuid() { return Guid.NewGuid(); } public static string Conv_GuidToString(Guid value) { return value.ToString("N"); } }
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
        else asc.AiBehaviorAttrs[attr.name] = val;
    }
}
public static class ModSave
{
    public static Dictionary<string, object> Store = new Dictionary<string, object>();
    public static bool Load<T>(string name, out T data) where T : struct
    {
        object v; if (Store.TryGetValue(name, out v) && v is T) { data = (T)v; return true; }
        data = default(T); return false;
    }
    public static bool Save<T>(string name, T data) where T : struct { Store[name] = data; return true; }
}
public static class USWGameplayUtil { public static void DeprecatedActorSetup(AActor actor, FGameplayTag tag) { AutoWorld.Setups++; } public static void DeprecatedActorTeardown(AActor actor) { AutoWorld.Cleanups++; } }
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
public class UPlayerCharacterManager : UObject { public string GetActiveCharacterIdString(){return AutoWorld.OwnerKey;} }
public class UPlayerCharacterManagerSubsystem : UObject { public UPlayerCharacterManager Get(){return new UPlayerCharacterManager();} }
public class ULiveQuest : UObject { public string ID; }
public class AQuestRunner : AActor
{
    public List<ULiveQuest> GetActiveQuests() { return new List<ULiveQuest>{new ULiveQuest{ID="q1"}}; }
    public List<ULiveQuest> GetCompletedQuests() { return new List<ULiveQuest>(); }
}
public static class USubsystemBlueprintLibrary
{
    public static object GetLocalPlayerSubSystemFromPlayerController(object controller,Type type){if (type == typeof(UPlayerCharacterManagerSubsystem)) return new UPlayerCharacterManagerSubsystem();return AutoWorld.NoInput ? null : new UEnhancedInputLocalPlayerSubsystem();}
    public static object GetWorldSubsystem(object context, Type cls)
    {
        if (cls == typeof(UActorSpawnSubsystem)) return AutoWorld.Spawn;
        if (cls == typeof(UWorldStateSubsystem)) return AutoWorld.WorldState;
        return null;
    }
}
public static class GameChannels { public const string UIPlayerDied = "death"; }
public static class GameEvents { public static UAsyncAction_ListenForGameplayMessage Listen(object owner, string channel, object payload, bool once) { return AutoWorld.DeathAction; } public static void Stop(UAsyncAction_ListenForGameplayMessage action) {} }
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
public class ScreenWidget : UObject { public UWidgetTree WidgetTree; public const int UnderGameUI = 0; public void ShowAt(FVector2D p, FVector2D a, int l) {} public void Hide() {} }
public static class UKismetMathLibrary { public static FTransform MakeTransform(FVector at, FRotator rotation, FVector scale) { return new FTransform { Location = new FVector { X = at.X, Y = at.Y, Z = at.Z } }; } }
public static class UBlueprintPathsLibrary
{
    public static bool DirectoryExists(string path) { return AutoWorld.CanExport && Directory.Exists(path); }
    public static bool FileExists(string path) { return path.EndsWith("RG046_single_used.png") ? AutoWorld.Exports.Contains("RG046_single_used.png") : File.Exists(path); }
}
public static class UKismetRenderingLibrary
{
    public static object CreateRenderTarget2D(object context, int width, int height, ETextureRenderTargetFormat format, FLinearColor color, bool a, bool b) { return new object(); }
    public static void ExportRenderTarget(object context, object target, string path, string file)
    {
        if (file == "RG046_single_used.png" && AutoWorld.FailSingleWrite) return;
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
}

public class AutoCheck
{
    static void Check(bool ok, string name) { if (!ok) throw new Exception("FAIL " + name); Console.WriteLine("PASS " + name); }
    // Sample the actual rebuilt slabs, then flood-fill four-connected centres
    // with a 65cm clearance. Bounds must be on the same 100cm lattice.
    static string CheckPath(List<AStaticMeshActor> floors,List<AStaticMeshActor> covers,int startX,int endX,bool barrier)
    {
        Func<int,int,bool> open=(x,y)=> {
            if(barrier && x==0) return false;
            foreach(int dx in new[]{-65,65})
                foreach(int dy in new[]{-65,65})
                    if(!floors.Any(b=>Math.Abs(x+dx-b.Location.X)<=b.Scale3D.X*50+0.01 &&
                        Math.Abs(y+dy-b.Location.Y)<=b.Scale3D.Y*50+0.01)) return false;
            return !covers.Any(b=>Math.Abs(x-b.Location.X)<=b.Scale3D.X*50+65 && Math.Abs(y-b.Location.Y)<=b.Scale3D.Y*50+65);
        };
        if(!open(startX,0)) return "spawn "+startX+",0";
        if(!open(endX,0)) return "exit "+endX+",0";
        var seen=new HashSet<Tuple<int,int>>();
        var queue=new Queue<Tuple<int,int>>();
        queue.Enqueue(Tuple.Create(startX,0));
        while(queue.Count>0) {
            var pt=queue.Dequeue();
            if(!seen.Add(pt) || !open(pt.Item1,pt.Item2)) continue;
            if(pt.Item1==endX && pt.Item2==0) return "";
            for(int d=-100;d<=100;d+=200){
                queue.Enqueue(Tuple.Create(pt.Item1+d,pt.Item2));
                queue.Enqueue(Tuple.Create(pt.Item1,pt.Item2+d));
            }
        }
        return "unreachable "+endX+",0"+(barrier?" separator x=0":"");
    }
    static T Field<T>(TestActor a, string name)
    {
        var f = typeof(ModActor).GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        if (f == null) throw new Exception("missing field " + name);
        return (T)f.GetValue(a);
    }
    static TestActor Fresh(bool clearModSave = true) { AutoWorld.Reset(clearModSave); var a = new TestActor(); a.Boot(); return a; }

    public static string Run()
    {
        AutoWorld.AllExports.Clear();

        foreach (float startMoney in new[] {0f,500f})
        {
            var trial = Fresh();
            var ch = AutoWorld.Hero;
            var inv0 = ch.InventoryManagerComponent;
            var stats = ch.AbilitySystemComponent;
            stats.emeralds = startMoney;
            stats.mul=1.35f; stats.rangedMul=1.22f;
            var arm0 = new RiftArmory();
            Check(arm0.BeginSession(trial,ch,"copy"), "start with duplicate equipment / "+startMoney);
            Check(arm0.SwapRiftItem(trial,ch,"SW.ItemSlot.Equipment.MeleeWeapon","SW.Item.Axe") &&
                  arm0.SwapRiftItem(trial,ch,"SW.ItemSlot.Equipment.MeleeWeapon","SW.Item.Sword"), "multiple swaps");
            stats.emeralds += 27;
            stats.mul=1.8f; stats.rangedMul=1.9f;
            UActorUtil.SpawnAndEquipItem(ch,GameUI.Tag("SW.Item.Sword"),new List<FGameplayTag>());
            ulong unknown=inv0.Items.Last().ItemData.SessionUID.UID;
            var backup = new RiftArmory();
            foreach (var wrong in new[]{"", "test-B"})
            {
                AutoWorld.OwnerKey=wrong;
                Check(!backup.RecoverIfNeeded(trial,ch) && backup.Pending() && !backup.BeginSession(trial,ch,"copy") &&
                    stats.emeralds==startMoney+27 && inv0.SetStackZeroCalls==0, "wrong or missing identity never mutates");
            }
            AutoWorld.OwnerKey="test-A";
            inv0.DenyRemove=true;
            Check(!backup.RecoverIfNeeded(trial,ch) && backup.Pending(), "partial return retains recovery");
            inv0.DenyRemove=false;
            Check(backup.RecoverIfNeeded(trial,ch) && !backup.Pending() && inv0.Items.Count==4 &&
                inv0.Items.Any(x=>x.ItemData.SessionUID.UID==unknown) && trial.AuditBaseline(ch,"cleanup")==1, "unknown same-tag pickup preserved and reported");
            Check(stats.mul==1.35f && stats.rangedMul==1.22f && stats.emeralds==startMoney &&
                !backup.RecoverIfNeeded(trial,ch) && inv0.SetStackZeroCalls==5 && UInventoryHelperLibrary.SalvageCalls==0, "exact growth and money, no salvage or repeated writes");
        }
        {
            var trial = Fresh();
            var ch = AutoWorld.Hero;
            var temp = new RiftArmory();
            ch.AbilitySystemComponent.lookup=false;
            Check(!temp.BeginSession(trial,ch,"keeper") && !temp.Pending() && ch.AbilitySystemComponent.emeralds==500, "unknown balance refuses entry");
            ch.AbilitySystemComponent.lookup=true;
            ModSave.Save(RiftArmory.RecoverySlotName,new RiftArmoryRecoverySave{Active=true});
            Check(!temp.RecoverIfNeeded(trial,ch) && temp.Pending() && !temp.BeginSession(trial,ch,"keeper"), "legacy journal preserved");
        }

        {
            var trial = Fresh();
            var temp = new RiftArmory();
            UActorUtil.InterruptAt=2;
            try { temp.BeginSession(trial,AutoWorld.Hero,"keeper"); }
            catch (System.OperationCanceledException) {}
            var reloaded = new RiftArmory();
            Check(temp.RiftOwnedUids.Count==1 && reloaded.RecoverIfNeeded(trial,AutoWorld.Hero) &&
                trial.AuditBaseline(AutoWorld.Hero,"recovered")==0, "interrupted second grant restores first grant and original slots");
        }
        {
            var cardActor=Fresh();
            var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
            var type=typeof(ModActor);
            type.GetField("sessionKey",flags).SetValue(cardActor,"sample-4617");
            type.GetField("roundNo",flags).SetValue(cardActor,2);
            var open=type.GetMethod("OpenCardOffer",flags);
            var deal=type.GetMethod("DealCards",flags);
            var preview=type.GetMethod("PreviewDoors",flags);
            Func<string> offers=()=>string.Join("/",Enumerable.Range(1,3).Select(i=>cardActor.GetCardLabel(i)));
            preview.Invoke(cardActor,new object[]{3});
            string left=cardActor.GetDoorLabel(0), right=cardActor.GetDoorLabel(1);
            open.Invoke(cardActor,new object[]{false});
            string firstOffer=offers();
            deal.Invoke(cardActor,new object[]{true});
            Check(firstOffer!=offers(),"reroll alters options");
            open.Invoke(cardActor,new object[]{false});
            Check(firstOffer==offers(),"repeat same seed and pool");
            open.Invoke(cardActor,new object[]{true});
            Check(offers().Contains("首领战利品") && firstOffer!=offers(),"boss-specific pool");
            for(int slot=0;slot<3;slot++){
                open.Invoke(cardActor,new object[]{false});
                type.GetField("cardChoice"+slot,flags).SetValue(cardActor,"stash");
                int old=Field<int>(cardActor,"shards");
                cardActor.OnButtonPressed("PickCard"+(slot+1));
                Check(Field<int>(cardActor,"shards")==old+3,"stash card independent of slot "+slot);
            }
            preview.Invoke(cardActor,new object[]{3});
            Check(left==cardActor.GetDoorLabel(0)&&right==cardActor.GetDoorLabel(1)&&left!=right,"routes independent of choices");
        }
        var inspect = Fresh();
        Check(inspect.ClearShards(false,false)==1 && inspect.ClearShards(false,true)==2 &&
              inspect.ClearShards(true,false)==2 && inspect.ClearShards(true,true)==2,"shared clear payouts 1,2,2,2");
        var original = inspect.Snapshot(AutoWorld.Hero);
        Check(original.InventoryKnown && original.Slots.Count == 12 && original.Slots[9] == 103 &&
            original.Slots[10] == 0 && original.Slots[11] == 0, "inventory: twelve slots including empty talismans");
        Check(original.QuestsKnown && original.EffectsKnown && original.Quests.Contains("active-q1"), "snapshot includes quest and effect channel");
        ModSave.Save("RiftBaseline046", original);
        var same = Fresh(false);
        Check(same.AuditBaseline(AutoWorld.Hero, "reload") == 0, "same owner rejoin compares clean");
        AutoWorld.Hero.AbilitySystemComponent.emeralds = 503f;
        Check(same.AuditBaseline(AutoWorld.Hero, "exit") == 1, "single currency delta");
        RiftDifference diff;
        Check(ModSave.Load("RiftDiff046-exit", out diff) && diff.Stage=="exit" && diff.Changes[0].StartsWith("emeralds=500") && diff.Changes[0].Contains("->503"), "delta stage and before/after");
        AutoWorld.Hero.AbilitySystemComponent.emeralds = 500f;
        var invAudit = AutoWorld.Hero.InventoryManagerComponent;
        var sameName = invAudit.Items[0]; sameName.ItemData.SessionUID.UID = 901; invAudit.Items[0] = sameName;
        Check(same.AuditBaseline(AutoWorld.Hero, "exit") >= 3, "same name different UID and slot detected");
        AutoWorld.SeedOverworldGear(AutoWorld.Hero);
        AutoWorld.Hero.AbilitySystemComponent.lookup = false;
        Check(same.AuditBaseline(AutoWorld.Hero, "exit") > 0 && ModSave.Load("RiftDiff046-exit", out diff) &&
            diff.Changes.Contains("emeralds=unknown"), "unknown attributes not counted as a pass");
        foreach (var badOwner in new[] { "other", "", "None", "0" })
        {
            AutoWorld.OwnerKey = badOwner;
            Check(same.AuditBaseline(AutoWorld.Hero, "reload") == -1, "refuse missing or mismatched identity");
        }
        AutoWorld.OwnerKey = "test-A";

        // === PART 1: Overworld Safety Gates ===
        foreach (string g in new[] { "attr-missing", "attr-notfound", "no-input", "no-action", "marker-used", "marker-write" })
        {
            var gMod = Fresh();
            if (g == "attr-missing") AutoWorld.Hero.AbilitySystemComponent.lookupMelee = false;
            if (g == "attr-notfound") AutoWorld.Hero.AbilitySystemComponent.okMelee = false;
            if (g == "no-input") AutoWorld.NoInput = true;
            if (g == "no-action") AutoWorld.PlayerInput.ActionInstanceData.Clear();
            if (g == "marker-used") AutoWorld.Exports.Add("RG046_single_used.png");
            if (g == "marker-write") AutoWorld.FailSingleWrite = true;
            for (double gt = 0; gt < 8; gt += 0.25) gMod.TickAt(gt);
            Check(AutoWorld.Requests == 0 && Field<string>(gMod, "endReason") == ("guard-" + g), "guard reason " + g);
        }

        // === PART 2: Full 8-Room 0.4.6 Run (Beast Keeper -> verifies Pet Talisman fix, Z=+9500 NavMesh, Native StateTree AI, 420cm Overlap Cover, 3-Layer Void Enclosure, LightingVolume, Tower 3-piece Starter & MCD2 Vanilla HP Curve) ===
        var a = Fresh();
        AutoWorld.Hero.Location = new FVector { X = 1234, Y = -567, Z = 212 };
        double t = 0;
        a.OnButtonPressed("EnterRift");
        for (int k = 0; k < 12; k++) { t += 0.25; a.TickAt(t); }

        var loadoutMenu = AutoWorld.OpenedMenus.OfType<RiftLoadoutMenu>().FirstOrDefault();
        Check(loadoutMenu != null && loadoutMenu.BuiltWidth >= 1400f && loadoutMenu.HorizontalRowCardCount == 5, "RiftLoadoutMenu shows 5 horizontal cards left-to-right");
        Check(UWidget.Focus==loadoutMenu.Buttons[0],"default first loadout focus");
        var reached=new HashSet<UWidget>();
        for(int i=0;i<5;i++) {
            var current=UWidget.Focus; reached.Add(current);
            Check(current.Nav[EUINavigation.Right].Nav[EUINavigation.Left]==current && current.Nav[EUINavigation.Down]==loadoutMenu.Buttons.Last(),"bidirectional loadout navigation and cancel");
            current.Nav[EUINavigation.Right].SetUserFocus(AutoWorld.PlayerControllerStub);
        }
        Check(reached.Count==5 && UWidget.Focus==loadoutMenu.Buttons[0],"five loadout cards reachable");
        loadoutMenu.Buttons[3].SetUserFocus(AutoWorld.PlayerControllerStub);
        loadoutMenu.EnsureFocus(AutoWorld.PlayerControllerStub);
        UWidget.Focus=null;
        loadoutMenu.EnsureFocus(AutoWorld.PlayerControllerStub);
        Check(UWidget.Focus==loadoutMenu.Buttons[3],"restore last focused button after focus loss");
        loadoutMenu.Buttons.First(b => b.Label.Contains("守望者")).OnClicked.Click();

        double[] expectedEntryX = { 0, -1480, 2920, 7320, 11720, 17120, 21520, 25920, 30320 };
        float[] expectedRoomMul = { 0f, 1.00f, 1.15f, 1.35f, 1.00f, 1.60f, 1.90f, 2.25f, 1.00f };

        for (int room = 1; room <= 8; room++)
        {
            double limit = t + 25.0;
            while (AutoWorld.PendingSpawns.Count == 0 && t < limit) { t += 0.25; a.TickAt(t); }
            Check(AutoWorld.PendingSpawns.Count > 0, "R" + room + " spawned Wave 1 cleanly");

            // 1. Verify Z=+9500 inside origin ANavMeshBoundsVolume [-2900..+11100] & Dynamic NavMesh enabled!
            Check(Math.Abs(AutoWorld.Hero.Location.X - expectedEntryX[room]) < 5.0 && Math.Abs(AutoWorld.Hero.Location.Z - 9596.0) < 5.0, "R" + room + " hero landed at Z=9596 (strictly inside Overworld origin ANavMeshBoundsVolume [-2900..+11100] & above KillZ=-6400)");
            Check(Field<bool>(a, "navMeshReady"), "R" + room + " Recast NavMesh projected cleanly at Z=+9500");
            Check(AutoWorld.NavSys.MainNavData.RuntimeGeneration == ERuntimeGenerationType.Dynamic && AutoWorld.NavSys.DataGatheringMode == ENavDataGatheringModeConfig.Instant, "R" + room + " Dynamic Recast NavMesh + Instant gathering activated");

            // 2. Verify 3-layer Rift Void Enclosure (7 non-colliding blocks below AKillBlockVolume -780) + Official ABlendableLightingVolume!
            var liveBlocks = AutoWorld.SpawnedBlocks.Where(b => b.Alive).ToList();
            var voidBlocks = liveBlocks.Where(b => b.StaticMeshComponent.CollisionEnabled == ECollisionEnabled.NoCollision).ToList();
            var coverBlocks = liveBlocks.Where(b => b.StaticMeshComponent.CanCharacterStepUpOn == ECanBeCharacterBase.ECB_No).ToList();
            double hw = room == 8 ? 2600 : room == 4 ? 2300 : 1800;
            double hd = room == 8 ? 2000 : room == 4 ? 1800 : 1400;
            if(room==1) {
                foreach(var row in new[]{new[]{-1860,0,120,2800,520},new[]{0,-1460,3840,120,520},new[]{1860,0,120,2800,520},
                        new[]{0,1460,3840,120,520},new[]{-950,-540,200,200,440},new[]{-950,540,200,200,440},new[]{700,0,220,460,420}})
                    Check(coverBlocks.Count(b=> Math.Abs(b.Location.X-row[0])<1 && Math.Abs(b.Location.Y-row[1])<1 &&
                        Math.Abs(b.Location.Z-9500-row[4]/2)<1 && Math.Abs(b.Scale3D.X*100-row[2])<1 &&
                        Math.Abs(b.Scale3D.Y*100-row[3])<1 && Math.Abs(b.Scale3D.Z*100-row[4])<1)==1, "shared collider "+row[0]+","+row[1]);
                foreach(int radius in new[]{3,16}) {
                    foreach(int slope in new[]{0,1,2}) {
                        bool blocked=false;
                        for(int x=300;x<=1100;x+=4) {
                            double y=slope==2?400:(x-700)*slope*0.5;
                            if(coverBlocks.Any(b=>Math.Abs(x-b.Location.X)<=b.Scale3D.X*50+radius &&
                                Math.Abs(y-b.Location.Y)<=b.Scale3D.Y*50+radius &&
                                Math.Abs(9630-b.Location.Z)<=b.Scale3D.Z*50+radius)) blocked=true;
                        }
                        Check(blocked==(slope!=2),"R1 simulated ray radius "+radius+" route "+slope);
                    }
                }
                Check(coverBlocks.All(b=>b.Location.Z+b.Scale3D.Z*50>=9920 && b.StaticMeshComponent.CanCharacterStepUpOn==ECanBeCharacterBase.ECB_No),
                    "geometry only: wall and corner top above step envelope");
            }
            double center = expectedEntryX[room] + hw - 320;
            var slabs=liveBlocks.Where(b=>b.Location.Z==9450 && b.Scale3D.X>10 && b.Scale3D.Z==1).ToList();
            Check(slabs.Count==(room==2?2:1),"floor slabs R"+room);
            int from=(int)(center-hw+300), to=(int)(center+hw-300);
            if(room==2){
                Check(!slabs.Any(b=>Math.Abs(center+1500-b.Location.X)<b.Scale3D.X*50 && Math.Abs(1100-b.Location.Y)<b.Scale3D.Y*50),"R2 missing corner not covered by floor");
                Check(CheckPath(slabs,coverBlocks,(int)center-1800,to,false).StartsWith("spawn "),"wall spawn rejected with coordinate");
                Check(CheckPath(slabs,coverBlocks,from,(int)center+1800,false).StartsWith("exit "),"wall exit rejected with coordinate");
            }
            if(room==1) Check(CheckPath(slabs,coverBlocks,from,to,true).Contains("separator x=0"),"sealed passage rejected");
            string failure=CheckPath(slabs,coverBlocks,from,to,false);
            Check(failure=="","R"+room+" traversable after correction "+failure);
            foreach (int side in new[] { -1, 1 })
            {
                if (room==2 && side==1) {
                    Check(coverBlocks.Any(b=>Math.Abs(b.Location.X-center-1860)<1 && b.Location.Y==-300 && b.Scale3D.Y==22) &&
                          coverBlocks.Any(b=>Math.Abs(b.Location.Y-1460)<1 && b.Location.X==center-300 && Math.Abs(b.Scale3D.X-32.4)<0.01) &&
                          coverBlocks.Any(b=>b.Location.X==center+1260 && b.Location.Y==1160) &&
                          coverBlocks.Any(b=>b.Location.Y==860 && b.Location.X==center+1560),"R2 walls follow recessed corner");
                    FVector safe;
                    var builder=Field<RiftArenaBuilder>(a,"arenaBuilder");
                    Check(builder.FindLanding(new FVector{X=center,Y=0,Z=9596},new FVector{X=center+1550,Y=1150,Z=9450},out safe) &&
                        !builder.OutsideNotch(safe.X,safe.Y),"R2 no recovery above missing floor");
                    continue;
                }
                Check(coverBlocks.Any(b => Math.Abs((b.Location.X - center) * side - b.Scale3D.X * 50 - hw) < 1 &&
                    Math.Abs(b.Location.Y) < 1 && b.Scale3D.Y * 50 >= hd && b.Scale3D.Z >= 5.2 &&
                    b.StaticMeshComponent.Mat0.AssetPath.Contains("MI_StoneBlock")), "R" + room + " closed stone X edge " + side);
                Check(coverBlocks.Any(b => Math.Abs(b.Location.Y * side - b.Scale3D.Y * 50 - hd) < 1 &&
                    Math.Abs(b.Location.X - center) < 1 && b.Scale3D.X * 50 >= hw && b.Scale3D.Z >= 5.2 &&
                    b.StaticMeshComponent.Mat0.AssetPath.Contains("MI_StoneBlock")), "R" + room + " closed stone Y edge " + side);
            }
            Check(voidBlocks.Count == 7 && voidBlocks.All(b => !b.StaticMeshComponent.CastShadow && !b.StaticMeshComponent.bCanEverAffectNavigation && b.StaticMeshComponent.CullDistance == 0f), "R" + room + " built 7 zero-collision/zero-shadow/zero-cull 3-layer Rift Void Enclosure blocks");
            Check(voidBlocks.Any(b => b.StaticMeshComponent.Mat0 is UMaterialInstanceDynamic && b.Location.Z <= 9500.0 - 1600.0), "R" + room + " opaque unlit deep-violet floor occludes Overworld below KillBlockVolume");
            Check(voidBlocks.Any(b => b.StaticMeshComponent.Mat0 != null && b.StaticMeshComponent.Mat0.AssetPath.Contains("MI_RiftPortal")), "R" + room + " parallax Rift starfield layer spawned");
            Check(voidBlocks.Any(b => b.StaticMeshComponent.Mat0 != null && b.StaticMeshComponent.Mat0.AssetPath.Contains("MI_RiftFog") && b.Location.Z <= 9500.0 - 900.0), "R" + room + " translucent abyssal fog veil spawned strictly below KillBlockVolume (-780)");

            var lv = AutoWorld.SpawnedLightVolumes.LastOrDefault(v => v.Alive);
            string expectedLight = (room == 4 || room == 8) ? "SW.Lighting.DeepDark" : "SW.Lighting.DeepDark.Amethyst";
            Check(lv != null && lv.bEnabled && lv.bUnbound && lv.AreaPreset.Value == expectedLight, "R" + room + " official ABlendableLightingVolume active with " + expectedLight);

            // 3. Verify 420cm+ Unjumpable Projectile-Blocking Cover + NavModifier Holes!
            Check(coverBlocks.Count >= 6, "R" + room + " has >=6 tactical cover obstacles (" + coverBlocks.Count + ")");
            Check(coverBlocks.All(b =>
                b.Scale3D.Z * 100.0 >= 419.0 &&
                b.StaticMeshComponent.CollisionObjectType == ECollisionChannel.ECC_WorldStatic &&
                b.StaticMeshComponent.bGenerateOverlapEvents &&
                b.StaticMeshComponent.ChannelResponses.ContainsKey(ECollisionChannel.ECC_GameTraceChannel9) &&
                b.StaticMeshComponent.ChannelResponses[ECollisionChannel.ECC_GameTraceChannel9] == ECollisionResponse.ECR_Block &&
                b.StaticMeshComponent.WalkableSlope.WalkableSlopeBehavior == EWalkableSlopeBehavior.WalkableSlope_Unwalkable &&
                b.AddedComponents.OfType<UDungeonsNavModifierComponent>().Any(m => m.AreaClass == typeof(UNavArea_Null))
            ), "R" + room + " all cover blocks are >=420cm, ECC_WorldStatic+OverlapEvents=true (blocks arrows/webs), unjumpable & NavModifier(UNavArea_Null)");

            // 4. Verify MCD1-Tower 3-piece Starter Kit, 1.0x Fair Baseline & Fixed pets0 (Wolf Talisman explicitly equipped!)
            if (room == 1)
            {
                var eq = AutoWorld.Hero.InventoryManagerComponent.GetEquippedItems();
                Check(eq.Count == 3, "R1 Beast Keeper starts with lean MCD1-Tower 3-piece kit (not 10-piece OP set!)");
                Check(eq.Any(e => e.ItemData.TypeTag.Value == "SW.Item.Talisman.Wolf" && e.EquippedSlot.Value == "SW.ItemSlot.Equipment.Talisman.Slot1"), "R1 EnsureTalismansEquipped FIXED pets0 bug (Wolf Talisman explicitly bound to Talisman.Slot1)");
                Check(Math.Abs(AutoWorld.Hero.AbilitySystemComponent.mul - 1.0f) < 0.01f && Math.Abs(AutoWorld.Hero.AbilitySystemComponent.rangedMul - 1.0f) < 0.01f, "R1 starts at fair 1.0x baseline multiplier (zero 3.5x OP start!)");
                Check(AutoWorld.AllExports.Any(x => x.StartsWith("RGAR046_") && x.Contains("_mkeeper_") && x.Contains("_rift3_pets1")), "R1 RGAR046 telemetry confirms 3-piece starter & pets1");
            }

            int expectedWaves = (room == 4 || room == 8) ? 1 : (room == 3 ? 3 : 2);
            for (int w = 1; w <= expectedWaves; w++)
            {
                if (room == 8)
                {
                    var evReq = AutoWorld.PendingSpawns[0]; AutoWorld.PendingSpawns.Clear();
                    evReq.Ticket.OnFailedSpawn.Invoke(new TSoftClassPtr<AActor>(), null);
                }
                int moveActorBefore = AutoWorld.TotalAiMoveToActorCalls;
                var foes = AutoWorld.FireAllPendingSpawns();
                if (w == 1)
                {
                    var first = foes[0];
                    first.Location = new FVector { X = center + hw - 40, Y = 0, Z = 9596 };
                    t += 0.25; a.TickAt(t);
                    Check(Math.Abs(first.Location.X - (center + hw - 40)) < 1, "R" + room + " legal edge never pulls to center");
                    first.Location = new FVector { X = center + hw + 400, Y = hd + 100, Z = 9596 };
                    t += 0.25; a.TickAt(t);
                    double rx = first.Location.X - center, ry = first.Location.Y;
                    bool nearEdge = room==2 ? ((rx>1600 && ry>650 && ry<740) || (ry>1200 && rx>1050 && rx<1140)) :
                        (rx>hw-650 && ry>hd-650);
                    Check(nearEdge && rx < hw && ry < hd &&
                        coverBlocks.All(b => Math.Abs(first.Location.X - b.Location.X) > b.Scale3D.X * 50 + 65 ||
                        Math.Abs(first.Location.Y - b.Location.Y) > b.Scale3D.Y * 50 + 65), "R" + room + " nearby obstacle-free recovery");
                    int rescues = Field<int>(a, "enemyContainmentRescues");
                    t += 0.25; a.TickAt(t);
                    Check(Field<int>(a, "enemyContainmentRescues") == rescues, "R" + room + " no rescue loop");
                    first.Location = new FVector { X = center - hw + 200, Y = 0, Z = 9000 };
                    t += 0.25; a.TickAt(t);
                    Check(first.Location.Z >= 9590 && first.Location.X < center - hw + 550, "R" + room + " recover fall locally");
                }
                if (room == 7 && w == expectedWaves)
                {
                    double started = t;
                    foreach (int second in new[] { 119, 120, 121, 125 })
                    {
                        while (t < started + second) { t += 0.25; a.TickAt(t); }
                        Check(Field<int>(a, "state") == 3 && Field<int>(a, "clearedRooms") == 6, "R7 active without false reward at " + second);
                    }
                }

                // 5. Verify Authentic MCD2 Vanilla HP Curve (R1 = 1.00x pure vanilla Zombie=8 / Skeleton=7, R4 = Vanilla Witch 460 HP!)
                if (room == 1 && w == 1)
                {
                    var zom = foes.First(f => f.Name.Contains("Zombie"));
                    var skel = foes.First(f => f.Name.Contains("Skeleton"));
                    Check(Math.Abs(zom.AbilitySystemComponent.hpMax - 8f) < 0.05f && Math.Abs(skel.AbilitySystemComponent.hpMax - 7f) < 0.05f, "R1 Wave 1 preserves 100% pure MCD2 vanilla HP (Zombie=8, Skeleton=7; ZERO 120 HP inflation!)");
                }
                else if (room == 2 && w == 1)
                {
                    var zom = foes.First(f => f.Name.Contains("Zombie"));
                    Check(Math.Abs(zom.AbilitySystemComponent.hpMax - (8f * expectedRoomMul[2])) < 0.1f, "R2 Zombie smoothly scales to 1.15x vanilla HP (9.2 HP)");
                }
                else if (room == 4)
                {
                    Check(foes[0].Name.Contains("Witch") && !foes[0].Name.Contains("Type3") && Math.Abs(foes[0].AbilitySystemComponent.hpMax - 460f) < 1f, "R4 Mid-Boss uses vanilla Type2 Witch (460 HP)");
                }
                else if (room == 7 && w == 1)
                {
                    var vind = foes.First(f => f.Name.Contains("Vindicator"));
                    Check(Math.Abs(vind.AbilitySystemComponent.hpMax - (25f * expectedRoomMul[7])) < 0.2f, "R7 Vindicator scales to 2.25x vanilla HP (56.25 HP)");
                }

                // 6. Verify Full-Room ATR_AIBehavior Aggro + SWPerceptionComponent + Native StateTree Ownership (ZERO straight MoveToActor override!)
                Check(foes.All(f =>
                    f.AbilitySystemComponent.AiBehaviorAttrs.ContainsKey("SightPerceptionRadius") &&
                    f.AbilitySystemComponent.AiBehaviorAttrs["SightPerceptionRadius"] >= 5000f &&
                    f.AbilitySystemComponent.AiBehaviorAttrs["LineOfSightDirectionalCone"] >= 360f &&
                    f.AiCtrl.SWPerceptionComponent.AdditionalHostiles.Contains(AutoWorld.Hero) &&
                    ((UAISenseConfig_Sight)f.AiCtrl.SWPerceptionComponent.SensesConfig[0]).SightRadius >= 5500f
                ), "R" + room + " W" + w + " configured full-room 5000cm/360-deg ATR_AIBehavior & SWPerceptionComponent aggro on every mob");

                t += 0.25; a.TickAt(t);
                t += 0.75; a.TickAt(t);
                Check(AutoWorld.TotalAiMoveToActorCalls == moveActorBefore && UAISense_Hearing.NoiseEventsReported > 0, "R" + room + " W" + w + " NavMesh ready -> 100% control handed to native StateTree (ZERO straight MoveToActor override!)");

                foreach (var f in foes) f.AbilitySystemComponent.hp = 0f;
                t += 0.25; a.TickAt(t);
            }

            for (int q = 0; q < 20; q++) { t += 0.25; a.TickAt(t); }

            if (room < 8)
            {
                Check(Field<int>(a, "clearedRooms") == room, "R" + room + " single clear after actual kill");
                int eqBefore = AutoWorld.Hero.InventoryManagerComponent.GetEquippedItems().Count;
                var rewardMenu = AutoWorld.OpenedMenus.OfType<RiftRewardMenu>().FirstOrDefault();
                Check(rewardMenu != null && rewardMenu.HorizontalRowCardCount == 3, "R" + room + " RewardMenu shows 3 horizontal cards");
                var labels=Enumerable.Range(1,3).Select(i=>a.GetCardLabel(i)).ToList();
                Check(labels.Distinct().Count()==3 && !labels.Contains(""),"three unique cards");
                int choice=room==1?1+labels.FindIndex(k=>k.StartsWith("战备")):1;
                int beforeCards=Field<int>(a,"cardsPickedTotal");
                rewardMenu.Buttons.First(b => b.Label.StartsWith("选卡 "+choice)).OnClicked.Click();
                a.OnButtonPressed("PickCard1");
                Check(Field<int>(a,"cardsPickedTotal")==beforeCards+1,"double click awards one card");
                Check(a.VisibleDoorCount()==((room==3||room==7)?1:2) && a.GetDoorLabel(0).Contains("碎片") &&
                    a.GetDoorLabel(2)=="","current route only, single boss gate");
                if (room == 1)
                {
                    int eqAfter = AutoWorld.Hero.InventoryManagerComponent.GetEquippedItems().Count;
                    Check(eqAfter == eqBefore + 1 && AutoWorld.Hero.AbilitySystemComponent.mul > 1.05f, "R1 gear card by ID Tower gear progression granted +1 real entity item (3 -> 4) & smooth damage growth!");
                }
                var lockedMenu = AutoWorld.OpenedMenus.OfType<RiftRewardMenu>().FirstOrDefault();
                Check(lockedMenu != null && !lockedMenu.Buttons.Any(b => b.Label.StartsWith("选卡 ")), "R" + room + " card pick locks & removes card buttons");
                if (room == 2) lockedMenu.Buttons.First(b => b.Label.StartsWith("踏入右门")).OnClicked.Click();
                else lockedMenu.Buttons.First(b => b.Label.StartsWith("踏入左门")).OnClicked.Click();
                a.ProceedFromRewardMenu(1);
                Check(Field<int>(a,"roundNo")==room+1 && Field<int>(a,"chosenDoor")== (room==2?1:0),"route committed once");
            }
            else
            {
                for (int r = 0; r < 12; r++) { t += 0.25; a.TickAt(t); }
                Check(Field<int>(a, "state") == 6 && AutoWorld.SpawnedBlocks.All(b => !b.Alive), "R8 exit destroys all arena & void enclosure blocks");
                Check(AutoWorld.SpawnedLightVolumes.All(v => !v.Alive) && AutoWorld.SpawnedPostProcessVolumes.All(v => !v.Alive), "R8 exit destroys ABlendableLightingVolume & PostProcessVolume (100% Overworld lighting restored)");
                Check(AutoWorld.Hero.InventoryManagerComponent.Items.Count == 3 && AutoWorld.Hero.InventoryManagerComponent.Items.All(x => x.ItemData.SessionUID.UID <= 103), "R8 exit restores original Overworld gear & Wolf Talisman");
                Check(Math.Abs(AutoWorld.Hero.AbilitySystemComponent.emeralds - 500f) < 0.01f, "R8 exit keeps Emeralds exact at 500");
            }
        }

        // === PART 3: Fallback 2D Obstacle Detour Waypoint Verification (when NavMesh is temporarily unavailable) ===
        a = Fresh();
        AutoWorld.MockNavMeshReady = false;
        a.OnButtonPressed("DirectEnterRift");
        t = 0;
        while (AutoWorld.PendingSpawns.Count == 0 && t < 15) { t += 0.25; a.TickAt(t); }
        var missing = AutoWorld.PendingSpawns.Last();
        AutoWorld.PendingSpawns.RemoveAt(AutoWorld.PendingSpawns.Count - 1);
        var firstReq = AutoWorld.PendingSpawns[0];
        var foesFallback = AutoWorld.FireAllPendingSpawns();
        firstReq.Ticket.OnPostSpawn.Invoke(foesFallback[0]);
        firstReq.Ticket.OnFailedSpawn.Invoke(new TSoftClassPtr<AActor>(), null);
        Check(Field<int>(a, "waveSpawnedCount") == foesFallback.Count && Field<int>(a, "waveFailedCount") == 0, "resolve each spawn only once");
        // Place hero and zombie on opposite sides of R1's far cover wall at X=+700, Y=0 (width 220, depth 460)
        AutoWorld.Hero.Location = new FVector { X = 200, Y = 0, Z = 9596 };
        foesFallback[0].Location = new FVector { X = 1100, Y = 0, Z = 9596 };
        t += 1.0; a.TickAt(t);
        Check(AutoWorld.TotalAiMoveToLocationCalls > 0 && Math.Abs(foesFallback[0].AiCtrl.LastMoveLocation.Y) > 200.0, "Fallback NavMesh=false routes mob AROUND blocking obstacle corner via MoveToLocation (never walks straight into cover!)");
        for (int j=0; j<12; j++) { t += 0.75; a.TickAt(t); }
        Check(Field<int>(a, "waveFailedCount") == 1 && AutoWorld.AllExports.Any(x => x.StartsWith("RGSP046_") && x.Contains("_timeout")), "one missing callback expires even when other actors spawned");
        AutoWorld.PendingSpawns.Add(missing);
        Check(AutoWorld.FireAllPendingSpawns().All(f => !f.Alive), "late partial wave callback discarded");
        AutoWorld.MockNavMeshReady = true;
        t += 0.75; a.TickAt(t);
        Check(Field<int>(a, "firstReadyMs") > 0 && Field<int>(a, "longestStallMs") >= 2250, "nav became ready after stationary interval");
        Check(AutoWorld.AllExports.Any(x => x.Contains("_retry-witch")) && AutoWorld.AllExports.Any(x=>x.Contains("Witch.Type3_ok")), "boss substitution and result recorded");

        a.OnButtonPressed("ExitRift");
        for (int e = 0; e < 16; e++) { t += 0.25; a.TickAt(t); }
        Check(AutoWorld.SpawnedBlocks.All(b => !b.Alive) && AutoWorld.SpawnedLightVolumes.All(v => !v.Alive) && AutoWorld.Hero.InventoryManagerComponent.Items.Count == 3 && Math.Abs(AutoWorld.Hero.AbilitySystemComponent.emeralds - 500f) < 0.01f, "Copy-In ExitRift cleanly destroys arena/lighting and restores Overworld gear & Emeralds");

        Check(Field<int>(a, "state") == 7 && Field<int>(a, "completedRounds") == 0, "manual exit is not a room clear");

        Check(AutoWorld.AllExports.Any(x => x.StartsWith("RGNAV046_") && x.Contains("_start0_") && x.Contains("_changes1_")), "one end summary reports readiness transition");
        // A missing spawn callback still has a bounded wait, even without a combat clock.
        a = Fresh();
        a.OnButtonPressed("DirectEnterRift");
        t = 0;
        while (AutoWorld.PendingSpawns.Count == 0 && t < 15) { t += 0.25; a.TickAt(t); }
        Check(AutoWorld.PendingSpawns.Count > 0, "spawn timeout fixture armed");
        for (int i = 0; i < 40; i++) { t += 0.25; a.TickAt(t); }
        Check(Field<int>(a, "state") == 7 && Field<string>(a, "endReason") == "spawn-timeout-8s" &&
            Field<int>(a, "clearedRooms") == 0, "spawn deadline still aborts without a clear");
        Check(!Field<bool>(a, "heroInRiftMap") && AutoWorld.SpawnedBlocks.All(b => !b.Alive) &&
            AutoWorld.SpawnedLightVolumes.All(v => !v.Alive) && AutoWorld.Hero.Location.Z < 9500,
            "failed spawn returns hero and releases arena");
        var late = AutoWorld.FireAllPendingSpawns();
        Check(late.Count > 0 && late.All(f => !f.Alive) && AutoWorld.Hero.Alive, "late wave cannot survive timeout");
        a.OnButtonPressed("ExitRift");

        foreach (bool missingFloor in new[] { true, false })
        {
            a = Fresh();
            a.OnButtonPressed("DirectEnterRift");
            t = 0;
            while (AutoWorld.PendingSpawns.Count == 0 && t < 15) { t += 0.25; a.TickAt(t); }
            AutoWorld.FireAllPendingSpawns();
            AutoWorld.MissingGround = missingFloor;
            AutoWorld.TeleportDenied = !missingFloor;
            a.OnButtonPressed("ExitRift");
            for (int k = 0; k < 30; k++) { t += 0.25; a.TickAt(t); }
            Check(Field<bool>(a, "retryReturn") && AutoWorld.SpawnedBlocks.Any(b=>b.Alive), "failed return preserves platform");
            AutoWorld.MissingGround = false;
            AutoWorld.TeleportDenied = false;
            a.OnButtonPressed("ExitRift");
            Check(!Field<bool>(a, "hasReturnAnchor") && !AutoWorld.SpawnedBlocks.Any(b=>b.Alive) && AutoWorld.Hero.Location.Z < 9000, "manual return retry completes and clears anchor");
        }
        foreach (var fn in AutoWorld.AllExports) Console.WriteLine("MARKER " + fn);
        return "AUTO_046_OK";
    }
}
'@

$tmpDir = Join-Path $env:TEMP ('rgp046-auto-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path (Join-Path $tmpDir 'Logs') -Force | Out-Null
$env:RGP046_TEST_SAVED = $tmpDir + '\'
$code = $stubs + "`n" + $src + "`n" + $tail
Add-Type -TypeDefinition $code -Language CSharp -IgnoreWarnings
$res = [AutoCheck]::Run()
Write-Output $res
Remove-Item -LiteralPath $tmpDir -Recurse -Force -ErrorAction SilentlyContinue
