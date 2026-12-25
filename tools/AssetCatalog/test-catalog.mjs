#!/usr/bin/env node
// 050 场景资产编目自动化验证套件（需本机已运行 scan.mjs 生成 .local 完整索引）：
// 1) 默认编目与完整索引同步，check 通过
// 2) 稳定标识、地貌、尺寸/碰撞（保留 unknown）、可用性、放置区分字段完整
// 3) 森林与丛林各含「可放置」与「待实测」样例，且样例可追溯到 entries
// 4) 重复与缺失引用被报告（孤立 .ubulk 列为不可用条目；同名跨目录/大小写变体）
// 5) 仅元数据：catalog 目录无原始资产文件，输出不含本机用户名或绝对路径
// 6) 构建确定性（两次 build 字节一致）与篡改检测（手改尺寸后 check 失败）

import assert from 'node:assert/strict'
import { spawnSync } from 'node:child_process'
import { existsSync, mkdtempSync, readdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { dirname, join, resolve } from 'node:path'
import { fileURLToPath } from 'node:url'

const __dirname = dirname(fileURLToPath(import.meta.url))
const REPO_ROOT = resolve(__dirname, '..', '..')
const TOOL = join(__dirname, 'catalog.mjs')
const CATALOG = resolve(REPO_ROOT, '.scratch', 'endless-rift-roadmap', 'catalog')
const CATALOG_FILE = join(CATALOG, 'mcd2-scene-assets.json')
const FULL = join(CATALOG, '.local', 'mcd2-1.2.2.0-full.json.gz')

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

assert.ok(existsSync(FULL), `缺少完整索引 ${FULL}；请先运行 node tools/Mcd2Index/scan.mjs scan --assets-dir <本机解包资产目录>`)
assert.ok(existsSync(CATALOG_FILE), `缺少编目 ${CATALOG_FILE}；请先运行 node tools/AssetCatalog/catalog.mjs build`)

// 1. 默认编目与完整索引同步
const check = runJson(['check'])
assert.equal(check.status, 0, `默认 check 应通过:\n${check.stdout}`)
assert.equal(check.json.ok, true)
assert.equal(check.json.errorCount, 0)

const cat = JSON.parse(readFileSync(CATALOG_FILE, 'utf8'))
assert.equal(cat.schemaVersion, 1)
assert.equal(cat.meta.gameVersion, '1.2.2.0')
assert.equal(cat.meta.overallHash, 'e66d5b192ba03bbcec045381afa1b957d4468431959185dc04b535ef31c71834')

// 2. 字段与口径不变量
const KINDS = new Set(['block', 'kit', 'decor', 'material', 'unknown'])
const PLACEMENTS = new Set(['可放置', '待实测', '不可用'])
const AVAIL = new Set(['indexed', 'missing_primary'])
for (const e of cat.entries) {
  assert.ok(e.id.startsWith('mcd2:asset:/Game/'), `稳定标识非法: ${e.id}`)
  assert.ok(KINDS.has(e.kind), `kind 非法: ${e.id}`)
  assert.ok(e.biome && e.biome !== 'unknown', `biome 缺失: ${e.id}`)
  assert.equal(e.dimensions, 'unknown', `尺寸必须保留 unknown: ${e.id}`)
  assert.equal(e.collision, 'unknown', `碰撞必须保留 unknown: ${e.id}`)
  assert.ok(AVAIL.has(e.availability), `availability 非法: ${e.id}`)
  assert.ok(PLACEMENTS.has(e.placement), `placement 非法: ${e.id}`)
  assert.equal(e.availability === 'indexed' && e.placement === '不可用', false, `indexed 条目不应为不可用: ${e.id}`)
}
const s = cat.summary
assert.equal(s.entriesTotal, cat.entries.length)
assert.equal(Object.values(s.byKind).reduce((a, b) => a + b, 0), cat.entries.length)
assert.equal(Object.values(s.byPlacement).reduce((a, b) => a + b, 0), cat.entries.length)
assert.equal(Object.values(s.byBiome).reduce((a, b) => a + b, 0), cat.entries.length)
assert.ok(s.byKind.block > 0 && s.byKind.kit > 0 && s.byKind.decor > 0 && s.byKind.material > 0)
assert.equal(s.byPlacement['可放置'], s.byKind.block + s.byKind.decor + s.byKind.material, '可放置应等于静态网格与材质候选之和')
assert.equal(s.byPlacement['待实测'], s.byKind.kit + (cat.entries.filter(e => e.kind === 'unknown' && e.availability === 'indexed').length))
assert.equal(s.byPlacement['不可用'], s.byAvailability.missing_primary)

// 3. 森林与丛林样例：各含可放置与待实测，可追溯到 entries
const byId = new Map(cat.entries.map(e => [e.id, e]))
for (const biome of ['forest', 'jungle']) {
  const list = cat.samples[biome]
  assert.ok(Array.isArray(list) && list.length >= 2, `${biome} 样例不足`)
  const placements = new Set(list.map(x => x.placement))
  assert.ok(placements.has('可放置'), `${biome} 样例缺「可放置」`)
  assert.ok(placements.has('待实测'), `${biome} 样例缺「待实测」`)
  for (const smp of list) {
    const e = byId.get(smp.id)
    assert.ok(e, `${biome} 样例不在 entries: ${smp.id}`)
    assert.equal(e.biome, biome, `${biome} 样例地貌不符: ${smp.id}`)
    assert.equal(e.placement, smp.placement)
    assert.ok(smp.why && smp.why.length > 0, `样例缺说明: ${smp.id}`)
  }
  assert.ok(s.byBiome[biome] >= list.length, `${biome} 编目总数小于样例数`)
}
const jungleBiome = cat.biomes.find(b => b.id === 'jungle')
assert.ok(jungleBiome && jungleBiome.evidence === 'inferred' && jungleBiome.note.includes('LushT1'), 'jungle 必须标注为推断来源并说明')

// 4. 重复与缺失引用报告
assert.equal(cat.diagnostics.duplicateAssetIds, 0, '稳定标识不应重复')
assert.ok(cat.diagnostics.duplicateNames.groupCount >= 1, '应报告同名跨目录重复')
assert.ok(cat.diagnostics.duplicateNames.samples.some(g => /campfire/i.test(g.name)), '应报告 SM_Campfire/SM_CampFire 大小写变体重复')
assert.equal(cat.diagnostics.missingReferences.length, 2, '应报告 2 个缺失主资产的孤立 .ubulk')
for (const mr of cat.diagnostics.missingReferences) {
  assert.ok(mr.id.includes('SM_Campfire') && mr.reason.includes('缺主 .uasset'))
  const e = byId.get(mr.id)
  assert.ok(e, `缺失引用应列入 entries 供拦截: ${mr.id}`)
  assert.equal(e.availability, 'missing_primary')
  assert.equal(e.placement, '不可用')
}
assert.equal(cat.diagnostics.unrecognizedFiles.length, 4, '应保留 4 个 .ushaderbytecode 未识别文件报告')

// 5. 仅元数据与隐私
const forbiddenExt = ['.uasset', '.umap', '.ubulk', '.pak', '.ucas', '.utoc', '.zip', '.7z', '.rar']
for (const f of readdirSync(CATALOG)) {
  assert.equal(forbiddenExt.some(ext => f.toLowerCase().endsWith(ext)), false, `catalog 目录不应含原始资产: ${f}`)
}
const rawText = readFileSync(CATALOG_FILE, 'utf8')
const lower = rawText.toLowerCase()
assert.equal(lower.includes('c:\\users\\') || lower.includes('c:/users/'), false, '编目含绝对用户路径')
const username = (process.env.USERNAME || '').toLowerCase()
if (username && username.length >= 3) assert.equal(lower.includes(username), false, '编目含本机用户名')
assert.ok(rawText.length < 2 * 1024 * 1024, '编目应为轻量元数据（<2MB）')

// 6. 构建确定性与篡改检测
const work = mkdtempSync(join(tmpdir(), 'rift_catalog_'))
try {
  const out1 = join(work, 'cat1.json')
  const out2 = join(work, 'cat2.json')
  assert.equal(run(['build', '--out', out1]).status, 0)
  assert.equal(run(['build', '--out', out2]).status, 0)
  assert.equal(readFileSync(out1, 'utf8'), readFileSync(out2, 'utf8'), '两次 build 应字节一致')

  const tampered = rawText.replace('"dimensions":"unknown"', '"dimensions":"100x100x100"')
  assert.notEqual(tampered, rawText)
  const badFile = join(work, 'cat-bad.json')
  writeFileSync(badFile, tampered)
  const bad = runJson(['check', '--out', badFile])
  assert.equal(bad.status, 1, '手改尺寸后 check 应失败')
  assert.equal(bad.json.ok, false)
  assert.ok(bad.json.errors.some(e => e.includes('unknown')), '应报出尺寸必须保留 unknown')
  assert.ok(bad.json.errors.some(e => e.includes('不同步')), '应报出与重建结果不同步')

  const textF = run(['samples', 'forest'])
  assert.equal(textF.status, 0)
  assert.ok(textF.stdout.includes('[可放置]') && textF.stdout.includes('[待实测]') && textF.stdout.includes('尺寸=unknown'))
  const textJ = run(['samples', 'jungle'])
  assert.equal(textJ.status, 0)
  assert.ok(textJ.stdout.includes('[可放置]') && textJ.stdout.includes('[待实测]') && textJ.stdout.includes('LushT1'))
} finally {
  rmSync(work, { recursive: true, force: true })
}

console.log(JSON.stringify({
  allAssertionsPassed: true,
  entriesTotal: cat.entries.length,
  byKind: cat.summary.byKind,
  byPlacement: cat.summary.byPlacement,
  forestEntries: cat.summary.byBiome.forest,
  jungleEntries: cat.summary.byBiome.jungle,
  forestSamples: cat.samples.forest.length,
  jungleSamples: cat.samples.jungle.length,
  duplicateNameGroups: cat.diagnostics.duplicateNames.groupCount,
  missingReferences: cat.diagnostics.missingReferences.length,
  catalogHash: cat.meta.catalogHash
}, null, 2))
