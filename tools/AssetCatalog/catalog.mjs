#!/usr/bin/env node
// 050 二代场景资产按地貌编目工具（零第三方依赖，Node.js 18+，离线执行，不启动游戏）
//
// 输入：本机扫描产物 .scratch/endless-rift-roadmap/catalog/.local/mcd2-1.2.2.0-full.json.gz
//       （由 node tools/Mcd2Index/scan.mjs scan --assets-dir <本机解包资产目录> 生成，gitignore，不入库）
// 输出：.scratch/endless-rift-roadmap/catalog/mcd2-scene-assets.json（仅元数据，不含原始资产）
//
// 用法：
//   node tools/AssetCatalog/catalog.mjs build   [--full <full.json.gz>] [--out <mcd2-scene-assets.json>]
//   node tools/AssetCatalog/catalog.mjs check   [--full <full.json.gz>] [--out <mcd2-scene-assets.json>]
//   node tools/AssetCatalog/catalog.mjs samples <forest|jungle> [--out <mcd2-scene-assets.json>]
//
// 口径说明（与验收标准对应）：
//   - 稳定标识：沿用 003 的 mcd2:asset:<UnrealPath>；仅元数据，不复制 .uasset/.umap/.ubulk 等原始资产。
//   - 来源地貌：按解包目录映射（ForestA1/ForestA2/ForestA2_WoodlandMansion=forest；LushT1 推断为 jungle，
//     Decor/Prefabs/DingyJungle 目录名直含 Jungle；其余按目录名映射）。
//   - 尺寸/碰撞：索引不含几何与碰撞数据，全部保留 unknown，不得臆测。
//   - 可用性：indexed=索引确认主资产存在；missing_primary=仅有孤立 .ubulk 缺主 .uasset（不可引用）。
//   - 放置区分：可放置=索引确认存在的静态网格/材质候选（仅静态层，不代表实机验证）；
//     待实测=蓝图组合件或类别不明需运行时确认；不可用=缺失主资产。

import { createHash } from 'node:crypto'
import { existsSync, readFileSync, writeFileSync } from 'node:fs'
import { gunzipSync } from 'node:zlib'
import { dirname, resolve } from 'node:path'
import { fileURLToPath } from 'node:url'

const __dirname = dirname(fileURLToPath(import.meta.url))
const REPO_ROOT = resolve(__dirname, '..', '..')
const CATALOG_DIR = resolve(REPO_ROOT, '.scratch', 'endless-rift-roadmap', 'catalog')
const DEFAULT_FULL = resolve(CATALOG_DIR, '.local', 'mcd2-1.2.2.0-full.json.gz')
const DEFAULT_OUT = resolve(CATALOG_DIR, 'mcd2-scene-assets.json')

const ENV_PREFIX = '/Game/Spicewood/Art/Environment/'
const JUNGLE_PREFAB_PREFIX = '/Game/Decor/Prefabs/DingyJungle/'
const JUNGLE_PREFAB_ID = 'mcd2:asset:/Game/Decor/Prefabs/DingyJungle/Jungle_DesignAssets/BlockCurve'

const BIOME_MAP = {
  forest: { label: '森林', sourceDirs: ['ForestA1', 'ForestA2', 'ForestA2_WoodlandMansion'], evidence: 'directory' },
  jungle: {
    label: '丛林',
    sourceDirs: ['LushT1', 'DingyJungle'],
    evidence: 'inferred',
    note: '索引中无名为 Jungle 的完整地貌目录：LushT1 含藤蔓、滴水叶、睡莲、孢子花等丛林植被（按植被特征推断）；Decor/Prefabs/DingyJungle 目录名直含 Jungle（仅 1 个预置件 BlockCurve）。待 054 实机/美术确认。'
  },
  generic: { label: '通用与可交互', sourceDirs: ['Generic', 'Interactables', 'MinecartStations'], evidence: 'directory' },
  carapace: { label: '甲壳', sourceDirs: ['CarapaceA1'], evidence: 'directory' },
  deepdark: { label: '深暗', sourceDirs: ['DeepDark'], evidence: 'directory' },
  desert: { label: '沙漠', sourceDirs: ['DesertA1'], evidence: 'directory' },
  fungus: { label: '真菌', sourceDirs: ['Fungus'], evidence: 'directory' },
  meadows: { label: '草甸', sourceDirs: ['MeadowsA2'], evidence: 'directory' },
  menu: { label: '菜单大厅', sourceDirs: ['Menu_Lobby'], evidence: 'directory' },
  peaks: { label: '山峰', sourceDirs: ['PeaksA1'], evidence: 'directory' },
  plains: { label: '平原', sourceDirs: ['PlainsA1', 'PlainsA2'], evidence: 'directory' },
  ravines: { label: '沟壑', sourceDirs: ['Ravines'], evidence: 'directory' },
  camp: { label: '营地', sourceDirs: ['SpicewoodCamp', 'campa1'], evidence: 'directory' },
  town: { label: '城镇', sourceDirs: ['Town'], evidence: 'directory' },
  wellspring: { label: '泉原', sourceDirs: ['WellspringPlains'], evidence: 'directory' }
}

const DIR_TO_BIOME = {}
for (const [biome, info] of Object.entries(BIOME_MAP)) {
  for (const dir of info.sourceDirs) DIR_TO_BIOME[dir] = biome
}

// 静态网格按路径段归为「方块/模块件」还是「装饰/植被/道具」；未命中者为 decor
const BLOCK_SEGMENTS = new Set([
  'Architecture', 'Structures', 'Blockers', 'Blocker', 'TerrainPatch', 'PathRibs', 'Remnants',
  'Carapaces', 'ChunkedNacre', 'FallingBlock', 'Shellglass', 'Interactable', 'Interactables',
  'LevelGimmicks', 'Gimmicks', 'OutpostGate'
])

// 可追溯样例：森林与丛林各给「可放置」「待实测」样例（另列 1 条缺失主资产样例）
const SAMPLE_IDS = {
  forest: [
    { id: 'mcd2:asset:/Game/Spicewood/Art/Environment/ForestA1/Architecture/Bridges/SM_ForestA1_EntranceBridge', why: '森林入口木桥（Architecture 静态网格 → block，可放置候选）' },
    { id: 'mcd2:asset:/Game/Spicewood/Art/Environment/ForestA1/Architecture/SM_ForestHouse_01', why: '森林房屋主体（Architecture 静态网格 → block，可放置候选）' },
    { id: 'mcd2:asset:/Game/Spicewood/Art/Environment/ForestA1/Nature/Meshes/Trees/SM_Tree_Spruce_1x1_Var1', why: '云杉 1x1 植被（Nature 静态网格 → decor，可放置候选）' },
    { id: 'mcd2:asset:/Game/Spicewood/Art/Environment/ForestA1/Nature/Foliage/Forest_Grass/MI_Grass_Forest', why: '森林草地材质（material → 可放置候选）' },
    { id: 'mcd2:asset:/Game/Spicewood/Art/Environment/ForestA1/Architecture/BP_ForestHouse_01', why: '森林房屋蓝图组合件（blueprint → kit，待实测）' },
    { id: 'mcd2:asset:/Game/Spicewood/Art/Environment/ForestA1/Architecture/Bridges/BP_ForestA1_Woodcutter_Bridge', why: '伐木工桥蓝图组合件（blueprint → kit，待实测）' }
  ],
  jungle: [
    { id: 'mcd2:asset:/Game/Spicewood/Art/Environment/LushT1/Nature/DripLeaves/SM_LushCaves_LargeDripLeaf', why: '丛林滴水大叶（LushT1 静态网格 → decor，可放置候选；LushT1 推断为 jungle）' },
    { id: 'mcd2:asset:/Game/Spicewood/Art/Environment/LushT1/Nature/DripVines/SM_LushCaves_DripVine_Body', why: '丛林垂藤主体（LushT1 静态网格 → decor，可放置候选）' },
    { id: 'mcd2:asset:/Game/Spicewood/Art/Environment/LushT1/Nature/Foliage/SM_LushCaves_LilyPad', why: '睡莲叶（LushT1 静态网格 → decor，可放置候选）' },
    { id: 'mcd2:asset:/Game/Spicewood/Art/Environment/LushT1/Interactable/Blocker/SM_Lush_Boulder', why: '丛林阻挡巨石（LushT1 Blocker 静态网格 → block，可放置候选）' },
    { id: 'mcd2:asset:/Game/Spicewood/Art/Environment/LushT1/Nature/Foliage/MI_LushCaves_Foliage', why: '丛林植被材质（material → 可放置候选）' },
    { id: 'mcd2:asset:/Game/Spicewood/Art/Environment/LushT1/Nature/DripVines/BP_LushCaves_DripVines', why: '丛林垂藤蓝图组合件（blueprint → kit，待实测）' },
    { id: JUNGLE_PREFAB_ID, why: '唯一路径直含 Jungle 的预置件（DingyJungle/Jungle_DesignAssets/BlockCurve，索引类别 other_uasset → unknown，待实测）' }
  ]
}

function fail(message) {
  console.error(message)
  process.exit(1)
}

function parseArgs(argv) {
  const positional = []
  const opts = {}
  for (let i = 0; i < argv.length; i++) {
    const a = argv[i]
    if (a.startsWith('--')) {
      const key = a.slice(2)
      const next = argv[i + 1]
      if (next !== undefined && !next.startsWith('--')) {
        opts[key] = next
        i++
      } else {
        opts[key] = true
      }
    } else {
      positional.push(a)
    }
  }
  return { positional, opts }
}

const cmpStr = (a, b) => (a < b ? -1 : a > b ? 1 : 0)

function stableValue(v) {
  if (Array.isArray(v)) return v.map(stableValue)
  if (v && typeof v === 'object') {
    const out = {}
    for (const k of Object.keys(v).sort()) out[k] = stableValue(v[k])
    return out
  }
  return v
}

const sha256 = text => createHash('sha256').update(text, 'utf8').digest('hex')
const basenameOf = unrealPath => unrealPath.split('/').pop()
const assetIdToUnrealPath = id => id.replace(/^mcd2:asset:/, '')

function loadFullIndex(fullPath) {
  if (!existsSync(fullPath)) fail(`完整索引不存在: ${fullPath}\n请先运行: node tools/Mcd2Index/scan.mjs scan --assets-dir <本机解包资产目录>`)
  try {
    return JSON.parse(gunzipSync(readFileSync(fullPath)).toString('utf8'))
  } catch (err) {
    fail(`完整索引解析失败: ${fullPath}\n${err.message}`)
  }
}

function biomeOf(unrealPath) {
  if (unrealPath.startsWith(ENV_PREFIX)) {
    const dir = unrealPath.slice(ENV_PREFIX.length).split('/')[0]
    return { biome: DIR_TO_BIOME[dir] || 'unknown', sourceDir: dir }
  }
  if (unrealPath.startsWith(JUNGLE_PREFAB_PREFIX)) return { biome: 'jungle', sourceDir: 'DingyJungle' }
  return { biome: 'unknown', sourceDir: '' }
}

function kindOf(asset) {
  if (asset.category === 'material') return 'material'
  if (asset.category === 'blueprint') return 'kit'
  if (asset.category === 'static_mesh') {
    const segs = asset.unrealPath.split('/')
    return segs.some(s => BLOCK_SEGMENTS.has(s)) ? 'block' : 'decor'
  }
  return null
}

function placementOf(kind, availability) {
  if (availability !== 'indexed') return '不可用'
  if (kind === 'kit' || kind === 'unknown') return '待实测'
  return '可放置'
}

function orphanIdFromStem(stem) {
  const unreal = stem.startsWith('Dungeons/Content/')
    ? '/Game/' + stem.slice('Dungeons/Content/'.length)
    : stem.startsWith('Engine/Content/')
      ? '/Engine/' + stem.slice('Engine/Content/'.length)
      : stem
  return { id: 'mcd2:asset:' + unreal, unrealPath: unreal }
}

function buildCatalog(full) {
  const scoped = full.assets.filter(a => a.unrealPath.startsWith(ENV_PREFIX) || a.unrealPath.startsWith(JUNGLE_PREFAB_PREFIX))

  const scopeCategoryCounts = {}
  for (const a of scoped) scopeCategoryCounts[a.category] = (scopeCategoryCounts[a.category] || 0) + 1

  const entries = []
  const outOfScope = {}
  for (const a of scoped) {
    const { biome } = biomeOf(a.unrealPath)
    let kind = kindOf(a)
    if (a.id === JUNGLE_PREFAB_ID) kind = 'unknown' // 唯一路径直含 Jungle 的预置件，类别 other_uasset，保留为待实测样例
    if (!kind) {
      outOfScope[a.category] = (outOfScope[a.category] || 0) + 1
      continue
    }
    const availability = 'indexed'
    entries.push({
      id: a.id,
      name: basenameOf(a.unrealPath),
      kind,
      biome,
      dimensions: 'unknown',
      collision: 'unknown',
      availability,
      placement: placementOf(kind, availability),
      level: a.level || 'name_only'
    })
  }

  // 缺失主资产的孤立 .ubulk：报告并作为不可用条目列入，供选择器拦截
  const missingReferences = []
  for (const orphan of full.diagnostics.orphanCompanions || []) {
    const { id, unrealPath } = orphanIdFromStem(orphan.stem)
    const { biome } = biomeOf(unrealPath)
    missingReferences.push({
      id,
      stem: orphan.stem,
      companionExts: orphan.companionExts,
      biome,
      reason: '缺主 .uasset，仅有孤立 .ubulk，不可引用'
    })
    entries.push({
      id,
      name: basenameOf(unrealPath),
      kind: 'unknown',
      biome,
      dimensions: 'unknown',
      collision: 'unknown',
      availability: 'missing_primary',
      placement: '不可用',
      level: 'name_only'
    })
  }

  entries.sort((a, b) => cmpStr(a.id, b.id))

  const byKind = {}
  const byBiome = {}
  const byPlacement = {}
  const byAvailability = {}
  for (const e of entries) {
    byKind[e.kind] = (byKind[e.kind] || 0) + 1
    byBiome[e.biome] = (byBiome[e.biome] || 0) + 1
    byPlacement[e.placement] = (byPlacement[e.placement] || 0) + 1
    byAvailability[e.availability] = (byAvailability[e.availability] || 0) + 1
  }

  // 重名（同 basename 跨目录）统计
  const nameGroups = new Map()
  for (const e of entries) {
    if (!nameGroups.has(e.name)) nameGroups.set(e.name, [])
    nameGroups.get(e.name).push(e.id)
  }
  const dupGroups = [...nameGroups.entries()].filter(([, ids]) => ids.length > 1)
    .sort((a, b) => b[1].length - a[1].length || cmpStr(a[0], b[0]))
  const duplicateNames = {
    groupCount: dupGroups.length,
    entryCount: dupGroups.reduce((n, [, ids]) => n + ids.length, 0),
    samples: dupGroups.slice(0, 25).map(([name, ids]) => ({ name, count: ids.length, ids }))
  }

  // 样例校验：必须存在、必须覆盖「可放置」与「待实测」
  const entryById = new Map(entries.map(e => [e.id, e]))
  const samples = {}
  for (const [biome, list] of Object.entries(SAMPLE_IDS)) {
    samples[biome] = list.map(s => {
      const e = entryById.get(s.id)
      if (!e) throw new Error(`样例不存在于编目条目: ${s.id}`)
      if (e.biome !== biome) throw new Error(`样例地貌不符: ${s.id} 期望 ${biome} 实际 ${e.biome}`)
      return { id: e.id, name: e.name, kind: e.kind, biome: e.biome, placement: e.placement, availability: e.availability, why: s.why }
    })
    const placements = new Set(samples[biome].map(s => s.placement))
    if (!placements.has('可放置') || !placements.has('待实测')) {
      throw new Error(`样例 ${biome} 必须同时包含「可放置」与「待实测」`)
    }
  }

  const biomes = Object.entries(BIOME_MAP).map(([id, info]) => ({
    id,
    label: info.label,
    sourceDirs: info.sourceDirs,
    evidence: info.evidence,
    ...(info.note ? { note: info.note } : {})
  }))

  const catalog = {
    schemaVersion: 1,
    meta: {
      gameVersion: full.meta.gameVersion,
      sdkPackage: full.meta.sdkPackage,
      generator: 'tools/AssetCatalog/catalog.mjs',
      sourceFullIndex: 'catalog/.local/mcd2-1.2.2.0-full.json.gz（gitignore，本机扫描产物，由 tools/Mcd2Index/scan.mjs 生成）',
      overallHash: full.hashes.overallHash,
      assetsHash: full.hashes.assetsHash,
      scope: '/Game/Spicewood/Art/Environment/** 与 /Game/Decor/Prefabs/DingyJungle/** 的四类场景资产（block/kit/decor/material），另含 2 个缺失主资产的孤立 .ubulk 与 1 个 Jungle 预置件；仅元数据，不含原始资产',
      constraint: '全部条目仅来自离线索引；不得把「可放置」当作实机已验证，尺寸与碰撞保留 unknown。'
    },
    fieldNotes: {
      id: '稳定标识 mcd2:asset:<UnrealPath>（沿用 003）',
      kind: 'block=静态建筑/地形/阻挡模块件；kit=蓝图组合件（BP_*）；decor=静态装饰/植被/道具；material=材质；unknown=缺失主资产或类别不明',
      biome: 'forest=ForestA1/ForestA2/ForestA2_WoodlandMansion；jungle=LushT1（推断）+DingyJungle（目录名）；generic=Generic/Interactables/MinecartStations；其余见 biomes',
      dimensions: '索引不含几何尺寸，全部保留 unknown',
      collision: '索引不含碰撞信息，全部保留 unknown',
      availability: 'indexed=索引确认主资产存在；missing_primary=仅有孤立 .ubulk 缺主 .uasset，不可引用',
      placement: '可放置=索引确认存在的静态网格/材质候选（仅静态层，不代表实机验证）；待实测=蓝图组合件或类别不明需运行时确认；不可用=缺失主资产',
      level: '沿用 003 三级证据级别；环境资产在覆写表中未授予实机或可调用级别，故均为 name_only'
    },
    biomes,
    summary: {
      scopedIndexAssets: scoped.length,
      scopeCategoryCounts,
      outOfScopeCategories: outOfScope,
      entriesTotal: entries.length,
      byKind,
      byBiome,
      byPlacement,
      byAvailability
    },
    samples,
    diagnostics: {
      duplicateAssetIds: (full.diagnostics.duplicateAssetIds || []).length,
      duplicateIdSamples: full.diagnostics.duplicateAssetIds || [],
      duplicateNames,
      missingReferences,
      unrecognizedFiles: full.diagnostics.unrecognizedAssetFiles || [],
      missingIndexSources: full.meta.missingSources || []
    },
    entries
  }
  catalog.meta.catalogHash = sha256(JSON.stringify(stableValue({ biomes: catalog.biomes, summary: catalog.summary, samples: catalog.samples, diagnostics: catalog.diagnostics, entries: catalog.entries })))
  return catalog
}

function serializeCatalog(cat) {
  const { entries, ...headObj } = cat
  const head = JSON.stringify(headObj, null, 2)
  const lines = entries.map(e => '    ' + JSON.stringify(e))
  return head.replace(/\n}$/, ',\n  "entries": [\n' + lines.join(',\n') + '\n  ]\n}') + '\n'
}

function checkCatalogText(text, full, fullPath) {
  const errors = []
  const username = (process.env.USERNAME || process.env.USER || '').toLowerCase()
  const lower = text.toLowerCase()
  if (lower.includes('c:\\users\\') || lower.includes('c:/users/')) errors.push('输出含绝对用户路径')
  if (username && username.length >= 3 && lower.includes(username)) errors.push('输出含本机用户名')
  let parsed
  try {
    parsed = JSON.parse(text)
  } catch (err) {
    return { errors: [`输出不是合法 JSON: ${err.message}`], parsed: null }
  }
  if (parsed.schemaVersion !== 1) errors.push('schemaVersion 必须为 1')
  if (!Array.isArray(parsed.entries) || !parsed.entries.length) errors.push('entries 为空')
  if (parsed.meta.overallHash !== full.hashes.overallHash) errors.push('overallHash 与完整索引不一致')
  for (const e of parsed.entries || []) {
    if (!e.id || !e.id.startsWith('mcd2:asset:')) errors.push(`条目 id 非法: ${e.id}`)
    if (e.dimensions !== 'unknown') errors.push(`尺寸应保留 unknown: ${e.id}`)
    if (e.collision !== 'unknown') errors.push(`碰撞应保留 unknown: ${e.id}`)
    if (!['indexed', 'missing_primary'].includes(e.availability)) errors.push(`availability 非法: ${e.id}`)
    if (!['可放置', '待实测', '不可用'].includes(e.placement)) errors.push(`placement 非法: ${e.id}`)
  }
  for (const biome of ['forest', 'jungle']) {
    const list = parsed.samples && parsed.samples[biome]
    if (!Array.isArray(list) || !list.length) {
      errors.push(`缺少 ${biome} 样例`)
      continue
    }
    const placements = new Set(list.map(s => s.placement))
    if (!placements.has('可放置') || !placements.has('待实测')) errors.push(`${biome} 样例必须同时含「可放置」与「待实测」`)
    const ids = new Set(parsed.entries.map(e => e.id))
    for (const s of list) if (!ids.has(s.id)) errors.push(`${biome} 样例不在 entries: ${s.id}`)
  }
  // 与完整索引重新构建结果逐字节比对，检测过期或手改
  const expected = serializeCatalog(buildCatalog(full))
  if (expected !== text) errors.push('索引与当前完整索引重建结果不同步（过期或被手工修改），请运行 build')
  return { errors, parsed }
}

function cmdBuild(opts) {
  const fullPath = resolve(opts.full || DEFAULT_FULL)
  const outPath = resolve(opts.out || DEFAULT_OUT)
  const full = loadFullIndex(fullPath)
  const cat = buildCatalog(full)
  const text = serializeCatalog(cat)
  const { errors } = checkCatalogText(text, full, fullPath)
  if (errors.length) {
    console.log(JSON.stringify({ ok: false, errorCount: errors.length, errors }, null, 2))
    process.exitCode = 1
    return
  }
  writeFileSync(outPath, text)
  console.log(JSON.stringify({
    ok: true,
    built: outPath,
    entriesTotal: cat.summary.entriesTotal,
    byKind: cat.summary.byKind,
    byPlacement: cat.summary.byPlacement,
    byBiome: { forest: cat.summary.byBiome.forest || 0, jungle: cat.summary.byBiome.jungle || 0 },
    duplicateNameGroups: cat.diagnostics.duplicateNames.groupCount,
    missingReferences: cat.diagnostics.missingReferences.length,
    catalogHash: cat.meta.catalogHash
  }, null, 2))
}

function cmdCheck(opts) {
  const fullPath = resolve(opts.full || DEFAULT_FULL)
  const outPath = resolve(opts.out || DEFAULT_OUT)
  if (!existsSync(outPath)) {
    console.log(JSON.stringify({ ok: false, errorCount: 1, errors: [`编目文件不存在: ${outPath}，请先运行 build`] }, null, 2))
    process.exitCode = 1
    return
  }
  const full = loadFullIndex(fullPath)
  const text = readFileSync(outPath, 'utf8').replaceAll('\r\n', '\n')
  const { errors, parsed } = checkCatalogText(text, full, fullPath)
  console.log(JSON.stringify({
    ok: errors.length === 0,
    catalogFile: outPath,
    entriesTotal: parsed ? parsed.entries.length : 0,
    catalogHash: parsed ? parsed.meta.catalogHash : null,
    errorCount: errors.length,
    errors
  }, null, 2))
  if (errors.length) process.exitCode = 1
}

function cmdSamples(positional, opts) {
  const biome = positional[0]
  if (!['forest', 'jungle'].includes(biome)) fail('用法: node tools/AssetCatalog/catalog.mjs samples <forest|jungle> [--out <mcd2-scene-assets.json>]')
  const outPath = resolve(opts.out || DEFAULT_OUT)
  if (!existsSync(outPath)) fail(`编目文件不存在: ${outPath}，请先运行 build`)
  const cat = JSON.parse(readFileSync(outPath, 'utf8'))
  const lines = [`${biome}（${BIOME_MAP[biome].label}）样例：${cat.samples[biome].length} 条`]
  for (const s of cat.samples[biome]) {
    lines.push(`  [${s.placement}] ${s.id}`)
    lines.push(`      kind=${s.kind} · availability=${s.availability} · 尺寸=unknown · 碰撞=unknown`)
    lines.push(`      ${s.why}`)
  }
  console.log(lines.join('\n'))
}

const { positional, opts } = parseArgs(process.argv.slice(2))
const cmd = positional.shift()
switch (cmd) {
  case 'build':
    cmdBuild(opts)
    break
  case 'check':
    cmdCheck(opts)
    break
  case 'samples':
    cmdSamples(positional, opts)
    break
  default:
    fail([
      '用法:',
      '  node tools/AssetCatalog/catalog.mjs build   [--full <full.json.gz>] [--out <mcd2-scene-assets.json>]',
      '  node tools/AssetCatalog/catalog.mjs check   [--full <full.json.gz>] [--out <mcd2-scene-assets.json>]',
      '  node tools/AssetCatalog/catalog.mjs samples <forest|jungle> [--out <mcd2-scene-assets.json>]'
    ].join('\n'))
}
