const fs=require('node:fs'), path=require('node:path'), assert=require('node:assert/strict')
const create=require('./runner.js')
function compile(source) {
  const {s, walls}=create(source)
  const {map:m,hero,reward}=s
  assert.equal(m.id,'R1-EmberGate')
  assert.equal(hero.pos[1],0,'runtime entry must be on centre line')
  assert.deepEqual(m.size,[3600,2800],'R1 sector spacing is fixed')
  assert.ok(m.wall[0]>=80&&m.wall[0]<=160&&m.wall[1]>=420&&m.wall[1]<=800)
  for(const [x,y,w,d,h] of m.cover) assert.ok(Math.abs(x)+w/2<=1800&&Math.abs(y)+d/2<=1400&&h>=420&&h<=800)
  const boxes=[...walls,...m.cover]
  const num=n=>{assert.ok(Number.isSafeInteger(n)&&Math.abs(n)<=10000);return n}
  const calls=boxes.map(([x,y,w,d,h],i)=>
    '        if (SpawnPlayBlock(ctx, cube, '+(i<4?'stone':'pillar')+', x + ('+num(x)+'), y + ('+num(y)+'), z + '+num(h)+' / 2.0, '+num(w)+', '+num(d)+', '+num(h)+', true) == null) return false;').join('\n')
  return `// Generated from tools/RiftLab/scene.json by convert.cjs
using UE.CoreUObject;
using UE.Engine;

namespace RiftBossProbe;

public partial class RiftArenaBuilder
{
    public const float EntryX = ${num(hero.pos[0])}f;
    bool BuildSharedRoom(UObject ctx, UStaticMesh cube, UMaterialInterface stone, UMaterialInterface pillar, double x, double y, double z)
    {
${calls}
        return true;
    }
}

public partial class ModActor
{
    public int ClearShards(bool boss, bool risk)
    {
        return boss ? ${num(reward.boss)} : (risk ? ${num(reward.risk)} : ${num(reward.normal)});
    }
}
`
}
if(require.main===module) {
  const source=JSON.parse(fs.readFileSync(path.join(__dirname,'scene.json'),'utf8'))
  const outputs={'scene.js':'const scenario='+JSON.stringify(source)+'\n','../../probes/RiftBossProbe-0.4.6/RiftSharedRoom.cs':compile(source)}
  for(const [name,value] of Object.entries(outputs)){
    const file=path.join(__dirname,name)
    if(process.argv.includes('--check')) assert.equal(fs.readFileSync(file,'utf8').replaceAll('\r\n','\n'),value,name+' is stale')
    else fs.writeFileSync(file,value)
  }
  assert.throws(()=>compile({...source,version:9}))
  assert.throws(()=>compile({...source,map:{...source.map,version:0}}))
  const r=create(source)
  assert.deepEqual(r.walls,[[-1860,0,120,2800,520],[0,-1460,3840,120,520],[1860,0,120,2800,520],[0,1460,3840,120,520]])
  assert.deepEqual([r.reward(false,false),r.reward(false,true),r.reward(true,false),r.reward(true,true)],[1,2,2,2])
  console.log('SHARED_ROOM_OK')
}
module.exports=compile
