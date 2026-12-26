// Run from any directory with Node.js 18+. Markdown issues are the source of truth.
// Deterministic, 0-token generator for TASKBOARD.md, DEPENDENCIES.md, README.md progress block, and SVG visual assets.
import {mkdirSync, readFileSync, readdirSync, writeFileSync} from 'node:fs'
import {fileURLToPath} from 'node:url'
import {dirname, join} from 'node:path'
import assert from 'node:assert/strict'

const root = dirname(fileURLToPath(import.meta.url))
const repoRoot = dirname(dirname(root))
const assetsDir = join(root, 'assets')
const checkMode = process.argv.includes('--check')

const readText = fullPath => readFileSync(fullPath, 'utf8').replaceAll('\r\n', '\n')
const read = f => readText(join(root, f))

const modelTable = read('MODEL-ROUTING.md')
const state = {
  'ready-for-agent': '待认领',
  'in-progress': '开发中',
  'playtest': '待试玩',
  'review': '待复核',
  'done': '已完成',
  'paused': '暂停',
}

// Three-color visual system:
// - done (Emerald Green): done
// - progress (Amber Orange): in-progress / playtest / review
// - todo (Coral Red): ready-for-agent / paused
const COLORS = {
  done: '#2da44e',
  progress: '#d97706',
  todo: '#e5534b',
}

const FONT_STACK = "-apple-system, BlinkMacSystemFont, 'Segoe UI', 'PingFang SC', 'Microsoft YaHei', 'Noto Sans CJK SC', sans-serif"

const escXml = s => String(s)
  .replaceAll('&', '&amp;')
  .replaceAll('<', '&lt;')
  .replaceAll('>', '&gt;')
  .replaceAll('"', '&quot;')

const pct = (part, total) => total ? (part / total * 100).toFixed(1) + '%' : '0.0%'

const files = readdirSync(join(root, 'issues')).filter(f => f.endsWith('.md')).sort()
const tasks = files.map((file, i) => {
  const source = read('issues/' + file)
  const id = file.slice(0, 3)
  assert.match(file, /^\d{3}-[a-z0-9-]+\.md$/)
  assert.equal(Number(id), i + 1, file)
  assert.ok(source.startsWith('# ' + id + ' · '), file)
  const title = source.split('\n')[0].slice(8)
  const field = name => {
    const prefix = '- ' + name + '　'
    const lines = source.split('\n').filter(s => s.startsWith(prefix))
    assert.equal(lines.length, 1, file + ' ' + name)
    return lines[0].slice(prefix.length).trim()
  }
  const status = field('Status')
  const owner = field('负责人')
  const priority = field('Priority')
  assert.ok(Object.hasOwn(state, status), file)
  assert.match(priority, /^P[0-3]$/)
  const model = field('Model').split(' / ')[0]
  assert.ok(modelTable.includes('|' + model + '|' + field('Model').split(' / ')[1] + '|'), file)
  const raw = field('Blocked by')
  const deps = raw === 'None' ? [] : raw.split(/、(?=\[\d{3} )/).map(link => {
    const match = link.match(/^\[(\d{3}) (.+)\]\((.+)\)$/)
    assert.ok(match && Number(match[1]) > 0 && Number(match[1]) < Number(id), file + ' blocker ' + link)
    assert.equal(match[3], files[Number(match[1]) - 1])
    assert.ok(read('issues/' + match[3]).startsWith('# ' + match[1] + ' · ' + match[2] + '\n'), link)
    return match[1]
  })
  assert.equal(new Set(deps).size, deps.length)
  const checkedCount = (source.match(/^- \[[xX]\] /gm) || []).length
  const uncheckedCount = (source.match(/^- \[ \] /gm) || []).length
  const totalChecks = checkedCount + uncheckedCount
  assert.ok(totalChecks >= 3, file)
  if (status === 'done') assert.ok(uncheckedCount === 0, file + ' incomplete checks')
  return {
    id,
    file,
    title,
    priority,
    model,
    status,
    owner,
    deps,
    group: field('模块'),
    verify: field('验证'),
    checkedCount,
    totalChecks,
  }
})

const ref = id => tasks[Number(id) - 1]
const short = id => '[' + id + '](issues/' + ref(id).file + ')'
const full = t => '[' + t.id + ' ' + t.title + '](issues/' + t.file + ')'
const list = ids => ids.map(short).join('、') || '—'

const BADGES = {
  'cat-done': {file: 'badge-cat-done.svg', label: '已完成', color: COLORS.done, kind: 'done', width: 84},
  'cat-progress': {file: 'badge-cat-progress.svg', label: '进行中', color: COLORS.progress, kind: 'progress', width: 84},
  'cat-todo': {file: 'badge-cat-todo.svg', label: '未完成', color: COLORS.todo, kind: 'todo', width: 84},
  'done': {file: 'badge-done.svg', label: '已完成', color: COLORS.done, kind: 'done', width: 138},
  'in-progress': {file: 'badge-in-progress.svg', label: '进行中 · 开发中', color: COLORS.progress, kind: 'progress', width: 138},
  'playtest': {file: 'badge-playtest.svg', label: '进行中 · 待试玩', color: COLORS.progress, kind: 'progress', width: 138},
  'review': {file: 'badge-review.svg', label: '进行中 · 待复核', color: COLORS.progress, kind: 'progress', width: 138},
  'ready': {file: 'badge-ready.svg', label: '未完成 · 可认领', color: COLORS.todo, kind: 'todo', width: 138},
  'blocked': {file: 'badge-blocked.svg', label: '未完成 · 等待前置', color: COLORS.todo, kind: 'todo', width: 138},
  'paused': {file: 'badge-paused.svg', label: '未完成 · 暂停', color: COLORS.todo, kind: 'todo', width: 138},
}

for (const t of tasks) {
  t.wait = t.deps.filter(id => ref(id).status !== 'done')
  if (t.status === 'done') assert.equal(t.wait.length, 0, t.id + ' unmet blockers')
  t.available = !t.wait.length && t.status === 'ready-for-agent' && t.owner === '待认领'

  if (t.status === 'done') {
    t.category = 'done'
    t.badgeKey = 'done'
    t.label = '已完成'
  } else if (t.status === 'in-progress' || t.status === 'playtest' || t.status === 'review') {
    t.category = 'progress'
    t.badgeKey = t.status
    t.label = BADGES[t.badgeKey].label
  } else {
    t.category = 'todo'
    if (t.status === 'paused') t.badgeKey = 'paused'
    else t.badgeKey = t.wait.length ? 'blocked' : 'ready'
    t.label = BADGES[t.badgeKey].label
  }
}

const select = f => tasks.filter(f)
const ids = f => select(f).map(t => t.id)
const ready = select(t => t.available)
const priorities = ['P0', 'P1', 'P2', 'P3']
const groups = [...new Set(tasks.map(t => t.group))]

const totalCount = tasks.length
const doneCount = select(t => t.category === 'done').length
const progressCount = select(t => t.category === 'progress').length
const todoCount = select(t => t.category === 'todo').length

// ---- SVG Generators (pure deterministic strings) ----

function renderBadgeSvg({label, color, kind, width}) {
  const height = 22
  const r = 11
  let icon = ''
  if (kind === 'done') {
    icon = '<path d="M10.5 11.2 L12.8 13.5 L16.8 8.8" fill="none" stroke="#ffffff" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round"/>'
  } else if (kind === 'progress') {
    icon = '<circle cx="13.5" cy="11" r="4" fill="none" stroke="#ffffff" stroke-width="1.7" opacity="0.95"/>'
      + '<path d="M13.5 7 A4 4 0 0 1 13.5 15 Z" fill="#ffffff"/>'
  } else {
    icon = '<circle cx="13.5" cy="11" r="3.6" fill="none" stroke="#ffffff" stroke-width="1.7" opacity="0.95"/>'
  }
  const textX = Math.round((width + 18) / 2)
  return [
    `<svg xmlns="http://www.w3.org/2000/svg" width="${width}" height="${height}" viewBox="0 0 ${width} ${height}" role="img" aria-label="${escXml(label)}">`,
    `  <rect width="${width}" height="${height}" rx="${r}" fill="${color}"/>`,
    `  ${icon}`,
    `  <text x="${textX}" y="14.7" text-anchor="middle" fill="#ffffff" font-family="${FONT_STACK}" font-size="11" font-weight="600">${escXml(label)}</text>`,
    '</svg>',
    '',
  ].join('\n')
}

function renderStackedBarSegments(x, y, width, height, radius, done, progress, todo, clipId) {
  const total = done + progress + todo || 1
  const doneW = +(width * done / total).toFixed(2)
  const progW = +(width * progress / total).toFixed(2)
  const todoW = +(Math.max(0, width - doneW - progW)).toFixed(2)
  const parts = [
    `<defs><clipPath id="${clipId}"><rect x="${x}" y="${y}" width="${width}" height="${height}" rx="${radius}"/></clipPath></defs>`,
    `<g clip-path="url(#${clipId})">`,
  ]
  if (doneW > 0) parts.push(`  <rect x="${x}" y="${y}" width="${doneW}" height="${height}" fill="${COLORS.done}"/>`)
  if (progW > 0) parts.push(`  <rect x="${+(x + doneW).toFixed(2)}" y="${y}" width="${progW}" height="${height}" fill="${COLORS.progress}"/>`)
  if (todoW > 0) parts.push(`  <rect x="${+(x + doneW + progW).toFixed(2)}" y="${y}" width="${todoW}" height="${height}" fill="${COLORS.todo}"/>`)
  parts.push('</g>')
  return parts.join('\n')
}

function renderModuleBarSvg(code, name, rows) {
  const done = rows.filter(t => t.category === 'done').length
  const prog = rows.filter(t => t.category === 'progress').length
  const todo = rows.filter(t => t.category === 'todo').length
  const total = rows.length
  const barW = 148
  const width = 204
  const height = 18
  const donePct = pct(done, total)
  return [
    `<svg xmlns="http://www.w3.org/2000/svg" width="${width}" height="${height}" viewBox="0 0 ${width} ${height}" role="img" aria-label="${escXml(name)} ${donePct}">`,
    renderStackedBarSegments(0, 3, barW, 12, 6, done, prog, todo, 'mod-' + code),
    `  <text x="${barW + 8}" y="13" fill="#6e7781" font-family="${FONT_STACK}" font-size="11.5" font-weight="600">${escXml(donePct)}</text>`,
    '</svg>',
    '',
  ].join('\n')
}

function renderDashboardSvg(theme) {
  const isDark = theme === 'dark'
  const t = isDark ? {
    bg: '#0d1117',
    card: '#161b22',
    border: '#30363d',
    divider: '#21262d',
    title: '#f0f6fc',
    text: '#c9d1d9',
    muted: '#8b949e',
    chipBg: '#21262d',
  } : {
    bg: '#ffffff',
    card: '#f6f8fa',
    border: '#d0d7de',
    divider: '#e6ebf1',
    title: '#1f2328',
    text: '#24292f',
    muted: '#57606a',
    chipBg: '#ffffff',
  }

  const W = 860
  const padX = 28
  const innerW = W - padX * 2 // 804

  // Tile grid layout: 16 columns x N rows
  const cols = 16
  const tileGap = 6
  const tileW = Math.floor((innerW - tileGap * (cols - 1)) / cols) // 44
  const tileH = 22
  const tileRows = Math.ceil(totalCount / cols)
  const gridOffsetX = padX + Math.floor((innerW - (cols * tileW + (cols - 1) * tileGap)) / 2)

  // Module rows: 2 columns x ceil(groups.length / 2)
  const modRows = Math.ceil(groups.length / 2)

  const headerY = 34
  const barY = 74
  const barH = 20
  const legendY = 122
  const gridTitleY = 162
  const gridStartY = 176
  const gridHeight = tileRows * tileH + (tileRows - 1) * tileGap
  const modTitleY = gridStartY + gridHeight + 30
  const modStartY = modTitleY + 14
  const modRowH = 28
  const footerY = modStartY + modRows * modRowH + 20
  const H = footerY + 18

  const activePct = pct(doneCount + progressCount, totalCount)
  const donePct = pct(doneCount, totalCount)
  const progPct = pct(progressCount, totalCount)
  const todoPct = pct(todoCount, totalCount)

  const lines = [
    `<svg xmlns="http://www.w3.org/2000/svg" width="${W}" height="${H}" viewBox="0 0 ${W} ${H}" role="img" aria-label="无尽裂隙项目总进度看板">`,
    `  <rect x="0.5" y="0.5" width="${W - 1}" height="${H - 1}" rx="14" fill="${t.bg}" stroke="${t.border}"/>`,
    `  <text x="${padX}" y="${headerY}" fill="${t.title}" font-family="${FONT_STACK}" font-size="18" font-weight="700">无尽裂隙 · 项目总进度</text>`,
    `  <text x="${padX}" y="${headerY + 20}" fill="${t.muted}" font-family="${FONT_STACK}" font-size="12">共 ${totalCount} 张工单 · 推进覆盖率（已完成 + 进行中）${activePct}</text>`,
    `  <text x="${W - padX}" y="${headerY + 6}" text-anchor="end" fill="${COLORS.done}" font-family="${FONT_STACK}" font-size="22" font-weight="800">${donePct}</text>`,
    `  <text x="${W - padX}" y="${headerY + 22}" text-anchor="end" fill="${t.muted}" font-family="${FONT_STACK}" font-size="11.5">已完成 ${doneCount} / ${totalCount}</text>`,
    '',
    '  <!-- Overall 3-color stacked progress bar -->',
    renderStackedBarSegments(padX, barY, innerW, barH, 10, doneCount, progressCount, todoCount, 'overall-' + theme)
      .split('\n').map(l => '  ' + l).join('\n'),
    '',
    '  <!-- Three-color KPI legend -->',
  ]

  const chips = [
    {label: '已完成', sub: `${doneCount} 张 (${donePct})`, color: COLORS.done, x: padX},
    {label: '进行中', sub: `${progressCount} 张 (${progPct})`, color: COLORS.progress, x: padX + 274},
    {label: '未完成', sub: `${todoCount} 张 (${todoPct})`, color: COLORS.todo, x: padX + 548},
  ]
  for (const c of chips) {
    lines.push(
      `  <rect x="${c.x}" y="${legendY - 17}" width="256" height="30" rx="8" fill="${t.card}" stroke="${t.border}"/>`,
      `  <circle cx="${c.x + 16}" cy="${legendY - 2}" r="5.5" fill="${c.color}"/>`,
      `  <text x="${c.x + 29}" y="${legendY + 2}" fill="${t.title}" font-family="${FONT_STACK}" font-size="12.5" font-weight="700">${escXml(c.label)}</text>`,
      `  <text x="${c.x + 244}" y="${legendY + 2}" text-anchor="end" fill="${t.muted}" font-family="${FONT_STACK}" font-size="12" font-weight="600">${escXml(c.sub)}</text>`,
    )
  }

  lines.push(
    '',
    `  <line x1="${padX}" y1="${gridTitleY - 18}" x2="${W - padX}" y2="${gridTitleY - 18}" stroke="${t.divider}"/>`,
    `  <text x="${padX}" y="${gridTitleY}" fill="${t.title}" font-family="${FONT_STACK}" font-size="13" font-weight="700">全量工单状态矩阵（001–${String(totalCount).padStart(3, '0')}）</text>`,
    `  <text x="${W - padX}" y="${gridTitleY}" text-anchor="end" fill="${t.muted}" font-family="${FONT_STACK}" font-size="11">绿 = 已完成 · 橙 = 进行中 · 红 = 未完成</text>`,
    '',
    '  <!-- 64-ticket color matrix -->',
  )

  tasks.forEach((task, idx) => {
    const r = Math.floor(idx / cols)
    const c = idx % cols
    const x = gridOffsetX + c * (tileW + tileGap)
    const y = gridStartY + r * (tileH + tileGap)
    const fill = COLORS[task.category]
    lines.push(
      `  <rect x="${x}" y="${y}" width="${tileW}" height="${tileH}" rx="5" fill="${fill}"/>`,
      `  <text x="${x + tileW / 2}" y="${y + 15}" text-anchor="middle" fill="#ffffff" font-family="ui-monospace, SFMono-Regular, Menlo, Consolas, monospace" font-size="11" font-weight="700">${task.id}</text>`,
    )
  })

  lines.push(
    '',
    `  <line x1="${padX}" y1="${modTitleY - 16}" x2="${W - padX}" y2="${modTitleY - 16}" stroke="${t.divider}"/>`,
    `  <text x="${padX}" y="${modTitleY}" fill="${t.title}" font-family="${FONT_STACK}" font-size="13" font-weight="700">模块进展（A–J）</text>`,
    `  <text x="${W - padX}" y="${modTitleY}" text-anchor="end" fill="${t.muted}" font-family="${FONT_STACK}" font-size="11">数值格式：已完成 / 进行中 / 未完成</text>`,
    '',
    '  <!-- Per-module progress bars -->',
  )

  const colW = 388
  const colGap = innerW - colW * 2 // 28
  groups.forEach((g, idx) => {
    const col = idx % 2
    const row = Math.floor(idx / 2)
    const x = padX + col * (colW + colGap)
    const y = modStartY + row * modRowH
    const rows = select(task => task.group === g)
    const d = rows.filter(task => task.category === 'done').length
    const p = rows.filter(task => task.category === 'progress').length
    const u = rows.filter(task => task.category === 'todo').length
    const code = g[0]
    const barX = x + 162
    const mBarW = 166
    lines.push(
      `  <text x="${x}" y="${y + 13}" fill="${t.text}" font-family="${FONT_STACK}" font-size="12" font-weight="600">${escXml(g)}</text>`,
      renderStackedBarSegments(barX, y + 4, mBarW, 10, 5, d, p, u, `m-${theme}-${code}`)
        .split('\n').map(l => '  ' + l).join('\n'),
      `  <text x="${x + colW}" y="${y + 13}" text-anchor="end" fill="${t.muted}" font-family="ui-monospace, SFMono-Regular, Menlo, Consolas, monospace" font-size="11.5">${d}/${p}/${u}</text>`,
    )
  })

  lines.push(
    '',
    `  <text x="${padX}" y="${footerY}" fill="${t.muted}" font-family="${FONT_STACK}" font-size="11">自动根据 .scratch/endless-rift-roadmap/issues/*.md 实时计算 · GitHub Actions 0 Token 驱动</text>`,
    '</svg>',
    '',
  )
  return lines.join('\n')
}

// ---- Build generated files ----

const generatedFiles = []

for (const b of Object.values(BADGES)) {
  generatedFiles.push({
    absPath: join(assetsDir, b.file),
    label: 'assets/' + b.file,
    content: renderBadgeSvg(b),
  })
}

for (const g of groups) {
  const code = g[0]
  const rows = select(t => t.group === g)
  generatedFiles.push({
    absPath: join(assetsDir, `mod-${code}.svg`),
    label: `assets/mod-${code}.svg`,
    content: renderModuleBarSvg(code, g, rows),
  })
}

generatedFiles.push({
  absPath: join(assetsDir, 'progress-light.svg'),
  label: 'assets/progress-light.svg',
  content: renderDashboardSvg('light'),
})
generatedFiles.push({
  absPath: join(assetsDir, 'progress-dark.svg'),
  label: 'assets/progress-dark.svg',
  content: renderDashboardSvg('dark'),
})

// ---- Build TASKBOARD.md ----

const badgeMd = (key, prefix = 'assets/') => `![${BADGES[key].label}](${prefix}${BADGES[key].file})`

const board = [
  '# 无尽裂隙 · 任务看板',
  '',
  '[入口](README.md) · [依赖表](DEPENDENCIES.md) · [模型](MODEL-ROUTING.md) · [资料](KNOWLEDGE.md)',
  '',
  '<picture>',
  '  <source media="(prefers-color-scheme: dark)" srcset="assets/progress-dark.svg">',
  '  <source media="(prefers-color-scheme: light)" srcset="assets/progress-light.svg">',
  '  <img alt="无尽裂隙项目总进度条" src="assets/progress-light.svg" width="100%">',
  '</picture>',
  '',
  `共 ${totalCount} 张：已完成 ${doneCount} 张（${pct(doneCount, totalCount)}），进行中 ${progressCount} 张（${pct(progressCount, totalCount)}），未完成 ${todoCount} 张（${pct(todoCount, totalCount)}）。当前可立即认领 ${ready.length} 张，等待前置 ${select(t => t.wait.length).length} 张。`,
  '',
  '## 状态总览',
  '',
  '|状态分类|颜色标识|数量|占比|包含工单状态|',
  '|---|---|---:|---:|---|',
  `|已完成|${badgeMd('cat-done')}|${doneCount}|${pct(doneCount, totalCount)}|\`done\`|`,
  `|进行中|${badgeMd('cat-progress')}|${progressCount}|${pct(progressCount, totalCount)}|\`in-progress\`（开发中） / \`playtest\`（待试玩） / \`review\`（待复核）|`,
  `|未完成|${badgeMd('cat-todo')}|${todoCount}|${pct(todoCount, totalCount)}|\`ready-for-agent\`（可认领 / 等待前置） / \`paused\`（暂停）|`,
  '',
  '## 模块进展',
  '',
  '|模块|进度条|已完成|进行中|未完成|总数|',
  '|---|---|---:|---:|---:|---:|',
]

for (const g of groups) {
  const code = g[0]
  const rows = select(t => t.group === g)
  const d = rows.filter(t => t.category === 'done').length
  const p = rows.filter(t => t.category === 'progress').length
  const u = rows.filter(t => t.category === 'todo').length
  board.push(`|${g}|![${g} 进度](assets/mod-${code}.svg)|${d}|${p}|${u}|${rows.length}|`)
}

board.push(
  '',
  '## 可立即认领',
  '',
  '|优先级|总数|当前可认领|',
  '|---|---:|---|',
)
for (const p of priorities) {
  board.push('|' + p + '|' + select(t => t.priority === p).length + '|' + list(ids(t => t.available && t.priority === p)) + '|')
}

board.push('', '## 按平台派单', '', '|平台|可立即认领|', '|---|---|')
for (const [key, name] of [['A', 'Antigravity'], ['C', 'Codex'], ['D', 'Workbuddy · DeepSeek']]) {
  board.push('|' + name + '|' + list(ids(t => t.available && t.model[0] === key)) + '|')
}
board.push('', '待玩家试玩　' + list(ids(t => t.status === 'playtest')))

for (const g of groups) {
  board.push('', '## ' + g, '', '|工单|优先级|模型|状态|验收|负责人|验证|未完成前置|', '|---|---|---|---|---:|---|---|---|')
  for (const t of select(x => x.group === g)) {
    const checkStr = `${t.checkedCount}/${t.totalChecks}`
    board.push('|' + [full(t), t.priority, t.model, badgeMd(t.badgeKey), checkStr, t.owner, t.verify, list(t.wait)].join('|') + '|')
  }
}

generatedFiles.push({
  absPath: join(root, 'TASKBOARD.md'),
  label: 'TASKBOARD.md',
  content: board.join('\n') + '\n',
})

// ---- Build DEPENDENCIES.md ----

const edges = [
  '# 无尽裂隙 · 依赖表',
  '',
  '[返回看板](TASKBOARD.md) · 仅列直接前置和直接后续，前置全部完成后才允许认领。',
  '',
  '|工单|Blocked by|未完成前置|直接后续|',
  '|---|---|---|---|',
]
for (const t of tasks) {
  edges.push('|' + [full(t), list(t.deps), list(t.wait), list(ids(x => x.deps.includes(t.id)))].join('|') + '|')
}

generatedFiles.push({
  absPath: join(root, 'DEPENDENCIES.md'),
  label: 'DEPENDENCIES.md',
  content: edges.join('\n') + '\n',
})

// ---- Sync README.md progress block (if markers exist) ----

const readmePath = join(repoRoot, 'README.md')
const readmeSrc = readText(readmePath)
const startMarker = '<!-- PROGRESS:START -->'
const endMarker = '<!-- PROGRESS:END -->'
if (readmeSrc.includes(startMarker) && readmeSrc.includes(endMarker)) {
  const prefix = '.scratch/endless-rift-roadmap/assets/'
  const block = [
    startMarker,
    '## 项目总进度（GitHub Actions 自动刷新 · 0 Token）',
    '',
    '<picture>',
    `  <source media="(prefers-color-scheme: dark)" srcset="${prefix}progress-dark.svg">`,
    `  <source media="(prefers-color-scheme: light)" srcset="${prefix}progress-light.svg">`,
    `  <img alt="无尽裂隙项目总进度条" src="${prefix}progress-light.svg" width="100%">`,
    '</picture>',
    '',
    `${badgeMd('cat-done', prefix)} **${doneCount} 张**（${pct(doneCount, totalCount)}） · ${badgeMd('cat-progress', prefix)} **${progressCount} 张**（${pct(progressCount, totalCount)}） · ${badgeMd('cat-todo', prefix)} **${todoCount} 张**（${pct(todoCount, totalCount)}） · [打开完整三色任务看板 →](.scratch/endless-rift-roadmap/TASKBOARD.md)`,
    endMarker,
  ].join('\n')
  const updatedReadme = readmeSrc.replace(
    new RegExp(`${startMarker}[\\s\\S]*?${endMarker}`),
    block,
  )
  generatedFiles.push({
    absPath: readmePath,
    label: 'README.md',
    content: updatedReadme,
  })
}

// ---- Write or Verify ----

if (!checkMode) mkdirSync(assetsDir, {recursive: true})

for (const item of generatedFiles) {
  if (checkMode) {
    assert.equal(readText(item.absPath), item.content, item.label + ' needs refresh')
  } else {
    writeFileSync(item.absPath, item.content, 'utf8')
  }
}

console.log({
  tickets: totalCount,
  done: doneCount,
  progress: progressCount,
  todo: todoCount,
  edges: tasks.reduce((sum, t) => sum + t.deps.length, 0),
  ready: ready.length,
  priorities: priorities.map(p => select(t => t.priority === p).length),
})
