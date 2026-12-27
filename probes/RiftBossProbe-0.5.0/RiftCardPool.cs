// 0.5.0 Balanced MCD2 Reward Card Pool (10 Normal + 8 Boss, zero speed-stacking; items go to BAG).
using System.Collections.Generic;
using NeoRune;
using UE.Dungeons;

namespace RiftBossProbe;

public partial class ModActor
{
    static readonly string[] NormalPoolIds = { "gear", "forge", "greataxe", "longbow", "stormrod", "wolfpack", "totemheal", "frenzy", "lifetotem", "bloodpact" };
    static readonly string[] BossPoolIds = { "bossgreataxe", "bossglaive", "bossbeacon", "bossblizzard", "bossgolem", "bosstotem", "bossforge", "bosssupply" };

    List<string> Pool(bool boss)
    {
        var ids = new List<string>();
        var src = boss ? BossPoolIds : NormalPoolIds;
        for (int i = 0; i < src.Length; i++) ids.Add(src[i]);
        return ids;
    }

    string CardText(string id)
    {
        if (id == "gear") return "战备补给 · 领取下一件裂隙装备，攻击 +16%";
        if (id == "forge") return "铁砧淬锋 · 按当前关阶强化裂隙武器，攻击 +22%";
        if (id == "greataxe") return "巨斧入包 · 获得【巨斧】至背包（自行换装），攻击 +15%";
        if (id == "longbow") return "长弓入包 · 获得【长弓】至背包（自行换装），攻击 +15%";
        if (id == "stormrod") return "引雷法器 · 获得【引雷杖】至背包，攻击 +14%";
        if (id == "wolfpack") return "战狼护符 · 获得【战狼护符】至背包，攻击 +12%";
        if (id == "totemheal") return "再生图腾 · 获得【再生图腾】至背包，回血 40%";
        if (id == "frenzy") return "死帽蘑菇 · 获得【死帽蘑菇】至背包，攻击 +16%";
        if (id == "lifetotem") return "保命图腾 · 补满 1 次免死保命图腾，回血 30%";
        if (id == "bloodpact") return "锋刃强化 · 攻击 +28%，碎片 +2";
        if (id == "bossgreataxe") return "精工巨斧 · 获得【巨斧】至背包，武器随关阶强化，攻击 +25%";
        if (id == "bossglaive") return "精工战刃 · 获得【长柄战刃】至背包，武器随关阶强化，攻击 +25%";
        if (id == "bossbeacon") return "腐化信标 · 获得【腐化信标】至背包，攻击 +24%";
        if (id == "bossblizzard") return "暴雪法杖 · 获得【暴雪法杖】至背包，回血 45%";
        if (id == "bossgolem") return "铁傀儡护符 · 获得【铁傀儡护符】至背包，攻击 +22%";
        if (id == "bosstotem") return "双护保命 · 补满免死图腾 +【铁皮鲁特琴】入包，回血 55%";
        if (id == "bossforge") return "大师锻造 · 裂隙武器按首领档位升阶，攻击 +35%";
        if (id == "bosssupply") return "首领秘藏 · 补装 1 件 + 攻击 +22%，碎片 +4，回血 35%";
        return "";
    }

    string ApplyCard(string id)
    {
        string item = "";
        var hero = World.Player(this) as ABaseCharacter;
        var arm = EnsureArmory();
        float power = RiftArmory.ComputeBalancedRewardPower(roundNo, sectorIndex, RoomSlotInSector(roundNo) == 8, weaponImproveStacks + 1);

        if (id == "gear" || id == "bosssupply")
        {
            if (arm != null) item = arm.GrantNextProgressionGear(this, hero);
            if (item == "") shards += 2;
            powerBonusPct += id == "gear" ? 16 : 22;
            if (id == "bosssupply") { shards += 4; HealHeroPct(0.35f, false); }
            return item;
        }
        if (id == "forge" || id == "bossforge")
        {
            weaponImproveStacks++;
            if (arm != null) arm.ImproveRiftWeapon(this, hero, id == "bossforge" ? power + 6f : power);
            powerBonusPct += id == "bossforge" ? 35 : 22;
            return "";
        }
        if (id == "lifetotem" || id == "bosstotem")
        {
            totemCount = 1;
            if (id == "bosstotem" && arm != null) item = arm.GrantSpecificToBag(this, hero, "SW.Item.Artifact.IronHideLute");
            else item = "保命图腾(1/1)";
            HealHeroPct(id == "bosstotem" ? 0.55f : 0.30f, false);
            return item;
        }
        if (id == "bloodpact") { powerBonusPct += 28; shards += 2; return ""; }

        string tag = id == "greataxe" || id == "bossgreataxe" ? "SW.Item.GreatAxe"
            : id == "longbow" ? "SW.Item.Longbow"
            : id == "stormrod" ? "SW.Item.Artifact.LightningRod"
            : id == "wolfpack" ? "SW.Item.Talisman.Wolf"
            : id == "totemheal" ? "SW.Item.Artifact.TotemOfRegeneration"
            : id == "frenzy" ? "SW.Item.Artifact.DeathcapMushroom"
            : id == "bossglaive" ? "SW.Item.Glaive"
            : id == "bossbeacon" ? "SW.Item.Artifact.CorruptedBeacon"
            : id == "bossblizzard" ? "SW.Item.Artifact.BlizzardStaff"
            : id == "bossgolem" ? "SW.Item.Talisman.IronGolem" : "";

        if (tag != "" && arm != null) item = arm.GrantSpecificToBag(this, hero, tag);
        if (id == "bossgreataxe" || id == "bossglaive")
        {
            weaponImproveStacks++;
            if (arm != null) arm.ImproveRiftWeapon(this, hero, power);
            powerBonusPct += 25;
        }
        else if (id == "totemheal") HealHeroPct(0.40f, false);
        else if (id == "bossblizzard") HealHeroPct(0.45f, false);
        else powerBonusPct += id == "bossbeacon" ? 24 : (id == "bossgolem" ? 22 : (id == "frenzy" ? 16 : (id == "stormrod" ? 14 : (id == "wolfpack" ? 12 : 15))));
        return item;
    }
}
