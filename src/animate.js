'use strict'
require('./rig.js')
const {createCanvas}=require('@napi-rs/canvas')
const tune=CatController.TUNE
const canvas=createCanvas(256,256)
const ctx=canvas.getContext('2d')
const shake=[tune.hard.strokes,tune.soft.strokes]
let controller,lastX,lastY,lastTime,hit,previousState
function render(input){
  const [ms,px,py,width,height,percent,coat,sit,sleep,enableShake,...events]=input.trim().split(' ')
  const now=+ms,x=+px,y=+py,w=+width,h=+height
  CatRig.coat=coat
  CatClips.animal=CatRig.animal
  const zoom=Number(percent)/100
  const scale=(Math.min(w,h)<560?1.3:1.16)*(CatRig.ANIMALS[CatRig.animal].scale||1)*zoom
  if(!controller){
    controller=CatController.create({x,y,scale})
    controller.on('hit',event=>{hit=event})
    lastTime=now-16
  }
  controller.setBounds(w,h)
  controller.setScale(scale)
  tune.sitAfter=+sit
  tune.sleepAfter=+sleep||Infinity
  tune.hard.strokes=enableShake==='1'?shake[0]:Infinity
  tune.soft.strokes=enableShake==='1'?shake[1]:Infinity
  if(x!==lastX||y!==lastY)controller.pointerMove(x,y,now)
  lastX=x
  lastY=y
  hit=null
  for(const event of events){
    if(event==='grab')controller.grab({height:2,dy:0})
    else if(event==='yarn')controller.grab({height:22*1.45/scale,dy:9})
    else if(event==='drop')controller.drop()
    else if(['left','right','both'].includes(event))controller.press(event,x,y,now)
    else if(event.startsWith('wheel'))controller.scroll(0,Number(event.slice(5)),now)
    else if(event && !event.startsWith("preview="))controller.trigger(event)
  }
  const preview=events.find(e=>e.startsWith("preview="))
  let v
  if(preview){
    const [,name,angle,trialClock]=preview.split("=")
    const clip=CatClips.clips[name]
    const yaw=Number(angle)
    const phase=((trialClock===undefined?now:Number(trialClock))/1000/clip.duration)%1
    const pose=clip.pose(phase,yaw)
    pose.root.yaw+=yaw
    v={x:128,y:164,pose,state:name,scale:1.48}
  }else v=controller.update(Math.max(.001,(now-lastTime)/1000),now)
  lastTime=now
  if(process.argv.includes('--test')&&previousState!==v.state)console.error(now,v.state)
  previousState=v.state
  const left=preview?0:Math.round(v.x-128*zoom),top=preview?0:Math.round(v.y-128*zoom)
  ctx.clearRect(0,0,256,256)
  ctx.save()
  ctx.scale(1/zoom,1/zoom)
  ctx.translate(-left,-top)
  CatRig.draw(ctx,v.pose,{x:v.x,y:v.y,scale:v.scale,view:[0,0,w,h]})
  ctx.restore()
  const pixels=canvas.data()
  const words=new Uint32Array(pixels.buffer,pixels.byteOffset,pixels.length/4)
  for(let i=0;i<words.length;i++){
    const p=words[i]
    if(p)words[i]=(p&0xff00ff00)|((p&255)<<16)|((p>>>16)&255)
  }
  const header=Buffer.alloc(28)
  header.writeInt32LE(left,0)
  header.writeInt32LE(top,4)
  header.writeInt32LE(hit?Math.round(hit.x):-1,8)
  header.writeInt32LE(hit?Math.round(hit.y):-1,12)
  header.writeFloatLE(v.pose.root.yaw,16)
  header.writeInt32LE(hit?({left:1,right:2,both:3}[hit.side]||1):0,20)
  header.writeInt32LE(CatClips.names.indexOf(v.state),24)
  return Buffer.concat([header,pixels])
}
if(require.main===module){
  require('readline').createInterface({input:process.stdin}).on('line',line=>process.stdout.write(render(line)))
}
module.exports=render
