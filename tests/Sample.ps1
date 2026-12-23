$ErrorActionPreference='Stop'
$src=Get-Content "$PSScriptRoot/../probes/RiftBossProbe-0.1.2/ModActor.cs" -Raw
$methods=$src.Substring($src.IndexOf('    string HpText'),$src.IndexOf('    string TagFor')-$src.IndexOf('    string HpText'))
$code=@"
using System;
public class ProbeCheck {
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
 class World {public static ABaseCharacter Player(ProbeCheck p)=>p.heroUnit;}
 class UKismetStringLibrary {
 public static string Conv_DoubleToString(double x)=>x.ToString();
 public static string Conv_IntToString(int x)=>x.ToString();}
 class USWCoreGASUtil {public static bool TryGetAttributeSlow(Asc a,string name,out FGameplayAttribute attr){attr=new FGameplayAttribute();return a.lookup && name=="Health";}}
 class UKismetSystemLibrary {public static bool IsValid(object x)=>x!=null;public static string GetClassDisplayName(object x)=>"MockASC";}
 class UGameplayStatics {public static object GetObjectClass(object x)=>x;}
 float LegacyHealth(ABaseCharacter unit)=>0;
 void UpdateHud(){}
 void Say(string msg,float duration){}
 ABaseCharacter enemy=new ABaseCharacter(),heroUnit=new ABaseCharacter();
 string elapsed,stateText,targetText,hostileText,resultText,bossRead,heroRead;
 float lastEnemyHealth=-1,lastHeroHealth=-1,previousHeroHealth=-1;
 bool sawHealthy=false,heroSampleSeen,sawHeroDamage;
 $methods
 string report="";
 void Check(bool pass,string name){if(!pass)throw new Exception(name);report+="PASS "+name+Environment.NewLine;}
 public static string Run()=>new ProbeCheck().Test();
 string Test(){
 var a=enemy.AbilitySystemComponent;
 var b=heroUnit.AbilitySystemComponent;
 b.hp=100; a.lookup=false; Sample(0);
 Check(lastEnemyHealth==-1 && targetText=="YES" && hostileText=="YES" && bossRead.Contains("try=N") && lastHeroHealth==100,"missing lookup independent of hostility");
 a.lookup=true; Sample(3.5);
 Check(sawHealthy && lastEnemyHealth==1200 && bossRead.Contains("old=0") && stateText.Contains("BASELINE"),"legacy zero ignored");
 a.ok=false; enemy.hostile=false; b.ok=false; Sample(5);
 Check(lastEnemyHealth==-1 && hostileText=="NO" && bossRead.Contains("found=N") && stateText.Contains("OBSERVE"),"found false after valid");
 b.ok=true;b.hp=70;a.ok=true;a.hp=0; Sample(6);
 Check(lastEnemyHealth==0 && !sawHeroDamage,"valid zero and gap in samples");
 b.hp=65; Sample(7);
 Check(sawHeroDamage && resultText.Contains("70 -> 65"),"consecutive HP decline");
 enemy.AbilitySystemComponent=null; Sample(8);
 Check(bossRead=="no ASC" && targetText=="YES","missing ASC");
 heroUnit=null;enemy=null;Sample(9);
 Check(heroRead=="no character" && hostileText=="?" && targetText=="?","missing actors");
 return report;
 }
}
"@
Add-Type -TypeDefinition $code
[ProbeCheck]::Run()
