#!/usr/bin/env node
// 017 / 018 / 019 / 020 / 022 / 048 local standalone RiftLab server with hot-reload & validation.
// Zero external dependencies (Node 18+/24 built-ins only). Never touches MCD2 game process or saves.
import http from 'node:http'
import { readFileSync, writeFileSync, existsSync, watch } from 'node:fs'
import { dirname, join, extname } from 'node:path'
import { fileURLToPath } from 'node:url'
import vm from 'node:vm'
import { createRequire } from 'node:module'

const require = createRequire(import.meta.url)
const director = require('./director.js')
const dir = dirname(fileURLToPath(import.meta.url))
const layoutFile = join(dir, 'editor-layout.json')

const MIME = {
  '.html': 'text/html; charset=utf-8',
  '.js': 'application/javascript; charset=utf-8',
  '.json': 'application/json; charset=utf-8',
  '.css': 'text/css; charset=utf-8',
  '.svg': 'image/svg+xml'
}

export function validateJsSource(filename, code) {
  try {
    new vm.Script(code, { filename })
    if (filename === 'combat-rules.js') {
      const sandbox = { module: { exports: {} }, exports: {} }
      vm.runInNewContext(code, sandbox, { filename, timeout: 1000 })
      const exp = sandbox.module.exports
      if (!exp || typeof exp.evaluateSwing !== 'function' || !exp.WEAPONS) {
        return { ok: false, error: 'combat-rules.js 必须导出 evaluateSwing 与 WEAPONS' }
      }
    }
    return { ok: true, error: null }
  } catch (err) {
    return { ok: false, error: `${filename} 语法或编译错误：${err.message}` }
  }
}

export function startLabServer({ port = 4177, host = '127.0.0.1', enableWatch = true } = {}) {
  const sseClients = new Set()
  const lastGoodCache = new Map()
  let rulesRevision = 1
  let latestDirective = null
  let lastError = null

  function loadInitialCache(name) {
    const code = readFileSync(join(dir, name), 'utf8')
    const check = validateJsSource(name, code)
    if (check.ok) lastGoodCache.set(name, code)
  }
  loadInitialCache('combat-rules.js')
  loadInitialCache('runner.js')

  function broadcast(eventName, payload) {
    const line = `event: ${eventName}\ndata: ${JSON.stringify(payload)}\n\n`
    for (const res of sseClients) {
      try { res.write(line) } catch { sseClients.delete(res) }
    }
  }

  function handleWatchedChange(filename) {
    if (!['combat-rules.js', 'runner.js', 'scene.json', 'scenarios.json'].includes(filename)) return
    const full = join(dir, filename)
    if (!existsSync(full)) return
    let raw
    try { raw = readFileSync(full, 'utf8') } catch { return }

    if (filename.endsWith('.js')) {
      const check = validateJsSource(filename, raw)
      if (!check.ok) {
        lastError = { file: filename, error: check.error, at: Date.now() }
        broadcast('reload-error', { ...lastError, preservedRevision: rulesRevision })
        return
      }
      lastGoodCache.set(filename, raw)
      lastError = null
      rulesRevision++
      broadcast('rules-reloaded', { file: filename, revision: rulesRevision, at: Date.now() })
    } else if (filename.endsWith('.json')) {
      try {
        JSON.parse(raw)
        lastError = null
        rulesRevision++
        broadcast('data-reloaded', { file: filename, revision: rulesRevision, at: Date.now() })
      } catch (err) {
        lastError = { file: filename, error: `${filename} JSON 解析失败：${err.message}`, at: Date.now() }
        broadcast('reload-error', { ...lastError, preservedRevision: rulesRevision })
      }
    }
  }

  let watcher = null
  let debounceTimer = null
  if (enableWatch) {
    watcher = watch(dir, (_, fname) => {
      if (!fname) return
      clearTimeout(debounceTimer)
      debounceTimer = setTimeout(() => handleWatchedChange(String(fname)), 120)
    })
  }

  const server = http.createServer((req, res) => {
    const u = new URL(req.url, `http://${host}`)

    if (u.pathname === '/events') {
      res.writeHead(200, {
        'Content-Type': 'text/event-stream; charset=utf-8',
        'Cache-Control': 'no-cache',
        Connection: 'keep-alive'
      })
      res.write(`event: connected\ndata: ${JSON.stringify({ revision: rulesRevision, lastError, latestDirective })}\n\n`)
      sseClients.add(res)
      req.on('close', () => sseClients.delete(res))
      return
    }

    if (u.pathname === '/api/health') {
      res.writeHead(200, { 'Content-Type': MIME['.json'] })
      res.end(JSON.stringify({ ok: true, revision: rulesRevision, lastError }))
      return
    }

    if (u.pathname === '/api/directive' && req.method === 'POST') {
      let body = ''
      req.on('data', chunk => { body += chunk })
      req.on('end', () => {
        try {
          const parsed = JSON.parse(body || '{}')
          const base = JSON.parse(readFileSync(join(dir, 'scene.json'), 'utf8'))
          const built = director.buildScenarioFromDirective(base, parsed)
          if (!built.ok) {
            res.writeHead(400, { 'Content-Type': MIME['.json'] })
            res.end(JSON.stringify(built))
            return
          }
          latestDirective = { directive: parsed, ...built, at: Date.now() }
          broadcast('directive', latestDirective)
          res.writeHead(200, { 'Content-Type': MIME['.json'] })
          res.end(JSON.stringify({ ok: true, summary: built.summary, mode: built.mode }))
        } catch (err) {
          res.writeHead(400, { 'Content-Type': MIME['.json'] })
          res.end(JSON.stringify({ ok: false, error: '指令 JSON 无法解析：' + err.message }))
        }
      })
      return
    }

    if (u.pathname === '/api/layout' && req.method === 'GET') {
      res.writeHead(200, { 'Content-Type': MIME['.json'] })
      if (existsSync(layoutFile)) res.end(readFileSync(layoutFile, 'utf8'))
      else res.end(JSON.stringify({ ok: true, empty: true, blocks: [] }))
      return
    }

    if (u.pathname === '/api/layout' && req.method === 'POST') {
      let body = ''
      req.on('data', chunk => { body += chunk })
      req.on('end', () => {
        try {
          const parsed = JSON.parse(body || '{}')
          if (!Array.isArray(parsed.blocks)) throw Error('缺少 blocks 数组')
          writeFileSync(layoutFile, JSON.stringify(parsed, null, 2) + '\n', 'utf8')
          res.writeHead(200, { 'Content-Type': MIME['.json'] })
          res.end(JSON.stringify({ ok: true, savedBlocks: parsed.blocks.length }))
        } catch (err) {
          res.writeHead(400, { 'Content-Type': MIME['.json'] })
          res.end(JSON.stringify({ ok: false, error: '保存布局失败：' + err.message }))
        }
      })
      return
    }

    // Serve last-known-good JS when a watched file currently has a syntax error (020 safety)
    const rel = u.pathname === '/' ? 'index.html' : u.pathname.replace(/^\/+/, '')
    if (rel.includes('..') || rel.includes('\\')) {
      res.writeHead(403)
      res.end('Forbidden')
      return
    }
    if (lastGoodCache.has(rel) && lastError && lastError.file === rel) {
      res.writeHead(200, {
        'Content-Type': MIME['.js'],
        'Cache-Control': 'no-store',
        'X-RiftLab-Fallback': 'last-good'
      })
      res.end(lastGoodCache.get(rel))
      return
    }

    const filePath = join(dir, rel)
    if (!existsSync(filePath)) {
      res.writeHead(404)
      res.end('Not found')
      return
    }
    const ext = extname(filePath)
    res.writeHead(200, { 'Content-Type': MIME[ext] || 'application/octet-stream', 'Cache-Control': 'no-store' })
    res.end(readFileSync(filePath))
  })

  return new Promise((resolve, reject) => {
    server.on('error', reject)
    server.listen(port, host, () => {
      const addr = server.address()
      resolve({
        port: addr.port,
        url: `http://${host}:${addr.port}`,
        triggerCheck: handleWatchedChange,
        getRevision: () => rulesRevision,
        getLastError: () => lastError,
        close: () =>
          new Promise(done => {
            if (watcher) watcher.close()
            clearTimeout(debounceTimer)
            for (const c of sseClients) { try { c.end() } catch {} }
            sseClients.clear()
            server.close(() => done())
          })
      })
    })
  })
}

if (process.argv[1] && fileURLToPath(import.meta.url) === process.argv[1]) {
  const portArg = process.argv.indexOf('--port')
  const port = portArg >= 0 ? Number(process.argv[portArg + 1]) : 4177
  const inst = await startLabServer({ port })
  console.log(`RIFTLAB_SERVER_READY ${inst.url}`)
  console.log('按 Ctrl+C 独立关闭试玩服务（不依赖二代游戏或存档）。')
}
