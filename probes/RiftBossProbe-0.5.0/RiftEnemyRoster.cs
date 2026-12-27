using System;
using System.Collections.Generic;
using UE.CoreUObject;

namespace RiftBossProbe;

/// <summary>029 · Verified 1.2.2.0 enemy roster, Room 3 non-Witch tactical waves, and safe spawn allocator.</summary>
public class RiftEnemyRoster : UObject
{
    public int InvalidTagsRejectedCount;
    public int OverlapViolations;
    public int FaceSpawnViolations;
    public int WallOrCoverViolations;
    public string LastCompositionId;
    public List<string> InvalidTagsLog;

    static readonly string[] VerifiedTags = {
        "SW.Mob.Zombie", "SW.Mob.BabyZombie", "SW.Mob.Husk", "SW.Mob.Skeleton", "SW.Mob.SkeletonStray", "SW.Mob.SkeletonLongRange",
        "SW.Mob.Spider", "SW.Mob.CaveSpider", "SW.Mob.Creeper", "SW.Mob.Slime", "SW.Mob.SlimeMedium", "SW.Mob.SlimeSmall",
        "SW.Mob.Pillager", "SW.Mob.Vindicator", "SW.Mob.RoyalGuard", "SW.Mob.Geomancer", "SW.Mob.Enchanter",
        "SW.Mob.Witch", "SW.Mob.Witch.Type3", "SW.Mob.WitchSlime", "SW.Mob.Evoker", "SW.Mob.SupremeEvoker", "SW.Mob.Vex", "SW.Mob.Monstrosity.RedStone"
    };

    public void EnsureLists()
    {
        if (InvalidTagsLog == null) InvalidTagsLog = new List<string>();
        if (LastCompositionId == null) LastCompositionId = "none";
    }

    public void ResetWaveCounters() { EnsureLists(); InvalidTagsRejectedCount = 0; OverlapViolations = 0; FaceSpawnViolations = 0; WallOrCoverViolations = 0; InvalidTagsLog.Clear(); }

    public bool IsVerifiedMobTag(string tag)
    {
        if (string.IsNullOrEmpty(tag)) return false;
        for (int i = 0; i < VerifiedTags.Length; i++) if (VerifiedTags[i] == tag) return true;
        return false;
    }

    public string ClassifyMobRole(string tag)
    {
        if (string.IsNullOrEmpty(tag)) return "unknown";
        if (tag == "SW.Mob.Witch.Type3" || tag == "SW.Mob.SupremeEvoker" || tag == "SW.Mob.Monstrosity.RedStone") return "boss";
        if (tag == "SW.Mob.Skeleton" || tag == "SW.Mob.SkeletonStray" || tag == "SW.Mob.SkeletonLongRange" || tag == "SW.Mob.Pillager" || tag == "SW.Mob.Evoker") return "ranged";
        if (tag == "SW.Mob.Creeper" || tag == "SW.Mob.Spider" || tag == "SW.Mob.CaveSpider" || tag == "SW.Mob.Slime" || tag == "SW.Mob.SlimeMedium" || tag == "SW.Mob.Witch" || tag == "SW.Mob.Geomancer" || tag == "SW.Mob.Enchanter") return "area";
        return "melee";
    }

    public bool IsRangedOrCaster(string tag)
    {
        string r = ClassifyMobRole(tag);
        return r == "ranged" || tag == "SW.Mob.Witch" || tag == "SW.Mob.Witch.Type3" || tag == "SW.Mob.SupremeEvoker" || tag == "SW.Mob.Geomancer" || tag == "SW.Mob.Enchanter";
    }

    public void RecordInvalidTag(string tag) { EnsureLists(); InvalidTagsRejectedCount++; InvalidTagsLog.Add(string.IsNullOrEmpty(tag) ? "(empty)" : tag); }

    public List<string> BuildRoomWaveTags(int slot, bool isRisk, int wave, out string compId)
    {
        EnsureLists();
        var tags = new List<string>();
        if (slot == 4) { compId = "boss-mid-witch"; tags.Add("SW.Mob.Witch"); LastCompositionId = compId; return tags; }
        if (slot == 8) { compId = "boss-final-supreme-evoker"; tags.Add("SW.Mob.SupremeEvoker"); LastCompositionId = compId; return tags; }

        if (isRisk)
        {
            if (slot == 1 || slot == 2 || slot == 6)
            {
                compId = "risk-siege";
                tags.Add("SW.Mob.Vindicator"); tags.Add("SW.Mob.Pillager"); tags.Add("SW.Mob.Creeper");
                tags.Add(wave >= 2 ? "SW.Mob.SkeletonStray" : "SW.Mob.Husk");
                if (slot >= 6) tags.Add("SW.Mob.Vindicator");
            }
            else
            {
                compId = "risk-hazard";
                tags.Add("SW.Mob.CaveSpider"); tags.Add("SW.Mob.Slime"); tags.Add("SW.Mob.SkeletonStray");
                tags.Add(wave >= 3 ? "SW.Mob.Enchanter" : (wave == 2 ? "SW.Mob.Geomancer" : "SW.Mob.Creeper"));
                if (slot >= 7) tags.Add("SW.Mob.RoyalGuard");
            }
        }
        else if (slot == 1 || slot == 5)
        {
            compId = "normal-skirmish";
            tags.Add(slot == 1 ? "SW.Mob.Zombie" : "SW.Mob.Husk");
            tags.Add(slot == 1 ? "SW.Mob.Skeleton" : "SW.Mob.SkeletonStray");
            tags.Add(wave >= 2 ? "SW.Mob.Spider" : (slot == 1 ? "SW.Mob.Zombie" : "SW.Mob.Slime"));
            if (slot == 5) tags.Add("SW.Mob.Spider");
        }
        else if (slot == 2 || slot == 6)
        {
            compId = "normal-illager";
            tags.Add("SW.Mob.Vindicator"); tags.Add("SW.Mob.Pillager"); tags.Add(wave >= 2 ? "SW.Mob.Creeper" : "SW.Mob.Skeleton");
            if (slot == 6) tags.Add("SW.Mob.Husk");
        }
        else
        {
            compId = "normal-ambush";
            tags.Add("SW.Mob.CaveSpider"); tags.Add("SW.Mob.Vindicator"); tags.Add("SW.Mob.Creeper");
            tags.Add(slot == 7 ? "SW.Mob.Pillager" : "SW.Mob.Skeleton");
            if (slot == 7 && wave >= 2) tags.Add("SW.Mob.Slime");
        }
        LastCompositionId = compId;
        return tags;
    }

    static bool InsideObs(double x, double y, List<double> minX, List<double> maxX, List<double> minY, List<double> maxY)
    {
        if (minX == null) return false;
        for (int i = 0; i < minX.Count && i < maxX.Count && i < minY.Count && i < maxY.Count; i++)
            if (x >= minX[i] - 20 && x <= maxX[i] + 20 && y >= minY[i] - 20 && y <= maxY[i] + 20) return true;
        return false;
    }

    static bool Safe(double cx, double cy, FVector rc, double hw, double hd, List<double> minX, List<double> maxX, List<double> minY, List<double> maxY, FVector hp, List<FVector> used)
    {
        if (Math.Abs(cx - rc.X) > hw - 180 || Math.Abs(cy - rc.Y) > hd - 180 || InsideObs(cx, cy, minX, maxX, minY, maxY)) return false;
        if ((cx - hp.X) * (cx - hp.X) + (cy - hp.Y) * (cy - hp.Y) < 320 * 320) return false;
        if (used != null) for (int i = 0; i < used.Count; i++) if ((cx - used[i].X) * (cx - used[i].X) + (cy - used[i].Y) * (cy - used[i].Y) < 180 * 180) return false;
        return true;
    }

    public FVector PickSafeSpawnLocation(FVector rc, double hw, double hd, List<double> minX, List<double> maxX, List<double> minY, List<double> maxY, FVector hp, List<FVector> used, string tag, int slot, int wave, int idx)
    {
        EnsureLists();
        if ((slot == 4 || slot == 8) && idx == 0 && Safe(rc.X + 350, rc.Y, rc, hw, hd, minX, maxX, minY, maxY, hp, used))
            return new FVector { X = rc.X + 350, Y = rc.Y, Z = rc.Z };
        double[] px = { -980, -980, -520, -520, 0, 0, 340, 340, 880, 880, 1180, 1180, -260, -260, 520, 520 };
        double[] py = { -620, 620, -820, 820, -920, 920, -760, 760, -840, 840, -340, 340, -380, 380, -360, 360 };
        int[] ord = IsRangedOrCaster(tag) ? new[] { 8, 9, 10, 11, 6, 7, 14, 15, 4, 5, 2, 3, 0, 1, 12, 13 }
            : (ClassifyMobRole(tag) == "area" ? new[] { 4, 5, 6, 7, 2, 3, 8, 9, 14, 15, 12, 13, 10, 11, 0, 1 } : new[] { 0, 1, 2, 3, 12, 13, 4, 5, 6, 7, 14, 15, 8, 9, 10, 11 });
        int seed = (slot * 31 + wave * 17 + idx * 7) & 0x7fffffff;
        for (int p = 0; p < 4; p++)
            for (int k = 0; k < 4; k++)
            {
                int i = ord[p * 4 + ((seed + k) % 4)];
                if (Safe(rc.X + px[i], rc.Y + py[i], rc, hw, hd, minX, maxX, minY, maxY, hp, used))
                    return new FVector { X = rc.X + px[i], Y = rc.Y + py[i], Z = rc.Z };
            }
        for (double gx = -(hw - 180); gx <= hw - 180; gx += 220)
            for (double gy = -(hd - 180); gy <= hd - 180; gy += 220)
                if (Safe(rc.X + gx, rc.Y + gy, rc, hw, hd, minX, maxX, minY, maxY, hp, used))
                    return new FVector { X = rc.X + gx, Y = rc.Y + gy, Z = rc.Z };
        if (InsideObs(rc.X, rc.Y, minX, maxX, minY, maxY)) WallOrCoverViolations++;
        if ((rc.X - hp.X) * (rc.X - hp.X) + (rc.Y - hp.Y) * (rc.Y - hp.Y) < 320 * 320) FaceSpawnViolations++;
        return rc;
    }
}
