const {chromium}=require('playwright-core')
const assert=require('node:assert/strict')
const url=require('node:url').pathToFileURL(require('path').resolve('dist/index.html')).href
;(async()=>{
 const browser=await chromium.launch({channel:process.env.BROWSER||'msedge',headless:true})
 try{
 const p=await browser.newPage({viewport:{width:1000,height:640}})
 const errors=[]
 p.on('pageerror',e=>{errors.push(e.message);console.error(e.message)})
 await p.goto(url)
 await p.waitForTimeout(250)
 assert.deepEqual(errors,[])
 for(let i=0;i<8;i++){
  await p.locator('#pets button').nth(i).click()
  assert.equal(await p.locator('#actions canvas').evaluateAll(cs=>cs.filter(c=>c.getContext('2d').getImageData(0,0,c.width,c.height).data.some(v=>v)).length),16)
 }
 await p.click('#prefs')
 await p.screenshot({path:require('path').join(require('os').tmpdir(),'cat-cross.png')})
 await p.goto(url+'?menu')
 await p.click('#yarn')
 await p.goto(url+'?mobile')
 await p.setViewportSize({width:390,height:760})
 await p.mouse.move(140,260);await p.mouse.down();await p.mouse.move(260,290,{steps:5});await p.mouse.up()
 await p.waitForTimeout(300)
 assert.deepEqual(errors,[])
 console.log('8 pets x 16 poses, settings, tray and mobile smoke passed')
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1})
