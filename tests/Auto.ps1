$ErrorActionPreference='Stop'
$src=Get-Content "$PSScriptRoot/../probes/RiftBossProbe-0.1.4/ModActor.cs" -Raw
$methods=$src.Substring($src.IndexOf('    string HpText'),$src.IndexOf('    string TagFor')-$src.IndexOf('    string HpText'))
$finish=$src.Substring($src.IndexOf('    void FinishObservation'),$src.IndexOf('    void FailProbe')-$src.IndexOf('    void FinishObservation'))
$death=$src.Substring($src.IndexOf('    void OnPlayerDied'),$src.IndexOf('    void StopDeathListener')-$src.IndexOf('    void OnPlayerDied'))
$start=$src.IndexOf('        if (state != Observing) return;', $src.IndexOf('public override void ReceiveTick'))
$tick=$src.Substring($start,$src.IndexOf('    protected override void ReceiveEndPlay')-$start)
$pre=$src.Substring($src.IndexOf('    string runKey'),$src.IndexOf('    bool ExportMarker')-$src.IndexOf('    string runKey'))
$pre+=$src.Substring($src.IndexOf('    void Preflight'),$src.IndexOf('    void BeginRequest')-$src.IndexOf('    void Preflight'))
$begin=$src.IndexOf('        if (pendingStop != "")')
$callback=$src.Substring($begin,$src.IndexOf('        Say("B="')-$begin)
$code=@"
using System;
public class AutoCheck {
 class FGameplayAttribute {}
 class Asc {
 public bool lookup=true, ok=true;
 public float hp=1200;
 public float GetGameplayAttributeValue(FGameplayAttribute a,out bool found){found=ok;return hp;}
 }
 class AActor {}
 class ABaseCharacter:AActor {
 public Asc AbilitySystemComponent=new Asc();
 public bool hostile=true;
 public bool IsTargetable()=>true;
 public bool IsHostileTowards(ABaseCharacter h)=>hostile;
 }
 class World {public static double RealTime(AutoCheck p)=>1;public static object PlayerController(AutoCheck p)=>p;public static ABaseCharacter Player(AutoCheck p)=>p.heroUnit;}
 class UKismetStringLibrary {
 public static string Conv_IntToStringExtra(int x)=>x.ToString();
 public static string Conv_DoubleToString(double x)=>x.ToString();
 public static string Conv_IntToString(int x)=>x.ToString();}
 class USWCoreGASUtil {public static bool TryGetAttributeSlow(Asc a,string name,out FGameplayAttribute attr){attr=new FGameplayAttribute();return a.lookup && name=="Health";}}
 class UKismetSystemLibrary {public static bool IsStandalone(AutoCheck p)=>p.offline;public static bool IsSplitScreen(AutoCheck p)=>p.split;public static bool IsValid(object x)=>x!=null;public static string GetClassDisplayName(object x)=>"MockASC";}
 class UGameplayStatics {public static object GetObjectClass(object x)=>x;}
 float LegacyHealth(ABaseCharacter unit)=>0;
 void UpdateHud(){}
 void Say(string msg,float duration){}
 ABaseCharacter enemy=new ABaseCharacter(),heroUnit=new ABaseCharacter();
 string selectedTag="test";
 string elapsed,stateText,targetText,hostileText,resultText,bossRead,heroRead;
 float lastEnemyHealth=-1,lastHeroHealth=-1,previousHeroHealth=-1;
 bool sawHealthy=false,heroSampleSeen,sawHeroDamage;
 $methods
 $pre
 bool offline=true,split=false,canWrite=true;
 int requests=0;
 const int WaitingForPlayer=1,SpawnRequest=2;
 void FailProbe(string cause){endReason=cause;state=Failed;}
 void BeginRequest(double now){requests++;state=SpawnRequest;}
 bool ExportMarker(string phase){return canWrite;}
 void Callback(){state=Observing;
 $callback
 }
 void Arm(){
 state=WaitingForPlayer; readyAt=3; ResetStats();heroUnit.AbilitySystemComponent.hp=100;
 runKey="12345678123456781234567812345678";
 }
 void RunPre(){for(int i=0;i<=12 && state==WaitingForPlayer;i++)Preflight(i*0.25);}

 const int Observing=3,Finished=4,Failed=5;
 int state=Observing,cleanedCount;
 bool stopped=false;
 double nextPoll=0,spawnedAt=0,observeDeadline=5,PollSeconds=0.25;
 class UAsyncAction_ListenForGameplayMessage {}
 class FGameplayTag {}
 void StopDeathListener(){}
 int CleanupTrackedTarget(){cleanedCount++;return 1;}
 $finish
 $death
 void Tick(double now){
 $tick
 void Scenario(){
 ResetStats();subject=heroUnit;heroUnit.AbilitySystemComponent.hp=100;Sample(0);
 }
 string report="";
 void Check(bool pass,string name){if(!pass)throw new Exception(name);report+="PASS "+name+Environment.NewLine;}
 public static string Run()=>new AutoCheck().Test();
 string Test(){
 ResetStats();
 var a=enemy.AbilitySystemComponent;
 var b=heroUnit.AbilitySystemComponent;
 b.hp=100; a.lookup=false; Sample(0);
 Check(lastEnemyHealth==-1 && targetText=="YES" && hostileText=="YES" && bossRead.Contains("try=N") && lastHeroHealth==100,"missing lookup independent of hostility");
 a.lookup=true; Sample(3.5);
 Check(sawHealthy && lastEnemyHealth==1200 && bossRead.Contains("old=0") && stateText.Contains("BASELINE"),"legacy zero ignored");
 a.ok=false; enemy.hostile=false; b.ok=false; Sample(5);
 Check(lastEnemyHealth==-1 && hostileText=="NO" && bossRead.Contains("found=N") && stateText.Contains("BASELINE"),"found false after valid");
 b.ok=true;b.hp=70;a.ok=true;a.hp=0; Sample(6);
 Check(lastEnemyHealth==0 && !sawHeroDamage,"valid zero and gap in samples");
 b.hp=65; Sample(7);
 Check(sawHeroDamage && resultText.Contains("70 -> 65"),"consecutive HP decline");
 enemy.AbilitySystemComponent=null; Sample(8);
 Check(bossRead=="no ASC" && targetText=="YES","missing ASC");
 heroUnit=null;enemy=null;Sample(9);
 Check(heroRead=="no character" && hostileText=="?" && targetText=="?","missing actors");
 saved=Summary("hero-death",1);
 Check(saved.Contains("1200 / 0 / 0") && saved.Contains("100 / 65 / 65"),"first minimum and last valid HP after invalid samples");
 Check(saved.Contains("TARGETABLE YES   HOSTILE YES"),"positive evidence survives late no and unknown");
 Check(saved.Contains("70 -> 65") && saved.Contains("hero-death"),"death event preserves drop");
 ResetStats();
 Check(saved.Contains("70 -> 65") && frames==0 && firstDrop=="-","review survives reset");
 Record(-1,-1);
 Check(Summary("manual-clear",0).Contains("? / ? / ?") && bCount==0 && hCount==0,"invalid not zero");
 hostileText="NO";Record(0,0);hostileText="?";Record(25,20);
 Check(hostileEver=="NO" && targetEver=="?" && bLow==0 && hLow==0 && hLast==20,"no vs unknown, real zero and recovery");
 var x=new AutoCheck();x.Scenario();x.Tick(3.5);
 Check(x.cleanedCount==0,"no early timeout");
 x.Tick(5);x.Tick(6);
 Check(x.cleanedCount==1 && x.saved.Contains("timeout"),"timeout once");
 x=new AutoCheck();x.Scenario();x.heroUnit.AbilitySystemComponent.hp=40;x.Tick(0.25);x.OnPlayerDied(null,null);
 Check(x.cleanedCount==1 && x.saved.Contains("100 -> 40") && x.saved.Contains("hero-drop"),"drop then late death no duplicate");
 x=new AutoCheck();x.Scenario();x.OnPlayerDied(null,null);x.Tick(5);
 Check(x.cleanedCount==1 && x.saved.Contains("hero-death") && x.saved.Contains("100 / 100 / 100"),"death before poll does not fabricate zero");
 x=new AutoCheck();x.Scenario();x.enemy=null;x.Tick(1);
 Check(x.saved.Contains("invalid-after-health") && !x.saved.Contains("death"),"invalid is not death");
 x=new AutoCheck();x.Arm();x.offline=false;x.RunPre();Check(x.requests==0 && x.endReason=="not-offline","nonstandalone blocked");
 x=new AutoCheck();x.Arm();x.split=true;x.RunPre();Check(x.requests==0 && x.endReason=="not-offline","split screen blocked");
 x=new AutoCheck();x.Arm();x.heroUnit.AbilitySystemComponent.ok=false;x.RunPre();Check(x.requests==0 && x.endReason=="hero-hp-invalid","invalid HP blocked");
 x=new AutoCheck();x.Arm();x.Preflight(0);x.heroUnit.AbilitySystemComponent.hp=98;x.Preflight(0.25);Check(x.requests==0 && x.endReason=="unsafe-drop","unsafe preflight blocked");
 x=new AutoCheck();x.Arm();x.canWrite=false;x.RunPre();Check(x.requests==0 && x.endReason=="no-export","export failure blocked");
 x=new AutoCheck();x.Arm();x.dryRun=true;x.RunPre();Check(x.requests==0 && x.endReason=="self-check","dry run");
 x=new AutoCheck();x.Arm();x.RunPre();Check(x.requests==1 && x.checks==13,"one request after preflight");
 x.OnPlayerDied(null,null);x.Callback();Check(x.cleanedCount==1 && x.endReason=="pending-death","death while pending");
 x=new AutoCheck();x.Arm();x.RunPre();x.Callback();x.heroUnit.AbilitySystemComponent.hp=75;x.Tick(3.25);
 Check(x.endReason=="hero-drop" && x.issuedCount==1 && x.auditPending,"automatic observation and audit queued");
 report+=x.Marker("end")+Environment.NewLine+x.Marker("invalid")+Environment.NewLine;
 return report;
 }
}
"@
Add-Type -TypeDefinition $code
[AutoCheck]::Run()




