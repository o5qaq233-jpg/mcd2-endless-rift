#!/usr/bin/env node
// 004 知识库中文检索工具自动化验证套件：
// 1) 校验默认条目源与索引同步，check 通过
// 2) 验收样例：搜「掉落」「回城」「绕墙」命中预期条目，重名结果按游戏代际分组
// 3) 每条结果都带定位方式、失败路线、验证状态、可复用案例、出处与版本
// 4) 新增一条已核实记录后可重建索引并查到；索引过期可被 check 检测
// 5) 失效引用（坏路径、越界行号、不存在稳定标识、不存在工单）可被 check 检测，且 build 拒绝写出索引
// 6) 文本输出含代际标题与四类标注；入库 JSON 不含本机用户名或绝对用户路径

import assert from 'node:assert/strict'
import { spawnSync } from 'node:child_process'
import { existsSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { dirname, join, resolve } from 'node:path'
import { fileURLToPath } from 'node:url'

const __dirname = dirname(fileURLToPath(import.meta.url))
const REPO_ROOT = resolve(__dirname, '..', '..')
const TOOL = join(__dirname, 'knowledge.mjs')
const CATALOG = join(REPO_ROOT, '.scratch', 'endless-rift-roadmap', 'catalog')
const ENTRIES = join(CATALOG, 'knowledge-entries.json')
const INDEX = join(CATALOG, 'knowledge-index.json')

function run(args) {
  return spawnSync(process.execPath, [TOOL, ...args], { cwd: REPO_ROOT, encoding: 'utf8' })
}

function runJson(args) {
  const r = run(args)
  let json
  try {
    json = JSON.parse(r.stdout)
  } catch {
    throw new Error(`输出不是 JSON (status=${r.status}):\n${r.stdout}\n${r.stderr}`)
  }
  return { ...r, json }
}

function assertEntryComplete(e) {
  assert.ok(e.id && e.title, '条目缺 id/title')
  assert.ok(e.game && e.version, `${e.id} 缺游戏或版本`)
  assert.ok(e.locator && e.locator.type && e.locator.how, `${e.id} 缺定位方式`)
  assert.ok(Array.isArray(e.failureRoutes) && e.failureRoutes.length > 0, `${e.id} 缺失败路线`)
  assert.ok(e.verification && e.verification.status && e.verification.level && e.verification.note, `${e.id} 缺验证状态`)
  assert.ok(Array.isArray(e.reusableCases) && e.reusableCases.length > 0, `${e.id} 缺可复用案例`)
  assert.ok(Array.isArray(e.sources) && e.sources.length > 0, `${e.id} 缺出处`)
}

function idsOf(json) {
  return json.groups.flatMap(g => g.results.map(r => r.entry.id))
}

// 1. 默认条目源与索引同步
const check = runJson(['check'])
assert.equal(check.status, 0, `默认 check 应通过:\n${check.stdout}`)
assert.equal(check.json.ok, true)
assert.equal(check.json.indexStatus, 'ok')
assert.ok(check.json.entryCount >= 20, '条目数量应 >= 20')

// 2. 验收样例：掉落 / 回城 / 绕墙
const drop = runJson(['search', '掉落', '--json'])
assert.equal(drop.status, 0)
const dropGens = drop.json.groups.map(g => g.generation)
assert.ok(dropGens.includes('mcd1') && dropGens.includes('mcd2'), '「掉落」应区分出一代与二代')
const dropIds = idsOf(drop.json)
assert.ok(dropIds.includes('mcd1.tower.mob-drops'), '「掉落」缺一代高塔怪物掉落')
assert.ok(dropIds.includes('mcd2.loot.native-drops-isolation'), '「掉落」缺二代原版怪物掉落隔离')
for (const g of drop.json.groups) {
  assert.ok(g.label && g.short, '分组缺代际标签')
  for (const r of g.results) assertEntryComplete(r.entry)
}

const ret = runJson(['search', '回城', '--json'])
assert.equal(ret.status, 0)
const retGens = ret.json.groups.map(g => g.generation)
assert.ok(['mcd1', 'mcd2', 'mod'].every(g => retGens.includes(g)), '「回城」应同时出现一代、二代与 Mod 三个代际分组')
const retIds = idsOf(ret.json)
for (const id of ['mcd1.tower.exit-suspend', 'mcd2.dimension.killzone-return', 'mod.return.blank-world']) {
  assert.ok(retIds.includes(id), `「回城」缺 ${id}`)
}
for (const g of ret.json.groups) for (const r of g.results) assertEntryComplete(r.entry)

const wall = runJson(['search', '绕墙', '--json'])
assert.equal(wall.status, 0)
assert.ok(wall.json.groups.length >= 2, '「绕墙」应跨至少两个代际分组')
const wallIds = idsOf(wall.json)
for (const id of ['mcd2.nav.navmesh-bounds', 'mod.nav.pathfinding']) {
  assert.ok(wallIds.includes(id), `「绕墙」缺 ${id}`)
}
for (const g of wall.json.groups) for (const r of g.results) assertEntryComplete(r.entry)

// 3. 文本输出含代际标题与四类标注
const text = run(['search', '掉落'])
assert.equal(text.status, 0)
for (const marker of ['【一代', '【二代', '游戏 / 版本：', '定位方式：', '失败路线：', '验证状态：', '可复用案例：', '出处：']) {
  assert.ok(text.stdout.includes(marker), `文本输出缺标记: ${marker}`)
}

// 4. 新增一条已核实记录 -> 重建索引 -> 可查到；索引过期可检测
const work = mkdtempSync(join(tmpdir(), 'rift_knowledge_'))
try {
  const base = JSON.parse(readFileSync(ENTRIES, 'utf8'))
  const template = base.entries.find(e => e.id === 'mod.return.blank-world')
  assert.ok(template, '模板条目 mod.return.blank-world 不存在')

  const added = JSON.parse(JSON.stringify(template))
  added.id = 'mod.tmp.added'
  added.title = '临时新增已核实条目（测试重建）'
  added.demand = '临时测试词'
  added.aliases = ['临时测试词', '重建测试']
  const tmpEntries = join(work, 'entries-added.json')
  const tmpIndex = join(work, 'index-added.json')
  writeFileSync(tmpEntries, JSON.stringify({ ...base, entries: [...base.entries, added] }, null, 2))

  const built = runJson(['build', '--entries', tmpEntries, '--out', tmpIndex])
  assert.equal(built.status, 0, `新增记录后 build 应成功:\n${built.stdout}`)
  assert.equal(built.json.ok, true)
  assert.equal(built.json.entryCount, base.entries.length + 1)

  const hit = runJson(['search', '临时测试词', '--index', tmpIndex, '--json'])
  assert.equal(hit.status, 0)
  assert.ok(idsOf(hit.json).includes('mod.tmp.added'), '重建后的索引应能查到新增条目')

  const recheck = runJson(['check', '--entries', tmpEntries, '--index', tmpIndex])
  assert.equal(recheck.status, 0, `重建后的索引应通过 check:\n${recheck.stdout}`)

  const stale = runJson(['check', '--entries', tmpEntries, '--index', INDEX])
  assert.equal(stale.status, 1, '条目源新增但索引未重建时应被 check 判为过期')
  assert.equal(stale.json.ok, false)
  assert.ok(stale.json.errors.some(e => e.kind === 'index' && e.reason.includes('不同步')), '应报告索引不同步')

  // 5. 失效引用检测：坏路径 + 越界行号 + 不存在稳定标识 + 不存在工单
  const bad = JSON.parse(JSON.stringify(added))
  bad.id = 'mod.tmp.broken'
  bad.sources = ['docs/not-exist.md#L1-L3', 'probes/RiftBossProbe-0.4.6/ModActor.cs#L99999-L100000']
  bad.stableIds = ['mcd2:func:/Script/No.Such#Missing']
  bad.ticketRefs = ['999']
  const badEntries = join(work, 'entries-bad.json')
  const badIndex = join(work, 'index-bad.json')
  writeFileSync(badEntries, JSON.stringify({ ...base, entries: [...base.entries, bad] }, null, 2))

  const badCheck = runJson(['check', '--entries', badEntries, '--index', tmpIndex])
  assert.equal(badCheck.status, 1, '失效引用应被 check 检测')
  assert.equal(badCheck.json.ok, false)
  const errs = badCheck.json.errors.filter(e => e.entryId === 'mod.tmp.broken')
  assert.equal(errs.filter(e => e.kind === 'source').length, 2, '应报出 2 条失效 source（坏路径 + 越界行号）')
  assert.ok(errs.some(e => e.kind === 'source' && e.reason.includes('路径不存在')))
  assert.ok(errs.some(e => e.kind === 'source' && e.reason.includes('行号超出范围')))
  assert.ok(errs.some(e => e.kind === 'stableId'), '应报出失效稳定标识')
  assert.ok(errs.some(e => e.kind === 'ticket'), '应报出失效工单引用')

  const badBuild = runJson(['build', '--entries', badEntries, '--out', badIndex])
  assert.equal(badBuild.status, 1, '存在失效引用时 build 应失败')
  assert.equal(badBuild.json.ok, false)
  assert.equal(existsSync(badIndex), false, '存在失效引用时 build 不应写出索引')

  // 6. 隐私脱敏检查
  const username = (process.env.USERNAME || '').toLowerCase()
  for (const file of ['knowledge-entries.json', 'knowledge-index.json']) {
    const txt = readFileSync(join(CATALOG, file), 'utf8').toLowerCase()
    assert.equal(txt.includes('c:\\users\\') || txt.includes('c:/users/'), false, `${file} 含绝对用户路径`)
    if (username && username.length >= 3) {
      assert.equal(txt.includes(username), false, `${file} 含本机用户名`)
    }
  }
} finally {
  rmSync(work, { recursive: true, force: true })
}

console.log(JSON.stringify({
  allAssertionsPassed: true,
  entryCount: check.json.entryCount,
  dropGroups: drop.json.groups.map(g => `${g.generation}:${g.count}`),
  returnGroups: ret.json.groups.map(g => `${g.generation}:${g.count}`),
  wallGroups: wall.json.groups.map(g => `${g.generation}:${g.count}`),
  indexContentHash: JSON.parse(readFileSync(INDEX, 'utf8')).contentHash
}, null, 2))
