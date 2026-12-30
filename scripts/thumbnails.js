require('../packages/engine/runtime/rig.js')
const drawGirl=require('../packages/engine/runtime/whaleGirl')
const {createCanvas,loadImage}=require('@napi-rs/canvas')
const canvas=createCanvas(16*96,8*96), ctx=canvas.getContext('2d')
const keys='idle walk run sit loading lieDown sleep wake pawLeft pawRight pawBoth spinFall purr360 stretch meow roll'.split(' ')
for(const [row,coat] of ['black','orange','dog','pug','dachshund','hamster','rabbit','whaleGirl'].entries()){
  const girl=coat==='whaleGirl'
  CatRig.coat=girl?'black':coat
  CatClips.animal=CatRig.animal
  keys.forEach((key,i)=>{
    const yaw=[-.4,-1,-1.4,-.3,0,-.7,-1,0,0,0,0,0,0,-1,0,0][i]
    const phase=[.2,.2,girl?.4:.1,.5,.33,.7,.6,.45,.35,.35,.35,.75,.36,.5,.4,.48][i]
    const pose=CatClips.clips[key].pose(phase,yaw)
    pose.root.yaw+=yaw
    // Fit each pose by its painted bounds so small pets and speech bubbles stay legible.
    const stage=createCanvas(256,256), g=stage.getContext('2d')
    if(girl)drawGirl(g,{pose,state:key,x:128,y:176,scale:1.65},phase)
    else CatRig.draw(g,pose,{x:128,y:166,scale:1.2})
    const data=stage.data()
    let l=256,r=0,t=256,b=0
    for(let y=0;y<256;y++)for(let x=0;x<256;x++){
      if(data[(256*y+x)*4+3]<32)continue
      l=Math.min(l,x);r=Math.max(r,x);t=Math.min(t,y);b=Math.max(b,y)
    }
    const factor=84/Math.max(r-l+1,b-t+1)
    ctx.save()
    ctx.beginPath()
    ctx.rect(i*96,row*96,96,96)
    ctx.clip()
    ctx.drawImage(stage,i*96+48-(l+r)*factor/2,row*96+48-(t+b)*factor/2,256*factor,256*factor)
    ctx.restore()
  })
}
require('fs').writeFileSync('assets/actions.png',canvas.toBuffer('image/png'))


// Preserve the original portrait crops and append the eighth character.
async function portraits(){
  const sheet=createCanvas(8*128,128), g=sheet.getContext('2d')
  g.drawImage(await loadImage('assets/pets.png'),0,0)
  const pose=CatClips.clips.idle.pose(0,0)
  pose.root.yaw=-.24
  drawGirl(g,{pose,state:'idle',x:7*128+64,y:116,scale:1.17},0)
  require('fs').writeFileSync('assets/portraits.png',sheet.toBuffer('image/png'))
}
portraits().catch(error=>{console.error(error);process.exitCode=1})

// Multi-resolution Windows icon. Keep the small frames readable at tray size.
function appIcon(){
  const sizes=[16,20,24,32,48,64,128,256]
  const header=Buffer.alloc(6+16*sizes.length)
  header[2]=1
  header[4]=sizes.length
  let offset=header.length
  const frames=sizes.map((size,i)=>{
    const c=createCanvas(size,size), g=c.getContext('2d')
    g.scale(size/64,size/64)
    g.fillStyle='#f5bc43'
    g.beginPath()
    g.arc(32,32,31,0,2*Math.PI)
    g.fill()
    g.fillStyle='#262329'
    g.fill(new (require('@napi-rs/canvas').Path2D)('M10 33 L11 13 Q11 9 15 12 L25 19 Q32 17 39 19 L49 12 Q53 9 53 13 L54 33 C60 60 4 60 10 33 Z'))
    g.fillStyle='#fff7df'
    for(const x of [23,41]){
      g.beginPath()
      g.ellipse(x,34,3,5,0,0,2*Math.PI)
      g.fill()
    }
    g.fillStyle='#ffbd56'
    g.fill(new (require('@napi-rs/canvas').Path2D)('M28 40 H36 L32 44 Z'))
    const png=c.toBuffer('image/png'), p=6+i*16
    header[p]=header[p+1]=size%256
    header[p+4]=1
    header[p+6]=32
    header.writeUInt32LE(png.length,p+8)
    header.writeUInt32LE(offset,p+12)
    offset+=png.length
    return png
  })
  require('fs').writeFileSync('assets/CatDesktop.ico',Buffer.concat([header,...frames]))
}
appIcon()
