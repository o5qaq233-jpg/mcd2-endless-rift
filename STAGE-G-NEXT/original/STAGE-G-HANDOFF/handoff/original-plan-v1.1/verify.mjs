import assert from 'node:assert/strict';
import {cfg,start,direct,doors,enter,lethal,pickup,clear,reward,camp,restore,scale,payout,claim,shop,buy} from './reference.mjs';
const copy=r=>restore(JSON.stringify(r));
const beat=r=>{enter(r);clear(r);reward(r)};
assert.equal(cfg.choices.length,4);
for(const c of cfg.choices){
  const kit=start(7,'expedition',c.id);
  assert.deepEqual(kit.items,cfg.start[c.id]);
  const r=direct(7,c.id);
  assert.equal(r.presetId,null);assert.deepEqual(r.items,[]);
  enter(r);assert.deepEqual(r.items,[]);assert.equal(r.lives,1);
  const before=copy(r), loot=pickup(r), n=r.items.length;
  assert.deepEqual(pickup(before),loot);assert.deepEqual(pickup(r),loot);assert.equal(r.items.length,n);
}
assert.throws(()=>start(1,'hero','ranger'));
assert.throws(()=>start(1,'expedition','snapshot'));
assert.deepEqual(start(1,'hero','snapshot').items,['read_only_copy']);
assert.throws(()=>restore('{"version":"unknown"}'));
let r=direct('edge');enter(r);
assert.equal(lethal(r,'hit1',1000),'saved');assert.equal(r.hp,50);
r=copy(r);assert.equal(r.lives,0);
assert.equal(lethal(r,'hit2',1000),'ignored');
assert.equal(lethal(r,'hit3',3999),'ignored');
assert.equal(lethal(r,'hit1',4000),'ignored');
assert.equal(lethal(r,'hit4',4000),'dead');assert.throws(()=>clear(r));
r=direct('camp');enter(r);lethal(r,'a',100);clear(r);
assert.equal(lethal(r,'delayed',4000),'ignored');reward(r);assert.throws(()=>reward(r));
for(let i=0;i<4;i++)beat(r);
assert.equal(r.bank,1);assert.equal(r.stage,'camp');assert.equal(r.lives,0);
const exit=copy(r);camp(exit,'exit');assert.equal(exit.stage,'ended');
const greedy=copy(r);camp(greedy,'power');assert.equal(greedy.power,30);
enter(greedy);assert.equal(lethal(greedy,'b',5000),'dead');assert.equal(greedy.bank,1);
camp(r,'refill');assert.equal(r.lives,1);assert.throws(()=>camp(r,'refill'));
for(let i=0;i<5;i++)beat(r);
assert.throws(()=>camp(r,'refill'));camp(r,'power');assert.equal(r.power,55);
assert.deepEqual([1,10,11,25,26,50,51,1000000].map(f=>scale(f).slots),[0,0,1,1,2,2,3,3]);
assert.equal(scale(1000000).damage,2.5);
let p=direct('econ');beat(p);p.hp=50;buy(p,'bandage');assert.equal(p.hp,60);assert.throws(()=>buy(p,'bandage'));
for(let i=2;i<=30;i++){
  enter(p);clear(p);
  if(i%5===0)assert.equal(p.bank,i/5);
  reward(p);
  if(i===4){assert.deepEqual(shop(p),['heal','retune','improve']);buy(p,'improve');assert.equal(p.itemBonus,10)}
  if(i%5===0){
    const pay=payout(p);assert.equal(pay.marks,[5,15,30,35,45,60][i/5-1]);
    assert.equal(pay.groups.length,Math.ceil(i/15));
    const g=pay.groups.at(-1);
    assert.equal(g.slots.length,(i/5-1)%3+1);
    assert.equal(g.power,98+g.slots.length);
    assert.equal(new Set(g.slots).size,g.slots.length);
    const done=copy(p);camp(done,'exit');claim(done,0,0);assert.throws(()=>claim(copy(done),0,0));
    camp(p,'power');
  }
}
assert.equal(payout(greedy).marks,5);assert.equal(payout(greedy).groups.length,1);
let previous=null;
for(let k=0;k<1000;k++){
  const r=direct('restart/'+k,null,previous);
  const opening=doors(r)[0].theme;
  assert.notEqual(opening,previous);previous=opening;
}
assert.equal(payout(p,{levels:[13,18,25,34],standard:25}).groups[0].power,34);
assert.equal(payout(p,{levels:[13,18,25],standard:25}).groups[0].power,25);
assert.equal(payout(p,{levels:[151],standard:151}).groups[0].power,151);
assert.throws(()=>payout(p,{levels:[],standard:1}));
const timings=[[],[],[],[]];
const first={below:{},sift:{}};
for(let k=0;k<10000;k++){
  const q=direct('exposure/'+k);
  let total=0,segment=0;
  for(let i=1;i<=15;i++){
    const offers=doors(q);
    if(i===1)assert.equal(offers[0].zone,'surface');
    if(i<=2)assert(offers.every(a=>['surface','edge'].includes(a.zone)));
    if(i<=5)assert(offers.every(a=>a.zone!=='sift'&&a.size!=='long'));
    if(i>=6)assert(offers.some(a=>a.zone!=='sift'));
    enter(q,i===1?0:((Math.imul(k+13,2654435761)>>> (i-2))&1));
    const sector=Math.floor((i-1)/5);
    segment+=cfg.timing.sectors[sector][q.room.size]+cfg.timing.perFloorOverheadSec+(q.room.boss?cfg.timing.bossExtraSec:0);
    clear(q);reward(q);
    if(i%5===0){camp(q,'power');timings[sector].push(segment);total+=segment;if(i===15)timings[3].push(total);segment=0}
    if(i===9)assert(q.seen.sift>=6&&q.seen.sift<=9);
  }
  for(const key in first){
    const f=q.seen[key];assert(f<=cfg.route.offerBy[key]);
    first[key][f]=(first[key][f]||0)+1;
  }
}
const timingSec=timings.map(a=>{a.sort((x,y)=>x-y);return {min:a[0],p10:a[1000],median:a[5000],p90:a[9000],max:a.at(-1),mean:a.reduce((x,y)=>x+y,0)/a.length}});
const result={timingSec,firstOfferOutOf10000:first,seeds:100,floorsPerSeed:1000,floors:0,bosses:0,selectedSizes:{},optionalLoot:{},sample:[]};
for(let k=0;k<10000;k++){
  const t=direct(k);enter(t);const q=pickup(t).quality;
  result.optionalLoot[q]=(result.optionalLoot[q]||0)+1;
}
for(let k=0;k<result.seeds;k++){
  let t=direct(k),longs=0;
  for(let i=1;i<=result.floorsPerSeed;i++){
    const before=i%67===1?copy(t):null;
    const d=doors(t);
    assert.equal(d.length,i===1?1:2);
    if(before){assert.deepEqual(doors(before),d);assert.deepEqual(doors(copy(t)),d)}
    if(i>1)assert.notEqual(d[0].theme,d[1].theme);
    for(const a of d){
      assert(!t.history.some(h=>a.scene===h.scene));
      assert.notEqual(t.history.at(-1)?.theme,a.theme);
      assert.notEqual(t.history.at(-1)?.goal,a.goal);
      assert.equal(Boolean(a.boss),i%5===0);
      assert(!cfg.conflicts.some(p=>p.every(x=>a.affixes.includes(x))));
      assert(a.affixes.length<=scale(i).slots);
    }
    const idx=i===1?0:(i+k)%2;
    enter(t,idx);
    const a=t.room;
    if(a.size==='long')longs++;
    result.selectedSizes[a.size]=(result.selectedSizes[a.size]||0)+1;
    if(!k&&i<=10)result.sample.push(a);
    clear(t);reward(t,i%3);result.floors++;
    if(i%5===0){assert(longs<=1);longs=0;result.bosses++;camp(t,'power')}
    assert.equal(t.bank,Math.floor(i/5));
  }
}
console.log(JSON.stringify({outcome:'PASS',scope:'offline synthetic rules only',...result},null,2));
