using NeoRune;
using System;
using System.Collections.Generic;
using UE.CoreUObject;
using UE.Dungeons;
using UE.Engine;
using UE.NavigationSystem;

namespace RiftBossProbe;

/// <summary>
/// 0.4.6 Native Runtime 8-Room Whitebox Arena + 3-Layer Rift Void Enclosure Builder:
/// 1) Built at Z=+9500 (strictly inside Overworld's origin ANavMeshBoundsVolume [-2900..+11100] and far above KillZ=-6400)
///    so real Recast NavMesh tiles generate on the floor and around obstacles.
/// 2) Every cover obstacle is >=420cm tall (exceeding player JumpZ=1440 + MaxStepHeight=110 reach), uses
///    CanCharacterStepUpOn=ECB_No + WalkableSlope_Unwalkable (cannot be jumped onto), enables ECC_WorldStatic +
///    bGenerateOverlapEvents=true (blocks Overlap-based skeleton arrows and spider webs!), and mounts a
///    UDungeonsNavModifierComponent(UNavArea_Null) to carve clean NavMesh avoidance holes.
/// 3) Surrounds the room with a zero-collision, zero-shadow, zero-cull 3-layer Rift Void Enclosure positioned
///    below the kill volume. Stone walls enclose the slab; HandleKillzone remains a fallback.
/// 4) Records obstacle AABBs for 2D detour waypoint pathing if NavMesh tiles are ever still rebuilding.
/// </summary>
public partial class RiftArenaBuilder : UObject
{
    public List<AActor> SpawnedActors;
    public List<double> ObsMinX;
    public List<double> ObsMaxX;
    public List<double> ObsMinY;
    public List<double> ObsMaxY;
    public int BuiltRoomSlot;
    public double HalfWidth;
    public double HalfDepth;
    public int BuiltBlockCount;
    public int ObstacleCount;
    public int VoidEnclosureBlocksBuilt;
    public int NavModifiersMounted;

    public void EnsureLists()
    {
        if (SpawnedActors == null) SpawnedActors = new List<AActor>();
        if (ObsMinX == null) ObsMinX = new List<double>();
        if (ObsMaxX == null) ObsMaxX = new List<double>();
        if (ObsMinY == null) ObsMinY = new List<double>();
        if (ObsMaxY == null) ObsMaxY = new List<double>();
    }

    public void ClearArena()
    {
        EnsureLists();
        for (int i = 0; i < SpawnedActors.Count; i++)
        {
            var a = SpawnedActors[i];
            if (a != null && UKismetSystemLibrary.IsValid(a))
            {
                a.K2_DestroyActor();
            }
        }
        SpawnedActors.Clear();
        ObsMinX.Clear();
        ObsMaxX.Clear();
        ObsMinY.Clear();
        ObsMaxY.Clear();
        BuiltRoomSlot = 0;
        HalfWidth = 0.0;
        HalfDepth = 0.0;
        BuiltBlockCount = 0;
        ObstacleCount = 0;
        VoidEnclosureBlocksBuilt = 0;
        NavModifiersMounted = 0;
    }

    AStaticMeshActor SpawnPlayBlock(
        UObject ctx,
        UStaticMesh cubeMesh,
        UMaterialInterface mat,
        double x, double y, double z,
        double w, double d, double h,
        bool isCoverObstacle)
    {
        var loc = new FVector { X = x, Y = y, Z = z };
        var actor = World.Spawn(ctx, Unreal.ClassOf<AStaticMeshActor>(), loc) as AStaticMeshActor;
        if (actor == null) return null;

        actor.SetMobility(EComponentMobility.Movable);
        var comp = actor.StaticMeshComponent;
        if (comp != null && UKismetSystemLibrary.IsValid(comp))
        {
            comp.SetMobility(EComponentMobility.Movable);
            if (cubeMesh != null) comp.SetStaticMesh(cubeMesh);
            if (mat != null) comp.SetMaterial(0, mat);

            // CRITICAL 0.4.6 Projectile Blocking Fix:
            // BP_Projectile (skeleton arrows) and BP_SpiderWebProj collide with ECC_WorldStatic via ECR_Overlap
            // (OnOverlapBegin -> destroy on terrain hit), while SpiderWeb explicitly IGNORES WorldDynamic!
            // AStaticMeshActor defaults bGenerateOverlapEvents=false, so we MUST force ECC_WorldStatic + OverlapEvents=true.
            comp.SetCollisionEnabled(ECollisionEnabled.QueryAndPhysics);
            comp.SetCollisionProfileName("BlockAll", true);
            comp.SetCollisionObjectType(ECollisionChannel.ECC_WorldStatic);
            comp.SetCollisionResponseToAllChannels(ECollisionResponse.ECR_Block);
            comp.SetCollisionResponseToChannel(ECollisionChannel.ECC_GameTraceChannel9, ECollisionResponse.ECR_Block);
            comp.SetGenerateOverlapEvents(true);
            comp.bGenerateOverlapEvents = true;
            comp.bCanEverAffectNavigation = true;

            if (isCoverObstacle)
            {
                // Unjumpable tactical cover: block 110cm auto-step-up and make top surface unwalkable
                comp.CanCharacterStepUpOn = ECanBeCharacterBase.ECB_No;
                comp.SetWalkableSlopeOverride(new FWalkableSlopeOverride
                {
                    WalkableSlopeBehavior = EWalkableSlopeBehavior.WalkableSlope_Unwalkable,
                    WalkableSlopeAngle = 0f
                });
            }
        }

        actor.SetActorScale3D(new FVector { X = w / 100.0, Y = d / 100.0, Z = h / 100.0 });

        if (isCoverObstacle)
        {
            // Mount UDungeonsNavModifierComponent(UNavArea_Null) so Recast carves clean obstacle avoidance holes
            var navMod = actor.AddComponentByClass(
                Unreal.ClassOf<UDungeonsNavModifierComponent>(),
                false,
                new FTransform(),
                false
            ) as UDungeonsNavModifierComponent;
            if (navMod != null && UKismetSystemLibrary.IsValid(navMod))
            {
                navMod.SetAreaClass(Unreal.ClassOf<UNavArea_Null>());
                navMod.AreaClass = Unreal.ClassOf<UNavArea_Null>();
                navMod.FailsafeExtent = new FVector { X = w * 0.5 + 48.0, Y = d * 0.5 + 48.0, Z = h * 0.5 + 40.0 };
                navMod.RecalculateBounds();
                NavModifiersMounted++;
            }

            // Record padded obstacle AABB (65cm agent clearance) for 2D detour waypoint pathing
            double pad = 65.0;
            ObsMinX.Add(x - w * 0.5 - pad);
            ObsMaxX.Add(x + w * 0.5 + pad);
            ObsMinY.Add(y - d * 0.5 - pad);
            ObsMaxY.Add(y + d * 0.5 + pad);
            ObstacleCount++;
        }

        if (comp != null && UKismetSystemLibrary.IsValid(comp))
        {
            UDungeonsNavMeshUtil.UpdateSceneComponentNavMesh(comp);
        }

        SpawnedActors.Add(actor);
        BuiltBlockCount++;
        return actor;
    }

    AStaticMeshActor SpawnVoidBackdropBlock(
        UObject ctx,
        UStaticMesh cubeMesh,
        UMaterialInterface mat,
        bool tintUnlitAbyss,
        double x, double y, double z,
        double w, double d, double h)
    {
        var loc = new FVector { X = x, Y = y, Z = z };
        var actor = World.Spawn(ctx, Unreal.ClassOf<AStaticMeshActor>(), loc) as AStaticMeshActor;
        if (actor == null) return null;

        actor.SetMobility(EComponentMobility.Movable);
        var comp = actor.StaticMeshComponent;
        if (comp != null && UKismetSystemLibrary.IsValid(comp))
        {
            comp.SetMobility(EComponentMobility.Movable);
            if (cubeMesh != null) comp.SetStaticMesh(cubeMesh);
            if (mat != null)
            {
                if (tintUnlitAbyss)
                {
                    var mid = comp.CreateDynamicMaterialInstance(0, mat, "RiftVoidUnlit");
                    if (mid != null && UKismetSystemLibrary.IsValid(mid))
                    {
                        mid.SetVectorParameterValue("Colour", new FLinearColor { R = 0.010f, G = 0.004f, B = 0.024f, A = 1.0f });
                    }
                    else
                    {
                        comp.SetMaterial(0, mat);
                    }
                }
                else
                {
                    comp.SetMaterial(0, mat);
                }
            }
            // Strictly non-colliding, non-shadowing, non-navmesh, never distance-culled
            comp.SetCollisionEnabled(ECollisionEnabled.NoCollision);
            comp.SetCollisionProfileName("NoCollision", false);
            comp.SetGenerateOverlapEvents(false);
            comp.bGenerateOverlapEvents = false;
            comp.bCanEverAffectNavigation = false;
            comp.SetCastShadow(false);
            comp.SetAffectDynamicIndirectLighting(false);
            comp.SetAffectDistanceFieldLighting(false);
            comp.SetCullDistance(0f);
        }
        actor.SetActorScale3D(new FVector { X = w / 100.0, Y = d / 100.0, Z = h / 100.0 });
        SpawnedActors.Add(actor);
        VoidEnclosureBlocksBuilt++;
        return actor;
    }

    /// <summary>
    /// 055 · Builds 6-sided seamless overlapping Rift Void Enclosure strictly below AKillBlockVolume (-780cm):
    /// Layer 1: 6-sided Opaque Unlit deep-violet-black box (520m x 520m floor at Z-1650 + 4 overlapping walls + ceiling cap at Z+11500) -> 100% Overworld & sky occlusion from all edges/angles.
    /// Layer 2: Rift parallax starfield floor (MI_RiftPortal / VoxelMatVoid) at Z-1500 (150cm above Layer 1 -> zero Z-fighting).
    /// Layer 3: Abyssal fog veil (MI_RiftFog / Mi_DD_Depth) at Z-960 (540cm above Layer 2, 180cm below KillBlockVolume bottom at Z-780).
    /// </summary>
    void BuildVoidEnclosure(UObject ctx, UStaticMesh cubeMesh, double centerX, double centerY, double floorZ)
    {
        var matUnlit = Unreal.ObjectAt<UMaterialInterface>("/Game/Spicewood/Materials/Master/M_SolidColour_Unlit.M_SolidColour_Unlit");
        var matFallback = Unreal.ObjectAt<UMaterialInterface>("/Engine/BasicShapes/BasicShapeMaterial.BasicShapeMaterial");
        var matOpaque = matUnlit != null ? matUnlit : matFallback;
        bool useTint = matUnlit != null;

        // Layer 1: 6-sided seamless overlapping opaque abyssal enclosure (floor + 4 overlapping walls + ceiling cap)
        SpawnVoidBackdropBlock(ctx, cubeMesh, matOpaque, useTint, centerX, centerY, floorZ - 1650.0, 52000.0, 52000.0, 120.0);
        SpawnVoidBackdropBlock(ctx, cubeMesh, matOpaque, useTint, centerX - 24000.0, centerY, floorZ + 5000.0, 200.0, 52000.0, 14500.0);
        SpawnVoidBackdropBlock(ctx, cubeMesh, matOpaque, useTint, centerX + 24000.0, centerY, floorZ + 5000.0, 200.0, 52000.0, 14500.0);
        SpawnVoidBackdropBlock(ctx, cubeMesh, matOpaque, useTint, centerX, centerY - 24000.0, floorZ + 5000.0, 52000.0, 200.0, 14500.0);
        SpawnVoidBackdropBlock(ctx, cubeMesh, matOpaque, useTint, centerX, centerY + 24000.0, floorZ + 5000.0, 52000.0, 200.0, 14500.0);
        // 055 Ceiling cap prevents overworld sky bleed during high camera angles & room transitions
        SpawnVoidBackdropBlock(ctx, cubeMesh, matOpaque, useTint, centerX, centerY, floorZ + 11500.0, 52000.0, 52000.0, 120.0);

        // Layer 2: Native Rift parallax starfield floor (150cm above Layer 1 floor -> zero Z-fighting)
        var matPortal = Unreal.ObjectAt<UMaterialInterface>("/Game/Spicewood/Art/Blueprints/Rift/Materials/MI_RiftPortal.MI_RiftPortal");
        if (matPortal == null)
        {
            matPortal = Unreal.ObjectAt<UMaterialInterface>("/Game/Spicewood/Materials/Legacy/VoxelMat/VoxelMatVoid.VoxelMatVoid");
        }
        if (matPortal != null)
        {
            SpawnVoidBackdropBlock(ctx, cubeMesh, matPortal, false, centerX, centerY, floorZ - 1500.0, 36000.0, 36000.0, 20.0);
        }

        // Layer 3: Translucent Rift abyss fog veil at Z-960 (540cm above Layer 2, 180cm below AKillBlockVolume bottom at Z-780)
        var matFog = Unreal.ObjectAt<UMaterialInterface>("/Game/Spicewood/Art/Blueprints/Rift/Materials/MI_RiftFog.MI_RiftFog");
        if (matFog == null)
        {
            matFog = Unreal.ObjectAt<UMaterialInterface>("/Game/Spicewood/Art/Environment/DeepDark/Props/DepthFade/Mi_DD_Depth.Mi_DD_Depth");
        }
        if (matFog != null)
        {
            SpawnVoidBackdropBlock(ctx, cubeMesh, matFog, false, centerX, centerY, floorZ - 960.0, 24000.0, 24000.0, 10.0);
        }
    }

    static bool SegmentIntersectsBox2D(double x0, double y0, double x1, double y1, double minX, double maxX, double minY, double maxY)
    {
        double dx = x1 - x0;
        double dy = y1 - y0;
        double tMin = 0.0;
        double tMax = 1.0;

        if (Math.Abs(dx) < 1e-6)
        {
            if (x0 < minX || x0 > maxX) return false;
        }
        else
        {
            double inv = 1.0 / dx;
            double t1 = (minX - x0) * inv;
            double t2 = (maxX - x0) * inv;
            if (t1 > t2) { double tmp = t1; t1 = t2; t2 = tmp; }
            if (t1 > tMin) tMin = t1;
            if (t2 < tMax) tMax = t2;
            if (tMin > tMax) return false;
        }

        if (Math.Abs(dy) < 1e-6)
        {
            if (y0 < minY || y0 > maxY) return false;
        }
        else
        {
            double inv = 1.0 / dy;
            double t1 = (minY - y0) * inv;
            double t2 = (maxY - y0) * inv;
            if (t1 > t2) { double tmp = t1; t1 = t2; t2 = tmp; }
            if (t1 > tMin) tMin = t1;
            if (t2 < tMax) tMax = t2;
            if (tMin > tMax) return false;
        }
        return true;
    }

    /// <summary>
    /// 2D obstacle-avoidance detour waypoint solver (used only as fallback when Recast NavMesh tiles are not yet ready).
    /// Returns true if an obstacle blocks the direct line from (fromX,fromY) to (toX,toY) and outputs the optimal corner detour waypoint.
    /// </summary>
    public bool TryComputeDetourWaypoint(double fromX, double fromY, double toX, double toY, out double wpX, out double wpY)
    {
        EnsureLists();
        wpX = toX;
        wpY = toY;
        int hitIdx = -1;
        double bestHitDistSq = double.MaxValue;

        for (int i = 0; i < ObsMinX.Count; i++)
        {
            if (!SegmentIntersectsBox2D(fromX, fromY, toX, toY, ObsMinX[i], ObsMaxX[i], ObsMinY[i], ObsMaxY[i]))
                continue;
            double cx = (ObsMinX[i] + ObsMaxX[i]) * 0.5;
            double cy = (ObsMinY[i] + ObsMaxY[i]) * 0.5;
            double dSq = (cx - fromX) * (cx - fromX) + (cy - fromY) * (cy - fromY);
            if (dSq < bestHitDistSq)
            {
                bestHitDistSq = dSq;
                hitIdx = i;
            }
        }
        if (hitIdx < 0) return false;

        // Evaluate 4 padded corners around the blocking obstacle and pick the shortest clear detour
        double pad = 55.0;
        double[] cxs = { ObsMinX[hitIdx] - pad, ObsMaxX[hitIdx] + pad, ObsMinX[hitIdx] - pad, ObsMaxX[hitIdx] + pad };
        double[] cys = { ObsMinY[hitIdx] - pad, ObsMinY[hitIdx] - pad, ObsMaxY[hitIdx] + pad, ObsMaxY[hitIdx] + pad };

        double bestCost = double.MaxValue;
        for (int k = 0; k < 4; k++)
        {
            double d1 = Math.Sqrt((cxs[k] - fromX) * (cxs[k] - fromX) + (cys[k] - fromY) * (cys[k] - fromY));
            double d2 = Math.Sqrt((toX - cxs[k]) * (toX - cxs[k]) + (toY - cys[k]) * (toY - cys[k]));
            double cost = d1 + d2;
            if (cost < bestCost)
            {
                bestCost = cost;
                wpX = cxs[k];
                wpY = cys[k];
            }
        }
        return true;
    }

    /// <summary>
    /// Builds one of 8 distinct flat whitebox rooms at (centerX, centerY, floorZ) with:
    /// - Open perimeters (zero air walls) for official fall-respawn testing
    /// - 420cm-520cm unjumpable projectile-blocking tactical cover blocks with NavModifier holes
    /// - 3-layer Rift Void Enclosure completely occluding the Overworld below
    /// </summary>
    double notchX;
    double notchY;

    public bool OutsideNotch(double x, double y)
    {
        return BuiltRoomSlot == 2 && x > notchX && y > notchY;
    }

    public bool ClearLanding(double x, double y)
    {
        if (OutsideNotch(x,y)) return false;
        for (int i = 0; i < ObsMinX.Count; i++)
        {
            if (x >= ObsMinX[i] && x <= ObsMaxX[i] && y >= ObsMinY[i] && y <= ObsMaxY[i]) return false;
        }
        return true;
    }

    // Project onto the inset floor first. At a blocked corner compare the nearest
    // accessible faces of the padded obstacles, including the four perimeter walls.
    public bool FindLanding(FVector center, FVector pos, out FVector landing)
    {
        landing = center;
        if (BuiltRoomSlot == 0) return false;
        double lx = center.X - HalfWidth + 110.0;
        double hx = center.X + HalfWidth - 110.0;
        double ly = center.Y - HalfDepth + 110.0;
        double hy = center.Y + HalfDepth - 110.0;
        double x = pos.X < lx ? lx : (pos.X > hx ? hx : pos.X);
        double y = pos.Y < ly ? ly : (pos.Y > hy ? hy : pos.Y);
        if (ClearLanding(x, y))
        {
            landing = new FVector { X = x, Y = y, Z = center.Z };
            return true;
        }
        double best = -1.0;
        for (int i = 0; i < ObsMinX.Count; i++)
        {
            for (int side = 0; side < 4; side++)
            {
                double px = side == 0 ? ObsMinX[i] - 48.0 : (side == 1 ? ObsMaxX[i] + 48.0 : x);
                double py = side == 2 ? ObsMinY[i] - 48.0 : (side == 3 ? ObsMaxY[i] + 48.0 : y);
                if (px < lx || px > hx || py < ly || py > hy || !ClearLanding(px, py)) continue;
                double distance = (px - pos.X) * (px - pos.X) + (py - pos.Y) * (py - pos.Y);
                if (best < 0.0 || distance < best)
                {
                    best = distance;
                    landing = new FVector { X = px, Y = py, Z = center.Z };
                }
            }
        }
        return best >= 0.0;
    }

    public bool BuildRoom(UObject ctx, int roomSlot, double centerX, double centerY, double floorZ)
    {
        EnsureLists();
        ClearArena();

        var cubeMesh = Unreal.ObjectAt<UStaticMesh>("/Engine/BasicShapes/Cube.Cube");
        var matBase = Unreal.ObjectAt<UMaterialInterface>("/Engine/BasicShapes/BasicShapeMaterial.BasicShapeMaterial");
        var matStone = Unreal.ObjectAt<UMaterialInterface>("/Game/Spicewood/Art/Characters/Enemies/Illagers/Geomancer/GeomancerWallPillar/MI_StoneBlock.MI_StoneBlock");
        var matRedstone = Unreal.ObjectAt<UMaterialInterface>("/Game/Spicewood/Art/Characters/Enemies/Bosses/Monstrosities/Redstone/MI_Monstrosity_RedStone.MI_Monstrosity_RedStone");

        UMaterialInterface floorMat = (roomSlot == 4 || roomSlot == 8) ? (matStone != null ? matStone : matBase) : (matBase != null ? matBase : matStone);
        UMaterialInterface pillarMat = (roomSlot == 4 || roomSlot == 8) ? (matRedstone != null ? matRedstone : matStone) : (matStone != null ? matStone : matBase);
        UMaterialInterface accentMat = matRedstone != null ? matRedstone : pillarMat;

        double w = roomSlot == 8 ? 5200.0 : (roomSlot == 4 ? 4600.0 : 3600.0);
        double d = roomSlot == 8 ? 4000.0 : (roomSlot == 4 ? 3600.0 : 2800.0);
        double halfW = w * 0.5;
        double halfD = d * 0.5;

        // 0. Build 3-layer Rift Void Enclosure FIRST so Overworld is 100% occluded from every angle
        BuildVoidEnclosure(ctx, cubeMesh, centerX, centerY, floorZ);

        // 1. Primary flat solid floor slab (top surface = floorZ, thickness = 100cm)
        // R2 is the union of two slabs. Leave a 600 cm square out of the NE corner.
        bool cut = roomSlot == 2;
        notchX = centerX + halfW - 600;
        notchY = centerY + halfD - 600;
        double inset = cut ? 600.0 : 0.0;
        var floor = SpawnPlayBlock(ctx, cubeMesh, floorMat, centerX, centerY - inset * 0.5, floorZ - 50.0, w, d - inset, 100.0, false);
        if (floor == null || (cut && SpawnPlayBlock(ctx, cubeMesh, floorMat, centerX - 300.0, notchY + 300.0, floorZ - 50.0, w - 600.0, 600.0, 100.0, false) == null))
        {
            ClearArena();
            return false;
        }

        // 2. Entry platform marker on the west side (flush with floor)
        double entryOffX = roomSlot == 8 ? -2280.0 : (roomSlot == 4 ? -1980.0 : (roomSlot == 1 ? EntryX : -1480.0));
        SpawnPlayBlock(ctx, cubeMesh, pillarMat, centerX + entryOffX, centerY, floorZ - 44.0, 420.0, 520.0, 100.0, false);

        // Keep the inner faces flush with the slab. The long sides cap both corners.
        var stone = matStone != null ? matStone : matBase;
        if (roomSlot == 1)
        {
            if (!BuildSharedRoom(ctx, cubeMesh, stone, pillarMat, centerX, centerY, floorZ))
            {
                ClearArena();
                return false;
            }
        }
        else
        for (int side = -1; side <= 1; side += 2)
        {
            double trim = side > 0 ? inset : 0.0;
            var end = SpawnPlayBlock(ctx, cubeMesh, stone, centerX + side * (halfW + 60.0), centerY - trim * 0.5, floorZ + 260.0, 120.0, d - trim, 520.0, true);
            var bank = SpawnPlayBlock(ctx, cubeMesh, stone, centerX - trim * 0.5, centerY + side * (halfD + 60.0), floorZ + 260.0, w + 240.0 - trim, 120.0, 520.0, true);
            if (end == null || bank == null)
            {
                ClearArena();
                return false;
            }
        }

        if (cut && (SpawnPlayBlock(ctx, cubeMesh, stone, notchX + 60.0, notchY + 360.0, floorZ + 260.0, 120.0, 480.0, 520.0, true) == null ||
            SpawnPlayBlock(ctx, cubeMesh, stone, notchX + 360.0, notchY + 60.0, floorZ + 260.0, 720.0, 120.0, 520.0, true) == null))
        {
            ClearArena();
            return false;
        }

        // Corner beacons remain inside the perimeter.
        double cx = halfW - 110.0;
        double cy = halfD - 110.0;
        SpawnPlayBlock(ctx, cubeMesh, pillarMat, centerX - cx, centerY - cy, floorZ + 210.0, 160.0, 160.0, 420.0, true);
        SpawnPlayBlock(ctx, cubeMesh, pillarMat, centerX - cx, centerY + cy, floorZ + 210.0, 160.0, 160.0, 420.0, true);
        SpawnPlayBlock(ctx, cubeMesh, pillarMat, centerX + cx, centerY - cy, floorZ + 210.0, 160.0, 160.0, 420.0, true);
        if (!cut) SpawnPlayBlock(ctx, cubeMesh, pillarMat, centerX + cx, centerY + cy, floorZ + 210.0, 160.0, 160.0, 420.0, true);

        // 4. Distinct tactical cover/architecture (>=420cm tall so unjumpable & blocks arrows/spider webs!)
        if (roomSlot == 2)
        {
            // R2-AshChannel: Tall flanking cover walls creating a central tactical corridor
            SpawnPlayBlock(ctx, cubeMesh, pillarMat, centerX - 100.0, centerY - 720.0, floorZ + 210.0, 760.0, 180.0, 420.0, true);
            SpawnPlayBlock(ctx, cubeMesh, pillarMat, centerX - 100.0, centerY + 720.0, floorZ + 210.0, 760.0, 180.0, 420.0, true);
            SpawnPlayBlock(ctx, cubeMesh, pillarMat, centerX + 760.0, centerY - 460.0, floorZ + 220.0, 200.0, 200.0, 440.0, true);
            SpawnPlayBlock(ctx, cubeMesh, pillarMat, centerX + 760.0, centerY + 460.0, floorZ + 220.0, 200.0, 200.0, 440.0, true);
        }
        else if (roomSlot == 3)
        {
            // R3-CinderVault: 4 tall diagonal vault pillars + flush central dais
            SpawnPlayBlock(ctx, cubeMesh, pillarMat, centerX - 520.0, centerY - 640.0, floorZ + 220.0, 220.0, 220.0, 440.0, true);
            SpawnPlayBlock(ctx, cubeMesh, pillarMat, centerX - 520.0, centerY + 640.0, floorZ + 220.0, 220.0, 220.0, 440.0, true);
            SpawnPlayBlock(ctx, cubeMesh, pillarMat, centerX + 520.0, centerY - 640.0, floorZ + 220.0, 220.0, 220.0, 440.0, true);
            SpawnPlayBlock(ctx, cubeMesh, pillarMat, centerX + 520.0, centerY + 640.0, floorZ + 220.0, 220.0, 220.0, 440.0, true);
            SpawnPlayBlock(ctx, cubeMesh, accentMat, centerX, centerY, floorZ - 38.0, 620.0, 620.0, 100.0, false);
        }
        else if (roomSlot == 4)
        {
            // R4-MidBossSluice: Grand redstone Boss altar + 4 tall outer sanctuary columns
            SpawnPlayBlock(ctx, cubeMesh, accentMat, centerX + 350.0, centerY, floorZ - 36.0, 760.0, 760.0, 100.0, false);
            SpawnPlayBlock(ctx, cubeMesh, pillarMat, centerX - 720.0, centerY - 960.0, floorZ + 240.0, 240.0, 240.0, 480.0, true);
            SpawnPlayBlock(ctx, cubeMesh, pillarMat, centerX - 720.0, centerY + 960.0, floorZ + 240.0, 240.0, 240.0, 480.0, true);
            SpawnPlayBlock(ctx, cubeMesh, pillarMat, centerX + 960.0, centerY - 960.0, floorZ + 240.0, 240.0, 240.0, 480.0, true);
            SpawnPlayBlock(ctx, cubeMesh, pillarMat, centerX + 960.0, centerY + 960.0, floorZ + 240.0, 240.0, 240.0, 480.0, true);
        }
        else if (roomSlot == 5)
        {
            // R5-ScorchedBridge: 3 tall staggered cover barriers across bridge span
            SpawnPlayBlock(ctx, cubeMesh, pillarMat, centerX - 420.0, centerY, floorZ + 210.0, 180.0, 560.0, 420.0, true);
            SpawnPlayBlock(ctx, cubeMesh, pillarMat, centerX + 380.0, centerY - 620.0, floorZ + 210.0, 180.0, 460.0, 420.0, true);
            SpawnPlayBlock(ctx, cubeMesh, pillarMat, centerX + 380.0, centerY + 620.0, floorZ + 210.0, 180.0, 460.0, 420.0, true);
        }
        else if (roomSlot == 6)
        {
            // R6-SlagBasin: Twin tall central monoliths + flush redstone floor trim
            SpawnPlayBlock(ctx, cubeMesh, pillarMat, centerX, centerY - 520.0, floorZ + 230.0, 260.0, 260.0, 460.0, true);
            SpawnPlayBlock(ctx, cubeMesh, pillarMat, centerX, centerY + 520.0, floorZ + 230.0, 260.0, 260.0, 460.0, true);
            SpawnPlayBlock(ctx, cubeMesh, accentMat, centerX + 680.0, centerY, floorZ - 40.0, 520.0, 960.0, 100.0, false);
        }
        else if (roomSlot == 7)
        {
            // R7-ObsidianWeir: 6-pillar tall tactical colonnade
            SpawnPlayBlock(ctx, cubeMesh, accentMat, centerX - 640.0, centerY - 760.0, floorZ + 220.0, 200.0, 200.0, 440.0, true);
            SpawnPlayBlock(ctx, cubeMesh, accentMat, centerX - 640.0, centerY + 760.0, floorZ + 220.0, 200.0, 200.0, 440.0, true);
            SpawnPlayBlock(ctx, cubeMesh, accentMat, centerX + 120.0, centerY - 760.0, floorZ + 220.0, 200.0, 200.0, 440.0, true);
            SpawnPlayBlock(ctx, cubeMesh, accentMat, centerX + 120.0, centerY + 760.0, floorZ + 220.0, 200.0, 200.0, 440.0, true);
            SpawnPlayBlock(ctx, cubeMesh, accentMat, centerX + 860.0, centerY - 520.0, floorZ + 220.0, 200.0, 200.0, 440.0, true);
            SpawnPlayBlock(ctx, cubeMesh, accentMat, centerX + 860.0, centerY + 520.0, floorZ + 220.0, 200.0, 200.0, 440.0, true);
        }
        else
        {
            // R8-FinalBossCore: Grand crimson Boss sanctuary with 6 tall perimeter pillars & raised core
            SpawnPlayBlock(ctx, cubeMesh, accentMat, centerX + 350.0, centerY, floorZ - 34.0, 960.0, 960.0, 100.0, false);
            SpawnPlayBlock(ctx, cubeMesh, pillarMat, centerX - 1100.0, centerY - 1150.0, floorZ + 260.0, 260.0, 260.0, 520.0, true);
            SpawnPlayBlock(ctx, cubeMesh, pillarMat, centerX - 1100.0, centerY + 1150.0, floorZ + 260.0, 260.0, 260.0, 520.0, true);
            SpawnPlayBlock(ctx, cubeMesh, pillarMat, centerX + 100.0, centerY - 1250.0, floorZ + 260.0, 260.0, 260.0, 520.0, true);
            SpawnPlayBlock(ctx, cubeMesh, pillarMat, centerX + 100.0, centerY + 1250.0, floorZ + 260.0, 260.0, 260.0, 520.0, true);
            SpawnPlayBlock(ctx, cubeMesh, pillarMat, centerX + 1250.0, centerY - 1150.0, floorZ + 260.0, 260.0, 260.0, 520.0, true);
            SpawnPlayBlock(ctx, cubeMesh, pillarMat, centerX + 1250.0, centerY + 1150.0, floorZ + 260.0, 260.0, 260.0, 520.0, true);
        }

        HalfWidth = halfW;
        HalfDepth = halfD;
        BuiltRoomSlot = roomSlot;
        return true;
    }
}
