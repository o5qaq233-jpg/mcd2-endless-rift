#!/usr/bin/env node
// Build tools/RiftLab/asset-palette.js & scenarios-data.js from 050 catalog & scenarios.json.
// Zero runtime network/external dependency; offline deterministic generation.
import { readFileSync, writeFileSync } from 'node:fs'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'

const dir = dirname(fileURLToPath(import.meta.url))
const repoRoot = join(dir, '..', '..')
const catalogPath = join(repoRoot, '.scratch', 'endless-rift-roadmap', 'catalog', 'mcd2-scene-assets.json')
const scenariosPath = join(dir, 'scenarios.json')

const catalog = JSON.parse(readFileSync(catalogPath, 'utf8'))

const BIOME_CN = Object.fromEntries(catalog.biomes.map(b => [b.id, b.label]))
const KIND_CN = {
  block: '建筑方块',
  kit: '组合件',
  decor: '装饰植被',
  material: '材质',
  unknown: '未知/缺失'
}
const BIOME_COLORS = {
  forest: '#4b8658',
  jungle: '#2f9b6f',
  generic: '#7c8a96',
  carapace: '#7d608f',
  deepdark: '#2b4d63',
  desert: '#c49d5a',
  fungus: '#b85c6b',
  meadows: '#6ea858',
  ravines: '#856b5a',
  other: '#6d7a88'
}

const KEYWORD_CN = [
  [/bridge|plank|boardwalk/i, '木桥', ['桥梁', '木桥', '桥板', '通道']],
  [/wall|fence|palisade|brick|stoneblock|gate|arch/i, '石墙拱门', ['石墙', '围墙', '城墙', '墙体', '拱门', '大门']],
  [/pillar|column|post/i, '石柱', ['石柱', '柱子', '立柱', '掩体']],
  [/stair|step/i, '台阶', ['台阶', '楼梯', '石阶']],
  [/door|portal/i, '传送门', ['大门', '传送门', '入口']],
  [/floor|ground|tile|\bpath\b|cobble/i, '地面砖', ['地面', '地板', '石砖', '路面']],
  [/roof|hut|house|building|mansion|tower|ruin|temple/i, '建筑屋体', ['建筑', '屋顶', '遗迹', '木屋', '堡垒']],
  [/campfire|torch|lantern|brazier|candle|firepit/i, '篝火照明', ['篝火', '火把', '灯笼', '火盆', '照明']],
  [/tree|oak|birch|pine|spruce|\blog\b|stump|trunk/i, '树木', ['树', '橡树', '松树', '木桩', '树干']],
  [/vine|lily|drip|spore|fern|bush|shrub|foliage|leaf|leaves|grass|moss/i, '丛林植被', ['藤蔓', '草丛', '苔藓', '灌木', '植被', '花草']],
  [/mushroom|fungus|shroom/i, '蘑菇', ['蘑菇', '真菌', '菌盖']],
  [/rock|boulder|cliff|stone|crystal|\bore\b/i, '岩石', ['岩石', '石头', '巨石', '矿石', '悬崖']],
  [/barrel|crate|chest|wagon|cart|rail|minecart/i, '道具容器', ['木桶', '箱子', '宝箱', '矿车', '铁轨']],
  [/water|pond|river|waterfall|puddle|lava/i, '水体熔岩', ['水面', '河流', '水池', '熔岩']],
  [/banner|flag|carpet|rug|sign|statue|altar/i, '徽饰雕像', ['旗帜', '地毯', '路牌', '雕像', '祭坛']],
  [/skull|bone|web|cobweb|cage|chain/i, '地下城杂物', ['头骨', '蛛网', '铁链', '牢笼']],
  [/^MI_|^M_|material/i, '表面材质', ['材质', '贴图', '着色']]
]

function buildChineseMeta(entry) {
  const unrealPath = entry.id.replace(/^mcd2:asset:/, '')
  const segments = unrealPath.split('/')
  const rawName = entry.name || segments[segments.length - 1] || entry.id
  const parentFolder = segments.length >= 2 ? segments[segments.length - 2] : ''
  const matchTarget = `${rawName} ${parentFolder}`
  const biomeLabel = BIOME_CN[entry.biome] || entry.biome
  const kindLabel = KIND_CN[entry.kind] || entry.kind
  const aliases = new Set([biomeLabel, kindLabel])
  let primaryTag = kindLabel
  for (const [re, label, extra] of KEYWORD_CN) {
    if (re.test(matchTarget)) {
      if (primaryTag === kindLabel) primaryTag = label
      for (const a of extra) aliases.add(a)
    }
  }
  const suffix = rawName.replace(/^(SM|BP|MI|M|T|SK|PF)_/i, '').replace(/^[A-Z]{2,4}\d?_/, '')
  const cnName = `${biomeLabel}${primaryTag} · ${suffix}`
  return {
    id: entry.id,
    name: rawName,
    cnName,
    aliases: [...aliases].join(' '),
    biome: entry.biome,
    biomeLabel,
    kind: entry.kind,
    kindLabel,
    placement: entry.placement,
    availability: entry.availability,
    color: entry.placement === '不可用' ? '#5c3b40' : (BIOME_COLORS[entry.biome] || '#6d7a88'),
    hasThumbnail: false
  }
}

const items = catalog.entries.map(buildChineseMeta)
// Sort unavailable items easily discoverable in tests while keeping usable items first per biome
const payload = {
  schemaVersion: 1,
  catalogHash: catalog.meta.catalogHash,
  total: items.length,
  biomes: catalog.biomes.map(b => ({ id: b.id, label: b.label })),
  kinds: Object.entries(KIND_CN).map(([id, label]) => ({ id, label })),
  items
}

const paletteJs = `// Auto-generated from .scratch/endless-rift-roadmap/catalog/mcd2-scene-assets.json by build-asset-palette.mjs\nconst RIFT_ASSET_PALETTE = ${JSON.stringify(payload)};\nif (typeof module !== 'undefined') module.exports = RIFT_ASSET_PALETTE;\n`
writeFileSync(join(dir, 'asset-palette.js'), paletteJs, 'utf8')

const scenariosRaw = readFileSync(scenariosPath, 'utf8')
const scenariosJs = `// Auto-generated from tools/RiftLab/scenarios.json by build-asset-palette.mjs\nconst RIFT_SCENARIO_LIBRARY = ${scenariosRaw.trim()};\nif (typeof module !== 'undefined') module.exports = RIFT_SCENARIO_LIBRARY;\n`
writeFileSync(join(dir, 'scenarios-data.js'), scenariosJs, 'utf8')

const unavailable = items.filter(x => x.placement === '不可用').length
const forestCount = items.filter(x => x.biome === 'forest').length
const jungleCount = items.filter(x => x.biome === 'jungle').length
console.log(JSON.stringify({ ok: true, total: items.length, forestCount, jungleCount, unavailable }))
