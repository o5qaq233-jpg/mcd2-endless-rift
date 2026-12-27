// Centimetres. Box format [centre X, centre Y, width, depth, height above floor].
// Backwards-compatible createRoom(source) + extended RiftLab engine for 017/018/019/020/022.
function validateScenario(source) {
  if (!source || typeof source !== 'object') return { ok: false, error: '场景数据为空或不是 JSON 对象' }
  const m = source.map
  if (source.version !== 1) return { ok: false, error: '不支持的场景版本（仅支持 version=1，当前为 ' + String(source.version) + '）' }
  if (!m || typeof m !== 'object' || m.version !== 1) return { ok: false, error: '不支持的地图版本（仅支持 map.version=1）' }
  const vector = (v, n) => Array.isArray(v) && v.length === n && v.every(Number.isFinite)
  if (!Number.isInteger(source.seed)) return { ok: false, error: '随机种子 seed 必须为整数' }
  if (!vector(m.size, 2) || !m.size.every(n => n > 0)) return { ok: false, error: '地图尺寸 map.size 必须为两个正数 [宽, 深]' }
  if (!vector(m.wall, 2) || !m.wall.every(n => n > 0)) return { ok: false, error: '围墙参数 map.wall 必须为两个正数 [厚度, 高度]' }
  if (!Array.isArray(m.cover)) return { ok: false, error: '掩体列表 map.cover 必须为数组' }
  for (let i = 0; i < m.cover.length; i++) {
    const c = m.cover[i]
    if (!vector(c, 5) || !c.slice(2).every(n => n > 0)) {
      return { ok: false, error: '第 ' + (i + 1) + ' 块掩体格式非法，需要 [x, y, 宽>0, 深>0, 高>0]' }
    }
  }
  if (!source.hero || typeof source.hero !== 'object') return { ok: false, error: '缺少 hero 字段' }
  if (!source.target || typeof source.target !== 'object') return { ok: false, error: '缺少 target 字段' }
  if (![source.hero.speed, source.hero.hp, source.target.hp].every(n => Number.isFinite(n) && n > 0)) {
    return { ok: false, error: '角色速度、生命与目标生命必须为大于 0 的有限数值' }
  }
  if (!source.hero.weapon || typeof source.hero.weapon !== 'string') return { ok: false, error: '缺少有效的 hero.weapon 标识' }
  if (!source.reward || !['normal', 'risk', 'boss'].every(k => Number.isSafeInteger(source.reward[k]) && source.reward[k] >= 0)) {
    return { ok: false, error: '奖励字段 reward.normal/risk/boss 必须为非负整数' }
  }
  const [w, d] = m.size
  const free = ([x, y], r = 50) =>
    Math.abs(x) + r < w / 2 &&
    Math.abs(y) + r < d / 2 &&
    !m.cover.some(([a, b, c, e]) => Math.abs(x - a) < c / 2 + r && Math.abs(y - b) < e / 2 + r)

  const points = [
    ['玩家出生点 hero.pos', source.hero.pos],
    ['目标点 target.pos', source.target.pos],
    ['出口 map.exit', m.exit]
  ]
  for (const [label, p] of points) {
    if (!vector(p, 2)) return { ok: false, error: label + ' 坐标格式错误，需要 [x, y]' }
    if (!free(p)) return { ok: false, error: label + ' 受阻或越出房间边界 [' + p.join(', ') + ']' }
  }
  return { ok: true, error: null }
}

function createRoom(source) {
  const check = validateScenario(source)
  if (!check.ok) throw Error(check.error)
  const s = JSON.parse(JSON.stringify(source))
  const m = s.map
  const [w, d] = m.size
  const [t, h] = m.wall
  const walls = []
  for (const sign of [-1, 1]) {
    walls.push([sign * (w + t) / 2, 0, t, d, h], [0, sign * (d + t) / 2, w + 2 * t, t, h])
  }
  let extraObstacles = []

  function allObstacles() {
    return extraObstacles.length ? m.cover.concat(extraObstacles) : m.cover
  }

  function free([x, y], r = 50) {
    return (
      Math.abs(x) + r < w / 2 &&
      Math.abs(y) + r < d / 2 &&
      !allObstacles().some(([a, b, c, e]) => Math.abs(x - a) < c / 2 + r && Math.abs(y - b) < e / 2 + r)
    )
  }

  function findNearestFree(pos, r = 50) {
    if (free(pos, r)) return [pos[0], pos[1]]
    const step = 40
    for (let radius = step; radius <= 900; radius += step) {
      for (let i = 0; i < 16; i++) {
        const ang = (i / 16) * Math.PI * 2
        const cand = [Math.round(pos[0] + Math.cos(ang) * radius), Math.round(pos[1] + Math.sin(ang) * radius)]
        if (free(cand, r)) return cand
      }
    }
    return null
  }

  function setExtraObstacles(boxes) {
    extraObstacles = Array.isArray(boxes) ? boxes.filter(b => Array.isArray(b) && b.length >= 4) : []
  }

  function move(x, y, dt) {
    const len = Math.hypot(x, y)
    if (!len) return
    const distance = s.hero.speed * Math.min(0.1, Math.max(0, dt))
    const n = Math.max(1, Math.ceil(distance / 20))
    for (let i = 0; i < n; i++) {
      const p = s.hero.pos
      const a = p[0] + (x / len) * (distance / n)
      const b = p[1] + (y / len) * (distance / n)
      if (free([a, p[1]])) p[0] = a
      if (free([p[0], b])) p[1] = b
    }
  }

  const reward = (boss, risk) => (boss ? s.reward.boss : risk ? s.reward.risk : s.reward.normal)
  return { s, walls, free, move, reward, findNearestFree, setExtraObstacles, allObstacles }
}

function createLabSession(source, combatRules) {
  const rules = combatRules || (typeof require === 'function' ? require('./combat-rules.js') : globalThis.RiftCombatRules)
  let baseScenario = JSON.parse(JSON.stringify(source))
  let room = createRoom(baseScenario)
  let appliedVersion = 1
  let facingRad = Math.atan2(
    room.s.target.pos[1] - room.s.hero.pos[1],
    room.s.target.pos[0] - room.s.hero.pos[0]
  )
  let bossMaxHp = room.s.target.hp
  let bossDead = false
  let settlementCount = 0
  let damageOverride = null
  let lastSwingTimeMs = -10000
  let lastSwing = null
  let eventLog = []
  let activeRules = rules

  function pushLog(kind, text) {
    eventLog.unshift({ kind, text, version: appliedVersion })
    if (eventLog.length > 24) eventLog.length = 24
  }

  function currentWeapon() {
    return activeRules.getWeapon(room.s.hero.weapon) || activeRules.WEAPONS['training-axe']
  }

  function effectiveDamage() {
    const w = currentWeapon()
    return Number.isFinite(damageOverride) && damageOverride > 0 ? damageOverride : w.damage
  }

  function resetToStart(nextBase) {
    if (nextBase) {
      const chk = validateScenario(nextBase)
      if (!chk.ok) return { ok: false, error: chk.error }
      baseScenario = JSON.parse(JSON.stringify(nextBase))
    }
    const nextRoom = createRoom(baseScenario)
    nextRoom.setExtraObstacles(room.allObstacles().slice(room.s.map.cover.length))
    room = nextRoom
    bossMaxHp = room.s.target.hp
    bossDead = false
    settlementCount = 0
    damageOverride = Number.isFinite(room.s.hero.damage) && room.s.hero.damage > 0 ? room.s.hero.damage : null
    lastSwingTimeMs = -10000
    lastSwing = null
    facingRad = Math.atan2(
      room.s.target.pos[1] - room.s.hero.pos[1],
      room.s.target.pos[0] - room.s.hero.pos[0]
    )
    appliedVersion++
    pushLog('reset', '已恢复起点：种子 ' + room.s.seed + ' · 武器 ' + currentWeapon().name + ' · 目标生命 ' + room.s.target.hp)
    return { ok: true, appliedVersion }
  }

  function hotReloadRules(newRules) {
    if (!newRules || typeof newRules.evaluateSwing !== 'function' || !newRules.WEAPONS) {
      return { ok: false, error: '新规则模块缺少 evaluateSwing 或 WEAPONS，已保留上个可用版本' }
    }
    activeRules = newRules
    const r = resetToStart()
    pushLog('reload', '规则热重载完成（' + (activeRules.RULES_VERSION || 'custom') + '），已自动回到测试起点')
    return { ok: true, appliedVersion: r.appliedVersion, rulesVersion: activeRules.RULES_VERSION }
  }

  function move(ix, iy, dt) {
    if (ix || iy) {
      facingRad = Math.atan2(iy, ix)
      room.move(ix, iy, dt)
    }
  }

  function setFacingToward(worldX, worldY) {
    const dx = worldX - room.s.hero.pos[0]
    const dy = worldY - room.s.hero.pos[1]
    if (Math.hypot(dx, dy) > 4) facingRad = Math.atan2(dy, dx)
  }

  function swing(nowMs = Date.now()) {
    const w = currentWeapon()
    if (nowMs - lastSwingTimeMs < w.cooldownMs) {
      return { ok: false, reason: 'cooldown', cooldownLeftMs: Math.ceil(w.cooldownMs - (nowMs - lastSwingTimeMs)) }
    }
    lastSwingTimeMs = nowMs
    const res = activeRules.evaluateSwing({
      heroPos: room.s.hero.pos,
      facingRad,
      weapon: w,
      damageOverride,
      targetPos: room.s.target.pos,
      targetRadius: 65,
      targetHp: room.s.target.hp,
      targetDead: bossDead
    })
    lastSwing = { ...res, atMs: nowMs, facingRad, range: w.range, arcHalfDeg: w.arcHalfDeg }
    if (!res.hit) {
      pushLog('miss', '挥砍落空（' + (res.reason === 'miss-range' ? '距离过远 ' + res.dist + 'cm' : '未朝向目标') + '），目标未扣血')
      return { ...res, settlementCount, bossDead }
    }
    if (res.reason === 'already-dead') {
      pushLog('guard', '目标已阵亡，阻止重复结算（累计结算 ' + settlementCount + ' 次）')
      return { ...res, settlementCount, bossDead }
    }
    room.s.target.hp = res.nextHp
    if (res.killed && !bossDead) {
      bossDead = true
      settlementCount += 1
      pushLog('kill', '命中致命一击（-' + res.damage + '），触发唯一一次死亡结算（#' + settlementCount + '）')
    } else {
      pushLog('hit', '命中目标 -' + res.damage + '，剩余生命 ' + room.s.target.hp + '/' + bossMaxHp)
    }
    return { ...res, settlementCount, bossDead }
  }

  // 019 live data updates (preserve unrelated state, safe hero ejection, reject invalid input)
  function updateCover(index, patch) {
    const covers = room.s.map.cover
    if (!Number.isInteger(index) || index < 0 || index >= covers.length) {
      return { ok: false, error: '无效掩体编号：' + index }
    }
    const prev = covers[index].slice()
    const next = prev.slice()
    for (let i = 0; i < 5; i++) {
      if (patch[i] !== undefined) {
        const v = Number(patch[i])
        if (!Number.isFinite(v)) return { ok: false, error: '掩体数值非法，已保留原值' }
        if (i >= 2 && v <= 0) return { ok: false, error: '掩体宽高深必须大于 0，已保留原值' }
        next[i] = v
      }
    }
    const [w, d] = room.s.map.size
    if (Math.abs(next[0]) + next[2] / 2 > w / 2 || Math.abs(next[1]) + next[3] / 2 > d / 2) {
      return { ok: false, error: '掩体超出房间边界，已保留原值' }
    }
    covers[index] = next
    let ejected = false
    if (!room.free(room.s.hero.pos)) {
      const safe = room.findNearestFree(room.s.hero.pos)
      if (!safe) {
        covers[index] = prev
        return { ok: false, error: '掩体覆盖角色且周围无安全落点，已回滚' }
      }
      room.s.hero.pos = safe
      ejected = true
    }
    appliedVersion++
    pushLog('live', '掩体 #' + (index + 1) + ' 已热更新' + (ejected ? '（已自动将角色安全挤出）' : '') + ' · v' + appliedVersion)
    return { ok: true, appliedVersion, ejected, heroPos: room.s.hero.pos.slice() }
  }

  function updateTargetHp(nextHp) {
    const v = Number(nextHp)
    if (!Number.isFinite(v) || v <= 0 || v > 100000) {
      return { ok: false, error: '目标生命必须是 1–100000 之间的正数，已保留原值' }
    }
    room.s.target.hp = Math.round(v)
    bossMaxHp = Math.max(bossMaxHp, room.s.target.hp)
    if (bossDead) {
      bossDead = false
      settlementCount = 0
    }
    appliedVersion++
    pushLog('live', '目标生命热更新为 ' + room.s.target.hp + ' · v' + appliedVersion)
    return { ok: true, appliedVersion, hp: room.s.target.hp }
  }

  function updateWeapon(weaponId) {
    const w = activeRules.getWeapon(weaponId)
    if (!w) return { ok: false, error: '未知武器标识：' + String(weaponId) + '，已保留原武器' }
    room.s.hero.weapon = w.id
    damageOverride = null
    appliedVersion++
    pushLog('live', '武器热切换为 ' + w.name + '（伤害 ' + w.damage + '）· v' + appliedVersion)
    return { ok: true, appliedVersion, weapon: w }
  }

  function updateDamage(nextDamage) {
    const v = Number(nextDamage)
    if (!Number.isFinite(v) || v <= 0 || v > 10000) {
      return { ok: false, error: '武器伤害必须是 1–10000 之间的正数，已保留原值' }
    }
    damageOverride = Math.round(v)
    appliedVersion++
    pushLog('live', '武器伤害热更新为 ' + damageOverride + '（下一次攻击立即生效）· v' + appliedVersion)
    return { ok: true, appliedVersion, damage: damageOverride }
  }

  function syncEditorObstacles(boxes) {
    room.setExtraObstacles(boxes)
    let ejected = false
    if (!room.free(room.s.hero.pos)) {
      const safe = room.findNearestFree(room.s.hero.pos)
      if (safe) {
        room.s.hero.pos = safe
        ejected = true
      }
    }
    appliedVersion++
    return { ok: true, appliedVersion, ejected, count: boxes.length }
  }

  function getSnapshot() {
    return {
      appliedVersion,
      rulesVersion: activeRules.RULES_VERSION,
      seed: room.s.seed,
      roomId: room.s.map.id,
      hero: {
        pos: room.s.hero.pos.slice(),
        hp: room.s.hero.hp,
        speed: room.s.hero.speed,
        weapon: room.s.hero.weapon,
        weaponName: currentWeapon().name,
        damage: effectiveDamage(),
        facingRad
      },
      target: {
        name: room.s.target.name || '裂隙首领（模拟白模）',
        pos: room.s.target.pos.slice(),
        hp: room.s.target.hp,
        maxHp: bossMaxHp,
        dead: bossDead,
        settlementCount
      },
      lastSwing,
      eventLog: eventLog.slice()
    }
  }

  return {
    get room() { return room },
    get baseScenario() { return baseScenario },
    getSnapshot,
    currentWeapon,
    effectiveDamage,
    move,
    setFacingToward,
    swing,
    resetToStart,
    hotReloadRules,
    updateCover,
    updateTargetHp,
    updateWeapon,
    updateDamage,
    syncEditorObstacles
  }
}

if (typeof module !== 'undefined') {
  module.exports = createRoom
  module.exports.createRoom = createRoom
  module.exports.validateScenario = validateScenario
  module.exports.createLabSession = createLabSession
}
