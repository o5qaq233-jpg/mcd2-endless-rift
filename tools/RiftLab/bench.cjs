const {readFileSync}=require('node:fs'), {performance}=require('node:perf_hooks')
const assert=require('node:assert/strict')
function read(){return JSON.parse(readFileSync(__dirname+'/scene.json','utf8'))}
const start=performance.now(), create=require('./runner.js'), input=read()
let room=create(input)
console.log('startup ms', (performance.now()-start).toFixed(3))
function measure(label,f) {
  const results=[]
  for(let i=0;i<200;i++){const t=performance.now();f(i);results.push(performance.now()-t)}
  results.sort((a,b)=>a-b)
  console.log(label+' median / p95 ms', results[100].toFixed(4),results[189].toFixed(4))
}
measure('move',()=>room.move(1,0,1/60))
for(let i=0;i<100;i++) room.move(1,0,1/60)
assert.ok(room.s.hero.pos[0]>500&&room.s.hero.pos[0]<550)
measure('wall',i=>{room.s.map.cover[2][1]=i%2?650:0;assert.equal(room.free([700,0]),!!(i%2))})
measure('hp',i=>{room.s.target.hp=i+1;assert.equal(room.s.target.hp,i+1)})
measure('reload',()=>{room=create(read())})
assert.deepEqual(room.s,input)
assert.throws(()=>create({...input,version:2}))
assert.throws(()=>create({...input,map:{...input.map,version:2}}))
console.log('LAB_SMOKE_OK')
