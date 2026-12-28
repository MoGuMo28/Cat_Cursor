require('./rig.js')
const {createCanvas}=require('@napi-rs/canvas')
const canvas=createCanvas(16*96,7*96), ctx=canvas.getContext('2d')
const keys='idle walk run sit loading lieDown sleep wake pawLeft pawRight pawBoth spinFall purr360 stretch meow roll'.split(' ')
for(const [row,coat] of ['black','orange','dog','pug','dachshund','hamster','rabbit'].entries()){
  CatRig.coat=coat
  CatClips.animal=CatRig.animal
  keys.forEach((key,i)=>{
    const yaw=[-.4,-1,-1.4,-.3,0,-.7,-1,0,0,0,0,0,0,-1,0,0][i]
    const pose=CatClips.clips[key].pose([.2,.2,.1,.5,.33,.7,.6,.45,.35,.35,.35,.75,.36,.5,.4,.48][i],yaw)
    pose.root.yaw+=yaw
    ctx.save()
    ctx.beginPath()
    ctx.rect(i*96,row*96,96,96)
    ctx.clip()
    CatRig.draw(ctx,pose,{x:i*96+48,y:row*96+(i===14?79:70),scale:i===14?.58:.72})
    ctx.restore()
  })
}
require('fs').writeFileSync('assets/actions.png',canvas.toBuffer('image/png'))
