'use strict'
require('./rig.js')
const {createCanvas} = require('@napi-rs/canvas')
const tune = CatController.TUNE
const canvas = createCanvas(192,192)
const ctx = canvas.getContext('2d')
const shake = [tune.hard.strokes,tune.soft.strokes]
let controller, lastX, lastY, lastTime, lastYaw, pawYaw, release, previousState
let carryingBall=false
function render(input) {
  const [ms,px,py,sit,sleep,enableShake,...events] = input.trim().split(' ')
  const now=Number(ms), x=Number(px)+50000, y=Number(py)+50000
  if(!controller){
    controller=CatController.create({x,y,scale:.74})
    lastTime=now-16
  }
  tune.sitAfter=Number(sit)
  tune.sleepAfter=Number(sleep)||Infinity
  tune.hard.strokes=enableShake==='1'?shake[0]:Infinity
  tune.soft.strokes=enableShake==='1'?shake[1]:Infinity
  if(x!==lastX || y!==lastY)controller.pointerMove(x,y,now)
  lastX=x
  lastY=y
  for(const event of events){
    if(event.startsWith("coat=")){
      const coat=event.slice(5)
      if(CatRig.COATS[coat] && CatRig.coat!==coat){
        CatRig.coat=coat
        CatClips.animal=CatRig.animal
        pawYaw=release=undefined
      }
      continue
    }
    if(event==="grab"){carryingBall=false;controller.grab({height:2,dy:0});continue}
    if(event==="yarn"){carryingBall=true;controller.grab({height:38,dy:9});continue}
    if(event==="drop"){controller.drop();continue}
    if(['left','right','both'].includes(event)){
      if(lastYaw!==undefined)pawYaw=lastYaw
      controller.press(event,x,y,now)
    }else if(event.startsWith('wheel'))controller.scroll(0,Number(event.slice(5)),now)
    else if(event)controller.trigger(event)
  }
  const v=controller.update(Math.max(.001,(now-lastTime)/1000),now)
  lastTime=now
  const root=v.pose.root
  if(v.state.startsWith('paw')){
    if(pawYaw===undefined)pawYaw=lastYaw
    if(pawYaw!==undefined)root.yaw=pawYaw
    release=now
  }else if(pawYaw!==undefined && release!==undefined){
    const t=Math.min(1,(now-release)/200)
    root.yaw=pawYaw+CatPose.wrap(root.yaw-pawYaw)*t*t*(3-2*t)
    if(t>=1)pawYaw=release=undefined
  }else pawYaw=undefined
  lastYaw=root.yaw
  if(process.argv.includes('--test') && previousState!==v.state)console.error(now,v.state,lastYaw.toFixed(2))
  previousState=v.state
  ctx.clearRect(0,0,192,192)
  const ratio=CatRig.ANIMALS[CatRig.animal].scale || 1
  let drawX=96,drawY=114
  if(v.grip){
    // Project the controller grip onto the real desktop hotspot, not the torso.
    const weight=v.grip.on?1:v.grip.g
    drawX+=weight*(v.x-v.grip.x)*ratio
    drawY+=weight*((v.y-v.grip.y)*ratio-18+(carryingBall?9:0))
  }
  CatRig.draw(ctx,v.pose,{x:drawX,y:drawY,scale:.74*ratio})
  const pixels=canvas.data()
  const words=new Uint32Array(pixels.buffer,pixels.byteOffset,pixels.length/4)
  for(let i=0;i<words.length;i++){
    const p=words[i]
    if(p)words[i]=(p&0xff00ff00)|((p&255)<<16)|((p>>>16)&255)
  }
  return pixels
}
if(require.main===module){
  require('readline').createInterface({input:process.stdin}).on('line',line=>process.stdout.write(render(line)))
}
module.exports=render
