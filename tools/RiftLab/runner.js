// Centimetres. Box format [centre X, centre Y, width, depth, height above floor].
function createRoom(source) {
  const s = JSON.parse(JSON.stringify(source)), m=s.map
  if (s.version!==1 || m?.version!==1) throw Error('不支持的场景或地图版本')
  const vector=(v,n)=>Array.isArray(v)&&v.length===n&&v.every(Number.isFinite)
  if (!Number.isInteger(s.seed)||!vector(m.size,2)||!vector(m.wall,2)||
    !m.cover.every(c=>vector(c,5)&&c.slice(2).every(n=>n>0))||
    ![...m.size,...m.wall,s.hero.speed,s.hero.hp,s.target.hp].every(n=>Number.isFinite(n)&&n>0)||
    !s.hero.weapon||!['normal','risk','boss'].every(k=>Number.isSafeInteger(s.reward[k])&&s.reward[k]>=0)) throw Error('场景字段错误')
  const [w,d]=m.size,[t,h]=m.wall, walls=[]
  for (const sign of [-1,1]) walls.push([sign*(w+t)/2,0,t,d,h],[0,sign*(d+t)/2,w+2*t,t,h])
  const free=([x,y],r=50)=>Math.abs(x)+r<w/2 && Math.abs(y)+r<d/2 &&
    !m.cover.some(([a,b,c,e])=>Math.abs(x-a)<c/2+r && Math.abs(y-b)<e/2+r)
  for (const p of [s.hero.pos,s.target.pos,m.exit]) if(!vector(p,2)||!free(p)) throw Error('出生点或出口受阻 '+p)
  function move(x,y,dt) {
    const len=Math.hypot(x,y)
    if (!len) return
    const distance=s.hero.speed*Math.min(.1,Math.max(0,dt)), n=Math.max(1,Math.ceil(distance/20))
    for(let i=0;i<n;i++) {
      const p=s.hero.pos, a=p[0]+x/len*distance/n, b=p[1]+y/len*distance/n
      if(free([a,p[1]])) p[0]=a
      if(free([p[0],b])) p[1]=b
    }
  }
  const reward=(boss,risk)=>boss?s.reward.boss:risk?s.reward.risk:s.reward.normal
  return {s,walls,free,move,reward}
}
if(typeof module!=='undefined') module.exports=createRoom
