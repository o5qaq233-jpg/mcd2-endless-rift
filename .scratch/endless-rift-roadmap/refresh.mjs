// Run from any directory with Node.js 18+. Markdown issues are the source of truth.
// Deterministic, 0-token generator for root TASKBOARD.md, .scratch TASKBOARD.md,
// DEPENDENCIES.md, README.md top dashboard, and 5 compact SVGs under docs/board/.
import {mkdirSync, readFileSync, readdirSync, rmSync, existsSync, writeFileSync} from 'node:fs'
import {fileURLToPath} from 'node:url'
import {dirname, join} from 'node:path'
import assert from 'node:assert/strict'

const root = dirname(fileURLToPath(import.meta.url))
const repoRoot = dirname(dirname(root))
const assetsDir = join(repoRoot, 'docs', 'board')
const legacyAssetsDir = join(root, 'assets')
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
const shortLink = (id, issuePrefix) => `[${id}](${issuePrefix}${ref(id).file})`
const fullLink = (t, issuePrefix) => `[${t.id} ${t.title}](${issuePrefix}${t.file})`
const idList = (ids, issuePrefix) => ids.map(id => shortLink(id, issuePrefix)).join('、') || '—'

// Only 3 compact status badges across the entire repository (prevents GitHub raw 503 bursts)
const BADGES = {
  done: {file: 'done.svg', label: '已完成', color: COLORS.done, kind: 'done', width: 68, height: 22},
  progress: {file: 'progress.svg', label: '进行中', color: COLORS.progress, kind: 'progress', width: 68, height: 22},
  todo: {file: 'todo.svg', label: '未完成', color: COLORS.todo, kind: 'todo', width: 68, height: 22},
}

for (const t of tasks) {
  t.wait = t.deps.filter(id => ref(id).status !== 'done')
  if (t.status === 'done') assert.equal(t.wait.length, 0, t.id + ' unmet blockers')
  t.available = !t.wait.length && t.status === 'ready-for-agent' && t.owner === '待认领'

  if (t.status === 'done') {
    t.category = 'done'
    t.stageText = '已完成'
  } else if (t.status === 'in-progress' || t.status === 'playtest' || t.status === 'review') {
    t.category = 'progress'
    t.stageText = state[t.status]
  } else {
    t.category = 'todo'
    if (t.status === 'paused') t.stageText = '暂停'
    else t.stageText = t.wait.length ? '等待前置' : '可认领'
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

// ---- SVG Generators (ONLY 5 files total: 3 badges + 2 theme dashboards) ----

function renderBadgeSvg({label, color, kind, width, height}) {
  const r = Math.round(height / 2)
  let icon = ''
  if (kind === 'done') {
    icon = '<path d="M9.5 11.2 L11.7 13.4 L15.5 8.8" fill="none" stroke="#ffffff" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round"/>'
  } else if (kind === 'progress') {
    icon = '<circle cx="12.5" cy="11" r="3.8" fill="none" stroke="#ffffff" stroke-width="1.6"/>'
      + '<path d="M12.5 7.2 A3.8 3.8 0 0 1 12.5 14.8 Z" fill="#ffffff"/>'
  } else {
    icon = '<circle cx="12.5" cy="11" r="3.5" fill="none" stroke="#ffffff" stroke-width="1.7"/>'
  }
  const textX = Math.round((width + 16) / 2)
  return [
    `<svg xmlns="http://www.w3.org/2000/svg" width="${width}" height="${height}" viewBox="0 0 ${width} ${height}" role="img" aria-label="${escXml(label)}">`,
    `  <rect width="${width}" height="${height}" rx="${r}" fill="${color}"/>`,
    `  ${icon}`,
    `  <text x="${textX}" y="14.7" text-anchor="middle" fill="#ffffff" font-family="${FONT_STACK}" font-size="11" font-weight="600">${escXml(label)}</text>`,
    '</svg>',
    '',
  ].join('\n')
}

function renderStackedBarRects(x, y, width, height, radius, done, progress, todo, clipId) {
  const total = done + progress + todo || 1
  const doneW = +(width * done / total).toFixed(2)
  const progW = +(width * progress / total).toFixed(2)
  const todoW = +(Math.max(0, width - doneW - progW)).toFixed(2)
  const rects = []
  if (doneW > 0) rects.push(`    <rect x="${x}" y="${y}" width="${doneW}" height="${height}" fill="${COLORS.done}"/>`)
  if (progW > 0) rects.push(`    <rect x="${+(x + doneW).toFixed(2)}" y="${y}" width="${progW}" height="${height}" fill="${COLORS.progress}"/>`)
  if (todoW > 0) rects.push(`    <rect x="${+(x + doneW + progW).toFixed(2)}" y="${y}" width="${todoW}" height="${height}" fill="${COLORS.todo}"/>`)
  return {
    clipDef: `    <clipPath id="${clipId}"><rect x="${x}" y="${y}" width="${width}" height="${height}" rx="${radius}"/></clipPath>`,
    group: [`  <g clip-path="url(#${clipId})">`, ...rects, '  </g>'].join('\n'),
  }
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
  } : {
    bg: '#ffffff',
    card: '#f6f8fa',
    border: '#d0d7de',
    divider: '#e6ebf1',
    title: '#1f2328',
    text: '#24292f',
    muted: '#57606a',
  }

  const W = 860
  const padX = 28
  const innerW = W - padX * 2 // 804

  const cols = 16
  const tileGap = 6
  const tileW = Math.floor((innerW - tileGap * (cols - 1)) / cols) // 44
  const tileH = 22
  const tileRows = Math.ceil(totalCount / cols)
  const gridOffsetX = padX + Math.floor((innerW - (cols * tileW + (cols - 1) * tileGap)) / 2)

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

  const clipDefs = []
  const body = []

  const overallBar = renderStackedBarRects(padX, barY, innerW, barH, 10, doneCount, progressCount, todoCount, 'overall-' + theme)
  clipDefs.push(overallBar.clipDef)

  body.push(
    `  <rect x="0.5" y="0.5" width="${W - 1}" height="${H - 1}" rx="14" fill="${t.bg}" stroke="${t.border}"/>`,
    `  <text x="${padX}" y="${headerY}" fill="${t.title}" font-family="${FONT_STACK}" font-size="18" font-weight="700">无尽裂隙 · 项目总进度</text>`,
    `  <text x="${padX}" y="${headerY + 20}" fill="${t.muted}" font-family="${FONT_STACK}" font-size="12">共 ${totalCount} 张工单 · 推进覆盖率（已完成 + 进行中）${activePct}</text>`,
    `  <text x="${W - padX}" y="${headerY + 6}" text-anchor="end" fill="${COLORS.done}" font-family="${FONT_STACK}" font-size="22" font-weight="800">${donePct}</text>`,
    `  <text x="${W - padX}" y="${headerY + 22}" text-anchor="end" fill="${t.muted}" font-family="${FONT_STACK}" font-size="11.5">已完成 ${doneCount} / ${totalCount}</text>`,
    overallBar.group,
  )

  const chips = [
    {label: '已完成', sub: `${doneCount} 张 (${donePct})`, color: COLORS.done, x: padX},
    {label: '进行中', sub: `${progressCount} 张 (${progPct})`, color: COLORS.progress, x: padX + 274},
    {label: '未完成', sub: `${todoCount} 张 (${todoPct})`, color: COLORS.todo, x: padX + 548},
  ]
  for (const c of chips) {
    body.push(
      `  <rect x="${c.x}" y="${legendY - 17}" width="256" height="30" rx="8" fill="${t.card}" stroke="${t.border}"/>`,
      `  <circle cx="${c.x + 16}" cy="${legendY - 2}" r="5.5" fill="${c.color}"/>`,
      `  <text x="${c.x + 29}" y="${legendY + 2}" fill="${t.title}" font-family="${FONT_STACK}" font-size="12.5" font-weight="700">${escXml(c.label)}</text>`,
      `  <text x="${c.x + 244}" y="${legendY + 2}" text-anchor="end" fill="${t.muted}" font-family="${FONT_STACK}" font-size="12" font-weight="600">${escXml(c.sub)}</text>`,
    )
  }

  body.push(
    `  <line x1="${padX}" y1="${gridTitleY - 18}" x2="${W - padX}" y2="${gridTitleY - 18}" stroke="${t.divider}"/>`,
    `  <text x="${padX}" y="${gridTitleY}" fill="${t.title}" font-family="${FONT_STACK}" font-size="13" font-weight="700">全量工单状态矩阵（001–${String(totalCount).padStart(3, '0')}）</text>`,
    `  <text x="${W - padX}" y="${gridTitleY}" text-anchor="end" fill="${t.muted}" font-family="${FONT_STACK}" font-size="11">绿 = 已完成 · 橙 = 进行中 · 红 = 未完成</text>`,
  )

  tasks.forEach((task, idx) => {
    const r = Math.floor(idx / cols)
    const c = idx % cols
    const x = gridOffsetX + c * (tileW + tileGap)
    const y = gridStartY + r * (tileH + tileGap)
    body.push(
      `  <rect x="${x}" y="${y}" width="${tileW}" height="${tileH}" rx="5" fill="${COLORS[task.category]}"/>`,
      `  <text x="${x + tileW / 2}" y="${y + 15}" text-anchor="middle" fill="#ffffff" font-family="ui-monospace, SFMono-Regular, Menlo, Consolas, monospace" font-size="11" font-weight="700">${task.id}</text>`,
    )
  })

  body.push(
    `  <line x1="${padX}" y1="${modTitleY - 16}" x2="${W - padX}" y2="${modTitleY - 16}" stroke="${t.divider}"/>`,
    `  <text x="${padX}" y="${modTitleY}" fill="${t.title}" font-family="${FONT_STACK}" font-size="13" font-weight="700">模块进展（A–J）</text>`,
    `  <text x="${W - padX}" y="${modTitleY}" text-anchor="end" fill="${t.muted}" font-family="${FONT_STACK}" font-size="11">数值格式：已完成 / 进行中 / 未完成</text>`,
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
    const modBar = renderStackedBarRects(barX, y + 4, mBarW, 10, 5, d, p, u, `m-${theme}-${code}`)
    clipDefs.push(modBar.clipDef)
    body.push(
      `  <text x="${x}" y="${y + 13}" fill="${t.text}" font-family="${FONT_STACK}" font-size="12" font-weight="600">${escXml(g)}</text>`,
      modBar.group,
      `  <text x="${x + colW}" y="${y + 13}" text-anchor="end" fill="${t.muted}" font-family="ui-monospace, SFMono-Regular, Menlo, Consolas, monospace" font-size="11.5">${d}/${p}/${u}</text>`,
    )
  })

  body.push(
    `  <text x="${padX}" y="${footerY}" fill="${t.muted}" font-family="${FONT_STACK}" font-size="11">自动根据 .scratch/endless-rift-roadmap/issues/*.md 实时计算 · GitHub Actions 0 Token 驱动</text>`,
  )

  return [
    `<svg xmlns="http://www.w3.org/2000/svg" width="${W}" height="${H}" viewBox="0 0 ${W} ${H}" role="img" aria-label="无尽裂隙项目总进度看板">`,
    '  <defs>',
    ...clipDefs,
    '  </defs>',
    ...body,
    '</svg>',
    '',
  ].join('\n')
}

// ---- Reusable Markdown Helpers ----

function badgeHtml(category, assetPrefix) {
  const b = BADGES[category]
  return `<img src="${assetPrefix}${b.file}" alt="${b.label}" width="${b.width}" height="${b.height}">`
}

function dashboardPicture(assetPrefix) {
  return [
    '<picture>',
    `  <source media="(prefers-color-scheme: dark)" srcset="${assetPrefix}progress-dark.svg">`,
    `  <source media="(prefers-color-scheme: light)" srcset="${assetPrefix}progress-light.svg">`,
    `  <img alt="无尽裂隙项目总进度条" src="${assetPrefix}progress-light.svg" width="100%">`,
    '</picture>',
  ].join('\n')
}

// Clean 10-cell text progress bar (0 HTTP requests, zero chance of broken image)
function textBar(done, progress, todo) {
  const total = done + progress + todo || 1
  const slots = 10
  const d = Math.round(done / total * slots)
  const p = Math.min(slots - d, Math.round(progress / total * slots))
  const u = Math.max(0, slots - d - p)
  return '🟩'.repeat(d) + '🟧'.repeat(p) + '🟥'.repeat(u)
}

function formatStageCell(t, issuePrefix, depsLink) {
  if (t.category === 'done') return '已完成'
  if (t.category === 'progress') {
    if (!t.wait.length) return t.stageText
    if (t.wait.length <= 2) return `${t.stageText}（等 ${idList(t.wait, issuePrefix)}）`
    return `${t.stageText}（[等 ${t.wait.length} 项](${depsLink})）`
  }
  if (t.status === 'paused') return '暂停'
  if (!t.wait.length) return '可立即认领'
  if (t.wait.length <= 2) return `等前置 ${idList(t.wait, issuePrefix)}`
  return `[等 ${t.wait.length} 项前置](${depsLink})`
}

function renderModuleSummaryTable(includeAnchorLinks = false) {
  const rows = [
    '| 模块 | 视觉进度 | 已完成 | 进行中 | 未完成 | 完成率 |',
    '|---|---|---:|---:|---:|---:|',
  ]
  for (const g of groups) {
    const items = select(t => t.group === g)
    const d = items.filter(t => t.category === 'done').length
    const p = items.filter(t => t.category === 'progress').length
    const u = items.filter(t => t.category === 'todo').length
    const anchor = g.toLowerCase().replaceAll(' ', '-').replaceAll('·', '').replace(/--+/g, '-')
    const modCell = includeAnchorLinks ? `[${g}](#${anchor})` : g
    rows.push(`| ${modCell} | ${textBar(d, p, u)} | ${d} | ${p} | ${u} | ${pct(d, items.length)} |`)
  }
  return rows
}

function renderModuleTaskTable(groupName, assetPrefix, issuePrefix, depsLink) {
  const rows = [
    '| 工单 | 优先级 | 状态 | 当前阶段 | 验收 | 负责人 |',
    '|---|:---:|:---:|---|---:|---|',
  ]
  for (const t of select(x => x.group === groupName)) {
    const badge = badgeHtml(t.category, assetPrefix)
    const stage = formatStageCell(t, issuePrefix, depsLink)
    const checks = `${t.checkedCount}/${t.totalChecks}`
    rows.push(`| ${fullLink(t, issuePrefix)} | ${t.priority} | ${badge} | ${stage} | ${checks} | ${t.owner} |`)
  }
  return rows
}

function renderFullBoard({assetPrefix, issuePrefix, homeLink, roadmapPrefix}) {
  const depsLink = `${roadmapPrefix}DEPENDENCIES.md`
  const lines = [
    '# 无尽裂隙 · 任务看板',
    '',
    `[仓库首页](${homeLink}) · [协作说明](${roadmapPrefix}README.md) · [依赖表](${depsLink}) · [模型分配](${roadmapPrefix}MODEL-ROUTING.md) · [资料索引](${roadmapPrefix}KNOWLEDGE.md)`,
    '',
    dashboardPicture(assetPrefix),
    '',
    `${badgeHtml('done', assetPrefix)} **${doneCount} 张**（${pct(doneCount, totalCount)}） &nbsp;·&nbsp; ${badgeHtml('progress', assetPrefix)} **${progressCount} 张**（${pct(progressCount, totalCount)}） &nbsp;·&nbsp; ${badgeHtml('todo', assetPrefix)} **${todoCount} 张**（${pct(todoCount, totalCount)}） &nbsp;·&nbsp; 当前可认领 **${ready.length}** 张`,
    '',
    '## 模块进展总览',
    '',
    ...renderModuleSummaryTable(false),
    '',
    '## 派单速览',
    '',
    '| 优先级 | 总数 | 当前可认领 |',
    '|:---:|---:|---|',
  ]
  for (const p of priorities) {
    lines.push(`| ${p} | ${select(t => t.priority === p).length} | ${idList(ids(t => t.available && t.priority === p), issuePrefix)} |`)
  }
  lines.push(
    '',
    '| 平台 | 当前可认领 |',
    '|---|---|',
  )
  for (const [key, name] of [['A', 'Antigravity'], ['C', 'Codex'], ['D', 'Workbuddy · DeepSeek']]) {
    lines.push(`| ${name} | ${idList(ids(t => t.available && t.model[0] === key), issuePrefix)} |`)
  }
  lines.push('', `> **待玩家试玩（${select(t => t.status === 'playtest').length} 张）**：${idList(ids(t => t.status === 'playtest'), issuePrefix)}`)

  for (const g of groups) {
    lines.push('', `## ${g}`, '', ...renderModuleTaskTable(g, assetPrefix, issuePrefix, depsLink))
  }
  return lines.join('\n') + '\n'
}

// ---- Collect All Generated Outputs ----

const generatedFiles = []

for (const b of Object.values(BADGES)) {
  generatedFiles.push({
    absPath: join(assetsDir, b.file),
    label: 'docs/board/' + b.file,
    content: renderBadgeSvg(b),
  })
}
generatedFiles.push({
  absPath: join(assetsDir, 'progress-light.svg'),
  label: 'docs/board/progress-light.svg',
  content: renderDashboardSvg('light'),
})
generatedFiles.push({
  absPath: join(assetsDir, 'progress-dark.svg'),
  label: 'docs/board/progress-dark.svg',
  content: renderDashboardSvg('dark'),
})

// 1. Root prominent TASKBOARD.md (visible directly in GitHub repo root)
generatedFiles.push({
  absPath: join(repoRoot, 'TASKBOARD.md'),
  label: 'TASKBOARD.md',
  content: renderFullBoard({
    assetPrefix: 'docs/board/',
    issuePrefix: '.scratch/endless-rift-roadmap/issues/',
    homeLink: 'README.md',
    roadmapPrefix: '.scratch/endless-rift-roadmap/',
  }),
})

// 2. Legacy path .scratch/endless-rift-roadmap/TASKBOARD.md (keeps all issue internal links working)
generatedFiles.push({
  absPath: join(root, 'TASKBOARD.md'),
  label: '.scratch/endless-rift-roadmap/TASKBOARD.md',
  content: renderFullBoard({
    assetPrefix: '../../docs/board/',
    issuePrefix: 'issues/',
    homeLink: '../../README.md',
    roadmapPrefix: '',
  }),
})

// 3. DEPENDENCIES.md
const edges = [
  '# 无尽裂隙 · 依赖表',
  '',
  '[返回看板](../../TASKBOARD.md) · 仅列直接前置和直接后续，前置全部完成后才允许认领。',
  '',
  '|工单|Blocked by|未完成前置|直接后续|',
  '|---|---|---|---|',
]
for (const t of tasks) {
  edges.push('|' + [
    fullLink(t, 'issues/'),
    idList(t.deps, 'issues/'),
    idList(t.wait, 'issues/'),
    idList(ids(x => x.deps.includes(t.id)), 'issues/'),
  ].join('|') + '|')
}
generatedFiles.push({
  absPath: join(root, 'DEPENDENCIES.md'),
  label: '.scratch/endless-rift-roadmap/DEPENDENCIES.md',
  content: edges.join('\n') + '\n',
})

// 4. Root README.md top prominent progress section + collapsible full 64-task table
const readmePath = join(repoRoot, 'README.md')
const readmeSrc = readText(readmePath)
const startMarker = '<!-- PROGRESS:START -->'
const endMarker = '<!-- PROGRESS:END -->'
if (readmeSrc.includes(startMarker) && readmeSrc.includes(endMarker)) {
  const assetPrefix = 'docs/board/'
  const issuePrefix = '.scratch/endless-rift-roadmap/issues/'
  const depsLink = '.scratch/endless-rift-roadmap/DEPENDENCIES.md'
  const allRows = [
    '| 编号与任务 | 模块 | 状态 | 当前阶段 | 验收 | 负责人 |',
    '|---|---|:---:|---|---:|---|',
  ]
  for (const t of tasks) {
    allRows.push(`| ${fullLink(t, issuePrefix)} | ${t.group[0]} | ${badgeHtml(t.category, assetPrefix)} | ${formatStageCell(t, issuePrefix, depsLink)} | ${t.checkedCount}/${t.totalChecks} | ${t.owner} |`)
  }

  const block = [
    startMarker,
    '## 项目总进度与三色任务看板（GitHub Actions 自动刷新 · 0 Token）',
    '',
    dashboardPicture(assetPrefix),
    '',
    `${badgeHtml('done', assetPrefix)} **${doneCount} 张**（${pct(doneCount, totalCount)}） &nbsp;·&nbsp; ${badgeHtml('progress', assetPrefix)} **${progressCount} 张**（${pct(progressCount, totalCount)}） &nbsp;·&nbsp; ${badgeHtml('todo', assetPrefix)} **${todoCount} 张**（${pct(todoCount, totalCount)}） &nbsp;·&nbsp; **[📋 打开独立全屏任务看板 →](TASKBOARD.md)**`,
    '',
    ...renderModuleSummaryTable(false),
    '',
    `<details>`,
    `<summary><strong>点击在首页直接展开全部 ${totalCount} 项三色任务表（001–${String(totalCount).padStart(3, '0')}）</strong></summary>`,
    '',
    ...allRows,
    '',
    '</details>',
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

if (!checkMode) {
  mkdirSync(assetsDir, {recursive: true})
  if (existsSync(legacyAssetsDir)) {
    rmSync(legacyAssetsDir, {recursive: true, force: true})
  }
}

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
  svgFiles: 5,
  edges: tasks.reduce((sum, t) => sum + t.deps.length, 0),
  ready: ready.length,
})
