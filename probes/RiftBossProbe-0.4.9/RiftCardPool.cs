// 0.4.9 Balanced MCD2 Reward Card Pool (10 Normal + 8 Boss, zero speed-stacking cards).
// Weapon/artifact/talisman cards add items to BAG (never auto-overwrite equipped gear); power scales cleanly with room & Boss tier.
using System.Collections.Generic;
using NeoRune;
using UE.Dungeons;

namespace RiftBossProbe;

public partial class ModActor
{
    List<string> Pool(bool boss)
    {
        var ids = new List<string>();
        if (!boss)
        {
            ids.Add("gear");
            ids.Add("forge");
            ids.Add("greataxe");
            ids.Add("longbow");
            ids.Add("stormrod");
            ids.Add("wolfpack");
            ids.Add("totemheal");
            ids.Add("frenzy");
            ids.Add("lifetotem");
            ids.Add("bloodpact");
        }
        else
        {
            ids.Add("bossgreataxe");
            ids.Add("bossglaive");
            ids.Add("bossbeacon");
            ids.Add("bossblizzard");
            ids.Add("bossgolem");
            ids.Add("bosstotem");
            ids.Add("bossforge");
            ids.Add("bosssupply");
        }
        return ids;
    }

    string CardText(string id)
    {
        // Normal Pool (10 cards — balanced progression, zero movement speed stacking)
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

        // Boss Pool (8 cards — scaled for mid/final Boss rooms, never auto-overwrites current gear)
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
        bool isFinalBossRoom = (RoomSlotInSector(roundNo) == 8);
        float scaledPower = RiftArmory.ComputeBalancedRewardPower(roundNo, sectorIndex, isFinalBossRoom, weaponImproveStacks + 1);

        if (id == "gear")
        {
            if (arm != null) item = arm.GrantNextProgressionGear(this, hero);
            if (item == "") shards += 2;
            powerBonusPct += 16;
        }
        else if (id == "forge")
        {
            weaponImproveStacks++;
            if (arm != null) arm.ImproveRiftWeapon(this, hero, scaledPower);
            powerBonusPct += 22;
        }
        else if (id == "greataxe")
        {
            if (arm != null) item = arm.GrantSpecificToBag(this, hero, "SW.Item.GreatAxe");
            powerBonusPct += 15;
        }
        else if (id == "longbow")
        {
            if (arm != null) item = arm.GrantSpecificToBag(this, hero, "SW.Item.Longbow");
            powerBonusPct += 15;
        }
        else if (id == "stormrod")
        {
            if (arm != null) item = arm.GrantSpecificToBag(this, hero, "SW.Item.Artifact.LightningRod");
            powerBonusPct += 14;
        }
        else if (id == "wolfpack")
        {
            if (arm != null) item = arm.GrantSpecificToBag(this, hero, "SW.Item.Talisman.Wolf");
            powerBonusPct += 12;
        }
        else if (id == "totemheal")
        {
            if (arm != null) item = arm.GrantSpecificToBag(this, hero, "SW.Item.Artifact.TotemOfRegeneration");
            HealHeroPct(0.40f, false);
        }
        else if (id == "frenzy")
        {
            if (arm != null) item = arm.GrantSpecificToBag(this, hero, "SW.Item.Artifact.DeathcapMushroom");
            powerBonusPct += 16;
        }
        else if (id == "lifetotem")
        {
            totemCount = 1;
            HealHeroPct(0.30f, false);
            item = "保命图腾(1/1)";
        }
        else if (id == "bloodpact")
        {
            powerBonusPct += 28;
            shards += 2;
        }
        else if (id == "bossgreataxe")
        {
            weaponImproveStacks++;
            if (arm != null)
            {
                item = arm.GrantSpecificToBag(this, hero, "SW.Item.GreatAxe");
                arm.ImproveRiftWeapon(this, hero, scaledPower);
            }
            powerBonusPct += 25;
        }
        else if (id == "bossglaive")
        {
            weaponImproveStacks++;
            if (arm != null)
            {
                item = arm.GrantSpecificToBag(this, hero, "SW.Item.Glaive");
                arm.ImproveRiftWeapon(this, hero, scaledPower);
            }
            powerBonusPct += 25;
        }
        else if (id == "bossbeacon")
        {
            if (arm != null) item = arm.GrantSpecificToBag(this, hero, "SW.Item.Artifact.CorruptedBeacon");
            powerBonusPct += 24;
        }
        else if (id == "bossblizzard")
        {
            if (arm != null) item = arm.GrantSpecificToBag(this, hero, "SW.Item.Artifact.BlizzardStaff");
            HealHeroPct(0.45f, false);
        }
        else if (id == "bossgolem")
        {
            if (arm != null) item = arm.GrantSpecificToBag(this, hero, "SW.Item.Talisman.IronGolem");
            powerBonusPct += 22;
        }
        else if (id == "bosstotem")
        {
            totemCount = 1;
            if (arm != null) item = arm.GrantSpecificToBag(this, hero, "SW.Item.Artifact.IronHideLute");
            HealHeroPct(0.55f, false);
        }
        else if (id == "bossforge")
        {
            weaponImproveStacks++;
            if (arm != null) arm.ImproveRiftWeapon(this, hero, scaledPower + 6f);
            powerBonusPct += 35;
        }
        else if (id == "bosssupply")
        {
            if (arm != null) item = arm.GrantNextProgressionGear(this, hero);
            if (item == "") shards += 2;
            powerBonusPct += 22;
            shards += 4;
            HealHeroPct(0.35f, false);
        }
        return item;
    }
}
