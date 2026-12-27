// Run the HTML's scripts with a simulated document. No browser, game or user input.
const fs = require('node:fs')
const vm = require('node:vm')
const assert = require('node:assert/strict')
const file = n => fs.readFileSync(__dirname + '/' + n, 'utf8')

function makeEl() {
  return {
    value: '',
    textContent: '',
    innerHTML: '',
    className: '',
    style: {},
    dataset: {},
    children: [],
    classList: { toggle() {}, add() {}, remove() {} },
    appendChild(c) { this.children.push(c) },
    querySelector() { return makeEl() },
    addEventListener() {}
  }
}

const els = {}
const html = file('index.html')
for (const [, id] of html.matchAll(/id="([\w-]+)"/g)) els[id] = makeEl()
els.view.width = 1100
els.view.height = 820
els.view.getContext = () => ({
  setTransform() {}, fillRect() {}, arc() {}, beginPath() {}, fill() {},
  moveTo() {}, lineTo() {}, closePath() {}, stroke() {}, save() {}, restore() {}, fillText() {}
})

const store = new Map()
const fake = {
  document: {
    getElementById: id => els[id],
    querySelectorAll: () => [],
    createElement: () => makeEl()
  },
  localStorage: {
    getItem: k => (store.has(k) ? store.get(k) : null),
    setItem: (k, v) => store.set(k, String(v))
  },
  performance,
  requestAnimationFrame: fn => { fake.render = fn }
}
fake.globalThis = fake

const allowedScripts = [
  'combat-rules.js', 'runner.js', 'scene.js', 'scenarios-data.js',
  'director.js', 'map-roundtrip.js', 'asset-palette.js',
  'sim-engine.js', 'theme-rooms.js', 'parity-report-data.js'
]

vm.createContext(fake)
for (const [, src, inline] of html.matchAll(/<script(?: src="([^"]+)")?>([\s\S]*?)<\/script>/g)) {
  if (src) assert.ok(allowedScripts.includes(src), 'unexpected script ' + src)
  vm.runInContext(src ? file(src) : inline, fake, { timeout: 3000 })
}

assert.ok(fake.render)
fake.render(100)
const before = els.pos.textContent
fake.onkeydown({ code: 'KeyD' })
fake.render(140)
assert.notEqual(before, els.pos.textContent)
fake.onkeyup({ code: 'KeyD' })

els.wall.oninput({ target: { value: 220 } })
els.hp.oninput({ target: { value: 12 } })
fake.render(160)
assert.equal(els.h.value, 12)
assert.ok(String(els.y.value).startsWith('220'))

fake.onkeydown({ code: 'KeyR' })
fake.render(205)
assert.equal(els.pos.textContent, before)
assert.equal(els.h.value, 1)

// Verify quick 1 HP boss button + swing single-settlement in view
els.quickBossBtn.onclick()
fake.render(300)
assert.equal(els.h.value, 1)
fake.onkeydown({ code: 'Space' })
fake.render(700)
assert.equal(els.h.value, 0)
assert.equal(els.settleBadge.textContent, '结算 1 次')
// Repeat swing must not settle twice
fake.onkeydown({ code: 'Space' })
fake.render(1200)
assert.equal(els.settleBadge.textContent, '结算 1 次')

// Verify 023 parity matrix rendered & 053/054 theme rooms + sim engine v2 mode work cleanly
assert.ok(els.parityMatrix.children.length >= 10, '023 parity matrix populated')
els.loadForestBtn.onclick()
fake.render(1300)
assert.match(els.themeRoomHint.textContent, /053 森林主题房/)
els.loadJungleBtn.onclick()
fake.render(1350)
assert.match(els.themeRoomHint.textContent, /054 丛林主题房/)
els.modeSimBtn.onclick()
fake.render(1400)
assert.match(els.hudPrimary.innerHTML, /实战 v2/)

console.log('LAB_VIEW_LOGIC_OK')
