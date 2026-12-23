using NeoRune;
using UE.CoreUObject;
using UE.Engine;
using UE.Dungeons;
using UE.GameplayTags;
using UE.WorldTiles;
using UE.WorldTeleportation;
using UE.WorldStateSystem;
using UE.SWCoreTypes;
using UE.QuestsFeature;
using UE.QuestTypes;
namespace RiftDoorProbe;

public class ModActor : AActor
{
    double next;
    int stable;
    int index;
    string key = "";
    string level = "";
    bool finished;
    string Num(int n) { return UKismetStringLibrary.Conv_IntToString(n); }
    string Flag(bool value) { return value ? "1" : "0"; }
    string Token(string s, int limit)
    {
        string text = "";
        int length = UKismetStringLibrary.Len(s);
        for (int i = 0; i < length && i < limit; i++)
        {
            int c = UKismetStringLibrary.GetCharacterAsNumber(s, i);
            if ((c >= 65 && c <= 90) || (c >= 97 && c <= 122) || (c >= 48 && c <= 57) || c == 46 || c == 45)
                text += UKismetStringLibrary.GetSubstring(s, i, 1);
            else if (c == 95) text += "~";
            else text += "!";
        }
        if (length > limit) text += "+";
        return text == "" ? "NA" : text;
    }

    bool Write(string record)
    {
        string dir = UKismetSystemLibrary.GetProjectSavedDirectory() + "Logs";
        string file = "RGD010_" + key + "_" + record + ".png";
        if (!UBlueprintPathsLibrary.DirectoryExists(dir) || UBlueprintPathsLibrary.FileExists(dir + "/" + file)) return false;
        var blank = UKismetRenderingLibrary.CreateRenderTarget2D(this,2,2,ETextureRenderTargetFormat.RTF_RGBA8,
            new FLinearColor { A = 1f }, false,false);
        if (blank == null) return false;
        UKismetRenderingLibrary.ExportRenderTarget(this,blank,dir,file);
        UKismetRenderingLibrary.ReleaseRenderTarget2D(blank);
        return UBlueprintPathsLibrary.FileExists(dir + "/" + file);
    }

    protected override void ReceiveBeginPlay()
    {
        key = UKismetGuidLibrary.Conv_GuidToString(UKismetGuidLibrary.NewGuid());
    }

    public override void ReceiveTick(float deltaSeconds)
    {
        if (finished) return;
        double now = World.RealTime(this);
        if (now < next) return;
        next = now + 0.5;
        if (!UKismetSystemLibrary.IsStandalone(this) || UKismetSystemLibrary.IsSplitScreen(this)) { stable = 0; return; }
        var ws = USubsystemBlueprintLibrary.GetWorldSubsystem(this, Unreal.ClassOf<UWorldStateSubsystem>()) as UWorldStateSubsystem;
        var hero = World.Player(this);
        string current = World.LevelName(this);
        if (ws == null || ws.GetCurrentState() != EWorldState.InGame || hero == null || World.PlayerController(this) == null ||
            string.IsNullOrEmpty(current) || current.StartsWith("Menu")) { stable = 0; return; }
        if (level != current) { level = current; stable = 0; }
        stable++;
        if (stable < 5) return;
        finished = true;
        var raw = World.FindAll(this, Unreal.ClassOf<ATeleportActor>());
        if (raw == null) { Write("error_null"); return; }
        var runner = UQuestUtil.GetQuestRunner(this,false);
        int active = -1;
        if (runner != null)
        {
            var quests = runner.GetActiveQuests();
            if (quests != null) active = quests.Count;
        }
        var pos = hero.K2_GetActorLocation();
        if (!Write("scene_" + Token(level,58) + "_" + Num(raw.Count) + "_" + Num(active) + "_" + Num((int)pos.X) + "_" + Num((int)pos.Y) + "_" + Num((int)pos.Z))) return;
        for(int i=0;i<raw.Count && i<24;i++)
        {
            var door = raw[i] as ATeleportActor;
            if (door == null || !UKismetSystemLibrary.IsValid(door)) continue;
            var dst = door.Destination;
            var p = door.K2_GetActorLocation();
            string row = "door_" + Num(i) + "_" + Flag(dst.IsActive) + Flag(dst.IsLocked) + Flag(dst.IsWeeklyTrialsLocked);
            row += "_" + Token(UKismetStringLibrary.Conv_NameToString(dst.Point.Level),38);
            row += "_" + Token(UBlueprintGameplayTagLibrary.GetDebugStringFromGameplayTag(door.DoorwayClusterGameplayTag),32);
            row += "_" + Num((int)p.X) + "_" + Num((int)p.Y) + "_" + Num((int)p.Z);
            if (!Write(row)) return;
            index++;
        }
        Write("done_" + Num(index));
    }
}
