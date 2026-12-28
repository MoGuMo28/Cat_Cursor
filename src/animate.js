'use strict'
require('./rig.js')
const drawGirl=require('./whaleGirl')
const {createCanvas}=require('@napi-rs/canvas')
const tune=CatController.TUNE
const side=require.main===module && Number(process.argv[2]) || 256
const canvas=createCanvas(side,side)
const ctx=canvas.getContext('2d')
const shake=[tune.hard.strokes,tune.soft.strokes]
let controller,lastX,lastY,lastTime,hit,previousState,gesture,called,pawHit
let raised=0, gait, stateStart=0
function render(input){
  const [ms,px,py,width,height,percent,coat,sit,sleep,enableShake,...events]=input.trim().split(' ')
  const now=+ms,x=+px,y=+py,w=+width,h=+height
  const girl=coat==='whaleGirl'
  CatRig.coat=girl?'black':coat
  CatClips.animal=CatRig.animal
  const zoom=Number(percent)/100
  const scale=(Math.min(w,h)<560?1.3:1.16)*(CatRig.ANIMALS[CatRig.animal].scale||1)*zoom
  if(!controller){
    controller=CatController.create({x,y,scale})
    controller.on('hit',event=>{hit=event})
    controller.on('meow',()=>{called=true})
    lastTime=now-16
  }
  controller.setBounds(w,h)
  controller.setScale(scale)
  tune.sitAfter=+sit
  tune.sleepAfter=+sleep||Infinity
  const dt=Math.max(.001,(now-lastTime)/1000)
  const screen=events.find(e=>e.startsWith('screen:'))
  const [,ox,oy,busy,web]=(screen||'screen:0:0:0:1').split(':').map(Number)
  if(screen)controller.setLoading(!!busy)
  // Keep the original gesture detector independent of optional desktop smoothing.
  if(web || enableShake!=='1')gesture=null
  else if(!gesture)gesture=CatController.create({x,y,scale})
  if(gesture)gesture.setBounds(w,h)
  function enableGestures(on){
    tune.hard.strokes=on?shake[0]:Infinity
    tune.soft.strokes=on?shake[1]:Infinity
  }
  enableGestures(enableShake==='1')
  hit=null
  called=false
  for(const event of events){
    if(event.startsWith('m:')){
      const [,mx,my,t]=event.split(':').map(Number)
      if(web){
        lastX=mx-ox
        lastY=my-oy
        controller.pointerMove(lastX,lastY,t)
      }else if(gesture)gesture.pointerMove(mx-ox,my-oy,t)
    }
    else if(event===screen)continue
    else if(event==='loud'||event==='soft')controller.meow(event==='loud'?1:0)
    else if(event==='grab')controller.grab({height:2,dy:0})
    else if(event==='yarn')controller.grab({height:22*1.45/scale,dy:9})
    else if(event==='drop')controller.drop()
    else if(['left','right','both'].includes(event))controller.press(event,x,y,now)
    else if(event.startsWith('wheel'))controller.scroll(0,Number(event.slice(5)),now)
    else if(event && !event.startsWith("preview="))controller.trigger(event)
  }
  if(gesture){
    const state=gesture.update(dt,now).state
    if(state!==gesture.last && (state==='spinFall'||state==='purr360'))controller.trigger(state)
    gesture.last=state
    enableGestures(false)
  }
  if(x!==lastX||y!==lastY)controller.pointerMove(x,y,now)
  lastX=x
  lastY=y
  const preview=events.find(e=>e.startsWith("preview="))
  let v
  if(preview){
    const [,name,angle]=preview.split("=")
    const clip=CatClips.clips[name]
    const yaw=Number(angle)
    const phase=(now/1000/clip.duration)%1
    const pose=clip.pose(phase,yaw)
    pose.root.yaw+=yaw
    v={x:128,y:name==='meow'?188:164,pose,state:name,scale:name==='meow'||(coat==='rabbit' && name==='purr360')?1.30:1.48}
  }else v=controller.update(dt,now)
  enableGestures(true)
  lastTime=now
  if(process.argv.includes('--test')&&previousState!==v.state)console.error(now,v.state)
  // Bit 8 signals a new call or paw strike during the same animation.
  if(previousState!==v.state)pawHit=false
  const strike=hit && v.state.startsWith('paw')
  const replay=previousState===v.state && ((called && v.state==='meow') || (strike && pawHit))
  if(strike)pawHit=true
  if(previousState!==v.state)stateStart=now
  previousState=v.state
  const left=preview?0:Math.round(v.x-128*zoom),top=preview?0:Math.round(v.y-128*zoom)
  ctx.clearRect(0,0,side,side)
  ctx.save()
  ctx.scale(side/256/zoom,side/256/zoom)
  ctx.translate(-left,-top)
  if(girl){
    const clip=CatClips.clips[v.state]||CatClips.clips.idle
    const phase=((preview?now:now-stateStart)/(1000*clip.duration))%1
    if(preview){v.y=178;v.scale=1.55}
    drawGirl(ctx,v,phase)
  }else CatRig.draw(ctx,v.pose,{x:v.x,y:v.y,scale:v.scale,view:[0,0,w,h]})
  ctx.restore()
  const pixels=canvas.data()
  const words=new Uint32Array(pixels.buffer,pixels.byteOffset,pixels.length/4)
  for(let i=0;i<words.length;i++){
    const p=words[i]
    if(p)words[i]=(p&0xff00ff00)|((p&255)<<16)|((p>>>16)&255)
  }
  // Use the rendered foot height, including gait blends and pet-specific poses.
  let step=false
  if(gait!==v.state){raised=0;gait=v.state}
  // A running stride lands in two groups. Avoid double taps from staggered paws.
  if(gait==='walk'||gait==='run')for(const bit of [1,2]){
    const p=v.pose
    const h=gait==='run'
      ? (bit===1?Math.min(p.legFL.y,p.legFR.y):Math.min(p.legBL.y,p.legBR.y))
      : (bit===1?p.legFL.y:p.legFR.y)
    if(h>2)raised|=bit
    if(h<.8 && (raised&bit)){step=true;raised&=~bit}
  }
  const header=Buffer.alloc(28)
  header.writeInt32LE(left,0)
  header.writeInt32LE(top,4)
  header.writeInt32LE(hit?Math.round(hit.x):-1,8)
  header.writeInt32LE(hit?Math.round(hit.y):-1,12)
  header.writeFloatLE(v.pose.root.yaw,16)
  header.writeInt32LE(hit?({left:1,right:2,both:3}[hit.side]||1):0,20)
  header.writeInt32LE(CatClips.names.indexOf(v.state)|(replay?256:0)|(step?512:0),24)
  return Buffer.concat([header,pixels])
}
if(require.main===module){
  require('readline').createInterface({input:process.stdin}).on('line',line=>process.stdout.write(render(line)))
}
module.exports=render
