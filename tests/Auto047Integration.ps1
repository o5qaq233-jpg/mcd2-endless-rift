$ErrorActionPreference = 'Stop'
# 0.4.7 完整 8 房端到端集成测试：复用 Auto046 经过验证的 UE/NeoRune 桩并增量注入 0.4.7 新绑定桩，
# 全量编译 probes/RiftBossProbe-0.4.7/*.cs 跑通：
#   Scenario A: 完整 8 房（普通+风险双路线、008 掉落/召唤物/延迟隔离 + 独立碎片结算 + 保留消耗品 + 主世界对照怪/拾取物零干预、029 差异组合与零违规、030 R8 SupremeEvoker + 玩家宠物 Wolf/IronGolem 安全存活 + 单次结算）
#   Scenario B: R8 SupremeEvoker 原生生成失败 -> 降级 SW.Mob.Witch.Type3（绝不计 TargetBossPassed，导出 boss-fallback 与 rift-run-complete-r8-fallback）
#   Scenario C: R8 SupremeEvoker 生成 8s 超时 -> ExpireWave 自动降级 SW.Mob.Witch.Type3（延长 spawnCutoff 不软锁、锁定 fb1_tpass0）
#   Scenario D: invalid-mob-tag 失败安全回退主世界（与原生失败清晰分流，零污染主世界基线）

$auto046Raw = Get-Content -LiteralPath "$PSScriptRoot/Auto046.ps1" -Raw -Encoding UTF8
$stubStart = $auto046Raw.IndexOf('$stubs = @''')
$stubEnd = $auto046Raw.IndexOf("'@`r`n`r`n`$tail = @'")
if ($stubEnd -lt 0) { $stubEnd = $auto046Raw.IndexOf("'@`n`n`$tail = @'") }
if ($stubStart -lt 0 -or $stubEnd -lt 0) { throw "Cannot extract stubs from Auto046.ps1" }
$stubs = $auto046Raw.Substring($stubStart + 11, $stubEnd - ($stubStart + 11))

$stubs = $stubs -replace 'public class UActorComponent : UObject \{ public bool bCanEverAffectNavigation; \}', @'
public class UActorComponent : UObject
{
    public bool bCanEverAffectNavigation;
    public bool Alive = true;
    public bool Active = true;
    public void Deactivate() { Active = false; }
    public void K2_DestroyComponent(UObject o) { Alive = false; }
}
public class ULootDropComponent : UActorComponent
{
    public bool TornDown;
    public void TearDownComponent() { TornDown = true; }
}
public class UWalkPickupComponent : UActorComponent
{
    public bool PullInItem = true;
    public float CollisionDistance = 120f;
    public bool AllowPickupWhenDead;
    public APlayerCharacter TargetPlayer;
    public void ResetPickup() {}
}
public class UPickupItemComponent : UActorComponent {}
public class ALootActor : AActor {}
public class UGA_DropItem : UGameplayAbility {}
public struct FGameplayAbilityActivationInfo { public int Mode; }
public static class USWTypeComponent
{
    public static FGameplayTag GetTypeTagFromActor(AActor target, bool evenIfStale)
    {
        return GameUI.Tag(target != null ? (target.TypeTagStr ?? "") : "");
    }
}
'@

$stubs = $stubs -replace 'public struct FGameplayAbilitySpecStub \{ public FGameplayAbilitySpecHandle Handle; public UGameplayAbility Ability; public int Level; public int InputID; public int ActiveCount; public FGameplayTagContainerStub DynamicAbilityTags; \}',
    'public struct FGameplayAbilitySpecStub { public FGameplayAbilitySpecHandle Handle; public UGameplayAbility Ability; public FGameplayAbilityActivationInfo ActivationInfo; public int Level; public int InputID; public byte ActiveCount; public FGameplayTagContainerStub DynamicAbilityTags; }'

$stubs = $stubs -replace 'public string Name = "";', "public string Name = `"`";`n    public string TypeTagStr = `"`";`n    public string ClassDisplayName = `"`";"

$stubs = $stubs -replace 'var asc = value as USWAbilitySystemComponent; if \(asc != null\) return asc.Alive;',
    "var asc = value as USWAbilitySystemComponent; if (asc != null) return asc.Alive;`n        var comp = value as UActorComponent; if (comp != null) return comp.Alive;"

$stubs = $stubs -replace 'public object GetComponentByClass\(Type cls\)\r?\n    \{\r?\n        if \(cls == typeof\(UAIStateComponent\)\)\r?\n        \{\r?\n            var ch = this as ABaseCharacter;\r?\n            return ch != null \? ch.AiStateComp : null;\r?\n        \}\r?\n        return ReferenceEquals\(this, AutoWorld.Hero\) \? \(AutoWorld.HeroEic \? new UEnhancedInputComponent\(\) : null\) : \(AutoWorld.PcEic \? new UEnhancedInputComponent\(\) : null\);\r?\n    \}', @'
public object GetComponentByClass(Type cls)
    {
        if (cls == typeof(UAIStateComponent))
        {
            var ch = this as ABaseCharacter;
            return ch != null ? ch.AiStateComp : null;
        }
        var found = AddedComponents.FirstOrDefault(c => c != null && c.Alive && cls.IsAssignableFrom(c.GetType()));
        if (found != null) return found;
        if (cls == typeof(UEnhancedInputComponent))
            return ReferenceEquals(this, AutoWorld.Hero) ? (AutoWorld.HeroEic ? new UEnhancedInputComponent() : null) : (AutoWorld.PcEic ? new UEnhancedInputComponent() : null);
        return null;
    }
'@

$stubs = $stubs -replace 'public bool TryActivateAbility\(FGameplayAbilitySpecHandle h, bool remote\)', @'
public List<int> ClearedAbilities = new List<int>();
    public List<int> CancelledAbilities = new List<int>();
    public void ClearAbility(FGameplayAbilitySpecHandle h) { ClearedAbilities.Add(h.Handle); ActivatableAbilities.Items.RemoveAll(s => s.Handle.Handle == h.Handle); }
    public void ServerCancelAbility(FGameplayAbilitySpecHandle h, FGameplayAbilityActivationInfo info) { CancelledAbilities.Add(h.Handle); }
    public bool TryActivateAbility(FGameplayAbilitySpecHandle h, bool remote)
'@

$stubs = $stubs -replace 'public static string GetClassDisplayName\(object value\) \{ return object.Equals\(value,typeof\(DummyEffect\)\)\?"GE_Dot":"MockASC"; \}', @'
public static string GetClassDisplayName(object value)
    {
        if (object.Equals(value, typeof(DummyEffect))) return "GE_Dot";
        var s = value as string; if (!string.IsNullOrEmpty(s)) return s;
        var t = value as Type; return t != null ? t.Name : "MockObj";
    }
'@

$stubs = $stubs -replace 'public static Type GetObjectClass\(object o\) \{ return o != null \? o.GetType\(\) : typeof\(object\); \}', @'
public static object GetObjectClass(object o)
    {
        var a = o as AActor;
        if (a != null && !string.IsNullOrEmpty(a.ClassDisplayName)) return a.ClassDisplayName;
        var g = o as UGameplayAbility;
        if (g != null && !string.IsNullOrEmpty(g.Name)) return g.Name;
        return o != null ? o.GetType() : typeof(object);
    }
'@

$stubs = $stubs -replace 'var foe = NewBoss\(startMax, "Foe_" \+ req.Tag.Replace\("\.", "_"\)\);', @'
var foe = NewBoss(startMax, "Foe_" + req.Tag.Replace(".", "_"));
            foe.TypeTagStr = req.Tag;
            foe.ClassDisplayName = req.Tag == "SW.Mob.SupremeEvoker" ? "BP_Illager_SupremeEvoker_C" : (req.Tag == "SW.Mob.Witch.Type3" ? "BP_Witch_SoulStated_C" : "BP_" + req.Tag.Replace(".", "_") + "_C");
            foe.AddedComponents.Add(new ULootDropComponent());
            foe.AbilitySystemComponent.ActivatableAbilities.Items.Add(new FGameplayAbilitySpecStub
            {
                Handle = new FGameplayAbilitySpecHandle { Handle = 501 },
                Ability = new UGA_DropItem { Name = "GA_DropItem" },
                DynamicAbilityTags = new FGameplayTagContainerStub()
            });
'@

$stubs = $stubs -replace 'public class UNiagaraComponent : UObject \{\}', 'public class UNiagaraComponent : UActorComponent {}'
$stubs = $stubs -replace 'public static int PostEventAtLocation\(UObject ctx, UAkAudioEvent ev, FGameplayTag cat, FVector loc, FRotator rot\)\r?\n    \{\r?\n        if \(ev != null\) PostedEvents\.Add\(ev\.AssetPath\);\r?\n        return 1;\r?\n    \}', @'
public static int PostEventAtLocation(UObject ctx, UAkAudioEvent ev, FGameplayTag cat, FVector loc, FRotator rot)
    {
        if (ev != null) PostedEvents.Add(ev.AssetPath);
        return PostedEvents.Count;
    }
    public static void StopPlayingID(int id, AActor actor, float fade) {}
'@

$probeDir = Resolve-Path "$PSScriptRoot/../probes/RiftBossProbe-0.4.7"
$src = ""
foreach ($f in @("RiftArenaBuilder.cs", "RiftArmory.cs", "RiftBaseline.cs", "RiftLootGuard.cs", "RiftEnemyRoster.cs", "RiftFinalBoss.cs", "RiftAtmosphereGuard.cs", "RiftHudFormatter.cs", "RiftFeedbackDirector.cs", "RiftMenus.cs", "RiftWaveDirector.cs", "ModActor.cs")) {
    $src += (Get-Content -LiteralPath (Join-Path $probeDir $f) -Raw -Encoding UTF8) + "`n"
}
$src = $src -replace '(?m)^using .*\r?\n', ''
$src = $src -replace '(?m)^namespace RiftBossProbe;\r?\n', ''
$src = $src -replace '(?m)^\[ModSetting\..*\]\r?\n', ''

$tail = @'
public class TestModActor : ModActor
{
    public void Start() { AutoWorld.ActiveMod = this; ReceiveBeginPlay(); }
    public void TickAt(double t) { AutoWorld.Now = t; ReceiveTick(0.25f); }
    public void InvokeFailRound(string why)
    {
        var m = typeof(ModActor).GetMethod("FailRound", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        m.Invoke(this, new object[] { why });
    }
}

public static class Auto047IntegrationCheck
{
    static void Check(bool cond, string msg) { if (!cond) throw new Exception("INT_FAIL: " + msg); }
    static T Field<T>(object o, string name)
    {
        var f = o.GetType().BaseType.GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
        return (T)f.GetValue(o);
    }

    static TestModActor Fresh()
    {
        AutoWorld.Reset();
        var a = new TestModActor();
        AutoWorld.WorldActors.Add(a);
        a.Start();
        return a;
    }

    public static string Run()
    {
        // === SCENARIO A: Full 8-Room Rift Run (Normal + Risk, 008 Loot/Summon/Delayed/Consumables/OW-Control/Shards, 029 Roster, 030 Real SupremeEvoker + Pet Safety) ===
        var a = Fresh();
        var owEmerald = new AActor { Name = "BP_Emerald_OW", TypeTagStr = "SW.Item.Currency.Emerald", ClassDisplayName = "BP_Emerald_C", Location = new FVector { X = 100, Y = 50, Z = 10 } };
        owEmerald.AddedComponents.Add(new UWalkPickupComponent());
        var owControlMob = AutoWorld.NewBoss(8f, "BP_Zombie_OW_Control");
        owControlMob.TypeTagStr = "SW.Mob.Zombie";
        owControlMob.Location = new FVector { X = 320, Y = 60, Z = 10 };
        owControlMob.AddedComponents.Add(new ULootDropComponent());
        owControlMob.AbilitySystemComponent.ActivatableAbilities.Items.Add(new FGameplayAbilitySpecStub
        {
            Handle = new FGameplayAbilitySpecHandle { Handle = 501 },
            Ability = new UGA_DropItem { Name = "GA_DropItem" },
            DynamicAbilityTags = new FGameplayTagContainerStub()
        });
        AutoWorld.WorldActors.Add(owEmerald);
        AutoWorld.WorldActors.Add(owControlMob);

        a.OnButtonPressed("EnterRift");
        double t = 0;
        while (AutoWorld.OpenedMenus.Count == 0 && t < 15) { t += 0.25; a.TickAt(t); }
        var loadout = AutoWorld.OpenedMenus.OfType<RiftLoadoutMenu>().First();
        loadout.Buttons.First(b => b.Label.Contains("破阵者")).OnClicked.Click();

        var seenNormalComps = new HashSet<string>();
        var seenRiskComps = new HashSet<string>();
        ABaseCharacter playerWolf = null;
        ABaseCharacter playerGolem = null;

        for (int room = 1; room <= 8; room++)
        {
            while (AutoWorld.PendingSpawns.Count == 0 && t < 300) { t += 0.25; a.TickAt(t); }
            int waves = Field<int>(a, "wavesInRoom");
            bool isRisk = (Field<int>(a, "chosenDoor") == 1 && Field<bool>(a, "doorRightRisk"));

            if (room == 8)
            {
                // Spawn player's own friendly pets in Room 8 to verify 030 NEVER misclassifies or destroys them!
                playerWolf = AutoWorld.NewBoss(50f, "BP_Wolf_PlayerPet");
                playerWolf.TypeTagStr = "SW.Mob.Wolf";
                playerWolf.ClassDisplayName = "BP_Wolf_C";
                playerWolf.Hostile = false;
                playerWolf.Location = new FVector { X = AutoWorld.Hero.Location.X + 80, Y = AutoWorld.Hero.Location.Y, Z = AutoWorld.Hero.Location.Z };
                playerGolem = AutoWorld.NewBoss(120f, "BP_IronGolem_PlayerPet");
                playerGolem.TypeTagStr = "SW.Mob.IronGolem";
                playerGolem.ClassDisplayName = "BP_IronGolem_C";
                playerGolem.Hostile = false;
                playerGolem.Location = new FVector { X = AutoWorld.Hero.Location.X - 80, Y = AutoWorld.Hero.Location.Y, Z = AutoWorld.Hero.Location.Z };
                AutoWorld.WorldActors.Add(playerWolf);
                AutoWorld.WorldActors.Add(playerGolem);
            }

            for (int w = 1; w <= waves; w++)
            {
                if (w > 1) while (AutoWorld.PendingSpawns.Count == 0 && t < 300) { t += 0.25; a.TickAt(t); }
                string compId = Field<string>(a, "activeCompositionId");
                if (room != 4 && room != 8)
                {
                    if (isRisk) seenRiskComps.Add(compId);
                    else seenNormalComps.Add(compId);
                }
                var foes = AutoWorld.FireAllPendingSpawns();
                Check(foes.Count > 0, "R" + room + " W" + w + " spawned foes");

                foreach (var f in foes)
                {
                    var lc = f.AddedComponents.OfType<ULootDropComponent>().FirstOrDefault();
                    Check(lc != null && lc.TornDown, "008 R" + room + " mob loot comp torn down");
                    Check(f.AbilitySystemComponent.ClearedAbilities.Contains(501), "008 R" + room + " mob GA_DropItem cleared");
                }

                // 008 check: Rift emerald intercepted, Rift combat arrows PRESERVED, Overworld emerald/mob UNTOUCHED
                var riftDrop = new AActor { Name = "BP_Emerald_Rift_" + room + "_" + w, TypeTagStr = "SW.Item.Currency.Emerald", ClassDisplayName = "BP_Emerald_C", Location = new FVector { X = foes[0].Location.X, Y = foes[0].Location.Y, Z = foes[0].Location.Z } };
                riftDrop.AddedComponents.Add(new UWalkPickupComponent());
                var riftArrows = new AActor { Name = "BP_ArrowBundle_Rift_" + room + "_" + w, TypeTagStr = "SW.Item.Consumable.Arrow", ClassDisplayName = "BP_ArrowBundle_C", Location = new FVector { X = foes[0].Location.X + 20, Y = foes[0].Location.Y, Z = foes[0].Location.Z } };
                riftArrows.AddedComponents.Add(new UWalkPickupComponent());
                AutoWorld.WorldActors.Add(riftDrop);
                AutoWorld.WorldActors.Add(riftArrows);

                AActor r8Shield = null;
                ABaseCharacter r8Summon = null;
                if (room == 8)
                {
                    var boss = foes[0];
                    boss.AbilitySystemComponent.ActivatableAbilities.Items.Add(new FGameplayAbilitySpecStub
                    {
                        Handle = new FGameplayAbilitySpecHandle { Handle = 909 },
                        Ability = new UGameplayAbility { Name = "GA_SupremeEvokerBolts" },
                        ActiveCount = 1,
                        DynamicAbilityTags = new FGameplayTagContainerStub()
                    });
                    r8Shield = new AActor { Name = "BP_SupremeEvokerShield_1", ClassDisplayName = "BP_SupremeEvokerShield_C", Location = new FVector { X = boss.Location.X, Y = boss.Location.Y, Z = boss.Location.Z } };
                    r8Summon = AutoWorld.NewBoss(12f, "BP_Vex_1");
                    r8Summon.TypeTagStr = "SW.Mob.Vex";
                    r8Summon.ClassDisplayName = "BP_Vex_C";
                    r8Summon.Location = new FVector { X = boss.Location.X + 100, Y = boss.Location.Y, Z = boss.Location.Z };
                    r8Summon.AddedComponents.Add(new ULootDropComponent());
                    AutoWorld.WorldActors.Add(r8Shield);
                    AutoWorld.WorldActors.Add(r8Summon);
                }

                t += 0.30; a.TickAt(t);
                Check(!riftDrop.Alive, "008 R" + room + " W" + w + " intercepted Rift death-point emerald");
                Check(riftArrows.Alive, "008 R" + room + " W" + w + " preserved Rift combat arrows");
                Check(owEmerald.Alive, "008 R" + room + " W" + w + " preserved Overworld emerald");
                if (room == 8)
                {
                    Check(r8Summon.AddedComponents.OfType<ULootDropComponent>().First().TornDown, "008+030 R8 Boss summon loot comp torn down");
                }

                foreach (var f in foes) f.AbilitySystemComponent.hp = 0f;
                t += 0.30; a.TickAt(t);

                if (room == 8)
                {
                    Check(!r8Shield.Alive && !r8Summon.Alive, "030 R8 Boss death cleaned up shield hazard and Vex summon");
                    Check(playerWolf.Alive && playerGolem.Alive, "030 R8 player friendly Wolf & IronGolem survived Boss settlement untouched!");
                }
            }

            // Simulate a delayed death drop arriving during Quarantine
            var delayedDrop = new AActor { Name = "BP_Emerald_Delayed_" + room, TypeTagStr = "SW.Item.Currency.Emerald", ClassDisplayName = "BP_Emerald_C", Location = new FVector { X = AutoWorld.Hero.Location.X + 40, Y = AutoWorld.Hero.Location.Y, Z = AutoWorld.Hero.Location.Z } };
            delayedDrop.AddedComponents.Add(new UWalkPickupComponent());
            AutoWorld.WorldActors.Add(delayedDrop);

            for (int q = 0; q < 20; q++) { t += 0.25; a.TickAt(t); }
            Check(!delayedDrop.Alive, "008 R" + room + " intercepted delayed Quarantine emerald drop");

            if (room < 8)
            {
                var rewardMenu = AutoWorld.OpenedMenus.OfType<RiftRewardMenu>().FirstOrDefault();
                Check(rewardMenu != null, "R" + room + " reward menu opened");
                rewardMenu.Buttons.First(b => b.Label.StartsWith("选卡 1")).OnClicked.Click();
                var lockedMenu = AutoWorld.OpenedMenus.OfType<RiftRewardMenu>().First();
                if (room == 2 || room == 5) lockedMenu.Buttons.First(b => b.Label.StartsWith("踏入右门")).OnClicked.Click();
                else lockedMenu.Buttons.First(b => b.Label.StartsWith("踏入左门")).OnClicked.Click();
            }
            else
            {
                for (int r = 0; r < 12; r++) { t += 0.25; a.TickAt(t); }
                var fbObj = Field<RiftFinalBoss>(a, "finalBoss");
                Check(fbObj != null && !fbObj.EncounterActive, "030 Scenario A: EncounterActive cleanly reset after R8 settlement");
                Check(Field<bool>(a, "r8TargetBossPassed") && !Field<bool>(a, "r8FallbackUsed"), "030 Scenario A: real SupremeEvoker counted as TargetBossPassed");
                Check(Field<int>(a, "shards") > 0, "008 Scenario A: Rift independent shard currency settled > 0 (" + Field<int>(a, "shards") + ")");
                Check(AutoWorld.AllExports.Any(x => x.StartsWith("RGBOSS047_") && x.Contains("_fb0_tpass1_") && x.Contains("_settle1_")), "030 Scenario A exported RGBOSS047 target pass marker");
                Check(AutoWorld.AllExports.Any(x => x.StartsWith("RGR046_") && x.Contains("_r8_boss_")), "030 Scenario A RGR046 recorded r8 as boss");
                Check(AutoWorld.AllExports.Any(x => x.StartsWith("RGLOT047_") && x.Contains("_normal_") && x.Contains("_gapnone")), "008 exported clean normal RGLOT047 audit");
                Check(AutoWorld.AllExports.Any(x => x.StartsWith("RGLOT047_") && x.Contains("_boss_") && x.Contains("_gapnone")), "008 exported clean boss RGLOT047 audit");
                Check(AutoWorld.AllExports.Any(x => x.StartsWith("RGLOT047_") && x.Contains("_summon_") && x.Contains("_gapnone")), "008 exported clean summon RGLOT047 audit");
                Check(AutoWorld.AllExports.Any(x => x.StartsWith("RGLOT047_") && x.Contains("_delayed_") && x.Contains("_gapnone")), "008 exported clean delayed Quarantine RGLOT047 audit");
                Check(AutoWorld.AllExports.Any(x => x.StartsWith("RGROS047_") && x.Contains("_ov0_fc0_wc0")), "029 exported RGROS047 zero-violation markers");
                Check(seenNormalComps.Count >= 2, "029 ran >=2 Normal route compositions (" + string.Join(",", seenNormalComps) + ")");
                Check(seenRiskComps.Count >= 2, "029 ran >=2 Risk route compositions (" + string.Join(",", seenRiskComps) + ")");
                Check(owEmerald.Alive && !owControlMob.AddedComponents.OfType<ULootDropComponent>().First().TornDown && owControlMob.AbilitySystemComponent.ClearedAbilities.Count == 0,
                    "008 Overworld emerald AND Overworld control mob completely untouched after full 8-room run");
                Check(AutoWorld.Hero.InventoryManagerComponent.Items.Count == 3 && Math.Abs(AutoWorld.Hero.AbilitySystemComponent.emeralds - 500f) < 0.01f, "0.4.7 clean Overworld exit preserved");
            }
        }

        // === SCENARIO B: Room 8 SupremeEvoker native spawn fails -> Fallback Witch.Type3 NEVER counts as TargetBossPassed! ===
        a = Fresh();
        a.OnButtonPressed("EnterRift");
        t = 0;
        while (AutoWorld.OpenedMenus.Count == 0 && t < 15) { t += 0.25; a.TickAt(t); }
        AutoWorld.OpenedMenus.OfType<RiftLoadoutMenu>().First().Buttons.First(b => b.Label.Contains("破阵者")).OnClicked.Click();
        for (int room = 1; room <= 8; room++)
        {
            while (AutoWorld.PendingSpawns.Count == 0 && t < 300) { t += 0.25; a.TickAt(t); }
            int waves = Field<int>(a, "wavesInRoom");
            for (int w = 1; w <= waves; w++)
            {
                if (w > 1) while (AutoWorld.PendingSpawns.Count == 0 && t < 300) { t += 0.25; a.TickAt(t); }
                if (room == 8)
                {
                    var bossReq = AutoWorld.PendingSpawns[0];
                    AutoWorld.PendingSpawns.Clear();
                    bossReq.Ticket.OnFailedSpawn.Invoke(new TSoftClassPtr<AActor>(), null);
                    Check(AutoWorld.PendingSpawns.Count == 1 && AutoWorld.PendingSpawns[0].Tag == "SW.Mob.Witch.Type3", "030 Scenario B triggered Witch.Type3 fallback");
                }
                var foes = AutoWorld.FireAllPendingSpawns();
                t += 0.30; a.TickAt(t);
                foreach (var f in foes) f.AbilitySystemComponent.hp = 0f;
                t += 0.30; a.TickAt(t);
            }
            for (int q = 0; q < 20; q++) { t += 0.25; a.TickAt(t); }
            if (room < 8)
            {
                var rm = AutoWorld.OpenedMenus.OfType<RiftRewardMenu>().First();
                rm.Buttons.First(b => b.Label.StartsWith("选卡 1")).OnClicked.Click();
                AutoWorld.OpenedMenus.OfType<RiftRewardMenu>().First().Buttons.First(b => b.Label.StartsWith("踏入左门")).OnClicked.Click();
            }
            else
            {
                for (int r = 0; r < 12; r++) { t += 0.25; a.TickAt(t); }
                Check(Field<bool>(a, "r8FallbackUsed") && !Field<bool>(a, "r8TargetBossPassed"), "030 Scenario B: fallback Witch NEVER counts as TargetBossPassed");
                Check(Field<int>(a, "bossKills") == 1, "030 Scenario B: bossKills only counted R4 Witch (1), NOT R8 fallback");
                Check(Field<string>(a, "endReason") == "rift-run-complete-r8-fallback", "030 Scenario B: explicit fallback run-complete reason");
                Check(AutoWorld.AllExports.Any(x => x.StartsWith("RGR046_") && x.Contains("_r8_boss-fallback_")), "030 Scenario B: RGR046 marks boss-fallback");
                Check(AutoWorld.AllExports.Any(x => x.StartsWith("RGBOSS047_") && x.Contains("_fb1_tpass0_") && x.Contains("_settle1_")), "030 Scenario B exported fb1_tpass0 marker");
            }
        }

        // === SCENARIO C: Room 8 SupremeEvoker 8s timeout -> ExpireWave triggers Witch.Type3 fallback cleanly! ===
        a = Fresh();
        a.OnButtonPressed("EnterRift");
        t = 0;
        while (AutoWorld.OpenedMenus.Count == 0 && t < 15) { t += 0.25; a.TickAt(t); }
        AutoWorld.OpenedMenus.OfType<RiftLoadoutMenu>().First().Buttons.First(b => b.Label.Contains("破阵者")).OnClicked.Click();
        for (int room = 1; room <= 8; room++)
        {
            while (AutoWorld.PendingSpawns.Count == 0 && t < 300) { t += 0.25; a.TickAt(t); }
            int waves = Field<int>(a, "wavesInRoom");
            for (int w = 1; w <= waves; w++)
            {
                if (w > 1) while (AutoWorld.PendingSpawns.Count == 0 && t < 300) { t += 0.25; a.TickAt(t); }
                if (room == 8)
                {
                    // Do NOT fire SupremeEvoker; advance clock past 8s SpawnTimeoutSeconds to trigger ExpireWave!
                    Check(AutoWorld.PendingSpawns[0].Tag == "SW.Mob.SupremeEvoker", "030 Scenario C requested SupremeEvoker");
                    AutoWorld.PendingSpawns.Clear();
                    t += 9.0; a.TickAt(t);
                    Check(AutoWorld.PendingSpawns.Count == 1 && AutoWorld.PendingSpawns[0].Tag == "SW.Mob.Witch.Type3", "030 Scenario C 8s timeout triggered Witch.Type3 fallback");
                    Check(AutoWorld.AllExports.Any(x => x.Contains("SW.Mob.SupremeEvoker_timeout.png")) && AutoWorld.AllExports.Any(x => x.Contains("SW.Mob.SupremeEvoker_retry-witch.png")),
                        "030 Scenario C exported timeout & retry-witch telemetry");
                }
                var foes = AutoWorld.FireAllPendingSpawns();
                t += 0.30; a.TickAt(t);
                foreach (var f in foes) f.AbilitySystemComponent.hp = 0f;
                t += 0.30; a.TickAt(t);
            }
            for (int q = 0; q < 20; q++) { t += 0.25; a.TickAt(t); }
            if (room < 8)
            {
                var rm = AutoWorld.OpenedMenus.OfType<RiftRewardMenu>().First();
                rm.Buttons.First(b => b.Label.StartsWith("选卡 1")).OnClicked.Click();
                AutoWorld.OpenedMenus.OfType<RiftRewardMenu>().First().Buttons.First(b => b.Label.StartsWith("踏入左门")).OnClicked.Click();
            }
            else
            {
                for (int r = 0; r < 12; r++) { t += 0.25; a.TickAt(t); }
                Check(Field<bool>(a, "r8FallbackUsed") && !Field<bool>(a, "r8TargetBossPassed"), "030 Scenario C: 8s timeout fallback NEVER counts as TargetBossPassed");
                Check(AutoWorld.AllExports.Any(x => x.StartsWith("RGBOSS047_") && x.Contains("_fb1_tpass0_") && x.Contains("_settle1_")), "030 Scenario C exported fb1_tpass0 marker");
            }
        }

        // === SCENARIO D: invalid-mob-tag clean unwind back to Overworld (029 runtime distinction) ===
        a = Fresh();
        a.OnButtonPressed("EnterRift");
        t = 0;
        while (AutoWorld.OpenedMenus.Count == 0 && t < 15) { t += 0.25; a.TickAt(t); }
        AutoWorld.OpenedMenus.OfType<RiftLoadoutMenu>().First().Buttons.First(b => b.Label.Contains("破阵者")).OnClicked.Click();
        while (AutoWorld.PendingSpawns.Count == 0 && t < 60) { t += 0.25; a.TickAt(t); }
        a.InvokeFailRound("invalid-mob-tag");
        for (int u = 0; u < 16; u++) { t += 0.25; a.TickAt(t); }
        Check(!Field<bool>(a, "heroInRiftMap"), "029 Scenario D invalid-mob-tag safely unwound hero back to Overworld");
        Check(AutoWorld.Hero.InventoryManagerComponent.Items.Count == 3 && Math.Abs(AutoWorld.Hero.AbilitySystemComponent.emeralds - 500f) < 0.01f,
            "029 Scenario D invalid-mob-tag preserved Overworld inventory & emeralds");

        return "AUTO_047_INTEGRATION_OK";
    }
}
'@

$tmpDir = Join-Path $env:TEMP ('rgp047-int-' + [guid]::NewGuid().ToString('N'))
try {
    New-Item -ItemType Directory -Path (Join-Path $tmpDir 'Logs') -Force | Out-Null
    $env:RGP046_TEST_SAVED = $tmpDir + '\'
    $code = $stubs + "`n" + $src + "`n" + $tail
    Add-Type -TypeDefinition $code -Language CSharp -IgnoreWarnings
    $res = [Auto047IntegrationCheck]::Run()
    Write-Output $res
} finally {
    Remove-Item -LiteralPath $tmpDir -Recurse -Force -ErrorAction SilentlyContinue
}
