#!/usr/bin/env node
// 022 CLI helper: validate or dispatch an AI test directive to a running RiftLab local server.
// Strictly operates only on the standalone RiftLab sandbox (never touches MCD2 game or saves).
import { readFileSync } from 'node:fs'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'
import { createRequire } from 'node:module'

const require = createRequire(import.meta.url)
const director = require('./director.js')
const dir = dirname(fileURLToPath(import.meta.url))
const base = JSON.parse(readFileSync(join(dir, 'scene.json'), 'utf8'))

function parseArgs(argv) {
  const out = { send: false, url: 'http://127.0.0.1:4177', directive: {} }
  for (let i = 0; i < argv.length; i++) {
    const a = argv[i]
    if (a === '--send') out.send = true
    else if (a === '--url') out.url = argv[++i]
    else if (a === '--json') Object.assign(out.directive, JSON.parse(argv[++i]))
    else if (a === '--room') out.directive.roomId = argv[++i]
    else if (a === '--weapon') out.directive.weapon = argv[++i]
    else if (a === '--boss') out.directive.bossName = argv[++i]
    else if (a === '--boss-hp') out.directive.bossHp = Number(argv[++i])
    else if (a === '--damage') out.directive.damage = Number(argv[++i])
    else if (a === '--seed') out.directive.seed = Number(argv[++i])
    else if (a === '--hero-pos') out.directive.heroPos = argv[++i].split(',').map(Number)
    else if (a === '--target-pos') out.directive.targetPos = argv[++i].split(',').map(Number)
    else if (a === '--mode') out.directive.mode = argv[++i]
  }
  return out
}

const args = parseArgs(process.argv.slice(2))
const res = director.buildScenarioFromDirective(base, args.directive)
if (!res.ok) {
  console.error('DIRECTIVE_INVALID:', res.error)
  process.exit(1)
}
console.log('DIRECTIVE_VALID:', res.summary)

if (args.send) {
  const resp = await fetch(args.url + '/api/directive', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(args.directive)
  })
  const payload = await resp.json()
  if (!resp.ok || !payload.ok) {
    console.error('DIRECTIVE_SEND_FAILED:', payload.error || resp.status)
    process.exit(1)
  }
  console.log('DIRECTIVE_SENT_OK:', payload.summary)
}
