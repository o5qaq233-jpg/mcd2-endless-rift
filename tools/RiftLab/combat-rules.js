// RiftLab hot-reloadable combat rules (018 / 019 / 020).
// Pure deterministic logic shared by browser window, live-reload server, and Node tests.
(function (root, factory) {
  const api = factory()
  if (typeof module === 'object' && module.exports) module.exports = api
  else root.RiftCombatRules = api
})(typeof globalThis !== 'undefined' ? globalThis : this, function () {
  const RULES_VERSION = 'combat-rules-1.0'

  const WEAPONS = {
    'training-axe': {
      id: 'training-axe',
      name: '训练战斧',
      damage: 25,
      range: 290,
      arcHalfDeg: 62,
      cooldownMs: 360
    },
    'iron-sword': {
      id: 'iron-sword',
      name: '精铁长剑',
      damage: 18,
      range: 260,
      arcHalfDeg: 55,
      cooldownMs: 260
    },
    'heavy-hammer': {
      id: 'heavy-hammer',
      name: '重击战锤',
      damage: 55,
      range: 310,
      arcHalfDeg: 75,
      cooldownMs: 560
    },
    'emerald-dagger': {
      id: 'emerald-dagger',
      name: '疾风双匕',
      damage: 10,
      range: 215,
      arcHalfDeg: 48,
      cooldownMs: 170
    }
  }

  function normalizeAngle(rad) {
    let a = rad
    while (a > Math.PI) a -= Math.PI * 2
    while (a < -Math.PI) a += Math.PI * 2
    return a
  }

  function getWeapon(weaponId) {
    return Object.prototype.hasOwnProperty.call(WEAPONS, weaponId) ? WEAPONS[weaponId] : null
  }

  function evaluateSwing({ heroPos, facingRad, weapon, damageOverride, targetPos, targetRadius = 65, targetHp, targetDead }) {
    if (!weapon) return { ok: false, reason: '未知武器', hit: false, damage: 0, killed: false }
    const damage = Number.isFinite(damageOverride) && damageOverride > 0 ? damageOverride : weapon.damage
    const dx = targetPos[0] - heroPos[0]
    const dy = targetPos[1] - heroPos[1]
    const dist = Math.hypot(dx, dy)
    const maxReach = weapon.range + targetRadius
    if (dist > maxReach) {
      return {
        ok: true,
        hit: false,
        reason: 'miss-range',
        dist: Math.round(dist),
        maxReach: Math.round(maxReach),
        damage: 0,
        nextHp: targetHp,
        killed: false
      }
    }

    const angleToTarget = dist < 1e-4 ? facingRad : Math.atan2(dy, dx)
    const deltaDeg = Math.abs(normalizeAngle(angleToTarget - facingRad)) * (180 / Math.PI)
    if (dist > targetRadius && deltaDeg > weapon.arcHalfDeg) {
      return {
        ok: true,
        hit: false,
        reason: 'miss-angle',
        dist: Math.round(dist),
        deltaDeg: Math.round(deltaDeg),
        arcHalfDeg: weapon.arcHalfDeg,
        damage: 0,
        nextHp: targetHp,
        killed: false
      }
    }

    if (targetDead || targetHp <= 0) {
      return {
        ok: true,
        hit: true,
        reason: 'already-dead',
        dist: Math.round(dist),
        damage: 0,
        nextHp: 0,
        killed: false
      }
    }

    const nextHp = Math.max(0, targetHp - damage)
    const killed = nextHp === 0
    return {
      ok: true,
      hit: true,
      reason: killed ? 'kill' : 'hit',
      dist: Math.round(dist),
      damage,
      nextHp,
      killed
    }
  }

  return {
    RULES_VERSION,
    WEAPONS,
    getWeapon,
    evaluateSwing
  }
})
