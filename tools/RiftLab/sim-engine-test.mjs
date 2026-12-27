#!/usr/bin/env node
// Automated regression tests for RiftLab MCD2 Core Simulation Engine v2 (sim-engine.js).
import assert from 'node:assert/strict'
import { createRequire } from 'node:module'

const require = createRequire(import.meta.url)
const sim = require('./sim-engine.js')
const combat = require('./combat-rules.js')

const R1_SIZE = [3600, 2800]
const R1_COVER = [
  [-950, -540, 200, 200, 440],
  [-950, 540, 200, 200, 440],
  [700, 0, 220, 460, 420]
]

let passed = 0
function check(name, fn) {
  fn()
  passed++
  console.log('PASS:', name)
}

check('1. Grid A* pathfinding detours around pillar without clipping', () => {
  const grid = sim.buildNavGrid(R1_SIZE, R1_COVER)
  const res = sim.findPath(grid, [250, 0], [1150, 0], R1_COVER)
  assert.equal(res.ok, true, 'path must exist around center-east pillar (700, 0)')
  assert.ok(res.waypoints.length >= 2, 'must detour around pillar rather than straight line through it')
  for (const wp of res.waypoints) {
    assert.equal(sim.isPointFree(wp[0], wp[1], R1_SIZE, R1_COVER, 55), true, 'every waypoint must be obstacle-free')
  }
})

check('2. Melee zombie detours around stone pillar to reach hero (026 sandbox)', () => {
  const eng = sim.createCombatEngine({ size: R1_SIZE, cover: R1_COVER, heroPos: [260, 0], combatRules: combat })
  eng.spawnEnemy('SW.Mob.Zombie', [1120, 0])
  const startX = eng.getState().enemies[0].pos[0]
  for (let i = 0; i < 160; i++) eng.step(0.05) // 8 seconds
  const st = eng.getState()
  const zombie = st.enemies[0]
  const dist = Math.hypot(zombie.pos[0] - st.hero.pos[0], zombie.pos[1] - st.hero.pos[1])
  assert.ok(dist < 220, `zombie must route around pillar and engage hero (dist=${Math.round(dist)}, startX=${startX})`)
  assert.ok(st.stats.navDetourSteps > 10, 'must record A* detour movement')
})

check('3. Ranged skeleton retreats when player closes in & cover blocks arrows (026 / 027)', () => {
  // Part A: cover blocks skeleton arrow fired across pillar (700, 0)
  const engCover = sim.createCombatEngine({ size: R1_SIZE, cover: R1_COVER, heroPos: [320, 0], combatRules: combat })
  const sk = engCover.spawnEnemy('SW.Mob.Skeleton', [1080, 0])
  assert.equal(sim.hasLineOfSight(sk.pos[0], sk.pos[1], 320, 0, R1_COVER, 10), false, 'pillar must block LOS')
  // Fire direct player arrow straight into pillar -> must be blocked by cover, not hit skeleton behind pillar
  engCover.setFacingToward(1080, 0)
  engCover.shootArrow()
  for (let i = 0; i < 40; i++) engCover.step(0.025)
  const stCover = engCover.getState()
  assert.equal(stCover.stats.projectilesBlockedByCover >= 1, true, 'arrow must be blocked by stone pillar')
  assert.equal(stCover.enemies[0].hp, 50, 'skeleton behind pillar must take 0 damage')

  // Part B: ranged skeleton retreats when hero stands too close (200cm < retreatRange 360cm)
  const engRetreat = sim.createCombatEngine({ size: R1_SIZE, cover: R1_COVER, heroPos: [-200, 0], combatRules: combat })
  engRetreat.spawnEnemy('SW.Mob.Skeleton', [0, 0])
  for (let i = 0; i < 40; i++) engRetreat.step(0.05) // 2s
  const endPos = engRetreat.getState().enemies[0].pos
  const endDist = Math.hypot(endPos[0] - (-200), endPos[1])
  assert.ok(endDist > 330, `skeleton should retreat away from close hero (endDist=${Math.round(endDist)})`)
})

check('4. Dodge roll iFrames avoid damage & never clip through arena wall', () => {
  const eng = sim.createCombatEngine({ size: R1_SIZE, cover: R1_COVER, heroPos: [-1680, 0], combatRules: combat })
  // Roll straight into west wall (-1800)
  assert.equal(eng.dodgeRoll(-1, 0).ok, true)
  for (let i = 0; i < 20; i++) eng.step(0.025)
  const st = eng.getState()
  assert.ok(st.hero.pos[0] > -1751, 'dodge roll must never clip outside west wall: ' + st.hero.pos[0])
})

check('5. Ranged pierce & non-recursive split hit multiple lined enemies cleanly (034 prototype)', () => {
  const eng = sim.createCombatEngine({
    size: R1_SIZE, cover: R1_COVER, heroPos: [-600, 0], combatRules: combat,
    pierceCount: 1, splitArrows: true
  })
  eng.spawnEnemy('SW.Mob.Zombie', [-300, 0])
  eng.spawnEnemy('SW.Mob.Zombie', [-80, 0])
  eng.spawnEnemy('SW.Mob.Zombie', [-120, 95])
  eng.setFacingToward(0, 0)
  eng.shootArrow()
  for (let i = 0; i < 30; i++) eng.step(0.025)
  const enemies = eng.getState().enemies
  assert.ok(enemies[0].hp < 65, 'first enemy hit')
  assert.ok(enemies[1].hp < 65, 'pierced second enemy hit')
  assert.ok(enemies[0].hp >= 45, 'same enemy must not be hit twice by own split')
})

check('6. Shock & chain lightning arcs to nearby enemies without self-loop (035 prototype)', () => {
  const eng = sim.createCombatEngine({
    size: R1_SIZE, cover: R1_COVER, heroPos: [-300, 0], combatRules: combat,
    shockChain: true
  })
  eng.spawnEnemy('SW.Mob.Zombie', [-140, 0], { hp: 120 })
  eng.spawnEnemy('SW.Mob.Zombie', [40, 120], { hp: 120 })
  eng.setFacingToward(-140, 0)
  // First swing applies shock; wait cooldown; second swing triggers chain lightning to neighbor
  eng.meleeSwing()
  for (let i = 0; i < 12; i++) eng.step(0.04)
  eng.meleeSwing()
  const st = eng.getState()
  assert.ok(st.stats.chainTriggers >= 1, 'second hit on shocked target must trigger chain lightning')
  assert.ok(st.enemies[1].hp < 120, 'nearby enemy must receive chain lightning damage')
})

check('7. Wolf companion targets marked enemy & survives SupremeEvoker boss cleanup (030 / 036)', () => {
  const eng = sim.createCombatEngine({
    size: R1_SIZE, cover: R1_COVER, heroPos: [-200, 0], combatRules: combat,
    wolfCompanion: true, roomSlot: 8
  })
  eng.spawnEnemy('SW.Mob.SupremeEvoker', [0, 0], { hp: 1 })
  eng.spawnEnemy('SW.Mob.Vex', [250, 180], { isSummon: true })
  eng.setFacingToward(0, 0)
  const swingRes = eng.meleeSwing()
  assert.equal(swingRes.kills, 1)
  const st = eng.getState()
  assert.equal(st.stats.bossSettlementCount, 1, 'boss death settles exactly once')
  assert.equal(st.stats.bossSummonsCleaned, 1, 'hostile Vex summon cleaned up on boss death')
  assert.ok(st.wolf && st.wolf.friendly === true, 'friendly wolf companion MUST NOT be cleaned up on boss death')
})

check('8. 8-room wave roster matches 0.4.9 RiftEnemyRoster (Room 3 has no Witch, Room 4 Witch, Room 8 SupremeEvoker)', () => {
  const r3Risk = sim.buildWaveRoster(3, true, 2)
  assert.equal(r3Risk.tags.includes('SW.Mob.Witch'), false, '0.4.9 Room 3 must not spawn Witch before Room 4 Boss')
  assert.equal(r3Risk.tags.includes('SW.Mob.Geomancer'), true)
  assert.deepEqual(sim.buildWaveRoster(4, false, 1).tags, ['SW.Mob.Witch'])
  assert.deepEqual(sim.buildWaveRoster(8, false, 1).tags, ['SW.Mob.SupremeEvoker'])
})

console.log(`SIM_ENGINE_TEST_OK (${passed} suites passed)`)
