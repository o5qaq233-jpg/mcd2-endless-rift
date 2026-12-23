// Offline design model only. No game, network, account or player save access.
import {readFileSync} from 'node:fs';
export const cfg=JSON.parse(readFileSync(new URL('./rules.json',import.meta.url),'utf8'));
function check(ok,msg){if(!ok) throw Error(msg)}
function pick(seed,list){
  check(list.length,'empty pool');
  let h=2166136261;
  for (const c of seed) h=Math.imul(h^c.charCodeAt(0),16777619);
  h=Math.imul(h^(h>>>16),0x7feb352d);
  h=Math.imul(h^(h>>>15),0x846ca68b);
  return list[((h^(h>>>16))>>>0)%list.length];
}
export function start(seed,mode,presetId=null,previousOpening=null){
  check(cfg.modes[mode]?.includes(presetId),'bad mode or preset');
  return {dropTable:structuredClone(cfg.payout.demoTable),version:cfg.ruleVersion,seed:String(seed),mode,presetId,previousOpening,
    items:[...(presetId===null?cfg.directAction.items:cfg.start[presetId])],
    lives:cfg.totem.initial,hp:100,until:-1,lastHit:null,history:[],done:0,bank:0,
    stage:'doors',points:0,power:0,seen:{},traded:0,bossCards:0,loot:null,room:null};
}
export function direct(seed,ignoredSelection,previousOpening=null){return start(seed,'expedition',null,previousOpening)}
export function scale(floor){
  const s=Math.ceil(floor/5),n=s-1,c=cfg.scale;
  return {sector:s,hp:1+c.hpPerSector*n,damage:1+Math.min(c.damageBonusCap,c.damagePerSector*n),
    elites:Math.min(c.maxExtraElite,Math.floor(n/c.eliteEvery)),slots:c.modifierStart.filter(x=>x<=s).length};
}
export function doors(r){
  check(r.stage==='doors','not choosing');
  if(r.offers)return r.offers;
  const pos=r.done%5, floor=r.done+1, last=r.history.at(-1),out=[];
  const owed=Object.entries(cfg.route.offerBy).find(([region,deadline])=>floor>=deadline&&!r.seen[region])?.[0];
  const guaranteedSide=pick(r.seed+'/'+floor+'/side',[0,1]);
  const weights=floor<=10?cfg.bands[floor-1]:
    pick(r.seed+'/sector/'+Math.ceil(floor/5),cfg.route.lateBands);
  for(const [side,base] of cfg.slots[pos].entries()){
    const size=base==='long'&&scale(floor).sector<cfg.route.firstLongSector?'medium':base;
    if(side===1 && floor===1) break;
    const key=[cfg.ruleVersion,r.seed,floor,side].join('|');
    const goals=cfg.goals[size].filter(g=>size==='boss'||(g!==last?.goal&&g!==out[0]?.goal));
    const regions=Object.keys(cfg.regions);
    // Synthetic fixture. Weighted sampling without replacement of room themes.
    const allowed=regions.map((zone,i)=>{
      const themes=cfg.regions[zone].filter(t=>(floor!==1||t!==r.previousOpening)&&t!==last?.theme&&t!==out[0]?.theme&&
        !r.history.some(h=>h.scene===t+'/'+size));
      let weight=weights[i];
      if(zone==='sift'&&(r.bank<1||floor<cfg.route.siftEarliest||out[0]?.zone==='sift'))weight=0;
      if(out[0]?.zone===zone)weight=Math.ceil(weight*.35);
      if(owed && (side===guaranteedSide)!==(zone===owed))weight=0;
      return {zone,themes,weight:themes.length?weight:0};
    });
    let roll=pick(key+'/zone',Array.from({length:allowed.reduce((n,a)=>n+a.weight,0)},(_,i)=>i));
    const {zone,themes}=allowed.find(a=>(roll-=a.weight)<0);
    const theme=pick(key+'/theme',themes),goal=pick(key+'/goal',goals);
    const affixes=[];
    for(let i=0;i<scale(floor).slots && size!=='boss';i++){
      const pool=Object.keys(cfg.modifiers).filter(a=>cfg.modifiers[a].includes(goal)&&
        !affixes.includes(a)&&!cfg.conflicts.some(pair=>pair.includes(a)&&affixes.some(b=>pair.includes(b))));
      if(!pool.length)break;
      affixes.push(pick(key+'/affix/'+i,pool));
    }
    out.push({floor,zone,theme,scene:theme+'/'+size,goal,size,affixes,
      risk:side===1&&[1,3].includes(pos),boss:size==='boss'?theme+'_boss':null});
  }
  for(const a of out)r.seen[a.zone]??=floor;
  r.offers=out;
  return out;
}
export function enter(r,index=0){
  const room=doors(r)[index]; check(room,'bad door');
  r.room=room;r.stage='fight';delete r.offers;
}
export function pickup(r){
  check(r.stage==='fight'&&r.done===0&&r.presetId===null,'not eligible');
  if(r.loot)return r.loot;
  const c=cfg.loot,weapon=pick(r.seed+'/weapon',c.weapons);
  const quality=pick(r.seed+'/quality',Object.entries(c.weights).flatMap(([k,w])=>Array(w).fill(k)));
  r.loot={weapon,quality};r.items.push(weapon);
  // Ranged weapons use the game's automatic recharge.
  return r.loot;
}
// now is monotonic run time in ms. Call only for confirmed lethal damage.
export function lethal(r,event,now){
  if(r.stage!=='fight'||r.lastHit===event||now<r.until)return 'ignored';
  r.lastHit=event;
  if(r.lives===0){r.hp=0;r.stage='dead';return 'dead'}
  r.lives--;r.hp=cfg.totem.restoreHpPct;r.until=now+cfg.totem.graceMs;return 'saved';
}
export function clear(r){
  check(r.stage==='fight','not fighting');
  const a=r.room,c=cfg.rewards;
  r.done++;r.power+=c.powerStepPct;
  r.points+=a.boss?c.bossPoints:c.normalPoints+(a.risk?c.riskBonus:0)+(a.size==='long'?c.longBonus:0);
  if(a.boss)r.bank++; // commit with the successful clear, not with card choice
  r.history.push(a);r.history=r.history.slice(-cfg.route.historyScene);
  r.room=null;r.stage='reward';
}
export function reward(r,slot=0){
  check(r.stage==='reward'&&Number.isInteger(slot)&&slot>=0&&slot<cfg.rewards.cards,'invalid reward');
  r.lastCard=slot; // Card effects are project content, not simulated.
  if(r.done%5===0){r.bossCards++;r.stage='camp'}else r.stage='doors';
}
export function camp(r,action){
  check(r.stage==='camp','not at camp');
  if(action==='exit'){r.stage='ended';return}
  if(action==='refill'){check(r.lives<cfg.totem.cap,'full');r.lives++}
  else {check(action==='power','invalid action');r.power+=cfg.totem.alternativePowerPct}
  r.stage='doors';
}
export function restore(json){
  const r=JSON.parse(json);check(r.version===cfg.ruleVersion,'migration needed');return r;
}
// Economy projection for one isolated demo run. Production requires a durable ledger.
export function payout(r,table=r.dropTable){
  const {levels,standard}=table,idx=levels.indexOf(standard);
  check(idx>=0&&levels.every((x,i)=>Number.isFinite(x)&&(!i||x>levels[i-1])), "bad drop table");
  const p=cfg.payout,groups=[];
  let marks=0;
  for(let b=0;b<r.bank;b++){
    const i=b%p.cycle;
    marks+=p.marks[i];
    if(i===0)groups.push({slots:[],power:0});
    const group=groups.at(-1);
    const slot=pick(r.seed+'/reward/'+b,p.slots.filter(s=>!group.slots.includes(s)));
    group.slots.push(slot);
    group.power=levels[Math.max(0,Math.min(levels.length-1,idx+p.powerOffsets[i]))];
  }
  return {marks,groups};
}
export function claim(r,groupIndex,choice){
  check(['dead','ended'].includes(r.stage),'finish before claiming');
  const g=payout(r).groups[groupIndex];
  check(Number.isInteger(groupIndex)&&Number.isInteger(choice)&&g?.slots[choice],'invalid claim');
  r.claimed??={};
  check(!r.claimed[groupIndex],'already claimed');
  return r.claimed[groupIndex]={slot:g.slots[choice],power:g.power};
}
export function shop(r){
  if(!['doors','camp'].includes(r.stage)||!r.done||r.traded===r.done||r.offers)return [];
  return [ ['heal'],['bandage'],['retune'],['improve'],['heal','retune','improve'] ][r.done%5];
}
export function buy(r,key){
  check(shop(r).includes(key),'unavailable');
  check(r.points>=cfg.trade[key],'insufficient');
  if(key==='heal'||key==='bandage'){check(r.hp<100,'full hp');r.hp=Math.min(100,r.hp+(key==='heal'?cfg.trade.healPct:10))}
  if(key==='improve')r.itemBonus=(r.itemBonus||0)+cfg.trade.bonusPoints;
  if(key==='retune')r.retunes=(r.retunes||0)+1;
  r.points-=cfg.trade[key];r.traded=r.done;
}
