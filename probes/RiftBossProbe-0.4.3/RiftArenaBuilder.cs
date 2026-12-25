using NeoRune;
using System.Collections.Generic;
using UE.CoreUObject;
using UE.Dungeons;
using UE.Engine;

namespace RiftBossProbe;

/// <summary>
/// 100% native runtime 8-room flat whitebox arena builder for Endless Rift 0.4.3.
/// Replaces stock-UE5.6 cooked RiftCircuit8_P.utoc (which MCD2 1.2.2.0 IO Store rejected via LoadLevelInstance)
/// by dynamically spawning native MCD2 AStaticMeshActor blocks using built-in /Engine/BasicShapes/Cube.Cube
/// and native Spicewood stone/redstone materials with guaranteed BlockAll QueryAndPhysics collision.
/// Leaves room perimeters OPEN (zero air walls) so players can walk off edges to test official HandleKillzone respawn.
/// </summary>
public class RiftArenaBuilder : UObject
{
    public List<AActor> SpawnedActors;
    public int BuiltRoomSlot;
    public int BuiltBlockCount;

    public void EnsureLists()
    {
        if (SpawnedActors == null) SpawnedActors = new List<AActor>();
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
        BuiltRoomSlot = 0;
        BuiltBlockCount = 0;
    }

    AStaticMeshActor SpawnBlock(UObject ctx, UStaticMesh cubeMesh, UMaterialInterface mat, double x, double y, double z, double w, double d, double h)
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
            comp.SetCollisionEnabled(ECollisionEnabled.QueryAndPhysics);
            comp.SetCollisionProfileName("BlockAll", true);
        }
        actor.SetActorScale3D(new FVector { X = w / 100.0, Y = d / 100.0, Z = h / 100.0 });
        if (comp != null && UKismetSystemLibrary.IsValid(comp))
        {
            UDungeonsNavMeshUtil.UpdateSceneComponentNavMesh(comp);
        }
        SpawnedActors.Add(actor);
        BuiltBlockCount++;
        return actor;
    }

    /// <summary>
    /// Builds one of 8 distinct flat whitebox rooms at (centerX, centerY, floorZ).
    /// Top surface of main floor sits at EXACTLY Z = floorZ. Returns true when floor slab is spawned.
    /// </summary>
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

        // 1. Primary flat solid floor slab (top surface = floorZ, thickness = 100cm)
        var floor = SpawnBlock(ctx, cubeMesh, floorMat, centerX, centerY, floorZ - 50.0, w, d, 100.0);
        if (floor == null) return false;

        // 2. Entry platform marker on the west side (matches RoomEntryX = centerX - 1480 / -1980 / -2280)
        double entryOffX = roomSlot == 8 ? -2280.0 : (roomSlot == 4 ? -1980.0 : -1480.0);
        SpawnBlock(ctx, cubeMesh, pillarMat, centerX + entryOffX, centerY, floorZ - 44.0, 420.0, 520.0, 100.0);

        // 3. Corner boundary markers ONLY (leaves full side edges OPEN so players can walk off to test official fall respawn!)
        double cx = halfW - 110.0;
        double cy = halfD - 110.0;
        SpawnBlock(ctx, cubeMesh, pillarMat, centerX - cx, centerY - cy, floorZ + 90.0, 140.0, 140.0, 180.0);
        SpawnBlock(ctx, cubeMesh, pillarMat, centerX - cx, centerY + cy, floorZ + 90.0, 140.0, 140.0, 180.0);
        SpawnBlock(ctx, cubeMesh, pillarMat, centerX + cx, centerY - cy, floorZ + 90.0, 140.0, 140.0, 180.0);
        SpawnBlock(ctx, cubeMesh, pillarMat, centerX + cx, centerY + cy, floorZ + 90.0, 140.0, 140.0, 180.0);

        // 4. Distinct tactical cover/architecture for each of the 8 rooms so room transitions are unmistakable!
        if (roomSlot == 1)
        {
            // R1-EmberGate: Twin entry gate columns + far stone monolith
            SpawnBlock(ctx, cubeMesh, pillarMat, centerX - 950.0, centerY - 520.0, floorZ + 160.0, 180.0, 180.0, 320.0);
            SpawnBlock(ctx, cubeMesh, pillarMat, centerX - 950.0, centerY + 520.0, floorZ + 160.0, 180.0, 180.0, 320.0);
            SpawnBlock(ctx, cubeMesh, pillarMat, centerX + 700.0, centerY, floorZ + 120.0, 220.0, 420.0, 240.0);
        }
        else if (roomSlot == 2)
        {
            // R2-AshChannel: Flanking lane walls creating a central combat channel
            SpawnBlock(ctx, cubeMesh, pillarMat, centerX - 100.0, centerY - 720.0, floorZ + 110.0, 760.0, 160.0, 220.0);
            SpawnBlock(ctx, cubeMesh, pillarMat, centerX - 100.0, centerY + 720.0, floorZ + 110.0, 760.0, 160.0, 220.0);
            SpawnBlock(ctx, cubeMesh, pillarMat, centerX + 760.0, centerY - 460.0, floorZ + 140.0, 180.0, 180.0, 280.0);
            SpawnBlock(ctx, cubeMesh, pillarMat, centerX + 760.0, centerY + 460.0, floorZ + 140.0, 180.0, 180.0, 280.0);
        }
        else if (roomSlot == 3)
        {
            // R3-CinderVault: 4 diagonal vault pillars + central low dais
            SpawnBlock(ctx, cubeMesh, pillarMat, centerX - 520.0, centerY - 640.0, floorZ + 150.0, 200.0, 200.0, 300.0);
            SpawnBlock(ctx, cubeMesh, pillarMat, centerX - 520.0, centerY + 640.0, floorZ + 150.0, 200.0, 200.0, 300.0);
            SpawnBlock(ctx, cubeMesh, pillarMat, centerX + 520.0, centerY - 640.0, floorZ + 150.0, 200.0, 200.0, 300.0);
            SpawnBlock(ctx, cubeMesh, pillarMat, centerX + 520.0, centerY + 640.0, floorZ + 150.0, 200.0, 200.0, 300.0);
            SpawnBlock(ctx, cubeMesh, accentMat, centerX, centerY, floorZ - 38.0, 620.0, 620.0, 100.0);
        }
        else if (roomSlot == 4)
        {
            // R4-MidBossSluice: Grand redstone Boss altar + 4 outer sanctuary columns
            SpawnBlock(ctx, cubeMesh, accentMat, centerX + 350.0, centerY, floorZ - 36.0, 760.0, 760.0, 100.0);
            SpawnBlock(ctx, cubeMesh, pillarMat, centerX - 720.0, centerY - 960.0, floorZ + 220.0, 240.0, 240.0, 440.0);
            SpawnBlock(ctx, cubeMesh, pillarMat, centerX - 720.0, centerY + 960.0, floorZ + 220.0, 240.0, 240.0, 440.0);
            SpawnBlock(ctx, cubeMesh, pillarMat, centerX + 960.0, centerY - 960.0, floorZ + 220.0, 240.0, 240.0, 440.0);
            SpawnBlock(ctx, cubeMesh, pillarMat, centerX + 960.0, centerY + 960.0, floorZ + 220.0, 240.0, 240.0, 440.0);
        }
        else if (roomSlot == 5)
        {
            // R5-ScorchedBridge: Staggered cover barriers across bridge span
            SpawnBlock(ctx, cubeMesh, pillarMat, centerX - 420.0, centerY, floorZ + 100.0, 160.0, 560.0, 200.0);
            SpawnBlock(ctx, cubeMesh, pillarMat, centerX + 380.0, centerY - 620.0, floorZ + 100.0, 160.0, 460.0, 200.0);
            SpawnBlock(ctx, cubeMesh, pillarMat, centerX + 380.0, centerY + 620.0, floorZ + 100.0, 160.0, 460.0, 200.0);
        }
        else if (roomSlot == 6)
        {
            // R6-SlagBasin: Twin central monoliths + redstone floor trim
            SpawnBlock(ctx, cubeMesh, pillarMat, centerX, centerY - 520.0, floorZ + 180.0, 260.0, 260.0, 360.0);
            SpawnBlock(ctx, cubeMesh, pillarMat, centerX, centerY + 520.0, floorZ + 180.0, 260.0, 260.0, 360.0);
            SpawnBlock(ctx, cubeMesh, accentMat, centerX + 680.0, centerY, floorZ - 40.0, 520.0, 960.0, 100.0);
        }
        else if (roomSlot == 7)
        {
            // R7-ObsidianWeir: 6-pillar tactical colonnade
            SpawnBlock(ctx, cubeMesh, accentMat, centerX - 640.0, centerY - 760.0, floorZ + 190.0, 180.0, 180.0, 380.0);
            SpawnBlock(ctx, cubeMesh, accentMat, centerX - 640.0, centerY + 760.0, floorZ + 190.0, 180.0, 180.0, 380.0);
            SpawnBlock(ctx, cubeMesh, accentMat, centerX + 120.0, centerY - 760.0, floorZ + 190.0, 180.0, 180.0, 380.0);
            SpawnBlock(ctx, cubeMesh, accentMat, centerX + 120.0, centerY + 760.0, floorZ + 190.0, 180.0, 180.0, 380.0);
            SpawnBlock(ctx, cubeMesh, accentMat, centerX + 860.0, centerY - 520.0, floorZ + 190.0, 180.0, 180.0, 380.0);
            SpawnBlock(ctx, cubeMesh, accentMat, centerX + 860.0, centerY + 520.0, floorZ + 190.0, 180.0, 180.0, 380.0);
        }
        else
        {
            // R8-FinalBossCore: Grand crimson Boss sanctuary with 6 tall perimeter pillars & raised core
            SpawnBlock(ctx, cubeMesh, accentMat, centerX + 350.0, centerY, floorZ - 34.0, 960.0, 960.0, 100.0);
            SpawnBlock(ctx, cubeMesh, pillarMat, centerX - 1100.0, centerY - 1150.0, floorZ + 260.0, 260.0, 260.0, 520.0);
            SpawnBlock(ctx, cubeMesh, pillarMat, centerX - 1100.0, centerY + 1150.0, floorZ + 260.0, 260.0, 260.0, 520.0);
            SpawnBlock(ctx, cubeMesh, pillarMat, centerX + 100.0, centerY - 1250.0, floorZ + 260.0, 260.0, 260.0, 520.0);
            SpawnBlock(ctx, cubeMesh, pillarMat, centerX + 100.0, centerY + 1250.0, floorZ + 260.0, 260.0, 260.0, 520.0);
            SpawnBlock(ctx, cubeMesh, pillarMat, centerX + 1250.0, centerY - 1150.0, floorZ + 260.0, 260.0, 260.0, 520.0);
            SpawnBlock(ctx, cubeMesh, pillarMat, centerX + 1250.0, centerY + 1150.0, floorZ + 260.0, 260.0, 260.0, 520.0);
        }

        BuiltRoomSlot = roomSlot;
        return true;
    }
}
