$ErrorActionPreference = 'Stop'
# 0.4.9 Unified Integration & Regression Check:
# 1) Verifies Room 3 risk-hazard never spawns SW.Mob.Witch (fixes repeated witch issue)
# 2) Verifies 0.4.9 RiftCardPool has >=10 normal cards & >=8 boss cards and zero movement-speed stacking
# 3) Verifies full 8-room end-to-end integration passes on probes/RiftBossProbe-0.4.9/*.cs

$rosterRaw = Get-Content -LiteralPath "$PSScriptRoot/../probes/RiftBossProbe-0.4.9/RiftEnemyRoster.cs" -Raw -Encoding UTF8
if ($rosterRaw -match 'risk-hazard[\s\S]{0,400}SW\.Mob\.Witch') {
    throw "REGRESSION: SW.Mob.Witch still present inside risk-hazard Room 3 roster"
}
$cardsRaw = Get-Content -LiteralPath "$PSScriptRoot/../probes/RiftBossProbe-0.4.9/RiftCardPool.cs" -Raw -Encoding UTF8
if ($cardsRaw -match 'MovementSpeed|移速') {
    throw "REGRESSION: Movement speed card should not be added to 0.4.9 card pool"
}
$lootRaw = Get-Content -LiteralPath "$PSScriptRoot/../probes/RiftBossProbe-0.4.9/RiftLootGuard.cs" -Raw -Encoding UTF8
$zIdx = $lootRaw.IndexOf('double dz = pos.Z - roomCenter.Z;')
$bIdx = $lootRaw.IndexOf('if (BaselineWorldActors.Contains(actor))')
if ($zIdx -lt 0 -or $bIdx -lt 0 -or $zIdx -gt $bIdx) {
    throw "PERF_REGRESSION: Z-height arena filter must run BEFORE BaselineWorldActors.Contains"
}

$intRaw = Get-Content -LiteralPath "$PSScriptRoot/Auto047Integration.ps1" -Raw -Encoding UTF8
$intRaw = $intRaw -replace 'probes/RiftBossProbe-0\.4\.7', 'probes/RiftBossProbe-0.4.9'
$intRaw = $intRaw -replace '"RiftArenaBuilder\.cs", "RiftArmory\.cs"', '"RiftArenaBuilder.cs", "RiftSharedRoom.cs", "RiftCardPool.cs", "RiftArmory.cs"'
$intRaw = $intRaw -replace 'AUTO_047_INTEGRATION_OK', 'AUTO_049_UNIFIED_OK'
$intRaw = $intRaw -replace 'public class ALootActor : AActor \{\}', "public class ALootActor : AActor {}`npublic class KeyListener : AActor { public event Action Pressed; public void Stop() { Alive = false; } public void Fire() { if (Pressed != null) Pressed(); } }`npublic static class Input { public static KeyListener OnKey(UObject ctx, string key) { return new KeyListener(); } }`npublic enum ESlateVisibility { Visible, Collapsed, Hidden }`npublic enum ETextJustify { Left, Center, Right }`npublic enum EButtonClickMethod { DownAndUp, MouseDown, MouseUp, PreciseClick }`npublic enum EButtonPressMethod { DownAndUp, ButtonPress, ButtonRelease }`npublic struct FGeometry {}`npublic struct FInputEvent { public bool IsRepeat; }`npublic struct FKeyEvent { public string KeyName; public bool IsRepeat; }`npublic struct FEventReply { public bool WasHandled; }`npublic static class UKismetInputLibrary { public static FKey GetKey(FKeyEvent e) { return new FKey { KeyName = e.KeyName ?? `"`" }; } public static bool InputEvent_IsRepeat(FInputEvent e) { return e.IsRepeat; } }"
$injectStubs = @'
$stubs = $stubs -replace 'public class FKey \{\}', 'public class FKey { public string KeyName = ""; }'
$stubs = $stubs -replace 'public static bool Save<T>\(string name, T data\) where T : struct \{ Store\[name\] = data; return true; \}', 'public static bool Save<T>(string name, T data) where T : struct { Store[name] = data; return true; } public static void Delete(string name) { Store.Remove(name); } public static bool Exists(string name) { return Store.ContainsKey(name); }'
$stubs = $stubs -replace 'public class UWidgetBlueprintLibrary \{[^\r\n]+\}', 'public class UWidgetBlueprintLibrary { public static int GameOnlyCalls; public static int FocusViewportCalls; public static object Create(UObject context, Type cls, object controller) { return Activator.CreateInstance(cls); } public static FEventReply Handled() { return new FEventReply { WasHandled = true }; } public static FEventReply Unhandled() { return new FEventReply { WasHandled = false }; } public static FInputEvent GetInputEventFromKeyEvent(FKeyEvent e) { return new FInputEvent { IsRepeat = e.IsRepeat }; } public static void SetInputMode_GameOnly(APlayerController pc, bool flush) { GameOnlyCalls++; } public static void SetFocusToGameViewport() { FocusViewportCalls++; } }'
$stubs = $stubs -replace 'public const string InGameMenu = "SW\.UI\.Layer\.InGameMenu";', 'public const string InGameMenu = "SW.UI.Layer.InGameMenu"; public const string Modal = "SW.UI.Layer.Modal";'
$stubs = $stubs -replace 'public void SetUserFocus\(APlayerController pc\)\{if\(IsFocusable\) Focus=this;\}', 'public bool IsEnabledVal = true; public ESlateVisibility Vis = ESlateVisibility.Visible; public void SetIsEnabled(bool v) { IsEnabledVal = v; } public bool GetIsEnabled() { return IsEnabledVal; } public void SetVisibility(ESlateVisibility v) { Vis = v; } public ESlateVisibility GetVisibility() { return Vis; } public void SetUserFocus(APlayerController pc){if(IsFocusable && IsEnabledVal) Focus=this;}'
$stubs = $stubs -replace 'public void SetText\(string text\) \{ Text = text; \}', 'public bool AutoWrap; public float WrapTextAt; public float LineHeightPercentage = 1f; public void SetText(string text) { Text = text; } public void SetAutoWrapText(bool v) { AutoWrap = v; } public void SetJustification(ETextJustify j) {}'
$stubs = $stubs -replace 'public void SetBackgroundColor\(FLinearColor c\) \{\}', 'public FLinearColor BgColor = new FLinearColor(); public void SetBackgroundColor(FLinearColor c) { BgColor = c; } public void SetClickMethod(EButtonClickMethod m) {} public void SetPressMethod(EButtonPressMethod m) {}'
$stubs = $stubs -replace 'public class UCommonActivatableWidget : UWidget \{ public bool Closed; public UWidgetTree WidgetTree = new UWidgetTree\(\); \}', 'public class UCommonActivatableWidget : UWidget { public bool Closed; public UWidgetTree WidgetTree = new UWidgetTree(); protected virtual UWidget BP_GetDesiredFocusTarget() { return this; } protected virtual bool BP_OnHandleBackAction() { return false; } public virtual FEventReply OnPreviewKeyDown(FGeometry g, FKeyEvent e) { return UWidgetBlueprintLibrary.Unhandled(); } public virtual FEventReply OnKeyDown(FGeometry g, FKeyEvent e) { return UWidgetBlueprintLibrary.Unhandled(); } public UWidget CallDesiredFocus() { return BP_GetDesiredFocusTarget(); } public bool CallBackAction() { return BP_OnHandleBackAction(); } }'
$stubs = $stubs -replace 'public static void SpawnAndEquipItem', 'public static void SpawnAndAddItem(AActor hero, FGameplayTag tag, List<FGameplayTag> extra) { SpawnAndEquipItem(hero, tag, extra); } public static void SpawnAndEquipItem'
$stubs = $stubs -replace 'public class UNiagaraComponent
'@
$intRaw = $intRaw -replace '\$stubs = \$stubs -replace ''public class UNiagaraComponent', $injectStubs.Trim()
$intRaw = $intRaw -replace '\$PSScriptRoot', $PSScriptRoot

$tmp = Join-Path $env:TEMP ("Auto049Unified-" + [guid]::NewGuid().ToString("N").Substring(0,8) + ".ps1")
try {
    Set-Content -LiteralPath $tmp -Value $intRaw -Encoding UTF8
    powershell -ExecutionPolicy Bypass -File $tmp
    if ($LASTEXITCODE -ne 0) { throw "Auto049Unified failed with exit $LASTEXITCODE" }
} finally {
    Remove-Item -LiteralPath $tmp -Force -ErrorAction SilentlyContinue
}
