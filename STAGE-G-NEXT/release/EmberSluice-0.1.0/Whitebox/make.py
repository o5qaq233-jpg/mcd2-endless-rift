import unreal as u
import os, json
root=u.Paths.convert_relative_path_to_full(u.Paths.project_dir())
levels=u.get_editor_subsystem(u.LevelEditorSubsystem)
actors=u.get_editor_subsystem(u.EditorActorSubsystem)
path='/Game/Mods/RiftLab/Maps/EmberSluice'
if u.EditorAssetLibrary.does_asset_exist(path): raise RuntimeError('refuse overwrite')
assert levels.new_level(path)
cube=u.load_asset('/Engine/BasicShapes/Cube.Cube')
V=u.Vector
def spawn(cls,name,x,y,z,rot=u.Rotator()):
    a=actors.spawn_actor_from_class(cls,V(x,y,z),rot)
    assert a, name
    a.set_actor_label(name)
    return a
blocks=[]
def box(name,x,y,z,w,d,h):
    a=spawn(u.StaticMeshActor,name,x,y,z)
    c=a.static_mesh_component
    c.set_static_mesh(cube)
    c.set_collision_profile_name('BlockAll')
    a.set_actor_scale3d(V(w/100,d/100,h/100))
    blocks.append([name,x,y,z,w,d,h])
box('Basin',0,0,-50,3600,2800,100)
for s in [-1,1]:
    box('Bank'+str(s),0,s*1360,75,3600,80,150)
    box('End'+str(s),s*1760,0,75,80,2640,150)
    box('Intake'+str(s),-850,925*s,100,180,790,200)
    box('Gate'+str(s),1080,940*s,110,160,760,220)
    box('Pier'+str(s),110*s,535*s,100,380,210,200)
    for i in range(3):
        box('Cap'+str(s)+'_'+str(i),-850,620*s,212+24*i,210-30*i,210-30*i,24)
for name,x,y in [('Entry',-1460,0),('Wave',510,0),('Exit',1460,0),('SideRoute',350,-1020)]:
    if name=='Entry': spawn(u.PlayerStart,name,x,y,110)
    else: spawn(u.TargetPoint,name,x,y,80)
sun=spawn(u.DirectionalLight,'Sun',0,0,900,u.Rotator(0,-55,-40))
sun.light_component.set_mobility(u.ComponentMobility.MOVABLE)
for sign in [-1,1]:
    lamp=spawn(u.PointLight,'Signal'+str(sign),1400*sign,0,280)
    lamp.light_component.set_mobility(u.ComponentMobility.MOVABLE)
    lamp.light_component.set_light_color(u.LinearColor(1,0.36,0.09,1) if sign==1 else u.LinearColor(0.08,0.48,1,1))
    lamp.light_component.set_intensity(4500)
nav=spawn(u.NavMeshBoundsVolume,'Navigation',0,0,80)
nav.set_actor_scale3d(V(19,15,4))
u.SystemLibrary.execute_console_command(u.get_editor_subsystem(u.UnrealEditorSubsystem).get_editor_world(),'RebuildNavigation')
assert levels.save_current_level()
with open(os.path.join(root,'blocks.json'),'w') as f:json.dump(blocks,f)
u.log('RIFT_WHITEBOX_SAVED '+str(len(blocks)))
