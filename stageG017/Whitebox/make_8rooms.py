import unreal as u
import os, json

root = u.Paths.convert_relative_path_to_full(u.Paths.project_dir())
levels = u.get_editor_subsystem(u.LevelEditorSubsystem)
actors = u.get_editor_subsystem(u.EditorActorSubsystem)

map_path = '/Game/Mods/RiftLab/Maps/RiftCircuit8'
if u.EditorAssetLibrary.does_asset_exist(map_path):
    u.EditorAssetLibrary.delete_asset(map_path)
assert levels.new_level(map_path), 'Failed to create RiftCircuit8 level'

cube = u.load_asset('/Engine/BasicShapes/Cube.Cube')
V = u.Vector

def spawn(cls, name, x, y, z, rot=u.Rotator()):
    a = actors.spawn_actor_from_class(cls, V(x, y, z), rot)
    assert a, name
    a.set_actor_label(name)
    return a

def box(name, x, y, z, w, d, h):
    a = spawn(u.StaticMeshActor, name, x, y, z)
    c = a.static_mesh_component
    c.set_static_mesh(cube)
    c.set_collision_profile_name('BlockAll')
    a.set_actor_scale3d(V(w / 100.0, d / 100.0, h / 100.0))
    return a

with open(os.path.join(root, 'rift_circuit_8rooms.json'), 'r', encoding='utf-8') as f:
    data = json.load(f)

block_count = 0
for room in data['rooms']:
    for name, x, y, z, w, d, h in room['blocks']:
        box(name, x, y, z, w, d, h)
        block_count += 1
    anchors = room['anchors']
    for aname, pos in anchors.items():
        label = f"{room['name']}_{aname}"
        if room['id'] == 1 and aname == 'Entry':
            spawn(u.PlayerStart, label, pos[0], pos[1], pos[2] + 70.0)
        else:
            spawn(u.TargetPoint, label, pos[0], pos[1], pos[2] + 40.0)
    ox, oy = room['origin']
    lamp = spawn(u.PointLight, f"{room['name']}_Beacon", ox, oy, 420.0)
    lamp.light_component.set_mobility(u.ComponentMobility.MOVABLE)
    if room['kind'] == 'boss':
        lamp.light_component.set_light_color(u.LinearColor(1.0, 0.22, 0.12, 1.0))
        lamp.light_component.set_intensity(9000.0)
    else:
        lamp.light_component.set_light_color(u.LinearColor(0.18, 0.72, 1.0, 1.0))
        lamp.light_component.set_intensity(6000.0)

for cor in data['corridors']:
    for key in ('floor', 'wallN', 'wallS'):
        name, x, y, z, w, d, h = cor[key]
        box(name, x, y, z, w, d, h)
        block_count += 1

sun = spawn(u.DirectionalLight, 'RiftSun', 18000.0, 0.0, 1800.0, u.Rotator(0.0, -55.0, -40.0))
sun.light_component.set_mobility(u.ComponentMobility.MOVABLE)

# Cover entire 8-room circuit with NavMeshBoundsVolume
nav = spawn(u.NavMeshBoundsVolume, 'RiftNavigation', 18000.0, 0.0, 100.0)
nav.set_actor_scale3d(V(220.0, 26.0, 5.0))
u.SystemLibrary.execute_console_command(
    u.get_editor_subsystem(u.UnrealEditorSubsystem).get_editor_world(),
    'RebuildNavigation'
)

assert levels.save_current_level(), 'Failed to save RiftCircuit8'
u.log(f'RIFT_CIRCUIT8_SAVED blocks={block_count} rooms={len(data["rooms"])} corridors={len(data["corridors"])}')
