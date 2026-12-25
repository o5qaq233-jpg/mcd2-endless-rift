// Run the HTML's scripts with a simulated document. No browser, game or user input.
const fs=require('node:fs'), vm=require('node:vm'), assert=require('node:assert/strict')
const file=n=>fs.readFileSync(__dirname+'/'+n,'utf8')
const els={},fake={document:{getElementById:id=>els[id]},performance,requestAnimationFrame:fn=>fake.render=fn}
const html=file('index.html')
for(let [,id] of html.matchAll(/id="(\w+)"/g))els[id]={}
els.view.getContext=()=>({setTransform(){},fillRect(){},arc(){},beginPath(){},fill(){}})
vm.createContext(fake)
for(const [,src,inline] of html.matchAll(/<script(?: src="([^"]+)")?>([\s\S]*?)<\/script>/g)){
  if(src)assert.ok(['scene.js','runner.js'].includes(src))
  vm.runInContext(src?file(src):inline,fake,{timeout:2000})
}
assert.ok(fake.render)
fake.render(100)
const before=els.pos.textContent
fake.onkeydown({code:'KeyD'});fake.render(140)
assert.notEqual(before,els.pos.textContent)
fake.onkeyup({code:'KeyD'})
els.wall.oninput({target:{value:220}})
els.hp.oninput({target:{value:12}})
fake.render(160)
assert.equal(els.h.value,12)
assert.ok(els.y.value.startsWith('220'))
fake.onkeydown({code:'KeyR'});fake.render(205)
assert.equal(els.pos.textContent,before)
assert.equal(els.h.value,1)
console.log('LAB_VIEW_LOGIC_OK')
