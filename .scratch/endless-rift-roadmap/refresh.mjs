// Run from any directory with Node.js 18+. Markdown issues are the source of truth.
import {readFileSync, readdirSync, writeFileSync} from 'node:fs'
import {fileURLToPath} from 'node:url'
import {dirname, join} from 'node:path'
import assert from 'node:assert/strict'
const root = dirname(fileURLToPath(import.meta.url))
const read = f => readFileSync(join(root, f), 'utf8').replaceAll('\r\n','\n')
const modelTable = read('MODEL-ROUTING.md')
const state = {'ready-for-agent':'待认领','in-progress':'开发中','playtest':'待试玩','review':'待复核','done':'已完成','paused':'暂停'}
const files = readdirSync(join(root,'issues')).filter(f => f.endsWith('.md')).sort()
const tasks = files.map((file,i) => {
  const source = read('issues/'+file)
  const id = file.slice(0,3)
  assert.match(file,/^\d{3}-[a-z0-9-]+\.md$/)
  assert.equal(Number(id), i+1, file)
  assert.ok(source.startsWith('# '+id+' · '), file)
  const title = source.split('\n')[0].slice(8)
  const field = name => {
    const prefix = '- '+name+'　'
    let lines = source.split('\n').filter(s => s.startsWith(prefix))
    assert.equal(lines.length,1,file+' '+name)
    return lines[0].slice(prefix.length).trim()
  }
  const status = field('Status'), owner = field('负责人'), priority = field('Priority')
  assert.ok(Object.hasOwn(state,status),file)
  assert.match(priority,/^P[0-3]$/)
  const model = field('Model').split(' / ')[0]
  assert.ok(modelTable.includes('|'+model+'|'+field('Model').split(' / ')[1]+'|'),file)
  const raw = field('Blocked by')
  const deps = raw==='None'?[]:raw.split(/、(?=\[\d{3} )/).map(link=>{
    const match = link.match(/^\[(\d{3}) (.+)\]\((.+)\)$/)
    assert.ok(match && Number(match[1])>0 && Number(match[1])<Number(id),file+' blocker '+link)
    assert.equal(match[3],files[Number(match[1])-1])
    assert.ok(read('issues/'+match[3]).startsWith('# '+match[1]+' · '+match[2]+'\n'),link)
    return match[1]
  })
  assert.equal(new Set(deps).size,deps.length)
  assert.ok((source.match(/^- \[[ xX]\] /gm)||[]).length>=3,file)
  if(status==='done') assert.ok(!source.includes('- [ ] '),file+' incomplete checks')
  return {id,file,title,priority,model,status,owner,deps,group:field('模块'),verify:field('验证')}
})
const ref = id => tasks[Number(id)-1]
const short = id => '['+id+'](issues/'+ref(id).file+')'
const full = t => '['+t.id+' '+t.title+'](issues/'+t.file+')'
const list = ids => ids.map(short).join('、')||'—'
for(const t of tasks) {
  t.wait = t.deps.filter(id=>ref(id).status!=='done')
  t.label = t.wait.length ? '等待前置' : state[t.status]
  if(t.status==='done') assert.equal(t.wait.length,0,t.id+' unmet blockers')
  t.available = !t.wait.length && t.status==='ready-for-agent' && t.owner==='待认领'
}
const select = f => tasks.filter(f)
const ids = f => select(f).map(t=>t.id)
const ready = select(t=>t.available)
const priorities = ['P0','P1','P2','P3']
let board = ['# 无尽裂隙 · 任务看板','','[入口](README.md) · [依赖表](DEPENDENCIES.md) · [模型](MODEL-ROUTING.md) · [资料](KNOWLEDGE.md)','',
  '共 '+tasks.length+' 张，已完成 '+select(t=>t.status==='done').length+' 张。当前可认领 '+ready.length+' 张，等待前置 '+select(t=>t.wait.length).length+' 张。','',
  '## 可立即认领','','|优先级|总数|当前可认领|','|---|---:|---|']
for(const p of priorities) board.push('|'+p+'|'+select(t=>t.priority===p).length+'|'+list(ids(t=>t.available&&t.priority===p))+'|')
board.push('','## 按平台派单','','|平台|可立即认领|','|---|---|')
for(const [key,name] of [['A','Antigravity'],['C','Codex'],['D','Workbuddy · DeepSeek']])
  board.push('|'+name+'|'+list(ids(t=>t.available&&t.model[0]===key))+'|')
board.push('','待玩家试玩　'+list(ids(t=>t.status==='playtest')),'','## 模块进展','','|模块|已完成 / 总数|','|---|---:|')
const groups = [...new Set(tasks.map(t=>t.group))]
for (const g of groups) {
  const rows=select(t=>t.group===g)
  board.push('|'+g+'|'+rows.filter(t=>t.status==='done').length+' / '+rows.length+'|')
}
for (const g of groups) {
  board.push('','## '+g,'','|工单|优先级|模型|状态|负责人|验证|未完成前置|','|---|---|---|---|---|---|---|')
  for(const t of select(t=>t.group===g)) board.push('|'+[full(t),t.priority,t.model,t.label,t.owner,t.verify,list(t.wait)].join('|')+'|')
}
let edges = ['# 无尽裂隙 · 依赖表','','[返回看板](TASKBOARD.md) · 仅列直接前置和直接后续，前置全部完成后才允许认领。','','|工单|Blocked by|未完成前置|直接后续|','|---|---|---|---|']
for(const t of tasks) edges.push('|'+[full(t),list(t.deps),list(t.wait),list(ids(x=>x.deps.includes(t.id)))].join('|')+'|')
for(const [path,lines] of [['TASKBOARD.md',board],['DEPENDENCIES.md',edges]]) {
  const md=lines.join('\n')+'\n'
  if(process.argv.includes('--check')) assert.equal(read(path),md,path+' needs refresh')
  else writeFileSync(join(root,path),md)
}
console.log({tickets:tasks.length,edges:tasks.reduce((sum,t)=>sum+t.deps.length,0),ready:ready.length,priorities:priorities.map(p=>select(t=>t.priority===p).length)})
