import unreal as u

levels = u.get_editor_subsystem(u.LevelEditorSubsystem)
actors = u.get_editor_subsystem(u.EditorActorSubsystem)

map_path = '/Game/Mods/RiftLab/Maps/RiftCage'
if u.EditorAssetLibrary.does_asset_exist(map_path):
    u.EditorAssetLibrary.delete_asset(map_path)
assert levels.new_level(map_path), 'Failed to create RiftCage level'

cube = u.load_asset('/Engine/BasicShapes/Cube.Cube')
V = u.Vector

def invisible_wall(name, x, y, z, w, d, h):
    a = actors.spawn_actor_from_class(u.StaticMeshActor, V(x, y, z), u.Rotator())
    assert a, name
    a.set_actor_label(name)
    c = a.static_mesh_component
    c.set_static_mesh(cube)
    c.set_collision_profile_name('BlockAll')
    c.set_visibility(False, True)
    c.set_hidden_in_game(True, True)
    a.set_actor_hidden_in_game(True)
    a.set_actor_scale3d(V(w / 100.0, d / 100.0, h / 100.0))
    return a

# 1600x1600 physical invisible BlockAll hard air-wall perimeter (height 1400) + safety sub-floor
invisible_wall('AirWall_North',    0.0, -820.0, 500.0, 1720.0,  80.0, 1400.0)
invisible_wall('AirWall_South',    0.0,  820.0, 500.0, 1720.0,  80.0, 1400.0)
invisible_wall('AirWall_West',  -820.0,    0.0, 500.0,   80.0, 1720.0, 1400.0)
invisible_wall('AirWall_East',   820.0,    0.0, 500.0,   80.0, 1720.0, 1400.0)
# Invisible solid safety catch-floor 120cm below real tile surface so hero can NEVER fall through cracks
invisible_wall('AirWall_SafetyFloor', 0.0, 0.0, -170.0, 1800.0, 1800.0, 100.0)

assert levels.save_current_level(), 'Failed to save RiftCage'
u.log('RIFT_CAGE_SAVED walls=5')
