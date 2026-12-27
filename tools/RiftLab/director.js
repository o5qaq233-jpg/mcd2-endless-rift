// 022 Test Director & 024 Scenario Library loader (browser + Node UMD).
(function (root, factory) {
  const api = factory()
  if (typeof module === 'object' && module.exports) module.exports = api
  else root.RiftDirector = api
})(typeof globalThis !== 'undefined' ? globalThis : this, function () {
  function getValidators() {
    if (typeof require === 'function') {
      const runner = require('./runner.js')
      const combat = require('./combat-rules.js')
      return { validateScenario: runner.validateScenario, combat }
    }
    return {
      validateScenario: globalThis.validateScenario,
      combat: globalThis.RiftCombatRules
    }
  }

  function loadScenarios(rawLibrary) {
    const { validateScenario, combat } = getValidators()
    const valid = []
    const skipped = []
    if (!rawLibrary || !Array.isArray(rawLibrary.scenarios)) {
      return { valid, skipped: [{ id: '(root)', reason: '场景库缺少 scenarios 数组' }] }
    }
    const seen = new Set()
    for (let i = 0; i < rawLibrary.scenarios.length; i++) {
      const entry = rawLibrary.scenarios[i]
      if (!entry || typeof entry !== 'object') {
        skipped.push({ id: '#' + (i + 1), reason: '条目不是对象' })
        continue
      }
      const id = typeof entry.id === 'string' && entry.id.trim() ? entry.id.trim() : '#' + (i + 1)
      if (seen.has(id)) {
        skipped.push({ id, reason: '场景 ID 重复' })
        continue
      }
      if (!entry.title || !entry.precondition || !entry.actions || !entry.expected) {
        skipped.push({ id, reason: '缺少标题、前置状态、操作或预期说明' })
        continue
      }
      const chk = validateScenario(entry.scenario)
      if (!chk.ok) {
        skipped.push({ id, reason: chk.error })
        continue
      }
      if (combat && !combat.getWeapon(entry.scenario.hero.weapon)) {
        skipped.push({ id, reason: '未知武器标识：' + entry.scenario.hero.weapon })
        continue
      }
      seen.add(id)
      valid.push(entry)
    }
    return { valid, skipped }
  }

  // 022 AI Test Directive parser & applier:
  // { roomId?, weapon?, bossName?, bossHp?, damage?, heroPos?, targetPos?, seed?, mode? }
  const ALLOWED_ROOMS = {
    'R1-EmberGate': { size: [3600, 2800], wall: [120, 520] },
    'R4-MidBoss': { size: [4600, 3600], wall: [120, 520] },
    'R8-FinalRift': { size: [5200, 4000], wall: [120, 520] }
  }

  function buildScenarioFromDirective(baseScenario, directive) {
    const { validateScenario, combat } = getValidators()
    if (!directive || typeof directive !== 'object') {
      return { ok: false, error: 'AI 试玩指令必须是 JSON 对象' }
    }
    const next = JSON.parse(JSON.stringify(baseScenario))

    if (directive.roomId !== undefined) {
      if (typeof directive.roomId !== 'string' || !Object.prototype.hasOwnProperty.call(ALLOWED_ROOMS, directive.roomId)) {
        return { ok: false, error: '非法房间标识：' + String(directive.roomId) + '（允许：' + Object.keys(ALLOWED_ROOMS).join(' / ') + '）' }
      }
      next.map.id = directive.roomId
      next.map.size = ALLOWED_ROOMS[directive.roomId].size.slice()
      next.map.wall = ALLOWED_ROOMS[directive.roomId].wall.slice()
    }

    if (directive.weapon !== undefined) {
      if (typeof directive.weapon !== 'string' || (combat && !combat.getWeapon(directive.weapon))) {
        const list = combat ? Object.keys(combat.WEAPONS).join(' / ') : ''
        return { ok: false, error: '非法武器标识：' + String(directive.weapon) + (list ? '（允许：' + list + '）' : '') }
      }
      next.hero.weapon = directive.weapon
    }

    if (directive.bossName !== undefined) {
      if (typeof directive.bossName !== 'string' || !directive.bossName.trim()) {
        return { ok: false, error: 'bossName 必须为非空字符串' }
      }
      next.target.name = directive.bossName.trim().slice(0, 40)
    }

    if (directive.bossHp !== undefined) {
      const hp = Number(directive.bossHp)
      if (!Number.isFinite(hp) || hp <= 0 || hp > 100000) {
        return { ok: false, error: 'bossHp 超界（必须为 1–100000 的正数，收到：' + String(directive.bossHp) + '）' }
      }
      next.target.hp = Math.round(hp)
    }

    if (directive.damage !== undefined) {
      const dmg = Number(directive.damage)
      if (!Number.isFinite(dmg) || dmg <= 0 || dmg > 10000) {
        return { ok: false, error: 'damage 超界（必须为 1–10000 的正数，收到：' + String(directive.damage) + '）' }
      }
      next.hero.damage = Math.round(dmg)
    }

    if (directive.seed !== undefined) {
      const seed = Number(directive.seed)
      if (!Number.isInteger(seed) || seed < 0 || seed > 2147483647) {
        return { ok: false, error: 'seed 必须为 0–2147483647 的整数' }
      }
      next.seed = seed
    }

    if (directive.heroPos !== undefined) {
      if (!Array.isArray(directive.heroPos) || directive.heroPos.length !== 2 || !directive.heroPos.every(Number.isFinite)) {
        return { ok: false, error: 'heroPos 格式错误，需要 [x, y]' }
      }
      next.hero.pos = directive.heroPos.map(Math.round)
    }

    if (directive.targetPos !== undefined) {
      if (!Array.isArray(directive.targetPos) || directive.targetPos.length !== 2 || !directive.targetPos.every(Number.isFinite)) {
        return { ok: false, error: 'targetPos 格式错误，需要 [x, y]' }
      }
      next.target.pos = directive.targetPos.map(Math.round)
    }

    const chk = validateScenario(next)
    if (!chk.ok) return { ok: false, error: '指令应用后地图/坐标非法：' + chk.error }

    const mode = directive.mode === 'editor' ? 'editor' : 'play'
    return {
      ok: true,
      scenario: next,
      mode,
      summary: `${next.map.id} · ${next.target.name || '模拟首领'}(HP ${next.target.hp}) · 武器 ${next.hero.weapon} · 种子 ${next.seed}`
    }
  }

  return {
    ALLOWED_ROOMS,
    loadScenarios,
    buildScenarioFromDirective
  }
})
