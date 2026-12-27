#!/usr/bin/env node
// Automated verification for 053 Forest Theme Room & 054 Jungle Theme Room.
// Validates: 1.2.2.0 catalog asset authenticity, scenario legality, 052 100cm/65cm passability,
// dual-route independence, LOS cover & open ranged lanes, 049 manual-lock preservation, and live sim combat.
import assert from 'node:assert/strict'
import { createRequire } from 'node:module'

const require = createRequire(import.meta.url)
const themes = require('./theme-rooms.js')
const runner = require('./runner.js')
const sim = require('./sim-engine.js')
const combat = require('./combat-rules.js')
const palette = require('./asset-palette.js')
const blockEditor = require('./map-roundtrip.js')

const assetMap = new Map(palette.items.map(a => [a.id, a]))

let passed = 0
function check(name, fn) {
  fn()
  passed++
  console.log('PASS:', name)
}

check('053/054 all theme room asset IDs exist in 1.2.2.0 catalog and are placeable', () => {
  for (const room of themes.ROOMS) {
    assert.ok(room.editorLayout.blocks.length >= 16, `${room.id} has rich block composition`)
    for (const blk of room.editorLayout.blocks) {
      const entry = assetMap.get(blk.assetId)
      assert.ok(entry, `${room.id} asset must exist in 1.2.2.0 catalog: ${blk.assetId}`)
      assert.equal(entry.placement, '可放置', `${room.id} asset must be placeable: ${blk.assetId}`)
    }
  }
})

check('053 Forest: valid scenario, open central combat clearing, landmark guidance & A* passability', () => {
  const forest = themes.FOREST_ROOM
  const sc = forest.scenario
  assert.equal(runner.validateScenario(sc).ok, true)

  // Entry to exit walkable under 052 standard (100cm grid, 65cm clearance)
  const grid = sim.buildNavGrid(sc.map.size, sc.map.cover, 100, 65)
  const path = sim.findPath(grid, sc.hero.pos, sc.map.exit, sc.map.cover)
  assert.equal(path.ok, true, 'forest entry -> exit must be traversable')

  // Direct center sightline from entry landmark to exit landmark is unobstructed
  assert.equal(sim.hasLineOfSight(sc.hero.pos[0], sc.hero.pos[1], sc.map.exit[0], sc.map.exit[1], sc.map.cover, 10), true)

  // Central combat clearing [-400..400, -350..350] must have 100% open walkable cells
  let totalCenter = 0
  let freeCenter = 0
  for (let x = -400; x <= 400; x += 100) {
    for (let y = -300; y <= 300; y += 100) {
      totalCenter++
      if (sim.isPointFree(x, y, sc.map.size, sc.map.cover, 65)) freeCenter++
    }
  }
  assert.equal(freeCenter, totalCenter, 'central combat clearing must remain unobstructed by trees/boulders')

  // Manual lock preservation across AI regen merge (049 integration)
  const ed = blockEditor.createBlockEditor(forest.editorLayout)
  const lockedBefore = ed.getState().blocks.filter(b => b.locked).map(b => b.blockId).sort()
  assert.ok(lockedBefore.length >= 6, 'forest landmarks must be locked')
  const prop = ed.buildForestRegenProposal(1)
  assert.equal(ed.previewAiUpdate('森林外围重生成', prop).ok, true)
  assert.equal(ed.applyAiUpdate().ok, true)
  const lockedAfter = ed.getState().blocks.filter(b => b.locked).map(b => b.blockId).sort()
  assert.deepEqual(lockedAfter, lockedBefore, 'all locked forest landmarks preserved after AI merge')

  // Simulated combat wave completes cleanly with valid spawns
  const eng = sim.createCombatEngine({ size: sc.map.size, cover: sc.map.cover, heroPos: sc.hero.pos, combatRules: combat, roomSlot: 2 })
  const wave = eng.spawnWave(2, false, 1)
  assert.ok(wave.count >= 3)
  for (let i = 0; i < 60; i++) eng.step(0.05)
  const st = eng.getState()
  for (const e of st.enemies) {
    assert.equal(Math.abs(e.pos[0]) < sc.map.size[0] / 2, true, 'enemy remains in bounds')
    assert.equal(Math.abs(e.pos[1]) < sc.map.size[1] / 2, true, 'enemy remains in bounds')
  }
})

check('054 Jungle: >=2 independent engagement routes, north ranged LOS, south melee cover & AI merge', () => {
  const jungle = themes.JUNGLE_ROOM
  const sc = jungle.scenario
  assert.equal(runner.validateScenario(sc).ok, true)

  // Prove Route 1 (North wide lane): seal entire South half (y > 200) -> still navigable via North!
  const sealSouth = sc.map.cover.concat([[0, 1000, 300, 1600, 460]])
  const gridNorthOnly = sim.buildNavGrid(sc.map.size, sealSouth, 100, 65)
  const northPath = sim.findPath(gridNorthOnly, sc.hero.pos, sc.map.exit, sealSouth)
  assert.equal(northPath.ok, true, 'North route must independently connect entry to exit')
  assert.ok(northPath.waypoints.some(p => p[1] < -500), 'North path actually routes through north corridor')

  // Prove Route 2 (South flanking lane): seal entire North half (y < -200) -> still navigable via South!
  const sealNorth = sc.map.cover.concat([[0, -1000, 300, 1600, 460]])
  const gridSouthOnly = sim.buildNavGrid(sc.map.size, sealNorth, 100, 65)
  const southPath = sim.findPath(gridSouthOnly, sc.hero.pos, sc.map.exit, sealNorth)
  assert.equal(southPath.ok, true, 'South route must independently connect entry to exit')
  assert.ok(southPath.waypoints.some(p => p[1] > 500), 'South path actually routes through south flanking lane')

  // Prove tactical contrast: North corridor gives clean ranged LOS, Center Ruin breaks direct LOS
  assert.equal(sim.hasLineOfSight(-1400, -1050, 1400, -1050, sc.map.cover, 10), true, 'north corridor must have clear ranged LOS')
  assert.equal(sim.hasLineOfSight(-900, 0, 900, 0, sc.map.cover, 10), false, 'central ruin must block straight-through fire')

  // Simulated melee enemy detours around central jungle ruin
  const eng = sim.createCombatEngine({ size: sc.map.size, cover: sc.map.cover, heroPos: [-700, 0], combatRules: combat })
  eng.spawnEnemy('SW.Mob.Vindicator', [700, 0])
  for (let i = 0; i < 160; i++) eng.step(0.05)
  const vind = eng.getState().enemies[0]
  assert.ok(Math.hypot(vind.pos[0] - (-700), vind.pos[1]) < 240, 'melee vindicator detours around central jungle ruin')

  // Locked jungle core altar & lane cover survive AI merge
  const ed = blockEditor.createBlockEditor(jungle.editorLayout)
  const lockedBefore = ed.getState().blocks.filter(b => b.locked).map(b => b.blockId).sort()
  assert.ok(lockedBefore.length >= 8)
  ed.previewAiUpdate('丛林外围补绿', [{
    gx: 0, gy: 0, layer: 1, rotation: 0,
    assetId: 'mcd2:asset:/Game/Spicewood/Art/Environment/LushT1/Nature/Foliage/SM_LushBushFlowers',
    label: 'AI 尝试覆盖祭坛', biome: 'jungle', kind: 'decor', color: '#52b87c'
  }, {
    gx: -8, gy: 5, layer: 1, rotation: 0,
    assetId: 'mcd2:asset:/Game/Spicewood/Art/Environment/LushT1/Nature/Foliage/SM_LushCaves_MedPink_A',
    label: 'AI 新增花丛', biome: 'jungle', kind: 'decor', color: '#d678a3'
  }])
  const applied = ed.applyAiUpdate()
  assert.equal(applied.ok, true)
  assert.ok(applied.summary.preservedConflicts >= 1, 'locked altar conflict must be preserved')
  assert.deepEqual(ed.getState().blocks.filter(b => b.locked).map(b => b.blockId).sort(), lockedBefore)
})

console.log(`THEME_ROOMS_CHECK_OK (${passed} suites passed)`)
