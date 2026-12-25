// Generated from tools/RiftLab/scene.json by convert.cjs
using UE.CoreUObject;
using UE.Engine;

namespace RiftBossProbe;

public partial class RiftArenaBuilder
{
    public const float EntryX = -1480f;
    bool BuildSharedRoom(UObject ctx, UStaticMesh cube, UMaterialInterface stone, UMaterialInterface pillar, double x, double y, double z)
    {
        if (SpawnPlayBlock(ctx, cube, stone, x + (-1860), y + (0), z + 520 / 2.0, 120, 2800, 520, true) == null) return false;
        if (SpawnPlayBlock(ctx, cube, stone, x + (0), y + (-1460), z + 520 / 2.0, 3840, 120, 520, true) == null) return false;
        if (SpawnPlayBlock(ctx, cube, stone, x + (1860), y + (0), z + 520 / 2.0, 120, 2800, 520, true) == null) return false;
        if (SpawnPlayBlock(ctx, cube, stone, x + (0), y + (1460), z + 520 / 2.0, 3840, 120, 520, true) == null) return false;
        if (SpawnPlayBlock(ctx, cube, pillar, x + (-950), y + (-540), z + 440 / 2.0, 200, 200, 440, true) == null) return false;
        if (SpawnPlayBlock(ctx, cube, pillar, x + (-950), y + (540), z + 440 / 2.0, 200, 200, 440, true) == null) return false;
        if (SpawnPlayBlock(ctx, cube, pillar, x + (700), y + (0), z + 420 / 2.0, 220, 460, 420, true) == null) return false;
        return true;
    }
}

public partial class ModActor
{
    public int ClearShards(bool boss, bool risk)
    {
        return boss ? 2 : (risk ? 2 : 1);
    }
}
