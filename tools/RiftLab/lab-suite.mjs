#!/usr/bin/env node
// Comprehensive automated regression suite covering 017, 018, 019, 020, 022, 024, 048, 049, 051.
import assert from 'node:assert/strict'
import { readFileSync, writeFileSync } from 'node:fs'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'
import { createRequire } from 'node:module'
import { startLabServer, validateJsSource } from './server.mjs'

const require = createRequire(import.meta.url)
const dir = dirname(fileURLToPath(import.meta.url))
const runner = require('./runner.js')
const combat = require('./combat-rules.js')
const director = require('./director.js')
const blockEditor = require('./map-roundtrip.js')
const palette = require('./asset-palette.js')

const scene = JSON.parse(readFileSync(join(dir, 'scene.json'), 'utf8'))
const scenariosRaw = JSON.parse(readFileSync(join(dir, 'scenarios.json'), 'utf8'))

let passed = 0
function check(name, fn) {
  fn()
  passed++
  console.log('PASS:', name)
}

// --- 017: Room collision, facing, reset, invalid map diagnostics ---
check('017 valid scenario, wall collision, facing update & reset', () => {
  const s = runner.createLabSession(scene, combat)
  const startPos = s.getSnapshot().hero.pos.slice()
  // Walk hard left into wall (-1800)
  for (let i = 0; i < 60; i++) s.move(-1, 0, 0.05)
  const afterWall = s.getSnapshot().hero.pos
  assert.ok(afterWall[0] > -1751 && afterWall[0] <= -1730, 'must stop inside left wall boundary (-1750): ' + afterWall[0])
  assert.ok(Math.abs(Math.abs(s.getSnapshot().hero.facingRad) - Math.PI) < 0.01, 'facing must update to west')
  // Reset restores spawn point
  s.resetToStart()
  assert.deepEqual(s.getSnapshot().hero.pos, startPos)
  // Bad maps produce readable Chinese error
  assert.equal(runner.validateScenario({ version: 2, map: { version: 1 } }).ok, false)
  assert.match(runner.validateScenario({ version: 2, map: { version: 1 } }).error, /不支持的场景版本/)
  const blockedSpawn = JSON.parse(JSON.stringify(scene))
  blockedSpawn.hero.pos = [700, 0] // inside cover[2]
  const bad = runner.validateScenario(blockedSpawn)
  assert.equal(bad.ok, false)
  assert.match(bad.error, /出生点.*受阻/)
})

// --- 018: 1 HP boss, whiff no damage, hit single settlement, reset replay ---
check('018 1 HP boss whiff / single-hit kill / repeat-swing guard / reset', () => {
  const lib = director.loadScenarios(scenariosRaw)
  const bossEntry = lib.valid.find(x => x.id === 'boss-last-hit')
  assert.ok(bossEntry, 'boss-last-hit preset must exist')
  const s = runner.createLabSession(bossEntry.scenario, combat)
  assert.equal(s.getSnapshot().target.hp, 1)

  // Turn away (west) -> whiff deals 0 damage
  s.setFacingToward(-1500, 0)
  const whiff = s.swing(1000)
  assert.equal(whiff.hit, false)
  assert.equal(s.getSnapshot().target.hp, 1)
  assert.equal(s.getSnapshot().target.settlementCount, 0)

  // Turn toward boss (east) -> single kill + single settlement
  s.setFacingToward(0, 0)
  const kill = s.swing(2000)
  assert.equal(kill.hit, true)
  assert.equal(kill.killed, true)
  assert.equal(s.getSnapshot().target.hp, 0)
  assert.equal(s.getSnapshot().target.dead, true)
  assert.equal(s.getSnapshot().target.settlementCount, 1)

  // Continuous follow-up swings never settle twice
  const extra1 = s.swing(3000)
  const extra2 = s.swing(4000)
  assert.equal(extra1.reason, 'already-dead')
  assert.equal(extra2.reason, 'already-dead')
  assert.equal(s.getSnapshot().target.settlementCount, 1)

  // Reset immediately restores 1 HP & clears dead/settlement
  s.resetToStart()
  assert.equal(s.getSnapshot().target.hp, 1)
  assert.equal(s.getSnapshot().target.dead, false)
  assert.equal(s.getSnapshot().target.settlementCount, 0)
  const replayKill = s.swing(5000)
  assert.equal(replayKill.killed, true)
  assert.equal(s.getSnapshot().target.settlementCount, 1)
})

// --- 019: Live wall/HP/damage update, invalid rejection, safe hero ejection ---
check('019 live data update, version bump, invalid input fallback & safe hero ejection', () => {
  const s = runner.createLabSession(scene, combat)
  const v0 = s.getSnapshot().appliedVersion
  // Move hero near cover[2] area (700, 350)
  s.room.s.hero.pos = [700, 350]
  // Move cover[2] directly onto hero (700, 350) -> hero safely ejected without crashing or trapping
  const moveWall = s.updateCover(2, { 1: 350 })
  assert.equal(moveWall.ok, true)
  assert.equal(moveWall.ejected, true)
  assert.equal(s.room.free(s.room.s.hero.pos), true)
  assert.ok(s.getSnapshot().appliedVersion > v0)

  // Invalid HP / damage rejected without mutating state
  assert.equal(s.updateTargetHp(-10).ok, false)
  assert.equal(s.updateDamage(0).ok, false)
  assert.equal(s.updateWeapon('non-existent').ok, false)

  // Live HP + damage update applies on very next swing while preserving hero pos
  s.room.s.hero.pos = [-180, 0]
  s.setFacingToward(0, 0)
  assert.equal(s.updateTargetHp(100).ok, true)
  assert.equal(s.updateDamage(37).ok, true)
  const hit = s.swing(1000)
  assert.equal(hit.damage, 37)
  assert.equal(s.getSnapshot().target.hp, 63)
  assert.deepEqual(s.getSnapshot().hero.pos, [-180, 0], 'unrelated hero position preserved')
})

// --- 020: Hot-reload rules restores clean starting state & rejects syntax errors ---
check('020 hot reload rules restores start state and preserves last good on compile error', () => {
  const lib = director.loadScenarios(scenariosRaw)
  const bossEntry = lib.valid.find(x => x.id === 'boss-last-hit')
  const s = runner.createLabSession(bossEntry.scenario, combat)
  // Kill boss first
  assert.equal(s.swing(1000).killed, true)
  assert.equal(s.getSnapshot().target.dead, true)

  // Reload updated rules -> auto-resets seed/pos/weapon/1 HP and clears dead state
  const customRules = { ...combat, RULES_VERSION: 'combat-rules-1.1-hot' }
  const r = s.hotReloadRules(customRules)
  assert.equal(r.ok, true)
  const snap = s.getSnapshot()
  assert.equal(snap.target.dead, false)
  assert.equal(snap.target.hp, 1)
  assert.equal(snap.target.settlementCount, 0)
  assert.equal(snap.seed, bossEntry.scenario.seed)
  assert.deepEqual(snap.hero.pos, bossEntry.scenario.hero.pos)

  // Broken module syntax check rejected cleanly
  const badSyntax = validateJsSource('combat-rules.js', 'function broken( {')
  assert.equal(badSyntax.ok, false)
  assert.match(badSyntax.error, /语法或编译错误/)
  assert.equal(s.hotReloadRules({}).ok, false)
})

// --- 022: AI Test Directive valid/invalid & deterministic rebuild ---
check('022 AI directive builds exact state and rejects out-of-range / invalid IDs', () => {
  const okRes = director.buildScenarioFromDirective(scene, {
    roomId: 'R8-FinalRift',
    weapon: 'heavy-hammer',
    bossName: '终局残血首领',
    bossHp: 1,
    damage: 55,
    heroPos: [-220, 0],
    targetPos: [0, 0],
    seed: 9001
  })
  assert.equal(okRes.ok, true)
  assert.equal(okRes.scenario.map.id, 'R8-FinalRift')
  assert.equal(okRes.scenario.hero.weapon, 'heavy-hammer')
  assert.equal(okRes.scenario.target.hp, 1)
  assert.equal(okRes.scenario.seed, 9001)

  assert.equal(director.buildScenarioFromDirective(scene, { roomId: 'R99' }).ok, false)
  assert.equal(director.buildScenarioFromDirective(scene, { weapon: 'ghost-blade' }).ok, false)
  assert.equal(director.buildScenarioFromDirective(scene, { bossHp: -1 }).ok, false)
  assert.equal(director.buildScenarioFromDirective(scene, { heroPos: [99999, 0] }).ok, false)
})

// --- 024: Scenario library >=3 presets & broken scenario skipped individually ---
check('024 scenario library has >=3 presets and skips corrupted entries cleanly', () => {
  const lib = director.loadScenarios(scenariosRaw)
  assert.ok(lib.valid.length >= 3)
  assert.equal(lib.skipped.length, 0)
  assert.ok(lib.valid.some(x => x.id === 'boss-last-hit'))
  assert.ok(lib.valid.some(x => x.id === 'wall-hug-slide'))
  assert.ok(lib.valid.some(x => x.id === 'weapon-damage-compare'))

  const withBroken = {
    schemaVersion: 1,
    scenarios: [
      ...scenariosRaw.scenarios,
      { id: 'corrupt-one', title: '损坏测试', precondition: 'a', actions: 'b', expected: 'c', scenario: { version: 99 } }
    ]
  }
  const mixed = director.loadScenarios(withBroken)
  assert.equal(mixed.valid.length, lib.valid.length)
  assert.equal(mixed.skipped.length, 1)
  assert.equal(mixed.skipped[0].id, 'corrupt-one')
})

// --- 048: Grid place, delete layer-isolated, rotate, undo/redo, save/reload & play collision ---
check('048 3D block place/delete/rotate, layer isolation, undo/redo & save roundtrip', () => {
  const ed = blockEditor.createBlockEditor()
  const stone = palette.items.find(a => a.biome === 'forest' && a.kind === 'block' && a.placement === '可放置' && a.aliases.includes('石墙'))
  assert.ok(stone, 'forest stone wall block found')

  assert.equal(ed.placeBlock({ gx: 2, gy: 1, layer: 0, rotation: 90, asset: stone }).ok, true)
  assert.equal(ed.placeBlock({ gx: 2, gy: 1, layer: 1, rotation: 180, asset: stone }).ok, true)
  // Deleting layer 1 must NOT touch layer 0
  assert.equal(ed.removeBlock(2, 1, 1).ok, true)
  assert.equal(ed.getState().blocks.length, 1)
  assert.equal(ed.getState().blocks[0].layer, 0)
  assert.equal(ed.getState().blocks[0].rotation, 90)

  // Undo restores layer 1 block with exact rotation 180
  assert.equal(ed.undo().ok, true)
  assert.equal(ed.getState().blocks.length, 2)
  assert.equal(ed.getState().blocks.find(b => b.layer === 1).rotation, 180)
  // Redo deletes layer 1 again
  assert.equal(ed.redo().ok, true)
  assert.equal(ed.getState().blocks.length, 1)

  // Save & reload into fresh editor instance
  const saved = JSON.parse(JSON.stringify(ed.getState()))
  const ed2 = blockEditor.createBlockEditor(saved)
  assert.deepEqual(ed2.getState().blocks, saved.blocks)
  // Collision box exported for play mode
  assert.equal(ed2.toCollisionBoxes().length, 1)
})

// --- 049: Manual bridge locked -> AI forest regen preview / cancel / apply / undo ---
check('049 manual bridge lock preserved across AI regen preview, cancel, apply, undo & reload', () => {
  const ed = blockEditor.createBlockEditor()
  ed.seedBridgeDemo()
  const before = JSON.stringify(ed.getState())
  const lockedBridgeIds = ed.getState().blocks.filter(b => b.locked).map(b => b.blockId).sort()
  assert.equal(lockedBridgeIds.length, 5)

  // Preview AI update (includes cell [0,0] which collides with locked bridge)
  const proposal = ed.buildForestRegenProposal(1)
  const prev = ed.previewAiUpdate('森林重生成测试', proposal)
  assert.equal(prev.ok, true)
  assert.ok(prev.diff.added.length > 0)
  assert.ok(prev.diff.removed.length > 0)
  assert.ok(prev.diff.conflicts.length >= 1, 'locked bridge conflict must be flagged')

  // Cancel has ZERO side effects
  ed.cancelAiUpdate()
  assert.equal(JSON.stringify(ed.getState()), before)

  // Preview again & apply -> bridge 100% preserved, surrounding forest updated
  ed.previewAiUpdate('森林重生成测试', proposal)
  const applied = ed.applyAiUpdate()
  assert.equal(applied.ok, true)
  assert.ok(applied.summary.preservedConflicts >= 1)
  const afterBridge = ed.getState().blocks.filter(b => b.locked).map(b => b.blockId).sort()
  assert.deepEqual(afterBridge, lockedBridgeIds, 'all 5 locked bridge blocks preserved with same IDs')

  // Save & reload preserves bridge identically
  const reloaded = blockEditor.createBlockEditor(JSON.parse(JSON.stringify(ed.getState())))
  assert.deepEqual(reloaded.getState().blocks.filter(b => b.locked).map(b => b.blockId).sort(), lockedBridgeIds)

  // Apply is fully undoable
  assert.equal(ed.undo().ok, true)
  assert.equal(JSON.stringify(ed.getState()), before)
})

// --- 051: Chinese asset palette, biome/alias lookup & unavailable block guard ---
check('051 Chinese asset palette lookup without English & unavailable asset placement blocked', () => {
  assert.equal(palette.total, 2477)
  const forestWalls = palette.items.filter(a => a.biome === 'forest' && (a.cnName.includes('石墙') || a.aliases.includes('石墙')))
  assert.ok(forestWalls.length > 0, 'forest Chinese stone wall assets found without English')
  const jungleVines = palette.items.filter(a => a.biome === 'jungle' && a.aliases.includes('丛林'))
  assert.ok(jungleVines.length > 0, 'jungle assets found by Chinese biome label')

  // Unavailable assets (missing primary uasset) MUST be rejected by block editor
  const unavailable = palette.items.filter(a => a.placement === '不可用')
  assert.equal(unavailable.length, 2, '2 orphan .ubulk SM_Campfire items marked unavailable')
  const ed = blockEditor.createBlockEditor()
  const blocked = ed.placeBlock({ gx: 0, gy: 0, layer: 0, asset: unavailable[0] })
  assert.equal(blocked.ok, false)
  assert.match(blocked.error, /不可用/)
  assert.equal(ed.getState().blocks.length, 0)
})

// --- Live HTTP Server integration test (020 + 022 + 048) ---
const srv = await startLabServer({ port: 0, enableWatch: false })
try {
  const health = await (await fetch(srv.url + '/api/health')).json()
  assert.equal(health.ok, true)

  // 022 HTTP POST directive valid & invalid
  const postOk = await fetch(srv.url + '/api/directive', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ roomId: 'R4-MidBoss', weapon: 'training-axe', bossHp: 1, seed: 4040 })
  })
  assert.equal(postOk.status, 200)
  const postBad = await fetch(srv.url + '/api/directive', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ weapon: 'invalid-weapon' })
  })
  assert.equal(postBad.status, 400)

  // 020 triggerCheck with valid file increments revision
  const rev0 = srv.getRevision()
  srv.triggerCheck('combat-rules.js')
  assert.equal(srv.getRevision(), rev0 + 1)

  // 020 simulate syntax error in combat-rules.js -> server serves last-known-good & records error, then restore
  const origRules = readFileSync(join(dir, 'combat-rules.js'), 'utf8')
  try {
    writeFileSync(join(dir, 'combat-rules.js'), 'function brokenSyntax( {', 'utf8')
    srv.triggerCheck('combat-rules.js')
    assert.ok(srv.getLastError(), 'server captured syntax error')
    const fallbackResp = await fetch(srv.url + '/combat-rules.js')
    assert.equal(fallbackResp.headers.get('x-riftlab-fallback'), 'last-good')
    assert.equal(await fallbackResp.text(), origRules)
  } finally {
    writeFileSync(join(dir, 'combat-rules.js'), origRules, 'utf8')
    srv.triggerCheck('combat-rules.js')
  }
  assert.equal(srv.getLastError(), null)
  passed++
  console.log('PASS: 020/022 local server hot-reload fallback & HTTP directive API')
} finally {
  await srv.close()
}

console.log(`RIFTLAB_FULL_SUITE_OK (${passed} suites passed)`)
