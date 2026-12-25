#!/usr/bin/env node
// 004 两代知识库中文检索工具（零第三方依赖，Node.js 18+，离线执行，不启动游戏）
//
// 用法（在仓库根目录或任意目录执行均可，默认路径按脚本位置定位仓库根）：
//   node tools/KnowledgeSearch/knowledge.mjs build  [--entries <path>] [--out <path>]
//   node tools/KnowledgeSearch/knowledge.mjs search <中文词> [--index <path>] [--gen mcd1|mcd2|mod] [--json] [--limit N]
//   node tools/KnowledgeSearch/knowledge.mjs show   <条目 id> [--index <path>] [--json]
//   node tools/KnowledgeSearch/knowledge.mjs check  [--entries <path>] [--index <path>]
//
// 数据流：
//   catalog/knowledge-entries.json（人工核实维护的条目源，含出处行号/工单/稳定标识引用）
//     -> build -> catalog/knowledge-index.json（确定性倒排词表 + 条目快照 + contentHash）
//     -> search -> 按游戏代际（一代 MCD1 / 二代 MCD2 / Mod 0.4.x）分组输出
//   check 校验：schema、sources 文件与行号范围、ticketRefs 工单编号、stableIds 稳定标识、索引与条目源同步。

import { createHash } from 'node:crypto'
import { existsSync, readFileSync, readdirSync, statSync, writeFileSync } from 'node:fs'
import { dirname, isAbsolute, join, resolve } from 'node:path'
import { fileURLToPath } from 'node:url'

const __dirname = dirname(fileURLToPath(import.meta.url))
const REPO_ROOT = resolve(__dirname, '..', '..')
const ROADMAP_DIR = join(REPO_ROOT, '.scratch', 'endless-rift-roadmap')
const CATALOG_DIR = join(ROADMAP_DIR, 'catalog')
const ISSUES_DIR = join(ROADMAP_DIR, 'issues')
const DEFAULT_ENTRIES = join(CATALOG_DIR, 'knowledge-entries.json')
const DEFAULT_INDEX = join(CATALOG_DIR, 'knowledge-index.json')
const EXAMPLES_FILE = join(CATALOG_DIR, 'mcd2-1.2.2.0-examples.json')
const OVERLAY_FILE = join(CATALOG_DIR, 'mcd2-evidence-overlay.json')

const BOOLEAN_OPTS = new Set(['json'])
const LOCATOR_TYPES = ['文献核查', '离线索引', '源码检查', '离线仿真', '实机遥测']
const VERIFY_STATUS = ['实机已验证', '离线核查·已证实', '离线核查·待实机', '留空待证']
const VERIFY_LEVELS = ['live_verified', 'binding_callable', 'name_only', 'n/a']
const ENTRY_ID_RE = /^[a-z][a-z0-9]*(\.[a-z0-9-]+){2,}$/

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
      if (!BOOLEAN_OPTS.has(key) && next !== undefined && !next.startsWith('--')) {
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

const norm = s => String(s).trim().toLowerCase()

function stableValue(v) {
  if (Array.isArray(v)) return v.map(stableValue)
  if (v && typeof v === 'object') {
    const out = {}
    for (const k of Object.keys(v).sort()) out[k] = stableValue(v[k])
    return out
  }
  return v
}

const stableJson = v => JSON.stringify(stableValue(v))
const sha256 = text => createHash('sha256').update(text, 'utf8').digest('hex')

const isNonEmptyStr = v => typeof v === 'string' && v.trim().length > 0
const isNonEmptyStrArray = v => Array.isArray(v) && v.length > 0 && v.every(isNonEmptyStr)

function readEntries(filePath) {
  if (!existsSync(filePath)) fail(`条目源不存在: ${filePath}`)
  try {
    return JSON.parse(readFileSync(filePath, 'utf8'))
  } catch (err) {
    fail(`条目源 JSON 解析失败: ${filePath}\n${err.message}`)
  }
}

function listTicketIds() {
  if (!existsSync(ISSUES_DIR)) return new Set()
  return new Set(
    readdirSync(ISSUES_DIR)
      .filter(f => /^\d{3}-[a-z0-9-]+\.md$/.test(f))
      .map(f => f.slice(0, 3))
  )
}

function collectKnownStableIds() {
  const ids = new Set()
  if (existsSync(EXAMPLES_FILE)) {
    const ex = JSON.parse(readFileSync(EXAMPLES_FILE, 'utf8'))
    for (const domain of Object.values(ex.examples || {})) {
      for (const t of domain.types || []) {
        if (t.id) ids.add(t.id)
        for (const f of t.highlightedFunctions || []) if (f.id) ids.add(f.id)
        for (const p of t.highlightedProperties || []) if (p.id) ids.add(p.id)
      }
      for (const s of domain.sdkHelpers || []) if (s.id) ids.add(s.id)
      for (const a of domain.assets || []) if (a.id) ids.add(a.id)
      for (const a of domain.sampleRelatedAssets || []) if (a.id) ids.add(a.id)
    }
  }
  if (existsSync(OVERLAY_FILE)) {
    const ov = JSON.parse(readFileSync(OVERLAY_FILE, 'utf8'))
    for (const k of Object.keys(ov.entries || {})) ids.add(k)
  }
  return ids
}

function parseSourceRef(ref) {
  const m = String(ref).match(/^([^#]+?)(?:#L(\d+)(?:-L(\d+))?)?$/)
  if (!m) return null
  const start = m[2] ? Number(m[2]) : null
  const end = m[3] ? Number(m[3]) : start
  return { path: m[1], start, end }
}

function checkSourceRef(ref) {
  if (typeof ref !== 'string' || !ref.trim()) return '空引用'
  if (isAbsolute(ref) || /^[A-Za-z]:/.test(ref) || ref.startsWith('/') || ref.startsWith('\\')) return '禁止绝对路径，必须使用仓库根相对路径'
  const parsed = parseSourceRef(ref)
  if (!parsed) return '格式无法解析（应为 <路径> 或 <路径>#L<起>-L<止>）'
  const rel = parsed.path.replaceAll('\\', '/')
  if (rel.split('/').includes('..')) return '禁止 .. 越界路径'
  const abs = join(REPO_ROOT, ...rel.split('/'))
  if (!existsSync(abs)) return `路径不存在: ${rel}`
  const st = statSync(abs)
  if (parsed.start === null) return null
  if (!st.isFile()) return `带行号引用必须指向文件: ${rel}`
  const text = readFileSync(abs, 'utf8').replaceAll('\r\n', '\n')
  const lines = text.split('\n')
  const lineCount = text.endsWith('\n') ? lines.length - 1 : lines.length
  if (parsed.start < 1 || parsed.end < parsed.start || parsed.end > lineCount) {
    return `行号超出范围（${rel} 共 ${lineCount} 行）: #L${parsed.start}-L${parsed.end}`
  }
  const slice = lines.slice(parsed.start - 1, parsed.end)
  if (!slice.some(l => l.trim().length > 0)) return `行号区间为空: #L${parsed.start}-L${parsed.end}`
  return null
}

function validateEntries(data) {
  const errors = []
  const push = (entryId, kind, ref, reason) => errors.push({ entryId, kind, ref, reason })
  if (!data || typeof data !== 'object' || Array.isArray(data)) {
    push('(root)', 'schema', '', '根节点不是对象')
    return { errors, entries: [] }
  }
  if (data.schemaVersion !== 1) push('(root)', 'schema', 'schemaVersion', '必须为 1')
  const generations = Array.isArray(data.generations) ? data.generations : []
  if (!generations.length) push('(root)', 'schema', 'generations', 'generations 必须为非空数组')
  const genIds = new Set()
  for (const g of generations) {
    if (!g || !isNonEmptyStr(g.id) || !isNonEmptyStr(g.label) || !isNonEmptyStr(g.short)) {
      push('(root)', 'schema', 'generations', '每个代际需要 id/label/short 非空字符串')
      continue
    }
    if (genIds.has(g.id)) push('(root)', 'schema', 'generations', `代际 id 重复: ${g.id}`)
    genIds.add(g.id)
  }
  const entries = Array.isArray(data.entries) ? data.entries : []
  if (!entries.length) push('(root)', 'schema', 'entries', 'entries 必须为非空数组')
  const ticketIds = listTicketIds()
  const knownStableIds = collectKnownStableIds()
  const seenIds = new Set()

  for (const e of entries) {
    const id = e && typeof e.id === 'string' ? e.id : '(missing-id)'
    if (!e || typeof e !== 'object') {
      push(id, 'schema', '', '条目不是对象')
      continue
    }
    if (!isNonEmptyStr(e.id) || !ENTRY_ID_RE.test(e.id)) push(id, 'schema', 'id', 'id 需为形如 mcd1.tower.mob-drops 的稳定标识')
    if (seenIds.has(e.id)) push(id, 'schema', 'id', '条目 id 重复')
    seenIds.add(e.id)
    if (!genIds.has(e.generation)) push(id, 'schema', 'generation', `未知代际: ${e.generation}`)
    for (const key of ['title', 'demand', 'game', 'version']) {
      if (!isNonEmptyStr(e[key])) push(id, 'schema', key, `${key} 必须为非空字符串`)
    }
    if (!isNonEmptyStrArray(e.aliases)) push(id, 'schema', 'aliases', 'aliases 必须为非空字符串数组')
    if (!e.locator || typeof e.locator !== 'object') {
      push(id, 'schema', 'locator', '缺少 locator 对象')
    } else {
      if (!LOCATOR_TYPES.includes(e.locator.type)) push(id, 'schema', 'locator.type', `定位方式 type 必须为 ${LOCATOR_TYPES.join(' / ')} 之一`)
      if (!isNonEmptyStr(e.locator.how)) push(id, 'schema', 'locator.how', 'locator.how 必须为非空字符串')
    }
    if (!isNonEmptyStrArray(e.failureRoutes)) push(id, 'schema', 'failureRoutes', 'failureRoutes 必须为非空字符串数组')
    if (!e.verification || typeof e.verification !== 'object') {
      push(id, 'schema', 'verification', '缺少 verification 对象')
    } else {
      if (!VERIFY_STATUS.includes(e.verification.status)) push(id, 'schema', 'verification.status', `验证状态必须为 ${VERIFY_STATUS.join(' / ')} 之一`)
      if (!VERIFY_LEVELS.includes(e.verification.level)) push(id, 'schema', 'verification.level', `level 必须为 ${VERIFY_LEVELS.join(' / ')} 之一`)
      if (!isNonEmptyStr(e.verification.note)) push(id, 'schema', 'verification.note', 'verification.note 必须为非空字符串')
    }
    if (!isNonEmptyStrArray(e.reusableCases)) push(id, 'schema', 'reusableCases', 'reusableCases 必须为非空字符串数组')
    if (!isNonEmptyStrArray(e.sources)) {
      push(id, 'schema', 'sources', 'sources 必须为非空字符串数组')
    } else {
      for (const ref of e.sources) {
        const problem = checkSourceRef(ref)
        if (problem) push(id, 'source', ref, problem)
      }
    }
    if (!Array.isArray(e.ticketRefs)) {
      push(id, 'schema', 'ticketRefs', 'ticketRefs 必须为数组')
    } else {
      for (const t of e.ticketRefs) {
        if (typeof t !== 'string' || !/^\d{3}$/.test(t)) {
          push(id, 'ticket', String(t), '工单编号必须为三位数字字符串')
        } else if (!ticketIds.has(t)) {
          push(id, 'ticket', t, `工单不存在: issues/${t}-*.md`)
        }
      }
    }
    if (!Array.isArray(e.stableIds)) {
      push(id, 'schema', 'stableIds', 'stableIds 必须为数组')
    } else {
      for (const sid of e.stableIds) {
        if (typeof sid !== 'string' || !sid.startsWith('mcd2:')) {
          push(id, 'stableId', String(sid), '稳定标识必须以 mcd2: 开头')
        } else if (!knownStableIds.has(sid)) {
          push(id, 'stableId', sid, '稳定标识不存在于 examples.json 或 mcd2-evidence-overlay.json')
        }
      }
    }
  }
  return { errors, entries }
}

function buildIndex(data) {
  const entries = data.entries
  const terms = {}
  for (const e of entries) {
    const words = new Set([e.demand, ...e.aliases].map(norm).filter(Boolean))
    for (const w of words) {
      if (!terms[w]) terms[w] = []
      if (!terms[w].includes(e.id)) terms[w].push(e.id)
    }
  }
  const sortedTerms = {}
  for (const k of Object.keys(terms).sort()) sortedTerms[k] = terms[k]
  const byGeneration = {}
  for (const g of data.generations) byGeneration[g.id] = entries.filter(e => e.generation === g.id).length
  const byStatus = {}
  for (const s of VERIFY_STATUS) {
    const n = entries.filter(e => e.verification.status === s).length
    if (n) byStatus[s] = n
  }
  return {
    schemaVersion: 1,
    generator: 'tools/KnowledgeSearch/knowledge.mjs',
    source: 'catalog/knowledge-entries.json',
    entryCount: entries.length,
    contentHash: sha256(stableJson({ generations: data.generations, entries })),
    generations: data.generations,
    stats: { byGeneration, byStatus },
    terms: sortedTerms,
    entries
  }
}

function searchIndex(index, query, opts = {}) {
  const q = norm(query)
  if (!q) return []
  const results = []
  index.entries.forEach((e, order) => {
    if (opts.gen && e.generation !== opts.gen) return
    let score = 0
    const hits = []
    if (norm(e.demand) === q) {
      score += 120
      hits.push('demand')
    }
    const aliasExact = e.aliases.filter(a => norm(a) === q)
    if (aliasExact.length) {
      score += 80
      hits.push('alias:' + aliasExact[0])
    }
    const aliasPartial = e.aliases.filter(a => {
      const n = norm(a)
      return n !== q && n.length >= 2 && q.length >= 2 && (n.includes(q) || q.includes(n))
    })
    if (aliasPartial.length) {
      score += 30
      hits.push('alias~:' + aliasPartial[0])
    }
    if (norm(e.title).includes(q)) {
      score += 20
      hits.push('title')
    }
    const body = [e.game, e.version, e.locator.how, e.verification.note, ...e.failureRoutes, ...e.reusableCases, e.id].map(norm)
    if (body.some(t => t.includes(q))) {
      score += 5
      hits.push('body')
    }
    if (score > 0) results.push({ entry: e, score, hits, order })
  })
  results.sort((a, b) => b.score - a.score || a.order - b.order)
  // 信噪比规则：存在直接命中（demand/别名，score >= 80）时，仅保留标题级及以上命中（score >= 20），过滤正文顺带提及的弱命中。
  const top = results.length ? results[0].score : 0
  const filtered = top >= 80 ? results.filter(r => r.score >= 20) : results
  const limited = opts.limit ? filtered.slice(0, opts.limit) : filtered
  return limited.map(({ order, ...rest }) => rest)
}

function groupResults(index, results) {
  const groups = []
  for (const g of index.generations) {
    const items = results.filter(r => r.entry.generation === g.id)
    if (items.length) groups.push({ generation: g.id, label: g.label, short: g.short, count: items.length, results: items })
  }
  const known = new Set(index.generations.map(g => g.id))
  const others = results.filter(r => !known.has(r.entry.generation))
  if (others.length) groups.push({ generation: 'other', label: '其他', short: '其他', count: others.length, results: others })
  return groups
}

function renderText(query, groups) {
  const total = groups.reduce((n, g) => n + g.count, 0)
  const lines = [`查询：${query}（命中 ${total} 条，按游戏代际分组）`]
  if (!groups.length) {
    lines.push('未命中。可尝试更短的中文词（如「掉落」「回城」「绕墙」），或运行 check 查看条目源状态。')
    return lines.join('\n')
  }
  for (const g of groups) {
    lines.push('', `【${g.label}】 ${g.count} 条`)
    for (const r of g.results) {
      const e = r.entry
      lines.push(`  ${e.id} · ${e.title}`)
      lines.push(`    游戏 / 版本：${e.game} · ${e.version}`)
      lines.push(`    定位方式：${e.locator.type} — ${e.locator.how}`)
      lines.push('    失败路线：')
      for (const f of e.failureRoutes) lines.push(`      - ${f}`)
      lines.push(`    验证状态：${e.verification.status}（${e.verification.level}） — ${e.verification.note}`)
      lines.push('    可复用案例：')
      for (const c of e.reusableCases) lines.push(`      - ${c}`)
      lines.push(`    出处：${e.sources.join('；')}`)
      lines.push(`    关联工单：${e.ticketRefs.join('、')}${e.stableIds.length ? ' · 稳定标识：' + e.stableIds.join('、') : ''}`)
    }
  }
  return lines.join('\n')
}

function readIndex(filePath) {
  if (!existsSync(filePath)) fail(`索引不存在: ${filePath}。请先运行 node tools/KnowledgeSearch/knowledge.mjs build`)
  try {
    return JSON.parse(readFileSync(filePath, 'utf8'))
  } catch (err) {
    fail(`索引 JSON 解析失败: ${filePath}\n${err.message}`)
  }
}

function cmdBuild(opts) {
  const entriesPath = resolve(opts.entries || DEFAULT_ENTRIES)
  const outPath = resolve(opts.out || DEFAULT_INDEX)
  const data = readEntries(entriesPath)
  const { errors } = validateEntries(data)
  if (errors.length) {
    console.log(JSON.stringify({ ok: false, entries: entriesPath, errorCount: errors.length, errors }, null, 2))
    process.exitCode = 1
    return
  }
  const index = buildIndex(data)
  writeFileSync(outPath, JSON.stringify(index, null, 2) + '\n')
  console.log(JSON.stringify({
    ok: true,
    built: outPath,
    entryCount: index.entryCount,
    terms: Object.keys(index.terms).length,
    contentHash: index.contentHash
  }, null, 2))
}

function cmdCheck(opts) {
  const entriesPath = resolve(opts.entries || DEFAULT_ENTRIES)
  const indexPath = resolve(opts.index || DEFAULT_INDEX)
  const data = readEntries(entriesPath)
  const { errors } = validateEntries(data)
  const indexErrors = []
  let indexStatus = 'ok'
  if (!existsSync(indexPath)) {
    indexStatus = 'missing'
    indexErrors.push({ entryId: '(index)', kind: 'index', ref: indexPath, reason: '索引文件不存在，请运行 build' })
  } else if (errors.length === 0) {
    const expected = JSON.stringify(buildIndex(data), null, 2) + '\n'
    const actual = readFileSync(indexPath, 'utf8').replaceAll('\r\n', '\n')
    if (expected !== actual) {
      indexStatus = 'stale'
      indexErrors.push({ entryId: '(index)', kind: 'index', ref: indexPath, reason: '索引与条目源不同步（过期或被手工修改），请运行 build' })
    }
  } else {
    indexStatus = 'skipped'
  }
  const all = [...errors, ...indexErrors]
  console.log(JSON.stringify({
    ok: all.length === 0,
    entriesFile: entriesPath,
    indexFile: indexPath,
    entryCount: Array.isArray(data && data.entries) ? data.entries.length : 0,
    indexStatus,
    errorCount: all.length,
    errors: all
  }, null, 2))
  if (all.length) process.exitCode = 1
}

function cmdSearch(positional, opts) {
  const query = positional.join(' ').trim()
  if (!query) fail('用法: node tools/KnowledgeSearch/knowledge.mjs search <中文词> [--index <path>] [--gen mcd1|mcd2|mod] [--json] [--limit N]')
  const index = readIndex(resolve(opts.index || DEFAULT_INDEX))
  const limit = opts.limit !== undefined ? Number(opts.limit) : undefined
  if (limit !== undefined && (!Number.isInteger(limit) || limit < 1)) fail('--limit 必须为正整数')
  const results = searchIndex(index, query, { gen: typeof opts.gen === 'string' ? opts.gen : undefined, limit })
  const groups = groupResults(index, results)
  if (opts.json) {
    console.log(JSON.stringify({ query, total: results.length, groups }, null, 2))
    return
  }
  console.log(renderText(query, groups))
}

function cmdShow(positional, opts) {
  const id = positional[0]
  if (!id) fail('用法: node tools/KnowledgeSearch/knowledge.mjs show <条目 id> [--index <path>] [--json]')
  const index = readIndex(resolve(opts.index || DEFAULT_INDEX))
  const entry = index.entries.find(e => e.id === id)
  if (!entry) fail(`未找到条目: ${id}`)
  if (opts.json) {
    console.log(JSON.stringify(entry, null, 2))
    return
  }
  const gen = index.generations.find(g => g.id === entry.generation) || { label: entry.generation, short: entry.generation }
  console.log(renderText(entry.title, [{ generation: gen.id, label: gen.label, short: gen.short, count: 1, results: [{ entry, score: 0, hits: [] }] }]))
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
  case 'search':
    cmdSearch(positional, opts)
    break
  case 'show':
    cmdShow(positional, opts)
    break
  default:
    fail([
      '用法:',
      '  node tools/KnowledgeSearch/knowledge.mjs build  [--entries <path>] [--out <path>]',
      '  node tools/KnowledgeSearch/knowledge.mjs search <中文词> [--index <path>] [--gen mcd1|mcd2|mod] [--json] [--limit N]',
      '  node tools/KnowledgeSearch/knowledge.mjs show   <条目 id> [--index <path>] [--json]',
      '  node tools/KnowledgeSearch/knowledge.mjs check  [--entries <path>] [--index <path>]'
    ].join('\n'))
}
