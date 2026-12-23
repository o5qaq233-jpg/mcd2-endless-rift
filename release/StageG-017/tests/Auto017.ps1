$ErrorActionPreference = 'Stop'
$src = Get-Content -LiteralPath "$PSScriptRoot/../probes/RiftBossProbe-0.1.7/ModActor.cs" -Raw -Encoding UTF8
$src = $src -replace '(?m)^using .*\r?\n', ''
$src = $src -replace '(?m)^namespace RiftBossProbe;\r?\n', ''
$src = $src -replace '(?m)^\[ModSetting\..*\]\r?\n', ''
$stubs = @'
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

public class FGameplayAttribute {}
public class USWAttributeSet {}
public interface IModSettings {}
public class FGameplayTag { public string Value = ""; }
public class TSoftClassPtr<T> {}
public enum EWorldState { InGame = 0, InCutscene = 1, Invalid = 2 }
public enum ESlateColorStylingMode { UseColor_Specified = 0 }
public enum ETextureRenderTargetFormat { RTF_RGBA8 = 0 }
public enum EActorSpawnPriority { EPriority_Normal = 0 }
public enum ESpawnActorCollisionHandlingMethod { AlwaysSpawn = 0 }
public enum EEndPlayReason { Destroyed = 0 }
public class FVector { public float X, Y, Z; }
public class FRotator {}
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
    public FVector K2_GetActorLocation() { return Location; }
    public FVector GetActorForwardVector() { return Forward; }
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
    public bool Alive = true;
    public float hp = 100f;
    public float Legacy = 0f;
    public float GetGameplayAttributeValue(FGameplayAttribute attr, out bool found) { found = ok; return hp; }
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

    public static void Reset()
    {
        Now = 0; Offline = true; Split = false; HasController = true; CanExport = true; Level = "Adventure"; State = EWorldState.InGame;
        Hero = new ABaseCharacter { Name = "MockHero" }; Hero.AbilitySystemComponent.hp = 100f;
        Spawn = new UActorSpawnSubsystem(); WorldState = new UWorldStateSubsystem();
        LastTicket = null; LastTicketFired = false; LastSpawnTag = ""; Requests = 0; Cleanups = 0; Setups = 0;
        Toasts.Clear(); Exports.Clear(); DeathAction = new UAsyncAction_ListenForGameplayMessage();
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
    public static object PlayerController(object context) { return AutoWorld.HasController ? (object)AutoWorld.Hero : null; }
    public static string LevelName(object context) { return AutoWorld.Level; }
    public static double RealTime(object context) { return AutoWorld.Now; }
}
public static class Unreal { public static Type ClassOf<T>() { return typeof(T); } }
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
    public static string GetObjectName(AActor actor) { return actor == null ? "" : actor.Name; }
    public static string GetProjectSavedDirectory() { return Environment.GetEnvironmentVariable("RGP017_TEST_SAVED") ?? (Path.GetTempPath() + "RGP017\\"); }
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
        attr = new FGameplayAttribute(); return asc != null && asc.lookup && name == "Health";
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
}
public static class USubsystemBlueprintLibrary
{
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
    public static FGameplayTag Tag(string value) { return new FGameplayTag { Value = value }; }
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
    public static bool FileExists(string path) { return File.Exists(path); }
}
public static class UKismetRenderingLibrary
{
    public static object CreateRenderTarget2D(object context, int width, int height, ETextureRenderTargetFormat format, FLinearColor color, bool a, bool b) { return new object(); }
    public static void ExportRenderTarget(object context, object target, string path, string file)
    {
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
        return AutoWorld.Exports.Count(n => { var p = n.Split('_'); return p[0] == "RGP017" && p[3] == phase && (round < 0 || int.Parse(p[2]) == round); });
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

        // 4. Three full timeout rounds, audit then quarantine before every next round.
        a = Fresh(); t = 0;
        for (int r = 1; r <= 3; r++)
        {
            while (AutoWorld.Requests < r && t < 80) { t += 0.25; a.TickAt(t); }
            Check(AutoWorld.Requests == r, "round " + r + " auto request");
            var boss = AutoWorld.NewBoss();
            AutoWorld.FireSpawn(boss);
            Check(Field<int>(a, "state") == 3 && AutoWorld.Setups == r, "round " + r + " callbacks and native setup");
            int cleaned = AutoWorld.Cleanups;
            while (AutoWorld.Cleanups == cleaned && t < 100) { t += 0.25; a.TickAt(t); }
            Check(AutoWorld.Cleanups == cleaned + 1 && !boss.Alive && Field<int>(a, "state") == 4, "round " + r + " timeout cleans owned actor");
            Check(Markers("end", r) == 1, "round " + r + " end marker exported");
            int reqBefore = AutoWorld.Requests;
            while (AutoWorld.Requests == r && Markers("done") == 0 && t < 120) { t += 0.25; a.TickAt(t); }
            if (r < 3) Check(Markers("invalid", r) == 1 && AutoWorld.Requests == r + 1, "round " + r + " only after invalid audit and quarantine");
            else Check(Markers("invalid", r) == 1 && Markers("done") == 1 && AutoWorld.Requests == 3 && Field<int>(a, "state") == 6, "three rounds finish as COMPLETED");
        }
        for (; t < 70; t += 0.25) a.TickAt(t);
        Check(AutoWorld.Requests == 3 && Markers("done") == 1, "completed session stays stopped");
        Check(Markers("ready") == 3 && Markers("end") == 3 && Markers("invalid") == 3, "three complete marker chains exported");
        a.OnButtonPressed("BossRestart");
        for (; AutoWorld.Requests == 3 && t < 85; t += 0.25) a.TickAt(t);
        Check(AutoWorld.Requests == 4 && Markers("ready") == 4 && Field<int>(a, "state") == 2, "completed session can be explicitly restarted in the same level instance");

        // 5. First HP drop cleans immediately; stable quarantine allows round 2; a later drop halts it.
        a = ReachRequest(); t = AutoWorld.Now;
        AutoWorld.FireSpawn(AutoWorld.NewBoss());
        AutoWorld.Now = t + 0.25; AutoWorld.Hero.AbilitySystemComponent.hp = 90f; a.TickAt(t + 0.25);
        Check(Field<int>(a, "state") == 4 && Field<string>(a, "endReason") == "hero-drop" && AutoWorld.Cleanups == 1, "hero HP drop cleans at first observed tick");
        while (AutoWorld.Requests < 2 && t < 40) { t += 0.25; a.TickAt(t); }
        Check(AutoWorld.Requests == 2 && Markers("invalid", 1) == 1, "stable hero after cleanup advances to round 2");
        AutoWorld.FireSpawn(AutoWorld.NewBoss());
        // Let round 2 time out, then drop again during quarantine.
        while (Field<int>(a, "state") == 3 && t < 80) { t += 0.25; a.TickAt(t); }
        while (Field<int>(a, "state") == 4 && t < 90) { t += 0.25; a.TickAt(t); }
        Check(Field<int>(a, "state") == 5, "round 2 enters quarantine");
        t += 0.25; AutoWorld.Hero.AbilitySystemComponent.hp = 85f; a.TickAt(t);
        Check(Field<int>(a, "state") == 7 && Field<string>(a, "endReason") == "post-audit-drop" && Markers("halt", 2) == 1, "late post-cleanup drop halts before next round");
        while (t < 120) { t += 0.25; a.TickAt(t); }
        Check(AutoWorld.Requests == 2, "halted session never starts a third round");

        // 6. A target that survives cleanup is not followed by another round and is retried.
        a = ReachRequest(); t = AutoWorld.Now;
        var sticky = AutoWorld.NewBoss(); sticky.Sticky = true; AutoWorld.FireSpawn(sticky);
        while (Markers("valid") == 0 && t < 40) { t += 0.25; a.TickAt(t); }
        Check(Markers("valid") == 1 && Field<string>(a, "endReason") == "cleanup-still-valid" && Field<int>(a, "state") == 7, "valid audit halts and retries exact actor");
        Check(AutoWorld.Cleanups >= 2 && AutoWorld.Requests == 1, "valid audit does not arm another round");
        sticky.Alive = false;

        // 7. Spawn timeout halts; a late callback is cleaned and never resumed.
        a = ReachRequest(); t = AutoWorld.Now;
        while (Field<int>(a, "state") == 2 && t < 20) { t += 0.25; a.TickAt(t); }
        Check(Field<int>(a, "state") == 7 && Field<string>(a, "endReason") == "spawn-timeout-8s" && Markers("fail") == 1, "spawn timeout halts without cleanup claim");
        var late = AutoWorld.NewBoss(); var ticket = AutoWorld.LastTicket;
        ticket.OnPostConstruct.Invoke(late); ticket.OnPostSpawn.Invoke(late);
        Check(!late.Alive && AutoWorld.Requests == 1 && Field<int>(a, "state") == 7, "late spawn after timeout is torn down and not resumed");
        for (; t < 40; t += 0.25) a.TickAt(t);
        Check(AutoWorld.Requests == 1 && Markers("end") == 0, "late spawn does not emit a normal round end");

        // 8. Death message is independent from sampled HP; pending death waits for callback.
        a = ReachRequest(); t = AutoWorld.Now;
        AutoWorld.FireDeath();
        Check(Field<int>(a, "state") == 2 && Field<string>(a, "pendingStop") == "pending-death", "death while spawning defers cleanup until callback");
        var deathBoss = AutoWorld.NewBoss(); AutoWorld.FireSpawn(deathBoss);
        Check(Field<int>(a, "state") == 4 && Field<string>(a, "endReason") == "pending-death" && !deathBoss.Alive && AutoWorld.Cleanups == 1, "pending death cleans after spawn callback");

        a = ReachRequest(); t = AutoWorld.Now;
        AutoWorld.FireSpawn(AutoWorld.NewBoss());
        AutoWorld.FireDeath();
        Check(Field<int>(a, "state") == 4 && Field<string>(a, "endReason") == "hero-death" && AutoWorld.Cleanups == 1, "death during observation cleans once");

        // 9. Hero below half of the session baseline is never armed again.
        a = ReachRequest(); t = AutoWorld.Now;
        AutoWorld.FireSpawn(AutoWorld.NewBoss());
        AutoWorld.Now = t + 0.25; AutoWorld.Hero.AbilitySystemComponent.hp = 49f; a.TickAt(t + 0.25);
        double auditLimit = t + 10;
        while (Field<int>(a, "state") == 4 && t < auditLimit) { t += 0.25; a.TickAt(t); }
        Check(Field<string>(a, "endReason") == "hero-hp-low" && Field<int>(a, "state") == 7 && AutoWorld.Requests == 1, "below-half hero HP is refused for next round");

        // 10. Manual stop and explicit restart from a terminal session.
        a = Fresh(); t = 0;
        for (; t <= 0.75; t += 0.25) a.TickAt(t);
        a.OnButtonPressed("BossStop");
        Check(Field<int>(a, "state") == 7 && Markers("halt") == 1 && AutoWorld.Requests == 0, "manual stop during detection halts without spawn");
        a.OnButtonPressed("BossRestart");
        for (; AutoWorld.Requests == 0 && t < 10; t += 0.25) a.TickAt(t);
        Check(AutoWorld.Requests == 1 && Field<int>(a, "state") == 2 && Markers("ready", 1) == 1, "explicit restart starts a fresh session");

        a = ReachRequest(); t = AutoWorld.Now;
        var stopBoss = AutoWorld.NewBoss(); AutoWorld.FireSpawn(stopBoss);
        a.OnButtonPressed("BossStop");
        Check(Field<int>(a, "state") == 4 && Field<string>(a, "endReason") == "manual-stop" && !stopBoss.Alive, "manual stop during observation cleans immediately");

        // 11. Existing numerical evidence rules still hold through the real path.
        a = ReachRequest(); t = AutoWorld.Now;
        var numeric = AutoWorld.NewBoss(); numeric.AbilitySystemComponent.lookup = false; numeric.Hostile = false;
        AutoWorld.FireSpawn(numeric);
        Check(Field<float>(a, "lastEnemyHealth") == -1f && Field<string>(a, "targetText") == "YES" && Field<string>(a, "hostileText") == "NO", "missing lookup does not hide negative hostility evidence");
        Check(Field<string>(a, "bossRead").Contains("try=N") && Field<string>(a, "bossRead").Contains("old=0"), "legacy zero is diagnostic only");
        AutoWorld.Hero.AbilitySystemComponent.ok = false;
        t += 0.25; a.TickAt(t);
        Check(Field<float>(a, "lastEnemyHealth") == -1f && Field<string>(a, "targetText") == "YES", "invalid HP never becomes zero or death");

        a = ReachRequest(); t = AutoWorld.Now;
        AutoWorld.FireSpawn(AutoWorld.NewBoss());
        AutoWorld.Hero.AbilitySystemComponent.hp = 97.6f; a.TickAt(t+0.25);
        AutoWorld.Hero.AbilitySystemComponent.hp = 95f; a.TickAt(t+0.5);
        AutoWorld.Hero.AbilitySystemComponent.hp = 100f; a.TickAt(t+0.75); a.TickAt(t+1.0); a.TickAt(t+1.25);
        Check(Field<int>(a,"dropMs")==250 && Field<float>(a,"dropTo")==95f, "first decline timestamp and HP retained");
        Check(Field<string>(a,"endReason")=="post-audit-drop" && AutoWorld.Requests==1 && Markers("invalid")==1, "recovered transient decline blocks repeat after audit");
        a = ReachRequest(); t = AutoWorld.Now;
        AutoWorld.FireSpawn(AutoWorld.NewBoss());
        AutoWorld.Hero.AbilitySystemComponent.hp = 90f; a.TickAt(t+0.25);
        AutoWorld.Hero.AbilitySystemComponent.ok = false; a.TickAt(t+0.5);
        AutoWorld.Hero.AbilitySystemComponent.ok = true; a.TickAt(t+1.25);
        Check(Field<string>(a,"endReason")=="audit-sample-gap" && AutoWorld.Requests==1, "invalid audit sample blocks repeat");
        Check(AutoWorld.AllExports.Any(s=>s.Contains("_pre_0_0.png")), "empty effect baseline");
        Check(AutoWorld.AllExports.Any(s=>s.Contains("_end_1_0_GE~Dot.png")), "new effect exported on end");
        Check(AutoWorld.AllExports.Any(s=>s.Contains("_drop_1_0_GE~Dot.png")), "persistent effect detected on drop");
        a = ReachRequest(); t = AutoWorld.Now;
        AutoWorld.FireSpawn(AutoWorld.NewBoss());
        AutoWorld.Hero.AbilitySystemComponent.hp=96f; a.TickAt(t+0.25);
        AutoWorld.Hero.AbilitySystemComponent.hp=93f; a.TickAt(t+0.50); a.TickAt(t+1.25);
        Check(Field<string>(a,"endReason")=="post-audit-drop" && Markers("invalid")==1, "persistent status case");
        Console.WriteLine("AUTO017 PASS");
        foreach (var marker in AutoWorld.AllExports) Console.WriteLine("MARKER " + marker);
        return "ok";
    }
}
'@
$code = $stubs + "`n" + $src + "`n" + $tail
Add-Type -TypeDefinition $code
$saved = Join-Path $env:TEMP ("rgp017-auto-" + [guid]::NewGuid().ToString('N'))
$logs = Join-Path $saved 'Logs'
[IO.Directory]::CreateDirectory($logs) | Out-Null
$env:RGP017_TEST_SAVED = $saved + '\'
try { [AutoCheck]::Run() }
finally { Remove-Item -LiteralPath $saved -Recurse -Force -ErrorAction SilentlyContinue }




