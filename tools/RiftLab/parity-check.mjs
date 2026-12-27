#!/usr/bin/env node
// 023 · RiftLab vs MCD2 (0.4.9 Mod Source & Live Telemetry) Automated Parity Checker.
// Categorizes every item strictly into: 共用逻辑 | 校准模拟 | 存在偏差 | 缺少证据.
// Includes automated mutation sensitivity checks to prove deliberate value changes are caught.
import assert from 'node:assert/strict'
import { readFileSync, writeFileSync } from 'node:fs'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'
import { createRequire } from 'node:module'

const require = createRequire(import.meta.url)
const dir = dirname(fileURLToPath(import.meta.url))
const repoRoot = join(dir, '..', '..')
const probe049Dir = join(repoRoot, 'probes', 'RiftBossProbe-0.4.9')

const runner = require('./runner.js')
const combat = require('./combat-rules.js')
const sim = require('./sim-engine.js')

function parseSharedRoomCs(csSource) {
  const entryMatch = csSource.match(/EntryX\s*=\s*(-?\d+(?:\.\d+)?)f/)
  const entryX = entryMatch ? Number(entryMatch[1]) : null
  const blocks = []
  const re = /SpawnPlayBlock\([^,]+,\s*[^,]+,\s*(\w+),\s*x\s*\+\s*\((-?\d+(?:\.\d+)?)\),\s*y\s*\+\s*\((-?\d+(?:\.\d+)?)\),\s*z\s*\+\s*(\d+(?:\.\d+)?)\s*\/\s*2\.0,\s*(\d+(?:\.\d+)?),\s*(\d+(?:\.\d+)?),\s*(\d+(?:\.\d+)?)/g
  for (const m of csSource.matchAll(re)) {
    blocks.push({
      mat: m[1],
      cx: Number(m[2]),
      cy: Number(m[3]),
      w: Number(m[5]),
      d: Number(m[6]),
      h: Number(m[7])
    })
  }
  const shardMatch = csSource.match(/return\s+boss\s*\?\s*(\d+)\s*:\s*\(risk\s*\?\s*(\d+)\s*:\s*(\d+)\)/)
  const shards = shardMatch
    ? { boss: Number(shardMatch[1]), risk: Number(shardMatch[2]), normal: Number(shardMatch[3]) }
    : null
  return { entryX, blocks, shards }
}

function parseCardPoolCounts(csSource) {
  const normalBlock = csSource.match(/if\s*\(!boss\)\s*\{([\s\S]*?)\}/)
  const bossBlock = csSource.match(/else\s*\{([\s\S]*?)\}/)
  const normalIds = normalBlock ? [...normalBlock[1].matchAll(/ids\.Add\("([^"]+)"\)/g)].map(m => m[1]) : []
  const bossIds = bossBlock ? [...bossBlock[1].matchAll(/ids\.Add\("([^"]+)"\)/g)].map(m => m[1]) : []
  return { normalIds, bossIds }
}

export function evaluateParity(overrides = {}) {
  const scene = overrides.scene || JSON.parse(readFileSync(join(dir, 'scene.json'), 'utf8'))
  const cardsJson = overrides.cardsJson || JSON.parse(readFileSync(join(dir, 'cards.json'), 'utf8'))
  const sharedCsRaw = overrides.sharedCsRaw || readFileSync(join(probe049Dir, 'RiftSharedRoom.cs'), 'utf8')
  const cardCsRaw = overrides.cardCsRaw || readFileSync(join(probe049Dir, 'RiftCardPool.cs'), 'utf8')
  const rosterCsRaw = overrides.rosterCsRaw || readFileSync(join(probe049Dir, 'RiftEnemyRoster.cs'), 'utf8')
  const bossCsRaw = overrides.bossCsRaw || readFileSync(join(probe049Dir, 'RiftFinalBoss.cs'), 'utf8')
  const activeCombat = overrides.combatRules || combat

  const csRoom = parseSharedRoomCs(sharedCsRaw)
  const csCards = parseCardPoolCounts(cardCsRaw)
  const items = []

  // 1. Shared R1 Room Geometry (Walls + Cover + EntryX)
  const labRoom = runner.createRoom(scene)
  const expectedBlocks = [
    ...labRoom.walls.map(b => ({ cx: b[0], cy: b[1], w: b[2], d: b[3], h: b[4] })),
    ...scene.map.cover.map(b => ({ cx: b[0], cy: b[1], w: b[2], d: b[3], h: b[4] }))
  ]
  let geoDiffs = []
  if (csRoom.entryX !== scene.hero.pos[0]) geoDiffs.push(`EntryX lab=${scene.hero.pos[0]} vs cs=${csRoom.entryX}`)
  if (csRoom.blocks.length !== expectedBlocks.length) {
    geoDiffs.push(`blockCount lab=${expectedBlocks.length} vs cs=${csRoom.blocks.length}`)
  } else {
    for (let i = 0; i < expectedBlocks.length; i++) {
      const a = expectedBlocks[i]
      const b = csRoom.blocks[i]
      if (a.cx !== b.cx || a.cy !== b.cy || a.w !== b.w || a.d !== b.d || a.h !== b.h) {
        geoDiffs.push(`block[${i}] lab=(${a.cx},${a.cy},${a.w}x${a.d}x${a.h}) vs cs=(${b.cx},${b.cy},${b.w}x${b.d}x${b.h})`)
      }
    }
  }
  items.push({
    id: 'P01',
    name: '一号房几何（围墙、掩体、入口坐标）',
    category: geoDiffs.length === 0 ? '共用逻辑' : '存在偏差',
    tolerance: '±0 cm（完全一致）',
    labValue: `EntryX=${scene.hero.pos[0]}, 4墙+3掩体`,
    modValue: `EntryX=${csRoom.entryX}, ${csRoom.blocks.length}块（RiftSharedRoom.cs）`,
    ok: geoDiffs.length === 0,
    detail: geoDiffs.length === 0 ? 'tools/RiftLab/scene.json 与 0.4.9 RiftSharedRoom.cs 逐项零误差一致' : geoDiffs.join('; ')
  })

  // 2. Shared Clear Shard Payouts
  const payoutDiff =
    !csRoom.shards ||
    csRoom.shards.normal !== scene.reward.normal ||
    csRoom.shards.risk !== scene.reward.risk ||
    csRoom.shards.boss !== scene.reward.boss
  items.push({
    id: 'P02',
    name: '清关碎片奖励（普通/风险/首领）',
    category: !payoutDiff ? '共用逻辑' : '存在偏差',
    tolerance: '±0 碎片',
    labValue: `normal=${scene.reward.normal}, risk=${scene.reward.risk}, boss=${scene.reward.boss}`,
    modValue: csRoom.shards ? `normal=${csRoom.shards.normal}, risk=${csRoom.shards.risk}, boss=${csRoom.shards.boss}` : '解析失败',
    ok: !payoutDiff,
    detail: !payoutDiff ? 'RiftLab 与 0.4.9 ClearShards 完全一致' : '碎片结算数值出现漂移'
  })

  // 3. Shared 8-Room Enemy Roster & Boss Assignment
  const r3NoWitchInCs = rosterCsRaw.includes('Removed Witch from normal/risk rooms') && rosterCsRaw.includes('SW.Mob.Geomancer')
  const r4WitchInCs = rosterCsRaw.includes('boss-mid-witch')
  const r8EvokerInCs = rosterCsRaw.includes('boss-final-supreme-evoker') && bossCsRaw.includes('SW.Mob.SupremeEvoker')
  const labR3 = sim.buildWaveRoster(3, true, 2)
  const labR4 = sim.buildWaveRoster(4, false, 1)
  const labR8 = sim.buildWaveRoster(8, false, 1)
  const rosterAligned = r3NoWitchInCs && r4WitchInCs && r8EvokerInCs &&
    !labR3.tags.includes('SW.Mob.Witch') && labR3.tags.includes('SW.Mob.Geomancer') &&
    labR4.tags[0] === 'SW.Mob.Witch' && labR8.tags[0] === 'SW.Mob.SupremeEvoker'
  items.push({
    id: 'P03',
    name: '八房波次敌群与首领编排（R3 无女巫 / R4 女巫 / R8 大唤魔师）',
    category: rosterAligned ? '共用逻辑' : '存在偏差',
    tolerance: '标签集合完全匹配',
    labValue: `R3=${labR3.tags.join(',')}; R4=${labR4.tags[0]}; R8=${labR8.tags[0]}`,
    modValue: '0.4.9 RiftEnemyRoster.cs + RiftFinalBoss.cs',
    ok: rosterAligned,
    detail: rosterAligned ? 'RiftLab 引擎波次编排与 0.4.9 源码规则一致' : '波次标签或首领分配存在偏差'
  })

  // 4. Calibrated Wall Collision Boundary
  const sessWall = runner.createLabSession(scene, activeCombat)
  for (let i = 0; i < 60; i++) sessWall.move(-1, 0, 0.05)
  const stopX = sessWall.getSnapshot().hero.pos[0]
  const expectedMinX = -(scene.map.size[0] / 2) + 50
  const wallErr = Math.abs(stopX - expectedMinX)
  const wallOk = stopX > expectedMinX - 1 && wallErr <= 15
  items.push({
    id: 'P04',
    name: '墙体碰撞边界（西墙防穿墙）',
    category: wallOk ? '校准模拟' : '存在偏差',
    tolerance: '±15 cm（胶囊半径 50cm，不得越界）',
    labValue: `停在 X=${stopX.toFixed(1)} cm`,
    modValue: `理论内沿 X=${expectedMinX} cm（0.4.6 Auto046 围墙净距校准）`,
    ok: wallOk,
    detail: wallOk ? '未穿墙且停在围墙内侧允许容差内' : `西墙停靠坐标异常：${stopX}`
  })

  // 5. Calibrated Cover Blocking (027 R1 East Pillar at 700, 0)
  const centerBlocked = !sim.hasLineOfSight(300, 0, 1100, 0, scene.map.cover, 10)
  const flankOpen = sim.hasLineOfSight(300, 400, 1100, 400, scene.map.cover, 10)
  const coverOk = centerBlocked && flankOpen
  items.push({
    id: 'P05',
    name: '掩体遮挡与绕行通道（R1 东石柱 y=0 阻挡 / y=400 通行）',
    category: coverOk ? '校准模拟' : '存在偏差',
    tolerance: '±16 cm（对齐 046-validation 027 几何样本）',
    labValue: `y=0 拦截=${centerBlocked}, y=400 通行=${flankOpen}`,
    modValue: '046-validation 027: 直射被挡、y=400 通行',
    ok: coverOk,
    detail: coverOk ? '射线与弹道遮挡与 027 离线几何标准一致' : `掩体遮挡行为偏离（centerBlocked=${centerBlocked}, flankOpen=${flankOpen}）`
  })

  // 6. Calibrated Single-Hit Damage & Idempotent Boss Death Settlement
  const bossScenario = JSON.parse(JSON.stringify(scene))
  bossScenario.hero.pos = [-210, 0]
  bossScenario.target.pos = [0, 0]
  bossScenario.target.hp = 1
  const sessBoss = runner.createLabSession(bossScenario, activeCombat)
  sessBoss.setFacingToward(-1500, 0)
  const whiff = sessBoss.swing(1000)
  sessBoss.setFacingToward(0, 0)
  const hit1 = sessBoss.swing(2000)
  const hit2 = sessBoss.swing(3000)
  const snapBoss = sessBoss.getSnapshot()
  const csHasIdempotentLock = bossCsRaw.includes('if (!EncounterActive || SettlementCommitted) return false;')
  const combatOk = !whiff.hit && whiff.damage === 0 && hit1.hit && hit1.damage > 0 && hit1.killed &&
    hit2.reason === 'already-dead' && snapBoss.target.settlementCount === 1 && csHasIdempotentLock
  items.push({
    id: 'P06',
    name: '挥空0伤、命中扣血与 1 HP 首领唯一死亡结算',
    category: combatOk ? '校准模拟' : '存在偏差',
    tolerance: '死亡结算次数误差 ±0 次',
    labValue: `挥空伤=${whiff.damage}, 命中伤=${hit1.damage}, 结算=${snapBoss.target.settlementCount}次`,
    modValue: `0.4.9 RiftFinalBoss SettleBossDeathOnce 幂等锁=${csHasIdempotentLock}`,
    ok: combatOk,
    detail: combatOk ? '挥空、命中扣血、单次结算与连击防重全部通过' : '命中或结算次数偏离预期'
  })

  // 7. Known Drift: Card Pool Version Fork (cards.json 5+5 vs 0.4.9 RiftCardPool.cs 10+8)
  const labNormalCards = cardsJson.filter(c => c.pool === 'normal').length
  const labBossCards = cardsJson.filter(c => c.pool === 'boss').length
  const cardsAligned = labNormalCards === csCards.normalIds.length && labBossCards === csCards.bossIds.length
  items.push({
    id: 'P07',
    name: '三选一卡池数量（cards.json vs 0.4.9 RiftCardPool.cs）',
    category: cardsAligned ? '共用逻辑' : '存在偏差',
    tolerance: '卡池条目完全一致',
    labValue: `普通 ${labNormalCards} 张 / 首领 ${labBossCards} 张（0.4.6 共享基线）`,
    modValue: `普通 ${csCards.normalIds.length} 张 / 首领 ${csCards.bossIds.length} 张（0.4.9 平衡池）`,
    ok: cardsAligned,
    expectedDrift: !cardsAligned,
    detail: cardsAligned
      ? '共享卡池一致'
      : '已知版本偏差：0.4.9 手工扩展为 10+8 平衡卡池，尚未回写 tools/RiftLab/cards.json（需在 032/卡池统一时收敛）'
  })

  // 8. Known Drift: Static Weapon Damage vs Native Power/Enchant Scaling
  items.push({
    id: 'P08',
    name: '武器伤害数值公式（固定表 vs 原版关阶战力缩放）',
    category: '存在偏差',
    tolerance: '结构不同（仅验证命中/扣血链路，不等同实机 DPS）',
    labValue: 'combat-rules.js 固定伤害（战斧 25 / 长剑 18 / 战锤 55）',
    modValue: 'RiftArmory.ComputeBalancedRewardPower + 原版 GAS 属性集',
    ok: false,
    expectedDrift: true,
    detail: '已知机制偏差：独立试玩采用固定数值便于回归，原版伤害随关阶与装备战力动态缩放'
  })

  // 9–11. Missing Live Evidence (NEVER marked consistent without real MCD2 1.2.2.0 live captures!)
  items.push({
    id: 'P09',
    name: '原版怪物 AI 行为树、NavMesh 寻路与 Havok 碰撞胶囊',
    category: '缺少证据',
    tolerance: '待实机采集（需 025/026 二代实机遥测对照）',
    labValue: 'sim-engine.js 100cm 网格 A* + 远程后撤模拟',
    modValue: '1.2.2.0 原生 AIController / Havok（尚未完成同场景实机对照）',
    ok: null,
    detail: '未测原版 AI，严格标为「缺少证据」，不得视为与二代实机一致'
  })
  items.push({
    id: 'P10',
    name: '原版 GAS 技能前摇、受击硬直、翻滚无敌帧与弹道物理',
    category: '缺少证据',
    tolerance: '待实机帧采样（目标容差 ≤±50ms）',
    labValue: 'sim-engine.js 固定冷却与 0.28s 翻滚无敌帧模拟',
    modValue: '1.2.2.0 SpicewoodGAS 原生技能管线（未采样）',
    ok: null,
    detail: '原生 GAS 仅能在《地下城 2》1.2.2.0 实机执行，需玩家测试角色录屏/日志补齐证据'
  })
  items.push({
    id: 'P11',
    name: '角色背包/绿宝石/掉落零污染与回城主世界渲染',
    category: '缺少证据',
    tolerance: '净变化 = 0（必须由真实测试角色验证）',
    labValue: 'RiftLab 零存档接触（不模拟存档读写）',
    modValue: '0.4.9 测试角色实机验收（006/007/008/010/011/015 待试玩）',
    ok: null,
    detail: '独立试玩无法代替真实角色与主世界离场验收'
  })

  const summary = {
    version: '0.4.9 vs RiftLab v2',
    generatedAt: '2026-12-26',
    counts: {
      共用逻辑: items.filter(x => x.category === '共用逻辑').length,
      校准模拟: items.filter(x => x.category === '校准模拟').length,
      存在偏差: items.filter(x => x.category === '存在偏差').length,
      缺少证据: items.filter(x => x.category === '缺少证据').length
    },
    unexpectedFailures: items.filter(x => x.ok === false && !x.expectedDrift).map(x => x.id)
  }
  return { summary, items }
}

// Mutation sensitivity checks (023 AC#3: deliberately mutating one value MUST be caught)
export function runMutationChecks() {
  const baseScene = JSON.parse(readFileSync(join(dir, 'scene.json'), 'utf8'))
  const results = []

  // M1: Mutate R1 cover X by +20cm -> P01 must fail & flip to 存在偏差
  const m1Scene = JSON.parse(JSON.stringify(baseScene))
  m1Scene.map.cover[2][0] += 20
  const m1 = evaluateParity({ scene: m1Scene }).items.find(x => x.id === 'P01')
  assert.equal(m1.ok, false)
  assert.equal(m1.category, '存在偏差')
  results.push({ id: 'M1', target: 'P01', mutation: '东石柱 X 偏移 +20cm', caught: true, message: m1.detail })

  // M2: Mutate normal clear shard 1 -> 9 -> P02 must fail
  const m2Scene = JSON.parse(JSON.stringify(baseScene))
  m2Scene.reward.normal = 9
  const m2 = evaluateParity({ scene: m2Scene }).items.find(x => x.id === 'P02')
  assert.equal(m2.ok, false)
  assert.equal(m2.category, '存在偏差')
  results.push({ id: 'M2', target: 'P02', mutation: '普通房碎片 1 -> 9', caught: true, message: m2.detail })

  // M3: Mutate weapon damage to 0 -> P06 must fail
  const brokenCombat = {
    ...combat,
    evaluateSwing(args) {
      return { ok: true, hit: true, reason: 'hit', dist: 100, damage: 0, nextHp: args.targetHp, killed: false }
    }
  }
  const m3 = evaluateParity({ combatRules: brokenCombat }).items.find(x => x.id === 'P06')
  assert.equal(m3.ok, false)
  assert.equal(m3.category, '存在偏差')
  results.push({ id: 'M3', target: 'P06', mutation: '首领命中扣血篡改为 0', caught: true, message: m3.detail })

  // M4: Shift east pillar away from y=0 -> P05 must detect loss of direct-fire cover blocking
  const m4Scene = JSON.parse(JSON.stringify(baseScene))
  m4Scene.map.cover[2][1] = 800
  const m4 = evaluateParity({ scene: m4Scene }).items.find(x => x.id === 'P05')
  assert.equal(m4.ok, false)
  assert.equal(m4.category, '存在偏差')
  results.push({ id: 'M4', target: 'P05', mutation: '移走东石柱使直射不再受阻', caught: true, message: m4.detail })

  return results
}

if (process.argv[1] && fileURLToPath(import.meta.url) === process.argv[1]) {
  const report = evaluateParity()
  assert.equal(report.summary.unexpectedFailures.length, 0, 'unexpected parity failures: ' + report.summary.unexpectedFailures.join(','))
  assert.ok(report.summary.counts['缺少证据'] >= 3, 'untested native AI/GAS must remain marked 缺少证据')
  const mutations = runMutationChecks()
  assert.equal(mutations.length, 4)

  if (process.argv.includes('--write-browser-data')) {
    const out = `// Auto-generated by tools/RiftLab/parity-check.mjs (023)\nconst RIFT_PARITY_REPORT = ${JSON.stringify({ ...report, mutations }, null, 2)};\nif (typeof module !== 'undefined') module.exports = RIFT_PARITY_REPORT;\n`
    writeFileSync(join(dir, 'parity-report-data.js'), out, 'utf8')
  }

  console.log(JSON.stringify({ ok: true, counts: report.summary.counts, mutationsCaught: mutations.length }))
  console.log('PARITY_CHECK_OK')
}
