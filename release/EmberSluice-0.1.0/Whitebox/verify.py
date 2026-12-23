import unreal as u, json, os
root=u.Paths.convert_relative_path_to_full(u.Paths.project_dir())
levels=u.get_editor_subsystem(u.LevelEditorSubsystem)
assert levels.load_level('/Game/Mods/RiftLab/Maps/EmberSluice')
actors={a.get_actor_label():a for a in u.get_editor_subsystem(u.EditorActorSubsystem).get_all_level_actors()}
world=u.get_editor_subsystem(u.UnrealEditorSubsystem).get_editor_world()
with open(os.path.join(root,'blocks.json')) as f: blocks=json.load(f)
for name,x,y,z,w,d,h in blocks:
    a=actors[name]
    p,e=a.get_actor_bounds(True)
    assert max(abs(i-j) for i,j in zip([p.x,p.y,p.z,2*e.x,2*e.y,2*e.z],[x,y,z,w,d,h]))<1, name
for n in ['Entry','Exit','Wave','SideRoute','Navigation']:assert n in actors
u.log('RIFT_WHITEBOX_COLLISION_OK '+str(len(blocks))+' nav='+str(actors['Navigation'].get_actor_bounds(False)))
nav=u.NavigationSystemV1.get_navigation_system(world)
u.log('RIFT_WHITEBOX_NAV '+str(nav))
if nav:
    u.log('RIFT_WHITEBOX_API '+str([i for i in dir(nav) if 'build' in i or 'path' in i]))
    for name in ['Wave','Exit','SideRoute']:
        p=u.NavigationSystemV1.find_path_to_location_synchronously(world,actors['Entry'].get_actor_location(),actors[name].get_actor_location())
        u.log('RIFT_WHITEBOX_PATH '+name+' '+str(p and p.is_valid() and not p.is_partial()))

