// RiftLab MCD2 Core Simulation Engine v2 (UMD: Node + Browser, zero external dependencies).
// Replicates core MCD2 arena runtime: grid A* navigation, melee detour & ranged retreat AI,
// cover/wall projectile & LOS blocking, 8-room enemy roster & SupremeEvoker boss phases,
// player melee/ranged/dodge-roll/guard, shock-chain & wolf companion prototypes.
// Note: Simulated runtime — native MCD2 GAS/Havok/AI parity is verified separately via 023 & live playtest.
(function (root, factory) {
  const api = factory()
  if (typeof module === 'object' && module.exports) module.exports = api
  else root.RiftSimEngine = api
})(typeof globalThis !== 'undefined' ? globalThis : this, function () {
  const ENGINE_VERSION = 'sim-engine-2.0'
  const HERO_RADIUS = 50
  const NAV_CELL_CM = 100
  const NAV_CLEARANCE_CM = 65

  function mulberry32(seed) {
    let a = (seed >>> 0) || 1
    return function () {
      a = (a + 0x6d2b79f5) >>> 0
      let t = Math.imul(a ^ (a >>> 15), 1 | a)
      t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t
      return ((t ^ (t >>> 14)) >>> 0) / 4294967296
    }
  }

  function normalizeAngle(rad) {
    let a = rad
    while (a > Math.PI) a -= Math.PI * 2
    while (a < -Math.PI) a += Math.PI * 2
    return a
  }

  // Exact 2D segment vs AABB intersection (slab test). Box = [cx, cy, w, d, h]
  function segmentIntersectsBox(ax, ay, bx, by, box, pad = 0) {
    const minX = box[0] - box[2] / 2 - pad
    const maxX = box[0] + box[2] / 2 + pad
    const minY = box[1] - box[3] / 2 - pad
    const maxY = box[1] + box[3] / 2 + pad
    const dx = bx - ax
    const dy = by - ay
    let tMin = 0
    let tMax = 1

    if (Math.abs(dx) < 1e-8) {
      if (ax < minX || ax > maxX) return false
    } else {
      let t1 = (minX - ax) / dx
      let t2 = (maxX - ax) / dx
      if (t1 > t2) { const tmp = t1; t1 = t2; t2 = tmp }
      tMin = Math.max(tMin, t1)
      tMax = Math.min(tMax, t2)
      if (tMin > tMax) return false
    }

    if (Math.abs(dy) < 1e-8) {
      if (ay < minY || ay > maxY) return false
    } else {
      let t1 = (minY - ay) / dy
      let t2 = (maxY - ay) / dy
      if (t1 > t2) { const tmp = t1; t1 = t2; t2 = tmp }
      tMin = Math.max(tMin, t1)
      tMax = Math.min(tMax, t2)
      if (tMin > tMax) return false
    }
    return tMin <= tMax && tMax >= 0 && tMin <= 1
  }

  function isPointFree(x, y, size, obstacles, radius = HERO_RADIUS) {
    const halfW = size[0] / 2
    const halfD = size[1] / 2
    if (Math.abs(x) + radius >= halfW || Math.abs(y) + radius >= halfD) return false
    for (let i = 0; i < obstacles.length; i++) {
      const b = obstacles[i]
      if (Math.abs(x - b[0]) < b[2] / 2 + radius && Math.abs(y - b[1]) < b[3] / 2 + radius) return false
    }
    return true
  }

  function hasLineOfSight(ax, ay, bx, by, obstacles, pad = 6) {
    for (let i = 0; i < obstacles.length; i++) {
      if (segmentIntersectsBox(ax, ay, bx, by, obstacles[i], pad)) return false
    }
    return true
  }

  // Build deterministic 100cm walkability grid (matches 052 100cm grid / 65cm clearance)
  function buildNavGrid(size, obstacles, cellCm = NAV_CELL_CM, clearance = NAV_CLEARANCE_CM) {
    const halfW = size[0] / 2
    const halfD = size[1] / 2
    const cols = Math.max(4, Math.floor(size[0] / cellCm))
    const rows = Math.max(4, Math.floor(size[1] / cellCm))
    const walkable = new Uint8Array(cols * rows)

    function cellToWorld(gx, gy) {
      return [
        -halfW + (gx + 0.5) * cellCm,
        -halfD + (gy + 0.5) * cellCm
      ]
    }
    function worldToCell(wx, wy) {
      const gx = Math.max(0, Math.min(cols - 1, Math.floor((wx + halfW) / cellCm)))
      const gy = Math.max(0, Math.min(rows - 1, Math.floor((wy + halfD) / cellCm)))
      return [gx, gy]
    }

    for (let gy = 0; gy < rows; gy++) {
      for (let gx = 0; gx < cols; gx++) {
        const [wx, wy] = cellToWorld(gx, gy)
        walkable[gy * cols + gx] = isPointFree(wx, wy, size, obstacles, clearance) ? 1 : 0
      }
    }

    return {
      cols,
      rows,
      cellCm,
      clearance,
      size: size.slice(),
      walkable,
      cellToWorld,
      worldToCell,
      isCellWalkable(gx, gy) {
        if (gx < 0 || gx >= cols || gy < 0 || gy >= rows) return false
        return walkable[gy * cols + gx] === 1
      }
    }
  }

  function findNearestWalkableCell(grid, gx, gy, maxRadius = 6) {
    if (grid.isCellWalkable(gx, gy)) return [gx, gy]
    for (let r = 1; r <= maxRadius; r++) {
      for (let dy = -r; dy <= r; dy++) {
        for (let dx = -r; dx <= r; dx++) {
          if (Math.abs(dx) !== r && Math.abs(dy) !== r) continue
          const nx = gx + dx
          const ny = gy + dy
          if (grid.isCellWalkable(nx, ny)) return [nx, ny]
        }
      }
    }
    return null
  }

  // Deterministic 8-directional A* with no corner-cutting across obstacles
  function findPath(grid, startPos, goalPos, obstacles) {
    const [sx0, sy0] = grid.worldToCell(startPos[0], startPos[1])
    const [tx0, ty0] = grid.worldToCell(goalPos[0], goalPos[1])
    const startCell = findNearestWalkableCell(grid, sx0, sy0)
    const goalCell = findNearestWalkableCell(grid, tx0, ty0)
    if (!startCell || !goalCell) return { ok: false, waypoints: [], expanded: 0 }
    if (startCell[0] === goalCell[0] && startCell[1] === goalCell[1]) {
      return { ok: true, waypoints: [goalPos.slice()], expanded: 0 }
    }

    const total = grid.cols * grid.rows
    const gScore = new Float32Array(total)
    gScore.fill(1e9)
    const fScore = new Float32Array(total)
    fScore.fill(1e9)
    const cameFrom = new Int32Array(total)
    cameFrom.fill(-1)
    const closed = new Uint8Array(total)
    const inOpen = new Uint8Array(total)
    const open = []

    const idxOf = (x, y) => y * grid.cols + x
    const startIdx = idxOf(startCell[0], startCell[1])
    const goalIdx = idxOf(goalCell[0], goalCell[1])

    const heuristic = (x, y) => Math.hypot(goalCell[0] - x, goalCell[1] - y)
    gScore[startIdx] = 0
    fScore[startIdx] = heuristic(startCell[0], startCell[1])
    open.push(startIdx)
    inOpen[startIdx] = 1

    const DIRS = [
      [1, 0, 1], [-1, 0, 1], [0, 1, 1], [0, -1, 1],
      [1, 1, 1.414], [1, -1, 1.414], [-1, 1, 1.414], [-1, -1, 1.414]
    ]

    let expanded = 0
    while (open.length > 0 && expanded < 4000) {
      let bestPos = 0
      let bestF = fScore[open[0]]
      for (let i = 1; i < open.length; i++) {
        const f = fScore[open[i]]
        if (f < bestF) { bestF = f; bestPos = i }
      }
      const cur = open[bestPos]
      open[bestPos] = open[open.length - 1]
      open.pop()
      inOpen[cur] = 0

      if (cur === goalIdx) {
        const raw = []
        let node = cur
        while (node !== -1) {
          const cx = node % grid.cols
          const cy = Math.floor(node / grid.cols)
          raw.push(grid.cellToWorld(cx, cy))
          node = cameFrom[node]
        }
        raw.reverse()
        // Smooth path with LOS pruning using obstacle padding
        const smooth = []
        let anchor = startPos
        let i = 1
        while (i < raw.length) {
          let farthest = i
          if (obstacles) {
            for (let j = raw.length - 1; j > i; j--) {
              if (hasLineOfSight(anchor[0], anchor[1], raw[j][0], raw[j][1], obstacles, grid.clearance * 0.72)) {
                farthest = j
                break
              }
            }
          }
          smooth.push(raw[farthest])
          anchor = raw[farthest]
          i = farthest + 1
        }
        if (smooth.length === 0) smooth.push(goalPos.slice())
        return { ok: true, waypoints: smooth, expanded }
      }

      closed[cur] = 1
      expanded++
      const cx = cur % grid.cols
      const cy = Math.floor(cur / grid.cols)

      for (let d = 0; d < DIRS.length; d++) {
        const nx = cx + DIRS[d][0]
        const ny = cy + DIRS[d][1]
        if (!grid.isCellWalkable(nx, ny)) continue
        // Prevent diagonal corner cutting through obstacles
        if (DIRS[d][0] !== 0 && DIRS[d][1] !== 0) {
          if (!grid.isCellWalkable(cx + DIRS[d][0], cy) || !grid.isCellWalkable(cx, cy + DIRS[d][1])) continue
        }
        const nIdx = idxOf(nx, ny)
        if (closed[nIdx]) continue
        const tentative = gScore[cur] + DIRS[d][2]
        if (tentative < gScore[nIdx]) {
          cameFrom[nIdx] = cur
          gScore[nIdx] = tentative
          fScore[nIdx] = tentative + heuristic(nx, ny)
          if (!inOpen[nIdx]) {
            open.push(nIdx)
            inOpen[nIdx] = 1
          }
        }
      }
    }
    return { ok: false, waypoints: [], expanded }
  }

  // Verified 1.2.2.0 archetypes aligned with probes/RiftBossProbe-0.4.9/RiftEnemyRoster.cs & RiftFinalBoss.cs
  const ARCHETYPES = {
    'SW.Mob.Zombie': {
      tag: 'SW.Mob.Zombie', name: '僵尸', role: 'melee', hp: 65, speed: 290, radius: 46,
      attackRange: 145, attackCooldown: 1.05, damage: 12, color: '#5fa06b'
    },
    'SW.Mob.Husk': {
      tag: 'SW.Mob.Husk', name: '尸壳', role: 'melee', hp: 82, speed: 270, radius: 48,
      attackRange: 145, attackCooldown: 1.1, damage: 14, color: '#b59d67'
    },
    'SW.Mob.Vindicator': {
      tag: 'SW.Mob.Vindicator', name: '卫道士', role: 'melee', hp: 96, speed: 345, radius: 48,
      attackRange: 165, attackCooldown: 0.9, damage: 18, color: '#7a8ea3'
    },
    'SW.Mob.RoyalGuard': {
      tag: 'SW.Mob.RoyalGuard', name: '皇家卫士', role: 'melee', hp: 145, speed: 280, radius: 56,
      attackRange: 175, attackCooldown: 1.15, damage: 22, color: '#6b78a8'
    },
    'SW.Mob.Skeleton': {
      tag: 'SW.Mob.Skeleton', name: '骷髅弓手', role: 'ranged', hp: 50, speed: 275, radius: 44,
      attackRange: 960, preferredMinRange: 420, retreatRange: 360, attackCooldown: 1.55,
      damage: 11, projSpeed: 880, projKind: 'arrow', color: '#cfd8dc'
    },
    'SW.Mob.SkeletonStray': {
      tag: 'SW.Mob.SkeletonStray', name: '流浪者弓手', role: 'ranged', hp: 58, speed: 280, radius: 44,
      attackRange: 980, preferredMinRange: 440, retreatRange: 380, attackCooldown: 1.5,
      damage: 12, projSpeed: 900, projKind: 'arrow', color: '#8cc5e3'
    },
    'SW.Mob.Pillager': {
      tag: 'SW.Mob.Pillager', name: '掠夺者弩手', role: 'ranged', hp: 72, speed: 290, radius: 46,
      attackRange: 960, preferredMinRange: 430, retreatRange: 360, attackCooldown: 1.45,
      damage: 15, projSpeed: 980, projKind: 'bolt', color: '#8f7d99'
    },
    'SW.Mob.Spider': {
      tag: 'SW.Mob.Spider', name: '织网蜘蛛', role: 'area', hp: 56, speed: 345, radius: 46,
      attackRange: 640, preferredMinRange: 250, retreatRange: 0, attackCooldown: 1.75,
      damage: 10, projSpeed: 760, projKind: 'web', color: '#524b5c'
    },
    'SW.Mob.CaveSpider': {
      tag: 'SW.Mob.CaveSpider', name: '洞穴蜘蛛', role: 'area', hp: 52, speed: 365, radius: 42,
      attackRange: 620, preferredMinRange: 240, retreatRange: 0, attackCooldown: 1.65,
      damage: 11, projSpeed: 780, projKind: 'web', color: '#2e6e70'
    },
    'SW.Mob.Creeper': {
      tag: 'SW.Mob.Creeper', name: '苦力怕', role: 'area', hp: 62, speed: 320, radius: 44,
      attackRange: 210, fuseSec: 0.95, blastRadius: 280, attackCooldown: 2.2,
      damage: 34, color: '#58c958'
    },
    'SW.Mob.Slime': {
      tag: 'SW.Mob.Slime', name: '史莱姆', role: 'area', hp: 76, speed: 245, radius: 52,
      attackRange: 155, attackCooldown: 1.15, damage: 12, color: '#65d679'
    },
    'SW.Mob.Geomancer': {
      tag: 'SW.Mob.Geomancer', name: '地卜师', role: 'ranged', hp: 82, speed: 260, radius: 46,
      attackRange: 920, preferredMinRange: 480, retreatRange: 400, attackCooldown: 2.1,
      damage: 16, projSpeed: 740, projKind: 'pillar', color: '#b88f5a'
    },
    'SW.Mob.Enchanter': {
      tag: 'SW.Mob.Enchanter', name: '附魔师', role: 'ranged', hp: 78, speed: 270, radius: 46,
      attackRange: 920, preferredMinRange: 500, retreatRange: 420, attackCooldown: 2.2,
      damage: 14, projSpeed: 780, projKind: 'bolt', color: '#9c6ade'
    },
    'SW.Mob.Witch': {
      tag: 'SW.Mob.Witch', name: '中段女巫首领', role: 'boss', hp: 260, speed: 270, radius: 56,
      attackRange: 980, preferredMinRange: 460, retreatRange: 380, attackCooldown: 1.45,
      damage: 16, projSpeed: 780, projKind: 'potion', isBoss: true, color: '#a855c9'
    },
    'SW.Mob.SupremeEvoker': {
      tag: 'SW.Mob.SupremeEvoker', name: '大唤魔师（终局首领）', role: 'boss', hp: 420, speed: 285, radius: 64,
      attackRange: 1050, preferredMinRange: 480, retreatRange: 360, attackCooldown: 1.35,
      damage: 22, projSpeed: 860, projKind: 'evoker-bolt', isBoss: true, color: '#f3b85b'
    },
    'SW.Mob.Vex': {
      tag: 'SW.Mob.Vex', name: '恼鬼（召唤物）', role: 'summon', hp: 30, speed: 365, radius: 34,
      attackRange: 130, attackCooldown: 0.95, damage: 9, color: '#95d6f5'
    }
  }

  function isRangedOrCaster(tag) {
    const a = ARCHETYPES[tag]
    if (!a) return false
    return a.role === 'ranged' || tag === 'SW.Mob.Witch' || tag === 'SW.Mob.SupremeEvoker'
  }

  // Exact wave roster alignment with probes/RiftBossProbe-0.4.9/RiftEnemyRoster.cs#BuildRoomWaveTags
  function buildWaveRoster(roomSlot, isRiskRoute, waveIdx) {
    if (roomSlot === 4) return { compositionId: 'boss-mid-witch', tags: ['SW.Mob.Witch'] }
    if (roomSlot === 8) return { compositionId: 'boss-final-supreme-evoker', tags: ['SW.Mob.SupremeEvoker'] }
    const tags = []
    if (isRiskRoute) {
      if (roomSlot === 1 || roomSlot === 2 || roomSlot === 6) {
        tags.push('SW.Mob.Vindicator', 'SW.Mob.Pillager', 'SW.Mob.Creeper')
        tags.push(waveIdx >= 2 ? 'SW.Mob.SkeletonStray' : 'SW.Mob.Husk')
        if (roomSlot >= 6) tags.push('SW.Mob.Vindicator')
        return { compositionId: 'risk-siege', tags }
      }
      tags.push('SW.Mob.CaveSpider', 'SW.Mob.Slime', 'SW.Mob.SkeletonStray')
      if (waveIdx >= 3) tags.push('SW.Mob.Enchanter')
      else if (waveIdx === 2) tags.push('SW.Mob.Geomancer')
      else tags.push('SW.Mob.Creeper')
      if (roomSlot >= 7) tags.push('SW.Mob.RoyalGuard')
      return { compositionId: 'risk-hazard', tags }
    }
    if (roomSlot === 1 || roomSlot === 5) {
      tags.push(roomSlot === 1 ? 'SW.Mob.Zombie' : 'SW.Mob.Husk')
      tags.push(roomSlot === 1 ? 'SW.Mob.Skeleton' : 'SW.Mob.SkeletonStray')
      tags.push(waveIdx >= 2 ? 'SW.Mob.Spider' : (roomSlot === 1 ? 'SW.Mob.Zombie' : 'SW.Mob.Slime'))
      if (roomSlot === 5) tags.push('SW.Mob.Spider')
      return { compositionId: 'normal-skirmish', tags }
    }
    if (roomSlot === 2 || roomSlot === 6) {
      tags.push('SW.Mob.Vindicator', 'SW.Mob.Pillager', waveIdx >= 2 ? 'SW.Mob.Creeper' : 'SW.Mob.Skeleton')
      if (roomSlot === 6) tags.push('SW.Mob.Husk')
      return { compositionId: 'normal-illager', tags }
    }
    tags.push('SW.Mob.CaveSpider', 'SW.Mob.Vindicator', 'SW.Mob.Creeper')
    tags.push(roomSlot === 7 ? 'SW.Mob.Pillager' : 'SW.Mob.Skeleton')
    if (roomSlot === 7 && waveIdx >= 2) tags.push('SW.Mob.Slime')
    return { compositionId: 'normal-ambush', tags }
  }

  // Mirrors RiftEnemyRoster.cs safety checks (wallMargin>=180, playerDist>=320, enemySpacing>=180)
  function pickSafeSpawn(size, obstacles, heroPos, usedPositions, tag, roomSlot, waveIdx, slotIdx) {
    const wallMargin = 180
    const minPlayerDist = 320
    const minEnemySpacing = 180
    const halfW = size[0] / 2
    const halfD = size[1] / 2

    function isSafe(cx, cy) {
      if (Math.abs(cx) > halfW - wallMargin || Math.abs(cy) > halfD - wallMargin) return false
      if (!isPointFree(cx, cy, size, obstacles, 65)) return false
      if (Math.hypot(cx - heroPos[0], cy - heroPos[1]) < minPlayerDist) return false
      for (let i = 0; i < usedPositions.length; i++) {
        if (Math.hypot(cx - usedPositions[i][0], cy - usedPositions[i][1]) < minEnemySpacing) return false
      }
      return true
    }

    if ((roomSlot === 4 || roomSlot === 8) && slotIdx === 0) {
      if (isSafe(350, 0)) return [350, 0]
    }

    const px = [-980, -980, -520, -520, 0, 0, 340, 340, 880, 880, 1180, 1180, -260, -260, 520, 520]
    const py = [-620, 620, -820, 820, -920, 920, -760, 760, -840, 840, -340, 340, -380, 380, -360, 360]
    const order = isRangedOrCaster(tag)
      ? [8, 9, 10, 11, 6, 7, 14, 15, 4, 5, 2, 3, 0, 1, 12, 13]
      : (ARCHETYPES[tag] && ARCHETYPES[tag].role === 'area')
        ? [4, 5, 6, 7, 2, 3, 8, 9, 14, 15, 12, 13, 10, 11, 0, 1]
        : [0, 1, 2, 3, 12, 13, 4, 5, 6, 7, 14, 15, 8, 9, 10, 11]

    const seed = (roomSlot * 31 + waveIdx * 17 + slotIdx * 7) & 0x7fffffff
    for (let pass = 0; pass < 4; pass++) {
      const bandStart = pass * 4
      for (let k = 0; k < 4; k++) {
        const idx = order[bandStart + ((seed + k) % 4)]
        if (isSafe(px[idx], py[idx])) return [px[idx], py[idx]]
      }
    }

    for (let gx = -(halfW - wallMargin); gx <= halfW - wallMargin; gx += 220) {
      for (let gy = -(halfD - wallMargin); gy <= halfD - wallMargin; gy += 220) {
        if (isSafe(gx, gy)) return [gx, gy]
      }
    }
    return [0, 0]
  }

  function createCombatEngine(options = {}) {
    const combatRules = options.combatRules || (typeof require === 'function' ? require('./combat-rules.js') : globalThis.RiftCombatRules)
    const mapSize = (options.size || [3600, 2800]).slice()
    const baseObstacles = (options.cover || []).map(b => b.slice())
    let extraObstacles = (options.extraObstacles || []).map(b => b.slice())
    let seed = Number.isInteger(options.seed) ? options.seed : 4649
    let rng = mulberry32(seed)
    let roomSlot = Number.isInteger(options.roomSlot) ? options.roomSlot : 1
    let isRiskRoute = !!options.isRiskRoute
    let waveIdx = 1
    let maxWaves = roomSlot === 4 || roomSlot === 8 ? 1 : (isRiskRoute ? 2 : 1)
    let timeSec = 0
    let nextEntityId = 1

    const hero = {
      pos: (options.heroPos || [-1200, 0]).slice(),
      hp: options.heroHp || 120,
      maxHp: options.heroHp || 120,
      speed: options.heroSpeed || 560,
      weapon: options.weapon || 'training-axe',
      facingRad: 0,
      radius: HERO_RADIUS,
      meleeCooldown: 0,
      bowCooldown: 0,
      rollTimer: 0,
      rollCooldown: 0,
      rollDir: [1, 0],
      iFrameTimer: 0,
      guarding: false,
      riposteReady: false,
      comboCount: 0,
      comboResetTimer: 0,
      markedTargetId: null,
      markTimer: 0,
      dead: false
    }

    const build = {
      pierceCount: options.pierceCount || 0,       // 034 ranged pierce
      splitArrows: !!options.splitArrows,          // 034 ranged split (non-recursive)
      shockChain: !!options.shockChain,            // 035 shock + chain lightning
      wolfCompanion: !!options.wolfCompanion       // 036 friendly wolf synergy
    }

    let obstacles = baseObstacles.concat(extraObstacles)
    let navGrid = buildNavGrid(mapSize, obstacles)
    let enemies = []
    let projectiles = []
    let hazards = []
    let arcs = [] // visual lightning arcs
    let logs = []
    let wolf = null
    if (build.wolfCompanion) {
      const sp = [hero.pos[0] + 90, hero.pos[1] + 90]
      wolf = {
        id: 'pet-wolf',
        tag: 'SW.Mob.Wolf',
        friendly: true,
        pos: isPointFree(sp[0], sp[1], mapSize, obstacles, 36) ? sp : hero.pos.slice(),
        speed: 440,
        radius: 36,
        damage: 14,
        cooldownTimer: 0,
        hp: 100
      }
    }

    const stats = {
      kills: 0,
      bossSettlementCount: 0,
      bossSkillsCast: 0,
      bossSummonsCleaned: 0,
      bossHazardsCleaned: 0,
      projectilesBlockedByCover: 0,
      projectilesBlockedByWall: 0,
      heroDamageTaken: 0,
      heroDamageBlocked: 0,
      heroDodges: 0,
      chainTriggers: 0,
      wolfSynergyHits: 0,
      navReplans: 0,
      navDetourSteps: 0,
      navStuckTicks: 0
    }

    function pushLog(kind, text) {
      logs.unshift({ t: Number(timeSec.toFixed(2)), kind, text })
      if (logs.length > 30) logs.length = 30
    }

    function rebuildObstacles(newCover, newExtra) {
      if (newCover) {
        baseObstacles.length = 0
        for (const b of newCover) baseObstacles.push(b.slice())
      }
      if (newExtra) extraObstacles = newExtra.map(b => b.slice())
      obstacles = baseObstacles.concat(extraObstacles)
      navGrid = buildNavGrid(mapSize, obstacles)
    }

    function moveEntity(pos, dx, dy, speed, dt, radius) {
      const len = Math.hypot(dx, dy)
      if (len < 1e-6) return false
      const dist = speed * Math.min(0.1, Math.max(0, dt))
      const steps = Math.max(1, Math.ceil(dist / 18))
      let moved = false
      for (let s = 0; s < steps; s++) {
        const nx = pos[0] + (dx / len) * (dist / steps)
        const ny = pos[1] + (dy / len) * (dist / steps)
        if (isPointFree(nx, pos[1], mapSize, obstacles, radius)) { pos[0] = nx; moved = true }
        if (isPointFree(pos[0], ny, mapSize, obstacles, radius)) { pos[1] = ny; moved = true }
      }
      return moved
    }

    function spawnEnemy(tag, customPos, extra = {}) {
      const arch = ARCHETYPES[tag]
      if (!arch) return null
      const used = enemies.filter(e => !e.dead).map(e => e.pos)
      const pos = customPos
        ? customPos.slice()
        : pickSafeSpawn(mapSize, obstacles, hero.pos, used, tag, roomSlot, waveIdx, used.length)
      const e = {
        id: nextEntityId++,
        tag: arch.tag,
        name: extra.name || arch.name,
        role: arch.role,
        isBoss: !!arch.isBoss,
        isSummon: !!extra.isSummon || arch.role === 'summon',
        pos,
        hp: extra.hp !== undefined ? extra.hp : arch.hp,
        maxHp: extra.hp !== undefined ? extra.hp : arch.hp,
        speed: arch.speed,
        radius: arch.radius,
        damage: arch.damage,
        attackRange: arch.attackRange,
        preferredMinRange: arch.preferredMinRange || 0,
        retreatRange: arch.retreatRange || 0,
        attackCooldown: arch.attackCooldown,
        cooldownTimer: 0.35 + rng() * 0.4,
        skillTimer: arch.isBoss ? 2.6 : 0,
        projSpeed: arch.projSpeed || 0,
        projKind: arch.projKind || null,
        fuseTimer: 0,
        blastRadius: arch.blastRadius || 0,
        color: arch.color,
        facingRad: Math.atan2(hero.pos[1] - pos[1], hero.pos[0] - pos[0]),
        path: [],
        pathTimer: 0,
        lastPos: pos.slice(),
        stillSec: 0,
        shockTimer: 0,
        dead: false,
        settled: false
      }
      enemies.push(e)
      return e
    }

    function spawnWave(slot = roomSlot, risk = isRiskRoute, wIdx = 1) {
      roomSlot = slot
      isRiskRoute = !!risk
      waveIdx = wIdx
      maxWaves = slot === 4 || slot === 8 ? 1 : (risk ? 2 : 1)
      enemies = []
      projectiles = []
      hazards = []
      arcs = []
      hero.markedTargetId = null
      hero.markTimer = 0
      const plan = buildWaveRoster(slot, isRiskRoute, wIdx)
      for (let i = 0; i < plan.tags.length; i++) {
        spawnEnemy(plan.tags[i])
      }
      syncWolfCompanion()
      pushLog('wave', `第 ${slot} 房（${plan.compositionId}）第 ${wIdx}/${maxWaves} 波刷出 ${enemies.length} 个敌人`)
      return { compositionId: plan.compositionId, count: enemies.length }
    }

    function syncWolfCompanion() {
      if (build.wolfCompanion) {
        if (!wolf) {
          const spawnPos = [hero.pos[0] + 90, hero.pos[1] + 90]
          const safe = isPointFree(spawnPos[0], spawnPos[1], mapSize, obstacles, 36) ? spawnPos : hero.pos.slice()
          wolf = {
            id: 'pet-wolf',
            tag: 'SW.Mob.Wolf',
            friendly: true,
            pos: safe,
            speed: 440,
            radius: 36,
            damage: 14,
            cooldownTimer: 0,
            hp: 100
          }
        }
      } else {
        wolf = null
      }
    }

    function setBuild(patch = {}) {
      if (patch.pierceCount !== undefined) build.pierceCount = Math.max(0, Math.min(4, Number(patch.pierceCount) || 0))
      if (patch.splitArrows !== undefined) build.splitArrows = !!patch.splitArrows
      if (patch.shockChain !== undefined) build.shockChain = !!patch.shockChain
      if (patch.wolfCompanion !== undefined) {
        build.wolfCompanion = !!patch.wolfCompanion
        syncWolfCompanion()
      }
      return { ...build }
    }

    function damageEnemy(target, amount, source = 'melee', allowShockChain = true) {
      if (!target || target.dead) return { hit: false, killed: false, damage: 0 }
      const dmg = Math.max(1, Math.round(amount))
      const wasShocked = target.shockTimer > 0
      target.hp = Math.max(0, target.hp - dmg)

      // 036 Mark target for wolf synergy
      if (source === 'melee' || source === 'arrow') {
        hero.markedTargetId = target.id
        hero.markTimer = 4.0
      }

      // 035 Shock & Chain Lightning (no self-loop, max 2 bounces, 520cm radius)
      if (allowShockChain && build.shockChain) {
        if (wasShocked) {
          const nearby = enemies
            .filter(e => !e.dead && e.id !== target.id && Math.hypot(e.pos[0] - target.pos[0], e.pos[1] - target.pos[1]) <= 520)
            .sort((a, b) => Math.hypot(a.pos[0] - target.pos[0], a.pos[1] - target.pos[1]) - Math.hypot(b.pos[0] - target.pos[0], b.pos[1] - target.pos[1]))
            .slice(0, 2)
          for (const nb of nearby) {
            const chainDmg = Math.max(4, Math.round(dmg * 0.55))
            stats.chainTriggers++
            arcs.push({ ax: target.pos[0], ay: target.pos[1], bx: nb.pos[0], by: nb.pos[1], ttl: 0.25 })
            damageEnemy(nb, chainDmg, 'lightning', false)
          }
          if (nearby.length > 0) pushLog('shock', `感电连锁传导至 ${nearby.length} 名邻近敌人`)
        }
        target.shockTimer = 4.0
      }

      if (target.hp === 0 && !target.dead) {
        target.dead = true
        stats.kills++
        if (target.isBoss && !target.settled) {
          target.settled = true
          stats.bossSettlementCount++
          // Cleanup boss summons & hazards immediately (aligned with RiftFinalBoss.cs#SettleBossDeathOnce)
          // Strictly never touches friendly wolf companion!
          for (const other of enemies) {
            if (!other.dead && other.isSummon) {
              other.dead = true
              stats.bossSummonsCleaned++
            }
          }
          stats.bossHazardsCleaned += hazards.length
          hazards = []
          pushLog('kill', `${target.name} 已被击败（结算 #${stats.bossSettlementCount}，清理召唤物 ${stats.bossSummonsCleaned} / 危险体 ${stats.bossHazardsCleaned}）`)
        } else {
          pushLog('kill', `击杀 ${target.name}（-${dmg}）`)
        }
        return { hit: true, killed: true, damage: dmg }
      }
      return { hit: true, killed: false, damage: dmg }
    }

    function damageHero(amount, attackDirX, attackDirY) {
      if (hero.dead) return { applied: 0, dodged: false, blocked: false }
      if (hero.iFrameTimer > 0) {
        stats.heroDodges++
        pushLog('dodge', '翻滚无敌帧完美闪避攻击')
        return { applied: 0, dodged: true, blocked: false }
      }
      let dmg = Math.max(1, Math.round(amount))
      let blocked = false
      if (hero.guarding) {
        const incomingAng = Math.atan2(-attackDirY, -attackDirX)
        const delta = Math.abs(normalizeAngle(incomingAng - hero.facingRad))
        if (delta <= Math.PI * 0.6) {
          const reduced = Math.max(1, Math.round(dmg * 0.3))
          stats.heroDamageBlocked += (dmg - reduced)
          dmg = reduced
          blocked = true
          hero.riposteReady = true
          pushLog('guard', `盾牌格挡减伤（承伤 ${dmg}），触发下次反击强化`)
        }
      }
      hero.hp = Math.max(0, hero.hp - dmg)
      stats.heroDamageTaken += dmg
      if (hero.hp === 0) {
        hero.dead = true
        pushLog('guard', '英雄生命归零（可按 R 重开）')
      }
      return { applied: dmg, dodged: false, blocked }
    }

    function meleeSwing() {
      if (hero.dead || hero.meleeCooldown > 0) return { ok: false, reason: 'cooldown', hits: 0 }
      const w = (combatRules && combatRules.getWeapon(hero.weapon)) || { id: 'training-axe', name: '训练战斧', damage: 25, range: 290, arcHalfDeg: 62, cooldownMs: 360 }
      hero.meleeCooldown = w.cooldownMs / 1000
      hero.comboCount = hero.comboResetTimer > 0 ? (hero.comboCount % 3) + 1 : 1
      hero.comboResetTimer = 1.6

      let mult = 1.0
      if (hero.comboCount === 3) mult += 0.35
      if (hero.riposteReady) {
        mult += 0.5
        hero.riposteReady = false
        pushLog('melee', '格挡反击触发 +50% 强力挥砍')
      }
      const baseDmg = Math.round(w.damage * mult)

      let hits = 0
      let kills = 0
      for (let i = 0; i < enemies.length; i++) {
        const e = enemies[i]
        if (e.dead) continue
        const dx = e.pos[0] - hero.pos[0]
        const dy = e.pos[1] - hero.pos[1]
        const dist = Math.hypot(dx, dy)
        if (dist > w.range + e.radius) continue
        const deltaDeg = Math.abs(normalizeAngle(Math.atan2(dy, dx) - hero.facingRad)) * (180 / Math.PI)
        if (dist > e.radius && deltaDeg > w.arcHalfDeg) continue
        // Melee cannot pass through thick stone walls/cover
        if (!hasLineOfSight(hero.pos[0], hero.pos[1], e.pos[0], e.pos[1], obstacles, 2)) continue
        const r = damageEnemy(e, baseDmg, 'melee', true)
        if (r.hit) hits++
        if (r.killed) kills++
      }
      if (hits === 0) {
        hero.comboCount = 0
        hero.comboResetTimer = 0
      }
      return { ok: true, hits, kills, damage: baseDmg, combo: hero.comboCount }
    }

    function shootArrow() {
      if (hero.dead || hero.bowCooldown > 0) return { ok: false, reason: 'cooldown' }
      hero.bowCooldown = 0.38
      const speed = 1350
      const p = {
        id: nextEntityId++,
        owner: 'hero',
        kind: 'player-arrow',
        pos: [hero.pos[0] + Math.cos(hero.facingRad) * 40, hero.pos[1] + Math.sin(hero.facingRad) * 40],
        vx: Math.cos(hero.facingRad) * speed,
        vy: Math.sin(hero.facingRad) * speed,
        damage: 20,
        radius: 14,
        pierceLeft: build.pierceCount,
        generation: 0,
        hitIds: new Set(),
        ttl: 2.2
      }
      projectiles.push(p)
      return { ok: true, projectileId: p.id }
    }

    function dodgeRoll(ix = 0, iy = 0) {
      if (hero.dead || hero.rollCooldown > 0) return { ok: false, reason: 'cooldown' }
      const len = Math.hypot(ix, iy)
      const dir = len > 0.01 ? [ix / len, iy / len] : [Math.cos(hero.facingRad), Math.sin(hero.facingRad)]
      hero.rollDir = dir
      hero.rollTimer = 0.28
      hero.iFrameTimer = 0.28
      hero.rollCooldown = 1.35
      hero.facingRad = Math.atan2(dir[1], dir[0])
      return { ok: true }
    }

    function setGuard(active) {
      hero.guarding = !!active && !hero.dead
    }

    function spawnProjectile(owner, kind, fromPos, targetPos, speed, damage) {
      const dx = targetPos[0] - fromPos[0]
      const dy = targetPos[1] - fromPos[1]
      const len = Math.hypot(dx, dy) || 1
      projectiles.push({
        id: nextEntityId++,
        owner,
        kind,
        pos: [fromPos[0] + (dx / len) * 38, fromPos[1] + (dy / len) * 38],
        vx: (dx / len) * speed,
        vy: (dy / len) * speed,
        damage,
        radius: kind === 'web' ? 18 : 14,
        pierceLeft: 0,
        generation: 0,
        hitIds: new Set(),
        ttl: 2.6
      })
    }

    function updateEnemyAi(e, dt) {
      if (e.dead) return
      if (e.shockTimer > 0) e.shockTimer = Math.max(0, e.shockTimer - dt)
      if (e.cooldownTimer > 0) e.cooldownTimer = Math.max(0, e.cooldownTimer - dt)
      if (e.pathTimer > 0) e.pathTimer = Math.max(0, e.pathTimer - dt)

      const dx = hero.pos[0] - e.pos[0]
      const dy = hero.pos[1] - e.pos[1]
      const dist = Math.hypot(dx, dy)
      e.facingRad = Math.atan2(dy, dx)
      const los = hasLineOfSight(e.pos[0], e.pos[1], hero.pos[0], hero.pos[1], obstacles, 14)

      // Creeper fuse logic
      if (e.tag === 'SW.Mob.Creeper') {
        if (e.fuseTimer > 0) {
          e.fuseTimer -= dt
          if (e.fuseTimer <= 0) {
            if (dist <= e.blastRadius && hasLineOfSight(e.pos[0], e.pos[1], hero.pos[0], hero.pos[1], obstacles, 8)) {
              damageHero(e.damage, dx, dy)
            }
            e.dead = true
            pushLog('hazard', '苦力怕自爆完成')
          }
          return
        } else if (dist <= e.attackRange && los) {
          e.fuseTimer = 0.95
          hazards.push({ kind: 'creeper-fuse', pos: e.pos.slice(), radius: e.blastRadius, ttl: 0.95, damage: 0 })
          return
        }
      }

      // Boss special skills (SupremeEvoker FangTrap + Vex summon + Teleport; Witch Poison Pool)
      if (e.isBoss && !hero.dead) {
        e.skillTimer -= dt
        if (e.skillTimer <= 0) {
          if (e.tag === 'SW.Mob.SupremeEvoker') {
            stats.bossSkillsCast++
            const skillMod = stats.bossSkillsCast % 3
            if (skillMod === 1) {
              hazards.push({ kind: 'fang-trap', pos: hero.pos.slice(), radius: 190, ttl: 1.05, armed: true, damage: 26 })
              pushLog('boss', '大唤魔师施放【尖牙陷阱】预警圈')
            } else if (skillMod === 2) {
              const activeSummons = enemies.filter(x => !x.dead && x.isSummon).length
              if (activeSummons < 2) {
                spawnEnemy('SW.Mob.Vex', null, { isSummon: true })
                pushLog('boss', '大唤魔师召唤【恼鬼】助战')
              } else {
                hazards.push({ kind: 'fang-trap', pos: hero.pos.slice(), radius: 190, ttl: 1.05, armed: true, damage: 26 })
              }
            } else {
              // BossTeleport away from hero onto safe spot
              const used = enemies.filter(x => !x.dead).map(x => x.pos)
              const dest = pickSafeSpawn(mapSize, obstacles, hero.pos, used, e.tag, 8, 1, stats.bossSkillsCast)
              e.pos = dest
              pushLog('boss', '大唤魔师触发【裂隙瞬移】')
            }
            e.skillTimer = 3.6
          } else if (e.tag === 'SW.Mob.Witch') {
            stats.bossSkillsCast++
            hazards.push({ kind: 'poison-pool', pos: hero.pos.slice(), radius: 210, ttl: 2.2, armed: true, damage: 14 })
            pushLog('boss', '中段女巫投掷【剧毒药水池】')
            e.skillTimer = 3.8
          }
        }
      }

      // Ranged / Caster behavior: retreat if player closes in, shoot if clear LOS, else A* detour around cover
      if (e.projKind) {
        if (e.retreatRange > 0 && dist < e.retreatRange) {
          // Pick best walkable escape vector away from hero
          const awayAng = Math.atan2(-dy, -dx)
          const candAngles = [0, 0.55, -0.55, 1.1, -1.1, 1.65, -1.65]
          let retreated = false
          for (const offset of candAngles) {
            const ang = awayAng + offset
            const probeX = e.pos[0] + Math.cos(ang) * 90
            const probeY = e.pos[1] + Math.sin(ang) * 90
            if (isPointFree(probeX, probeY, mapSize, obstacles, e.radius)) {
              moveEntity(e.pos, Math.cos(ang), Math.sin(ang), e.speed * 0.92, dt, e.radius)
              retreated = true
              break
            }
          }
          if (!retreated) stats.navStuckTicks++
        } else if (dist <= e.attackRange && los) {
          if (e.cooldownTimer <= 0 && !hero.dead) {
            spawnProjectile('enemy', e.projKind, e.pos, hero.pos, e.projSpeed, e.damage)
            e.cooldownTimer = e.attackCooldown
          }
          // Light strafe if too close to preferredMinRange
          if (e.preferredMinRange > 0 && dist < e.preferredMinRange) {
            moveEntity(e.pos, -dx, -dy, e.speed * 0.45, dt, e.radius)
          }
        } else {
          // Need A* path around pillar/cover to acquire LOS or enter range
          steerWithAStar(e, hero.pos, dt)
        }
      } else {
        // Melee / Summon behavior
        if (dist <= e.attackRange && los) {
          if (e.cooldownTimer <= 0 && !hero.dead) {
            damageHero(e.damage, dx, dy)
            e.cooldownTimer = e.attackCooldown
          }
        } else if (los && dist < 420) {
          moveEntity(e.pos, dx, dy, e.speed, dt, e.radius)
        } else {
          steerWithAStar(e, hero.pos, dt)
        }
      }

      const movedDist = Math.hypot(e.pos[0] - e.lastPos[0], e.pos[1] - e.lastPos[1])
      if (movedDist < 2 && dist > e.attackRange) {
        e.stillSec += dt
        if (e.stillSec > 0.6) {
          stats.navStuckTicks++
          e.pathTimer = 0 // force immediate A* replan
        }
      } else {
        e.stillSec = 0
      }
      e.lastPos = e.pos.slice()
    }

    function steerWithAStar(e, goalPos, dt) {
      if (e.pathTimer <= 0 || e.path.length === 0) {
        const res = findPath(navGrid, e.pos, goalPos, obstacles)
        stats.navReplans++
        e.path = res.ok ? res.waypoints : [goalPos.slice()]
        e.pathTimer = 0.45
      }
      while (e.path.length > 0 && Math.hypot(e.path[0][0] - e.pos[0], e.path[0][1] - e.pos[1]) < 65) {
        e.path.shift()
      }
      const wp = e.path[0] || goalPos
      const wx = wp[0] - e.pos[0]
      const wy = wp[1] - e.pos[1]
      if (moveEntity(e.pos, wx, wy, e.speed, dt, e.radius)) {
        stats.navDetourSteps++
      }
    }

    function updateProjectiles(dt) {
      const alive = []
      const halfW = mapSize[0] / 2
      const halfD = mapSize[1] / 2

      for (let i = 0; i < projectiles.length; i++) {
        const p = projectiles[i]
        p.ttl -= dt
        if (p.ttl <= 0) continue
        const nx = p.pos[0] + p.vx * dt
        const ny = p.pos[1] + p.vy * dt

        // Arena outer wall collision
        if (Math.abs(nx) >= halfW - 10 || Math.abs(ny) >= halfD - 10) {
          stats.projectilesBlockedByWall++
          continue
        }

        // Cover & editor obstacle raycast blocking (027 & 034)
        let blocked = false
        for (let k = 0; k < obstacles.length; k++) {
          if (segmentIntersectsBox(p.pos[0], p.pos[1], nx, ny, obstacles[k], p.radius * 0.5)) {
            blocked = true
            stats.projectilesBlockedByCover++
            break
          }
        }
        if (blocked) continue

        p.pos[0] = nx
        p.pos[1] = ny

        if (p.owner === 'enemy') {
          if (!hero.dead && Math.hypot(hero.pos[0] - nx, hero.pos[1] - ny) <= hero.radius + p.radius) {
            damageHero(p.damage, p.vx, p.vy)
            continue
          }
          alive.push(p)
        } else {
          // Hero projectile vs enemies (supports 034 pierce & non-recursive split)
          let consumed = false
          for (let j = 0; j < enemies.length; j++) {
            const e = enemies[j]
            if (e.dead || p.hitIds.has(e.id)) continue
            if (Math.hypot(e.pos[0] - nx, e.pos[1] - ny) <= e.radius + p.radius) {
              p.hitIds.add(e.id)
              damageEnemy(e, p.damage, 'arrow', true)

              // 034 Split: only generation === 0 splits into 2 angled shards (no infinite recursion)
              if (build.splitArrows && p.generation === 0) {
                const baseAng = Math.atan2(p.vy, p.vx)
                const spd = Math.hypot(p.vx, p.vy)
                for (const delta of [-0.34, 0.34]) {
                  const childHit = new Set([e.id])
                  alive.push({
                    id: nextEntityId++,
                    owner: 'hero',
                    kind: 'player-arrow-split',
                    pos: [nx, ny],
                    vx: Math.cos(baseAng + delta) * spd * 0.9,
                    vy: Math.sin(baseAng + delta) * spd * 0.9,
                    damage: Math.max(8, Math.round(p.damage * 0.6)),
                    radius: 10,
                    pierceLeft: 0,
                    generation: 1,
                    hitIds: childHit,
                    ttl: 0.9
                  })
                }
              }

              if (p.pierceLeft > 0) {
                p.pierceLeft--
              } else {
                consumed = true
                break
              }
            }
          }
          if (!consumed) alive.push(p)
        }
      }
      projectiles = alive
    }

    function updateHazards(dt) {
      const next = []
      for (const h of hazards) {
        h.ttl -= dt
        if (h.ttl <= 0) {
          if (h.armed && h.damage > 0 && !hero.dead) {
            const dist = Math.hypot(hero.pos[0] - h.pos[0], hero.pos[1] - h.pos[1])
            if (dist <= h.radius) {
              damageHero(h.damage, hero.pos[0] - h.pos[0], hero.pos[1] - h.pos[1])
            }
          }
          continue
        }
        next.push(h)
      }
      hazards = next
    }

    function updateWolf(dt) {
      if (!wolf) return
      if (wolf.cooldownTimer > 0) wolf.cooldownTimer = Math.max(0, wolf.cooldownTimer - dt)
      const living = enemies.filter(e => !e.dead)
      if (living.length === 0) {
        const distHero = Math.hypot(hero.pos[0] - wolf.pos[0], hero.pos[1] - wolf.pos[1])
        if (distHero > 170) moveEntity(wolf.pos, hero.pos[0] - wolf.pos[0], hero.pos[1] - wolf.pos[1], wolf.speed, dt, wolf.radius)
        return
      }
      // Prioritize hero's marked target (036 synergy)
      let target = living.find(e => e.id === hero.markedTargetId && hero.markTimer > 0)
      if (!target) {
        target = living.reduce((best, cur) =>
          Math.hypot(cur.pos[0] - wolf.pos[0], cur.pos[1] - wolf.pos[1]) < Math.hypot(best.pos[0] - wolf.pos[0], best.pos[1] - wolf.pos[1]) ? cur : best
        )
      }
      const dx = target.pos[0] - wolf.pos[0]
      const dy = target.pos[1] - wolf.pos[1]
      const dist = Math.hypot(dx, dy)
      if (dist <= 135) {
        if (wolf.cooldownTimer <= 0) {
          const isSynergy = target.id === hero.markedTargetId && hero.markTimer > 0
          const dmg = isSynergy ? Math.round(wolf.damage * 1.45) : wolf.damage
          if (isSynergy) stats.wolfSynergyHits++
          damageEnemy(target, dmg, 'wolf', false)
          wolf.cooldownTimer = 0.85
        }
      } else {
        moveEntity(wolf.pos, dx, dy, wolf.speed, dt, wolf.radius)
      }
    }

    function step(dt, input = {}) {
      const clampedDt = Math.min(0.05, Math.max(0, dt || 0))
      if (clampedDt === 0) return
      timeSec += clampedDt

      // Update hero timers
      if (hero.meleeCooldown > 0) hero.meleeCooldown = Math.max(0, hero.meleeCooldown - clampedDt)
      if (hero.bowCooldown > 0) hero.bowCooldown = Math.max(0, hero.bowCooldown - clampedDt)
      if (hero.rollCooldown > 0) hero.rollCooldown = Math.max(0, hero.rollCooldown - clampedDt)
      if (hero.iFrameTimer > 0) hero.iFrameTimer = Math.max(0, hero.iFrameTimer - clampedDt)
      if (hero.comboResetTimer > 0) {
        hero.comboResetTimer = Math.max(0, hero.comboResetTimer - clampedDt)
        if (hero.comboResetTimer === 0) hero.comboCount = 0
      }
      if (hero.markTimer > 0) {
        hero.markTimer = Math.max(0, hero.markTimer - clampedDt)
        if (hero.markTimer === 0) hero.markedTargetId = null
      }

      if (!hero.dead) {
        if (hero.rollTimer > 0) {
          hero.rollTimer = Math.max(0, hero.rollTimer - clampedDt)
          moveEntity(hero.pos, hero.rollDir[0], hero.rollDir[1], 1080, clampedDt, hero.radius)
        } else if (input.ix || input.iy) {
          const moveSpeed = hero.guarding ? hero.speed * 0.55 : hero.speed
          hero.facingRad = Math.atan2(input.iy, input.ix)
          moveEntity(hero.pos, input.ix, input.iy, moveSpeed, clampedDt, hero.radius)
        }
      }

      for (let i = 0; i < enemies.length; i++) updateEnemyAi(enemies[i], clampedDt)
      updateProjectiles(clampedDt)
      updateHazards(clampedDt)
      updateWolf(clampedDt)
      arcs = arcs.filter(a => { a.ttl -= clampedDt; return a.ttl > 0 })

      // Auto advance next wave if room has remaining waves and all enemies dead
      if (enemies.length > 0 && enemies.every(e => e.dead) && waveIdx < maxWaves) {
        spawnWave(roomSlot, isRiskRoute, waveIdx + 1)
      }
    }

    function getState() {
      return {
        engineVersion: ENGINE_VERSION,
        timeSec: Number(timeSec.toFixed(2)),
        roomSlot,
        isRiskRoute,
        waveIdx,
        maxWaves,
        roomCleared: enemies.length > 0 && enemies.every(e => e.dead) && waveIdx >= maxWaves,
        size: mapSize.slice(),
        obstacles: obstacles.map(b => b.slice()),
        hero: {
          ...hero,
          pos: hero.pos.slice()
        },
        build: { ...build },
        enemies: enemies.map(e => ({
          id: e.id, tag: e.tag, name: e.name, role: e.role, isBoss: e.isBoss, isSummon: e.isSummon,
          pos: e.pos.slice(), hp: e.hp, maxHp: e.maxHp, radius: e.radius, color: e.color,
          facingRad: e.facingRad, shockTimer: e.shockTimer, fuseTimer: e.fuseTimer, dead: e.dead
        })),
        projectiles: projectiles.map(p => ({
          id: p.id, owner: p.owner, kind: p.kind, pos: p.pos.slice(), radius: p.radius
        })),
        hazards: hazards.map(h => ({ ...h, pos: h.pos.slice() })),
        arcs: arcs.map(a => ({ ...a })),
        wolf: wolf ? { ...wolf, pos: wolf.pos.slice() } : null,
        stats: { ...stats },
        logs: logs.slice()
      }
    }

    return {
      ENGINE_VERSION,
      step,
      spawnEnemy,
      spawnWave,
      meleeSwing,
      shootArrow,
      dodgeRoll,
      setGuard,
      setBuild,
      setFacingToward(wx, wy) {
        const dx = wx - hero.pos[0]
        const dy = wy - hero.pos[1]
        if (Math.hypot(dx, dy) > 4) hero.facingRad = Math.atan2(dy, dx)
      },
      rebuildObstacles,
      getState
    }
  }

  return {
    ENGINE_VERSION,
    NAV_CELL_CM,
    NAV_CLEARANCE_CM,
    ARCHETYPES,
    segmentIntersectsBox,
    isPointFree,
    hasLineOfSight,
    buildNavGrid,
    findPath,
    buildWaveRoster,
    pickSafeSpawn,
    createCombatEngine
  }
})
