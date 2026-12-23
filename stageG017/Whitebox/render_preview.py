import unreal as u
import os

root = u.Paths.convert_relative_path_to_full(u.Paths.project_dir())
out_dir = os.path.join(root, 'Preview')
os.makedirs(out_dir, exist_ok=True)

levels = u.get_editor_subsystem(u.LevelEditorSubsystem)
actors = u.get_editor_subsystem(u.EditorActorSubsystem)
world = u.get_editor_subsystem(u.UnrealEditorSubsystem).get_editor_world()

level_path = '/Game/Mods/RiftLab/Maps/EmberSluice'
if not levels.load_level(level_path):
    raise RuntimeError('cannot load ' + level_path)
world = u.get_editor_subsystem(u.UnrealEditorSubsystem).get_editor_world()

u.log('RIFT_PREVIEW_LEVEL ' + level_path)

shots = [
    ('EmberSluice_isometric.png', u.Vector(-2900, -2200, 1900), u.Rotator(-25, 38, 0)),
    ('EmberSluice_topdown.png', u.Vector(0, 0, 5200), u.Rotator(-90, 0, 0)),
]

if not hasattr(u, 'AutomationLibrary') or not hasattr(u.AutomationLibrary, 'take_high_res_screenshot'):
    raise RuntimeError('AutomationLibrary.take_high_res_screenshot unavailable')

for filename, location, rotation in shots:
    cam = actors.spawn_actor_from_class(u.CameraActor, location, rotation)
    if cam is None:
        raise RuntimeError('cannot spawn camera for ' + filename)
    cam.set_actor_label('RiftPreviewCamera_' + filename.replace('.png', ''))
    if hasattr(cam, 'camera_component') and cam.camera_component is not None:
        try:
            cam.camera_component.set_field_of_view(60)
        except Exception:
            pass
        try:
            cam.camera_component.set_active(True)
        except Exception:
            pass
    target = os.path.join(out_dir, filename)
    target = target.replace('\\', '/')
    u.log('RIFT_PREVIEW_SHOT ' + target)
    u.AutomationLibrary.take_high_res_screenshot(1600, 900, target, cam)
    u.log('RIFT_PREVIEW_SHOT_DONE ' + filename)

u.log('RIFT_PREVIEW_COMPLETE')
