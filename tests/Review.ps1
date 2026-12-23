$ErrorActionPreference='Stop'
$src=Get-Content "$PSScriptRoot/../probes/RiftBossProbe-0.1.3/ModActor.cs" -Raw
$methods=$src.Substring($src.IndexOf('    string HpText'),$src.IndexOf('    string TagFor')-$src.IndexOf('    string HpText'))
$finish=$src.Substring($src.IndexOf('    void FinishObservation'),$src.IndexOf('    void FailProbe')-$src.IndexOf('    void FinishObservation'))
$death=$src.Substring($src.IndexOf('    void OnPlayerDied'),$src.IndexOf('    void StopDeathListener')-$src.IndexOf('    void OnPlayerDied'))
$start=$src.IndexOf('        if (state != Observing) return;', $src.IndexOf('public override void ReceiveTick'))
$tick=$src.Substring($start,$src.IndexOf('    protected override void ReceiveEndPlay')-$start)
$code=@"
using System;
public class EndCheck {
 class FGameplayAttribute {}
 class Asc {
 public bool lookup=true, ok=true;
 public float hp=1200;
 public float GetGameplayAttributeValue(FGameplayAttribute a,out bool found){found=ok;return hp;}
 }
 class ABaseCharacter {
 public Asc AbilitySystemComponent=new Asc();
 public bool hostile=true;
 public bool IsTargetable()=>true;
 public bool IsHostileTowards(ABaseCharacter h)=>hostile;
 }
 class World {public static ABaseCharacter Player(EndCheck p)=>p.heroUnit;}
 class UKismetStringLibrary {
 public static string Conv_IntToStringExtra(int x)=>x.ToString();
 public static string Conv_DoubleToString(double x)=>x.ToString();
 public static string Conv_IntToString(int x)=>x.ToString();}
 class USWCoreGASUtil {public static bool TryGetAttributeSlow(Asc a,string name,out FGameplayAttribute attr){attr=new FGameplayAttribute();return a.lookup && name=="Health";}}
 class UKismetSystemLibrary {public static bool IsValid(object x)=>x!=null;public static string GetClassDisplayName(object x)=>"MockASC";}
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
 ResetStats();heroUnit.AbilitySystemComponent.hp=100;Sample(0);
 }
 string report="";
 void Check(bool pass,string name){if(!pass)throw new Exception(name);report+="PASS "+name+Environment.NewLine;}
 public static string Run()=>new EndCheck().Test();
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
 saved=Summary("hero death event",1);
 Check(saved.Contains("1200 / 0 / 0") && saved.Contains("100 / 65 / 65"),"first minimum and last valid HP after invalid samples");
 Check(saved.Contains("TARGETABLE YES   HOSTILE YES"),"positive evidence survives late no and unknown");
 Check(saved.Contains("70 -> 65") && saved.Contains("hero death event"),"death event preserves drop");
 ResetStats();
 Check(saved.Contains("70 -> 65") && frames==0 && firstDrop=="-","review survives reset");
 Record(-1,-1);
 Check(Summary("manual-clear",0).Contains("? / ? / ?") && bCount==0 && hCount==0,"invalid not zero");
 hostileText="NO";Record(0,0);hostileText="?";Record(25,20);
 Check(hostileEver=="NO" && targetEver=="?" && bLow==0 && hLow==0 && hLast==20,"no vs unknown, real zero and recovery");
 var x=new EndCheck();x.Scenario();x.Tick(3.5);
 Check(x.cleanedCount==0,"no early timeout");
 x.Tick(5);x.Tick(6);
 Check(x.cleanedCount==1 && x.saved.Contains("5s limit"),"timeout once");
 x=new EndCheck();x.Scenario();x.heroUnit.AbilitySystemComponent.hp=40;x.Tick(0.25);x.OnPlayerDied(null,null);
 Check(x.cleanedCount==1 && x.saved.Contains("100 -> 40") && x.saved.Contains("hero HP drop"),"drop then late death no duplicate");
 x=new EndCheck();x.Scenario();x.OnPlayerDied(null,null);x.Tick(5);
 Check(x.cleanedCount==1 && x.saved.Contains("hero death event") && x.saved.Contains("100 / 100 / 100"),"death before poll does not fabricate zero");
 x=new EndCheck();x.Scenario();x.enemy=null;x.Tick(1);
 Check(x.saved.Contains("invalid-after-health") && !x.saved.Contains("death"),"invalid is not death");
 return report;
 }
}
"@
Add-Type -TypeDefinition $code
[EndCheck]::Run()


