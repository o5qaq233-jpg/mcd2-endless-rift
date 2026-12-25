"""UE 5.6 PythonScript commandlet. Run only in a disposable copy of RiftLab.uproject."""
import json
from pathlib import Path
import statistics
import time
import unreal as ue

root = Path(ue.Paths.convert_relative_path_to_full(ue.Paths.project_dir()))
assert (root / "scene.json").exists()
world = ue.get_editor_subsystem(ue.EditorActorSubsystem)
mesh = ue.load_asset('/Engine/BasicShapes/Cube.Cube')
actors = []

def box(row):
    x,y,w,d,h = row
    a = world.spawn_actor_from_class(ue.StaticMeshActor, ue.Vector(x,y,h/2))
    actors.append(a)
    a.static_mesh_component.set_static_mesh(mesh)
    a.set_actor_scale3d(ue.Vector(w/100,d/100,h/100))
    return a

def rebuild():
    for a in actors:
        world.destroy_actor(a)
    actors.clear()
    data=json.loads((root/'scene.json').read_text(encoding='utf8'))
    m=data['map']
    w,d=m['size']
    box([0,0,w,d,10])
    t,h=m['wall']
    for k in [-1,1]:
        box([k*(w+t)/2,0,t,d,h])
        box([0,k*(d+t)/2,w+2*t,t,h])
    for c in m['cover']:
        wall=box(c)
    hero=box([*data['hero']['pos'],100,100,180])
    target=box([*data['target']['pos'],100,100,180])
    return hero,wall,target

def sample(key,action,n=200):
    a=[]
    for i in range(n):
        t=time.perf_counter()
        action(i)
        a.append((time.perf_counter()-t)*1000)
    ue.log('RIFTBENCH %s median_ms %.6f p95_ms %.6f'%(key,statistics.median(a),sorted(a)[int(.95*n)-1]))
hero, wall, target=rebuild()
ue.log('RIFTBENCH first_room')
sample('position',lambda i:hero.set_actor_location(ue.Vector(-1480+i*9,0,90),False,True))
assert hero.get_actor_location().x>0
sample('wall',lambda i:wall.set_actor_location(ue.Vector(700,650*(i%2),210),False,True))
assert wall.get_actor_location().y==650
sample('hp_label_only',lambda i:target.set_actor_label('HP_'+str(i)))
sample('rebuild',lambda i:rebuild(),20)
ue.log('RIFTBENCH OK')
