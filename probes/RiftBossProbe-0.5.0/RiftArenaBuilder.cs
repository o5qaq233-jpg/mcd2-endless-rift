using NeoRune;
using System;
using System.Collections.Generic;
using UE.CoreUObject;
using UE.Dungeons;
using UE.Engine;
using UE.NavigationSystem;

namespace RiftBossProbe;

/// <summary>0.5.0 Streamlined 8-room whitebox builder + 6-sided void enclosure + temporary Overworld return safety pad.</summary>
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
    double notchX;
    double notchY;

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
            if (SpawnedActors[i] != null && UKismetSystemLibrary.IsValid(SpawnedActors[i])) SpawnedActors[i].K2_DestroyActor();
        SpawnedActors.Clear(); ObsMinX.Clear(); ObsMaxX.Clear(); ObsMinY.Clear(); ObsMaxY.Clear();
        BuiltRoomSlot = 0; HalfWidth = 0; HalfDepth = 0; BuiltBlockCount = 0; ObstacleCount = 0; VoidEnclosureBlocksBuilt = 0; NavModifiersMounted = 0;
    }

    public AStaticMeshActor SpawnReturnSafetyPad(UObject ctx, FVector anchor)
    {
        var cube = Unreal.ObjectAt<UStaticMesh>("/Engine/BasicShapes/Cube.Cube");
        var mat = Unreal.ObjectAt<UMaterialInterface>("/Engine/BasicShapes/BasicShapeMaterial.BasicShapeMaterial");
        var loc = new FVector { X = anchor.X, Y = anchor.Y, Z = anchor.Z - 65.0 };
        var actor = World.Spawn(ctx, Unreal.ClassOf<AStaticMeshActor>(), loc) as AStaticMeshActor;
        if (actor == null) return null;
        actor.SetMobility(EComponentMobility.Movable);
        var comp = actor.StaticMeshComponent;
        if (comp != null && UKismetSystemLibrary.IsValid(comp))
        {
            comp.SetMobility(EComponentMobility.Movable);
            if (cube != null) comp.SetStaticMesh(cube);
            if (mat != null) comp.SetMaterial(0, mat);
            comp.SetCollisionEnabled(ECollisionEnabled.QueryAndPhysics);
            comp.SetCollisionProfileName("BlockAll", true);
            comp.SetCollisionObjectType(ECollisionChannel.ECC_WorldStatic);
            comp.SetVisibility(false, true);
        }
        actor.SetActorScale3D(new FVector { X = 6.0, Y = 6.0, Z = 0.6 });
        return actor;
    }

    AStaticMeshActor SpawnPlayBlock(UObject ctx, UStaticMesh cube, UMaterialInterface mat, double x, double y, double z, double w, double d, double h, bool isCover)
    {
        var actor = World.Spawn(ctx, Unreal.ClassOf<AStaticMeshActor>(), new FVector { X = x, Y = y, Z = z }) as AStaticMeshActor;
        if (actor == null) return null;
        actor.SetMobility(EComponentMobility.Movable);
        var comp = actor.StaticMeshComponent;
        if (comp != null && UKismetSystemLibrary.IsValid(comp))
        {
            comp.SetMobility(EComponentMobility.Movable);
            if (cube != null) comp.SetStaticMesh(cube);
            if (mat != null) comp.SetMaterial(0, mat);
            comp.SetCollisionEnabled(ECollisionEnabled.QueryAndPhysics);
            comp.SetCollisionProfileName("BlockAll", true);
            comp.SetCollisionObjectType(ECollisionChannel.ECC_WorldStatic);
            comp.SetCollisionResponseToAllChannels(ECollisionResponse.ECR_Block);
            comp.SetCollisionResponseToChannel(ECollisionChannel.ECC_GameTraceChannel9, ECollisionResponse.ECR_Block);
            comp.SetGenerateOverlapEvents(true);
            comp.bGenerateOverlapEvents = true;
            comp.bCanEverAffectNavigation = true;
            if (isCover)
            {
                comp.CanCharacterStepUpOn = ECanBeCharacterBase.ECB_No;
                comp.SetWalkableSlopeOverride(new FWalkableSlopeOverride { WalkableSlopeBehavior = EWalkableSlopeBehavior.WalkableSlope_Unwalkable, WalkableSlopeAngle = 0f });
            }
        }
        actor.SetActorScale3D(new FVector { X = w / 100.0, Y = d / 100.0, Z = h / 100.0 });
        if (isCover)
        {
            var navMod = actor.AddComponentByClass(Unreal.ClassOf<UDungeonsNavModifierComponent>(), false, new FTransform(), false) as UDungeonsNavModifierComponent;
            if (navMod != null && UKismetSystemLibrary.IsValid(navMod))
            {
                navMod.SetAreaClass(Unreal.ClassOf<UNavArea_Null>());
                navMod.AreaClass = Unreal.ClassOf<UNavArea_Null>();
                navMod.FailsafeExtent = new FVector { X = w * 0.5 + 48.0, Y = d * 0.5 + 48.0, Z = h * 0.5 + 40.0 };
                navMod.RecalculateBounds();
                NavModifiersMounted++;
            }
            ObsMinX.Add(x - w * 0.5 - 65.0); ObsMaxX.Add(x + w * 0.5 + 65.0);
            ObsMinY.Add(y - d * 0.5 - 65.0); ObsMaxY.Add(y + d * 0.5 + 65.0);
            ObstacleCount++;
        }
        if (comp != null && UKismetSystemLibrary.IsValid(comp)) UDungeonsNavMeshUtil.UpdateSceneComponentNavMesh(comp);
        SpawnedActors.Add(actor);
        BuiltBlockCount++;
        return actor;
    }

    AStaticMeshActor SpawnVoidBlock(UObject ctx, UStaticMesh cube, UMaterialInterface mat, bool tint, double x, double y, double z, double w, double d, double h)
    {
        var actor = World.Spawn(ctx, Unreal.ClassOf<AStaticMeshActor>(), new FVector { X = x, Y = y, Z = z }) as AStaticMeshActor;
        if (actor == null) return null;
        actor.SetMobility(EComponentMobility.Movable);
        var comp = actor.StaticMeshComponent;
        if (comp != null && UKismetSystemLibrary.IsValid(comp))
        {
            comp.SetMobility(EComponentMobility.Movable);
            if (cube != null) comp.SetStaticMesh(cube);
            if (mat != null)
            {
                var mid = tint ? comp.CreateDynamicMaterialInstance(0, mat, "RiftVoidUnlit") : null;
                if (mid != null && UKismetSystemLibrary.IsValid(mid)) mid.SetVectorParameterValue("Colour", new FLinearColor { R = 0.010f, G = 0.004f, B = 0.024f, A = 1f });
                else comp.SetMaterial(0, mat);
            }
            comp.SetCollisionEnabled(ECollisionEnabled.NoCollision);
            comp.SetCollisionProfileName("NoCollision", false);
            comp.SetGenerateOverlapEvents(false); comp.bGenerateOverlapEvents = false; comp.bCanEverAffectNavigation = false;
            comp.SetCastShadow(false); comp.SetAffectDynamicIndirectLighting(false); comp.SetAffectDistanceFieldLighting(false); comp.SetCullDistance(0f);
        }
        actor.SetActorScale3D(new FVector { X = w / 100.0, Y = d / 100.0, Z = h / 100.0 });
        SpawnedActors.Add(actor);
        VoidEnclosureBlocksBuilt++;
        return actor;
    }

    void BuildVoidEnclosure(UObject ctx, UStaticMesh cube, double cx, double cy, double fz)
    {
        var matUnlit = Unreal.ObjectAt<UMaterialInterface>("/Game/Spicewood/Materials/Master/M_SolidColour_Unlit.M_SolidColour_Unlit");
        var matOpaque = matUnlit ?? Unreal.ObjectAt<UMaterialInterface>("/Engine/BasicShapes/BasicShapeMaterial.BasicShapeMaterial");
        bool tint = matUnlit != null;
        SpawnVoidBlock(ctx, cube, matOpaque, tint, cx, cy, fz - 1650.0, 52000, 52000, 120);
        SpawnVoidBlock(ctx, cube, matOpaque, tint, cx - 24000, cy, fz + 5000, 200, 52000, 14500);
        SpawnVoidBlock(ctx, cube, matOpaque, tint, cx + 24000, cy, fz + 5000, 200, 52000, 14500);
        SpawnVoidBlock(ctx, cube, matOpaque, tint, cx, cy - 24000, fz + 5000, 52000, 200, 14500);
        SpawnVoidBlock(ctx, cube, matOpaque, tint, cx, cy + 24000, fz + 5000, 52000, 200, 14500);
        SpawnVoidBlock(ctx, cube, matOpaque, tint, cx, cy, fz + 11500, 52000, 52000, 120);
        var matPortal = Unreal.ObjectAt<UMaterialInterface>("/Game/Spicewood/Art/Blueprints/Rift/Materials/MI_RiftPortal.MI_RiftPortal")
            ?? Unreal.ObjectAt<UMaterialInterface>("/Game/Spicewood/Materials/Legacy/VoxelMat/VoxelMatVoid.VoxelMatVoid");
        if (matPortal != null) SpawnVoidBlock(ctx, cube, matPortal, false, cx, cy, fz - 1500, 36000, 36000, 20);
        var matFog = Unreal.ObjectAt<UMaterialInterface>("/Game/Spicewood/Art/Blueprints/Rift/Materials/MI_RiftFog.MI_RiftFog")
            ?? Unreal.ObjectAt<UMaterialInterface>("/Game/Spicewood/Art/Environment/DeepDark/Props/DepthFade/Mi_DD_Depth.Mi_DD_Depth");
        if (matFog != null) SpawnVoidBlock(ctx, cube, matFog, false, cx, cy, fz - 960, 24000, 24000, 10);
    }

    static bool SegBox(double x0, double y0, double x1, double y1, double minX, double maxX, double minY, double maxY)
    {
        double dx = x1 - x0, dy = y1 - y0, tMin = 0.0, tMax = 1.0;
        if (Math.Abs(dx) < 1e-6) { if (x0 < minX || x0 > maxX) return false; }
        else { double a = (minX - x0) / dx, b = (maxX - x0) / dx; if (a > b) { double t = a; a = b; b = t; } if (a > tMin) tMin = a; if (b < tMax) tMax = b; if (tMin > tMax) return false; }
        if (Math.Abs(dy) < 1e-6) { if (y0 < minY || y0 > maxY) return false; }
        else { double a = (minY - y0) / dy, b = (maxY - y0) / dy; if (a > b) { double t = a; a = b; b = t; } if (a > tMin) tMin = a; if (b < tMax) tMax = b; if (tMin > tMax) return false; }
        return true;
    }

    public bool TryComputeDetourWaypoint(double fx, double fy, double tx, double ty, out double wpX, out double wpY)
    {
        EnsureLists();
        wpX = tx; wpY = ty;
        int hit = -1; double bestD = double.MaxValue;
        for (int i = 0; i < ObsMinX.Count; i++)
        {
            if (!SegBox(fx, fy, tx, ty, ObsMinX[i], ObsMaxX[i], ObsMinY[i], ObsMaxY[i])) continue;
            double cx = (ObsMinX[i] + ObsMaxX[i]) * 0.5, cy = (ObsMinY[i] + ObsMaxY[i]) * 0.5;
            double d = (cx - fx) * (cx - fx) + (cy - fy) * (cy - fy);
            if (d < bestD) { bestD = d; hit = i; }
        }
        if (hit < 0) return false;
        double[] cxs = { ObsMinX[hit] - 55, ObsMaxX[hit] + 55, ObsMinX[hit] - 55, ObsMaxX[hit] + 55 };
        double[] cys = { ObsMinY[hit] - 55, ObsMinY[hit] - 55, ObsMaxY[hit] + 55, ObsMaxY[hit] + 55 };
        double bestCost = double.MaxValue;
        for (int k = 0; k < 4; k++)
        {
            double c = Math.Sqrt((cxs[k] - fx) * (cxs[k] - fx) + (cys[k] - fy) * (cys[k] - fy)) + Math.Sqrt((tx - cxs[k]) * (tx - cxs[k]) + (ty - cys[k]) * (ty - cys[k]));
            if (c < bestCost) { bestCost = c; wpX = cxs[k]; wpY = cys[k]; }
        }
        return true;
    }

    public bool OutsideNotch(double x, double y) { return BuiltRoomSlot == 2 && x > notchX && y > notchY; }

    public bool ClearLanding(double x, double y)
    {
        if (OutsideNotch(x, y)) return false;
        for (int i = 0; i < ObsMinX.Count; i++) if (x >= ObsMinX[i] && x <= ObsMaxX[i] && y >= ObsMinY[i] && y <= ObsMaxY[i]) return false;
        return true;
    }

    public bool FindLanding(FVector center, FVector pos, out FVector landing)
    {
        landing = center;
        if (BuiltRoomSlot == 0) return false;
        double lx = center.X - HalfWidth + 110, hx = center.X + HalfWidth - 110, ly = center.Y - HalfDepth + 110, hy = center.Y + HalfDepth - 110;
        double x = pos.X < lx ? lx : (pos.X > hx ? hx : pos.X), y = pos.Y < ly ? ly : (pos.Y > hy ? hy : pos.Y);
        if (ClearLanding(x, y)) { landing = new FVector { X = x, Y = y, Z = center.Z }; return true; }
        double best = -1;
        for (int i = 0; i < ObsMinX.Count; i++)
            for (int s = 0; s < 4; s++)
            {
                double px = s == 0 ? ObsMinX[i] - 48 : (s == 1 ? ObsMaxX[i] + 48 : x);
                double py = s == 2 ? ObsMinY[i] - 48 : (s == 3 ? ObsMaxY[i] + 48 : y);
                if (px < lx || px > hx || py < ly || py > hy || !ClearLanding(px, py)) continue;
                double d = (px - pos.X) * (px - pos.X) + (py - pos.Y) * (py - pos.Y);
                if (best < 0 || d < best) { best = d; landing = new FVector { X = px, Y = py, Z = center.Z }; }
            }
        return best >= 0;
    }

    public bool BuildRoom(UObject ctx, int slot, double cx, double cy, double fz)
    {
        EnsureLists();
        ClearArena();
        var cube = Unreal.ObjectAt<UStaticMesh>("/Engine/BasicShapes/Cube.Cube");
        var matBase = Unreal.ObjectAt<UMaterialInterface>("/Engine/BasicShapes/BasicShapeMaterial.BasicShapeMaterial");
        var matStone = Unreal.ObjectAt<UMaterialInterface>("/Game/Spicewood/Art/Characters/Enemies/Illagers/Geomancer/GeomancerWallPillar/MI_StoneBlock.MI_StoneBlock");
        var matRed = Unreal.ObjectAt<UMaterialInterface>("/Game/Spicewood/Art/Characters/Enemies/Bosses/Monstrosities/Redstone/MI_Monstrosity_RedStone.MI_Monstrosity_RedStone");
        var floorMat = (slot == 4 || slot == 8) ? (matStone ?? matBase) : (matBase ?? matStone);
        var pillarMat = (slot == 4 || slot == 8) ? (matRed ?? matStone ?? matBase) : (matStone ?? matBase);
        var accentMat = matRed ?? pillarMat;
        var stone = matStone ?? matBase;

        double w = slot == 8 ? 5200 : (slot == 4 ? 4600 : 3600);
        double d = slot == 8 ? 4000 : (slot == 4 ? 3600 : 2800);
        double hw = w * 0.5, hd = d * 0.5;
        BuildVoidEnclosure(ctx, cube, cx, cy, fz);

        bool cut = slot == 2;
        notchX = cx + hw - 600; notchY = cy + hd - 600;
        double inset = cut ? 600 : 0;
        if (SpawnPlayBlock(ctx, cube, floorMat, cx, cy - inset * 0.5, fz - 50, w, d - inset, 100, false) == null ||
            (cut && SpawnPlayBlock(ctx, cube, floorMat, cx - 300, notchY + 300, fz - 50, w - 600, 600, 100, false) == null)) { ClearArena(); return false; }

        double entryOff = slot == 8 ? -2280 : (slot == 4 ? -1980 : (slot == 1 ? EntryX : -1480));
        SpawnPlayBlock(ctx, cube, pillarMat, cx + entryOff, cy, fz - 44, 420, 520, 100, false);

        if (slot == 1) { if (!BuildSharedRoom(ctx, cube, stone, pillarMat, cx, cy, fz)) { ClearArena(); return false; } }
        else
            for (int side = -1; side <= 1; side += 2)
            {
                double trim = side > 0 ? inset : 0;
                if (SpawnPlayBlock(ctx, cube, stone, cx + side * (hw + 60), cy - trim * 0.5, fz + 260, 120, d - trim, 520, true) == null ||
                    SpawnPlayBlock(ctx, cube, stone, cx - trim * 0.5, cy + side * (hd + 60), fz + 260, w + 240 - trim, 120, 520, true) == null) { ClearArena(); return false; }
            }
        if (cut && (SpawnPlayBlock(ctx, cube, stone, notchX + 60, notchY + 360, fz + 260, 120, 480, 520, true) == null ||
            SpawnPlayBlock(ctx, cube, stone, notchX + 360, notchY + 60, fz + 260, 720, 120, 520, true) == null)) { ClearArena(); return false; }

        double bx = hw - 110, by = hd - 110;
        SpawnPlayBlock(ctx, cube, pillarMat, cx - bx, cy - by, fz + 210, 160, 160, 420, true);
        SpawnPlayBlock(ctx, cube, pillarMat, cx - bx, cy + by, fz + 210, 160, 160, 420, true);
        SpawnPlayBlock(ctx, cube, pillarMat, cx + bx, cy - by, fz + 210, 160, 160, 420, true);
        if (!cut) SpawnPlayBlock(ctx, cube, pillarMat, cx + bx, cy + by, fz + 210, 160, 160, 420, true);

        if (slot == 2)
        {
            SpawnPlayBlock(ctx, cube, pillarMat, cx - 100, cy - 720, fz + 210, 760, 180, 420, true);
            SpawnPlayBlock(ctx, cube, pillarMat, cx - 100, cy + 720, fz + 210, 760, 180, 420, true);
            SpawnPlayBlock(ctx, cube, pillarMat, cx + 760, cy - 460, fz + 220, 200, 200, 440, true);
            SpawnPlayBlock(ctx, cube, pillarMat, cx + 760, cy + 460, fz + 220, 200, 200, 440, true);
        }
        else if (slot == 3)
        {
            double[] px = { -520, -520, 520, 520 }, py = { -640, 640, -640, 640 };
            for (int i = 0; i < 4; i++) SpawnPlayBlock(ctx, cube, pillarMat, cx + px[i], cy + py[i], fz + 220, 220, 220, 440, true);
            SpawnPlayBlock(ctx, cube, accentMat, cx, cy, fz - 38, 620, 620, 100, false);
        }
        else if (slot == 4)
        {
            SpawnPlayBlock(ctx, cube, accentMat, cx + 350, cy, fz - 36, 760, 760, 100, false);
            double[] px = { -720, -720, 960, 960 }, py = { -960, 960, -960, 960 };
            for (int i = 0; i < 4; i++) SpawnPlayBlock(ctx, cube, pillarMat, cx + px[i], cy + py[i], fz + 240, 240, 240, 480, true);
        }
        else if (slot == 5)
        {
            SpawnPlayBlock(ctx, cube, pillarMat, cx - 420, cy, fz + 210, 180, 560, 420, true);
            SpawnPlayBlock(ctx, cube, pillarMat, cx + 380, cy - 620, fz + 210, 180, 460, 420, true);
            SpawnPlayBlock(ctx, cube, pillarMat, cx + 380, cy + 620, fz + 210, 180, 460, 420, true);
        }
        else if (slot == 6)
        {
            SpawnPlayBlock(ctx, cube, pillarMat, cx, cy - 520, fz + 230, 260, 260, 460, true);
            SpawnPlayBlock(ctx, cube, pillarMat, cx, cy + 520, fz + 230, 260, 260, 460, true);
            SpawnPlayBlock(ctx, cube, accentMat, cx + 680, cy, fz - 40, 520, 960, 100, false);
        }
        else if (slot == 7)
        {
            double[] px = { -640, -640, 120, 120, 860, 860 }, py = { -760, 760, -760, 760, -520, 520 };
            for (int i = 0; i < 6; i++) SpawnPlayBlock(ctx, cube, accentMat, cx + px[i], cy + py[i], fz + 220, 200, 200, 440, true);
        }
        else if (slot == 8)
        {
            SpawnPlayBlock(ctx, cube, accentMat, cx + 350, cy, fz - 34, 960, 960, 100, false);
            double[] px = { -1100, -1100, 100, 100, 1250, 1250 }, py = { -1150, 1150, -1250, 1250, -1150, 1150 };
            for (int i = 0; i < 6; i++) SpawnPlayBlock(ctx, cube, pillarMat, cx + px[i], cy + py[i], fz + 260, 260, 260, 520, true);
        }

        HalfWidth = hw; HalfDepth = hd; BuiltRoomSlot = slot;
        return true;
    }
}
