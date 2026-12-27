using NeoRune;
using System;
using System.Collections.Generic;
using UE.CoreUObject;

namespace RiftBossProbe;

/// <summary>
/// 029 · 首批差异化敌群编排与安全出生校验器（基于 1.2.2.0 已核实 SW_Mob_*.uasset 标签清单）。
/// 1) 所有波次标签由 RiftWaveDirector 调用 IsVerifiedMobTag 实时核验：无效标签直接标 invalid-tag，与原生运行失败（failed/timeout）清晰分流。
/// 2) 普通路线与风险路线各自提供至少两套可识别的近战/远程/区域威胁组合（均取自 0.4.6 已在 1.2.2.0 核实的 13 个怪物池），同房两条路线显著区分。
/// 3) 综合房间墙体边界、掩体 AABB、玩家位置与同波已选点位，确保不重叠（>=180cm）、不贴脸（>=320cm）、不卡墙/掩体。
/// </summary>
public class RiftEnemyRoster : UObject
{
    public int InvalidTagsRejectedCount;
    public int OverlapViolations;
    public int FaceSpawnViolations;
    public int WallOrCoverViolations;
    public string LastCompositionId;
    public List<string> InvalidTagsLog;

    public void EnsureLists()
    {
        if (InvalidTagsLog == null) InvalidTagsLog = new List<string>();
        if (LastCompositionId == null) LastCompositionId = "none";
    }

    public void ResetWaveCounters()
    {
        EnsureLists();
        InvalidTagsRejectedCount = 0;
        OverlapViolations = 0;
        FaceSpawnViolations = 0;
        WallOrCoverViolations = 0;
        InvalidTagsLog.Clear();
    }

    /// <summary>
    /// 经 1.2.2.0 解包 SW_Mob_*.uasset 实证存在的原生标签白名单。
    /// 未知或猜测标签（如 SW.Mob.Necromancer / SW.Mob.Blaze / SW.Mob.Boss.*）将被拦截为 invalid-tag。
    /// </summary>
    public bool IsVerifiedMobTag(string tag)
    {
        if (string.IsNullOrEmpty(tag)) return false;
        return tag == "SW.Mob.Zombie"
            || tag == "SW.Mob.BabyZombie"
            || tag == "SW.Mob.Husk"
            || tag == "SW.Mob.Skeleton"
            || tag == "SW.Mob.SkeletonStray"
            || tag == "SW.Mob.SkeletonLongRange"
            || tag == "SW.Mob.Spider"
            || tag == "SW.Mob.CaveSpider"
            || tag == "SW.Mob.Creeper"
            || tag == "SW.Mob.Slime"
            || tag == "SW.Mob.SlimeMedium"
            || tag == "SW.Mob.SlimeSmall"
            || tag == "SW.Mob.Pillager"
            || tag == "SW.Mob.Vindicator"
            || tag == "SW.Mob.RoyalGuard"
            || tag == "SW.Mob.Geomancer"
            || tag == "SW.Mob.Enchanter"
            || tag == "SW.Mob.Witch"
            || tag == "SW.Mob.Witch.Type3"
            || tag == "SW.Mob.WitchSlime"
            || tag == "SW.Mob.Evoker"
            || tag == "SW.Mob.SupremeEvoker"
            || tag == "SW.Mob.Vex"
            || tag == "SW.Mob.Monstrosity.RedStone";
    }

    public string ClassifyMobRole(string tag)
    {
        if (string.IsNullOrEmpty(tag)) return "unknown";
        if (tag == "SW.Mob.Witch.Type3" || tag == "SW.Mob.SupremeEvoker" || tag == "SW.Mob.Monstrosity.RedStone") return "boss";
        if (tag == "SW.Mob.Skeleton" || tag == "SW.Mob.SkeletonStray" || tag == "SW.Mob.SkeletonLongRange"
            || tag == "SW.Mob.Pillager" || tag == "SW.Mob.Evoker") return "ranged";
        if (tag == "SW.Mob.Creeper" || tag == "SW.Mob.Spider" || tag == "SW.Mob.CaveSpider"
            || tag == "SW.Mob.Slime" || tag == "SW.Mob.SlimeMedium" || tag == "SW.Mob.Witch"
            || tag == "SW.Mob.Geomancer" || tag == "SW.Mob.Enchanter") return "area";
        return "melee";
    }

    /// <summary>
    /// 统一远程与施法怪判定（供刷怪站位与导航兜底共用，避免双实现漂移）。
    /// </summary>
    public bool IsRangedOrCaster(string tag)
    {
        if (string.IsNullOrEmpty(tag)) return false;
        string role = ClassifyMobRole(tag);
        return role == "ranged"
            || tag == "SW.Mob.Witch"
            || tag == "SW.Mob.Witch.Type3"
            || tag == "SW.Mob.SupremeEvoker"
            || tag == "SW.Mob.Geomancer"
            || tag == "SW.Mob.Enchanter";
    }

    public void RecordInvalidTag(string tag)
    {
        EnsureLists();
        InvalidTagsRejectedCount++;
        InvalidTagsLog.Add(string.IsNullOrEmpty(tag) ? "(empty)" : tag);
    }

    public List<string> FilterValidTags(List<string> rawTags)
    {
        EnsureLists();
        var clean = new List<string>();
        if (rawTags == null) return clean;
        for (int i = 0; i < rawTags.Count; i++)
        {
            string t = rawTags[i];
            if (IsVerifiedMobTag(t)) clean.Add(t);
            else RecordInvalidTag(t);
        }
        return clean;
    }

    /// <summary>
    /// 按房号（1..8）、路线（普通 vs 风险）与波次生成差异化敌群组合。
    /// 全部采用 0.4.6 已核实 13 种 1.2.2.0 怪物池，不静默丢弃无效标签（交由 RiftWaveDirector 逐个核验并区分 invalid-tag 与生成失败）。
    /// </summary>
    public List<string> BuildRoomWaveTags(int roomSlot, bool isRiskRoute, int waveIdx, out string compositionId)
    {
        EnsureLists();
        var tags = new List<string>();

        if (roomSlot == 4)
        {
            compositionId = "boss-mid-witch";
            tags.Add("SW.Mob.Witch");
            LastCompositionId = compositionId;
            return tags;
        }
        if (roomSlot == 8)
        {
            compositionId = "boss-final-supreme-evoker";
            tags.Add("SW.Mob.SupremeEvoker");
            LastCompositionId = compositionId;
            return tags;
        }

        if (isRiskRoute)
        {
            // 风险路线：两套高压差异组合（重装爆破攻城 vs 蛛网毒雾控场），均严格取自 1.2.2.0 核实池
            if (roomSlot == 1 || roomSlot == 2 || roomSlot == 6)
            {
                compositionId = "risk-siege";
                tags.Add("SW.Mob.Vindicator");
                tags.Add("SW.Mob.Pillager");
                tags.Add("SW.Mob.Creeper");
                tags.Add(waveIdx >= 2 ? "SW.Mob.SkeletonStray" : "SW.Mob.Husk");
                if (roomSlot >= 6) tags.Add("SW.Mob.Vindicator");
            }
            else
            {
                // 0.4.9: Removed Witch from normal/risk rooms so Room 3 no longer spawns Witches right before Room 4 Witch Boss.
                // Uses verified 1.2.2.0 Geomancer (Wave 2) & Enchanter (Wave 3) for distinct tactical variety.
                compositionId = "risk-hazard";
                tags.Add("SW.Mob.CaveSpider");
                tags.Add("SW.Mob.Slime");
                tags.Add("SW.Mob.SkeletonStray");
                if (waveIdx >= 3) tags.Add("SW.Mob.Enchanter");
                else if (waveIdx == 2) tags.Add("SW.Mob.Geomancer");
                else tags.Add("SW.Mob.Creeper");
                if (roomSlot >= 7) tags.Add("SW.Mob.RoyalGuard");
            }
        }
        else
        {
            // 普通路线：三套清晰递进的近战 + 远程 + 区域/骚扰组合
            if (roomSlot == 1 || roomSlot == 5)
            {
                compositionId = "normal-skirmish";
                tags.Add(roomSlot == 1 ? "SW.Mob.Zombie" : "SW.Mob.Husk");
                tags.Add(roomSlot == 1 ? "SW.Mob.Skeleton" : "SW.Mob.SkeletonStray");
                tags.Add(waveIdx >= 2 ? "SW.Mob.Spider" : (roomSlot == 1 ? "SW.Mob.Zombie" : "SW.Mob.Slime"));
                if (roomSlot == 5) tags.Add("SW.Mob.Spider");
            }
            else if (roomSlot == 2 || roomSlot == 6)
            {
                compositionId = "normal-illager";
                tags.Add("SW.Mob.Vindicator");
                tags.Add("SW.Mob.Pillager");
                tags.Add(waveIdx >= 2 ? "SW.Mob.Creeper" : "SW.Mob.Skeleton");
                if (roomSlot == 6) tags.Add("SW.Mob.Husk");
            }
            else
            {
                compositionId = "normal-ambush";
                tags.Add("SW.Mob.CaveSpider");
                tags.Add("SW.Mob.Vindicator");
                tags.Add("SW.Mob.Creeper");
                tags.Add(roomSlot == 7 ? "SW.Mob.Pillager" : "SW.Mob.Skeleton");
                if (roomSlot == 7 && waveIdx >= 2) tags.Add("SW.Mob.Slime");
            }
        }

        LastCompositionId = compositionId;
        return tags;
    }

    static bool IsInsideAnyObstacle(double x, double y, List<double> minX, List<double> maxX, List<double> minY, List<double> maxY, double extraPad)
    {
        if (minX == null || maxX == null || minY == null || maxY == null) return false;
        int n = minX.Count;
        if (maxX.Count < n) n = maxX.Count;
        if (minY.Count < n) n = minY.Count;
        if (maxY.Count < n) n = maxY.Count;
        for (int i = 0; i < n; i++)
        {
            if (x >= minX[i] - extraPad && x <= maxX[i] + extraPad && y >= minY[i] - extraPad && y <= maxY[i] + extraPad)
                return true;
        }
        return false;
    }

    static bool IsPointSafe(
        double cx, double cy,
        FVector roomCenter, double halfW, double halfD,
        List<double> obsMinX, List<double> obsMaxX, List<double> obsMinY, List<double> obsMaxY,
        FVector playerPos,
        List<FVector> usedPositions,
        double minPlayerDist,
        double minEnemySpacing,
        double wallMargin)
    {
        if (Math.Abs(cx - roomCenter.X) > halfW - wallMargin) return false;
        if (Math.Abs(cy - roomCenter.Y) > halfD - wallMargin) return false;
        if (IsInsideAnyObstacle(cx, cy, obsMinX, obsMaxX, obsMinY, obsMaxY, 20.0)) return false;

        double pdx = cx - playerPos.X;
        double pdy = cy - playerPos.Y;
        if (pdx * pdx + pdy * pdy < minPlayerDist * minPlayerDist) return false;

        if (usedPositions != null)
        {
            for (int i = 0; i < usedPositions.Count; i++)
            {
                double edx = cx - usedPositions[i].X;
                double edy = cy - usedPositions[i].Y;
                if (edx * edx + edy * edy < minEnemySpacing * minEnemySpacing) return false;
            }
        }
        return true;
    }

    public FVector PickSafeSpawnLocation(
        FVector roomCenter,
        double halfW,
        double halfD,
        List<double> obsMinX,
        List<double> obsMaxX,
        List<double> obsMinY,
        List<double> obsMaxY,
        FVector playerPos,
        List<FVector> usedPositions,
        string mobTag,
        int roomSlot,
        int waveIdx,
        int slotIdx)
    {
        EnsureLists();
        double wallMargin = 180.0;
        double minPlayerDist = 320.0;
        double minEnemySpacing = 180.0;

        if ((roomSlot == 4 || roomSlot == 8) && slotIdx == 0)
        {
            double bx = roomCenter.X + 350.0;
            double by = roomCenter.Y;
            if (IsPointSafe(bx, by, roomCenter, halfW, halfD, obsMinX, obsMaxX, obsMinY, obsMaxY, playerPos, usedPositions, minPlayerDist, minEnemySpacing, wallMargin))
            {
                return new FVector { X = bx, Y = by, Z = roomCenter.Z };
            }
        }

        double[] px = {
            -980, -980, -520, -520,
               0,    0,  340,  340,
             880,  880, 1180, 1180,
            -260, -260,  520,  520
        };
        double[] py = {
            -620,  620, -820,  820,
            -920,  920, -760,  760,
            -840,  840, -340,  340,
            -380,  380, -360,  360
        };

        int[] order;
        if (IsRangedOrCaster(mobTag))
        {
            order = new int[] { 8, 9, 10, 11, 6, 7, 14, 15, 4, 5, 2, 3, 0, 1, 12, 13 };
        }
        else if (ClassifyMobRole(mobTag) == "area")
        {
            order = new int[] { 4, 5, 6, 7, 2, 3, 8, 9, 14, 15, 12, 13, 10, 11, 0, 1 };
        }
        else
        {
            order = new int[] { 0, 1, 2, 3, 12, 13, 4, 5, 6, 7, 14, 15, 8, 9, 10, 11 };
        }

        int seed = (roomSlot * 31 + waveIdx * 17 + slotIdx * 7) & 0x7fffffff;
        for (int pass = 0; pass < 4; pass++)
        {
            int bandStart = pass * 4;
            for (int k = 0; k < 4; k++)
            {
                int idx = order[bandStart + ((seed + k) % 4)];
                double cx = roomCenter.X + px[idx];
                double cy = roomCenter.Y + py[idx];
                if (IsPointSafe(cx, cy, roomCenter, halfW, halfD, obsMinX, obsMaxX, obsMinY, obsMaxY, playerPos, usedPositions, minPlayerDist, minEnemySpacing, wallMargin))
                {
                    return new FVector { X = cx, Y = cy, Z = roomCenter.Z };
                }
            }
        }

        double maxX = halfW - wallMargin;
        double maxY = halfD - wallMargin;
        for (double gx = -maxX; gx <= maxX; gx += 220.0)
        {
            for (double gy = -maxY; gy <= maxY; gy += 220.0)
            {
                double cx = roomCenter.X + gx;
                double cy = roomCenter.Y + gy;
                if (IsPointSafe(cx, cy, roomCenter, halfW, halfD, obsMinX, obsMaxX, obsMinY, obsMaxY, playerPos, usedPositions, minPlayerDist, minEnemySpacing, wallMargin))
                {
                    return new FVector { X = cx, Y = cy, Z = roomCenter.Z };
                }
            }
        }

        double fx = roomCenter.X;
        double fy = roomCenter.Y;
        if (Math.Abs(fx - roomCenter.X) > maxX || Math.Abs(fy - roomCenter.Y) > maxY || IsInsideAnyObstacle(fx, fy, obsMinX, obsMaxX, obsMinY, obsMaxY, 20.0))
            WallOrCoverViolations++;
        double fpd = Math.Sqrt((fx - playerPos.X) * (fx - playerPos.X) + (fy - playerPos.Y) * (fy - playerPos.Y));
        if (fpd < minPlayerDist) FaceSpawnViolations++;
        if (usedPositions != null)
        {
            for (int i = 0; i < usedPositions.Count; i++)
            {
                double fed = Math.Sqrt((fx - usedPositions[i].X) * (fx - usedPositions[i].X) + (fy - usedPositions[i].Y) * (fy - usedPositions[i].Y));
                if (fed < minEnemySpacing) { OverlapViolations++; break; }
            }
        }
        return new FVector { X = fx, Y = fy, Z = roomCenter.Z };
    }
}
